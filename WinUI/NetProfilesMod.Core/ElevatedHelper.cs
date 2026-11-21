using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Text;

namespace NetProfilesMod.Core;

/// <summary>Starts NetProfilesMod.Helper.exe with administrator rights (UAC prompt).</summary>
public static class ElevatedHelper
{
    private const int ErrorCancelled = 1223;

    /// <summary>Returns false if the user denied the UAC prompt, throws if the helper reports an error.</summary>
    public static async Task<bool> RunAsync(params string[] arguments)
    {
        string errorFile = Path.Combine(Path.GetTempPath(), "NetProfilesMod-" + Guid.NewGuid() + ".txt");
        var start = new ProcessStartInfo(AppPaths.HelperExecutable)
        {
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
        };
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

/// <summary>Client of the service "Net Profiles mod" (installed by the classic version) for applying TCP/IP settings.</summary>
public static class ServiceClient
{
    public const string PipeName = "NetProfilesMod";

    /// <summary>Sends a request to the service. Returns null if the service isn't available.</summary>
    public static async Task<string?> ApplyIpAsync(string relativeProfilePath, string mac)
    {
        using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut);
        try
        {
            await pipe.ConnectAsync(1500);
        }
        catch (TimeoutException)
        {
            return null;
        }
        // Protocol of AppModule.NamedPipes: length (Int32) followed by the UTF-8 encoded text
        byte[] request = Encoding.UTF8.GetBytes(relativeProfilePath + "|" + mac);
        await pipe.WriteAsync(BitConverter.GetBytes(request.Length));
        await pipe.WriteAsync(request);
        await pipe.FlushAsync();

        byte[] lengthBytes = new byte[4];
        await pipe.ReadExactlyAsync(lengthBytes);
        byte[] response = new byte[BitConverter.ToInt32(lengthBytes)];
        await pipe.ReadExactlyAsync(response);
        return Encoding.UTF8.GetString(response);
    }
}