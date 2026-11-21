using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace NetProfilesMod.App;

public sealed partial class MainWindow : Window
{
    public MainWindow(bool minimized)
    {
        InitializeComponent();
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "NetProfilesMod.ico"));
        AppWindow.Resize(new SizeInt32(960, 680));
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = 640;
            presenter.PreferredMinimumHeight = 480;
            if (minimized)
                presenter.Minimize();
        }
        RootFrame.Navigate(typeof(MainPage));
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