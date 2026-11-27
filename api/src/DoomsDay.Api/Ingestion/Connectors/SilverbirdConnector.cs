using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using DoomsDay.Api.Domain;

namespace DoomsDay.Api.Ingestion.Connectors;

public sealed class SilverbirdConnector(PoliteHttpFetcher fetcher) : ICinemaConnector
{
    public string ConnectorKey => "silverbird";

    public async Task<IReadOnlyList<ScrapedShowtime>> FetchShowtimesAsync(
        CinemaTarget target,
        CancellationToken ct = default)
    {
        var branchSlug = string.IsNullOrWhiteSpace(target.ExternalCinemaId)
            ? throw new InvalidOperationException($"Missing ExternalCinemaId for Silverbird cinema '{target.Slug}'.")
            : target.ExternalCinemaId.Trim('/');

        var sourceUrl = $"https://silverbirdcinemas.com/cinema/{branchSlug}/";
        var html = await fetcher.GetStringAsync(sourceUrl, ct);
        return SilverbirdHtmlParser.Parse(html, sourceUrl, target.TimezoneId, DateTimeOffset.UtcNow);
    }
}

public static partial class SilverbirdHtmlParser
{
    [GeneratedRegex(@"(\d{1,2})\s*hours?\s*(\d{1,2})\s*minutes?", RegexOptions.IgnoreCase)]
    private static partial Regex RuntimeRegex();

    [GeneratedRegex(@"\(\s*Release\s+([A-Za-z]+\s+\d{1,2}(?:st|nd|rd|th)?)\s*\)", RegexOptions.IgnoreCase)]
    private static partial Regex ReleaseDateRegex();

    [GeneratedRegex(@"(\d{1,2}:\d{2}\s*(?:am|pm))(?:\s*\(([^)]+)\))?", RegexOptions.IgnoreCase)]
    private static partial Regex ShowtimeTokenRegex();

    [GeneratedRegex(@"/book/([0-9a-f-]+)|/purchase/(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex ExternalIdRegex();

    private static readonly Dictionary<string, DayOfWeek> DayLookup = new(StringComparer.OrdinalIgnoreCase)
    {
        ["MON"] = DayOfWeek.Monday,
        ["MONDAY"] = DayOfWeek.Monday,
        ["TUE"] = DayOfWeek.Tuesday,
        ["TUES"] = DayOfWeek.Tuesday,
        ["TUESDAY"] = DayOfWeek.Tuesday,
        ["WED"] = DayOfWeek.Wednesday,
        ["WEDNESDAY"] = DayOfWeek.Wednesday,
        ["THU"] = DayOfWeek.Thursday,
        ["THUR"] = DayOfWeek.Thursday,
        ["THURS"] = DayOfWeek.Thursday,
        ["THURSDAY"] = DayOfWeek.Thursday,
        ["FRI"] = DayOfWeek.Friday,
        ["FRIDAY"] = DayOfWeek.Friday,
        ["SAT"] = DayOfWeek.Saturday,
        ["SATURDAY"] = DayOfWeek.Saturday,
        ["SUN"] = DayOfWeek.Sunday,
        ["SUNDAY"] = DayOfWeek.Sunday
    };

    public static IReadOnlyList<ScrapedShowtime> Parse(
        string html,
        string sourceUrl,
        string timezoneId,
        DateTimeOffset nowUtc)
    {
        var tz = TimeZoneInfo.FindSystemTimeZoneById(timezoneId);
        var localToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(nowUtc, tz).DateTime);

        var parser = new HtmlParser();
        using var doc = parser.ParseDocument(html);

        var results = new List<ScrapedShowtime>();
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var showtimePara in doc.QuerySelectorAll("p.cinema_page_showtime"))
        {
            var entryContent = showtimePara.ParentElement;
            var titleLink = entryContent?.QuerySelector("h4.entry-title a");
            var rawTitle = titleLink?.TextContent?.Trim();
            if (string.IsNullOrWhiteSpace(rawTitle))
            {
                continue;
            }

            var posterImg = entryContent?.ParentElement?.QuerySelector("img");
            var posterUrl = posterImg?.GetAttribute("src")?.Trim();

            var runtimeMinutes = ParseRuntime(entryContent?.QuerySelector(".entry-date")?.TextContent);
            var minAnchorDate = ParseReleaseAnchorDate(rawTitle, localToday);

            // Walk children of <p class="cinema_page_showtime"> pairing day labels with times
            var children = showtimePara.Children.ToList();
            List<DayOfWeek>? currentDays = null;

            foreach (var child in children)
            {
                if (child.TagName.Equals("SPAN", StringComparison.OrdinalIgnoreCase))
                {
                    var label = child.TextContent.Trim().TrimEnd(':').Trim();
                    currentDays = ParseDaySpec(label);
                    continue;
                }

                if (child.TagName.Equals("STRONG", StringComparison.OrdinalIgnoreCase) && currentDays is { Count: > 0 })
                {
                    var text = child.TextContent.Trim();
                    if (text.Contains("to be updated", StringComparison.OrdinalIgnoreCase))
                    {
                        currentDays = null;
                        continue;
                    }

                    var links = child.QuerySelectorAll("a").ToList();
                    if (links.Count > 0)
                    {
                        foreach (var link in links)
                        {
                            var timeRaw = link.TextContent.Trim();
                            var href = link.GetAttribute("href")?.Trim() ?? sourceUrl;
                            AddShowtimesForDays(results, seenKeys, currentDays, minAnchorDate, tz, rawTitle, posterUrl, runtimeMinutes, timeRaw, href, sourceUrl);
                        }
                    }
                    else
                    {
                        foreach (Match m in ShowtimeTokenRegex().Matches(text))
                        {
                            var timeRaw = m.Value.Trim();
                            AddShowtimesForDays(results, seenKeys, currentDays, minAnchorDate, tz, rawTitle, posterUrl, runtimeMinutes, timeRaw, sourceUrl, sourceUrl);
                        }
                    }

                    currentDays = null;
                }
            }
        }

        return results;
    }

    private static void AddShowtimesForDays(
        List<ScrapedShowtime> results,
        HashSet<string> seenKeys,
        List<DayOfWeek> days,
        DateOnly minAnchorDate,
        TimeZoneInfo tz,
        string rawTitle,
        string? posterUrl,
        int? runtimeMinutes,
        string timeToken,
        string bookingUrl,
        string sourceUrl)
    {
        var match = ShowtimeTokenRegex().Match(timeToken);
        if (!match.Success)
        {
            return;
        }

        if (!DateTime.TryParseExact(
                match.Groups[1].Value.Replace(" ", string.Empty).ToUpperInvariant(),
                ["h:mmtt", "hh:mmtt"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedTime))
        {
            return;
        }

        var tierHint = match.Groups[2].Success ? match.Groups[2].Value.Trim() : null;
        string? seatTier = null;
        string format = string.Empty;
        if (!string.IsNullOrWhiteSpace(tierHint))
        {
            var upperTier = tierHint.Trim().ToUpperInvariant();
            if (upperTier.Contains("VIP"))
            {
                format = "VIP";
                seatTier = upperTier == "VIP" ? null : upperTier;
            }
            else
            {
                format = upperTier;
            }
        }

        var extMatch = ExternalIdRegex().Match(bookingUrl);
        var baseExtId = extMatch.Success
            ? (extMatch.Groups[1].Success ? extMatch.Groups[1].Value : extMatch.Groups[2].Value)
            : null;

        foreach (var day in days)
        {
            var date = NextDateForDayOfWeek(minAnchorDate, day);
            var localDt = new DateTime(date.Year, date.Month, date.Day, parsedTime.Hour, parsedTime.Minute, 0, DateTimeKind.Unspecified);
            var startsAtUtc = new DateTimeOffset(localDt, tz.GetUtcOffset(localDt)).ToUniversalTime();

            var extId = baseExtId is not null && days.Count == 1 ? baseExtId : null;
            var dedupKey = extId ?? $"{rawTitle}|{startsAtUtc:O}|{format}|{seatTier}|{bookingUrl}";
            if (!seenKeys.Add(dedupKey))
            {
                continue;
            }

            results.Add(new ScrapedShowtime(
                MovieTitle: rawTitle,
                PosterUrl: posterUrl,
                RuntimeMinutes: runtimeMinutes,
                StartsAtUtc: startsAtUtc,
                Format: format,
                SeatTier: seatTier,
                PriceKobo: null,
                PriceKind: PriceKind.Unknown,
                AvailabilityStatus: AvailabilityStatus.Available,
                BookingUrl: bookingUrl,
                SourceUrl: sourceUrl,
                ExternalShowtimeId: extId));
        }
    }

    private static DateOnly NextDateForDayOfWeek(DateOnly start, DayOfWeek target)
    {
        var diff = ((int)target - (int)start.DayOfWeek + 7) % 7;
        return start.AddDays(diff);
    }

    private static DateOnly ParseReleaseAnchorDate(string rawTitle, DateOnly localToday)
    {
        var m = ReleaseDateRegex().Match(rawTitle);
        if (!m.Success)
        {
            return localToday;
        }

        var cleaned = Regex.Replace(m.Groups[1].Value, @"(\d+)(st|nd|rd|th)", "$1", RegexOptions.IgnoreCase);
        if (DateTime.TryParseExact(
                $"{cleaned} {localToday.Year}",
                ["MMM d yyyy", "MMMM d yyyy"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var dt))
        {
            var release = DateOnly.FromDateTime(dt);
            if (release < localToday.AddDays(-60))
            {
                release = release.AddYears(1);
            }
            return release > localToday ? release : localToday;
        }

        return localToday;
    }

    private static List<DayOfWeek>? ParseDaySpec(string spec)
    {
        if (string.IsNullOrWhiteSpace(spec))
        {
            return null;
        }

        if (spec.Contains('/'))
        {
            var list = new List<DayOfWeek>();
            foreach (var part in spec.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (DayLookup.TryGetValue(part, out var d))
                {
                    list.Add(d);
                }
            }
            return list.Count > 0 ? list : null;
        }

        if (spec.Contains('-'))
        {
            var parts = spec.Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 2 &&
                DayLookup.TryGetValue(parts[0], out var start) &&
                DayLookup.TryGetValue(parts[1], out var end))
            {
                var list = new List<DayOfWeek>();
                var curr = (int)start;
                for (var i = 0; i < 7; i++)
                {
                    list.Add((DayOfWeek)curr);
                    if (curr == (int)end)
                    {
                        break;
                    }
                    curr = (curr + 1) % 7;
                }
                return list;
            }
        }

        return DayLookup.TryGetValue(spec, out var single) ? [single] : null;
    }

    private static int? ParseRuntime(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var m = RuntimeRegex().Match(text);
        if (!m.Success)
        {
            return null;
        }

        return int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) * 60
             + int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
    }
}
