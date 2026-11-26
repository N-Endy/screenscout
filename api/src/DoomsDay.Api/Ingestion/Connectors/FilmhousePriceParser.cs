using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using DoomsDay.Api.Data;
using DoomsDay.Api.Domain;
using DoomsDay.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace DoomsDay.Api.Ingestion.Connectors;

public sealed record FilmhouseBranchPriceSummary(string BranchName, string Summary);

public static partial class FilmhousePriceParser
{
    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiSpaceRegex();

    public static IReadOnlyDictionary<string, string> ParseBranchSummaries(string html)
    {
        var parser = new HtmlParser();
        using var doc = parser.ParseDocument(html);

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var card in doc.QuerySelectorAll(".membershipcard"))
        {
            var heading = card.QuerySelector("h5")?.TextContent?.Trim();
            if (string.IsNullOrWhiteSpace(heading) ||
                !heading.StartsWith("Filmhouse ", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var branchKey = heading["Filmhouse ".Length..].Trim().ToLowerInvariant();
            var tiers = card.QuerySelectorAll("li")
                .Select(li => MultiSpaceRegex().Replace(li.TextContent.Replace('\u00A0', ' ').Trim(), " "))
                .Where(t => !string.IsNullOrWhiteSpace(t) &&
                            !t.Contains("CUBE", StringComparison.OrdinalIgnoreCase) &&
                            !t.Contains("GUESTS", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (tiers.Count > 0)
            {
                result[branchKey] = string.Join(" · ", tiers);
            }
        }

        return result;
    }
}

public sealed class FilmhousePriceSyncJob(
    AppDbContext db,
    PoliteHttpFetcher fetcher,
    TimeProvider timeProvider,
    ILogger<FilmhousePriceSyncJob> logger,
    CacheVersionTracker? cacheVersion = null)
{
    private const string TicketPricesUrl = "https://www.filmhouseng.com/ticket-prices";

    private static readonly Dictionary<string, string> ExternalIdToHeadingBranch = new(StringComparer.OrdinalIgnoreCase)
    {
        ["lekki"] = "lekki",
        ["landmark"] = "landmark",
        ["circle"] = "circle mall",
        ["surulere"] = "surulere",
        ["ikota"] = "ikota",
        ["palmslekki"] = "palms"
    };

    public async Task<int> SyncAsync(CancellationToken ct = default)
    {
        var html = await fetcher.GetStringAsync(TicketPricesUrl, ct);
        var summaries = FilmhousePriceParser.ParseBranchSummaries(html);
        var now = timeProvider.GetUtcNow();

        var cinemas = await db.Cinemas
            .Where(c => c.IsActive && c.ConnectorKey == "filmhouse")
            .ToListAsync(ct);

        var updated = 0;
        foreach (var cinema in cinemas)
        {
            if (cinema.ExternalCinemaId is null ||
                !ExternalIdToHeadingBranch.TryGetValue(cinema.ExternalCinemaId, out var branchKey) ||
                !summaries.TryGetValue(branchKey, out var summary))
            {
                continue;
            }

            cinema.PromoNotes = summary;
            cinema.LastScrapedAt = now;
            cinema.LastScrapeStatus = ScrapeStatus.Succeeded;
            updated++;
        }

        await db.SaveChangesAsync(ct);
        cacheVersion?.Bump();
        logger.LogInformation("Synced Filmhouse branch price summaries for {Count} cinemas", updated);
        return updated;
    }
}
