// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

namespace NetProfileNext.Core;

/// <summary>
/// Simple substitution cipher of Net Profiles mod, used for user names and passwords of programs.
/// It only prevents reading the values at a glance, it is no encryption.
/// </summary>
public static class Obfuscation
{
    private const string Plain = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,?!";
    private const string Code = "Kv iFyaehOVGpM.HfT60StRDBZ3XUmWdCoP8u2,cqIwj!J9sbLnQ?EAlz7rk41xg5NY";

    public static string Encode(string text) => Translate(text, Plain, Code);

    public static string Decode(string text) => Translate(text, Code, Plain);

    private static string Translate(string text, string from, string to)
    {
        var chars = text.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            int index = from.IndexOf(chars[i]);
            if (index >= 0)
                chars[i] = to[index];
        }
        return new string(chars);
    }
}
