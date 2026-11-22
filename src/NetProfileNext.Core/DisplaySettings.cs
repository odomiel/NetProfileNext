using System.Runtime.InteropServices;

namespace NetProfileNext.Core;

public readonly record struct DisplayMode(int Width, int Height, int BitsPerPixel = 0, int Frequency = 0)
{
    public override string ToString() => Width + Profile.ResolutionSeparator + Height;
}

/// <summary>Resolution of the primary display.</summary>
public static class DisplaySettings
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DevMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        public short SpecVersion, DriverVersion, Size, DriverExtra;
        public int Fields;
        public int PositionX, PositionY, DisplayOrientation, DisplayFixedOutput;
        public short Color, Duplex, YResolution, TTOption, Collate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string FormName;
        public short LogPixels;
        public int BitsPerPel, PelsWidth, PelsHeight, DisplayFlags, DisplayFrequency;
        public int IcmMethod, IcmIntent, MediaType, DitherType, Reserved1, Reserved2, PanningWidth, PanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettings(string? deviceName, int modeNum, ref DevMode devMode);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int ChangeDisplaySettings(ref DevMode devMode, int flags);

    private const int EnumCurrentSettings = -1;
    private const int DmBitsPerPel = 0x40000, DmPelsWidth = 0x80000, DmPelsHeight = 0x100000, DmDisplayFrequency = 0x400000;

    private static DevMode NewDevMode() => new() { DeviceName = "", FormName = "", Size = (short)Marshal.SizeOf<DevMode>() };

    public static DisplayMode GetCurrent()
    {
        var mode = NewDevMode();
        EnumDisplaySettings(null, EnumCurrentSettings, ref mode);
        return new DisplayMode(mode.PelsWidth, mode.PelsHeight, mode.BitsPerPel, mode.DisplayFrequency);
    }

    /// <summary>Available resolutions with 32 bits per pixel, at least 640 x 480.</summary>
    public static List<DisplayMode> GetResolutions()
    {
        var result = new SortedSet<(int, int)>();
        var mode = NewDevMode();
        for (int i = 0; EnumDisplaySettings(null, i, ref mode); i++)
        {
            if (mode.BitsPerPel == 32 && mode.PelsWidth >= 640 && mode.PelsHeight >= 480)
                result.Add((mode.PelsWidth, mode.PelsHeight));
        }
        var current = GetCurrent();
        result.Add((current.Width, current.Height));
        return result.Select(r => new DisplayMode(r.Item1, r.Item2)).ToList();
    }

    public static void SetResolution(DisplayMode target)
    {
        var mode = NewDevMode();
        EnumDisplaySettings(null, EnumCurrentSettings, ref mode);
        mode.PelsWidth = target.Width;
        mode.PelsHeight = target.Height;
        mode.Fields = DmPelsWidth | DmPelsHeight;
        if (target.BitsPerPixel > 0)
        {
            mode.BitsPerPel = target.BitsPerPixel;
            mode.DisplayFrequency = target.Frequency;
            mode.Fields |= DmBitsPerPel | DmDisplayFrequency;
        }
        int result = ChangeDisplaySettings(ref mode, 0);
        if (result != 0)
            throw new InvalidOperationException("The resolution " + target + " can't be set (error " + result + ").");
    }
}