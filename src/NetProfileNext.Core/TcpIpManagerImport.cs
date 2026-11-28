// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using System.Text;

namespace NetProfileNext.Core;

/// <summary>
/// Reads the network profiles of TCP/IP Manager (file netprfs.cfg in its program folder): blocks of "key=value"
/// lines, each starting with the line "// NetworkProfile".
/// </summary>
public static class TcpIpManagerImport
{
    public const string FileName = "netprfs.cfg";

    public static List<ImportedProfile> Read(string file)
    {
        var result = new List<ImportedProfile>();
        Dictionary<string, string>? block = null;
        // The program is an ANSI application
        foreach (string raw in File.ReadAllLines(file, Encoding.Latin1))
        {
            string line = raw.Trim();
            if (line.StartsWith("//", StringComparison.Ordinal))
            {
                if (line.Contains("NetworkProfile", StringComparison.OrdinalIgnoreCase))
                {
                    Add(block, result);
                    block = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                }
                continue;
            }
            int eq = line.IndexOf('=');
            if (block != null && eq > 0)
                block[line[..eq].Trim()] = line[(eq + 1)..].Trim();
        }
        Add(block, result);
        return result;
    }

    private static void Add(Dictionary<string, string>? block, List<ImportedProfile> result)
    {
        if (block == null)
            return;
        string Get(string key) => block.TryGetValue(key, out string? value) ? value : "";
        bool Flag(string key) => Get(key) == "1";

        var profile = new Profile { Name = Get("NetworkProfileName") };
        if (profile.Name.Length == 0)
            return;
        var notes = ImportNotes.None;

        if (Flag("ObtainIPAddressAutomatically"))
        {
            profile.Dhcp = true;
        }
        else if (Get("IPAddress").Length > 0 && Get("SubnetMask").Length > 0)
        {
            profile.IpAddress = Get("IPAddress");
            profile.SubnetMask = Get("SubnetMask");
            profile.Gateway = Get("DefaultGateway");
            if (!Flag("ObtainDNSServerAddressAutomatically"))
            {
                profile.DnsServer = Get("PreferredDNSServer");
                profile.AlternateDnsServer = Get("AlternateDNSServer");
            }
        }
        else
        {
            notes |= ImportNotes.IncompleteIp;
        }

        if (Flag("UseProxyServer") && Get("ProxyServerAddress").Length > 0)
        {
            profile.ApplyToWindows = true;
            profile.UseProxy = true;
            profile.ProxyServer = Get("ProxyServerAddress") + (Get("ProxyServerPort").Length > 0 ? ":" + Get("ProxyServerPort") : "");
            profile.ProxyBypassLocal = Flag("BypassProxyServerForLocalAddresses");
        }

        if (Flag("ChangeComputerName")) notes |= ImportNotes.ComputerName;
        if (Flag("ChangeWorkgroupName")) notes |= ImportNotes.Workgroup;
        if (Flag("EnableMACSpoofing")) notes |= ImportNotes.MacSpoofing;
        if (Flag("EnableHotkey")) notes |= ImportNotes.Hotkey;
        result.Add(new ImportedProfile(profile, Get("NetworkConnectionName"), notes));
    }
}