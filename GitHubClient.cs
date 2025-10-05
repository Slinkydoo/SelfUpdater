using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace SelfUpdater;

internal sealed class GitHubClient
{
    private readonly Options _opt;
    private readonly HttpClient _http = new();

    public GitHubClient(Options opt)
    {
        _opt = opt;
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("SelfUpdater", "1.0"));
    }

    public async Task<VersionInfo> GetLatestVersionAsync()
    {
        var json = await _http.GetStringAsync($"https://api.github.com/repos/{_opt.Repo}/releases/latest");
        using var doc = JsonDocument.Parse(json);
        var latest = doc.RootElement;
        if (latest.ValueKind != JsonValueKind.Object) throw new InvalidOperationException("Invalid releases JSON.");

        if (!_opt.IncludePrerelease && latest.TryGetProperty("prerelease", out var pre) && pre.GetBoolean())
            throw new InvalidOperationException("Latest release is pre-release; rerun with --include-prerelease.");

        var assets = latest.GetProperty("assets").EnumerateArray();
        string? versionUrl = null;
        foreach (var a in assets)
        {
            if (a.GetProperty("name").GetString() == "version.json")
            {
                versionUrl = a.GetProperty("browser_download_url").GetString();
                break;
            }
        }
        if (versionUrl is null) throw new InvalidOperationException("version.json not found.");
        VersionInfo vi;
        json = await _http.GetStringAsync(versionUrl);
        using var doc1 = JsonDocument.Parse(json);
        var versionJson = doc1.RootElement;
        if (!versionJson.TryGetProperty("version", out var version)
            || !versionJson.TryGetProperty("asset_name", out var asset_name)
            || !versionJson.TryGetProperty("sha256", out var sha256)
            || !versionJson.TryGetProperty("published_at", out var published_at_string))
            throw new JsonException($"verion, asset_name, sha256, or published_at could not be parsed. Payload: {json}");
        
        var published_at_DTO = published_at_string.TryGetDateTimeOffset(out DateTimeOffset published_at);
        vi = new VersionInfo(version.ToString(), asset_name.ToString(), sha256.ToString(), published_at);
        return vi ?? throw new InvalidOperationException("version.json unreadable.");
    }

    public async Task DownloadAssetAsync(string assetName, string destPath)
    {
        var json = await _http.GetStringAsync($"https://api.github.com/repos/{_opt.Repo}/releases/latest");
        using var doc = JsonDocument.Parse(json);
        var rel = doc.RootElement;
        string? url = null;
        foreach (var a in rel!.GetProperty("assets").EnumerateArray())
        {
            if (a.GetProperty("name").GetString() == assetName)
            {
                url = a.GetProperty("browser_download_url").GetString();
                break;
            }
        }
        if (url is null) throw new FileNotFoundException($"Asset {assetName} not found.");
        using var s = await _http.GetStreamAsync(url);
        using var f = File.Create(destPath);
        await s.CopyToAsync(f);
    }

    public static void VerifySha256(string filePath, string sha256Path)
    {
        var expected = File.ReadAllText(sha256Path).Trim().Split(' ')[0];
        using var sha = SHA256.Create();
        using var fs = File.OpenRead(filePath);
        var hash = sha.ComputeHash(fs);
        var actual = Convert.ToHexString(hash).ToLowerInvariant();
        if (!string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
            throw new CryptographicException("SHA256 mismatch.");
    }
}

internal sealed record VersionInfo(string version, string asset_name, string sha256, DateTimeOffset published_at);
