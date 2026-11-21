using System.Management;

namespace NetProfilesMod.Core;

/// <summary>Applies the TCP/IP settings of a profile with WMI (requires administrator rights).</summary>
public static class TcpIpSettings
{
    /// <summary>
    /// Applies a profile given relative to the profiles folder (like the service of the classic version). Only profiles
    /// stored in the protected profiles folder are applied.
    /// </summary>
    public static void ApplyProfile(string relativeProfilePath, string mac)
    {
        if (relativeProfilePath.Split('\\', '/').Contains(".."))
            throw new ArgumentException("Invalid profile path.");
        string file = AppPaths.ProfilesFolder + relativeProfilePath;
        ProfileStore.CheckProfilePath(file);
        var profile = Profile.Load(file);
        Apply(profile, string.IsNullOrEmpty(mac) ? profile.AdapterMac : mac);
    }

    public static void Apply(Profile profile, string mac)
    {
        using var searcher = new ManagementObjectSearcher("root\\CIMV2",
            "SELECT * FROM Win32_NetworkAdapterConfiguration WHERE IPEnabled = TRUE AND MACAddress = '" + mac.Replace('-', ':') + "'");
        var adapters = searcher.Get().Cast<ManagementObject>().ToList();
        if (adapters.Count == 0)
            throw new InvalidOperationException("The network adapter " + mac + " has not been found or isn't enabled.");

        foreach (var adapter in adapters)
        {
            if (profile.Dhcp)
            {
                Invoke(adapter, "SetWINSServer", ("WINSPrimaryServer", ""), ("WINSSecondaryServer", ""));
                Invoke(adapter, "SetDNSDomain", ("DNSDomain", ""));
                Invoke(adapter, "SetDNSServerSearchOrder", ("DNSServerSearchOrder", null));
                Invoke(adapter, "SetDynamicDNSRegistration", ("FullDNSRegistrationEnabled", true));
                Invoke(adapter, "EnableDHCP");
                Invoke(adapter, "RenewDHCPLease", ignoreResult: true);
                // EnableDHCP() sometimes leaves two default gateways, only the one assigned by DHCP is kept
                adapter.Get();
                if (adapter["DefaultIPGateway"] is string[] gateways && gateways.Length > 1)
                    Invoke(adapter, "SetGateways", ("DefaultIPGateway", new[] { gateways[1] }), ("GatewayCostMetric", new ushort[] { 1 }));
            }
            else
            {
                Invoke(adapter, "SetDNSDomain", ("DNSDomain", profile.DnsSuffix));
                Invoke(adapter, "EnableStatic", ("IPAddress", new[] { profile.IpAddress }), ("SubnetMask", new[] { profile.SubnetMask }));
                if (profile.Gateway.Length > 0)
                    Invoke(adapter, "SetGateways", ("DefaultIPGateway", new[] { profile.Gateway }), ("GatewayCostMetric", new ushort[] { 1 }));
                else
                    Invoke(adapter, "SetGateways", ("DefaultIPGateway", Array.Empty<string>()), ("GatewayCostMetric", Array.Empty<ushort>()));
                var dns = new[] { profile.DnsServer, profile.AlternateDnsServer }.Where(s => s.Trim().Length > 0).ToArray();
                Invoke(adapter, "SetDNSServerSearchOrder", ("DNSServerSearchOrder", dns.Length > 0 ? dns : null));
                Invoke(adapter, "SetWINSServer", ("WINSPrimaryServer", profile.WinsServer), ("WINSSecondaryServer", ""));
            }
        }
    }

    private static void Invoke(ManagementObject adapter, string method, params (string Name, object? Value)[] parameters)
        => Invoke(adapter, method, false, parameters);

    private static void Invoke(ManagementObject adapter, string method, bool ignoreResult, params (string Name, object? Value)[] parameters)
    {
        using var input = adapter.GetMethodParameters(method);
        foreach (var (name, value) in parameters)
            input[name] = value;
        using var output = adapter.InvokeMethod(method, input, null);
        uint result = Convert.ToUInt32(output?["ReturnValue"] ?? 0u);
        // 0 = success, 1 = success, restart required
        if (!ignoreResult && result > 1)
            throw new InvalidOperationException(method + " failed with error " + result + ".");
    }
}