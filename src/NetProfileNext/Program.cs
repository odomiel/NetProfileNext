// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using NetProfileNext.Core;

namespace NetProfileNext;

/// <summary>
/// Entry point. Besides the user interface the program performs the operations that require administrator rights,
/// it starts itself elevated (UAC prompt, see <see cref="ElevatedHelper"/>) with these arguments:
///   --elevated --error-file &lt;file&gt; applyip &lt;profile relative to the profiles folder&gt; &lt;MAC address&gt;
///   --elevated --error-file &lt;file&gt; save &lt;source file&gt; &lt;target file&gt; &lt;old location or ""&gt;
///   --elevated --error-file &lt;file&gt; delete &lt;target file&gt;
/// Only profiles inside the profiles folder are applied, written or deleted.
/// </summary>
public static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--elevated")
            return RunElevatedCommand(args.Skip(1).ToList());

        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(p =>
        {
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            _ = new App();
        });
        return 0;
    }

    private static int RunElevatedCommand(List<string> arguments)
    {
        string errorFile = "";
        try
        {
            if (arguments.Count >= 2 && arguments[0] == "--error-file")
            {
                errorFile = arguments[1];
                arguments.RemoveRange(0, 2);
            }
            string Arg(int i) => arguments.Count > i ? arguments[i] : "";

            switch (Arg(0))
            {
                case "applyip":
                    if (!TcpIpSettings.ApplyProfile(Arg(1), Arg(2)))
                        return ElevatedHelper.ExitNoDhcpLease;
                    break;
                case "save":
                    ProfileStore.SaveFile(Arg(1), Arg(2), Arg(3));
                    break;
                case "delete":
                    ProfileStore.DeleteFile(Arg(1));
                    break;
                default:
                    throw new ArgumentException("Unknown command '" + Arg(0) + "'.");
            }
            return 0;
        }
        catch (Exception ex)
        {
            if (errorFile.Length > 0)
            {
                try { File.WriteAllText(errorFile, ex.Message); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
            return 1;
        }
    }
}