// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using NetProfileNext.Core;

namespace NetProfileNext.Tests;

public class ProfileTests : IDisposable
{
    private readonly string dir;
    private readonly string file;

    public ProfileTests()
    {
        dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "08-00-27-82-59-17");
        Directory.CreateDirectory(dir);
        file = Path.Combine(dir, Guid.NewGuid() + ".ini");
    }

    public void Dispose()
    {
        try { Directory.Delete(Path.GetDirectoryName(Path.GetDirectoryName(file))!, true); } catch (IOException) { }
    }

    [Fact]
    public void WriteTo_then_Load_roundtrips_all_fields()
    {
        var p = new Profile
        {
            AdapterMac = "08:00:27:82:59:17",
            Name = "Testprofil äöü",
            IsFavorite = true,
            Dhcp = false,
            IpAddress = "192.168.1.10",
            SubnetMask = "255.255.255.0",
            Gateway = "192.168.1.1",
            DnsServer = "1.1.1.1",
            DnsSuffix = "example.local",
            UseProxy = true,
            ProxyServer = "proxy:8080",
            ProxyExceptions = "localhost",
            AutoActivateSsid = "MeinWLAN",
            Programs = new List<ProgramToRun>
            {
                new() { FileName = "notepad.exe", Arguments = "-x", UserName = "user", Password = "geheim123", Domain = "DOM" }
            }
        };
        p.WriteTo(file);
        var loaded = Profile.Load(file);

        Assert.Equal("Testprofil äöü", loaded.Name);
        Assert.Equal("08:00:27:82:59:17", loaded.AdapterMac);
        Assert.True(loaded.IsFavorite);
        Assert.False(loaded.Dhcp);
        Assert.Equal("192.168.1.10", loaded.IpAddress);
        Assert.Equal("255.255.255.0", loaded.SubnetMask);
        Assert.Equal("192.168.1.1", loaded.Gateway);
        Assert.Equal("1.1.1.1", loaded.DnsServer);
        Assert.Equal("example.local", loaded.DnsSuffix);
        Assert.True(loaded.UseProxy);
        Assert.Equal("proxy:8080", loaded.ProxyServer);
        Assert.Equal("localhost", loaded.ProxyExceptions);
        Assert.Equal("MeinWLAN", loaded.AutoActivateSsid);
        Assert.True(loaded.HasTcpIpSettings);
        var prog = Assert.Single(loaded.Programs);
        Assert.Equal("notepad.exe", prog.FileName);
        Assert.Equal("-x", prog.Arguments);
        Assert.Equal("user", prog.UserName);
        Assert.Equal("geheim123", prog.Password); // obfuscated on disk, plain after load
        Assert.Equal("DOM", prog.Domain);
    }

    [Fact]
    public void Load_defaults_for_empty_file()
    {
        File.WriteAllText(file, "");
        var loaded = Profile.Load(file);
        Assert.Equal("[No Name]", loaded.Name);
        Assert.False(loaded.IsFavorite);
        Assert.False(loaded.Dhcp);
        Assert.False(loaded.HasTcpIpSettings);
        Assert.Empty(loaded.Programs);
    }

    [Fact]
    public void Dhcp_profile_has_tcpip_settings()
    {
        var p = new Profile { Dhcp = true };
        Assert.True(p.HasTcpIpSettings);
    }

    [Fact]
    public void AdapterFolderName_replaces_colons()
    {
        Assert.Equal("08-00-27-82-59-17", new Profile { AdapterMac = "08:00:27:82:59:17" }.AdapterFolderName);
    }
}
