using System.Runtime.InteropServices;

namespace NetProfilesMod.Core;

/// <summary>Locations shared with the classic version of Net Profiles mod.</summary>
public static class AppPaths
{
    public const string ProgramName = "Net Profiles mod";

    public static string DataFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), ProgramName);

    /// <summary>Profiles are stored in subfolders named after the MAC address of the adapter (AA-BB-CC-DD-EE-FF).</summary>
    public static string ProfilesFolder { get; } = Path.Combine(DataFolder, "profiles");

    /// <summary>Program settings (INI file).</summary>
    public static string SettingsFile { get; } = Path.Combine(DataFolder, "netprofilesmod.ini");

    /// <summary>True if the program runs from the MSIX package. The executables in the package folder can't be started
    /// directly (autostart, elevation), their app execution aliases are used instead.</summary>
    public static bool IsPackaged { get; } = CheckPackaged();

    /// <summary>Command for starting the program (autostart).</summary>
    public static string LaunchExecutable { get; } =
        IsPackaged ? AliasPath("netprofilesmod-ui.exe") : Environment.ProcessPath ?? "";

    public static string HelperExecutable { get; } =
        IsPackaged ? AliasPath("netprofilesmod-helper.exe") : Path.Combine(AppContext.BaseDirectory, "NetProfilesMod.Helper.exe");

    /// <summary>Returns the profile path relative to the profiles folder (format expected by the service).</summary>
    public static string RelativeProfilePath(string profilePath)
    {
        string full = Path.GetFullPath(profilePath);
        if (!full.StartsWith(ProfilesFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The profile isn't located in the profiles folder.", nameof(profilePath));
        return full.Substring(ProfilesFolder.Length);
    }

    private static string AliasPath(string alias) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", alias);

    private const int APPMODEL_ERROR_NO_PACKAGE = 15700;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref int packageFullNameLength, char[]? packageFullName);

    private static bool CheckPackaged()
    {
        int length = 0;
        return GetCurrentPackageFullName(ref length, null) != APPMODEL_ERROR_NO_PACKAGE;
    }

    public static void EnsureDataFolders()
    {
        Directory.CreateDirectory(ProfilesFolder);
    }
}
