# NetProfileNext

NetProfileNext saves network settings in profiles and applies them with one click. It is the successor of
Net Profiles <sup>mod</sup> (itself a fork of the abandoned project Net Profiles), rewritten with a Windows 11 user
interface (WinUI 3). NetProfileNext is free software and is licensed under the
[GNU General Public License (GPL) 3.0](COPYING.txt).

## Features

A profile can contain:
 * DHCP or static network configuration, including WINS server and DNS suffix.
 * Proxy settings for Windows and Firefox, with separate proxy servers per protocol (http, https, ftp, socks) and
   proxy exceptions. To apply new proxy settings, Firefox is restarted with the last session restored.
 * Network drives to be connected on activation.
 * The default printer.
 * Programs to be started on activation.
 * The desktop wallpaper and the screen resolution.
 * A wireless network (SSID) that activates the profile automatically when it is connected.

The user interface is available in English and German. The program can start with Windows (minimized).

## Usage

NetProfileNext is a single executable, `NetProfileNext.exe`, that runs without installation (for example from a USB
stick); the .NET runtime and the Windows App SDK are included. Profiles and settings are stored in
`C:\ProgramData\NetProfileNext` and are available to all users of the computer. On the first start, profiles and
settings of Net Profiles mod (`C:\ProgramData\Net Profiles mod`) are copied.

Windows asks for administrator rights (UAC) when a profile changes TCP/IP settings and when a profile is saved or
deleted in a folder that the current user may not write to.

## System Requirements

 * Windows 10 version 2004 or newer, or Windows 11, 64 bit (x64 or ARM64)

Notes for Windows 11:
 * Since Windows 11 24H2 the name (SSID) of the connected wireless network is only accessible if the location services
   and the option *Let desktop apps access your location* are enabled (Settings > Privacy & security > Location).
   Otherwise profiles can't be activated automatically by a wireless network, the program shows a hint in this case.
 * Setting the default printer disables the Windows option *Let Windows manage my default printer*, otherwise Windows
   would override the printer of the profile.

## Building

Install the .NET 10 SDK and run `build.cmd`. The executable is created as `dist\NetProfileNext.exe`; with
`build.cmd -Architecture x64,arm64` additionally `dist\arm64\NetProfileNext.exe`. The solution `NetProfileNext.slnx`
can be opened in Visual Studio 2022 or newer (workload *WinUI application development*).

## Releasing

Build both architectures with `build.cmd -Architecture x64,arm64` (creates `dist\release` with the versioned executables
and `SHA256SUMS.txt`), add a section `## <version>` to `CHANGELOG.md`, commit and push. Then run `bash release.sh`: it
tags the version, creates the Forgejo release with the changelog section as text, uploads the files and verifies them.
It needs the Forgejo credentials (`FORGEJO_CRED` or `~/.git-credentials`) and the instance certificate (see
`release.sh --help`); `--dry-run` only checks.
