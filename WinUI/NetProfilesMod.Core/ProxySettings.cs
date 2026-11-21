using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace NetProfilesMod.Core;

/// <summary>Proxy server of a profile, split by protocol like the classic version.</summary>
public sealed class ProxyConfiguration
{
    public string Global = "", GlobalPort = "";
    public string Http = "", HttpPort = "", Https = "", HttpsPort = "", Ftp = "", FtpPort = "", Socks = "", SocksPort = "";

    public bool IsEmpty => Global == "" && Http == "" && Https == "" && Ftp == "" && Socks == "";

    public static ProxyConfiguration Parse(string address)
    {
        var c = new ProxyConfiguration();
        if (address.Length == 0)
            return c;
        if (!address.Contains('='))
        {
            string[] parts = address.Split(':');
            c.Global = parts[0];
            c.GlobalPort = parts.Length > 1 && parts[1].Length > 0 ? parts[1] : "80";
            return c;
        }
        foreach (string entry in address.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] kv = entry.Split('=', 2);
            if (kv.Length != 2)
                continue;
            string[] hostPort = kv[1].Split(':');
            string host = hostPort[0], port = hostPort.Length > 1 ? hostPort[1] : "";
            switch (kv[0].Trim().ToLowerInvariant())
            {
                case "http": c.Http = host; c.HttpPort = port.Length > 0 ? port : "80"; break;
                case "https": c.Https = host; c.HttpsPort = port.Length > 0 ? port : "443"; break;
                case "ftp": c.Ftp = host; c.FtpPort = port.Length > 0 ? port : "21"; break;
                case "socks": c.Socks = host; c.SocksPort = port.Length > 0 ? port : "0"; break;
            }
        }
        return c;
    }

    /// <summary>Format of the Windows setting ProxyServer.</summary>
    public string ToWindowsFormat()
    {
        if (Global != "")
            return Global + ":" + GlobalPort;
        var entries = new List<string>();
        if (Http != "") entries.Add("http=" + Http + ":" + HttpPort);
        if (Https != "") entries.Add("https=" + Https + ":" + HttpsPort);
        if (Ftp != "") entries.Add("ftp=" + Ftp + ":" + FtpPort);
        if (Socks != "") entries.Add("socks=" + Socks + ":" + SocksPort);
        return string.Join(";", entries);
    }
}

/// <summary>
/// Proxy settings of Windows. Since Windows 10 the active configuration is stored in "DefaultConnectionSettings",
/// therefore the settings are written to the registry and additionally applied with the WinINet API.
/// </summary>
public static class ProxySettings
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";

    public static void Apply(Profile profile)
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
        if (profile.UseProxy)
        {
            var proxy = ProxyConfiguration.Parse(profile.ProxyServer);
            if (!proxy.IsEmpty)
            {
                key.SetValue("ProxyEnable", 1, RegistryValueKind.DWord);
                key.SetValue("ProxyServer", proxy.ToWindowsFormat());
                string exceptions = profile.ProxyExceptions;
                if (profile.ProxyBypassLocal)
                    exceptions = exceptions.Length > 0 ? exceptions + ";<local>" : "<local>";
                if (exceptions.Length > 0)
                    key.SetValue("ProxyOverride", exceptions);
                else
                    key.DeleteValue("ProxyOverride", false);
            }
            else
            {
                key.SetValue("ProxyEnable", 0, RegistryValueKind.DWord);
                key.DeleteValue("ProxyServer", false);
                key.DeleteValue("ProxyOverride", false);
            }
        }
        if (profile.AutoConfigUrl.Length > 0)
            key.SetValue("AutoConfigURL", profile.AutoConfigUrl);
        else
            key.DeleteValue("AutoConfigURL", false);

        ApplyFromRegistry(
            Convert.ToInt32(key.GetValue("ProxyEnable", 0)) != 0,
            key.GetValue("ProxyServer", "")?.ToString() ?? "",
            key.GetValue("ProxyOverride", "")?.ToString() ?? "",
            key.GetValue("AutoConfigURL", "")?.ToString() ?? "");
    }

    [DllImport("wininet.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool InternetSetOption(IntPtr internet, int option, IntPtr buffer, int length);

    [DllImport("wininet.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool InternetQueryOption(IntPtr internet, int option, IntPtr buffer, ref int length);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PerConnOptionList
    {
        public int Size;
        public IntPtr Connection;
        public int OptionCount;
        public int OptionError;
        public IntPtr Options;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct PerConnOption
    {
        [FieldOffset(0)] public int Option;
        [FieldOffset(8)] public int IntValue;
        [FieldOffset(8)] public IntPtr StringValue;
        [FieldOffset(8)] public long FileTime;
    }

    private const int OptionRefresh = 37, OptionSettingsChanged = 39, OptionPerConnection = 75, OptionProxySettingsChanged = 95;
    private const int PerConnFlags = 1, PerConnProxyServer = 2, PerConnProxyBypass = 3, PerConnAutoConfigUrl = 4;
    private const int ProxyTypeDirect = 1, ProxyTypeProxy = 2, ProxyTypeAutoProxyUrl = 4, ProxyTypeAutoDetect = 8;

    private static int QueryFlags()
    {
        int optionSize = Marshal.SizeOf<PerConnOption>();
        IntPtr options = Marshal.AllocHGlobal(optionSize);
        IntPtr list = Marshal.AllocHGlobal(Marshal.SizeOf<PerConnOptionList>());
        try
        {
            Marshal.StructureToPtr(new PerConnOption { Option = PerConnFlags }, options, false);
            var l = new PerConnOptionList { Size = Marshal.SizeOf<PerConnOptionList>(), OptionCount = 1, Options = options };
            Marshal.StructureToPtr(l, list, false);
            int size = l.Size;
            return InternetQueryOption(IntPtr.Zero, OptionPerConnection, list, ref size)
                ? Marshal.PtrToStructure<PerConnOption>(options).IntValue : 0;
        }
        finally
        {
            Marshal.FreeHGlobal(list);
            Marshal.FreeHGlobal(options);
        }
    }

    private static void ApplyFromRegistry(bool proxyEnable, string proxyServer, string proxyOverride, string autoConfigUrl)
    {
        int flags = ProxyTypeDirect | (QueryFlags() & ProxyTypeAutoDetect);
        if (proxyEnable) flags |= ProxyTypeProxy;
        if (autoConfigUrl.Length > 0) flags |= ProxyTypeAutoProxyUrl;

        IntPtr[] strings = { Marshal.StringToHGlobalUni(proxyServer), Marshal.StringToHGlobalUni(proxyOverride), Marshal.StringToHGlobalUni(autoConfigUrl) };
        int optionSize = Marshal.SizeOf<PerConnOption>();
        IntPtr options = Marshal.AllocHGlobal(optionSize * 4);
        IntPtr list = Marshal.AllocHGlobal(Marshal.SizeOf<PerConnOptionList>());
        try
        {
            Marshal.StructureToPtr(new PerConnOption { Option = PerConnFlags, IntValue = flags }, options, false);
            int[] ids = { PerConnProxyServer, PerConnProxyBypass, PerConnAutoConfigUrl };
            for (int i = 0; i < 3; i++)
                Marshal.StructureToPtr(new PerConnOption { Option = ids[i], StringValue = strings[i] }, options + optionSize * (i + 1), false);
            var l = new PerConnOptionList { Size = Marshal.SizeOf<PerConnOptionList>(), OptionCount = 4, Options = options };
            Marshal.StructureToPtr(l, list, false);
            InternetSetOption(IntPtr.Zero, OptionPerConnection, list, l.Size);
            InternetSetOption(IntPtr.Zero, OptionProxySettingsChanged, IntPtr.Zero, 0);
            InternetSetOption(IntPtr.Zero, OptionSettingsChanged, IntPtr.Zero, 0);
            InternetSetOption(IntPtr.Zero, OptionRefresh, IntPtr.Zero, 0);
        }
        finally
        {
            Marshal.FreeHGlobal(list);
            Marshal.FreeHGlobal(options);
            foreach (var s in strings) Marshal.FreeHGlobal(s);
        }
    }
}