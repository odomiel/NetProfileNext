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
Imports Microsoft.Win32

' Since Windows 10 the proxy configuration is stored in the binary value "DefaultConnectionSettings", the values
' ProxyEnable, ProxyServer, ProxyOverride and AutoConfigURL are only read if this value is missing. Therefore the
' settings written to the registry are additionally applied with the WinINet API, which updates all locations
' (including the Windows 11 settings app) and notifies running applications about the new proxy settings.
Public Module WinInetProxy
	<DllImport("wininet.dll", CharSet:=CharSet.Unicode, SetLastError:=True)> _
	Private Function InternetSetOption(ByVal hInternet As IntPtr, ByVal dwOption As Integer, ByVal lpBuffer As IntPtr, ByVal dwBufferLength As Integer) As Boolean
	End Function

	<DllImport("wininet.dll", CharSet:=CharSet.Unicode, SetLastError:=True)> _
	Private Function InternetQueryOption(ByVal hInternet As IntPtr, ByVal dwOption As Integer, ByVal lpBuffer As IntPtr, ByRef lpdwBufferLength As Integer) As Boolean
	End Function

	Private Const INTERNET_OPTION_REFRESH As Integer = 37
	Private Const INTERNET_OPTION_SETTINGS_CHANGED As Integer = 39
	Private Const INTERNET_OPTION_PER_CONNECTION_OPTION As Integer = 75
	Private Const INTERNET_OPTION_PROXY_SETTINGS_CHANGED As Integer = 95

	Private Const INTERNET_PER_CONN_FLAGS As Integer = 1
	Private Const INTERNET_PER_CONN_PROXY_SERVER As Integer = 2
	Private Const INTERNET_PER_CONN_PROXY_BYPASS As Integer = 3
	Private Const INTERNET_PER_CONN_AUTOCONFIG_URL As Integer = 4

	Private Const PROXY_TYPE_DIRECT As Integer = &H1
	Private Const PROXY_TYPE_PROXY As Integer = &H2
	Private Const PROXY_TYPE_AUTO_PROXY_URL As Integer = &H4
	Private Const PROXY_TYPE_AUTO_DETECT As Integer = &H8

	Private Const InternetSettingsKey As String = "Software\Microsoft\Windows\CurrentVersion\Internet Settings"

	' INTERNET_PER_CONN_OPTION: DWORD dwOption followed by a union of DWORD, LPWSTR and FILETIME
	Private Function OptionSize() As Integer
		If IntPtr.Size = 8 Then
			Return 16
		End If
		Return 12
	End Function

	Private Function ValueOffset() As Integer
		If IntPtr.Size = 8 Then
			Return 8
		End If
		Return 4
	End Function

	' INTERNET_PER_CONN_OPTION_LIST: DWORD dwSize, LPWSTR pszConnection, DWORD dwOptionCount, DWORD dwOptionError,
	' LPINTERNET_PER_CONN_OPTION pOptions
	Private Function CreateOptionList(ByVal Options As IntPtr, ByVal Count As Integer, ByRef ListSize As Integer) As IntPtr
		ListSize = 32
		If IntPtr.Size = 4 Then
			ListSize = 20
		End If
		Dim List As IntPtr = Marshal.AllocHGlobal(ListSize)
		Dim Offset As Integer = 0
		Marshal.WriteInt32(List, Offset, ListSize)
		Offset = IntPtr.Size
		' pszConnection = NULL: LAN connection
		Marshal.WriteIntPtr(List, Offset, IntPtr.Zero)
		Offset += IntPtr.Size
		Marshal.WriteInt32(List, Offset, Count)
		Marshal.WriteInt32(List, Offset + 4, 0)
		Offset += 8
		Marshal.WriteIntPtr(List, Offset, Options)
		Return List
	End Function

	Private Function GetCurrentFlags() As Integer
		Dim Options As IntPtr = Marshal.AllocHGlobal(OptionSize())
		Dim ListSize As Integer
		Dim List As IntPtr = CreateOptionList(Options, 1, ListSize)
		Try
			Marshal.WriteInt32(Options, 0, INTERNET_PER_CONN_FLAGS)
			Marshal.WriteInt32(Options, ValueOffset(), 0)
			If InternetQueryOption(IntPtr.Zero, INTERNET_OPTION_PER_CONNECTION_OPTION, List, ListSize) Then
				Return Marshal.ReadInt32(Options, ValueOffset())
			End If
			Return 0
		Finally
			Marshal.FreeHGlobal(List)
			Marshal.FreeHGlobal(Options)
		End Try
	End Function

	Private Function ReadString(ByVal Key As RegistryKey, ByVal Name As String) As String
		Dim Value As Object = Key.GetValue(Name, "")
		If IsNothing(Value) Then
			Return ""
		End If
		Return Value.ToString()
	End Function

	' Applies the proxy settings currently stored in the registry with the WinINet API
	Public Sub ApplyFromRegistry()
		Dim ProxyEnable As Boolean = False
		Dim ProxyServer As String = ""
		Dim ProxyOverride As String = ""
		Dim AutoConfigURL As String = ""
		Dim Key As RegistryKey = Registry.CurrentUser.OpenSubKey(InternetSettingsKey, False)
		If Not IsNothing(Key) Then
			Try
				ProxyEnable = Convert.ToInt32(Key.GetValue("ProxyEnable", 0)) <> 0
				ProxyServer = ReadString(Key, "ProxyServer")
				ProxyOverride = ReadString(Key, "ProxyOverride")
				AutoConfigURL = ReadString(Key, "AutoConfigURL")
			Finally
				Key.Close()
			End Try
		End If

		' Keep the "Automatically detect settings" option of the user
		Dim Flags As Integer = PROXY_TYPE_DIRECT Or (GetCurrentFlags() And PROXY_TYPE_AUTO_DETECT)
		If ProxyEnable Then
			Flags = Flags Or PROXY_TYPE_PROXY
		End If
		If AutoConfigURL.Length > 0 Then
			Flags = Flags Or PROXY_TYPE_AUTO_PROXY_URL
		End If

		Dim Strings() As IntPtr = { _
			Marshal.StringToHGlobalUni(ProxyServer), _
			Marshal.StringToHGlobalUni(ProxyOverride), _
			Marshal.StringToHGlobalUni(AutoConfigURL)}
		Dim Count As Integer = 4
		Dim Options As IntPtr = Marshal.AllocHGlobal(OptionSize() * Count)
		Dim ListSize As Integer
		Dim List As IntPtr = CreateOptionList(Options, Count, ListSize)
		Try
			Marshal.WriteInt32(Options, 0, INTERNET_PER_CONN_FLAGS)
			Marshal.WriteInt64(Options, ValueOffset(), 0)
			Marshal.WriteInt32(Options, ValueOffset(), Flags)
			Dim OptionIds() As Integer = {INTERNET_PER_CONN_PROXY_SERVER, INTERNET_PER_CONN_PROXY_BYPASS, INTERNET_PER_CONN_AUTOCONFIG_URL}
			For i As Integer = 0 To 2
				Dim Item As IntPtr = New IntPtr(Options.ToInt64() + OptionSize() * (i + 1))
				Marshal.WriteInt32(Item, 0, OptionIds(i))
				Marshal.WriteInt64(Item, ValueOffset(), 0)
				Marshal.WriteIntPtr(Item, ValueOffset(), Strings(i))
			Next
			InternetSetOption(IntPtr.Zero, INTERNET_OPTION_PER_CONNECTION_OPTION, List, ListSize)
			InternetSetOption(IntPtr.Zero, INTERNET_OPTION_PROXY_SETTINGS_CHANGED, IntPtr.Zero, 0)
			InternetSetOption(IntPtr.Zero, INTERNET_OPTION_SETTINGS_CHANGED, IntPtr.Zero, 0)
			InternetSetOption(IntPtr.Zero, INTERNET_OPTION_REFRESH, IntPtr.Zero, 0)
		Finally
			Marshal.FreeHGlobal(List)
			Marshal.FreeHGlobal(Options)
			For Each Str As IntPtr In Strings
				Marshal.FreeHGlobal(Str)
			Next
		End Try
	End Sub
End Module
