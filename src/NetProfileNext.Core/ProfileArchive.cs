// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

using System.IO.Compression;

namespace NetProfileNext.Core;

/// <summary>
/// Export and import of NetProfileNext profiles as ZIP file. The archive has the structure of the profiles folder:
/// one folder per adapter (MAC address with dashes) with the INI files, so it is read like the profiles of
/// Net Profiles mod. Note: user names and passwords of programs are only obfuscated, not encrypted.
/// </summary>
public static class ProfileArchive
{
    public static int Export(IReadOnlyCollection<Profile> profiles, string zipFile)
    {
        using var stream = File.Create(zipFile);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Create);
        foreach (var profile in profiles)
            archive.CreateEntryFromFile(profile.FilePath, profile.AdapterFolderName + "/" + Path.GetFileName(profile.FilePath));
        return profiles.Count;
    }

    public static List<ImportedProfile> Read(string zipFile)
    {
        string folder = Path.Combine(Path.GetTempPath(), "NetProfileNext-import-" + Guid.NewGuid());
        try
        {
            // ExtractToDirectory refuses entries pointing outside of the folder
            ZipFile.ExtractToDirectory(zipFile, folder);
            return NetProfilesImport.Read(folder);
        }
        finally
        {
            try { Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
