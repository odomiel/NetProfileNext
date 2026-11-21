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
Imports System.IO
Imports System.Reflection
Imports System.Xml

' The referenced assemblies (AppModule.*, ManagedWifi) and the language files are embedded in the executable. This
' allows to use the program as a single file without installation (portable version). Files in the program folder
' take precedence over the embedded files.
Public Module EmbeddedResources
	Private Const AssemblyPrefix As String = "assembly."
	Private Const LanguagePrefix As String = "lang."
	Private ReadOnly LoadedAssemblies As New Dictionary(Of String, Assembly)(StringComparer.OrdinalIgnoreCase)

	' Has to be called before any type of the referenced assemblies is used
	Public Sub RegisterAssemblyResolver()
		AddHandler AppDomain.CurrentDomain.AssemblyResolve, AddressOf ResolveAssembly
	End Sub

	Private Function ResolveAssembly(ByVal sender As Object, ByVal e As ResolveEventArgs) As Assembly
		Dim Name As String = New AssemblyName(e.Name).Name
		SyncLock LoadedAssemblies
			Dim Result As Assembly = Nothing
			If LoadedAssemblies.TryGetValue(Name, Result) Then
				Return Result
			End If
			Dim Bytes() As Byte = ReadResource(AssemblyPrefix & Name & ".dll")
			If IsNothing(Bytes) Then
				Return Nothing
			End If
			Result = Assembly.Load(Bytes)
			LoadedAssemblies(Name) = Result
			Return Result
		End SyncLock
	End Function

	Private Function FindResource(ByVal ResourceName As String) As String
		For Each Name As String In Assembly.GetExecutingAssembly().GetManifestResourceNames()
			If String.Equals(Name, ResourceName, StringComparison.OrdinalIgnoreCase) Then
				Return Name
			End If
		Next
		Return Nothing
	End Function

	Private Function ReadResource(ByVal ResourceName As String) As Byte()
		Dim Name As String = FindResource(ResourceName)
		If IsNothing(Name) Then
			Return Nothing
		End If
		Using Stream As Stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(Name)
			Using Buffer As New MemoryStream()
				Stream.CopyTo(Buffer)
				Return Buffer.ToArray()
			End Using
		End Using
	End Function

	Public Function LanguageFolder() As String
		Return Path.Combine(Application.StartupPath, "lang")
	End Function

	' Returns the file names of the available language files (for example "de-de.xml")
	Public Function GetLanguageFileNames() As List(Of String)
		Dim Names As New List(Of String)
		If Directory.Exists(LanguageFolder()) Then
			For Each FilePath As String In Directory.GetFiles(LanguageFolder(), "*.xml")
				Names.Add(Path.GetFileName(FilePath))
			Next
		End If
		For Each ResourceName As String In Assembly.GetExecutingAssembly().GetManifestResourceNames()
			If ResourceName.StartsWith(LanguagePrefix, StringComparison.OrdinalIgnoreCase) Then
				Dim FileName As String = ResourceName.Substring(LanguagePrefix.Length)
				If Not Names.Exists(Function(n As String) String.Equals(n, FileName, StringComparison.OrdinalIgnoreCase)) Then
					Names.Add(FileName)
				End If
			End If
		Next
		Names.Sort(StringComparer.OrdinalIgnoreCase)
		Return Names
	End Function

	' Loads a language file from the lang folder or, if it doesn't exist, from the embedded files
	Public Function LoadLanguageFile(ByVal FileName As String) As XmlDocument
		Dim Document As New XmlDocument
		Dim FilePath As String = Path.Combine(LanguageFolder(), FileName)
		If File.Exists(FilePath) Then
			Document.Load(FilePath)
			Return Document
		End If
		Dim Bytes() As Byte = ReadResource(LanguagePrefix & FileName)
		If IsNothing(Bytes) Then
			Throw New FileNotFoundException("Language file not found", FilePath)
		End If
		Using Stream As New MemoryStream(Bytes)
			Document.Load(Stream)
		End Using
		Return Document
	End Function
End Module
