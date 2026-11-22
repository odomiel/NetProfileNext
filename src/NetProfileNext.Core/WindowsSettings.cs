using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace NetProfileNext.Core;

/// <summary>Settings of Windows changed by profiles (no administrator rights required).</summary>
public static partial class WindowsSettings
{
    // ---------------------------------------------------------------- default printer

    [LibraryImport("winspool.drv", EntryPoint = "SetDefaultPrinterW", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetDefaultPrinterNative(string printer);

    public static List<string> GetPrinters()
    {
        using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_Printer");
        return searcher.Get().Cast<ManagementObject>().Select(p => (string)p["Name"]).OrderBy(n => n).ToList();
    }

    public static string GetDefaultPrinter()
    {
        using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_Printer WHERE Default = TRUE");
        return searcher.Get().Cast<ManagementObject>().Select(p => (string)p["Name"]).FirstOrDefault() ?? "";
    }

    public static void SetDefaultPrinter(string printer)
    {
        // Windows 10/11 manage the default printer automatically and would override the printer of the profile
        using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows NT\CurrentVersion\Windows", true))
            key?.SetValue("LegacyDefaultPrinterMode", 1, RegistryValueKind.DWord);
        if (!SetDefaultPrinterNative(printer))
            throw new InvalidOperationException("The printer '" + printer + "' can't be set as default printer.");
    }

    // ---------------------------------------------------------------- mapped drives

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NetResource
    {
        public int Scope, Type, DisplayType, Usage;
        public string? LocalName, RemoteName, Comment, Provider;
    }

    [DllImport("mpr.dll", CharSet = CharSet.Unicode)]
    private static extern int WNetAddConnection2(ref NetResource resource, string? password, string? userName, int flags);

    [DllImport("mpr.dll", CharSet = CharSet.Unicode)]
    private static extern int WNetCancelConnection2(string name, int flags, bool force);

    private const int ConnectUpdateProfile = 0x1;

    public static int ConnectDrive(MappedDrive drive)
    {
        var resource = new NetResource { Type = 1 /* RESOURCETYPE_DISK */, LocalName = drive.Letter, RemoteName = drive.RemotePath };
        return WNetAddConnection2(ref resource, drive.Password.Length > 0 ? drive.Password : null,
            drive.UserName.Length > 0 ? drive.UserName : null, ConnectUpdateProfile);
    }

    public static void DisconnectDrive(string letter) => WNetCancelConnection2(letter, ConnectUpdateProfile, true);

    // ---------------------------------------------------------------- wallpaper

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SystemParametersInfo(int action, int param, string value, int flags);

    public static void SetWallpaper(string file)
    {
        const int SPI_SETDESKWALLPAPER = 20, SPIF_UPDATEINIFILE = 1, SPIF_SENDWININICHANGE = 2;
        // Windows 10/11 support JPG, PNG and BMP files directly
        if (!SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, file, SPIF_UPDATEINIFILE | SPIF_SENDWININICHANGE))
            throw new InvalidOperationException("The wallpaper can't be changed.");
    }

    // ---------------------------------------------------------------- programs

    public static void StartProgram(ProgramToRun program)
    {
        var start = new ProcessStartInfo(program.FileName, program.Arguments)
        {
            WorkingDirectory = Path.GetDirectoryName(program.FileName) ?? "",
            WindowStyle = program.WindowStyle switch
            {
                ProgramWindowStyle.Minimized => ProcessWindowStyle.Minimized,
                ProgramWindowStyle.Maximized => ProcessWindowStyle.Maximized,
                ProgramWindowStyle.Hidden => ProcessWindowStyle.Hidden,
                _ => ProcessWindowStyle.Normal,
            },
        };
        if (program.UserName.Length > 0)
        {
            // Starting as another user requires UseShellExecute = false, the window style has no effect then
            start.UseShellExecute = false;
            start.UserName = program.UserName;
            start.PasswordInClearText = program.Password;
            start.Domain = program.Domain;
        }
        else
        {
            start.UseShellExecute = true;
        }
        Process.Start(start)?.Dispose();
    }

    // ---------------------------------------------------------------- homepage

    public static void SetHomepage(string url)
    {
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Internet Explorer\Main");
        key.SetValue("Start Page", url);
    }
}