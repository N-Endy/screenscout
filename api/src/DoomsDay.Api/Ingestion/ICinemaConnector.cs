using DoomsDay.Api.Domain;

namespace DoomsDay.Api.Ingestion;

public sealed record CinemaTarget(
    Guid CinemaId,
    string Slug,
    string Name,
    string BookingBaseUrl,
    string? ExternalCinemaId,
    string TimezoneId);

public sealed record ScrapedShowtime(
    string MovieTitle,
    string? PosterUrl,
    int? RuntimeMinutes,
    DateTimeOffset StartsAtUtc,
    string Format,
    string? SeatTier,
    int? PriceKobo,
    PriceKind PriceKind,
    AvailabilityStatus AvailabilityStatus,
    string BookingUrl,
    string SourceUrl,
    string? ExternalShowtimeId);

public sealed record IngestionRunSummary(
    string ConnectorKey,
    Guid CinemaId,
    string CinemaSlug,
    ScrapeStatus Status,
    int ItemsFound,
    int ItemsUpdated,
    int ItemsDeactivated,
    int DurationMs,
    string? ErrorMessage);

public interface ICinemaConnector
{
    string ConnectorKey { get; }

    Task<IReadOnlyList<ScrapedShowtime>> FetchShowtimesAsync(
        CinemaTarget target,
        CancellationToken ct = default);
}
