using Microsoft.Windows.ApplicationModel.Resources;

namespace NetProfilesMod.App;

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