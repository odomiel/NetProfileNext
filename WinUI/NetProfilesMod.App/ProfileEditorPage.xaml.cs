using System.Collections.ObjectModel;
using System.Net;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using NetProfilesMod.Core;
using Windows.Storage.Pickers;

namespace NetProfilesMod.App;

public sealed partial class ProfileEditorPage : Page
{
    private const int ModeUnchanged = 0, ModeDhcp = 1, ModeStatic = 2;

    private Profile profile = new();
    private readonly ObservableCollection<MappedDrive> drives = new();
    private readonly ObservableCollection<ProgramToRun> programs = new();
    private List<NetworkAdapterInfo> adapters = new();

    public ProfileEditorPage()
    {
        InitializeComponent();
        IpModeButtons.Items.Clear();
        IpModeButtons.Items.Add(Loc.Get("IpModeUnchanged"));
        IpModeButtons.Items.Add(Loc.Get("IpModeDhcp"));
        IpModeButtons.Items.Add(Loc.Get("IpModeStatic"));
        DrivesList.ItemsSource = drives;
        ProgramsList.ItemsSource = programs;
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        profile = (e.Parameter as Profile)?.Clone() ?? new Profile();
        bool isNew = profile.FilePath.Length == 0;
        PageTitle.Text = isNew ? Loc.Get("NewProfileTitle") : Loc.Format("EditProfileTitle", profile.Name);

        adapters = NetworkAdapters.GetAdapters();
        if (profile.AdapterMac.Length > 0 && !adapters.Any(a => a.Mac == profile.AdapterMac))
            adapters.Add(new NetworkAdapterInfo(profile.AdapterMac, Loc.Format("AdapterNotPresent", profile.AdapterMac), "", "", false, false));
        AdapterBox.ItemsSource = adapters;
        AdapterBox.SelectedItem = adapters.FirstOrDefault(a => a.Mac == profile.AdapterMac)
            ?? adapters.FirstOrDefault(a => a.IsConnected) ?? adapters.FirstOrDefault();

        NameBox.Text = profile.Name;
        SsidBox.Text = profile.AutoActivateSsid;
        IpModeButtons.SelectedIndex = profile.Dhcp ? ModeDhcp : profile.HasTcpIpSettings ? ModeStatic : ModeUnchanged;
        IpBox.Text = profile.IpAddress;
        MaskBox.Text = profile.SubnetMask;
        GatewayBox.Text = profile.Gateway;
        DnsBox.Text = profile.DnsServer;
        AltDnsBox.Text = profile.AlternateDnsServer;
        WinsBox.Text = profile.WinsServer;
        SuffixBox.Text = profile.DnsSuffix;
        drives.Clear();
        profile.MappedDrives.ForEach(drives.Add);
        programs.Clear();
        profile.Programs.ForEach(programs.Add);
        WindowsProxyBox.IsChecked = profile.ApplyToWindows;
        FirefoxProxyBox.IsChecked = profile.ApplyToFirefox;
        UseProxySwitch.IsOn = profile.UseProxy;
        ProxyServerBox.Text = profile.ProxyServer;
        ProxyExceptionsBox.Text = profile.ProxyExceptions;
        BypassLocalBox.IsChecked = profile.ProxyBypassLocal;
        AutoConfigBox.Text = profile.AutoConfigUrl;
        HomepageBox.Text = profile.Homepage;
        WallpaperBox.Text = profile.Wallpaper;
        UseProxy_Toggled(this, new RoutedEventArgs());

        var resolutions = new List<string> { Loc.Get("NoChange") };
        resolutions.AddRange(DisplaySettings.GetResolutions().Select(r => r.ToString()));
        if (profile.ScreenResolution.Length > 0 && !resolutions.Contains(profile.ScreenResolution))
            resolutions.Add(profile.ScreenResolution);
        ResolutionBox.ItemsSource = resolutions;
        ResolutionBox.SelectedItem = profile.ScreenResolution.Length > 0 ? profile.ScreenResolution : resolutions[0];

        // Reading the printers may take a moment (network printers)
        var printers = new List<string> { Loc.Get("NoChange") };
        PrinterBox.ItemsSource = printers;
        PrinterBox.SelectedIndex = 0;
        try
        {
            printers.AddRange(await Task.Run(WindowsSettings.GetPrinters));
        }
        catch (Exception)
        {
        }
        if (profile.DefaultPrinter.Length > 0 && !printers.Contains(profile.DefaultPrinter))
            printers.Add(profile.DefaultPrinter);
        PrinterBox.ItemsSource = null;
        PrinterBox.ItemsSource = printers;
        PrinterBox.SelectedItem = profile.DefaultPrinter.Length > 0 ? profile.DefaultPrinter : printers[0];
    }

    private void IpMode_Changed(object sender, SelectionChangedEventArgs e)
        => StaticIpPanel.Visibility = IpModeButtons.SelectedIndex == ModeStatic ? Visibility.Visible : Visibility.Collapsed;

    private void UseProxy_Toggled(object sender, RoutedEventArgs e)
        => ProxyPanel.Visibility = UseProxySwitch.IsOn ? Visibility.Visible : Visibility.Collapsed;

    private void CurrentIp_Click(object sender, RoutedEventArgs e)
    {
        if (AdapterBox.SelectedItem is not NetworkAdapterInfo adapter)
            return;
        var current = NetworkAdapters.GetCurrentSettings(adapter.Mac);
        if (current == null)
            return;
        IpModeButtons.SelectedIndex = current.Dhcp ? ModeDhcp : ModeStatic;
        IpBox.Text = current.IpAddress;
        MaskBox.Text = current.SubnetMask;
        GatewayBox.Text = current.Gateway;
        DnsBox.Text = current.DnsServer;
        AltDnsBox.Text = current.AlternateDnsServer;
        WinsBox.Text = current.WinsServer;
        SuffixBox.Text = current.DnsSuffix;
    }

    private void CurrentSsid_Click(object sender, RoutedEventArgs e)
    {
        var connections = Wlan.GetConnections();
        if (AdapterBox.SelectedItem is NetworkAdapterInfo adapter)
        {
            var match = connections.FirstOrDefault(c => Guid.TryParse(adapter.InterfaceId, out Guid id) && id == c.InterfaceId);
            if (match != null)
            {
                SsidBox.Text = match.Ssid;
                return;
            }
        }
        if (connections.Count > 0)
            SsidBox.Text = connections[0].Ssid;
        else if (Wlan.AccessDenied)
            ValidationText.Text = Loc.Get("LocationInfoBar/Message");
    }

    private void CurrentPrinter_Click(object sender, RoutedEventArgs e)
    {
        string printer = WindowsSettings.GetDefaultPrinter();
        if (PrinterBox.ItemsSource is List<string> printers && printers.Contains(printer))
            PrinterBox.SelectedItem = printer;
    }

    // ------------------------------------------------------------------ network drives and programs

    private async void AddDrive_Click(object sender, RoutedEventArgs e)
    {
        var used = drives.Select(d => d.Letter).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var letters = Enumerable.Range('D', 'Z' - 'D' + 1).Select(c => (char)c + ":").Where(l => !used.Contains(l)).Reverse().ToList();
        var letterBox = new ComboBox { Header = Loc.Get("DriveLetter"), ItemsSource = letters, SelectedIndex = 0 };
        var pathBox = new TextBox { Header = Loc.Get("DrivePath"), PlaceholderText = @"\\server\share" };
        var userBox = new TextBox { Header = Loc.Get("UserNameOptional") };
        var passwordBox = new PasswordBox { Header = Loc.Get("Password") };
        var dialog = CreateDialog(Loc.Get("AddDriveButton/Content"), new StackPanel { Spacing = 12, Children = { letterBox, pathBox, userBox, passwordBox } });
        if (await dialog.ShowAsync() == ContentDialogResult.Primary && pathBox.Text.Trim().StartsWith(@"\\") && letterBox.SelectedItem is string letter)
            drives.Add(new MappedDrive { Letter = letter, RemotePath = pathBox.Text.Trim(), UserName = userBox.Text.Trim(), Password = passwordBox.Password });
    }

    private void RemoveDrive_Click(object sender, RoutedEventArgs e)
    {
        if (DrivesList.SelectedItem is MappedDrive drive)
            drives.Remove(drive);
    }

    private async void AddProgram_Click(object sender, RoutedEventArgs e)
    {
        var fileBox = new TextBox { Header = Loc.Get("ProgramFile") };
        var browse = new Button { Content = Loc.Get("BrowseButton/Content"), VerticalAlignment = VerticalAlignment.Bottom };
        browse.Click += async (_, _) =>
        {
            string? file = await PickFileAsync(".exe", ".bat", ".cmd", ".lnk", "*");
            if (file != null) fileBox.Text = file;
        };
        var fileRow = new Grid { ColumnSpacing = 8 };
        fileRow.ColumnDefinitions.Add(new ColumnDefinition());
        fileRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(browse, 1);
        fileRow.Children.Add(fileBox);
        fileRow.Children.Add(browse);
        var argumentsBox = new TextBox { Header = Loc.Get("ProgramArguments") };
        var styles = Enum.GetValues<ProgramWindowStyle>().ToList();
        var styleBox = new ComboBox { Header = Loc.Get("ProgramWindowStyle"), ItemsSource = styles.Select(s => Loc.Get("WindowStyle" + s)).ToList(), SelectedIndex = 0 };
        var dialog = CreateDialog(Loc.Get("AddProgramButton/Content"), new StackPanel { Spacing = 12, Children = { fileRow, argumentsBox, styleBox } });
        if (await dialog.ShowAsync() == ContentDialogResult.Primary && fileBox.Text.Trim().Length > 0)
            programs.Add(new ProgramToRun { FileName = fileBox.Text.Trim(), Arguments = argumentsBox.Text.Trim(), WindowStyle = styles[Math.Max(styleBox.SelectedIndex, 0)] });
    }

    private void RemoveProgram_Click(object sender, RoutedEventArgs e)
    {
        if (ProgramsList.SelectedItem is ProgramToRun program)
            programs.Remove(program);
    }

    private async void BrowseWallpaper_Click(object sender, RoutedEventArgs e)
    {
        string? file = await PickFileAsync(".jpg", ".jpeg", ".png", ".bmp");
        if (file != null)
            WallpaperBox.Text = file;
    }

    private static async Task<string?> PickFileAsync(params string[] types)
    {
        var picker = new FileOpenPicker();
        WinRT.Interop.InitializeWithWindow.Initialize(picker, App.Window!.Handle);
        foreach (string type in types)
            picker.FileTypeFilter.Add(type);
        var file = await picker.PickSingleFileAsync();
        return file?.Path;
    }

    private ContentDialog CreateDialog(string title, UIElement content) => new()
    {
        XamlRoot = XamlRoot,
        Title = title,
        Content = content,
        PrimaryButtonText = "OK",
        CloseButtonText = Loc.Get("Cancel"),
        DefaultButton = ContentDialogButton.Primary,
    };

    // ------------------------------------------------------------------ save

    private static bool IsIp(string text, bool optional = true)
        => (optional && text.Trim().Length == 0) || (IPAddress.TryParse(text.Trim(), out var ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ValidationText.Text = "";
        if (NameBox.Text.Trim().Length == 0)
        {
            ValidationText.Text = Loc.Get("ErrorName");
            NameBox.Focus(FocusState.Programmatic);
            return;
        }
        if (AdapterBox.SelectedItem is not NetworkAdapterInfo adapter)
        {
            ValidationText.Text = Loc.Get("ErrorAdapter");
            return;
        }
        int mode = IpModeButtons.SelectedIndex;
        if (mode == ModeStatic && (!IsIp(IpBox.Text, false) || !IsIp(MaskBox.Text, false) || !IsIp(GatewayBox.Text)
            || !IsIp(DnsBox.Text) || !IsIp(AltDnsBox.Text) || !IsIp(WinsBox.Text)))
        {
            ValidationText.Text = Loc.Get("ErrorIp");
            return;
        }

        profile.Name = NameBox.Text.Trim();
        profile.AdapterMac = adapter.Mac;
        profile.AutoActivateSsid = SsidBox.Text.Trim();
        profile.Dhcp = mode == ModeDhcp;
        bool isStatic = mode == ModeStatic;
        profile.IpAddress = isStatic ? IpBox.Text.Trim() : "";
        profile.SubnetMask = isStatic ? MaskBox.Text.Trim() : "";
        profile.Gateway = isStatic ? GatewayBox.Text.Trim() : "";
        profile.DnsServer = isStatic ? DnsBox.Text.Trim() : "";
        profile.AlternateDnsServer = isStatic ? AltDnsBox.Text.Trim() : "";
        profile.WinsServer = isStatic ? WinsBox.Text.Trim() : "";
        profile.DnsSuffix = isStatic ? SuffixBox.Text.Trim() : "";
        profile.MappedDrives = drives.ToList();
        profile.DefaultPrinter = PrinterBox.SelectedIndex > 0 ? (string)PrinterBox.SelectedItem : "";
        profile.ApplyToWindows = WindowsProxyBox.IsChecked == true;
        profile.ApplyToFirefox = FirefoxProxyBox.IsChecked == true;
        profile.UseProxy = UseProxySwitch.IsOn;
        profile.ProxyServer = ProxyServerBox.Text.Trim();
        profile.ProxyExceptions = ProxyExceptionsBox.Text.Trim();
        profile.ProxyBypassLocal = BypassLocalBox.IsChecked == true;
        profile.AutoConfigUrl = AutoConfigBox.Text.Trim();
        profile.Homepage = HomepageBox.Text.Trim();
        profile.Programs = programs.ToList();
        profile.Wallpaper = WallpaperBox.Text.Trim();
        profile.ScreenResolution = ResolutionBox.SelectedIndex > 0 ? (string)ResolutionBox.SelectedItem : "";

        SaveButton.IsEnabled = false;
        try
        {
            if (await ProfileStore.SaveAsync(profile))
                App.Window?.ShowProfiles();
            else
                ValidationText.Text = Loc.Get("ErrorElevation");
        }
        catch (Exception ex)
        {
            ValidationText.Text = Loc.Get("ErrorSave") + " " + ex.Message;
        }
        finally
        {
            SaveButton.IsEnabled = true;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => App.Window?.ShowProfiles();
}