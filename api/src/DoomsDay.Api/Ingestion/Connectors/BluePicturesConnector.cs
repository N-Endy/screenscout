using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using DoomsDay.Api.Domain;

namespace DoomsDay.Api.Ingestion.Connectors;

public sealed class BluePicturesConnector(PoliteHttpFetcher fetcher) : ICinemaConnector
{
    public string ConnectorKey => "blue_pictures";

    public async Task<IReadOnlyList<ScrapedShowtime>> FetchShowtimesAsync(
        CinemaTarget target,
        CancellationToken ct = default)
    {
        var homeUrl = "https://bluepicturesng.com/";
        var homeHtml = await fetcher.GetStringAsync(homeUrl, ct);
        var ticketHtml = await fetcher.GetStringAsync("https://bluepicturesng.com/value/regular-movie-ticket/", ct);

        var basePriceKobo = BluePicturesHtmlParser.ParseLowestTicketPriceKobo(ticketHtml);
        var movieUrls = BluePicturesHtmlParser.ExtractNowShowingMovieUrls(homeHtml);

        var results = new List<ScrapedShowtime>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var movieUrl in movieUrls.Take(12))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(350), ct);
            var movieHtml = await fetcher.GetStringAsync(movieUrl, ct);
            var parsed = BluePicturesHtmlParser.ParseMoviePage(
                movieHtml,
                movieUrl,
                basePriceKobo,
                target.TimezoneId,
                DateTimeOffset.UtcNow);

            foreach (var item in parsed)
            {
                var key = $"{item.MovieTitle}|{item.StartsAtUtc:O}";
                if (seen.Add(key))
                {
                    results.Add(item);
                }
            }
        }

        return results;
    }
}

public static partial class BluePicturesHtmlParser
{
    [GeneratedRegex(@"https://bluepicturesng\.com/movie/[a-z0-9-]+/?", RegexOptions.IgnoreCase)]
    private static partial Regex MovieUrlRegex();

    [GeneratedRegex(@"(\d{1,2}:\d{2}\s*(?:am|pm))", RegexOptions.IgnoreCase)]
    private static partial Regex Time12Regex();

    [GeneratedRegex(@"₦\s*([\d,]+)(?:\.\d{2})?")]
    private static partial Regex NairaAmountRegex();

    public static IReadOnlyList<string> ExtractNowShowingMovieUrls(string homeHtml)
    {
        return MovieUrlRegex()
            .Matches(homeHtml)
            .Select(m => m.Value.TrimEnd('/') + "/")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static int? ParseLowestTicketPriceKobo(string ticketHtml)
    {
        var parser = new HtmlParser();
        using var doc = parser.ParseDocument(ticketHtml);
        var metaPrice = doc.QuerySelector("meta[name='twitter:data1']")?.GetAttribute("content")
            ?? doc.Body?.TextContent
            ?? string.Empty;

        var matches = NairaAmountRegex().Matches(metaPrice);
        int? lowest = null;
        foreach (Match m in matches)
        {
            var digits = m.Groups[1].Value.Replace(",", string.Empty);
            if (int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out var naira) && naira >= 500)
            {
                var kobo = naira * 100;
                if (lowest is null || kobo < lowest)
                {
                    lowest = kobo;
                }
            }
        }

        return lowest;
    }

    public static IReadOnlyList<ScrapedShowtime> ParseMoviePage(
        string movieHtml,
        string movieUrl,
        int? basePriceKobo,
        string timezoneId,
        DateTimeOffset nowUtc)
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById(timezoneId);
        var localToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(nowUtc, tz).DateTime);

        var parser = new HtmlParser();
        using var doc = parser.ParseDocument(movieHtml);

        var title = doc.QuerySelector("h1.movie-title, h1.entry-title, .ova_movie_single h1")?.TextContent?.Trim()
            ?? doc.Title?.Split('|', '-')[0].Trim();

        if (string.IsNullOrWhiteSpace(title))
        {
            return [];
        }

        var topSection = doc.QuerySelector(".ova_movie_single .top-content") ?? doc.Body;
        var timeRaw = topSection?.QuerySelector(".running-time")?.TextContent?.Trim();
        if (string.IsNullOrWhiteSpace(timeRaw))
        {
            return [];
        }

        var bookingUrl = topSection?.QuerySelector("a[href*='value/']")?.GetAttribute("href")?.Trim()
            ?? "https://bluepicturesng.com/value/regular-movie-ticket/";

        var posterUrl = doc.QuerySelector("meta[property='og:image']")?.GetAttribute("content")?.Trim();

        var results = new List<ScrapedShowtime>();
        foreach (Match m in Time12Regex().Matches(timeRaw))
        {
            if (!DateTime.TryParseExact(
                    m.Groups[1].Value.Replace(" ", string.Empty).ToUpperInvariant(),
                    ["h:mmtt", "hh:mmtt"],
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsedTime))
            {
                continue;
            }

            var localDt = new DateTime(localToday.Year, localToday.Month, localToday.Day, parsedTime.Hour, parsedTime.Minute, 0, DateTimeKind.Unspecified);
            var startsAtUtc = new DateTimeOffset(localDt, tz.GetUtcOffset(localDt)).ToUniversalTime();

            results.Add(new ScrapedShowtime(
                MovieTitle: title,
                PosterUrl: posterUrl,
                RuntimeMinutes: null,
                StartsAtUtc: startsAtUtc,
                Format: "2D",
                SeatTier: "Regular",
                PriceKobo: basePriceKobo,
                PriceKind: basePriceKobo is not null ? PriceKind.EstimatedRange : PriceKind.Unknown,
                AvailabilityStatus: AvailabilityStatus.Available,
                BookingUrl: bookingUrl,
                SourceUrl: movieUrl,
                ExternalShowtimeId: null));
        }

        return results;
    }
}
