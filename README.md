<p align="center">
  <img src="docs/icon.png" alt="NetProfileNext icon" width="128" />
</p>

<h1 align="center">NetProfileNext</h1>

<p align="center">
  Save your network settings in profiles and apply them with one click.<br/>
  The modern successor of <a href="https://github.com/netprofilesmod/netprofilesmod">Net Profiles mod</a>, rebuilt with a Windows 11 user interface (WinUI 3).
</p>

<p align="center">
  <a href="https://github.com/odomiel/NetProfileNext/releases/latest"><img src="https://img.shields.io/github/v/release/odomiel/NetProfileNext?label=release" alt="Latest release" /></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/odomiel/NetProfileNext" alt="License" /></a>
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10" />
  <img src="https://img.shields.io/badge/WinUI%203-Windows%2010%2F11-0078D4?logo=windows&logoColor=white" alt="WinUI 3" />
</p>

<p align="center">
  <a href="README.de.md">Deutsche Version / German version</a>
</p>

---

## Features

A profile can contain:

- **TCP/IP settings** – DHCP or static configuration, including WINS server and DNS suffix.
- **Proxy settings** for Windows and Firefox, with separate proxy servers per protocol (http, https, ftp, socks) and proxy exceptions. To apply new proxy settings, Firefox is restarted with the last session restored.
- **Programs** to be started on activation.
- **A wireless network (SSID)** that activates the profile automatically when it is connected.

Further highlights:

- **Import & export** – all profiles can be exported to a ZIP file and imported on another computer. Profiles of *TCP/IP Manager* (`netprfs.cfg`) and of *Net Profiles / Net Profiles mod* (a folder with their profiles) can be imported as well (menu "...").
- **Favorites** – mark profiles as favorites; they are listed first and can be activated from the tray icon.
- **Tray icon** – optionally the program stays in the notification area when its window is closed; a click on its icon shows the favorites for activation, "Open" and "Exit".
- **Live adapter info** – the group headers show the current settings of each network adapter, read live from the adapter.
- **Collapsible groups**, **dark/light theme**, and a **language menu** (Deutsch / English) in the "..." menu.
- **Start with Windows** (minimized) is optional.

> [!WARNING]
> User names and passwords of programs are only **obfuscated**, not encrypted, in profiles and ZIP exports. Do not use real credentials you cannot afford to leak.

## Usage

NetProfileNext is a single executable, `NetProfileNext-<version>.exe`, that runs **without installation** (for example from a USB stick); the .NET runtime and the Windows App SDK are included.

1. Download the latest EXE from the [releases page](https://github.com/odomiel/NetProfileNext/releases/latest).
2. Start it and create a profile per network adapter (menu "..." → import, or "New").
3. Select a profile and click **Activate** (or double-click it).

Profiles and settings are stored in `C:\ProgramData\NetProfileNext` and are available to all users of the computer. On the first start, profiles and settings of Net Profiles mod (`C:\ProgramData\Net Profiles mod`) are copied over automatically.

Windows asks for administrator rights (UAC) when a profile changes TCP/IP settings and when a profile is saved or deleted in a folder that the current user may not write to.

## System requirements

- Windows 10 version 2004 or newer, or Windows 11, 64 bit (x64)

> [!NOTE]
> **Windows 11 24H2:** the name (SSID) of the connected wireless network is only accessible if the location services and the option *Let desktop apps access your location* are enabled (Settings → Privacy & security → Location). Otherwise profiles can't be activated automatically by a wireless network; the program shows a hint in this case.

## Building

Install the **.NET 10 SDK** and run:

```bat
build.cmd
```

The executable is created as `dist\NetProfileNext-<version>.exe`; with `build.cmd -Architecture x64,arm64` additionally `dist\arm64\NetProfileNext-<version>.exe`. The solution `NetProfileNext.slnx` can be opened in Visual Studio 2022 or newer (workload *WinUI application development*).

Unit tests (xUnit) live in `src/NetProfileNext.Tests`:

```bat
dotnet test src/NetProfileNext.Tests/NetProfileNext.Tests.csproj
```

## Releasing

Version numbers: the first number changes only for major steps decided by the maintainer, the second one when new functions are added, the third one for bug fixes. Build with `build.cmd` (creates `dist\release` with the versioned x64 executable and `SHA256SUMS.txt`; releases contain only the x64 version), add a section `## <version>` to [CHANGELOG.md](CHANGELOG.md), commit and push. Then run `bash release.sh`: it tags the version and creates the Forgejo and GitHub releases with the changelog section as text.

## License

NetProfileNext is free software: you can redistribute it and/or modify it under the terms of the [GNU General Public License](LICENSE) as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version, with an additional permission for the bundled Microsoft libraries ([LICENSE-EXCEPTION.md](LICENSE-EXCEPTION.md)). It is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.

Copyright (C) 2026 Mirik

Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner (GPL-3.0-or-later).

The released executable contains the .NET runtime, the Windows App SDK and further components under their own licenses, listed in [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md).

---

<p align="center">
  <a href="README.de.md">Deutsche Version dieser README</a>
</p>
