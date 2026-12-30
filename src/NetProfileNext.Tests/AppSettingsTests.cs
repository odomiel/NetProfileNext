// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using NetProfileNext.Core;

namespace NetProfileNext.Tests;

public class AppSettingsTests
{
    [Theory]
    [InlineData("de-DE", "de-DE")]
    [InlineData("de-de.xml", "de-DE")] // legacy value of Net Profiles mod
    [InlineData("DE", "de-DE")]
    [InlineData("en-US", "en-US")]
    [InlineData("en-us.xml", "en-US")] // legacy value of Net Profiles mod
    [InlineData("EN", "en-US")]
    [InlineData("", "")]
    [InlineData("fr-FR", "")] // unsupported, follow the Windows setting
    [InlineData("garbage", "")]
    public void NormalizeLanguage_maps_to_supported_language(string value, string expected)
    {
        Assert.Equal(expected, AppSettings.NormalizeLanguage(value));
    }

    [Fact]
    public void NormalizeLanguage_null_is_empty()
    {
        Assert.Equal("", AppSettings.NormalizeLanguage(null));
    }
}
