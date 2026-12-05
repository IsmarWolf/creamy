using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Creamy;

internal sealed record GameEntry(string AppId, string Name, string InstallDir)
{
    public string? DllDir { get; init; }
    public bool Is64 { get; init; }
    public bool Installed { get; init; }

    public string Status => Installed ? "Installed" : DllDir is null ? "No Steamworks DLL" : "Ready";
}

internal static class SteamScanner
{
    private static readonly string[] ExcludedTokens =
    [
        "redist", "support", "crash", "anticheat", "battleye", "easyanticheat", "mono", "mods"
    ];

    // Top-level folders that usually belong to a bundled launcher/updater, not the game itself.
    // Their steam_api DLL belongs to that helper process, so it ranks below the game's own copy.
    private static readonly string[] BundledToolTokens =
    [
        "launcher", "updater", "tools", "utilities", "redistributable", "_commonredist"
    ];

    public static List<GameEntry> Scan()
    {
        List<GameEntry> games = [];

        foreach (string library in Libraries())
        {
            string steamApps = Path.Combine(library, "steamapps");
            if (!Directory.Exists(steamApps))
                continue;

            IEnumerable<string> manifests;
            try
            {
                manifests = Directory.EnumerateFiles(steamApps, "appmanifest_*.acf");
            }
            catch
            {
                continue;
            }

            foreach (string manifest in manifests)
            {
                try
                {
                    string text = File.ReadAllText(manifest);
                    string? appId = Field(text, "appid");
                    string? name = Field(text, "name");
                    string? installDir = Field(text, "installdir");
                    if (appId is null || string.IsNullOrEmpty(name) || installDir is null)
                        continue;

                    string gameDir = Path.Combine(steamApps, "common", installDir);
                    if (!Directory.Exists(gameDir))
                        continue;

                    (string? dllDir, bool is64) = FindDllDirectory(gameDir);
                    if (dllDir is null)
                        continue;

                    games.Add(new GameEntry(appId, name, gameDir)
                    {
                        DllDir = dllDir,
                        Is64 = is64,
                        Installed = Unlocker.IsInstalled(dllDir, is64)
                    });
                }
                catch
                {
                    // Unreadable or malformed manifest: skip it.
                }
            }
        }

        return games.OrderBy(game => game.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Steam root folders, including every library listed in libraryfolders.vdf.</summary>
    private static List<string> Libraries()
    {
        List<string> libraries = [];

        void Add(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;
            string full = path.Replace('/', '\\').TrimEnd('\\');
            if (Directory.Exists(full) && !libraries.Contains(full, StringComparer.OrdinalIgnoreCase))
                libraries.Add(full);
        }

        Add(RegistryValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath"));
        Add(RegistryValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"));
        Add(RegistryValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam", "InstallPath"));
        Add(@"C:\Program Files (x86)\Steam");

        // The list grows while we read each library's manifest, so walk it by index.
        for (int i = 0; i < libraries.Count; i++)
        {
            string vdf = Path.Combine(libraries[i], "steamapps", "libraryfolders.vdf");
            if (!File.Exists(vdf))
                continue;
            try
            {
                foreach (Match match in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                    Add(match.Groups[1].Value.Replace("\\\\", "\\"));
            }
            catch
            {
                // Ignore an unreadable libraryfolders.vdf.
            }
        }

        return libraries;
    }

    /// <summary>
    /// Finds the folder that actually holds the Steamworks DLL. Unity games commonly keep it in
    /// &lt;Game&gt;_Data\Plugins\x86_64, so the game root alone is not enough.
    /// </summary>
    private static (string? dir, bool is64) FindDllDirectory(string gameDir)
    {
        (string file, bool is64)[] candidates =
        [
            ("steam_api64.dll", true),
            ("steam_api.dll", false)
        ];

        foreach ((string file, bool is64) in candidates)
        {
            string? best = FindBestDll(gameDir, file);
            if (best is not null)
                return (Path.GetDirectoryName(best), is64);
        }

        return (null, false);
    }

    /// <summary>
    /// Picks the Steamworks DLL the game actually loads. Enumeration order is arbitrary, so every
    /// match is scored: Unity's &lt;Game&gt;_Data\Plugins copy wins, copies inside bundled
    /// launcher/tool folders lose, and shallower paths beat deeper ones.
    /// </summary>
    private static string? FindBestDll(string gameDir, string file)
    {
        List<string> matches = [];

        string direct = Path.Combine(gameDir, file);
        if (File.Exists(direct))
            matches.Add(direct);

        EnumerationOptions options = new()
        {
            RecurseSubdirectories = true,
            MaxRecursionDepth = 4,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint
        };

        try
        {
            matches.AddRange(Directory.EnumerateFiles(gameDir, file, options));
        }
        catch
        {
            // Keep whatever was found at the root.
        }

        return matches
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(path => !ExcludedTokens.Any(token =>
                Path.GetRelativePath(gameDir, path).ToLowerInvariant().Contains(token)))
            .OrderBy(path => Score(gameDir, path))
            .ThenBy(path => path, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
    }

    private static int Score(string gameDir, string dllPath)
    {
        string relative = Path.GetRelativePath(gameDir, dllPath).ToLowerInvariant();
        int score = relative.Count(c => c is '\\' or '/');

        if (relative.Contains("_data\\plugins") || relative.Contains("_data/plugins"))
            score -= 1000;

        string top = relative.Split('\\', '/')[0];
        if (BundledToolTokens.Contains(top))
            score += 500;

        return score;
    }

    private static string? Field(string text, string key)
    {
        Match match = Regex.Match(text, "\"" + key + "\"\\s+\"([^\"]*)\"");
        return match.Success ? match.Groups[1].Value : null;
    }

    private static string? RegistryValue(string key, string name)
    {
        try
        {
            return Registry.GetValue(key, name, null) as string;
        }
        catch
        {
            return null;
        }
    }
}
