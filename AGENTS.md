# AGENTS.md

This file provides guidance to AI coding agents (Vibe, Claude Code, Copilot, ...) when working with code in this repository.

NetProfileNext saves network settings (TCP/IP, proxy for Windows/Firefox, programs to run) in profiles and applies them
with one click; profiles can activate automatically when a given wireless network (SSID) connects. C# / WinUI 3 /
Windows App SDK 2.7 / .NET 10, Windows 11 is the target (Windows 10 is nice to have). It is the successor of the VB.NET
program "Net Profiles mod" (removed from the tree, still in the git history) and keeps its file formats.
Repository: https://forgejo.mydir.ipv64.net/forgejouser/NetProfileNext — push via SSH
(`ssh://git@erebor.mittelerde.de:2222/forgejouser/NetProfileNext.git`), never HTTPS. User-facing texts, CHANGELOG and
release notes are German; code, comments and commit messages English.

### Public GitHub mirror (https://github.com/odomiel/NetProfileNext)
- The default branch is `main` on both servers.
- Forgejo push mirror over SSH (deploy key with write access on GitHub, interval 8h + sync on commit); it mirrors code
  and tags only. Never write to the GitHub repo directly; GitHub releases come from `release.sh` step 6
  (fine-grained token in `~/.config/github/token`, never print it or pass it as an argument).
- The history was rewritten on 2026-11-28 (git-filter-repo): author/committer `Mirik
  <46353985+odomiel@users.noreply.github.com>` (git identity on this VM), the Forgejo URL replaced by the GitHub URL,
  third-party code without clear license removed (`3rd Party/`, `ManagedWifi/`, `AppModule.NamedPipes/`,
  `AppModule.InterProcessComm/`, pipe testers). Backup of the old history: `Z:\netprofilesmod-vor-rewrite.bundle`.
  Never commit the private e-mail address, Forgejo/erebor host names or credentials (the release.sh defaults derive
  them from `origin`).
- Licensing: GPL-3.0-or-later (`LICENSE`) + section 7 permission for the bundled Microsoft libraries
  (`LICENSE-EXCEPTION.md`); `THIRD_PARTY_LICENSES.md` + `licenses/` (verbatim texts from the NuGet packages, embedded
  in the EXE and shown by About → "Lizenzen"). Update both when a bundled package or its version changes. New source
  files get the 5-line copyright/SPDX header.

## Build and release

```bat
build.cmd                           :: clean build -> dist\NetProfileNext-<version>.exe (x64, single file, self-contained)
                                    ::   plus dist\release\NetProfileNext-<version>.exe + SHA256SUMS.txt
build.cmd -Architecture x64,arm64   :: additionally dist\arm64\NetProfileNext-<version>.exe (never released)
bash release.sh --dry-run           :: checks files, clean tree, HEAD pushed, API login; prints the release text
bash release.sh                     :: tag vX.Y.Z + Forgejo and GitHub release with the "## X.Y.Z" section of CHANGELOG.md
bash release.sh --force             :: existing release: update text, replace assets, drop assets no longer listed
dotnet build src/NetProfileNext/NetProfileNext.csproj -c Debug -p:Platform=x64   :: quick compile check (untrimmed)
```

- A build takes 3–10 min (it deletes `bin`/`obj` first, see pitfalls); run it in the background. From PowerShell use the
  full path: `cmd /c "cd /d Z:\netprofilesmod && Z:\netprofilesmod\build.cmd"` (plain `cmd /c build.cmd` isn't found).
  Many ILLink trim warnings (IL2026, IL2104) are normal.
- Raise the version before rebuilding once a build has been handed to the user, even if it was never released.
- The first start of a new or renamed single-file EXE extracts it to `%TEMP%\.net\<exe name>\` and takes 10–15 s.
- Versions (`<Version>` in both csproj files, user rules): first number only on the user's instruction, second for
  new functions (third resets to 0), third for bug fixes and removals. CHANGELOG gets the `## X.Y.Z` section (one line
  per paragraph, Forgejo renders single line breaks) with a `**Download:**` line. Release only when the user asks.
- Releases contain only the x64 EXE, named `NetProfileNext-<version>.exe`, plus `SHA256SUMS.txt`.
- `release.sh` works like the release scripts of the user's other projects: tag via SSH, release via REST API on
  port 3053 of the SSH host, credentials from `FORGEJO_CRED` or `~/.git-credentials`, TLS checked against
  `~/.config/scidc/forgejo-ca.pem` (or `--insecure`). Both files exist on this VM; never read or print the credentials.

Unit tests: `src/NetProfileNext.Tests` (xUnit), run with `dotnet test src/NetProfileNext.Tests/NetProfileNext.Tests.csproj`. Verification of the UI is done by launching the EXE and driving it with UI Automation from PowerShell
scripts (AutomationIds such as `NameBox`, `AdapterBox`, `MoreButton`, `StatusInfoBar`), with throwaway C# consoles that
reference `NetProfileNext.Core`, and by calling `NetProfileNext.exe --elevated --error-file <f> applyip <rel> <mac>`
without admin rights (expected "SetWINSServer failed with error 91" = WMI works; `<rel>` starts with a backslash,
`\<MAC>\<guid>.ini`, and the profile needs `[TCP/IP Settings] DHCP=1`). Make sure the shell isn't
elevated first, otherwise the profile is really applied.

### Updating dependencies
- Check with `dotnet list <csproj> package --outdated --include-transitive` (also `--vulnerable`) and the .NET release
  index. The EXE bundles the .NET runtime, so a .NET security update needs a newer SDK (installed by the user), a
  rebuild and a release; NuGet's vulnerability check doesn't report it.
- Stay on .NET 10 (LTS): `System.Management` 10.0.x, not 11.x. WebView2, BuildTools.MSIX and Microsoft.Windows.SDK.NET
  follow the Windows App SDK or the .NET SDK, don't pin them.
- Update the versions in `THIRD_PARTY_LICENSES.md` and compare the texts in `licenses/` with the new packages in
  `~/.nuget/packages` (.NET texts: `microsoft.netcore.app.runtime.win-x64`); copy changed files verbatim.
- `ABHAENGIGKEITEN.md` is generated by a script of the user (excluded from git), don't edit it.

## Architecture

- `src/NetProfileNext.Core`: all logic, no UI. `ProfileApplier` runs the activation steps (TCP/IP, Internet,
  programs) and talks to the UI through `IApplyInteraction` (confirmations with countdown). A failing step doesn't stop
  the activation: its exception becomes a warning, which `MainPage.ReportWarning` localizes for known types. `ProfileStore`
  loads/saves/deletes profiles, writing directly and falling back to `ElevatedHelper` when access is denied.
- `src/NetProfileNext`: the WinUI app. `Program.cs` replaces the XAML-generated `Main` (`DISABLE_XAML_GENERATED_MAIN`):
  `--elevated --error-file <file> applyip|save|delete ...` runs one privileged operation without UI; otherwise the app
  starts. `ElevatedHelper` launches the same EXE with `runas` (UAC cancel = error 1223 → false; exit code 2 of
  `applyip` = `NoDhcpLeaseException`, any other non-zero code throws the text of the error file). Elevated commands
  only touch files inside the profiles folder (`AppPaths.RelativeProfilePath`, `ProfileStore.CheckProfilePath`).
- `MainPage` is cached and exposed as `MainPage.Current`; `ActivateAsync` returns an `ActivationResult` that the tray
  icon shows as notification while the window is hidden.
- Strings are MRT Core `.resw` in `Strings/en-US` and `Strings/de-DE` (keep keys in sync), bound via `x:Uid` or
  `Loc.Get`/`Loc.Format`.

### Data on disk (compatible with Net Profiles mod)
- Profiles: `C:\ProgramData\NetProfileNext\profiles\<MAC with dashes>\<guid>.ini`, settings:
  `C:\ProgramData\NetProfileNext\netprofilenext.ini` (`[Program]`). `AppPaths.EnsureDataFolders` copies the data of
  `C:\ProgramData\Net Profiles mod` once, when the new folder doesn't exist yet.
- INI keys in `Profile.cs`/`AppSettings.cs` are those of Net Profiles mod plus `[General] Favorite` and the settings
  `Theme`, `CloseToTray`, `CollapsedGroups`; credentials of programs use the substitution cipher in `Obfuscation.cs` (not encryption).
  INI access goes through the Win32 `*PrivateProfileString*` APIs (`Ini.cs`, ANSI files).

### Features spread over several files
- Imports share `ImportedProfile` (`Source` = connection name or MAC) and `MainPage.ImportAsync` (adapter assignment
  dialog, skips names that already exist for the adapter):
  - TCP/IP Manager: `TcpIpManagerImport` parses `netprfs.cfg` (Latin-1, blocks after `// NetworkProfile`);
    sample file in `Daten/bin/` (user data, git-ignored).
  - Net Profiles / Net Profiles mod: `NetProfilesImport` reads all `*.ini` with `[General] Name` below a folder; the MAC
    comes from the folder name.
  - NetProfileNext ZIP: `ProfileArchive` writes `<MAC>/<guid>.ini` entries; reading extracts to a temp folder and uses
    `NetProfilesImport`.
- Favorites: `MainPage.LoadProfiles` puts them in a first group (with the adapter name in the detail line) and leaves
  them out of their adapter group.
- Collapsible groups: the group header is a button (`GroupHeader_Click`); collapsed keys (`favorites` or the MAC)
  are stored in the setting `CollapsedGroups`; a collapsed `ProfileGroupView` keeps its header but has no items
  (`ProfileCount` holds the real number, `Count` is the list count).
- Adapter headers show the live settings of the adapter (`ProfileGroupView.DescribeAdapter` via
  `NetworkAdapters.GetCurrentSettings`); `MainPage` reloads the list 2 s after `NetworkChange.NetworkAddressChanged`.
- Tray icon (`TrayIcon.cs`, setting `CloseToTray`): `Shell_NotifyIcon` + Win32 popup menu; messages arrive by
  subclassing the main window (`SetWindowSubclass`, callback WM_APP+1). `MainWindow` hides on `AppWindow.Closing`;
  `--minimized` (autostart) starts hidden when the tray is enabled.
- Icon: `tools/render-icon.ps1` draws it from vector shapes (GDI+, design grid 256) and writes
  `src/NetProfileNext/Assets/NetProfileNext.ico` with PNG entries 16–256 px; edit the script, never the ICO.
- Theme: `MainWindow.ApplyTheme` sets the root frame and `AppWindow.TitleBar.PreferredTheme`; `ContentDialog`s don't
  inherit it, `CreateDialog` sets `RequestedTheme = ActualTheme`.

### Windows 11 behaviours the code depends on
- Proxy is applied only through WinINet per-connection options (`ProxySettings.cs`), which update
  `DefaultConnectionSettings` and the classic registry values. `PerConnOption` uses x64 offsets.
- Gateways can't be removed with WMI `SetGateways` (error 71 under DHCP): `TcpIpSettings.RemoveManualDefaultRoutes`
  deletes manual default routes with the IP Helper API (DHCP switch, static profile without gateway).
- WMI `EnableDHCP` also leaves the static address active, so without a DHCP server Windows never falls back to
  169.254.x.x: `RemoveManualAddresses` deletes it. `RenewDHCPLease` blocks for about a minute without a server, therefore
  it runs on a thread pool thread with a limit of 10 s (`DhcpLeaseTimeout`).
- Since 24H2 the connected SSID requires location access; wlanapi otherwise returns ERROR_ACCESS_DENIED (`Wlan.AccessDenied`).
- Firefox: default profile from the `[Install...]` section of `profiles.ini`; it is killed and restarted with
  crash-session restore so all windows come back. The homepage applies only to Firefox (no IE on Windows 11).

## Pitfalls (all found the hard way)

- Single file + trimming (`TrimMode=partial`, ~37 MB): reference only `Microsoft.WindowsAppSDK.WinUI` (the metapackage
  adds ~50 MB AI/ML); `EnableMsixTooling=true` is required for the embedded resources.pri; the csproj also bundles
  `resources.pri` so renamed EXEs start; `BuiltInComInteropSupport=true` for WMI; `System.Management`,
  `Microsoft.WinUI`, `WinRT.Runtime` are `TrimmerRootAssembly` (trimming the latter two crashes XAML natively);
  only `x:Bind`, no `{Binding}`/`DisplayMemberPath`.
- Never publish incrementally after adding a dependency: a reused trimmed output once lacked
  `System.IO.Compression.ZipFile`. Some framework exceptions have empty messages in the trimmed EXE (`Describe(ex)`).
- WinRT `FolderPicker` crashes the trimmed EXE and the Windows App SDK picker can't be activated in the single file:
  use `FolderDialog` (COM `IFileOpenDialog` on its own STA thread). WinRT `FileOpenPicker`/`FileSavePicker` work.
- Native XAML crashes leave no entry in `%TEMP%\NetProfileNext-crash.log`; check the Application event log.
- In the editor a `StackPanel` with `MaxWidth` + `Stretch` in a `ScrollViewer` is laid out off-center: use a grid
  column with `MaxWidth`.

## Working in this environment

- Z: is a VirtualBox shared folder with Mark-of-the-Web leftovers (`*:Zone.Identifier`, git-ignored). The old folders
  `3rd Party`, `Service`, `Net Profiles mod`, … contain only such leftovers; they can't be deleted from here.
- The Write/Edit tools may refuse files in the project: write to the scratchpad and copy, or edit with Python
  (`io.open(..., newline="")`, keep CRLF and the file's BOM). In PowerShell double-quoted strings „ and “ act as
  quotes and corrupt German text; PowerShell 5.1 needs a BOM for scripts with umlauts; PowerShell variable names are
  case-insensitive (`$s` overwrites `$S`). Large Bash heredocs can fail.
- Source files use CRLF (`release.sh` LF via `.gitattributes`); use `sed -b` with sed.
- Testing on this VM: back up `C:\ProgramData\NetProfileNext` (profiles and settings) and restore it afterwards; never
  activate profiles that change the IP of the VM's only adapter (it cuts the connection), the user tests real IP
  changes; check for a running NetProfileNext before starting or killing one; use profiles with
  "TCP/IP unchanged" and a program such as notepad. Tray menu: post WM_APP+1 (lParam WM_LBUTTONUP) to the window and
  choose with arrow keys (UI Automation sees no menu items).
- `dist`, `bin`, `obj`, `Daten`, `fehler` (user screenshots) and `CLAUDE.md` are git-ignored; `prototype/` (WPF-UI
  experiment, not pursued: WinUI stays) and `ABHAENGIGKEITEN.md` are excluded in `.git/info/exclude`.
