// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using NetProfileNext.Core;

namespace NetProfileNext.Tests;

public class IniTests : IDisposable
{
    private readonly string file;

    public IniTests()
    {
        file = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".ini");
    }

    public void Dispose()
    {
        if (File.Exists(file))
            File.Delete(file);
    }

    [Fact]
    public void Read_missing_key_returns_default()
    {
        Assert.Equal("", Ini.Read(file, "Program", "Language"));
        Assert.Equal("fallback", Ini.Read(file, "Program", "Missing", "fallback"));
    }

    [Fact]
    public void Write_then_read_roundtrips()
    {
        Ini.Write(file, "Program", "Language", "de-DE");
        Assert.Equal("de-DE", Ini.Read(file, "Program", "Language"));
    }

    [Fact]
    public void ReadBool_parses_and_defaults()
    {
        Assert.False(Ini.ReadBool(file, "Program", "CloseToTray", false));
        Ini.Write(file, "Program", "CloseToTray", true);
        Assert.True(Ini.ReadBool(file, "Program", "CloseToTray", false));
        Ini.Write(file, "Program", "Broken", "notabool");
        Assert.True(Ini.ReadBool(file, "Program", "Broken", true));
    }
}
