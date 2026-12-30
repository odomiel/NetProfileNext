// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using Microsoft.Windows.ApplicationModel.Resources;
using NetProfileNext.Core;

namespace NetProfileNext;

/// <summary>
/// Localized texts (Strings\*\Resources.resw). The texts are resolved through an own resource context whose
/// Language qualifier we control: x:Uid follows only the OS language in unpackaged apps, so all UI texts are
/// additionally assigned in code (MainPage/ProfileEditorPage.ApplyTexts) through this class.
/// </summary>
public static class Loc
{
    private static readonly ResourceLoader fallback = new();
    private static ResourceMap? map;
    private static ResourceContext? context;

    static Loc() => SetLanguage(AppSettings.Language);

    /// <summary>Sets the language ("de-DE"/"en-US", empty = Windows setting) for all subsequent lookups.</summary>
    public static void SetLanguage(string language)
    {
        try
        {
            var resourceManager = new ResourceManager();
            context = resourceManager.CreateResourceContext();
            if (language.Length > 0)
                context.QualifierValues["Language"] = language;
            map = resourceManager.MainResourceMap.GetSubtree("Resources");
        }
        catch (Exception)
        {
            map = null; // fall back to the default loader (OS language)
            context = null;
        }
    }

    public static string Get(string key)
    {
        try
        {
            if (map != null && context != null)
            {
                // resw names use dots ("Foo.Label"), resource paths use slashes ("Foo/Label"); try both
                foreach (string k in new[] { key, key.Replace('.', '/'), key.Replace('/', '.') })
                {
                    var candidate = map.TryGetValue(k, context);
                    if (candidate != null && !string.IsNullOrEmpty(candidate.ValueAsString))
                        return candidate.ValueAsString;
                }
            }
            string value = fallback.GetString(key);
            return string.IsNullOrEmpty(value) ? key : value;
        }
        catch (Exception)
        {
            return key;
        }
    }

    public static string Format(string key, params object[] args) => string.Format(Get(key), args);
}
