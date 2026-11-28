// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using System.Diagnostics;
using System.Text.RegularExpressions;

namespace NetProfileNext.Core;

/// <summary>Proxy and homepage settings of Firefox, written to prefs.js of the profile in use.</summary>
public sealed class FirefoxSettings
{
    private readonly string prefsFile = "";
    private readonly List<string> prefs = new();

    public FirefoxSettings()
    {
        string firefoxFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mozilla", "Firefox");
        string profilePath = FindProfile(Path.Combine(firefoxFolder, "profiles.ini"));
        if (profilePath.Length == 0)
            return;
        if (!Path.IsPathRooted(profilePath))
            profilePath = Path.Combine(firefoxFolder, profilePath);
        prefsFile = Path.Combine(profilePath, "prefs.js");
        if (File.Exists(prefsFile))
            prefs.AddRange(File.ReadAllLines(prefsFile));
    }

    public bool ProfileFound => prefsFile.Length > 0;

    /// <summary>
    /// Since Firefox 67 each installation uses the default profile of its [Install...] section, older versions the
    /// profile marked with Default=1.
    /// </summary>
    internal static string FindProfile(string iniFile)
    {
        if (!File.Exists(iniFile))
            return "";
        string section = "", installDefault = "", legacyDefault = "", firstProfile = "";
        string path = "";
        bool isDefault = false;
        void EndSection()
        {
            if (section.StartsWith("Profile", StringComparison.OrdinalIgnoreCase) && path.Length > 0)
            {
                if (firstProfile.Length == 0) firstProfile = path;
                if (isDefault && legacyDefault.Length == 0) legacyDefault = path;
            }
            path = "";
            isDefault = false;
        }
        foreach (string raw in File.ReadAllLines(iniFile))
        {
            string line = raw.Trim();
            if (line.StartsWith('['))
            {
                EndSection();
                section = line.Trim('[', ']');
                continue;
            }
            int eq = line.IndexOf('=');
            if (eq < 0) continue;
            string key = line[..eq].Trim(), value = line[(eq + 1)..].Trim().Replace('/', Path.DirectorySeparatorChar);
            if (section.StartsWith("Install", StringComparison.OrdinalIgnoreCase) && key.Equals("Default", StringComparison.OrdinalIgnoreCase) && installDefault.Length == 0)
                installDefault = value;
            else if (key.Equals("Path", StringComparison.OrdinalIgnoreCase))
                path = value;
            else if (key.Equals("Default", StringComparison.OrdinalIgnoreCase))
                isDefault = value == "1";
        }
        EndSection();
        return installDefault.Length > 0 ? installDefault : legacyDefault.Length > 0 ? legacyDefault : firstProfile;
    }

    private void SetPref(string name, string? value)
    {
        string prefix = "user_pref(\"" + name + "\", ";
        prefs.RemoveAll(l => l.StartsWith(prefix, StringComparison.Ordinal));
        if (value != null)
            prefs.Add(prefix + value + ");");
    }

    public void SetString(string name, string value) => SetPref(name, value.Length == 0 ? null : "\"" + value.Replace("\"", "") + "\"");
    public void SetInt(string name, int value) => SetPref(name, value.ToString());
    public void SetBool(string name, bool value) => SetPref(name, value ? "true" : "false");

    private void SetPort(string name, string port) => SetPref(name, int.TryParse(port, out int p) ? p.ToString() : null);

    public void SetProxy(Profile profile)
    {
        var proxy = ProxyConfiguration.Parse(profile.ProxyServer);
        if (!profile.UseProxy)
        {
            SetString("network.proxy.autoconfig_url", profile.AutoConfigUrl);
            SetInt("network.proxy.type", profile.AutoConfigUrl.Length > 0 ? 2 : 5);
            return;
        }
        if (proxy.IsEmpty)
        {
            SetInt("network.proxy.type", 0);
            return;
        }
        bool shared = proxy.Global != "";
        if (shared)
        {
            proxy.Http = proxy.Https = proxy.Ftp = proxy.Socks = proxy.Global;
            proxy.HttpPort = proxy.HttpsPort = proxy.FtpPort = proxy.SocksPort = proxy.GlobalPort;
        }
        SetInt("network.proxy.type", 1);
        SetBool("network.proxy.share_proxy_settings", shared);
        SetString("network.proxy.http", proxy.Http); SetPort("network.proxy.http_port", proxy.HttpPort);
        SetString("network.proxy.ssl", proxy.Https); SetPort("network.proxy.ssl_port", proxy.HttpsPort);
        SetString("network.proxy.ftp", proxy.Ftp); SetPort("network.proxy.ftp_port", proxy.FtpPort);
        SetString("network.proxy.socks", proxy.Socks); SetPort("network.proxy.socks_port", proxy.SocksPort);
        SetString("network.proxy.autoconfig_url", profile.AutoConfigUrl);

        // Windows proxy exceptions (*.example.com, 192.168.*) converted to the Firefox format (.example.com, 192.168.0.0/16)
        var exceptions = new List<string>();
        foreach (string raw in profile.ProxyExceptions.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            string e = raw.TrimStart('*');
            if (e.EndsWith('*'))
            {
                e = e.TrimEnd('*');
                int octets = Regex.Matches(e, @"\d{1,3}\.").Count;
                if (Regex.IsMatch(e, @"^(\d{1,3}\.){1,3}$"))
                    e += string.Join(".", Enumerable.Repeat("0", 4 - octets)) + "/" + (octets * 8);
            }
            exceptions.Add(e);
        }
        if (profile.ProxyBypassLocal)
        {
            if (!exceptions.Contains("localhost", StringComparer.OrdinalIgnoreCase)) exceptions.Add("localhost");
            if (!exceptions.Contains("127.0.0.1")) exceptions.Add("127.0.0.1");
        }
        SetPref("network.proxy.no_proxies_on", "\"" + string.Join(", ", exceptions) + "\"");
    }

    /// <summary>Firefox processes of the current session (main and content processes).</summary>
    public static List<Process> GetRunningProcesses()
    {
        int session = Process.GetCurrentProcess().SessionId;
        return Process.GetProcessesByName("firefox").Where(p => p.SessionId == session).ToList();
    }

    /// <summary>
    /// Saves prefs.js. Firefox overwrites prefs.js on exit, therefore a running Firefox is terminated before and
    /// started again afterwards (the previous session is restored).
    /// </summary>
    public void Save(bool restartFirefox)
    {
        if (!ProfileFound)
            return;
        string firefoxPath = "";
        if (restartFirefox)
        {
            var processes = GetRunningProcesses();
            foreach (var p in processes)
            {
                try
                {
                    if (firefoxPath.Length == 0) firefoxPath = p.MainModule?.FileName ?? "";
                    p.Kill();
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
            }
            foreach (var p in processes)
                p.WaitForExit(5000);
            SetBool("browser.sessionstore.resume_from_crash", true);
        }
        File.WriteAllLines(prefsFile, prefs);
        if (firefoxPath.Length > 0)
            Process.Start(new ProcessStartInfo(firefoxPath) { UseShellExecute = true })?.Dispose();
    }
}