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
            string direct = Path.Combine(gameDir, file);
            if (File.Exists(direct))
                return (gameDir, is64);
        }

        EnumerationOptions options = new()
        {
            RecurseSubdirectories = true,
            MaxRecursionDepth = 4,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint
        };

        foreach ((string file, bool is64) in candidates)
        {
            try
            {
                foreach (string path in Directory.EnumerateFiles(gameDir, file, options))
                {
                    string relative = Path.GetRelativePath(gameDir, path).ToLowerInvariant();
                    if (ExcludedTokens.Any(token => relative.Contains(token)))
                        continue;
                    return (Path.GetDirectoryName(path), is64);
                }
            }
            catch
            {
                // Keep looking with the next candidate.
            }
        }

        return (null, false);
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
