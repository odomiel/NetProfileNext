# Third-party licenses

The released executable `NetProfileNext-<version>.exe` is a single self-contained file. Besides NetProfileNext
itself (GNU GPL version 3 or later with an additional permission, see [LICENSE](LICENSE) and
[LICENSE-EXCEPTION.md](LICENSE-EXCEPTION.md)) it contains the components listed below, each under its own license.
The complete license and notice texts are in the folder [licenses](licenses); they are also included in the
executable ("..." menu > "Info" > "Licenses").

| Component | Version | License | Texts |
|---|---|---|---|
| .NET runtime and libraries (incl. System.Management, System.CodeDom) | 10.0.15 | MIT | `dotnet-LICENSE.txt`, `dotnet-THIRD-PARTY-NOTICES.txt` |
| Windows App SDK: WinUI 3, Foundation, Base, InteractiveExperiences | 2.7.0 | Microsoft Software License Terms (redistributable code) | `WindowsAppSDK-LICENSE.txt`, `WindowsAppSDK-NOTICE-Base.txt`, `WindowsAppSDK-NOTICE-WinUI.txt` |
| Microsoft Edge WebView2 SDK (dependency of WinUI 3) | 1.0.3719.77 | BSD-style license of Microsoft | `WebView2-LICENSE.txt`, `WebView2-NOTICE.txt` |
| C#/WinRT runtime (WinRT.Runtime) | 2.2.0 | MIT | `CsWinRT-LICENSE.txt` |
| Windows SDK projection for .NET (Microsoft.Windows.SDK.NET) | 10.0.19041.57 | Microsoft Windows SDK license terms (redistributable) | https://aka.ms/WinSDKLicenseURL |

Notes:

- The Windows App SDK and the Windows SDK projection are proprietary, redistributable Microsoft components. They are
  part of the Windows platform and only serve to run NetProfileNext on Windows; the additional permission in
  [LICENSE-EXCEPTION.md](LICENSE-EXCEPTION.md) allows conveying NetProfileNext together with them. Their source code
  is not part of the Corresponding Source of NetProfileNext.
- Microsoft makes the source code of open source components contained in its products available at
  https://3rdpartysource.microsoft.com (see the NOTICE files).
- The program icon was drawn for NetProfileNext (`tools/render-icon.ps1`) after the motif of the Net Profiles mod
  icon and is part of NetProfileNext.
