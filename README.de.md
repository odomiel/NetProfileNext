<p align="center">
  <img src="docs/icon.png" alt="NetProfileNext Icon" width="128" />
</p>

<h1 align="center">NetProfileNext</h1>

<p align="center">
  Netzwerkeinstellungen in Profilen speichern und mit einem Klick anwenden.<br/>
  Der moderne Nachfolger von <a href="https://github.com/netprofilesmod/netprofilesmod">Net Profiles mod</a>, neu gebaut mit einer Windows-11-Oberfläche (WinUI 3).
</p>

<p align="center">
  <a href="https://github.com/odomiel/NetProfileNext/releases/latest"><img src="https://img.shields.io/github/v/release/odomiel/NetProfileNext?label=Release" alt="Aktuelles Release" /></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/odomiel/NetProfileNext" alt="Lizenz" /></a>
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white" alt=".NET 10" />
  <img src="https://img.shields.io/badge/WinUI%203-Windows%2010%2F11-0078D4?logo=windows&logoColor=white" alt="WinUI 3" />
</p>

<p align="center">
  <a href="README.md">English version / Englische Version</a>
</p>

---

## Funktionen

Ein Profil kann enthalten:

- **TCP/IP-Einstellungen** – DHCP oder statische Konfiguration, inklusive WINS-Server und DNS-Suffix.
- **Proxy-Einstellungen** für Windows und Firefox, mit eigenen Proxy-Servern pro Protokoll (http, https, ftp, socks) und Proxy-Ausnahmen. Um neue Proxy-Einstellungen anzuwenden, wird Firefox mit der letzten Sitzung neu gestartet.
- **Programme**, die bei der Aktivierung gestartet werden.
- **Ein Funknetz (SSID)**, das das Profil automatisch aktiviert, wenn es verbunden wird.

Weitere Highlights:

- **Import & Export** – alle Profile können in eine ZIP-Datei exportiert und auf einem anderen Rechner importiert werden. Profile von *TCP/IP Manager* (`netprfs.cfg`) und von *Net Profiles / Net Profiles mod* (ein Ordner mit deren Profilen) lassen sich ebenfalls importieren (Menü „...“).
- **Favoriten** – Profile als Favorit markieren; sie stehen ganz oben in der Liste und lassen sich über das Tray-Icon aktivieren.
- **Tray-Icon** – optional bleibt das Programm im Infobereich, wenn das Fenster geschlossen wird; ein Klick auf das Icon zeigt die Favoriten zur Aktivierung, „Öffnen“ und „Beenden“.
- **Live-Adapter-Info** – die Gruppenüberschriften zeigen die aktuellen Einstellungen des jeweiligen Netzwerkadapters, live aus dem Adapter gelesen.
- **Einklappbare Gruppen**, **dunkles/helles Design** und ein **Sprachmenü** (Deutsch / English) im Menü „...“.
- **Mit Windows starten** (minimiert) ist optional.

> [!WARNING]
> Benutzernamen und Passwörter von Programmen sind in Profilen und ZIP-Exporten nur **verschleiert** (Obfuscation), nicht verschlüsselt. Verwenden Sie keine echten Zugangsdaten, deren Offenlegung Sie nicht riskieren können.

## Verwendung

NetProfileNext ist eine einzelne ausführbare Datei, `NetProfileNext-<version>.exe`, die **ohne Installation** läuft (zum Beispiel von einem USB-Stick); die .NET-Laufzeit und das Windows App SDK sind enthalten.

1. Laden Sie die aktuelle EXE von der [Release-Seite](https://github.com/odomiel/NetProfileNext/releases/latest) herunter.
2. Starten Sie sie und legen Sie pro Netzwerkadapter ein Profil an (Menü „...“ → Import, oder „Neu“).
3. Wählen Sie ein Profil aus und klicken Sie auf **Aktivieren** (oder doppelklicken Sie es).

Profile und Einstellungen werden in `C:\ProgramData\NetProfileNext` gespeichert und stehen allen Benutzern des Rechners zur Verfügung. Beim ersten Start werden Profile und Einstellungen von Net Profiles mod (`C:\ProgramData\Net Profiles mod`) automatisch übernommen.

Windows fragt nach Administratorrechten (UAC), wenn ein Profil TCP/IP-Einstellungen ändert und wenn ein Profil in einem Ordner gespeichert oder gelöscht wird, in den der aktuelle Benutzer nicht schreiben darf.

## Systemanforderungen

- Windows 10 Version 2004 oder neuer, oder Windows 11, 64 Bit (x64)

> [!NOTE]
> **Windows 11 24H2:** Der Name (SSID) des verbundenen Funknetzes ist nur zugänglich, wenn die Standortdienste und die Option *Desktop-Apps Zugriff auf den Standort erlauben* aktiviert sind (Einstellungen → Datenschutz & Sicherheit → Standort). Sonst können Profile nicht automatisch über ein Funknetz aktiviert werden; das Programm zeigt in diesem Fall einen Hinweis an.

## Bauen

Installieren Sie das **.NET 10 SDK** und führen Sie aus:

```bat
build.cmd
```

Die ausführbare Datei wird als `dist\NetProfileNext-<version>.exe` erstellt; mit `build.cmd -Architecture x64,arm64` zusätzlich `dist\arm64\NetProfileNext-<version>.exe`. Die Solution `NetProfileNext.slnx` lässt sich in Visual Studio 2022 oder neuer öffnen (Workload *WinUI-Anwendungsentwicklung*).

Unit-Tests (xUnit) liegen in `src/NetProfileNext.Tests`:

```bat
dotnet test src/NetProfileNext.Tests/NetProfileNext.Tests.csproj
```

## Veröffentlichen (Release)

Versionsnummern: Die erste Stelle ändert sich nur bei großen Schritten nach Entscheidung des Maintainers, die zweite bei neuen Funktionen, die dritte bei Fehlerkorrekturen. Mit `build.cmd` bauen (erzeugt `dist\release` mit der versionierten x64-EXE und `SHA256SUMS.txt`; Releases enthalten nur die x64-Version), einen Abschnitt `## <version>` in [CHANGELOG.md](CHANGELOG.md) ergänzen, committen und pushen. Dann `bash release.sh` ausführen: Es taggt die Version und erstellt die Forgejo- und GitHub-Releases mit dem Changelog-Abschnitt als Text.

## Lizenz

NetProfileNext ist freie Software: Sie können es unter den Bedingungen der [GNU General Public License](LICENSE) weitergeben und/oder verändern, wie von der Free Software Foundation veröffentlicht, entweder Version 3 der Lizenz oder (nach Ihrer Wahl) eine spätere Version, mit einer zusätzlichen Erlaubnis für die mitgelieferten Microsoft-Bibliotheken ([LICENSE-EXCEPTION.md](LICENSE-EXCEPTION.md)). Es wird in der Hoffnung verbreitet, dass es nützlich sein wird, aber OHNE JEGLICHE GARANTIE; ohne sogar die implizite Garantie der MARKTGÄNGIGKEIT oder der EIGNUNG FÜR EINEN BESTIMMTEN ZWECK.

Copyright (C) 2026 Mirik

Basierend auf Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner (GPL-3.0-or-later).

Die veröffentlichte ausführbare Datei enthält die .NET-Laufzeit, das Windows App SDK und weitere Komponenten unter eigenen Lizenzen, aufgeführt in [THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md).

---

<p align="center">
  <a href="README.md">English version of this README</a>
</p>
