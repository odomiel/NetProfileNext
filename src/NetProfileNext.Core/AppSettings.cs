// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using Microsoft.Win32;

namespace NetProfileNext.Core;

/// <summary>Program settings, stored with the same keys as Net Profiles mod.</summary>
public static class AppSettings
{
    private static string File => AppPaths.SettingsFile;

    /// <summary>Normalizes a stored Language value to "de-DE"/"en-US" or "" (follow the Windows setting).
    /// The key is inherited from Net Profiles mod and can contain a file name like "de-de.xml".</summary>
    public static string NormalizeLanguage(string? value)
    {
        if (value != null)
        {
            if (value.StartsWith("de", StringComparison.OrdinalIgnoreCase))
                return "de-DE";
            if (value.StartsWith("en", StringComparison.OrdinalIgnoreCase))
                return "en-US";
        }
        return "";
    }

    private static bool Get(string key, bool defaultValue) => Ini.ReadBool(File, "Program", key, defaultValue);

    private static void Set(string key, bool value)
    {
        AppPaths.EnsureDataFolders();
        Ini.Write(File, "Program", key, value);
    }

    public static bool DoNotConfirmAutoActivate { get => Get("DoNotConfirmAutoActivate", false); set => Set("DoNotConfirmAutoActivate", value); }
    public static bool DoNotConfirmFirefoxRestart { get => Get("DoNotConfirmAutoRestartFirefox", false); set => Set("DoNotConfirmAutoRestartFirefox", value); }
    /// <summary>Collapsed groups of the profile list: "favorites" or the MAC address of an adapter.</summary>
    public static HashSet<string> CollapsedGroups
    {
        get => Ini.Read(File, "Program", "CollapsedGroups").Split('|', StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        set { AppPaths.EnsureDataFolders(); Ini.Write(File, "Program", "CollapsedGroups", string.Join("|", value)); }
    }

    /// <summary>Closing the window hides it, the program stays in the notification area (tray icon).</summary>
    public static bool CloseToTray { get => Get("CloseToTray", false); set => Set("CloseToTray", value); }

    public static string LastActivatedProfile
    {
        get => Ini.Read(File, "Program", "Last Activated Profile");
        set { AppPaths.EnsureDataFolders(); Ini.Write(File, "Program", "Last Activated Profile", value); }
    }

    /// <summary>Theme of the program: "Light", "Dark" or empty for the Windows setting.</summary>
    public static string Theme
    {
        get => Ini.Read(File, "Program", "Theme");
        set { AppPaths.EnsureDataFolders(); Ini.Write(File, "Program", "Theme", value); }
    }

    /// <summary>Language of the user interface: "de-DE", "en-US" or empty to follow the Windows setting.</summary>
    public static string Language
    {
        get => NormalizeLanguage(Ini.Read(File, "Program", "Language"));
        set { AppPaths.EnsureDataFolders(); Ini.Write(File, "Program", "Language", value); }
    }

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "NetProfileNext";

    public static bool StartWithWindows
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(RunValue) != null;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value)
                key.SetValue(RunValue, "\"" + AppPaths.Executable + "\" --minimized");
            else
                key.DeleteValue(RunValue, false);
        }
    }
}