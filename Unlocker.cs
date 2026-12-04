using System.Reflection;
using System.Text;

namespace Creamy;

/// <summary>
/// Copies SmokeAPI over the game's Steamworks DLL (keeping the original as *_o.dll)
/// and writes a config that reports every app/DLC as owned.
/// </summary>
internal static class Unlocker
{
    public const string ConfigFileName = "SmokeAPI.config.json";

    // Same defaults CreamInstaller writes: everything unlocked, no per-DLC entries needed.
    private const string ConfigJson =
        """
        {
          "$version": 4,
          "logging": false,
          "log_steam_http": false,
          "default_app_status": "unlocked",
          "override_app_status": {},
          "override_dlc_status": {},
          "auto_inject_inventory": true,
          "extra_inventory_items": [],
          "extra_dlcs": {}
        }
        """;

    private static readonly Lazy<byte[]> Payload64 = new(() => Load("steam_api64.dll"));
    private static readonly Lazy<byte[]> Payload32 = new(() => Load("steam_api.dll"));

    private static readonly string[] OwnedFiles =
    [
        ConfigFileName,
        "SmokeAPI.json",
        "SmokeAPI.log",
        "SmokeAPI.log.log",
        "SmokeAPI.cache.json"
    ];

    public static bool IsInstalled(string directory, bool is64)
        => IsProxyFile(DllPath(directory, is64), is64);

    /// <summary>True when the file is one of the SmokeAPI binaries Creamy ships.</summary>
    public static bool IsProxyFile(string path, bool is64)
        => File.Exists(path) && new FileInfo(path).Length == Payload(is64).Length;

    public static void Install(string directory, bool is64)
    {
        string dll = DllPath(directory, is64);
        string backup = BackupPath(directory, is64);
        byte[] payload = Payload(is64);

        // Keep the original once; never overwrite an existing backup.
        if (File.Exists(dll) && !File.Exists(backup) && new FileInfo(dll).Length != payload.Length)
            File.Move(dll, backup);

        File.WriteAllBytes(dll, payload);
        File.WriteAllText(Path.Combine(directory, ConfigFileName), ConfigJson, new UTF8Encoding(false));
    }

    public static void Uninstall(string directory, bool is64)
    {
        string dll = DllPath(directory, is64);
        string backup = BackupPath(directory, is64);

        // Never touch a DLL that is not ours: clicking Uninstall on an untouched game
        // used to remove the real Steamworks file. Leave its config alone too - it may
        // belong to a different tool.
        if (!IsProxyFile(dll, is64))
            return;

        if (!File.Exists(backup))
            throw new InvalidOperationException(
                "Creamy has no copy of the original DLL for this game, so it will not delete it. " +
                "Use Backups to restore a copy, or verify the game files in Steam.");

        File.Delete(dll);
        File.Move(backup, dll);

        RemoveConfig(directory);
    }

    /// <summary>Puts the given original bytes back and removes every trace of the unlocker.</summary>
    public static void RestoreOriginal(string directory, bool is64, string originalPath)
    {
        string dll = DllPath(directory, is64);
        string backup = BackupPath(directory, is64);

        File.Copy(originalPath, dll, true);
        if (File.Exists(backup))
            File.Delete(backup);

        RemoveConfig(directory);
    }

    public static void RemoveConfig(string directory)
    {
        foreach (string name in OwnedFiles)
        {
            string path = Path.Combine(directory, name);
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    public static string DllPath(string directory, bool is64)
        => Path.Combine(directory, is64 ? "steam_api64.dll" : "steam_api.dll");

    public static string BackupPath(string directory, bool is64)
        => Path.Combine(directory, is64 ? "steam_api64_o.dll" : "steam_api_o.dll");

    private static byte[] Payload(bool is64) => is64 ? Payload64.Value : Payload32.Value;

    private static byte[] Load(string fileName)
    {
        Assembly assembly = Assembly.GetExecutingAssembly();
        string name = assembly.GetManifestResourceNames()
                          .FirstOrDefault(n => n.EndsWith(fileName, StringComparison.OrdinalIgnoreCase))
                      ?? throw new InvalidOperationException($"{fileName} is missing from this build.");
        using Stream stream = assembly.GetManifestResourceStream(name)!;
        using MemoryStream buffer = new();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}
