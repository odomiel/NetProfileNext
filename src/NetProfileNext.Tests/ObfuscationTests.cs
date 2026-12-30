// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using NetProfileNext.Core;

namespace NetProfileNext.Tests;

public class ObfuscationTests
{
    [Theory]
    [InlineData("")]
    [InlineData("geheim123")]
    [InlineData("Pässwörd! äöü ß")]
    [InlineData("user@domain.local")]
    public void Encode_then_Decode_roundtrips(string text)
    {
        Assert.Equal(text, Obfuscation.Decode(Obfuscation.Encode(text)));
    }

    [Fact]
    public void Encode_changes_the_text()
    {
        Assert.NotEqual("geheim123", Obfuscation.Encode("geheim123"));
    }
}
