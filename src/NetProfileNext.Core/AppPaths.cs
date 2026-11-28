// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

namespace NetProfileNext.Core;

/// <summary>Locations of the profiles and settings (shared by all users of the computer).</summary>
public static class AppPaths
{
    public const string ProgramName = "NetProfileNext";

    /// <summary>Data folder of Net Profiles mod, the predecessor of NetProfileNext (same file formats).</summary>
    private const string LegacyProgramName = "Net Profiles mod";

    public static string DataFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), ProgramName);

    /// <summary>Profiles are stored in subfolders named after the MAC address of the adapter (AA-BB-CC-DD-EE-FF).</summary>
    public static string ProfilesFolder { get; } = Path.Combine(DataFolder, "profiles");

    /// <summary>Program settings (INI file).</summary>
    public static string SettingsFile { get; } = Path.Combine(DataFolder, "netprofilenext.ini");

    /// <summary>The program itself, it also performs the operations that require administrator rights (see Program.cs).</summary>
    public static string Executable { get; } = Environment.ProcessPath ?? "";

    /// <summary>Returns the profile path relative to the profiles folder.</summary>
    public static string RelativeProfilePath(string profilePath)
    {
        string full = Path.GetFullPath(profilePath);
        if (!full.StartsWith(ProfilesFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The profile isn't located in the profiles folder.", nameof(profilePath));
        return full.Substring(ProfilesFolder.Length);
    }

    /// <summary>Creates the data folder. On the first start the profiles and settings of Net Profiles mod are copied.</summary>
    public static void EnsureDataFolders()
    {
        if (Directory.Exists(ProfilesFolder))
            return;
        Directory.CreateDirectory(ProfilesFolder);
        string legacy = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), LegacyProgramName);
        try
        {
            string legacyProfiles = Path.Combine(legacy, "profiles");
            if (Directory.Exists(legacyProfiles))
            {
                foreach (string folder in Directory.GetDirectories(legacyProfiles))
                {
                    string target = Path.Combine(ProfilesFolder, Path.GetFileName(folder));
                    Directory.CreateDirectory(target);
                    foreach (string file in Directory.GetFiles(folder, "*.ini"))
                        File.Copy(file, Path.Combine(target, Path.GetFileName(file)), false);
                }
            }
            string legacySettings = Path.Combine(legacy, "netprofilesmod.ini");
            if (File.Exists(legacySettings))
                File.Copy(legacySettings, SettingsFile, false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The old profiles stay where they are, they can be copied manually
        }
    }
}