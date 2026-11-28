@echo off
rem NetProfileNext - network profiles for Windows
rem Copyright (C) 2026 Mirik
rem Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
rem SPDX-License-Identifier: GPL-3.0-or-later
rem See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).
rem Builds NetProfileNext as a single executable (dist\NetProfileNext-<version>.exe).
rem Usage: build.cmd [-Architecture x64,arm64]
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" %*
