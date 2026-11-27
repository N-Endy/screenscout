using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using DoomsDay.Api.Data;
using DoomsDay.Api.Domain;
using DoomsDay.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace DoomsDay.Api.Ingestion.Connectors;

public sealed record ParsedPriceTier(
    string Format,
    string? SeatTier,
    string Label,
    int PriceKobo,
    PriceKind PriceKind,
    string? ConditionNote);

public static partial class FilmhousePriceParser
{
    public const string TicketPricesUrl = "https://www.filmhouseng.com/ticket-prices";

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiSpaceRegex();

    [GeneratedRegex(@"₦\s*([\d,.]+)")]
    private static partial Regex NairaTierPriceRegex();

    public static IReadOnlyDictionary<string, string> ParseBranchSummaries(string html)
    {
        var cards = ExtractBranchLines(html);
        return cards.ToDictionary(
            kv => kv.Key,
            kv => string.Join(" · ", kv.Value),
            StringComparer.OrdinalIgnoreCase);
    }

    public static IReadOnlyDictionary<string, IReadOnlyList<ParsedPriceTier>> ParseBranchTiers(string html)
    {
        var cards = ExtractBranchLines(html);
        var result = new Dictionary<string, IReadOnlyList<ParsedPriceTier>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (branchKey, lines) in cards)
        {
            var tiers = ParseTierLines(lines);
            if (tiers.Count > 0)
            {
                result[branchKey] = tiers;
            }
        }
        return result;
    }

    public static IReadOnlyList<ParsedPriceTier> ParseTierSummary(string? summary)
    {
        if (string.IsNullOrWhiteSpace(summary))
        {
            return [];
        }

        var parts = summary.Split('·', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return ParseTierLines(parts);
    }

    public static IReadOnlyList<ParsedPriceTier> ParseTierLines(IEnumerable<string> lines)
    {
        var parsed = new List<ParsedPriceTier>();
        foreach (var raw in lines)
        {
            var cleaned = MultiSpaceRegex().Replace(raw.Replace('\u00A0', ' ').Trim(), " ");
            if (string.IsNullOrWhiteSpace(cleaned))
            {
                continue;
            }

            var priceMatch = NairaTierPriceRegex().Match(cleaned);
            if (!priceMatch.Success)
            {
                continue;
            }

            var rawNum = priceMatch.Groups[1].Value.Trim();
            // Handle Filmhouse typo e.g. "₦7.500" meaning 7,500 NGN (exact 3 digits after dot)
            if (Regex.IsMatch(rawNum, @"^\d+\.\d{3}$"))
            {
                rawNum = rawNum.Replace(".", string.Empty);
            }
            rawNum = rawNum.Replace(",", string.Empty);

            if (!decimal.TryParse(rawNum, NumberStyles.Number, CultureInfo.InvariantCulture, out var naira) ||
                naira < 500)
            {
                continue;
            }

            var kobo = (int)decimal.Round(naira * 100m, 0, MidpointRounding.AwayFromZero);
            var labelText = cleaned[..priceMatch.Index].Trim(' ', '-', '–', ':');
            if (string.IsNullOrWhiteSpace(labelText))
            {
                labelText = "Ticket";
            }

            var (format, seatTier, condition) = ClassifyTier(labelText);
            parsed.Add(new ParsedPriceTier(
                Format: format,
                SeatTier: seatTier,
                Label: labelText,
                PriceKobo: kobo,
                PriceKind: PriceKind.EstimatedRange,
                ConditionNote: condition));
        }

        return parsed;
    }

    /// <summary>
    /// Normalizes common Nigerian thousands dot-typos in published price strings (e.g. "₦7.500" -> "₦7,500").
    /// </summary>
    public static string NormalizePromoSummary(string text) =>
        string.IsNullOrWhiteSpace(text)
            ? text
            : Regex.Replace(text, @"(₦\s*\d+)\.(\d{3})\b", "$1,$2");

    private static (string Format, string? SeatTier, string? ConditionNote) ClassifyTier(string label)
    {
        var upper = label.ToUpperInvariant();

        string format;
        if (upper.Contains("IMAX"))
        {
            format = upper.Contains("3D") ? "IMAX 3D" : "IMAX";
        }
        else if (upper.Contains("MX4D"))
        {
            format = "MX4D";
        }
        else if (upper.Contains("D-BOX") || upper.Contains("DBOX"))
        {
            format = "D-Box";
        }
        else if (upper.Contains("4DX"))
        {
            format = "4DX";
        }
        else if (upper.Contains("3D"))
        {
            format = "3D";
        }
        else if (upper.Contains("VIP"))
        {
            format = "VIP";
        }
        else
        {
            format = "2D";
        }

        string? condition = upper.Contains("WEDNESDAY") || upper.Contains("WED")
            ? "Wednesdays"
            : null;

        string? seatTier = null;
        if (upper.Contains("STUDENT") || upper.Contains("CORPER"))
        {
            seatTier = "Student / Corper";
        }
        else if (upper.Contains("POP"))
        {
            seatTier = "Pop Promo";
        }
        else if (upper.Contains("PREMIUM") && upper.Contains("BLOCKBUSTER"))
        {
            seatTier = "Premium Blockbuster";
        }
        else if (upper.Contains("PREMIUM"))
        {
            seatTier = "Premium";
        }
        else if (upper.Contains("BLOCKBUSTER"))
        {
            seatTier = "Blockbuster";
        }
        else if (upper.Contains("STANDARD") || upper.Contains("REGULAR"))
        {
            seatTier = "Standard";
        }
        else if (upper.Contains("VVIP"))
        {
            seatTier = "VVIP";
        }

        return (format, seatTier, condition);
    }

    private static Dictionary<string, List<string>> ExtractBranchLines(string html)
    {
        var parser = new HtmlParser();
        using var doc = parser.ParseDocument(html);

        var result = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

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
                result[branchKey] = tiers;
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
        var html = await fetcher.GetStringAsync(FilmhousePriceParser.TicketPricesUrl, ct);
        var summaries = FilmhousePriceParser.ParseBranchSummaries(html);
        var tierMap = FilmhousePriceParser.ParseBranchTiers(html);
        var now = timeProvider.GetUtcNow();

        var cinemas = await db.Cinemas
            .Include(c => c.PriceTiers)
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

            cinema.PromoNotes = FilmhousePriceParser.NormalizePromoSummary(summary);
            cinema.LastScrapedAt = now;
            cinema.LastScrapeStatus = ScrapeStatus.Succeeded;

            if (tierMap.TryGetValue(branchKey, out var parsedTiers))
            {
                db.CinemaPriceTiers.RemoveRange(cinema.PriceTiers);
                foreach (var tier in parsedTiers)
                {
                    db.CinemaPriceTiers.Add(new CinemaPriceTier
                    {
                        Id = Guid.NewGuid(),
                        CinemaId = cinema.Id,
                        Format = tier.Format,
                        SeatTier = tier.SeatTier,
                        Label = tier.Label,
                        PriceKobo = tier.PriceKobo,
                        PriceKind = tier.PriceKind,
                        ConditionNote = tier.ConditionNote,
                        SourceUrl = FilmhousePriceParser.TicketPricesUrl,
                        LastVerifiedAt = now
                    });
                }
            }

            updated++;
        }

        await db.SaveChangesAsync(ct);
        cacheVersion?.Bump();
        logger.LogInformation("Synced Filmhouse branch price summaries & tiers for {Count} cinemas", updated);
        return updated;
    }
}
