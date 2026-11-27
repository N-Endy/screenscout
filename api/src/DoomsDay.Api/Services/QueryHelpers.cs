using System.Net;
using System.Security.Cryptography;
using System.Text;
using DoomsDay.Api.Domain;

namespace DoomsDay.Api.Services;

public sealed record FreshnessInfo(
    DateTimeOffset LastVerifiedAt,
    int AgeMinutes,
    string StalenessLevel,
    string SourceKey,
    string SourceUrl);

public static class FreshnessHelper
{
    public const string Fresh = "fresh";
    public const string Aging = "aging";
    public const string StaleWarning = "stale_warning";
    public const string Expired = "expired";

    public static FreshnessInfo Evaluate(
        DateTimeOffset lastVerifiedAt,
        DateTimeOffset nowUtc,
        string sourceKey,
        string sourceUrl)
    {
        var age = nowUtc - lastVerifiedAt;
        var ageMinutes = Math.Max(0, (int)Math.Floor(age.TotalMinutes));

        var level = age.TotalMinutes switch
        {
            < 30 => Fresh,
            < 120 => Aging,
            <= 720 => StaleWarning,
            _ => Expired
        };

        return new FreshnessInfo(lastVerifiedAt, ageMinutes, level, sourceKey, sourceUrl);
    }

    public static AvailabilityStatus EffectiveAvailability(
        AvailabilityStatus stored,
        string stalenessLevel) =>
        stalenessLevel == Expired ? AvailabilityStatus.Unknown : stored;
}

public static class GeoDistance
{
    private const double EarthRadiusKm = 6371.0;

    public static double? CalculateKm(double? userLat, double? userLng, double targetLat, double targetLng)
    {
        if (userLat is null || userLng is null)
        {
            return null;
        }

        var dLat = ToRadians(targetLat - userLat.Value);
        var dLng = ToRadians(targetLng - userLng.Value);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(userLat.Value)) * Math.Cos(ToRadians(targetLat)) *
                Math.Sin(dLng / 2) * Math.Sin(dLng / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return Math.Round(EarthRadiusKm * c, 1, MidpointRounding.AwayFromZero);
    }

    private static double ToRadians(double deg) => deg * (Math.PI / 180.0);
}

public static class BookingRedirectGuard
{
    private static readonly string[] TrustedTicketingHostSuffixes =
    [
        "reachcinema.io",
        "veezi.com",
        "cinesync.io",
        "syticks.com",
        "filmhouseng.com",
        "genesiscinemas.com",
        "silverbirdcinemas.com",
        "vivacinemas.com",
        "ebonylifeplace.com",
        "ebonylifecinemas.com",
        "ozonecinemas.com",
        "skycinemas.com.ng",
        "bluepicturesng.com",
        "nilecinemas.com"
    ];

    public static bool IsAllowedBookingUrl(string? candidateUrl, string? cinemaBaseUrl)
    {
        if (string.IsNullOrWhiteSpace(candidateUrl) ||
            !Uri.TryCreate(candidateUrl.Trim(), UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (!uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
            !uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var host = uri.Host.ToLowerInvariant();
        if (TrustedTicketingHostSuffixes.Any(suffix =>
            host == suffix || host.EndsWith("." + suffix, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(cinemaBaseUrl) &&
            Uri.TryCreate(cinemaBaseUrl.Trim(), UriKind.Absolute, out var baseUri))
        {
            var rawBaseHost = baseUri.Host.ToLowerInvariant();
            var baseHost = rawBaseHost.StartsWith("www.", StringComparison.Ordinal)
                ? rawBaseHost[4..]
                : rawBaseHost;
            if (host == baseHost || host.EndsWith("." + baseHost, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsAllowedPushEndpoint(string? candidateUrl)
    {
        if (string.IsNullOrWhiteSpace(candidateUrl))
        {
            return false;
        }

        var trimmed = candidateUrl.Trim();
        if (trimmed.Length > 1000 || !Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (!uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            !uri.IsDefaultPort)
        {
            return false;
        }

        var host = uri.Host.TrimEnd('.').ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(host) ||
            host == "localhost" ||
            host.EndsWith(".local", StringComparison.Ordinal) ||
            host.EndsWith(".internal", StringComparison.Ordinal) ||
            !host.Contains('.', StringComparison.Ordinal) ||
            IPAddress.TryParse(host, out _))
        {
            return false;
        }

        return true;
    }
}

public static class IpHasher
{
    public static string Hash(string? remoteIp, string salt)
    {
        var input = $"{salt}:{remoteIp ?? "unknown"}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}

public sealed class CacheVersionTracker
{
    private long _version = 1;
    public long Current => Interlocked.Read(ref _version);
    public void Bump() => Interlocked.Increment(ref _version);
}

public sealed record ShowtimeTierSummaryDto(
    string Format,
    string? SeatTier,
    int ShowtimeCount,
    int AvailableCount,
    int? LowestPriceKobo,
    int? HighestPriceKobo);

public sealed record CinemaPriceTierDto(
    string Format,
    string? SeatTier,
    string Label,
    int PriceKobo,
    string PriceKind,
    string? ConditionNote,
    string SourceUrl,
    DateTimeOffset LastVerifiedAt);

public static class ExperienceHelper
{
    private static readonly string[] CanonicalOrder = ["2D", "3D", "IMAX", "IMAX 3D", "MX4D", "D-Box", "4DX", "VIP"];

    public static bool MatchesFormat(string? format, string? seatTier, string? filter)
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            return true;
        }

        var target = filter.Trim();
        var fmt = (format ?? string.Empty).Trim();
        var tier = (seatTier ?? string.Empty).Trim();

        if (fmt.Equals(target, StringComparison.OrdinalIgnoreCase) ||
            tier.Equals(target, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (target.Equals("IMAX", StringComparison.OrdinalIgnoreCase) &&
            fmt.Contains("IMAX", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (target.Equals("VIP", StringComparison.OrdinalIgnoreCase) &&
            (fmt.Contains("VIP", StringComparison.OrdinalIgnoreCase) ||
             tier.Contains("VIP", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return false;
    }

    public static string[] OrderFormats(IEnumerable<string> formats) =>
        formats
            .Where(f => !string.IsNullOrWhiteSpace(f))
            .Select(f => f.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(f =>
            {
                var idx = Array.FindIndex(CanonicalOrder, c => c.Equals(f, StringComparison.OrdinalIgnoreCase));
                return idx >= 0 ? idx : CanonicalOrder.Length;
            })
            .ThenBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public static IReadOnlyList<ShowtimeTierSummaryDto> BuildTierBreakdown(
        IEnumerable<(string Format, string? SeatTier, string AvailabilityStatus, int? PriceKobo)> items)
    {
        return items
            .GroupBy(x => (
                Format: string.IsNullOrWhiteSpace(x.Format) ? "2D" : x.Format.Trim(),
                SeatTier: NormalizeSeatTier(x.Format, x.SeatTier)))
            .Select(g =>
            {
                var available = g.Where(x => x.AvailabilityStatus != nameof(AvailabilityStatus.SoldOut)).ToList();
                var priced = available.Where(x => x.PriceKobo is not null).Select(x => x.PriceKobo!.Value).ToList();

                return new ShowtimeTierSummaryDto(
                    g.Key.Format,
                    g.Key.SeatTier,
                    g.Count(),
                    available.Count,
                    priced.Count > 0 ? priced.Min() : null,
                    priced.Count > 0 ? priced.Max() : null);
            })
            .OrderBy(x => x.LowestPriceKobo is null ? 1 : 0)
            .ThenBy(x => x.LowestPriceKobo ?? int.MaxValue)
            .ThenBy(x =>
            {
                var idx = Array.FindIndex(CanonicalOrder, c => c.Equals(x.Format, StringComparison.OrdinalIgnoreCase));
                return idx >= 0 ? idx : CanonicalOrder.Length;
            })
            .ThenBy(x => x.SeatTier ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static string? NormalizeSeatTier(string? format, string? seatTier)
    {
        if (string.IsNullOrWhiteSpace(seatTier))
        {
            return null;
        }

        var trimmed = seatTier.Trim();
        return !string.IsNullOrWhiteSpace(format) &&
               trimmed.Equals(format.Trim(), StringComparison.OrdinalIgnoreCase)
            ? null
            : trimmed;
    }

    public static CinemaPriceTierDto ToDto(CinemaPriceTier tier) =>
        new(
            tier.Format,
            NormalizeSeatTier(tier.Format, tier.SeatTier),
            tier.Label,
            tier.PriceKobo,
            tier.PriceKind.ToString(),
            tier.ConditionNote,
            tier.SourceUrl,
            tier.LastVerifiedAt);
}
