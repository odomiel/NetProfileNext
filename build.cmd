@echo off
rem Builds NetProfileNext as a single executable (dist\NetProfileNext-<version>.exe).
rem Usage: build.cmd [-Architecture x64,arm64]
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" %*
