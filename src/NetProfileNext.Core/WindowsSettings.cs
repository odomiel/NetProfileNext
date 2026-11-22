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
