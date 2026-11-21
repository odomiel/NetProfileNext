using NetProfilesMod.Core;

// Usage: NetProfilesMod.Helper.exe --error-file <file> <command> <arguments>
//   applyip <profile relative to the profiles folder> <MAC address>
//   save <source file> <target file> <old location or "">
//   delete <target file>
// Only profiles inside the protected profiles folder are applied, written or deleted.

string errorFile = "";
try
{
    var arguments = args.ToList();
    if (arguments.Count >= 2 && arguments[0] == "--error-file")
    {
        errorFile = arguments[1];
        arguments.RemoveRange(0, 2);
    }
    string Arg(int i) => arguments.Count > i ? arguments[i] : "";

    switch (Arg(0))
    {
        case "applyip":
            TcpIpSettings.ApplyProfile(Arg(1), Arg(2));
            break;
        case "save":
            ProfileStore.SaveFile(Arg(1), Arg(2), Arg(3));
            break;
        case "delete":
            ProfileStore.DeleteFile(Arg(1));
            break;
        default:
            throw new ArgumentException("Unknown command '" + Arg(0) + "'.");
    }
    return 0;
}
catch (Exception ex)
{
    if (errorFile.Length > 0)
    {
        try { File.WriteAllText(errorFile, ex.Message); } catch (IOException) { }
    }
    return 1;
}