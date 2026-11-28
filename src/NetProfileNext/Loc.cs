// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using Microsoft.Windows.ApplicationModel.Resources;

namespace NetProfileNext;

/// <summary>Localized texts (Strings\*\Resources.resw).</summary>
public static class Loc
{
    private static readonly ResourceLoader Loader = new();

    public static string Get(string key)
    {
        try
        {
            string value = Loader.GetString(key);
            return string.IsNullOrEmpty(value) ? key : value;
        }
        catch (Exception)
        {
            return key;
        }
    }

    public static string Format(string key, params object[] args) => string.Format(Get(key), args);
}