namespace DoomsDay.Api.Domain;

public sealed class City
{
    public Guid Id { get; set; }
    public required string Slug { get; set; }
    public required string Name { get; set; }
    public required string CountryCode { get; set; }
    public required string CurrencyCode { get; set; }
    public required string TimezoneId { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Area> Areas { get; set; } = [];
    public ICollection<Cinema> Cinemas { get; set; } = [];
}

public sealed class Area
{
    public Guid Id { get; set; }
    public Guid CityId { get; set; }
    public required string Slug { get; set; }
    public required string Name { get; set; }
    public double CenterLat { get; set; }
    public double CenterLng { get; set; }

    public City City { get; set; } = null!;
    public ICollection<Cinema> Cinemas { get; set; } = [];
}

public sealed class Cinema
{
    public Guid Id { get; set; }
    public Guid CityId { get; set; }
    public Guid AreaId { get; set; }
    public required string Slug { get; set; }
    public required string Name { get; set; }
    public required string ChainName { get; set; }
    public required string Address { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public required string ConnectorKey { get; set; }
    public string? ExternalCinemaId { get; set; }
    public required string BookingBaseUrl { get; set; }
    public string? PromoNotes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? LastScrapedAt { get; set; }
    public ScrapeStatus? LastScrapeStatus { get; set; }

    public City City { get; set; } = null!;
    public Area Area { get; set; } = null!;
    public ICollection<Showtime> Showtimes { get; set; } = [];
    public ICollection<ScrapeRun> ScrapeRuns { get; set; } = [];
    public ICollection<CinemaPriceTier> PriceTiers { get; set; } = [];
}

public sealed class CinemaPriceTier
{
    public Guid Id { get; set; }
    public Guid CinemaId { get; set; }
    public required string Format { get; set; }
    public string? SeatTier { get; set; }
    public required string Label { get; set; }
    public int PriceKobo { get; set; }
    public PriceKind PriceKind { get; set; } = PriceKind.BaseTicket;
    public string? ConditionNote { get; set; }
    public required string SourceUrl { get; set; }
    public DateTimeOffset LastVerifiedAt { get; set; }

    public Cinema Cinema { get; set; } = null!;
}

public sealed class Movie
{
    public Guid Id { get; set; }
    public required string Slug { get; set; }
    public required string Title { get; set; }
    public required string NormalizedTitle { get; set; }
    public int? RuntimeMinutes { get; set; }
    public string? Rating { get; set; }
    public string? PosterUrl { get; set; }
    public DateOnly? ReleaseDate { get; set; }
    public bool IsFeatured { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<MovieAlias> Aliases { get; set; } = [];
    public ICollection<Showtime> Showtimes { get; set; } = [];
}

public sealed class MovieAlias
{
    public Guid Id { get; set; }
    public Guid MovieId { get; set; }
    public required string SourceKey { get; set; }
    public required string RawTitle { get; set; }

    public Movie Movie { get; set; } = null!;
}

public sealed class Showtime
{
    public Guid Id { get; set; }
    public Guid CinemaId { get; set; }
    public Guid MovieId { get; set; }
    public DateTimeOffset StartsAtUtc { get; set; }
    public required string Format { get; set; }
    public string? SeatTier { get; set; }
    public int? PriceKobo { get; set; }
    public PriceKind PriceKind { get; set; } = PriceKind.Unknown;
    public AvailabilityStatus AvailabilityStatus { get; set; } = AvailabilityStatus.Unknown;
    public required string BookingUrl { get; set; }
    public required string SourceKey { get; set; }
    public required string SourceUrl { get; set; }
    public string? ExternalShowtimeId { get; set; }
    public required string PayloadHash { get; set; }
    public DateTimeOffset FirstSeenAt { get; set; }
    public DateTimeOffset LastVerifiedAt { get; set; }
    public bool IsActive { get; set; } = true;

    public Cinema Cinema { get; set; } = null!;
    public Movie Movie { get; set; } = null!;
    public ICollection<PriceSnapshot> PriceSnapshots { get; set; } = [];
    public ICollection<UserReport> Reports { get; set; } = [];
}

public sealed class PriceSnapshot
{
    public Guid Id { get; set; }
    public Guid ShowtimeId { get; set; }
    public int? PriceKobo { get; set; }
    public PriceKind PriceKind { get; set; }
    public AvailabilityStatus AvailabilityStatus { get; set; }
    public DateTimeOffset CapturedAt { get; set; }

    public Showtime Showtime { get; set; } = null!;
}

public sealed class ScrapeRun
{
    public Guid Id { get; set; }
    public required string ConnectorKey { get; set; }
    public Guid? CinemaId { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public ScrapeStatus Status { get; set; }
    public int ItemsFound { get; set; }
    public int ItemsUpdated { get; set; }
    public string? ErrorMessage { get; set; }
    public int? DurationMs { get; set; }

    public Cinema? Cinema { get; set; }
}

public sealed class AlertSubscription
{
    public Guid Id { get; set; }
    public Guid CityId { get; set; }
    public Guid MovieId { get; set; }
    public Guid? CinemaId { get; set; }
    public Guid? AreaId { get; set; }
    public int? MaxPriceKobo { get; set; }
    public AlertChannel Channel { get; set; }
    public string? Email { get; set; }
    public string? PushEndpoint { get; set; }
    public string? PushP256dh { get; set; }
    public string? PushAuth { get; set; }
    public required string UnsubscribeToken { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? LastNotifiedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public City City { get; set; } = null!;
    public Movie Movie { get; set; } = null!;
    public Cinema? Cinema { get; set; }
    public Area? Area { get; set; }
}

public sealed class UserReport
{
    public Guid Id { get; set; }
    public Guid ShowtimeId { get; set; }
    public ReportType ReportType { get; set; }
    public string? Note { get; set; }
    public required string ReporterIpHash { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Showtime Showtime { get; set; } = null!;
}

public sealed class OutboundClick
{
    public Guid Id { get; set; }
    public Guid ShowtimeId { get; set; }
    public string? ReferrerPage { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public Showtime Showtime { get; set; } = null!;
}
