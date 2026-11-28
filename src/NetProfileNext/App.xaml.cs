// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using Microsoft.UI.Xaml;

namespace NetProfileNext;

public partial class App : Application
{
    public static MainWindow? Window { get; private set; }

    public App()
    {
        InitializeComponent();
        UnhandledException += (_, e) => WriteCrashLog(e.Exception);
    }

    /// <summary>Unhandled exceptions are written to %TEMP%\NetProfileNext-crash.log (for bug reports).</summary>
    private static void WriteCrashLog(Exception exception)
    {
        try
        {
            File.AppendAllText(Path.Combine(Path.GetTempPath(), "NetProfileNext-crash.log"),
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + Environment.NewLine + exception + Environment.NewLine + Environment.NewLine);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        bool minimized = Environment.GetCommandLineArgs().Contains("--minimized");
        Window = new MainWindow(minimized);
        Window.Activate();
        if (minimized)
            Window.HideToTray();
    }
}