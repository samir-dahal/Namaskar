using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace Namaskar.Widget.Services;

/// <summary>
/// Fetches the daily background photo from the namaskar API, caching the
/// (compressed, low-res) image on disk so the widget has something to show
/// immediately on launch and doesn't re-download every run.
/// </summary>
public sealed class BackgroundImageService
{
    private const string DailyEndpoint = "https://namaskar.runasp.net/v1/daily";
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    private static readonly string CacheDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Namaskar.Widget");
    private static readonly string ImagePath = Path.Combine(CacheDir, "background.jpg");
    private static readonly string MetaPath = Path.Combine(CacheDir, "background.meta.json");

    private readonly HttpClient _http = new() { Timeout = RequestTimeout };

    /// <summary>
    /// Returns the path to a usable cached image, refreshing it from the
    /// API first if the cache is missing or past its TTL. Falls back to
    /// whatever is cached (even if stale) on any network failure, and to
    /// null only if there's no cache at all and the network is unreachable.
    /// </summary>
    public async Task<string?> GetImagePathAsync()
    {
        var meta = LoadMeta();
        bool cacheIsFresh = meta is not null
            && File.Exists(ImagePath)
            && DateTime.UtcNow - meta.FetchedAtUtc < TimeSpan.FromSeconds(meta.TtlSeconds);

        if (cacheIsFresh)
        {
            return ImagePath;
        }

        try
        {
            await RefreshAsync();
        }
        catch
        {
            // Network unavailable or API error - fall through to whatever is cached.
        }

        return File.Exists(ImagePath) ? ImagePath : null;
    }

    private async Task RefreshAsync()
    {
        string json = await _http.GetStringAsync(DailyEndpoint);
        using var doc = JsonDocument.Parse(json);

        var background = doc.RootElement.GetProperty("background");
        string url = background.GetProperty("url").GetString()!;
        int ttlSeconds = doc.RootElement.GetProperty("cache_ttl_seconds").GetInt32();

        string compressedUrl = url + (url.Contains('?') ? '&' : '?') + "auto=compress&w=1000";
        byte[] bytes = await _http.GetByteArrayAsync(compressedUrl);

        Directory.CreateDirectory(CacheDir);
        await File.WriteAllBytesAsync(ImagePath, bytes);
        SaveMeta(new BackgroundMeta { FetchedAtUtc = DateTime.UtcNow, TtlSeconds = ttlSeconds });
    }

    private static BackgroundMeta? LoadMeta()
    {
        try
        {
            if (!File.Exists(MetaPath))
            {
                return null;
            }

            return JsonSerializer.Deserialize<BackgroundMeta>(File.ReadAllText(MetaPath));
        }
        catch (IOException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static void SaveMeta(BackgroundMeta meta)
    {
        try
        {
            File.WriteAllText(MetaPath, JsonSerializer.Serialize(meta));
        }
        catch (IOException)
        {
        }
    }

    private sealed class BackgroundMeta
    {
        public DateTime FetchedAtUtc { get; set; }
        public int TtlSeconds { get; set; }
    }
}
