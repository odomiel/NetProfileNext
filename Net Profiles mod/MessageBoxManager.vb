'
' Copyright 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
'
'
' This file is part of Net Profiles mod.
'
' Net Profiles mod is free software: you can redistribute it and/or modify
' it under the terms of the GNU General Public License as published by
' the Free Software Foundation, either version 3 of the License, or
' (at your option) any later version.
'
' Net Profiles mod is distributed in the hope that it will be useful,
' but WITHOUT ANY WARRANTY; without even the implied warranty of
' MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
' GNU General Public License for more details.
'
' You should have received a copy of the GNU General Public License
' along with Net Profiles mod.  If not, see <http://www.gnu.org/licenses/>.
'
Imports System.Runtime.InteropServices
Imports System.Text

' Managed replacement for the native MessageBoxHook.dll (C++/CLI, .NET 2.0 and VC80 runtime), which can't be loaded
' by .NET Framework 4.
' While HookEnabled is True, message boxes shown by the thread that enabled the hook display a countdown in the title
' and are closed with AutoCloseResult when the countdown expires.
Public Class MessageBoxManager
	Implements IDisposable

	Private Delegate Function EnumThreadWndProc(ByVal hWnd As IntPtr, ByVal lParam As IntPtr) As Boolean

	<DllImport("kernel32.dll")> _
	Private Shared Function GetCurrentThreadId() As Integer
	End Function

	<DllImport("user32.dll")> _
	Private Shared Function EnumThreadWindows(ByVal dwThreadId As Integer, ByVal lpfn As EnumThreadWndProc, ByVal lParam As IntPtr) As Boolean
	End Function

	<DllImport("user32.dll", CharSet:=CharSet.Unicode)> _
	Private Shared Function GetClassName(ByVal hWnd As IntPtr, ByVal lpClassName As StringBuilder, ByVal nMaxCount As Integer) As Integer
	End Function

	<DllImport("user32.dll", CharSet:=CharSet.Unicode)> _
	Private Shared Function GetWindowText(ByVal hWnd As IntPtr, ByVal lpString As StringBuilder, ByVal nMaxCount As Integer) As Integer
	End Function

	<DllImport("user32.dll", CharSet:=CharSet.Unicode)> _
	Private Shared Function SetWindowText(ByVal hWnd As IntPtr, ByVal lpString As String) As Boolean
	End Function

	<DllImport("user32.dll")> _
	Private Shared Function IsWindow(ByVal hWnd As IntPtr) As Boolean
	End Function

	<DllImport("user32.dll")> _
	Private Shared Function IsWindowVisible(ByVal hWnd As IntPtr) As Boolean
	End Function

	<DllImport("user32.dll")> _
	Private Shared Function PostMessage(ByVal hWnd As IntPtr, ByVal Msg As Integer, ByVal wParam As IntPtr, ByVal lParam As IntPtr) As Boolean
	End Function

	Private Const WM_COMMAND As Integer = &H111
	Private Const DialogClassName As String = "#32770"
	Private Const PollInterval As Integer = 250

	Public AutoClose As Boolean = True
	Public AutoCloseResult As DialogResult = DialogResult.No
	Public ShowTitleCountDown As Boolean = True
	' Timeout in seconds
	Public TimeOut As Integer = 10

	Private ReadOnly SyncRoot As New Object()
	Private PollTimer As System.Threading.Timer = Nothing
	Private ThreadId As Integer = 0
	Private EnumCallback As EnumThreadWndProc
	Private FoundDialog As IntPtr = IntPtr.Zero
	Private CurrentDialog As IntPtr = IntPtr.Zero
	Private HandledDialog As IntPtr = IntPtr.Zero
	Private CurrentTitle As String = ""
	Private Deadline As DateTime
	Private LastSecondsShown As Integer = -1

	Public Sub New()
		Me.EnumCallback = AddressOf Me.EnumWindow
	End Sub

	Public Property HookEnabled As Boolean
		Get
			SyncLock Me.SyncRoot
				Return Not IsNothing(Me.PollTimer)
			End SyncLock
		End Get
		Set(ByVal value As Boolean)
			SyncLock Me.SyncRoot
				If value Then
					If IsNothing(Me.PollTimer) Then
						' Only message boxes of the calling thread are observed
						Me.ThreadId = GetCurrentThreadId()
						Me.ResetDialog()
						Me.HandledDialog = IntPtr.Zero
						Me.PollTimer = New System.Threading.Timer(AddressOf Me.Poll, Nothing, PollInterval, PollInterval)
					End If
				ElseIf Not IsNothing(Me.PollTimer) Then
					Me.PollTimer.Dispose()
					Me.PollTimer = Nothing
					Me.ResetDialog()
				End If
			End SyncLock
		End Set
	End Property

	Private Sub ResetDialog()
		Me.CurrentDialog = IntPtr.Zero
		Me.CurrentTitle = ""
		Me.LastSecondsShown = -1
	End Sub

	Private Function EnumWindow(ByVal hWnd As IntPtr, ByVal lParam As IntPtr) As Boolean
		Dim ClassName As New StringBuilder(32)
		GetClassName(hWnd, ClassName, ClassName.Capacity)
		If ClassName.ToString() = DialogClassName And IsWindowVisible(hWnd) Then
			Me.FoundDialog = hWnd
			Return False
		End If
		Return True
	End Function

	Private Sub Poll(ByVal state As Object)
		SyncLock Me.SyncRoot
			If IsNothing(Me.PollTimer) Then
				Exit Sub
			End If
			Try
				If Me.CurrentDialog <> IntPtr.Zero And Not IsWindow(Me.CurrentDialog) Then
					' The message box has been closed by the user
					Me.ResetDialog()
				End If

				If Me.CurrentDialog = IntPtr.Zero Then
					Me.FoundDialog = IntPtr.Zero
					EnumThreadWindows(Me.ThreadId, Me.EnumCallback, IntPtr.Zero)
					If Me.FoundDialog = IntPtr.Zero Or Me.FoundDialog = Me.HandledDialog Then
						Exit Sub
					End If
					Me.CurrentDialog = Me.FoundDialog
					Dim Title As New StringBuilder(512)
					GetWindowText(Me.CurrentDialog, Title, Title.Capacity)
					Me.CurrentTitle = Title.ToString()
					Me.Deadline = DateTime.Now.AddSeconds(Me.TimeOut)
				End If

				Dim SecondsLeft As Integer = CInt(Math.Ceiling(Me.Deadline.Subtract(DateTime.Now).TotalSeconds))
				If SecondsLeft < 0 Then
					SecondsLeft = 0
				End If
				If Me.ShowTitleCountDown And SecondsLeft <> Me.LastSecondsShown Then
					SetWindowText(Me.CurrentDialog, Me.CurrentTitle & " (" & SecondsLeft.ToString() & ")")
					Me.LastSecondsShown = SecondsLeft
				End If
				If Me.AutoClose And SecondsLeft = 0 Then
					' Simulate a click on the button: the DialogResult values are equal to the Win32 button IDs
					PostMessage(Me.CurrentDialog, WM_COMMAND, New IntPtr(CInt(Me.AutoCloseResult)), IntPtr.Zero)
					Me.HandledDialog = Me.CurrentDialog
					Me.ResetDialog()
				End If
			Catch
				' Never let an exception escape from a thread pool callback
			End Try
		End SyncLock
	End Sub

	Public Sub Dispose() Implements IDisposable.Dispose
		Me.HookEnabled = False
	End Sub
End Class
