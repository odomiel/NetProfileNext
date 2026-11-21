namespace NetProfilesMod.Core;

public enum ApplyStep { TcpIp, Drives, Printer, Internet, Programs, Wallpaper, Resolution }

/// <summary>Interaction with the user while a profile is activated (implemented by the user interface).</summary>
public interface IApplyInteraction
{
    void ReportStep(ApplyStep step);
    void ReportWarning(ApplyStep step, string message);
    Task<bool> ConfirmFirefoxRestartAsync();
    Task<bool> ConfirmResolutionChangeAsync(DisplayMode mode);
    /// <summary>Asked after changing the resolution, returns false (or times out) to restore the previous one.</summary>
    Task<bool> KeepResolutionAsync(DisplayMode mode);
}

/// <summary>Activates a profile, in the same order as the classic version.</summary>
public static class ProfileApplier
{
    /// <param name="mac">MAC address of the adapter to configure, empty for the adapter of the profile.</param>
    public static async Task ApplyAsync(Profile profile, string mac, IApplyInteraction ui, CancellationToken cancel = default)
    {
        AppSettings.LastActivatedProfile = profile.FilePath;

        if (profile.HasTcpIpSettings)
        {
            ui.ReportStep(ApplyStep.TcpIp);
            await Step(ApplyStep.TcpIp, ui, () => ApplyTcpIpAsync(profile, mac));
        }
        cancel.ThrowIfCancellationRequested();

        ui.ReportStep(ApplyStep.Drives);
        await Task.Run(() =>
        {
            foreach (string letter in AppSettings.MappedDrives)
                WindowsSettings.DisconnectDrive(letter);
            var mapped = new List<string>();
            foreach (var drive in profile.MappedDrives)
            {
                int error = WindowsSettings.ConnectDrive(drive);
                if (error == 0)
                    mapped.Add(drive.Letter);
                else
                    ui.ReportWarning(ApplyStep.Drives, drive.Letter + " " + drive.RemotePath + ": " + new System.ComponentModel.Win32Exception(error).Message);
            }
            AppSettings.MappedDrives = mapped;
        }, cancel);

        if (profile.DefaultPrinter.Length > 0)
        {
            ui.ReportStep(ApplyStep.Printer);
            await Step(ApplyStep.Printer, ui, () => Task.Run(() => WindowsSettings.SetDefaultPrinter(profile.DefaultPrinter)));
        }
        cancel.ThrowIfCancellationRequested();

        if (profile.ApplyToWindows || profile.ApplyToFirefox)
        {
            ui.ReportStep(ApplyStep.Internet);
            if (profile.ApplyToWindows)
            {
                await Step(ApplyStep.Internet, ui, () => Task.Run(() =>
                {
                    ProxySettings.Apply(profile);
                    if (profile.Homepage.Trim().Length > 0)
                        WindowsSettings.SetHomepage(profile.Homepage.Trim());
                }));
            }
            if (profile.ApplyToFirefox)
            {
                await Step(ApplyStep.Internet, ui, async () =>
                {
                    var firefox = new FirefoxSettings();
                    firefox.SetProxy(profile);
                    if (profile.Homepage.Trim().Length > 0)
                        firefox.SetString("browser.startup.homepage", profile.Homepage.Trim());
                    bool restart = FirefoxSettings.GetRunningProcesses().Count > 0
                        && (AppSettings.DoNotConfirmFirefoxRestart || await ui.ConfirmFirefoxRestartAsync());
                    await Task.Run(() => firefox.Save(restart));
                });
            }
        }
        cancel.ThrowIfCancellationRequested();

        if (profile.Programs.Count > 0)
        {
            ui.ReportStep(ApplyStep.Programs);
            foreach (var program in profile.Programs)
                await Step(ApplyStep.Programs, ui, () => Task.Run(() => WindowsSettings.StartProgram(program)));
        }

        if (profile.Wallpaper.Length > 0 && File.Exists(profile.Wallpaper))
        {
            ui.ReportStep(ApplyStep.Wallpaper);
            await Step(ApplyStep.Wallpaper, ui, () => Task.Run(() => WindowsSettings.SetWallpaper(profile.Wallpaper)));
        }

        if (profile.TryGetResolution(out int width, out int height))
        {
            var target = new DisplayMode(width, height);
            var current = DisplaySettings.GetCurrent();
            if (current.Width != width || current.Height != height)
            {
                ui.ReportStep(ApplyStep.Resolution);
                if (!AppSettings.AskBeforeChangingResolution || await ui.ConfirmResolutionChangeAsync(target))
                {
                    await Step(ApplyStep.Resolution, ui, async () =>
                    {
                        DisplaySettings.SetResolution(target);
                        if (AppSettings.ConfirmAfterChangingResolution && !await ui.KeepResolutionAsync(target))
                            DisplaySettings.SetResolution(current);
                    });
                }
            }
        }
    }

    private static async Task Step(ApplyStep step, IApplyInteraction ui, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ui.ReportWarning(step, ex.Message);
        }
    }

    private static async Task ApplyTcpIpAsync(Profile profile, string mac)
    {
        string relative = AppPaths.RelativeProfilePath(profile.FilePath);
        // The service of the classic version applies the settings without UAC prompt
        string? status = await ServiceClient.ApplyIpAsync(relative, mac);
        if (status == null)
        {
            if (!await ElevatedHelper.RunAsync("applyip", relative, mac))
                throw new InvalidOperationException("The TCP/IP settings have not been applied, administrator rights have been denied.");
        }
        else if (status != "OK")
        {
            throw new InvalidOperationException(status);
        }
    }
}