// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using System.Runtime.InteropServices;

namespace NetProfileNext.Core;

/// <summary>Proxy server of a profile, split by protocol like Net Profiles mod.</summary>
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
/// Proxy settings of Windows, applied with the WinINet API (it stores them in "DefaultConnectionSettings", which
/// Windows 11 uses, and in the classic registry values).
/// </summary>
public static class ProxySettings
{
    /// <summary>Applies the proxy of the profile; without "use proxy server" the proxy is turned off.</summary>
    public static void Apply(Profile profile)
    {
        bool enable = false;
        string server = "", bypass = "";
        if (profile.UseProxy)
        {
            var proxy = ProxyConfiguration.Parse(profile.ProxyServer);
            if (!proxy.IsEmpty)
            {
                enable = true;
                server = proxy.ToWindowsFormat();
                bypass = profile.ProxyExceptions;
                if (profile.ProxyBypassLocal)
                    bypass = bypass.Length > 0 ? bypass + ";<local>" : "<local>";
            }
        }
        SetOptions(enable, server, bypass, profile.AutoConfigUrl.Trim());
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

    private static void SetOptions(bool proxyEnable, string proxyServer, string proxyOverride, string autoConfigUrl)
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
            if (!InternetSetOption(IntPtr.Zero, OptionPerConnection, list, l.Size))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "The proxy settings can't be applied.");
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