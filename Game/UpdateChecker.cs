using System.Net.Http;
using System.Text.Json;
using SE2Core;
using WormholeDrive.Rules;

namespace WormholeDrive.Game;

/// <summary>
/// Asks GitHub, now and then, whether a newer WormholeDrive has been released. Off the game's thread, at most once every
/// twelve hours, and quietly: no network, no answer. Sends nothing but the request itself (no player or world data).
/// One per process, so a single-player game's server and client share it.
/// </summary>
internal sealed class UpdateChecker
{
    public const string ReleasePage = "https://github.com/skyehosting/WormholeDrive/releases/latest";
    private const string LatestApi = "https://api.github.com/repos/skyehosting/WormholeDrive/releases/latest";
    private static readonly TimeSpan Every = TimeSpan.FromHours(12);

    public static UpdateChecker Shared { get; } = new();

    public Version? Running { get; } = typeof(UpdateChecker).Assembly.GetName().Version;
    private Task<string?>? _asking;
    private DateTime _askedAt = DateTime.MinValue;
    private string? _newer;
    private long _seen; // bumped each time a check finds a newer release

    /// <summary>
    /// Call every frame or so. Starts a check when one is due, and returns the newer release's tag once per check that found
    /// one (so the server can say it again every twelve hours); null otherwise.
    /// </summary>
    public string? Poll(ref long told)
    {
        if (_asking == null && DateTime.UtcNow - _askedAt >= Every)
        {
            _askedAt = DateTime.UtcNow;
            _asking = Task.Run(AskAsync);
        }
        if (_asking is { IsCompleted: true } done)
        {
            _asking = null;
            string? tag = done.IsCompletedSuccessfully ? done.Result : null;
            if (ReleaseVersion.IsNewer(tag, Running))
            {
                _newer = tag;
                _seen++;
            }
        }
        if (_newer != null && told != _seen)
        {
            told = _seen;
            return _newer;
        }
        return null;
    }

    private static async Task<string?> AskAsync()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("WormholeDrive-update-check");
            http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            using var reply = await http.GetAsync(LatestApi).ConfigureAwait(false);
            if (!reply.IsSuccessStatusCode)
                return null;
            using var json = JsonDocument.Parse(await reply.Content.ReadAsStringAsync().ConfigureAwait(false));
            return json.RootElement.TryGetProperty("tag_name", out JsonElement tag) ? tag.GetString() : null;
        }
        catch (Exception ex)
        {
            Log.Write($"Update check skipped: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }
}
