namespace NetProfileNext.Core;

public enum ProgramWindowStyle { Normal, Minimized, Maximized, Hidden }

public sealed class MappedDrive
{
    /// <summary>Drive letter with colon, for example "Z:".</summary>
    public string Letter { get; set; } = "";
    public string RemotePath { get; set; } = "";
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";

    public MappedDrive Clone() => (MappedDrive)MemberwiseClone();
}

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
    public const string ResolutionSeparator = " x ";

    /// <summary>Full path of the profile file, empty for a new profile.</summary>
    public string FilePath { get; set; } = "";

    /// <summary>MAC address of the adapter (AA:BB:CC:DD:EE:FF).</summary>
    public string AdapterMac { get; set; } = "";

    public string Name { get; set; } = "";

    // TCP/IP
    public bool Dhcp { get; set; }
    public string IpAddress { get; set; } = "";
    public string SubnetMask { get; set; } = "";
    public string Gateway { get; set; } = "";
    public string DnsServer { get; set; } = "";
    public string AlternateDnsServer { get; set; } = "";
    public string WinsServer { get; set; } = "";
    public string DnsSuffix { get; set; } = "";

    public List<MappedDrive> MappedDrives { get; set; } = new();

    public string DefaultPrinter { get; set; } = "";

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

    public string Wallpaper { get; set; } = "";
    /// <summary>Screen resolution as "width x height", empty for no change.</summary>
    public string ScreenResolution { get; set; } = "";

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
            Dhcp = Ini.Read(file, "TCP/IP Settings", "DHCP", "0") == "1",
            IpAddress = Ini.Read(file, "TCP/IP Settings", "IP Address"),
            SubnetMask = Ini.Read(file, "TCP/IP Settings", "Subnet Mask"),
            Gateway = Ini.Read(file, "TCP/IP Settings", "Default Gateway"),
            DnsServer = Ini.Read(file, "TCP/IP Settings", "DNS Server"),
            AlternateDnsServer = Ini.Read(file, "TCP/IP Settings", "Alternate DNS Server"),
            WinsServer = Ini.Read(file, "TCP/IP Settings", "WINS Server"),
            DnsSuffix = Ini.Read(file, "TCP/IP Settings", "DNS Suffix"),
            DefaultPrinter = Ini.Read(file, "Printer", "Default"),
            UseProxy = Ini.Read(file, "Internet Settings", "UseProxySettings", "0") == "1",
            ProxyServer = Ini.Read(file, "Internet Settings", "ProxyServerAddress"),
            ProxyExceptions = Ini.Read(file, "Internet Settings", "ProxyExceptions"),
            ProxyBypassLocal = Ini.ReadBool(file, "Internet Settings", "ProxyBypass"),
            AutoConfigUrl = Ini.Read(file, "Internet Settings", "AutoConfigAddress"),
            Homepage = Ini.Read(file, "Internet Settings", "DefaultHomepage"),
            ApplyToWindows = Ini.ReadBool(file, "Internet Settings", "InternetExplorer"),
            ApplyToFirefox = Ini.ReadBool(file, "Internet Settings", "Firefox"),
            Wallpaper = Ini.Read(file, "Desktop", "Wallpaper"),
            ScreenResolution = Ini.Read(file, "Desktop", "ScreenResolution"),
            AutoActivateSsid = Ini.Read(file, "Wireless", "AutoActivateSSID"),
        };

        foreach (string letter in Ini.ReadKeys(file, "Mapped Drives"))
        {
            string[] parts = Ini.Read(file, "Mapped Drives", letter).Split('|');
            p.MappedDrives.Add(new MappedDrive
            {
                Letter = letter,
                RemotePath = parts[0],
                UserName = parts.Length > 1 ? Obfuscation.Decode(parts[1]) : "",
                Password = parts.Length > 2 ? Obfuscation.Decode(parts[2]) : "",
            });
        }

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
        Ini.Write(file, "TCP/IP Settings", "IP Address", IpAddress.Trim());
        Ini.Write(file, "TCP/IP Settings", "Subnet Mask", SubnetMask.Trim());
        Ini.Write(file, "TCP/IP Settings", "Default Gateway", Gateway.Trim());
        Ini.Write(file, "TCP/IP Settings", "DNS Server", DnsServer.Trim());
        Ini.Write(file, "TCP/IP Settings", "Alternate DNS Server", AlternateDnsServer.Trim());
        Ini.Write(file, "TCP/IP Settings", "WINS Server", WinsServer.Trim());
        Ini.Write(file, "TCP/IP Settings", "DNS Suffix", DnsSuffix.Replace(" ", ""));
        Ini.Write(file, "TCP/IP Settings", "DHCP", Dhcp ? "1" : "0");

        Ini.DeleteSection(file, "Mapped Drives");
        foreach (var drive in MappedDrives)
            Ini.Write(file, "Mapped Drives", drive.Letter,
                drive.RemotePath + "|" + Obfuscation.Encode(drive.UserName) + "|" + Obfuscation.Encode(drive.Password));

        Ini.Write(file, "Printer", "Default", DefaultPrinter);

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

        Ini.Write(file, "Desktop", "Wallpaper", Wallpaper.Trim());
        Ini.Write(file, "Desktop", "ScreenResolution", ScreenResolution);
        Ini.Write(file, "Wireless", "AutoActivateSSID", AutoActivateSsid.Trim());
    }

    public bool TryGetResolution(out int width, out int height)
    {
        width = height = 0;
        string[] parts = ScreenResolution.Split(ResolutionSeparator);
        return parts.Length == 2 && int.TryParse(parts[0], out width) && int.TryParse(parts[1], out height);
    }

    public Profile Clone()
    {
        var copy = (Profile)MemberwiseClone();
        copy.MappedDrives = MappedDrives.Select(d => d.Clone()).ToList();
        copy.Programs = Programs.Select(p => p.Clone()).ToList();
        return copy;
    }
}