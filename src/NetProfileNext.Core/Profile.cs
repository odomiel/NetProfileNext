// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

namespace NetProfileNext.Core;

public enum ProgramWindowStyle { Normal, Minimized, Maximized, Hidden }


public sealed class ProgramToRun
{
    public string FileName { get; set; } = "";
    public string Arguments { get; set; } = "";
    public ProgramWindowStyle WindowStyle { get; set; } = ProgramWindowStyle.Normal;
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
    public string Domain { get; set; } = "";

    public ProgramToRun Clone() => (ProgramToRun)MemberwiseClone();
}

/// <summary>A network profile, stored as INI file in a subfolder of the profiles folder named after the adapter.</summary>
public sealed class Profile
{
    /// <summary>Full path of the profile file, empty for a new profile.</summary>
    public string FilePath { get; set; } = "";

    /// <summary>MAC address of the adapter (AA:BB:CC:DD:EE:FF).</summary>
    public string AdapterMac { get; set; } = "";

    public string Name { get; set; } = "";

    /// <summary>Favorites are listed first and in the menu of the tray icon.</summary>
    public bool IsFavorite { get; set; }

    // TCP/IP
    public bool Dhcp { get; set; }
    public string IpAddress { get; set; } = "";
    public string SubnetMask { get; set; } = "";
    public string Gateway { get; set; } = "";
    public string DnsServer { get; set; } = "";
    public string AlternateDnsServer { get; set; } = "";
    public string WinsServer { get; set; } = "";
    public string DnsSuffix { get; set; } = "";


    // Internet
    public bool UseProxy { get; set; }
    /// <summary>"host:port" or "http=host:port;https=host:port;..."</summary>
    public string ProxyServer { get; set; } = "";
    public string ProxyExceptions { get; set; } = "";
    public bool ProxyBypassLocal { get; set; }
    public string AutoConfigUrl { get; set; } = "";
    public string Homepage { get; set; } = "";
    /// <summary>Apply the proxy settings to Windows (stored with the INI key of Net Profiles mod).</summary>
    public bool ApplyToWindows { get; set; }
    public bool ApplyToFirefox { get; set; }

    public List<ProgramToRun> Programs { get; set; } = new();


    /// <summary>The profile is activated automatically if this wireless network is connected.</summary>
    public string AutoActivateSsid { get; set; } = "";

    public bool HasTcpIpSettings => Dhcp || (IpAddress.Length > 0 && SubnetMask.Length > 0);

    public string AdapterFolderName => AdapterMac.Replace(':', '-');

    public static Profile Load(string file)
    {
        var p = new Profile
        {
            FilePath = file,
            AdapterMac = (Path.GetFileName(Path.GetDirectoryName(file)) ?? "").Replace('-', ':'),
            Name = Ini.Read(file, "General", "Name", "[No Name]"),
            IsFavorite = Ini.Read(file, "General", "Favorite", "0") == "1",
            Dhcp = Ini.Read(file, "TCP/IP Settings", "DHCP", "0") == "1",
            IpAddress = Ini.Read(file, "TCP/IP Settings", "IP Address"),
            SubnetMask = Ini.Read(file, "TCP/IP Settings", "Subnet Mask"),
            Gateway = Ini.Read(file, "TCP/IP Settings", "Default Gateway"),
            DnsServer = Ini.Read(file, "TCP/IP Settings", "DNS Server"),
            AlternateDnsServer = Ini.Read(file, "TCP/IP Settings", "Alternate DNS Server"),
            WinsServer = Ini.Read(file, "TCP/IP Settings", "WINS Server"),
            DnsSuffix = Ini.Read(file, "TCP/IP Settings", "DNS Suffix"),
            UseProxy = Ini.Read(file, "Internet Settings", "UseProxySettings", "0") == "1",
            ProxyServer = Ini.Read(file, "Internet Settings", "ProxyServerAddress"),
            ProxyExceptions = Ini.Read(file, "Internet Settings", "ProxyExceptions"),
            ProxyBypassLocal = Ini.ReadBool(file, "Internet Settings", "ProxyBypass"),
            AutoConfigUrl = Ini.Read(file, "Internet Settings", "AutoConfigAddress"),
            Homepage = Ini.Read(file, "Internet Settings", "DefaultHomepage"),
            ApplyToWindows = Ini.ReadBool(file, "Internet Settings", "InternetExplorer"),
            ApplyToFirefox = Ini.ReadBool(file, "Internet Settings", "Firefox"),
            AutoActivateSsid = Ini.Read(file, "Wireless", "AutoActivateSSID"),
        };


        foreach (string key in Ini.ReadKeys(file, "Run"))
        {
            string[] parts = Ini.Read(file, "Run", key).Split("||");
            string Part(int i) => parts.Length > i ? parts[i] : "";
            p.Programs.Add(new ProgramToRun
            {
                FileName = Part(0),
                Arguments = Part(1),
                WindowStyle = Enum.TryParse(Part(2), true, out ProgramWindowStyle style) ? style : ProgramWindowStyle.Normal,
                UserName = Obfuscation.Decode(Part(3)),
                Password = Obfuscation.Decode(Part(4)),
                Domain = Obfuscation.Decode(Part(5)),
            });
        }
        return p;
    }

    /// <summary>Writes the profile to the given file (usually a temporary file, see <see cref="ProfileStore"/>).</summary>
    public void WriteTo(string file)
    {
        Ini.Write(file, "General", "Name", Name.Trim());
        Ini.Write(file, "General", "Favorite", IsFavorite ? "1" : "0");
        Ini.Write(file, "TCP/IP Settings", "IP Address", IpAddress.Trim());
        Ini.Write(file, "TCP/IP Settings", "Subnet Mask", SubnetMask.Trim());
        Ini.Write(file, "TCP/IP Settings", "Default Gateway", Gateway.Trim());
        Ini.Write(file, "TCP/IP Settings", "DNS Server", DnsServer.Trim());
        Ini.Write(file, "TCP/IP Settings", "Alternate DNS Server", AlternateDnsServer.Trim());
        Ini.Write(file, "TCP/IP Settings", "WINS Server", WinsServer.Trim());
        Ini.Write(file, "TCP/IP Settings", "DNS Suffix", DnsSuffix.Replace(" ", ""));
        Ini.Write(file, "TCP/IP Settings", "DHCP", Dhcp ? "1" : "0");


        Ini.Write(file, "Internet Settings", "UseProxySettings", UseProxy ? "1" : "0");
        Ini.Write(file, "Internet Settings", "ProxyServerAddress", ProxyServer.Replace(" ", "").Replace(',', ';'));
        Ini.Write(file, "Internet Settings", "ProxyExceptions", ProxyExceptions.Replace(" ", "").Replace(',', ';'));
        Ini.Write(file, "Internet Settings", "DefaultHomepage", Homepage.Trim());
        Ini.Write(file, "Internet Settings", "InternetExplorer", ApplyToWindows);
        Ini.Write(file, "Internet Settings", "Firefox", ApplyToFirefox);
        Ini.Write(file, "Internet Settings", "ProxyBypass", ProxyBypassLocal);
        Ini.Write(file, "Internet Settings", "AutoConfigAddress", AutoConfigUrl.Trim());

        Ini.DeleteSection(file, "Run");
        for (int i = 0; i < Programs.Count; i++)
        {
            var run = Programs[i];
            Ini.Write(file, "Run", "Run" + i, string.Join("||", run.FileName, run.Arguments, run.WindowStyle.ToString(),
                Obfuscation.Encode(run.UserName), Obfuscation.Encode(run.Password), Obfuscation.Encode(run.Domain)));
        }

        Ini.Write(file, "Wireless", "AutoActivateSSID", AutoActivateSsid.Trim());
    }


    public Profile Clone()
    {
        var copy = (Profile)MemberwiseClone();
        copy.Programs = Programs.Select(p => p.Clone()).ToList();
        return copy;
    }
}