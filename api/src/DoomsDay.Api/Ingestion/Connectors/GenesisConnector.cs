using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using DoomsDay.Api.Domain;

namespace DoomsDay.Api.Ingestion.Connectors;

public sealed class GenesisConnector(PoliteHttpFetcher fetcher) : ICinemaConnector
{
    public string ConnectorKey => "genesis";

    public async Task<IReadOnlyList<ScrapedShowtime>> FetchShowtimesAsync(
        CinemaTarget target,
        CancellationToken ct = default)
    {
        var branchPath = string.IsNullOrWhiteSpace(target.ExternalCinemaId)
            ? throw new InvalidOperationException($"Missing ExternalCinemaId for Genesis cinema '{target.Slug}'.")
            : target.ExternalCinemaId.Trim('/');

        var sourceUrl = $"https://genesiscinemas.com/{branchPath}/";
        var html = await fetcher.GetStringAsync(sourceUrl, ct);
        return GenesisHtmlParser.Parse(html, sourceUrl, target.TimezoneId, DateTimeOffset.UtcNow);
    }
}

public static partial class GenesisHtmlParser
{
    [GeneratedRegex(@"\b([01]?\d|2[0-3]):([0-5]\d)\b")]
    private static partial Regex Time24Regex();

    [GeneratedRegex(@"/booknow/(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex BookNowIdRegex();

    public static IReadOnlyList<ScrapedShowtime> Parse(
        string html,
        string sourceUrl,
        string timezoneId,
        DateTimeOffset fallbackNowUtc)
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById(timezoneId);
        var parser = new HtmlParser();
        using var doc = parser.ParseDocument(html);

        var activeDate = ResolveActiveDate(doc, tz, fallbackNowUtc);
        var results = new List<ScrapedShowtime>();
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var card in doc.QuerySelectorAll(".jacro-showtime-list"))
        {
            var container = card.ParentElement?.ParentElement?.ParentElement ?? card.ParentElement;
            var titleLink = container?.QuerySelector("h3 a")
                ?? container?.ParentElement?.QuerySelector("h3 a");
            var rawTitle = titleLink?.TextContent?.Trim();
            if (string.IsNullOrWhiteSpace(rawTitle))
            {
                continue;
            }

            var posterImg = container?.ParentElement?.QuerySelector("img")
                ?? container?.QuerySelector("img");
            var posterUrl = posterImg?.GetAttribute("src")?.Trim();
            if (!string.IsNullOrWhiteSpace(posterUrl) && posterUrl.Contains("default.png", StringComparison.OrdinalIgnoreCase))
            {
                posterUrl = null;
            }

            foreach (var btn in card.QuerySelectorAll("a.perfbtn"))
            {
                var timeText = btn.TextContent.Trim();
                var timeMatch = Time24Regex().Match(timeText);
                if (!timeMatch.Success)
                {
                    continue;
                }

                var hour = int.Parse(timeMatch.Groups[1].Value, CultureInfo.InvariantCulture);
                var minute = int.Parse(timeMatch.Groups[2].Value, CultureInfo.InvariantCulture);
                var localDateTime = new DateTime(activeDate.Year, activeDate.Month, activeDate.Day, hour, minute, 0, DateTimeKind.Unspecified);
                var startsAtUtc = new DateTimeOffset(localDateTime, tz.GetUtcOffset(localDateTime)).ToUniversalTime();

                var bookingUrl = btn.GetAttribute("href")?.Trim() ?? sourceUrl;
                var externalIdMatch = BookNowIdRegex().Match(bookingUrl);
                var externalId = externalIdMatch.Success ? externalIdMatch.Groups[1].Value : null;

                var dedupKey = externalId ?? $"{rawTitle}|{startsAtUtc:O}|{bookingUrl}";
                if (!seenKeys.Add(dedupKey))
                {
                    continue;
                }

                var isSoldOut = btn.ClassList.Contains("soldout")
                    || btn.ClassList.Contains("disabled")
                    || timeText.Contains("sold out", StringComparison.OrdinalIgnoreCase);

                results.Add(new ScrapedShowtime(
                    MovieTitle: rawTitle,
                    PosterUrl: posterUrl,
                    RuntimeMinutes: null,
                    StartsAtUtc: startsAtUtc,
                    Format: string.Empty,
                    SeatTier: null,
                    PriceKobo: null,
                    PriceKind: PriceKind.Unknown,
                    AvailabilityStatus: isSoldOut ? AvailabilityStatus.SoldOut : AvailabilityStatus.Available,
                    BookingUrl: bookingUrl,
                    SourceUrl: sourceUrl,
                    ExternalShowtimeId: externalId));
            }
        }

        return results;
    }

    private static DateOnly ResolveActiveDate(
        AngleSharp.Html.Dom.IHtmlDocument doc,
        TimeZoneInfo tz,
        DateTimeOffset fallbackNowUtc)
    {
        var activeEl = doc.QuerySelector("a.film_date_value.active")
            ?? doc.QuerySelector("a.film_date_value.film-date-first")
            ?? doc.QuerySelector("a.film_date_value[rel]");

        var rel = activeEl?.GetAttribute("rel")?.Trim();
        if (!string.IsNullOrWhiteSpace(rel) && DateOnly.TryParseExact(rel, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return parsed;
        }

        var localNow = TimeZoneInfo.ConvertTime(fallbackNowUtc, tz);
        return DateOnly.FromDateTime(localNow.DateTime);
    }
}
