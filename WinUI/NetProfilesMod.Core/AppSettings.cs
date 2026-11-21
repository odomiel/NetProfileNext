using Microsoft.Win32;

namespace NetProfilesMod.Core;

/// <summary>Program settings, stored in the same INI file and with the same keys as the classic version.</summary>
public static class AppSettings
{
    private static string File => AppPaths.SettingsFile;

    private static bool Get(string key, bool defaultValue) => Ini.ReadBool(File, "Program", key, defaultValue);

    private static void Set(string key, bool value)
    {
        AppPaths.EnsureDataFolders();
        Ini.Write(File, "Program", key, value);
    }

    public static bool AskBeforeChangingResolution { get => Get("AskBeforeChangingResolution", true); set => Set("AskBeforeChangingResolution", value); }
    public static bool ConfirmAfterChangingResolution { get => Get("AskAfterChangingResolution", true); set => Set("AskAfterChangingResolution", value); }
    public static bool DoNotConfirmAutoActivate { get => Get("DoNotConfirmAutoActivate", false); set => Set("DoNotConfirmAutoActivate", value); }
    public static bool DoNotConfirmFirefoxRestart { get => Get("DoNotConfirmAutoRestartFirefox", false); set => Set("DoNotConfirmAutoRestartFirefox", value); }

    public static string LastActivatedProfile
    {
        get => Ini.Read(File, "Program", "Last Activated Profile");
        set { AppPaths.EnsureDataFolders(); Ini.Write(File, "Program", "Last Activated Profile", value); }
    }

    /// <summary>Drive letters mapped by the last activated profile (disconnected on the next activation).</summary>
    public static List<string> MappedDrives
    {
        get => Ini.Read(File, "Options", "Mapped Drives").Split('|', StringSplitOptions.RemoveEmptyEntries).ToList();
        set { AppPaths.EnsureDataFolders(); Ini.Write(File, "Options", "Mapped Drives", string.Join("|", value)); }
    }

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "Net Profiles mod (WinUI)";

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
                key.SetValue(RunValue, "\"" + AppPaths.LaunchExecutable + "\" --minimized");
            else
                key.DeleteValue(RunValue, false);
        }
    }
}