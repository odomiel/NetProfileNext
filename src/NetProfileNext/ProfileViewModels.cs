using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using NetProfileNext.Core;
using Windows.UI.Text;

namespace NetProfileNext;

public sealed class ProfileItem
{
    public ProfileItem(Profile profile, bool isActive)
    {
        Profile = profile;
        IsActive = isActive;
    }

    public Profile Profile { get; }
    public bool IsActive { get; }
    public string Name => Profile.Name;
    public string Detail => Profile.Dhcp ? Loc.Get("DynamicIp") : Profile.HasTcpIpSettings ? Profile.IpAddress : Loc.Get("NoTcpIpSettings");
    public string Ssid => Profile.AutoActivateSsid;
    public Visibility SsidVisibility => Profile.AutoActivateSsid.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    public Visibility ActiveVisibility => IsActive ? Visibility.Visible : Visibility.Collapsed;
    public FontWeight NameWeight => IsActive ? FontWeights.SemiBold : FontWeights.Normal;

    // Name of the list item for screen readers
    public override string ToString() => Name + ", " + Detail;
}

/// <summary>Profiles of one network adapter (group of the list).</summary>
public sealed class ProfileGroupView : List<ProfileItem>
{
    public ProfileGroupView(ProfileGroup group, IEnumerable<ProfileItem> items) : base(items)
    {
        Group = group;
    }

    public ProfileGroup Group { get; }
    public string Name => Group.Adapter == null ? Loc.Format("AdapterNotPresent", Group.Name) : Group.Name;
    // Segoe Fluent Icons: Wi-Fi, Ethernet
    public string Glyph => Group.Adapter?.IsWireless == true ? "\uE701" : "\uE839";
}