using System.Runtime.InteropServices;

namespace NetProfilesMod.Core;

/// <summary>
/// Access to INI files with the Win32 functions also used by the classic version, so both versions use exactly the
/// same file format.
/// </summary>
public static class Ini
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetPrivateProfileString(string? section, string? key, string defaultValue, char[] buffer, int size, string fileName);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool WritePrivateProfileString(string section, string? key, string? value, string fileName);

    private const int BufferSize = 32768;

    public static string Read(string file, string section, string key, string defaultValue = "")
    {
        var buffer = new char[BufferSize];
        int length = GetPrivateProfileString(section, key, defaultValue, buffer, buffer.Length, file);
        return new string(buffer, 0, length);
    }

    public static bool ReadBool(string file, string section, string key, bool defaultValue = false)
        => bool.TryParse(Read(file, section, key, defaultValue.ToString()), out bool value) ? value : defaultValue;

    /// <summary>Returns the key names of a section.</summary>
    public static List<string> ReadKeys(string file, string section)
    {
        var buffer = new char[BufferSize];
        int length = GetPrivateProfileString(section, null, "", buffer, buffer.Length, file);
        return new string(buffer, 0, length).Split('\0', StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    public static void Write(string file, string section, string key, string value)
    {
        if (!WritePrivateProfileString(section, key, value, file))
            throw new IOException($"The INI file '{file}' can't be written.", Marshal.GetHRForLastWin32Error());
    }

    public static void Write(string file, string section, string key, bool value) => Write(file, section, key, value.ToString());

    public static void DeleteSection(string file, string section) => WritePrivateProfileString(section, null, null, file);
}
