using System.Diagnostics;

namespace SelfUpdater;

internal static class VersionReader
{
    public static string? TryGetFileVersion(string exePath)
    {
        try
        {
            var vi = FileVersionInfo.GetVersionInfo(exePath);
            return vi.ProductVersion ?? vi.FileVersion;
        }
        catch { return null; }
    }

    public static bool IsNewer(string latest, string? current)
    {
        if (current is null) return true;
        string N(string v) => v.TrimStart('v','V');
        if (Version.TryParse(N(latest), out var l) && Version.TryParse(N(current), out var c))
            return l > c;
        return !string.Equals(latest, current, StringComparison.OrdinalIgnoreCase);
    }
}
