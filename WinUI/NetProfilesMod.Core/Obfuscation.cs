namespace NetProfilesMod.Core;

/// <summary>
/// Simple substitution cipher of the classic version, used for user names and passwords of mapped drives and programs.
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
