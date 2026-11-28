// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using System.Net;
using System.Numerics;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using NetProfileNext.Core;
using Windows.UI.Text;

namespace NetProfileNext;

public sealed class ProfileItem
{
    /// <param name="adapterName">Shown in the detail line (favorites, which are listed apart from their adapter).</param>
    public ProfileItem(Profile profile, bool isActive, string adapterName = "")
    {
        Profile = profile;
        IsActive = isActive;
        string detail = profile.Dhcp ? Loc.Get("DynamicIp") : profile.HasTcpIpSettings ? profile.IpAddress : Loc.Get("NoTcpIpSettings");
        Detail = adapterName.Length > 0 ? detail + " \u00b7 " + adapterName : detail;
    }

    public Profile Profile { get; }
    public bool IsActive { get; }
    public string Name => Profile.Name;
    public string Detail { get; }
    public string Ssid => Profile.AutoActivateSsid;
    public Visibility SsidVisibility => Profile.AutoActivateSsid.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ActiveVisibility => IsActive ? Visibility.Visible : Visibility.Collapsed;
    public FontWeight NameWeight => IsActive ? FontWeights.SemiBold : FontWeights.Normal;

    // Name of the list item for screen readers
    public override string ToString() => Name + ", " + Detail;
}

/// <summary>
/// Group of the list: the favorites or the profiles of one network adapter. A collapsed group keeps its header (with
/// the number of profiles) but contains no items.
/// </summary>
public sealed class ProfileGroupView : List<ProfileItem>
{
    public const string FavoritesKey = "favorites";

    public ProfileGroupView(string key, string name, string glyph, IReadOnlyCollection<ProfileItem> items, bool isCollapsed)
        : base(isCollapsed ? Array.Empty<ProfileItem>() : items)
    {
        Key = key;
        Name = name;
        Glyph = glyph;
        ProfileCount = items.Count;
        IsCollapsed = isCollapsed;
    }

    // Segoe Fluent Icons: Wi-Fi, Ethernet
    public static ProfileGroupView ForAdapter(ProfileGroup group, IReadOnlyCollection<ProfileItem> items, bool isCollapsed)
        => new(group.Mac, group.Adapter == null ? Loc.Format("AdapterNotPresent", group.Name) : group.Name,
            group.Adapter?.IsWireless == true ? "\uE701" : "\uE839", items, isCollapsed)
        {
            Status = DescribeAdapter(group.Adapter),
        };

    /// <summary>Settings read from the network adapter now (not from a profile): IP address, gateway, DNS, DHCP.</summary>
    private static string DescribeAdapter(NetworkAdapterInfo? adapter)
    {
        if (adapter == null)
            return "";
        if (!adapter.IsConnected)
            return Loc.Get("AdapterDisconnected");
        var current = NetworkAdapters.GetCurrentSettings(adapter.Mac);
        if (current == null)
            return "";
        var parts = new List<string>
        {
            current.IpAddress.Length > 0 ? current.IpAddress + "/" + PrefixLength(current.SubnetMask) : Loc.Get("AdapterNoIp"),
        };
        if (current.Gateway.Length > 0)
            parts.Add(Loc.Format("AdapterGateway", current.Gateway));
        var dns = new[] { current.DnsServer, current.AlternateDnsServer }.Where(s => s.Length > 0).ToList();
        if (dns.Count > 0)
            parts.Add(Loc.Format("AdapterDns", string.Join(", ", dns)));
        parts.Add(Loc.Get(current.Dhcp ? "AdapterDhcp" : "AdapterStatic"));
        return string.Join(" \u00b7 ", parts);
    }

    private static int PrefixLength(string mask)
        => IPAddress.TryParse(mask, out var address) ? address.GetAddressBytes().Sum(b => BitOperations.PopCount(b)) : 0;

    /// <summary>Identifies the group in the settings (<see cref="FavoritesKey"/> or the MAC address).</summary>
    public string Key { get; }
    public string Name { get; }
    public string Glyph { get; }
    // Not "Count": that is the number of items of the list, 0 while collapsed
    public int ProfileCount { get; }
    public bool IsCollapsed { get; }
    public string CountText => "(" + ProfileCount + ")";
    // Segoe Fluent Icons: chevron right (collapsed), chevron down (expanded)
    public string ChevronGlyph => IsCollapsed ? "\uE76C" : "\uE70D";
    /// <summary>Current settings of the adapter, empty for the favorites.</summary>
    public string Status { get; init; } = "";
    public string AutomationName => Name + ", " + ProfileCount + ", " + Loc.Get(IsCollapsed ? "GroupCollapsed" : "GroupExpanded")
        + (Status.Length > 0 ? ", " + Status : "");
}
