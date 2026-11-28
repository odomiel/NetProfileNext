// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

namespace NetProfileNext.Core;

public enum ApplyStep { TcpIp, Internet, Programs }

/// <summary>Interaction with the user while a profile is activated (implemented by the user interface).</summary>
public interface IApplyInteraction
{
    void ReportStep(ApplyStep step);
    void ReportWarning(ApplyStep step, string message);
    Task<bool> ConfirmFirefoxRestartAsync();

}

/// <summary>Activates a profile, in the same order as Net Profiles mod.</summary>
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


        if (profile.ApplyToWindows || profile.ApplyToFirefox)
        {
            ui.ReportStep(ApplyStep.Internet);
            if (profile.ApplyToWindows)
            {
                // The homepage only applies to Firefox: Windows 11 has no Internet Explorer and Edge ignores its setting
                await Step(ApplyStep.Internet, ui, () => Task.Run(() => ProxySettings.Apply(profile)));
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
        if (!await ElevatedHelper.RunAsync("applyip", relative, mac))
            throw new InvalidOperationException("The TCP/IP settings have not been applied, administrator rights have been denied.");
    }
}