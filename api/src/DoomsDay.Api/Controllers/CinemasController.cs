using DoomsDay.Api.Data;
using DoomsDay.Api.Domain;
using DoomsDay.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DoomsDay.Api.Controllers;

[ApiController]
[Route("api/v1/cinemas")]
[EnableRateLimiting("public-read")]
public sealed class CinemasController(
    AppDbContext db,
    IMemoryCache cache,
    CacheVersionTracker cacheVersion,
    TimeProvider timeProvider) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string city = "lagos",
        [FromQuery] string? area = null,
        [FromQuery] string? format = null,
        [FromQuery] double? lat = null,
        [FromQuery] double? lng = null,
        CancellationToken ct = default)
    {
        Response.Headers.CacheControl = "public, max-age=120, stale-while-revalidate=300";
        var citySlug = city.Trim().ToLowerInvariant();
        var cityEntity = await db.Cities
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Slug == citySlug && c.IsActive, ct);

        if (cityEntity is null)
        {
            return NotFound(new { error = $"City '{city}' not found." });
        }

        var cacheKey = $"v{cacheVersion.Current}:cinemas:{citySlug}";
        if (!cache.TryGetValue(cacheKey, out List<Cinema>? cinemas) || cinemas is null)
        {
            cinemas = await db.Cinemas
                .AsNoTracking()
                .Include(c => c.Area)
                .Include(c => c.PriceTiers)
                .Where(c => c.CityId == cityEntity.Id && c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync(ct);

            cache.Set(cacheKey, cinemas, TimeSpan.FromMinutes(5));
        }

        var nowUtc = timeProvider.GetUtcNow();
        var cutoffUtc = nowUtc.AddMinutes(-15);

        var activeShowtimeRows = await db.Showtimes
            .AsNoTracking()
            .Where(s => s.IsActive && s.Cinema.CityId == cityEntity.Id && s.StartsAtUtc >= cutoffUtc)
            .Select(s => new { s.CinemaId, s.Format, s.SeatTier, s.AvailabilityStatus, s.PriceKobo })
            .ToListAsync(ct);

        var activeShowtimeStats = activeShowtimeRows
            .GroupBy(s => s.CinemaId)
            .ToDictionary(
                g => g.Key,
                g => new
                {
                    Count = g.Count(),
                    LowestPriceKobo = g
                        .Where(s => s.AvailabilityStatus != AvailabilityStatus.SoldOut && s.PriceKobo != null)
                        .Min(s => s.PriceKobo),
                    Showtimes = g.ToList()
                });

        var filtered = cinemas.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(area))
        {
            var areaSlug = area.Trim().ToLowerInvariant();
            filtered = filtered.Where(c => c.Area.Slug == areaSlug);
        }

        var formatFilter = format?.Trim();
        if (!string.IsNullOrWhiteSpace(formatFilter))
        {
            filtered = filtered.Where(c =>
                c.PriceTiers.Any(t => ExperienceHelper.MatchesFormat(t.Format, t.SeatTier, formatFilter)) ||
                (activeShowtimeStats.TryGetValue(c.Id, out var st) &&
                 st.Showtimes.Any(s => ExperienceHelper.MatchesFormat(s.Format, s.SeatTier, formatFilter))));
        }

        var items = filtered
            .Select(c =>
            {
                activeShowtimeStats.TryGetValue(c.Id, out var stat);
                var distKm = GeoDistance.CalculateKm(lat, lng, c.Latitude, c.Longitude);
                var hasLiveShows = (stat?.Count ?? 0) > 0;
                var formats = ExperienceHelper.OrderFormats(
                    (hasLiveShows ? c.PriceTiers.Select(t => t.Format) : [])
                        .Concat(stat?.Showtimes.Select(s => s.Format) ?? []));
                var priceTiers = hasLiveShows
                    ? c.PriceTiers
                        .OrderBy(t => t.PriceKobo)
                        .Select(ExperienceHelper.ToDto)
                        .ToList()
                    : [];
                var lowestTierKobo = stat?.LowestPriceKobo;

                return new
                {
                    c.Id,
                    c.Slug,
                    c.Name,
                    c.ChainName,
                    c.Address,
                    c.Latitude,
                    c.Longitude,
                    distanceKm = distKm,
                    c.BookingBaseUrl,
                    c.PromoNotes,
                    c.LastScrapedAt,
                    lastScrapeStatus = c.LastScrapeStatus?.ToString(),
                    activeShowtimeCount = stat?.Count ?? 0,
                    lowestPriceKobo = lowestTierKobo,
                    formats,
                    priceTiers,
                    area = new
                    {
                        c.Area.Slug,
                        c.Area.Name
                    }
                };
            })
            .OrderBy(c => lat is not null && lng is not null ? c.distanceKm ?? double.MaxValue : 0)
            .ThenBy(c => c.Name)
            .ToList();

        return Ok(new
        {
            city = cityEntity.Slug,
            currencyCode = cityEntity.CurrencyCode,
            items
        });
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> GetBySlug(
        string slug,
        [FromQuery] string? date = null,
        CancellationToken ct = default)
    {
        var cinemaSlug = slug.Trim().ToLowerInvariant();

        DateOnly? filterDate = null;
        if (!string.IsNullOrWhiteSpace(date))
        {
            if (!DateOnly.TryParseExact(date.Trim(), "yyyy-MM-dd", out var parsedDate))
            {
                return BadRequest(new { error = "Invalid date format. Use YYYY-MM-DD." });
            }
            filterDate = parsedDate;
        }

        var cinema = await db.Cinemas
            .AsNoTracking()
            .Include(c => c.City)
            .Include(c => c.Area)
            .Include(c => c.PriceTiers)
            .FirstOrDefaultAsync(c => c.Slug == cinemaSlug && c.IsActive, ct);

        if (cinema is null)
        {
            return NotFound(new { error = $"Cinema '{slug}' not found." });
        }

        var nowUtc = timeProvider.GetUtcNow();
        var cutoffUtc = nowUtc.AddMinutes(-15);
        var tz = TimeZoneInfo.FindSystemTimeZoneById(cinema.City.TimezoneId);

        var showtimes = await db.Showtimes
            .AsNoTracking()
            .Include(s => s.Movie)
            .Where(s => s.CinemaId == cinema.Id && s.IsActive && s.StartsAtUtc >= cutoffUtc)
            .OrderBy(s => s.StartsAtUtc)
            .ToListAsync(ct);

        var availableDates = showtimes
            .Select(s => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(s.StartsAtUtc, tz).DateTime))
            .Distinct()
            .OrderBy(d => d)
            .Select(d => d.ToString("yyyy-MM-dd"))
            .ToList();

        if (filterDate is DateOnly targetDate)
        {
            showtimes = showtimes
                .Where(s => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(s.StartsAtUtc, tz).DateTime) == targetDate)
                .ToList();
        }

        var mapped = showtimes.Select(s =>
        {
            var freshness = FreshnessHelper.Evaluate(s.LastVerifiedAt, nowUtc, s.SourceKey, s.SourceUrl);
            var effectiveAvailability = FreshnessHelper.EffectiveAvailability(s.AvailabilityStatus, freshness.StalenessLevel);
            var localDt = TimeZoneInfo.ConvertTime(s.StartsAtUtc, tz);

            return new
            {
                s.Id,
                s.StartsAtUtc,
                localTime = localDt.ToString("HH:mm"),
                localDate = localDt.ToString("yyyy-MM-dd"),
                s.Format,
                seatTier = ExperienceHelper.NormalizeSeatTier(s.Format, s.SeatTier),
                s.PriceKobo,
                priceKind = s.PriceKind.ToString(),
                availabilityStatus = effectiveAvailability.ToString(),
                goPath = $"/go/{s.Id}",
                bookingUrl = s.BookingUrl,
                freshness,
                movie = new
                {
                    s.Movie.Id,
                    s.Movie.Slug,
                    s.Movie.Title,
                    s.Movie.PosterUrl,
                    s.Movie.RuntimeMinutes
                }
            };
        }).ToList();

        var tierBreakdown = ExperienceHelper.BuildTierBreakdown(
            mapped.Select(x => (x.Format, x.seatTier, x.availabilityStatus, x.PriceKobo)));

        var priceTiers = mapped.Count > 0
            ? cinema.PriceTiers
                .OrderBy(t => t.PriceKobo)
                .Select(ExperienceHelper.ToDto)
                .ToList()
            : [];

        return Ok(new
        {
            cinema = new
            {
                cinema.Id,
                cinema.Slug,
                cinema.Name,
                cinema.ChainName,
                cinema.Address,
                cinema.Latitude,
                cinema.Longitude,
                cinema.BookingBaseUrl,
                cinema.PromoNotes,
                cinema.LastScrapedAt,
                lastScrapeStatus = cinema.LastScrapeStatus?.ToString(),
                city = new
                {
                    cinema.City.Slug,
                    cinema.City.Name,
                    cinema.City.CurrencyCode,
                    cinema.City.TimezoneId
                },
                area = new
                {
                    cinema.Area.Slug,
                    cinema.Area.Name
                }
            },
            availableDates,
            priceTiers,
            tierBreakdown,
            showtimes = mapped
        });
    }
}
