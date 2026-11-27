using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace DoomsDay.Api.Ingestion;

public sealed record NormalizedMovieInfo(
    string CanonicalTitle,
    string NormalizedTitle,
    string Slug,
    string? DetectedFormat,
    string? DetectedSeatTier);

public static partial class MovieTitleNormalizer
{
    [GeneratedRegex(@"\s*\((?:Release[^)]*|Coming[^)]*|VIP|IMAX(?:\s*2D|\s*3D)?|MX4D|D-Box|2D|3D|4DX)\)\s*", RegexOptions.IgnoreCase)]
    private static partial Regex ParenSuffixRegex();

    [GeneratedRegex(@"(?:\s+|-)(VIP|IMAX(?:\s*2D|\s*3D)?|MX4D|2D|3D|4DX)$", RegexOptions.IgnoreCase)]
    private static partial Regex TrailingFormatRegex();

    [GeneratedRegex(@"(?<=.{3})(VIP|IMAX)$", RegexOptions.IgnoreCase)]
    private static partial Regex GluedSuffixRegex();

    [GeneratedRegex(@"[^a-z0-9\s]+")]
    private static partial Regex NonAlnumRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiSpaceRegex();

    public static NormalizedMovieInfo Parse(string rawTitle)
    {
        var working = (rawTitle ?? string.Empty).Trim();
        string? detectedFormat = null;
        string? detectedSeatTier = null;

        // Capture explicit format/tier tags in parentheses first
        foreach (Match m in ParenSuffixRegex().Matches(working))
        {
            var inner = m.Value.Trim().Trim('(', ')').Trim();
            ApplyFormatHint(inner, ref detectedFormat, ref detectedSeatTier);
        }
        working = ParenSuffixRegex().Replace(working, " ").Trim();

        // Capture trailing space/dash format tokens
        var trailing = TrailingFormatRegex().Match(working);
        if (trailing.Success)
        {
            ApplyFormatHint(trailing.Groups[1].Value, ref detectedFormat, ref detectedSeatTier);
            working = working[..trailing.Index].Trim();
        }
        else
        {
            // Handle titles like "GHOST SOLDIERVIP" seen on Genesis
            var glued = GluedSuffixRegex().Match(working);
            if (glued.Success)
            {
                ApplyFormatHint(glued.Groups[1].Value, ref detectedFormat, ref detectedSeatTier);
                working = working[..glued.Index].Trim();
            }
        }

        working = MultiSpaceRegex().Replace(working, " ").Trim();
        var canonical = ToTitleCaseIfAllCaps(working);
        var normalized = NonAlnumRegex().Replace(canonical.ToLowerInvariant(), " ");
        normalized = MultiSpaceRegex().Replace(normalized, " ").Trim();
        var slug = normalized.Replace(' ', '-');

        return new NormalizedMovieInfo(canonical, normalized, slug, detectedFormat, detectedSeatTier);
    }

    private static void ApplyFormatHint(string token, ref string? format, ref string? seatTier)
    {
        var upper = token.Trim().ToUpperInvariant();
        if (upper.Contains("VIP"))
        {
            format ??= "VIP";
            seatTier ??= upper == "VIP" ? null : upper;
        }
        else if (upper.Contains("IMAX"))
        {
            format ??= upper.Contains("3D") ? "IMAX 3D" : "IMAX";
        }
        else if (upper.Contains("MX4D"))
        {
            format ??= "MX4D";
        }
        else if (upper.Contains("4DX"))
        {
            format ??= "4DX";
        }
        else if (upper is "3D" or "2D")
        {
            format ??= upper;
        }
    }

    private static string ToTitleCaseIfAllCaps(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        var hasLower = value.Any(char.IsLower);
        if (hasLower)
        {
            return value;
        }

        var words = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < words.Length; i++)
        {
            var w = words[i].ToLowerInvariant();
            words[i] = char.ToUpperInvariant(w[0]) + w[1..];
        }
        return string.Join(' ', words);
    }
}

public static class ShowtimeHasher
{
    public static string ComputePayloadHash(ScrapedShowtime item)
    {
        var raw = string.Join('|',
            item.StartsAtUtc.ToUniversalTime().ToString("O"),
            item.Format.Trim().ToUpperInvariant(),
            (item.SeatTier ?? string.Empty).Trim().ToUpperInvariant(),
            item.PriceKobo?.ToString() ?? "NULL",
            item.PriceKind.ToString(),
            item.AvailabilityStatus.ToString(),
            item.BookingUrl.Trim());

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
