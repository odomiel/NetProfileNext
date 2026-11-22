using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace NetProfileNext;

public sealed partial class MainWindow : Window
{
    public MainWindow(bool minimized)
    {
        InitializeComponent();
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "NetProfileNext.ico"));
        AppWindow.Resize(new SizeInt32(960, 680));
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = 640;
            presenter.PreferredMinimumHeight = 480;
            if (minimized)
                presenter.Minimize();
        }
        ApplyTheme(Core.AppSettings.Theme switch { "Light" => ElementTheme.Light, "Dark" => ElementTheme.Dark, _ => ElementTheme.Default });
        RootFrame.Navigate(typeof(MainPage));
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