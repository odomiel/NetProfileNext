#Net Profiles <sup>mod</sup>

[**Download**](../../releases)

A fork of the abandoned project [Net Profiles](http://code.google.com/p/netprofiles/).

![Alt text](/../meta/Screenshot.png?raw=true "Screenshot")

Net Profiles <sup>mod</sup> saves your network settings in profiles and allows to apply these settings with a click of a button. Net Profiles <sup>mod</sup> is free software and is licensed under the [GNU General Public License (GPL) 3.0](http://www.gnu.org/licenses/gpl-3.0).

## Features

The following options are supported in profiles:
 * DHCP or static network configuration, including support for WINS server and DNS suffix.
 * Proxy settings for Internet Explorer and Firefox, with separate proxy settings per protocol (http, https, ftp, socks, gopher) and proxy exceptions. To apply new proxy settings, Firefox is automatically restarted with the last session restored.
 * Network drives to be connected on profile activation.
 * The default printer.
 * Programs to be executed on activation.
 * The desktop wallpaper and resolution.
 * A wireless SSID to automatically activate the profile when the specified wireless network is connected.

Additional features:
 * Multi language support.
 * Supports creation of shortcuts for direct activation of a specific profile.
 * Can be minimized to tray. The tray context menu allows to directly apply profiles.
 * Optionally start with Windows, optionally start minimized/trayed.

## System Requirements

 * Windows 10 or Windows 11 (32 or 64 bit)
 * .NET Framework 4.8 (included in Windows 11 and in Windows 10 since version 1903)

Notes for Windows 11:
 * Since Windows 11 24H2 the name (SSID) of the connected wireless network is only accessible if the location services
   and the option *Let desktop apps access your location* are enabled (Settings > Privacy & security > Location).
   Otherwise profiles can't be activated automatically by a wireless network, the program shows a hint in this case.
 * Setting the default printer disables the Windows option *Let Windows manage my default printer*, otherwise Windows
   would override the printer of the profile.

## Building

Run `build.cmd` (or open `Net Profiles mod.sln` in Visual Studio 2022). The program files are collected in the folder
`dist`. Visual Studio or the Build Tools for Visual Studio are recommended; without them the MSBuild of the .NET
Framework included in Windows is used. The WiX installer project requires the WiX Toolset 3.11 or newer and is not
built by default.

If the build reports error MSB3821, the source files are marked as downloaded from the internet. Unblock them or clone
the repository to a local drive.

## Portable Version

`build.cmd` also creates `dist-portable\Net Profiles mod.exe`. This single executable contains all libraries and
language files and runs without installation (for example from a USB stick). As the service isn't installed, Windows
asks for administrator rights (UAC) when a profile changes TCP/IP settings and when a profile is saved or deleted.
Profiles and settings are stored in `C:\ProgramData\Net Profiles mod` like in the installed version.

## Installation

Run `install.cmd` in the folder `dist` (administrator rights are required). It installs the program to the program
files folder, creates the protected profiles folder, installs the service which applies the TCP/IP settings and adds
a start menu entry. The program can be removed in *Settings > Apps > Installed apps* or with `uninstall.ps1`
(profiles are kept unless `-RemoveProfiles` is specified).

## Windows App (MSIX)

`Net Profiles mod msix\build-msix.ps1` packages the files of `dist` (run `build.cmd` first) as MSIX package in the
folder `dist-msix`. It requires `MakeAppx.exe` and `SignTool.exe` of the Windows SDK (or of the NuGet package
*Microsoft.Windows.SDK.BuildTools*, which is downloaded by the build of the WinUI version). The package is signed with a
self-signed certificate (`CN=Net Profiles mod`, created in the certificate store of the current user).

To install, run `install-msix.cmd` in the folder `dist-msix`. It adds the certificate to the *Trusted People* of the
computer (UAC prompt) and installs the package; the app appears in the start menu and can be removed like any other
app. The package doesn't install the service, so Windows asks for administrator rights when TCP/IP settings are applied
and when profiles are saved. Profiles are shared with the other versions (`C:\ProgramData\Net Profiles mod`).

## WinUI Version

The folder `WinUI` contains a new version with a Windows 11 user interface (WinUI 3, Windows App SDK, .NET 10). It uses
the same profiles and settings as the classic version, both can be used side by side.

 * `NetProfilesMod.Core`: applying profiles (TCP/IP, network drives, printer, proxy, Firefox, programs, wallpaper,
   screen resolution, wireless networks)
 * `NetProfilesMod.Helper`: elevated helper (UAC) for TCP/IP settings and the protected profiles folder; if the service of
   the classic version is installed, it is used instead
 * `NetProfilesMod.App`: the user interface (English and German)

Build it with `WinUI\build-winui.cmd` (requires the .NET 10 SDK, optionally `-Architecture x64,arm64`). The program
files are collected in `dist-winui\x64`; `NetProfilesMod.exe` runs without installation, the .NET runtime and the
Windows App SDK are included. The MSIX package is created in `dist-winui-msix` and installed with `install-msix.cmd`
like the package of the classic version. The WinUI version requires 64-bit Windows 10 2004 or newer; it has no tray
icon (with autostart it starts minimized) and no desktop shortcuts for profiles.