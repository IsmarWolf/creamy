namespace Creamy;

internal sealed record BackupInfo(string FilePath, DateTime Created, long Size)
{
    public string Name => Path.GetFileName(FilePath);

    public string SizeText => Size >= 1024 * 1024
        ? $"{Size / (1024.0 * 1024.0):0.0} MB"
        : $"{Math.Max(1, Size / 1024)} KB";
}

/// <summary>
/// Keeps timestamped copies of the game's original Steamworks DLL in ProgramData, so a
/// game can be restored even if the in-folder backup is lost (game update, manual delete).
/// </summary>
internal static class BackupStore
{
    private static string Root => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Creamy", "Backups");

    private static string FolderFor(GameEntry game) => Path.Combine(Root, game.AppId);

    public static IReadOnlyList<BackupInfo> List(GameEntry game)
    {
        string folder = FolderFor(game);
        if (!Directory.Exists(folder))
            return [];

        return Directory.EnumerateFiles(folder, "steam_api*.dll")
            .Select(path => new FileInfo(path))
            .OrderByDescending(info => info.LastWriteTime)
            .Select(info => new BackupInfo(info.FullName, info.LastWriteTime, info.Length))
            .ToList();
    }

    public static BackupInfo Create(GameEntry game)
    {
        string directory = game.DllDir ?? throw new InvalidOperationException("The game folder could not be found.");
        bool is64 = game.Is64;

        string dll = Unlocker.DllPath(directory, is64);
        string inFolderBackup = Unlocker.BackupPath(directory, is64);

        // Prefer the DLL that was set aside during install; otherwise take the untouched one.
        string source;
        if (File.Exists(inFolderBackup))
            source = inFolderBackup;
        else if (File.Exists(dll) && !Unlocker.IsProxyFile(dll, is64))
            source = dll;
        else
            throw new InvalidOperationException(
                "There is no original Steamworks DLL to back up - the game may not be installed correctly, " +
                "or Creamy already replaced it without keeping a copy.");

        string folder = FolderFor(game);
        Directory.CreateDirectory(folder);

        string baseName = Path.GetFileNameWithoutExtension(source);
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        string target = Path.Combine(folder, $"{baseName}_{stamp}.dll");
        for (int i = 2; File.Exists(target); i++)
            target = Path.Combine(folder, $"{baseName}_{stamp}_{i}.dll");

        File.Copy(source, target, false);

        FileInfo info = new(target);
        return new BackupInfo(info.FullName, info.LastWriteTime, info.Length);
    }

    public static void Restore(GameEntry game, BackupInfo backup)
    {
        string directory = game.DllDir ?? throw new InvalidOperationException("The game folder could not be found.");
        bool is64 = game.Is64;

        string expected = is64 ? "steam_api64" : "steam_api";
        if (!Path.GetFileName(backup.FilePath).StartsWith(expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"This backup is for a {(is64 ? "32" : "64")}-bit game, but this game is {(is64 ? "64" : "32")}-bit.");

        Unlocker.RestoreOriginal(directory, is64, backup.FilePath);
    }

    public static void Delete(BackupInfo backup)
    {
        if (File.Exists(backup.FilePath))
            File.Delete(backup.FilePath);
    }
}
