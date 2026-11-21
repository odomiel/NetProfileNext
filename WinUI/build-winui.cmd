@echo off
rem Builds the WinUI version of Net Profiles mod (folder dist-winui) and its MSIX package (folder dist-winui-msix).
rem Usage: build-winui.cmd [-Architecture x64,arm64] [-NoPackage]
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0build-winui.ps1" %*
