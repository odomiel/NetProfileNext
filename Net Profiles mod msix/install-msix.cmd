@echo off
rem Installs the MSIX package of Net Profiles mod from the folder of this file
powershell.exe -NoProfile -ExecutionPolicy Bypass -NoExit -File "%~dp0install-msix.ps1"
