// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using System.ComponentModel;
using System.Diagnostics;

namespace NetProfileNext.Core;

/// <summary>Starts the program itself with administrator rights (UAC prompt) for one operation, see Program.cs.</summary>
public static class ElevatedHelper
{
    private const int ErrorCancelled = 1223;

    /// <summary>Exit code of "applyip" when the profile uses DHCP and no DHCP server answered in time.</summary>
    public const int ExitNoDhcpLease = 2;

    /// <summary>
    /// Returns false if the user denied the UAC prompt, throws if the helper reports an error
    /// (<see cref="NoDhcpLeaseException"/> for <see cref="ExitNoDhcpLease"/>).
    /// </summary>
    public static async Task<bool> RunAsync(params string[] arguments)
    {
        string errorFile = Path.Combine(Path.GetTempPath(), "NetProfileNext-" + Guid.NewGuid() + ".txt");
        var start = new ProcessStartInfo(AppPaths.Executable)
        {
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
        };
        start.ArgumentList.Add("--elevated");
        start.ArgumentList.Add("--error-file");
        start.ArgumentList.Add(errorFile);
        foreach (string argument in arguments)
            start.ArgumentList.Add(argument);

        Process? process;
        try
        {
            process = Process.Start(start);
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            return false;
        }
        if (process == null)
            return false;
        await process.WaitForExitAsync();
        if (process.ExitCode == ExitNoDhcpLease)
        {
            TryDelete(errorFile);
            throw new NoDhcpLeaseException();
        }
        if (process.ExitCode != 0)
        {
            string message = File.Exists(errorFile) ? await File.ReadAllTextAsync(errorFile) : "Exit code " + process.ExitCode;
            TryDelete(errorFile);
            throw new InvalidOperationException(message);
        }
        TryDelete(errorFile);
        return true;
    }

    private static void TryDelete(string file)
    {
        try { File.Delete(file); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}

/// <summary>DHCP has been enabled, but no DHCP server answered in time (the user interface shows its own text).</summary>
public sealed class NoDhcpLeaseException()
    : Exception("DHCP has been enabled, but no DHCP server has answered.");
