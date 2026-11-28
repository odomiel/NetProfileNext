// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

namespace NetProfileNext.Core;

/// <summary>Settings of an imported profile that NetProfileNext doesn't support or couldn't take over.</summary>
[Flags]
public enum ImportNotes
{
    None = 0,
    ComputerName = 1,
    Workgroup = 2,
    MacSpoofing = 4,
    Hotkey = 8,
    /// <summary>Static configuration without IP address or subnet mask: TCP/IP is left unchanged.</summary>
    IncompleteIp = 16,
    MappedDrives = 32,
    Printer = 64,
    Wallpaper = 128,
    Resolution = 256,
}

/// <summary>
/// A profile read from another program. <paramref name="Source"/> identifies its adapter in that program: the
/// connection name (TCP/IP Manager) or the MAC address (Net Profiles); the user chooses the adapter when importing.
/// </summary>
public sealed record ImportedProfile(Profile Profile, string Source, ImportNotes Notes);
