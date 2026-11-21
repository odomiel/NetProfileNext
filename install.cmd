@echo off
rem Installs Net Profiles mod from the folder of this file (asks for administrator rights)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1"
