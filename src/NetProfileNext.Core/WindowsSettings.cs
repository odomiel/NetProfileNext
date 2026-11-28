// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using System.Diagnostics;

namespace NetProfileNext.Core;

/// <summary>Programs started by profiles.</summary>
public static class WindowsSettings
{
    public static void StartProgram(ProgramToRun program)
    {
        var start = new ProcessStartInfo(program.FileName, program.Arguments)
        {
            WorkingDirectory = Path.GetDirectoryName(program.FileName) ?? "",
            WindowStyle = program.WindowStyle switch
            {
                ProgramWindowStyle.Minimized => ProcessWindowStyle.Minimized,
                ProgramWindowStyle.Maximized => ProcessWindowStyle.Maximized,
                ProgramWindowStyle.Hidden => ProcessWindowStyle.Hidden,
                _ => ProcessWindowStyle.Normal,
            },
        };
        if (program.UserName.Length > 0)
        {
            // Starting as another user requires UseShellExecute = false, the window style has no effect then
            start.UseShellExecute = false;
            start.UserName = program.UserName;
            start.PasswordInClearText = program.Password;
            start.Domain = program.Domain;
        }
        else
        {
            start.UseShellExecute = true;
        }
        Process.Start(start)?.Dispose();
    }
}
