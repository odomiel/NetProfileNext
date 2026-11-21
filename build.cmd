@echo off
rem Builds Net Profiles mod and collects the program files in the folder "dist".
rem Usage: build.cmd [Release|Debug]
rem
rem Requires Visual Studio 2019/2022 or the Build Tools for Visual Studio (with the .NET Framework 4.8 targeting
rem pack). Without them the MSBuild of the .NET Framework included in Windows is used, it builds against the
rem installed .NET Framework 4.8 (warning MSB3644 can be ignored).
setlocal
set CONFIG=%~1
if "%CONFIG%"=="" set CONFIG=Release
set ROOT=%~dp0
set DIST=%ROOT%dist
set PORTABLE=%ROOT%dist-portable

set MSBUILD=
set VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe
if exist "%VSWHERE%" (
	for /f "usebackq tokens=*" %%i in (`"%VSWHERE%" -latest -products * -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe`) do set MSBUILD=%%i
)
if not defined MSBUILD set MSBUILD=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe
echo Using %MSBUILD%

"%MSBUILD%" "%ROOT%Net Profiles mod.sln" /nologo /verbosity:minimal /p:Configuration=%CONFIG% "/p:Platform=Any CPU"
if errorlevel 1 (
	echo.
	echo Build failed. If error MSB3821 is reported, the source files are marked as downloaded from the internet:
	echo unblock them ^(file properties^) or clone the repository to a local drive.
	exit /b 1
)

if exist "%DIST%" rmdir /s /q "%DIST%"
xcopy "%ROOT%Net Profiles mod\bin\AnyCPU\%CONFIG%" "%DIST%\" /e /i /q /y >nul || exit /b 1
copy /y "%ROOT%Service\bin\%CONFIG%\Service.exe" "%DIST%\" >nul || exit /b 1
if exist "%ROOT%Service\bin\%CONFIG%\Service.pdb" copy /y "%ROOT%Service\bin\%CONFIG%\Service.pdb" "%DIST%\" >nul
copy /y "%ROOT%install.ps1" "%DIST%\" >nul || exit /b 1
copy /y "%ROOT%uninstall.ps1" "%DIST%\" >nul || exit /b 1
copy /y "%ROOT%install.cmd" "%DIST%\" >nul || exit /b 1

rem Portable version: the executable contains the DLLs and language files and runs without installation
if exist "%PORTABLE%" rmdir /s /q "%PORTABLE%"
mkdir "%PORTABLE%" || exit /b 1
copy /y "%DIST%\Net Profiles mod.exe" "%PORTABLE%\" >nul || exit /b 1

echo.
echo Program files collected in %DIST%
echo To install run install.cmd in this folder.
echo Portable version (single executable, no installation): %PORTABLE%\Net Profiles mod.exe
