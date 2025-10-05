using System.Diagnostics;
using System.IO.Compression;

namespace SelfUpdater;

internal sealed class SwapEngine
{
    private readonly Options _opt;
    public SwapEngine(Options opt) => _opt = opt;

    public void StopApp(int timeoutMs = 8000)
    {
        var exeName = Path.GetFileNameWithoutExtension(_opt.AppPath);
        foreach (var p in Process.GetProcessesByName(exeName))
        {
            try
            {
                p.CloseMainWindow();
                if (!p.WaitForExit(timeoutMs)) p.Kill(true);
            } catch { /* ignore */ }
        }
    }

    public string BackupTo(string backupRoot)
    {
        var backupDir = Path.Combine(backupRoot, "backup");
        CopyDirectory(_opt.AppDir, backupDir);
        return backupDir;
    }

    public void ExtractZipOver(string zipPath)
    {
        using var zip = ZipFile.OpenRead(zipPath);
        foreach (var entry in zip.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name)) continue;
            var dest = Path.Combine(_opt.AppDir, entry.FullName);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            entry.ExtractToFile(dest, overwrite: true);
        }
    }

    public void RestorePreservedFromBackup(string backupDir)
    {
        foreach (var pattern in _opt.PreservePatterns)
        {
            foreach (var file in Directory.EnumerateFiles(backupDir, pattern, SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(backupDir, file);
                var dest = Path.Combine(_opt.AppDir, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(file, dest, overwrite: true);
            }
        }
    }

    public void Rollback(string backupDir)
    {
        CopyDirectory(backupDir, _opt.AppDir);
    }

    private static void CopyDirectory(string src, string dst)
    {
        foreach (var file in Directory.EnumerateFiles(src, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(src, file);
            var dest = Path.Combine(dst, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(file, dest, overwrite: true);
        }
    }
}
