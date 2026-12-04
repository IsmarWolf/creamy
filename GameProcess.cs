using System.Diagnostics;

namespace Creamy;

/// <summary>
/// Detects whether a game is currently running, so files are never swapped while the
/// game holds them open (Windows would fail the write, or worse, corrupt the install).
/// </summary>
internal static class GameProcess
{
    public static bool IsRunning(GameEntry game)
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
            // Unreadable folder: fall back to the path check below.
        }

        foreach (Process process in Process.GetProcesses())
        {
            try
            {
                if (executableNames.Contains(process.ProcessName))
                    return true;

                string? path = process.MainModule?.FileName;
                if (path is not null && path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            catch
            {
                // Access denied on system processes; irrelevant here.
            }
            finally
            {
                process.Dispose();
            }
        }

        return false;
    }
}
