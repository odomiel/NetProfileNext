# NetProfileNext

NetProfileNext saves network settings in profiles and applies them with one click. It is the successor of
[Net Profiles <sup>mod</sup>](https://github.com/netprofilesmod/netprofilesmod) (itself a fork of the abandoned
project Net Profiles), rewritten with a Windows 11 user interface (WinUI 3). NetProfileNext is free software, see
[License](#license).

## Features

A profile can contain:
 * DHCP or static network configuration, including WINS server and DNS suffix.
 * Proxy settings for Windows and Firefox, with separate proxy servers per protocol (http, https, ftp, socks) and
   proxy exceptions. To apply new proxy settings, Firefox is restarted with the last session restored.
 * Programs to be started on activation.
 * A wireless network (SSID) that activates the profile automatically when it is connected.

All profiles can be exported to a ZIP file and imported on another computer (menu "..."); user names and passwords
of programs are only obfuscated in it, not encrypted. Profiles of TCP/IP Manager (file `netprfs.cfg` from its program folder) and of Net Profiles / Net Profiles mod (a
folder with their profiles, for example `C:\ProgramData\Net Profiles mod`) can be imported (menu "...").

Profiles can be marked as favorites, they are listed first. Optionally the program stays in the notification area when
its window is closed; a click on its icon shows the favorites for activation, "Open" and "Exit".

The user interface is available in English and German. The program can start with Windows (minimized).

## Usage

NetProfileNext is a single executable, `NetProfileNext-<version>.exe`, that runs without installation (for example from a USB
stick); the .NET runtime and the Windows App SDK are included. Profiles and settings are stored in
`C:\ProgramData\NetProfileNext` and are available to all users of the computer. On the first start, profiles and
settings of Net Profiles mod (`C:\ProgramData\Net Profiles mod`) are copied.

Windows asks for administrator rights (UAC) when a profile changes TCP/IP settings and when a profile is saved or
deleted in a folder that the current user may not write to.

## System Requirements

 * Windows 10 version 2004 or newer, or Windows 11, 64 bit (x64)

Notes for Windows 11:
 * Since Windows 11 24H2 the name (SSID) of the connected wireless network is only accessible if the location services
   and the option *Let desktop apps access your location* are enabled (Settings > Privacy & security > Location).
   Otherwise profiles can't be activated automatically by a wireless network, the program shows a hint in this case.

## Building

Install the .NET 10 SDK and run `build.cmd`. The executable is created as `dist\NetProfileNext-<version>.exe`; with
`build.cmd -Architecture x64,arm64` additionally `dist\arm64\NetProfileNext-<version>.exe`. The solution `NetProfileNext.slnx`
can be opened in Visual Studio 2022 or newer (workload *WinUI application development*).

## Releasing

Version numbers: the first number changes only for major steps decided by the maintainer, the second one when new
functions are added, the third one for bug fixes.
Build with `build.cmd` (creates `dist\release` with the versioned x64 executable and `SHA256SUMS.txt`; releases
contain only the x64 version), add a section `## <version>` to `CHANGELOG.md`, commit and push. Then run `bash release.sh`: it
tags the version, creates the Forgejo release with the changelog section as text, uploads the files and verifies them.
It needs the Forgejo credentials (`FORGEJO_CRED` or `~/.git-credentials`) and the instance certificate (see
`release.sh --help`); `--dry-run` only checks.

## License

NetProfileNext is free software: you can redistribute it and/or modify it under the terms of the
[GNU General Public License](LICENSE) as published by the Free Software Foundation, either version 3 of the License,
or (at your option) any later version, with an additional permission for the bundled Microsoft libraries
([LICENSE-EXCEPTION.md](LICENSE-EXCEPTION.md)). It is distributed in the hope that it will be useful, but WITHOUT ANY
WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.

Copyright (C) 2026 Mirik

Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner (GPL-3.0-or-later).

The released executable contains the .NET runtime, the Windows App SDK and further components under their own
licenses, listed in [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md).
