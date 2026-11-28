// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Graphics;

namespace NetProfileNext;

public sealed partial class MainWindow : Window
{
    private TrayIcon? tray;
    private bool exiting;

    public MainWindow(bool minimized)
    {
        InitializeComponent();
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "NetProfileNext.ico"));
        AppWindow.Resize(new SizeInt32(960, 680));
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = 640;
            presenter.PreferredMinimumHeight = 480;
            // With the tray icon the program starts hidden (App.OnLaunched)
            if (minimized && !Core.AppSettings.CloseToTray)
                presenter.Minimize();
        }
        ApplyTheme(Core.AppSettings.Theme switch { "Light" => ElementTheme.Light, "Dark" => ElementTheme.Dark, _ => ElementTheme.Default });
        RootFrame.Navigate(typeof(MainPage));

        // With the tray icon, closing the window only hides it
        AppWindow.Closing += (_, e) =>
        {
            if (tray != null && !exiting)
            {
                e.Cancel = true;
                AppWindow.Hide();
            }
        };
        Closed += (_, _) => tray?.Dispose();
        UpdateTray();
    }

    /// <summary>Creates or removes the tray icon according to the setting.</summary>
    public void UpdateTray()
    {
        if (Core.AppSettings.CloseToTray && tray == null)
        {
            tray = new TrayIcon(Handle, Path.Combine(AppContext.BaseDirectory, "Assets", "NetProfileNext.ico"), "NetProfileNext")
            {
                GetItems = GetFavoriteMenuItems,
                EmptyText = Loc.Get("TrayNoFavorites"),
                OpenText = Loc.Get("TrayOpen"),
                ExitText = Loc.Get("TrayExit"),
            };
            tray.OpenRequested += ShowFromTray;
            tray.ExitRequested += Exit;
        }
        else if (!Core.AppSettings.CloseToTray && tray != null)
        {
            tray.Dispose();
            tray = null;
        }
    }

    private IReadOnlyList<TrayMenuItem> GetFavoriteMenuItems()
    {
        string active = Core.AppSettings.LastActivatedProfile;
        return Core.ProfileStore.LoadAll().Where(p => p.IsFavorite)
            .OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(p => new TrayMenuItem(p.Name, p.FilePath.Equals(active, StringComparison.OrdinalIgnoreCase),
                () => DispatcherQueue.TryEnqueue(async () =>
                {
                    if (MainPage.Current != null)
                        await MainPage.Current.ActivateAsync(p);
                })))
            .ToList();
    }

    public void ShowFromTray()
    {
        AppWindow.Show();
        if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
            presenter.Restore();
        Activate();
    }

    /// <summary>Starts hidden in the notification area (autostart with --minimized).</summary>
    public void HideToTray()
    {
        if (tray != null)
            AppWindow.Hide();
    }

    /// <summary>Ends the program (also when the window is only hidden).</summary>
    public void Exit()
    {
        exiting = true;
        tray?.Dispose();
        tray = null;
        Close();
    }

    /// <summary>While the window is hidden the result of an activation is shown as notification.</summary>
    public void NotifyIfHidden(MainPage.ActivationResult result)
    {
        if (tray == null || AppWindow.IsVisible)
            return;
        uint kind = result.Severity switch { InfoBarSeverity.Error => 3u, InfoBarSeverity.Warning => 2u, _ => 1u };
        tray.ShowBalloon(result.Title, result.Message, kind);
    }

    /// <summary>Theme actually shown (light or dark, also when the Windows setting is followed).</summary>
    public ElementTheme ActualTheme => RootFrame.ActualTheme;

    /// <summary>Applies a theme to the content and the title bar (Default follows the Windows setting).</summary>
    public void ApplyTheme(ElementTheme theme)
    {
        RootFrame.RequestedTheme = theme;
        AppWindow.TitleBar.PreferredTheme = theme switch
        {
            ElementTheme.Light => TitleBarTheme.Light,
            ElementTheme.Dark => TitleBarTheme.Dark,
            _ => TitleBarTheme.UseDefaultAppMode,
        };
    }

    public IntPtr Handle => WinRT.Interop.WindowNative.GetWindowHandle(this);

    public void ShowEditor(Core.Profile? profile) => RootFrame.Navigate(typeof(ProfileEditorPage), profile);

    public void ShowProfiles()
    {
        if (RootFrame.CanGoBack)
            RootFrame.GoBack();
        else
            RootFrame.Navigate(typeof(MainPage));
    }
}