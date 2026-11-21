using Microsoft.UI.Xaml;

namespace NetProfilesMod.App;

public partial class App : Application
{
    public static MainWindow? Window { get; private set; }

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Window = new MainWindow(Environment.GetCommandLineArgs().Contains("--minimized"));
        Window.Activate();
    }
}