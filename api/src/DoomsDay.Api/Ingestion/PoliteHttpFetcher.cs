using System.Net;

namespace DoomsDay.Api.Ingestion;

public sealed class ScrapeBlockedException(string message) : Exception(message);

public sealed class PoliteHttpFetcher(HttpClient httpClient, ILogger<PoliteHttpFetcher> logger)
{
    private static readonly TimeSpan[] RetryDelays =
    [
        TimeSpan.FromSeconds(1),
        TimeSpan.FromSeconds(3)
    ];

    public async Task<string> GetStringAsync(string url, CancellationToken ct = default)
    {
        Exception? lastException = null;

        for (var attempt = 0; attempt <= RetryDelays.Length; attempt++)
        {
            if (attempt > 0)
            {
                await Task.Delay(RetryDelays[attempt - 1], ct);
            }

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.TryAddWithoutValidation("User-Agent",
                    "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36 ScreenScoutBot/0.1");
                request.Headers.TryAddWithoutValidation("Accept",
                    "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
                request.Headers.TryAddWithoutValidation("Accept-Language", "en-US,en;q=0.9");

                using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseContentRead, ct);

                if (response.StatusCode == HttpStatusCode.Forbidden)
                {
                    throw new ScrapeBlockedException($"Access forbidden (HTTP 403) fetching {url}");
                }

                if (response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500)
                {
                    var retryAfter = response.Headers.RetryAfter?.Delta;
                    if (retryAfter is TimeSpan serverDelay && serverDelay > TimeSpan.Zero && attempt < RetryDelays.Length)
                    {
                        var clamped = serverDelay > TimeSpan.FromSeconds(10) ? TimeSpan.FromSeconds(10) : serverDelay;
                        await Task.Delay(clamped, ct);
                    }

                    lastException = new HttpRequestException(
                        $"Transient HTTP {(int)response.StatusCode} from {url}",
                        null,
                        response.StatusCode);
                    logger.LogWarning("Transient HTTP {StatusCode} from {Url} (attempt {Attempt})",
                        (int)response.StatusCode, url, attempt + 1);
                    continue;
                }

                response.EnsureSuccessStatusCode();
                var body = await response.Content.ReadAsStringAsync(ct);

                if (LooksLikeAntiBotGate(body))
                {
                    throw new ScrapeBlockedException($"Anti-bot challenge detected at {url}");
                }

                return body;
            }
            catch (ScrapeBlockedException)
            {
                throw;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (attempt < RetryDelays.Length)
            {
                lastException = ex;
                logger.LogWarning(ex, "Request error for {Url} (attempt {Attempt})", url, attempt + 1);
            }
        }

        throw lastException ?? new HttpRequestException($"Failed to fetch {url}");
    }

    public static bool LooksLikeAntiBotGate(string html)
    {
        if (string.IsNullOrEmpty(html))
        {
            return false;
        }

        var lower = html.AsSpan();
        return lower.Contains("cf-turnstile", StringComparison.OrdinalIgnoreCase)
            || lower.Contains("attention required! | cloudflare", StringComparison.OrdinalIgnoreCase)
            || (lower.Contains("just a moment...", StringComparison.OrdinalIgnoreCase)
                && lower.Contains("cloudflare", StringComparison.OrdinalIgnoreCase));
    }
}
