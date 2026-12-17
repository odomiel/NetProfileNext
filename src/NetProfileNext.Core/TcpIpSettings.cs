// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using System.Management;
using System.Runtime.InteropServices;

namespace NetProfileNext.Core;

/// <summary>Applies the TCP/IP settings of a profile with WMI (requires administrator rights).</summary>
public static class TcpIpSettings
{
    /// <summary>
    /// Applies a profile given relative to the profiles folder (like the service of Net Profiles mod). Only profiles
    /// stored in the protected profiles folder are applied.
    /// </summary>
    /// <returns>False if the profile uses DHCP and no DHCP server answered in time (see <see cref="Apply"/>).</returns>
    public static bool ApplyProfile(string relativeProfilePath, string mac)
    {
        if (relativeProfilePath.Split('\\', '/').Contains(".."))
            throw new ArgumentException("Invalid profile path.");
        string file = AppPaths.ProfilesFolder + relativeProfilePath;
        ProfileStore.CheckProfilePath(file);
        var profile = Profile.Load(file);
        return Apply(profile, string.IsNullOrEmpty(mac) ? profile.AdapterMac : mac);
    }

    /// <summary>How long to wait for a DHCP server after switching to DHCP.</summary>
    public static readonly TimeSpan DhcpLeaseTimeout = TimeSpan.FromSeconds(10);

    // Win32_NetworkAdapterConfiguration.RenewDHCPLease: "Unable to renew DHCP lease"
    private const uint ErrorRenewDhcpLease = 82;

    /// <returns>
    /// False if the profile uses DHCP and no DHCP server answered within <see cref="DhcpLeaseTimeout"/>. DHCP is enabled
    /// anyway; Windows keeps asking in the background and meanwhile uses an automatic address (169.254.x.x).
    /// </returns>
    public static bool Apply(Profile profile, string mac)
    {
        using var searcher = new ManagementObjectSearcher("root\\CIMV2",
            "SELECT * FROM Win32_NetworkAdapterConfiguration WHERE IPEnabled = TRUE AND MACAddress = '" + mac.Replace('-', ':') + "'");
        var adapters = searcher.Get().Cast<ManagementObject>().ToList();
        if (adapters.Count == 0)
            throw new InvalidOperationException("The network adapter " + mac + " has not been found or isn't enabled.");

        bool leaseObtained = true;
        foreach (var adapter in adapters)
        {
            if (profile.Dhcp)
            {
                Invoke(adapter, "SetWINSServer", ("WINSPrimaryServer", ""), ("WINSSecondaryServer", ""));
                Invoke(adapter, "SetDNSDomain", ("DNSDomain", ""));
                Invoke(adapter, "SetDNSServerSearchOrder", ("DNSServerSearchOrder", null));
                Invoke(adapter, "SetDynamicDNSRegistration", ("FullDNSRegistrationEnabled", true));
                Invoke(adapter, "EnableDHCP");
                // EnableDHCP() keeps the address and the default gateway of the previous static configuration active
                // (SetGateways() can't remove the gateway, it fails with error 71 while DHCP is enabled). Without a
                // DHCP server the old address then stays and Windows never falls back to an automatic address.
                if (adapter["InterfaceIndex"] is uint interfaceIndex)
                {
                    RemoveManualAddresses(interfaceIndex);
                    RemoveManualDefaultRoutes(interfaceIndex);
                }
                leaseObtained &= RenewDhcpLease(adapter.Path);
            }
            else
            {
                Invoke(adapter, "SetDNSDomain", ("DNSDomain", profile.DnsSuffix));
                Invoke(adapter, "EnableStatic", ("IPAddress", new[] { profile.IpAddress }), ("SubnetMask", new[] { profile.SubnetMask }));
                if (profile.Gateway.Length > 0)
                    Invoke(adapter, "SetGateways", ("DefaultIPGateway", new[] { profile.Gateway }), ("GatewayCostMetric", new ushort[] { 1 }));
                else if (adapter["InterfaceIndex"] is uint interfaceIndex)
                    RemoveManualDefaultRoutes(interfaceIndex); // SetGateways() can't remove a gateway
                var dns = new[] { profile.DnsServer, profile.AlternateDnsServer }.Where(s => s.Trim().Length > 0).ToArray();
                Invoke(adapter, "SetDNSServerSearchOrder", ("DNSServerSearchOrder", dns.Length > 0 ? dns : null));
                Invoke(adapter, "SetWINSServer", ("WINSPrimaryServer", profile.WinsServer), ("WINSSecondaryServer", ""));
            }
        }
        return leaseObtained;
    }

    /// <summary>
    /// Asks for a new DHCP lease and waits at most <see cref="DhcpLeaseTimeout"/>. Without a DHCP server
    /// RenewDHCPLease() only returns when the DHCP client gives up, after about a minute, and the activation of the
    /// profile seemed to hang. The DHCP client goes on asking when we stop waiting.
    /// </summary>
    private static bool RenewDhcpLease(ManagementPath adapterPath)
    {
        // Own WMI object on a thread pool thread: the call may still be running when the elevated process exits
        var renew = Task.Run(() =>
        {
            using var adapter = new ManagementObject(adapterPath);
            using var output = adapter.InvokeMethod("RenewDHCPLease", null, null);
            return Convert.ToUInt32(output?["ReturnValue"] ?? 0u);
        });
        if (!renew.Wait(DhcpLeaseTimeout))
            return false;
        // Other errors are ignored as before (for example 64 = method not supported on this adapter)
        return renew.Result != ErrorRenewDhcpLease;
    }

    private const ushort AF_INET = 2;
    private const int NlroManual = 0;
    // Offsets in MIB_IPFORWARD_ROW2 (netioapi.h)
    private const int RowSize = 104, RowInterfaceIndex = 8, RowDestinationFamily = 12, RowPrefixLength = 40, RowOrigin = 100;

    [DllImport("iphlpapi.dll")]
    private static extern int GetIpForwardTable2(ushort family, out IntPtr table);

    [DllImport("iphlpapi.dll")]
    private static extern int DeleteIpForwardEntry2(IntPtr row);

    [DllImport("iphlpapi.dll")]
    private static extern void FreeMibTable(IntPtr memory);

    [DllImport("iphlpapi.dll")]
    private static extern int GetUnicastIpAddressTable(ushort family, out IntPtr table);

    [DllImport("iphlpapi.dll")]
    private static extern int DeleteUnicastIpAddressEntry(IntPtr row);

    private const int IpPrefixOriginManual = 1;
    // Offsets in MIB_UNICASTIPADDRESS_ROW (netioapi.h); the address is a SOCKADDR_IN, its IPv4 address at offset 4
    private const int AddressRowSize = 80, AddressRowIpv4 = 4, AddressRowInterfaceIndex = 40, AddressRowPrefixOrigin = 44,
        AddressRowPrefixLength = 60;

    /// <summary>The IPv4 addresses of all interfaces (for tests: compare with Get-NetIPAddress).</summary>
    internal static List<(uint InterfaceIndex, int PrefixOrigin, string Address, int PrefixLength)> GetIPv4Addresses()
    {
        var result = new List<(uint, int, string, int)>();
        ForEachIPv4Address(row => result.Add(((uint)Marshal.ReadInt32(row, AddressRowInterfaceIndex),
            Marshal.ReadInt32(row, AddressRowPrefixOrigin),
            new System.Net.IPAddress((uint)Marshal.ReadInt32(row, AddressRowIpv4)).ToString(),
            Marshal.ReadByte(row, AddressRowPrefixLength))));
        return result;
    }

    /// <summary>Deletes the manually configured IPv4 addresses (static IP addresses) of an interface.</summary>
    internal static int RemoveManualAddresses(uint interfaceIndex, bool dryRun = false)
    {
        int found = 0;
        ForEachIPv4Address(row =>
        {
            if ((uint)Marshal.ReadInt32(row, AddressRowInterfaceIndex) != interfaceIndex
                || Marshal.ReadInt32(row, AddressRowPrefixOrigin) != IpPrefixOriginManual)
                return;
            found++;
            int error;
            if (!dryRun && (error = DeleteUnicastIpAddressEntry(row)) != 0)
                throw new InvalidOperationException("The previous IP address couldn't be removed (error " + error + ").");
        });
        return found;
    }

    private static void ForEachIPv4Address(Action<IntPtr> action)
    {
        int error = GetUnicastIpAddressTable(AF_INET, out IntPtr table);
        if (error != 0)
            throw new InvalidOperationException("GetUnicastIpAddressTable failed with error " + error + ".");
        try
        {
            int count = Marshal.ReadInt32(table);
            for (int i = 0; i < count; i++)
                action(table + 8 + i * AddressRowSize);
        }
        finally
        {
            FreeMibTable(table);
        }
    }

    /// <summary>Deletes the manually configured IPv4 default routes (static gateways) of an interface.</summary>
    internal static int RemoveManualDefaultRoutes(uint interfaceIndex, bool dryRun = false)
    {
        int error = GetIpForwardTable2(AF_INET, out IntPtr table);
        if (error != 0)
            throw new InvalidOperationException("GetIpForwardTable2 failed with error " + error + ".");
        int found = 0;
        try
        {
            int count = Marshal.ReadInt32(table);
            for (int i = 0; i < count; i++)
            {
                IntPtr row = table + 8 + i * RowSize;
                if ((uint)Marshal.ReadInt32(row, RowInterfaceIndex) != interfaceIndex
                    || (ushort)Marshal.ReadInt16(row, RowDestinationFamily) != AF_INET
                    || Marshal.ReadByte(row, RowPrefixLength) != 0
                    || Marshal.ReadInt32(row, RowOrigin) != NlroManual)
                    continue;
                found++;
                if (!dryRun && (error = DeleteIpForwardEntry2(row)) != 0)
                    throw new InvalidOperationException("The previous default gateway couldn't be removed (error " + error + ").");
            }
        }
        finally
        {
            FreeMibTable(table);
        }
        return found;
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