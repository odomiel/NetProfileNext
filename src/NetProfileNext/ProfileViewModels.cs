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
            group.Adapter?.IsWireless == true ? "\uE701" : "\uE839", items, isCollapsed);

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
    public string AutomationName => Name + ", " + ProfileCount + ", " + Loc.Get(IsCollapsed ? "GroupCollapsed" : "GroupExpanded");
}
