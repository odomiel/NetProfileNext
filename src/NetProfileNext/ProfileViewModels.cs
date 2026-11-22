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

/// <summary>Group of the list: the favorites or the profiles of one network adapter.</summary>
public sealed class ProfileGroupView : List<ProfileItem>
{
    public ProfileGroupView(string name, string glyph, IEnumerable<ProfileItem> items) : base(items)
    {
        Name = name;
        Glyph = glyph;
    }

    // Segoe Fluent Icons: Wi-Fi, Ethernet
    public static ProfileGroupView ForAdapter(ProfileGroup group, IEnumerable<ProfileItem> items)
        => new(group.Adapter == null ? Loc.Format("AdapterNotPresent", group.Name) : group.Name,
            group.Adapter?.IsWireless == true ? "\uE701" : "\uE839", items);

    public string Name { get; }
    public string Glyph { get; }
}
