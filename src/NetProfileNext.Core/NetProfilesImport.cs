// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using System.Text.RegularExpressions;

namespace NetProfileNext.Core;

/// <summary>
/// Reads the profiles of Net Profiles and Net Profiles mod: one INI file per profile (the format NetProfileNext still
/// uses), stored in a folder named after the MAC address of the adapter (AA-BB-CC-DD-EE-FF). The chosen folder is
/// searched with all subfolders, so the data folder, its "profiles" folder or a backup can be imported.
/// </summary>
public static partial class NetProfilesImport
{
    [GeneratedRegex("^([0-9A-Fa-f]{2}-){5}[0-9A-Fa-f]{2}$")]
    private static partial Regex MacFolder();

    public static List<ImportedProfile> Read(string folder)
    {
        var result = new List<ImportedProfile>();
        foreach (string file in Directory.EnumerateFiles(folder, "*.ini", SearchOption.AllDirectories).Order(StringComparer.OrdinalIgnoreCase))
        {
            // Other INI files (program settings) have no [General] section with a profile name
            if (Ini.Read(file, "General", "Name").Length == 0)
                continue;
            var profile = Profile.Load(file);
            string folderName = Path.GetFileName(Path.GetDirectoryName(file)) ?? "";
            string mac = MacFolder().IsMatch(folderName) ? folderName.Replace('-', ':').ToUpperInvariant() : "";
            profile.FilePath = "";
            profile.AdapterMac = "";

            var notes = ImportNotes.None;
            if (Ini.ReadKeys(file, "Mapped Drives").Count > 0) notes |= ImportNotes.MappedDrives;
            if (Ini.Read(file, "Printer", "Default").Length > 0) notes |= ImportNotes.Printer;
            if (Ini.Read(file, "Desktop", "Wallpaper").Length > 0) notes |= ImportNotes.Wallpaper;
            if (Ini.Read(file, "Desktop", "ScreenResolution").Length > 0) notes |= ImportNotes.Resolution;
            result.Add(new ImportedProfile(profile, mac, notes));
        }
        return result;
    }
}
