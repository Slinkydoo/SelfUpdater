namespace SelfUpdater;

internal sealed class Updater
{
    private readonly Options _opt;
    private readonly GitHubClient _gh;
    private readonly SwapEngine _swap;

    public Updater(Options opt, GitHubClient gh, SwapEngine swap)
        => (_opt, _gh, _swap) = (opt, gh, swap);

    public async Task<(bool UpdatePerformed, string LatestVersion)> CheckAsync()
    {
        var latest = await _gh.GetLatestVersionAsync();
        var current = VersionReader.TryGetFileVersion(_opt.AppPath);
        Logger.Info($"Current={current ?? "unknown"} Latest={latest.version}");
        bool newer = VersionReader.IsNewer(latest.version, current);
        return (false, latest.version);
    }

    public async Task<(bool UpdatePerformed, string LatestVersion)> ApplyAsync()
    {
        var latest = await _gh.GetLatestVersionAsync();
        var current = VersionReader.TryGetFileVersion(_opt.AppPath);
        if (current is not null && !VersionReader.IsNewer(latest.version, current))
        {
            Logger.Info("Already up to date.");
            return (false, latest.version);
        }

        string tempRoot = Path.Combine(Path.GetTempPath(), "SelfUpdater_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        string zip = Path.Combine(tempRoot, latest.asset_name);
        string sha = zip + ".sha256";

        await _gh.DownloadAssetAsync(latest.asset_name, zip);
        await _gh.DownloadAssetAsync(latest.asset_name + ".sha256", sha);
        GitHubClient.VerifySha256(zip, sha);

        _swap.StopApp();
        var backup = _swap.BackupTo(tempRoot);

        try
        {
            _swap.ExtractZipOver(zip);
            _swap.RestorePreservedFromBackup(backup);
            Logger.Info("Update applied.");
            return (true, latest.version);
        }
        catch (Exception ex)
        {
            Logger.Error("Swap failed, rolling back.", ex);
            _swap.Rollback(backup);
            throw;
        }
        finally
        {
            try { Directory.Delete(tempRoot, recursive: true); } catch { /* ignore */ }
        }
    }
}
