namespace SelfUpdater;

internal static class Logger
{
    private static string? _path;
    private static readonly object _gate = new();

    public static void Init(string? path) => _path = path;

    public static void Info(string msg) => Write("INFO", msg);
    public static void Error(string msg, Exception? ex = null) => Write("ERROR", msg + (ex is null ? "" : " :: " + ex));

    private static void Write(string lvl, string msg)
    {
        var line = $"{DateTimeOffset.Now:O} [{lvl}] {msg}";
        if (_path is null) { Console.WriteLine(line); return; }
        lock (_gate) File.AppendAllText(_path, line + Environment.NewLine);
    }
}
