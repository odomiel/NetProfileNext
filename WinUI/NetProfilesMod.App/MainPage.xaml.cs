using System.Diagnostics;
using System.Net.NetworkInformation;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using NetProfilesMod.Core;

namespace NetProfilesMod.App;

public sealed partial class MainPage : Page, IApplyInteraction
{
    private readonly DispatcherQueue dispatcher;
    private readonly List<string> warnings = new();
    private readonly Dictionary<Guid, string> lastSsids = new();
    private readonly DispatcherQueueTimer networkTimer;
    private bool applying;
    private bool locationHintClosed;

    public MainPage()
    {
        InitializeComponent();
        dispatcher = DispatcherQueue.GetForCurrentThread();
        networkTimer = dispatcher.CreateTimer();
        networkTimer.Interval = TimeSpan.FromSeconds(2);
        networkTimer.IsRepeating = false;
        networkTimer.Tick += (_, _) => CheckWirelessNetworks();
        // Detects new wireless connections for the automatic activation of profiles
        NetworkChange.NetworkAddressChanged += (_, _) => dispatcher.TryEnqueue(() => networkTimer.Start());
        LocationInfoBar.Closed += (_, _) => locationHintClosed = true;
        Loaded += (_, _) => CheckWirelessNetworks();

        AskResolutionToggle.IsChecked = AppSettings.AskBeforeChangingResolution;
        ConfirmResolutionToggle.IsChecked = AppSettings.ConfirmAfterChangingResolution;
        AutoActivateToggle.IsChecked = AppSettings.DoNotConfirmAutoActivate;
        FirefoxToggle.IsChecked = AppSettings.DoNotConfirmFirefoxRestart;
        StartWithWindowsToggle.IsChecked = AppSettings.StartWithWindows;
    }

    private ProfileItem? Selected => ProfileList.SelectedItem as ProfileItem;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        LoadProfiles();
    }

    private void LoadProfiles()
    {
        string selected = Selected?.Profile.FilePath ?? "";
        string active = AppSettings.LastActivatedProfile;
        List<ProfileGroup> groups;
        try
        {
            groups = ProfileStore.LoadGroups(NetworkAdapters.GetAdapters());
        }
        catch (Exception ex)
        {
            ShowStatus(InfoBarSeverity.Error, Loc.Get("LoadError"), ex.Message);
            groups = new();
        }
        var views = groups.Select(g => new ProfileGroupView(g, g.Profiles.Select(p =>
            new ProfileItem(p, p.FilePath.Equals(active, StringComparison.OrdinalIgnoreCase))))).ToList();
        ProfilesSource.Source = views;
        EmptyState.Visibility = views.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ProfileList.Visibility = views.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        ProfileList.SelectedItem = views.SelectMany(v => v).FirstOrDefault(i => i.Profile.FilePath == selected);
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        bool hasSelection = Selected != null && !applying;
        ActivateButton.IsEnabled = EditButton.IsEnabled = CopyButton.IsEnabled = DeleteButton.IsEnabled = hasSelection;
    }

    private void ProfileList_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();

    private async void ProfileList_DoubleTapped(object sender, Microsoft.UI.Xaml.Input.DoubleTappedRoutedEventArgs e)
    {
        if (Selected != null)
            await ActivateAsync(Selected.Profile);
    }

    private async void Activate_Click(object sender, RoutedEventArgs e)
    {
        if (Selected != null)
            await ActivateAsync(Selected.Profile);
    }

    private void New_Click(object sender, RoutedEventArgs e) => App.Window?.ShowEditor(null);

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (Selected != null)
            App.Window?.ShowEditor(Selected.Profile);
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        if (Selected == null)
            return;
        var copy = Selected.Profile.Clone();
        copy.FilePath = "";
        copy.Name = Loc.Format("CopyOf", copy.Name);
        App.Window?.ShowEditor(copy);
    }

    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (Selected == null)
            return;
        var profile = Selected.Profile;
        var dialog = CreateDialog(Loc.Get("DeleteTitle"), Loc.Format("DeleteMessage", profile.Name));
        dialog.PrimaryButtonText = Loc.Get("DeleteButton/Label");
        dialog.CloseButtonText = Loc.Get("Cancel");
        dialog.DefaultButton = ContentDialogButton.Close;
        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
            return;
        try
        {
            if (await ProfileStore.DeleteAsync(profile))
                LoadProfiles();
        }
        catch (Exception ex)
        {
            ShowStatus(InfoBarSeverity.Error, Loc.Get("DeleteError"), ex.Message);
        }
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => LoadProfiles();

    private void Setting_Click(object sender, RoutedEventArgs e)
    {
        AppSettings.AskBeforeChangingResolution = AskResolutionToggle.IsChecked == true;
        AppSettings.ConfirmAfterChangingResolution = ConfirmResolutionToggle.IsChecked == true;
        AppSettings.DoNotConfirmAutoActivate = AutoActivateToggle.IsChecked == true;
        AppSettings.DoNotConfirmFirefoxRestart = FirefoxToggle.IsChecked == true;
        if (ReferenceEquals(sender, StartWithWindowsToggle))
            AppSettings.StartWithWindows = StartWithWindowsToggle.IsChecked == true;
    }

    private async void About_Click(object sender, RoutedEventArgs e)
    {
        string version = typeof(MainPage).Assembly.GetName().Version?.ToString(3) ?? "";
        var dialog = CreateDialog("Net Profiles mod " + version, Loc.Get("AboutText"));
        dialog.CloseButtonText = "OK";
        await dialog.ShowAsync();
    }

    private void LocationSettings_Click(object sender, RoutedEventArgs e)
        => Process.Start(new ProcessStartInfo("ms-settings:privacy-location") { UseShellExecute = true })?.Dispose();

    // ------------------------------------------------------------------ activation

    public async Task ActivateAsync(Profile profile, string mac = "")
    {
        if (applying)
            return;
        applying = true;
        warnings.Clear();
        UpdateButtons();
        ApplyProgress.Visibility = Visibility.Visible;
        ShowStatus(InfoBarSeverity.Informational, Loc.Format("Activating", profile.Name), "");
        try
        {
            await ProfileApplier.ApplyAsync(profile, mac, this);
            if (warnings.Count == 0)
                ShowStatus(InfoBarSeverity.Success, Loc.Format("Activated", profile.Name), "");
            else
                ShowStatus(InfoBarSeverity.Warning, Loc.Format("ActivatedWithWarnings", profile.Name), string.Join(Environment.NewLine, warnings));
        }
        catch (Exception ex)
        {
            ShowStatus(InfoBarSeverity.Error, Loc.Format("ActivationFailed", profile.Name), ex.Message);
        }
        finally
        {
            applying = false;
            ApplyProgress.Visibility = Visibility.Collapsed;
            LoadProfiles();
        }
    }

    public void ReportStep(ApplyStep step)
        => dispatcher.TryEnqueue(() => StatusInfoBar.Message = Loc.Get("Step" + step));

    public void ReportWarning(ApplyStep step, string message)
        => dispatcher.TryEnqueue(() => warnings.Add(Loc.Get("Step" + step) + " " + message));

    public Task<bool> ConfirmFirefoxRestartAsync()
        => ConfirmAsync(Loc.Get("FirefoxRestartTitle"), Loc.Get("FirefoxRestartMessage"), 10, true);

    public Task<bool> ConfirmResolutionChangeAsync(DisplayMode mode)
        => ConfirmAsync(Loc.Get("ResolutionChangeTitle"), Loc.Format("ResolutionChangeMessage", mode), 20, false);

    public Task<bool> KeepResolutionAsync(DisplayMode mode)
        => ConfirmAsync(Loc.Get("ResolutionKeepTitle"), Loc.Format("ResolutionKeepMessage", mode), 15, false);

    /// <summary>Yes/No dialog which is answered automatically with <paramref name="defaultAnswer"/> after a timeout.</summary>
    private async Task<bool> ConfirmAsync(string title, string message, int timeoutSeconds, bool defaultAnswer)
    {
        var completion = new TaskCompletionSource<bool>();
        dispatcher.TryEnqueue(async () =>
        {
            var dialog = CreateDialog(title, message);
            dialog.PrimaryButtonText = Loc.Get("Yes");
            dialog.CloseButtonText = Loc.Get("No");
            dialog.DefaultButton = defaultAnswer ? ContentDialogButton.Primary : ContentDialogButton.Close;
            int remaining = timeoutSeconds;
            bool timedOut = false;
            var timer = dispatcher.CreateTimer();
            timer.Interval = TimeSpan.FromSeconds(1);
            void UpdateTitle() => dialog.Title = title + " (" + remaining + ")";
            UpdateTitle();
            timer.Tick += (_, _) =>
            {
                if (--remaining <= 0)
                {
                    timer.Stop();
                    timedOut = true;
                    dialog.Hide();
                }
                else
                {
                    UpdateTitle();
                }
            };
            timer.Start();
            var result = await dialog.ShowAsync();
            timer.Stop();
            completion.TrySetResult(timedOut ? defaultAnswer : result == ContentDialogResult.Primary);
        });
        return await completion.Task;
    }

    // ------------------------------------------------------------------ automatic activation by wireless network

    private async void CheckWirelessNetworks()
    {
        List<WirelessConnection> connections;
        List<Profile> profiles;
        List<NetworkAdapterInfo> adapters;
        try
        {
            connections = await Task.Run(Wlan.GetConnections);
            adapters = await Task.Run(NetworkAdapters.GetAdapters);
            profiles = await Task.Run(ProfileStore.LoadAll);
        }
        catch (Exception)
        {
            return;
        }
        bool autoProfiles = profiles.Any(p => p.AutoActivateSsid.Length > 0);
        LocationInfoBar.IsOpen = Wlan.AccessDenied && autoProfiles && !locationHintClosed;

        var connected = connections.ToDictionary(c => c.InterfaceId, c => c.Ssid);
        foreach (var id in lastSsids.Keys.Except(connected.Keys).ToList())
            lastSsids.Remove(id);
        foreach (var connection in connections)
        {
            if (lastSsids.TryGetValue(connection.InterfaceId, out string? last) && last == connection.Ssid)
                continue;
            lastSsids[connection.InterfaceId] = connection.Ssid;
            var adapter = adapters.FirstOrDefault(a => Guid.TryParse(a.InterfaceId, out Guid id) && id == connection.InterfaceId);
            if (adapter == null)
                continue;
            var profile = profiles.FirstOrDefault(p => p.AutoActivateSsid.Equals(connection.Ssid, StringComparison.OrdinalIgnoreCase)
                && p.AdapterMac.Equals(adapter.Mac, StringComparison.OrdinalIgnoreCase));
            if (profile == null || applying)
                continue;
            if (!AppSettings.DoNotConfirmAutoActivate
                && !await ConfirmAsync(Loc.Get("WirelessDetectedTitle"), Loc.Format("WirelessDetectedMessage", connection.Ssid, profile.Name), 20, false))
                continue;
            await ActivateAsync(profile, adapter.Mac);
        }
    }

    // ------------------------------------------------------------------ helpers

    private ContentDialog CreateDialog(string title, string message) => new()
    {
        XamlRoot = XamlRoot,
        Title = title,
        Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
    };

    private void ShowStatus(InfoBarSeverity severity, string title, string message)
    {
        StatusInfoBar.Severity = severity;
        StatusInfoBar.Title = title;
        StatusInfoBar.Message = message;
        StatusInfoBar.IsOpen = true;
    }
}