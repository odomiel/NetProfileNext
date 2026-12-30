// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using System.Diagnostics;
using System.Net.NetworkInformation;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using NetProfileNext.Core;
using Windows.Storage.Pickers;

namespace NetProfileNext;

public sealed partial class MainPage : Page, IApplyInteraction
{
    /// <summary>Result of an activation, also shown as notification of the tray icon.</summary>
    public sealed record ActivationResult(InfoBarSeverity Severity, string Title, string Message);

    /// <summary>The page is cached, the tray icon activates favorites through it.</summary>
    public static MainPage? Current { get; private set; }

    private readonly DispatcherQueue dispatcher;
    private readonly List<string> warnings = new();
    private readonly Dictionary<Guid, string> lastSsids = new();
    private readonly DispatcherQueueTimer networkTimer;
    private bool applying;
    private bool locationHintClosed;

    public MainPage()
    {
        InitializeComponent();
        Current = this;
        dispatcher = DispatcherQueue.GetForCurrentThread();
        networkTimer = dispatcher.CreateTimer();
        networkTimer.Interval = TimeSpan.FromSeconds(2);
        networkTimer.IsRepeating = false;
        networkTimer.Tick += (_, _) =>
        {
            LoadProfiles(); // the headers show the current settings of the adapters
            CheckWirelessNetworks();
        };
        // Detects changed addresses and new wireless connections (automatic activation of profiles)
        NetworkChange.NetworkAddressChanged += (_, _) => dispatcher.TryEnqueue(() => networkTimer.Start());
        LocationInfoBar.Closed += (_, _) => locationHintClosed = true;
        Loaded += (_, _) => CheckWirelessNetworks();

        AutoActivateToggle.IsChecked = AppSettings.DoNotConfirmAutoActivate;
        FirefoxToggle.IsChecked = AppSettings.DoNotConfirmFirefoxRestart;
        StartWithWindowsToggle.IsChecked = AppSettings.StartWithWindows;
        CloseToTrayToggle.IsChecked = AppSettings.CloseToTray;
        Loaded += (_, _) => DarkThemeToggle.IsChecked = App.Window?.ActualTheme == ElementTheme.Dark;
        ApplyTexts();
        string language = AppSettings.Language;
        if (language.Length == 0)
        {
            var languages = Windows.Globalization.ApplicationLanguages.Languages;
            language = languages.Count > 0 ? languages[0] : "en-US";
        }
        bool english = language.StartsWith("en", StringComparison.OrdinalIgnoreCase);
        GermanMenuItem.IsChecked = !english;
        EnglishMenuItem.IsChecked = english;
    }

    /// <summary>Assigns all UI texts through Loc (own resource context), because x:Uid follows only the OS language.</summary>
    private void ApplyTexts()
    {
        ProfilesTitle.Text = Loc.Get("ProfilesTitle/Text");
        ActivateButton.Label = Loc.Get("ActivateButton/Label");
        NewButton.Label = Loc.Get("NewButton/Label");
        EditButton.Label = Loc.Get("EditButton/Label");
        CopyButton.Label = Loc.Get("CopyButton/Label");
        DeleteButton.Label = Loc.Get("DeleteButton/Label");
        FavoriteButton.Label = Loc.Get("FavoriteButton/Label");
        RefreshButton.Label = Loc.Get("RefreshButton/Label");
        ExportButton.Label = Loc.Get("ExportButton/Label");
        ImportArchiveButton.Label = Loc.Get("ImportArchiveButton/Label");
        ImportButton.Label = Loc.Get("ImportButton/Label");
        ImportNetProfilesButton.Label = Loc.Get("ImportNetProfilesButton/Label");
        AutoActivateToggle.Label = Loc.Get("AutoActivateToggle/Label");
        FirefoxToggle.Label = Loc.Get("FirefoxToggle/Label");
        StartWithWindowsToggle.Label = Loc.Get("StartWithWindowsToggle/Label");
        CloseToTrayToggle.Label = Loc.Get("CloseToTrayToggle/Label");
        DarkThemeToggle.Label = Loc.Get("DarkThemeToggle/Label");
        LanguageButton.Label = Loc.Get("LanguageButton/Label");
        AboutButton.Label = Loc.Get("AboutButton/Label");
        EmptyStateText.Text = Loc.Get("EmptyStateText/Text");
        EmptyStateButton.Content = Loc.Get("EmptyStateButton/Content");
        LocationInfoBar.Title = Loc.Get("LocationInfoBar/Title");
        LocationInfoBar.Message = Loc.Get("LocationInfoBar/Message");
        LocationSettingsButton.Content = Loc.Get("LocationSettingsButton/Content");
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
        bool IsActive(Profile p) => p.FilePath.Equals(active, StringComparison.OrdinalIgnoreCase);
        var collapsed = AppSettings.CollapsedGroups;
        // Favorites first (with the name of their adapter), then the other profiles grouped by adapter
        var views = new List<ProfileGroupView>();
        var favorites = groups.SelectMany(g => g.Profiles.Where(p => p.IsFavorite).Select(p => new ProfileItem(p, IsActive(p), g.Name)))
            .OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        if (favorites.Count > 0)
            views.Add(new ProfileGroupView(ProfileGroupView.FavoritesKey, Loc.Get("FavoritesGroup"), "\uE735", favorites,
                collapsed.Contains(ProfileGroupView.FavoritesKey)));
        foreach (var group in groups)
        {
            var items = group.Profiles.Where(p => !p.IsFavorite).Select(p => new ProfileItem(p, IsActive(p))).ToList();
            if (items.Count > 0)
                views.Add(ProfileGroupView.ForAdapter(group, items, collapsed.Contains(group.Mac)));
        }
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
        FavoriteButton.IsEnabled = hasSelection;
        FavoriteButton.IsChecked = Selected?.Profile.IsFavorite == true;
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

    private async void Favorite_Click(object sender, RoutedEventArgs e)
    {
        if (Selected == null)
            return;
        var profile = Selected.Profile.Clone();
        profile.IsFavorite = FavoriteButton.IsChecked == true;
        try
        {
            if (!await ProfileStore.SaveAsync(profile))
                ShowStatus(InfoBarSeverity.Error, Loc.Get("ErrorElevation"), "");
        }
        catch (Exception ex)
        {
            ShowStatus(InfoBarSeverity.Error, Loc.Get("ErrorSave"), Describe(ex));
        }
        LoadProfiles();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => LoadProfiles();

    private void GroupHeader_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not string key)
            return;
        var collapsed = AppSettings.CollapsedGroups;
        if (!collapsed.Remove(key))
            collapsed.Add(key);
        AppSettings.CollapsedGroups = collapsed;
        LoadProfiles();
    }

    private void Setting_Click(object sender, RoutedEventArgs e)
    {
        AppSettings.DoNotConfirmAutoActivate = AutoActivateToggle.IsChecked == true;
        AppSettings.DoNotConfirmFirefoxRestart = FirefoxToggle.IsChecked == true;
        if (ReferenceEquals(sender, StartWithWindowsToggle))
            AppSettings.StartWithWindows = StartWithWindowsToggle.IsChecked == true;
        if (ReferenceEquals(sender, CloseToTrayToggle))
        {
            AppSettings.CloseToTray = CloseToTrayToggle.IsChecked == true;
            App.Window?.UpdateTray();
        }
    }

    private void DarkTheme_Click(object sender, RoutedEventArgs e)
    {
        var theme = DarkThemeToggle.IsChecked == true ? ElementTheme.Dark : ElementTheme.Light;
        AppSettings.Theme = theme.ToString();
        App.Window?.ApplyTheme(theme);
    }

    private void LanguageMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioMenuFlyoutItem item || item.Tag is not string language)
            return;
        AppSettings.Language = language;
        // The resource context language is fixed per process, so the program restarts itself.
        if (Environment.ProcessPath is string exe)
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
        App.Window?.Exit();
    }

    private async void Export_Click(object sender, RoutedEventArgs e)
    {
        List<Profile> profiles;
        try
        {
            profiles = ProfileStore.LoadAll();
        }
        catch (Exception ex)
        {
            ShowStatus(InfoBarSeverity.Error, Loc.Get("ExportError"), Describe(ex));
            return;
        }
        if (profiles.Count == 0)
        {
            ShowStatus(InfoBarSeverity.Warning, Loc.Get("ExportEmpty"), "");
            return;
        }
        var picker = new FileSavePicker { SuggestedFileName = "NetProfileNext-" + DateTime.Now.ToString("yyyy-MM-dd") };
        WinRT.Interop.InitializeWithWindow.Initialize(picker, App.Window!.Handle);
        picker.FileTypeChoices.Add(Loc.Get("ExportFileType"), new List<string> { ".zip" });
        string? path = (await picker.PickSaveFileAsync())?.Path;
        if (path == null)
            return;
        try
        {
            int count = await Task.Run(() => ProfileArchive.Export(profiles, path));
            ShowStatus(InfoBarSeverity.Success, Loc.Format("ExportDone", count), path);
        }
        catch (Exception ex)
        {
            ShowStatus(InfoBarSeverity.Error, Loc.Get("ExportError"), Describe(ex));
        }
    }

    private async void ImportArchive_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        WinRT.Interop.InitializeWithWindow.Initialize(picker, App.Window!.Handle);
        picker.FileTypeFilter.Add(".zip");
        string? path = (await picker.PickSingleFileAsync())?.Path;
        if (path != null)
            await ImportAsync(() => ProfileArchive.Read(path), path);
    }

    private async void Import_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        WinRT.Interop.InitializeWithWindow.Initialize(picker, App.Window!.Handle);
        picker.FileTypeFilter.Add(".cfg");
        string? path = (await picker.PickSingleFileAsync())?.Path;
        if (path != null)
            await ImportAsync(() => TcpIpManagerImport.Read(path), path);
    }

    private async void ImportNetProfiles_Click(object sender, RoutedEventArgs e)
    {
        string? path = await FolderDialog.PickAsync(App.Window!.Handle, Loc.Get("ImportFolderTitle"));
        if (path != null)
            await ImportAsync(() => NetProfilesImport.Read(path), path);
    }

    /// <summary>
    /// Imports the profiles of another program: the user assigns the profiles of each source (connection name or
    /// MAC address) to an adapter, profiles that already exist for that adapter are skipped.
    /// </summary>
    private async Task ImportAsync(Func<List<ImportedProfile>> read, string location)
    {
        List<ImportedProfile> imported;
        try
        {
            imported = await Task.Run(read);
        }
        catch (Exception ex)
        {
            ShowStatus(InfoBarSeverity.Error, Loc.Get("ImportError"), ex.Message);
            return;
        }
        if (imported.Count == 0)
        {
            ShowStatus(InfoBarSeverity.Warning, Loc.Get("ImportEmpty"), location);
            return;
        }

        var adapters = NetworkAdapters.GetAdapters();
        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(new TextBlock { Text = Loc.Format("ImportIntro", imported.Count), TextWrapping = TextWrapping.Wrap });
        var choices = new Dictionary<string, ComboBox>();
        foreach (var source in imported.GroupBy(i => i.Source))
        {
            var items = new List<string> { Loc.Get("ImportSkip") };
            items.AddRange(adapters.Select(a => a.DisplayName));
            int match = adapters.FindIndex(a => a.Name.Equals(source.Key, StringComparison.OrdinalIgnoreCase)
                || a.Mac.Equals(source.Key, StringComparison.OrdinalIgnoreCase));
            string header = source.Key.Length == 0 ? Loc.Format("ImportConnection", Loc.Get("ImportNoConnection"), source.Count())
                : source.Key.Contains(':') ? Loc.Format("ImportAdapter", match >= 0 ? adapters[match].DisplayName + " (" + source.Key + ")" : source.Key, source.Count())
                : Loc.Format("ImportConnection", source.Key, source.Count());
            var box = new ComboBox
            {
                Header = header,
                ItemsSource = items,
                SelectedIndex = match + 1,
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };
            choices[source.Key] = box;
            panel.Children.Add(box);
        }
        var dialog = CreateDialog(Loc.Get("ImportTitle"), "");
        dialog.Content = new ScrollViewer { Content = panel };
        dialog.PrimaryButtonText = Loc.Get("ImportConfirm");
        dialog.CloseButtonText = Loc.Get("Cancel");
        dialog.DefaultButton = ContentDialogButton.Primary;
        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
            return;

        var existing = ProfileStore.LoadAll().Select(p => p.AdapterMac.ToUpperInvariant() + "|" + p.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        int count = 0;
        var skipped = new List<string>();
        var unassigned = new List<string>();
        var notes = new List<string>();
        try
        {
            foreach (var item in imported)
            {
                int index = choices[item.Source].SelectedIndex;
                if (index < 1)
                {
                    unassigned.Add(item.Profile.Name);
                    continue;
                }
                item.Profile.AdapterMac = adapters[index - 1].Mac;
                if (!existing.Add(item.Profile.AdapterMac.ToUpperInvariant() + "|" + item.Profile.Name))
                {
                    skipped.Add(item.Profile.Name);
                    continue;
                }
                if (!await ProfileStore.SaveAsync(item.Profile))
                {
                    ShowStatus(InfoBarSeverity.Error, Loc.Get("ErrorElevation"), "");
                    LoadProfiles();
                    return;
                }
                count++;
                if (item.Notes != ImportNotes.None)
                    notes.Add(item.Profile.Name + ": " + DescribeNotes(item.Notes));
            }
        }
        catch (Exception ex)
        {
            ShowStatus(InfoBarSeverity.Error, Loc.Get("ImportError"), ex.Message);
            LoadProfiles();
            return;
        }
        LoadProfiles();

        var details = new List<string>();
        if (skipped.Count > 0) details.Add(Loc.Format("ImportExisting", string.Join(", ", skipped)));
        if (unassigned.Count > 0) details.Add(Loc.Format("ImportUnassigned", string.Join(", ", unassigned)));
        details.AddRange(notes);
        ShowStatus(details.Count == 0 ? InfoBarSeverity.Success : InfoBarSeverity.Informational,
            Loc.Format("ImportDone", count), string.Join(Environment.NewLine, details));
    }

    private static string DescribeNotes(ImportNotes notes)
    {
        var parts = new List<string>();
        var unsupported = Enum.GetValues<ImportNotes>()
            .Where(n => n is not ImportNotes.None and not ImportNotes.IncompleteIp && notes.HasFlag(n))
            .Select(n => Loc.Get("ImportNote" + n)).ToList();
        if (unsupported.Count > 0)
            parts.Add(Loc.Format("ImportUnsupported", string.Join(", ", unsupported)));
        if (notes.HasFlag(ImportNotes.IncompleteIp))
            parts.Add(Loc.Get("ImportNoteIncompleteIp"));
        return string.Join("; ", parts);
    }

    private async void About_Click(object sender, RoutedEventArgs e)
    {
        string version = typeof(MainPage).Assembly.GetName().Version?.ToString(3) ?? "";
        var dialog = CreateDialog("NetProfileNext " + version, Loc.Get("AboutText"));
        dialog.PrimaryButtonText = Loc.Get("LicensesButton");
        dialog.CloseButtonText = "OK";
        dialog.DefaultButton = ContentDialogButton.Close;
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            ShowLicenses();
    }

    /// <summary>
    /// Writes the license texts embedded in the program (LICENSE, LICENSE-EXCEPTION.md, THIRD_PARTY_LICENSES.md and the
    /// texts of the bundled components) to a temporary folder and opens it in Explorer.
    /// </summary>
    private void ShowLicenses()
    {
        try
        {
            string folder = Path.Combine(Path.GetTempPath(), "NetProfileNext-licenses");
            Directory.CreateDirectory(folder);
            var assembly = typeof(MainPage).Assembly;
            foreach (string name in assembly.GetManifestResourceNames().Where(n => n.StartsWith("licenses/", StringComparison.Ordinal)))
            {
                using var source = assembly.GetManifestResourceStream(name)!;
                string file = Path.GetFileName(name);
                if (!file.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                    file += ".txt";
                using var target = File.Create(Path.Combine(folder, file));
                source.CopyTo(target);
            }
            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + folder + "\"") { UseShellExecute = true })?.Dispose();
        }
        catch (Exception ex)
        {
            ShowStatus(InfoBarSeverity.Error, Loc.Get("LicensesError"), Describe(ex));
        }
    }

    private void LocationSettings_Click(object sender, RoutedEventArgs e)
        => Process.Start(new ProcessStartInfo("ms-settings:privacy-location") { UseShellExecute = true })?.Dispose();

    // ------------------------------------------------------------------ activation

    public async Task<ActivationResult?> ActivateAsync(Profile profile, string mac = "")
    {
        if (applying)
            return null;
        applying = true;
        warnings.Clear();
        UpdateButtons();
        ApplyProgress.Visibility = Visibility.Visible;
        ShowStatus(InfoBarSeverity.Informational, Loc.Format("Activating", profile.Name), "");
        ActivationResult result;
        try
        {
            await ProfileApplier.ApplyAsync(profile, mac, this);
            result = warnings.Count == 0
                ? new(InfoBarSeverity.Success, Loc.Format("Activated", profile.Name), "")
                : new(InfoBarSeverity.Warning, Loc.Format("ActivatedWithWarnings", profile.Name), string.Join(Environment.NewLine, warnings));
        }
        catch (Exception ex)
        {
            result = new(InfoBarSeverity.Error, Loc.Format("ActivationFailed", profile.Name), Describe(ex));
        }
        finally
        {
            applying = false;
            ApplyProgress.Visibility = Visibility.Collapsed;
            LoadProfiles();
        }
        ShowStatus(result.Severity, result.Title, result.Message);
        App.Window?.NotifyIfHidden(result);
        return result;
    }

    public void ReportStep(ApplyStep step)
        => dispatcher.TryEnqueue(() => StatusInfoBar.Message = Loc.Get("Step" + step));

    public void ReportWarning(ApplyStep step, Exception error)
    {
        string message = error is NoDhcpLeaseException ? Loc.Get("NoDhcpLease") : error.Message;
        dispatcher.TryEnqueue(() => warnings.Add(Loc.Get("Step" + step) + " " + message));
    }

    public Task<bool> ConfirmFirefoxRestartAsync()
        => ConfirmAsync(Loc.Get("FirefoxRestartTitle"), Loc.Get("FirefoxRestartMessage"), 10, true);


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

    /// <summary>Error text for the user; the trimmed program has no messages for some framework exceptions.</summary>
    private static string Describe(Exception ex) => ex.Message.Length > 0 ? ex.Message : ex.GetType().Name;

    private ContentDialog CreateDialog(string title, string message) => new()
    {
        XamlRoot = XamlRoot,
        RequestedTheme = ActualTheme, // dialogs don't inherit the theme of the page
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