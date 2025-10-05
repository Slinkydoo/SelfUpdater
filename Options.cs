namespace SelfUpdater;

internal sealed record Options(
    bool Check, bool Apply, bool Restart, bool Quiet,
    string Repo, string AppPath, string AppDir,
    string[] PreservePatterns, bool IncludePrerelease, string? LogPath)
{
    public static Options Parse(string[] args)
    {
        bool check = args.Contains("--check");
        bool apply = args.Contains("--apply");
        bool restart = args.Contains("--restart");
        bool quiet = args.Contains("--quiet");
        bool prerelease = args.Contains("--include-prerelease");

        string repo = Get("--repo") ?? throw new ArgumentException("--repo required");
        string app = Get("--app") ?? throw new ArgumentException("--app required");
        string dir = Get("--appDir") ?? Path.GetDirectoryName(app)!;
        string[] preserve = (Get("--preserve") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string? log = Get("--log") ?? AppContext.BaseDirectory;

        return new Options(check, apply, restart, quiet, repo, app, dir, preserve, prerelease, log);

        string? Get(string key)
        {
            int i = Array.IndexOf(args, key);
            return (i >= 0 && i + 1 < args.Length) ? args[i + 1] : null;
        }
    }

    public bool IsValid(out string reason)
    {
        if (!Check && !Apply) { reason = "Must pass --check or --apply"; return false; }
        if (string.IsNullOrWhiteSpace(Repo)) { reason = "Repo empty"; return false; }
        if (string.IsNullOrWhiteSpace(AppPath)) { reason = "AppPath empty"; return false; }
        if (string.IsNullOrWhiteSpace(AppDir)) { reason = "AppDir empty"; return false; }
        reason = "";
        return true;
    }

    public string Redacted() => $"repo={Repo}, app={AppPath}, appDir={AppDir}, apply={Apply}, restart={Restart}, quiet={Quiet}";
}
