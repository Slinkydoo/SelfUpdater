using System.Diagnostics;

namespace SelfUpdater;

internal static class Program
{
    static async Task<int> Main(string[] args)
    {
        var opt = Options.Parse(args);
        if (!opt.IsValid(out var reason))
        {
            Console.Error.WriteLine("Invalid options: " + reason);
            return 2;
        }

        try
        {
            Logger.Init(opt.LogPath);
            Logger.Info("Starting SelfUpdater with options: " + opt.Redacted());

            var client = new GitHubClient(opt);
            var updater = new Updater(opt, client, new SwapEngine(opt));

            var result = opt.Apply
                ? await updater.ApplyAsync()
                : await updater.CheckAsync();

            if (result.UpdatePerformed && opt.Restart && File.Exists(opt.AppPath))
            {
                Logger.Info("Restarting app...");
                Process.Start(new ProcessStartInfo { FileName = opt.AppPath, UseShellExecute = true });
            }

            Logger.Info("SelfUpdater finished. " + result);
            return 0;
        }
        catch (Exception ex)
        {
            Logger.Error("Update failed", ex);
            return 1;
        }
    }
}
