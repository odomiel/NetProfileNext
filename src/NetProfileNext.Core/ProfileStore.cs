// NetProfileNext - network profiles for Windows
// Copyright (C) 2026 Mirik
// Based on Net Profiles mod, Copyright (C) 2004-2012 Hugo Anton Feldhammer, Urs Geissbühler, Daniel Milner
// SPDX-License-Identifier: GPL-3.0-or-later
// See LICENSE and LICENSE-EXCEPTION.md (additional permission under GPL-3.0 section 7).

namespace NetProfileNext.Core;

public sealed class ProfileGroup
{
    public required string Mac { get; init; }
    public required string Name { get; init; }
    public NetworkAdapterInfo? Adapter { get; init; }
    public List<Profile> Profiles { get; } = new();
}

/// <summary>
/// Reading and writing profiles. The profiles folder is only writable by administrators (the service only applies
/// profiles from this folder), therefore saving and deleting use the elevated helper if direct access is denied.
/// </summary>
public static class ProfileStore
{
    public static List<ProfileGroup> LoadGroups(IReadOnlyList<NetworkAdapterInfo> adapters)
    {
        AppPaths.EnsureDataFolders();
        var groups = new List<ProfileGroup>();
        foreach (string folder in Directory.GetDirectories(AppPaths.ProfilesFolder))
        {
            string mac = Path.GetFileName(folder).Replace('-', ':');
            var adapter = adapters.FirstOrDefault(a => a.Mac.Equals(mac, StringComparison.OrdinalIgnoreCase));
            var group = new ProfileGroup { Mac = mac, Name = adapter?.DisplayName ?? mac, Adapter = adapter };
            foreach (string file in Directory.GetFiles(folder, "*.ini"))
            {
                try { group.Profiles.Add(Profile.Load(file)); }
                catch (IOException) { }
            }
            if (group.Profiles.Count > 0)
            {
                group.Profiles.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
                groups.Add(group);
            }
        }
        return groups.OrderBy(g => g.Adapter == null).ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public static List<Profile> LoadAll() => LoadGroups(NetworkAdapters.GetAdapters()).SelectMany(g => g.Profiles).ToList();

    /// <summary>Saves the profile in the folder of its adapter. Returns false if the user denied administrator rights.</summary>
    public static async Task<bool> SaveAsync(Profile profile)
    {
        string target = Path.Combine(AppPaths.ProfilesFolder, profile.AdapterFolderName, Guid.NewGuid() + ".ini");
        string oldLocation = "";
        if (profile.FilePath.Length > 0)
        {
            if (string.Equals(Path.GetDirectoryName(profile.FilePath), Path.GetDirectoryName(target), StringComparison.OrdinalIgnoreCase))
                target = profile.FilePath;
            else
                oldLocation = profile.FilePath; // the adapter has been changed
        }

        string temp = Path.GetTempFileName();
        profile.WriteTo(temp);
        try
        {
            SaveFile(temp, target, oldLocation);
        }
        catch (UnauthorizedAccessException)
        {
            if (!await ElevatedHelper.RunAsync("save", temp, target, oldLocation))
                return false;
        }
        finally
        {
            if (File.Exists(temp))
                File.Delete(temp);
        }
        profile.FilePath = target;
        return true;
    }

    public static async Task<bool> DeleteAsync(Profile profile)
    {
        try
        {
            File.Delete(profile.FilePath);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return await ElevatedHelper.RunAsync("delete", profile.FilePath);
        }
    }

    /// <summary>Copies the profile into the profiles folder (also used by the elevated helper).</summary>
    public static void SaveFile(string source, string target, string oldLocation)
    {
        CheckProfilePath(target);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        // Copying (instead of moving) applies the permissions of the profiles folder to the file
        File.Copy(source, target, true);
        if (oldLocation.Length > 0)
        {
            CheckProfilePath(oldLocation);
            File.Delete(oldLocation);
        }
    }

    public static void DeleteFile(string target)
    {
        CheckProfilePath(target);
        File.Delete(target);
    }

    /// <summary>Makes sure a path points to a profile in the profiles folder.</summary>
    public static void CheckProfilePath(string path)
    {
        AppPaths.RelativeProfilePath(path);
        if (!path.EndsWith(".ini", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Invalid profile file.", nameof(path));
    }
}