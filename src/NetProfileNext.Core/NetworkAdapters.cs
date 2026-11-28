// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using System.Net.NetworkInformation;

namespace NetProfileNext.Core;

public sealed record NetworkAdapterInfo(string Mac, string Name, string Description, string InterfaceId, bool IsWireless, bool IsConnected)
{
    public string DisplayName => string.IsNullOrEmpty(Name) ? Description : Name;
}

public static class NetworkAdapters
{
    /// <summary>Formats a MAC address like Net Profiles mod (AA:BB:CC:DD:EE:FF).</summary>
    public static string FormatMac(PhysicalAddress address)
        => string.Join(":", address.GetAddressBytes().Select(b => b.ToString("X2")));

    /// <summary>Returns the physical network adapters (Ethernet, wireless, ...).</summary>
    public static List<NetworkAdapterInfo> GetAdapters()
    {
        var result = new List<NetworkAdapterInfo>();
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                continue;
            var mac = nic.GetPhysicalAddress();
            if (mac.GetAddressBytes().Length != 6 || !nic.Supports(NetworkInterfaceComponent.IPv4))
                continue;
            result.Add(new NetworkAdapterInfo(FormatMac(mac), nic.Name, nic.Description, nic.Id,
                nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211,
                nic.OperationalStatus == OperationalStatus.Up));
        }
        return result.OrderBy(a => a.DisplayName, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <summary>Current IPv4 settings of an adapter, used to fill in a new profile.</summary>
    public static Profile? GetCurrentSettings(string mac)
    {
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (FormatMac(nic.GetPhysicalAddress()) != mac)
                continue;
            var props = nic.GetIPProperties();
            var p = new Profile { AdapterMac = mac };
            try { p.Dhcp = props.GetIPv4Properties()?.IsDhcpEnabled ?? false; } catch (NetworkInformationException) { }
            var address = props.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
            if (address != null)
            {
                p.IpAddress = address.Address.ToString();
                p.SubnetMask = address.IPv4Mask.ToString();
            }
            p.Gateway = props.GatewayAddresses.Select(g => g.Address)
                .FirstOrDefault(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?.ToString() ?? "";
            var dns = props.DnsAddresses.Where(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork).ToList();
            p.DnsServer = dns.Count > 0 ? dns[0].ToString() : "";
            p.AlternateDnsServer = dns.Count > 1 ? dns[1].ToString() : "";
            p.WinsServer = props.WinsServersAddresses.FirstOrDefault()?.ToString() ?? "";
            p.DnsSuffix = props.DnsSuffix;
            return p;
        }
        return null;
    }
}