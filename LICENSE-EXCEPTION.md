# Additional permission under GNU GPL version 3 section 7

NetProfileNext is licensed under the GNU General Public License, version 3 or (at your option) any later version
(see [LICENSE](LICENSE)). In addition, the following permission applies:

> If you modify this Program, or any covered work, by linking or combining it with the Microsoft Windows App SDK,
> the Microsoft .NET runtime and libraries, the Microsoft Windows SDK projections for .NET, C#/WinRT or the Microsoft
> Edge WebView2 SDK (or modified versions of those libraries), containing parts covered by the terms of their
> respective licenses, the licensors of this Program grant you additional permission to convey the resulting work.
> Corresponding Source for a non-source form of such a combination shall not include the source code for the parts
> of those libraries used as well as that of the covered work.

## Why

The released executable is a single self-contained file. Besides the program it contains the .NET runtime and the
Windows App SDK (WinUI 3), which are needed to run it without installation. Parts of the Windows App SDK and the
Windows SDK projection are distributed by Microsoft under proprietary, redistributable license terms (see
[THIRD_PARTY_LICENSES.md](THIRD_PARTY_LICENSES.md)). These libraries are part of the Windows platform and serve only
to run the program on Windows; this permission states explicitly that conveying the program together with them is
allowed.

## Scope

The permission is granted by the authors of NetProfileNext for their contributions. NetProfileNext is based on
Net Profiles mod (Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner), which is licensed
under the GNU GPL version 3 or later without this permission. NetProfileNext is a new implementation in C#/WinUI 3;
it keeps the file formats and behaviour of Net Profiles mod.

If you modify NetProfileNext, you may extend this permission to your own modifications, but you are not obligated to
do so. If you do not wish to do so, delete this permission statement from your version.
