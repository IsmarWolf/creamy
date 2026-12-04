using System.Diagnostics;

namespace Creamy;

/// <summary>
/// Detects whether a game is currently running, so files are never swapped while the
/// game holds them open (Windows would fail the write, or worse, corrupt the install).
/// </summary>
internal static class GameProcess
{
    // These run alongside a game but never hold the Steamworks DLL open.
    private static readonly HashSet<string> IgnoredNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "UnityCrashHandler64", "UnityCrashHandler32", "CrashReportClient",
        "CrashpadHandler", "WerFault", "dxsetup", "vcredist_x64", "vcredist_x86"
    };

    /// <summary>
    /// Returns a description such as "Cult Of The Lamb.exe (PID 4242)" when the game is
    /// running, or null when it is not. Only this game is considered - other games may
    /// stay open.
    /// </summary>
    public static string? Describe(GameEntry game)
    {
        string root = game.InstallDir.TrimEnd('\\') + "\\";

        HashSet<string> executableNames = new(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (string exe in Directory.EnumerateFiles(game.InstallDir, "*.exe", SearchOption.TopDirectoryOnly))
                executableNames.Add(Path.GetFileNameWithoutExtension(exe));
        }
        catch
        {
            // Unreadable folder: the path check below still works for readable processes.
        }

        foreach (Process process in Process.GetProcesses())
        {
            try
            {
                string? path = process.MainModule?.FileName;

                // A readable path is authoritative: same name elsewhere is a different program.
                if (path is not null && path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    return $"{process.ProcessName}.exe (PID {process.Id})";
            }
            catch
            {
                // Elevated process we cannot inspect: fall back to the executable name,
                // which is the only signal left in that case.
                if (executableNames.Contains(process.ProcessName) && !IgnoredNames.Contains(process.ProcessName))
                    return $"{process.ProcessName}.exe (PID {process.Id})";
            }
            finally
            {
                process.Dispose();
            }
        }

        return null;
    }
}
