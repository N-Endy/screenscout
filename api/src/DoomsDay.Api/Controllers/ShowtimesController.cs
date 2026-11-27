using DoomsDay.Api.Data;
using DoomsDay.Api.Domain;
using DoomsDay.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DoomsDay.Api.Controllers;

[ApiController]
[Route("api/v1/showtimes")]
public sealed class ShowtimesController(
    AppDbContext db,
    IMemoryCache cache,
    CacheVersionTracker cacheVersion,
    IConfiguration configuration,
    TimeProvider timeProvider) : ControllerBase
{
    public sealed record ReportRequest(string ReportType, string? Note);

    [HttpGet("search")]
    [EnableRateLimiting("public-read")]
    public async Task<IActionResult> Search(
        [FromQuery] string city = "lagos",
        [FromQuery] string? movieSlug = null,
        [FromQuery] string? q = null,
        [FromQuery] string? area = null,
        [FromQuery] double? lat = null,
        [FromQuery] double? lng = null,
        [FromQuery] string? date = null,
        [FromQuery] int? maxPriceNgn = null,
        [FromQuery] string? format = null,
        [FromQuery] bool hideSoldOut = true,
        [FromQuery] string sort = "price",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        Response.Headers.CacheControl = "public, max-age=60, stale-while-revalidate=120";
        var citySlug = city.Trim().ToLowerInvariant();
        var boundedPage = Math.Max(1, page);
        var boundedPageSize = Math.Clamp(pageSize, 1, 50);

        DateOnly? filterDate = null;
        if (!string.IsNullOrWhiteSpace(date))
        {
            if (!DateOnly.TryParseExact(date.Trim(), "yyyy-MM-dd", out var parsedDate))
            {
                return BadRequest(new { error = "Invalid date format. Use YYYY-MM-DD." });
            }
            filterDate = parsedDate;
        }

        var cityEntity = await db.Cities
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Slug == citySlug && c.IsActive, ct);

        if (cityEntity is null)
        {
            return NotFound(new { error = $"City '{city}' not found." });
        }

        // Cache base active showtimes for the city (without lat/lng) for 60s
        var baseCacheKey = $"v{cacheVersion.Current}:showtimes_city:{citySlug}";
        if (!cache.TryGetValue(baseCacheKey, out List<Showtime>? rawShowtimes) || rawShowtimes is null)
        {
            var cutoffUtc = timeProvider.GetUtcNow().AddMinutes(-15);
            rawShowtimes = await db.Showtimes
                .AsNoTracking()
                .Include(s => s.Cinema).ThenInclude(c => c.Area)
                .Include(s => s.Movie)
                .Where(s => s.IsActive &&
                            s.Cinema.IsActive &&
                            s.Cinema.CityId == cityEntity.Id &&
                            s.StartsAtUtc >= cutoffUtc)
                .OrderBy(s => s.StartsAtUtc)
                .ToListAsync(ct);

            cache.Set(baseCacheKey, rawShowtimes, TimeSpan.FromSeconds(60));
        }

        var tz = TimeZoneInfo.FindSystemTimeZoneById(cityEntity.TimezoneId);
        var nowUtc = timeProvider.GetUtcNow();

        IEnumerable<Showtime> filtered = rawShowtimes;

        if (!string.IsNullOrWhiteSpace(movieSlug))
        {
            var ms = movieSlug.Trim().ToLowerInvariant();
            filtered = filtered.Where(s => s.Movie.Slug == ms);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var queryText = q.Trim();
            filtered = filtered.Where(s =>
                s.Movie.Title.Contains(queryText, StringComparison.OrdinalIgnoreCase) ||
                s.Cinema.Name.Contains(queryText, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(area))
        {
            var areaSlug = area.Trim().ToLowerInvariant();
            filtered = filtered.Where(s => s.Cinema.Area.Slug == areaSlug);
        }

        if (filterDate is DateOnly targetDate)
        {
            filtered = filtered.Where(s =>
                DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(s.StartsAtUtc, tz).DateTime) == targetDate);
        }

        if (!string.IsNullOrWhiteSpace(format))
        {
            var fmt = format.Trim();
            filtered = filtered.Where(s => ExperienceHelper.MatchesFormat(s.Format, s.SeatTier, fmt));
        }

        if (maxPriceNgn is int maxNgn)
        {
            var maxKobo = maxNgn * 100;
            filtered = filtered.Where(s => s.PriceKobo is not null && s.PriceKobo <= maxKobo);
        }

        var projected = filtered.Select(s =>
        {
            var freshness = FreshnessHelper.Evaluate(s.LastVerifiedAt, nowUtc, s.SourceKey, s.SourceUrl);
            var effectiveAvailability = FreshnessHelper.EffectiveAvailability(s.AvailabilityStatus, freshness.StalenessLevel);
            var distKm = GeoDistance.CalculateKm(lat, lng, s.Cinema.Latitude, s.Cinema.Longitude);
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
                distanceKm = distKm,
                freshness,
                movie = new
                {
                    s.Movie.Id,
                    s.Movie.Slug,
                    s.Movie.Title,
                    s.Movie.PosterUrl,
                    s.Movie.RuntimeMinutes
                },
                cinema = new
                {
                    s.Cinema.Id,
                    s.Cinema.Slug,
                    s.Cinema.Name,
                    s.Cinema.ChainName,
                    s.Cinema.Address,
                    s.Cinema.Latitude,
                    s.Cinema.Longitude,
                    area = new
                    {
                        s.Cinema.Area.Slug,
                        s.Cinema.Area.Name
                    }
                }
            };
        });

        if (hideSoldOut)
        {
            projected = projected.Where(x => x.availabilityStatus != nameof(AvailabilityStatus.SoldOut));
        }

        var normalizedSort = sort.Trim().ToLowerInvariant();
        var sorted = normalizedSort switch
        {
            "distance" when lat is not null && lng is not null => projected
                .OrderBy(x => x.distanceKm ?? double.MaxValue)
                .ThenBy(x => x.StartsAtUtc)
                .ToList(),
            "time" => projected
                .OrderBy(x => x.StartsAtUtc)
                .ThenBy(x => x.PriceKobo ?? int.MaxValue)
                .ToList(),
            _ => projected
                .OrderBy(x => x.freshness.StalenessLevel == FreshnessHelper.Expired ? 1 : 0)
                .ThenBy(x => x.PriceKobo is null ? 1 : 0)
                .ThenBy(x => x.PriceKobo ?? int.MaxValue)
                .ThenBy(x => x.distanceKm ?? double.MaxValue)
                .ThenBy(x => x.StartsAtUtc)
                .ToList()
        };

        var totalCount = sorted.Count;
        var items = sorted
            .Skip((boundedPage - 1) * boundedPageSize)
            .Take(boundedPageSize)
            .ToList();

        return Ok(new
        {
            city = cityEntity.Slug,
            currencyCode = cityEntity.CurrencyCode,
            timezoneId = cityEntity.TimezoneId,
            items,
            page = boundedPage,
            pageSize = boundedPageSize,
            totalCount,
            hasMore = boundedPage * boundedPageSize < totalCount
        });
    }

    [HttpPost("{id:guid}/report")]
    [EnableRateLimiting("report")]
    public async Task<IActionResult> Report(
        Guid id,
        [FromBody] ReportRequest request,
        CancellationToken ct = default)
    {
        if (!Enum.TryParse<ReportType>(request.ReportType?.Trim(), ignoreCase: true, out var reportType))
        {
            return BadRequest(new
            {
                error = "Invalid reportType. Allowed values: WrongPrice, SoldOut, WrongTime, BrokenLink."
            });
        }

        var showtimeExists = await db.Showtimes.AnyAsync(s => s.Id == id, ct);
        if (!showtimeExists)
        {
            return NotFound(new { error = $"Showtime '{id}' not found." });
        }

        var salt = configuration["Security:IpHashSalt"] ?? "doomsday-lagos-dev-salt";
        var ipHash = IpHasher.Hash(HttpContext.Connection.RemoteIpAddress?.ToString(), salt);

        var note = string.IsNullOrWhiteSpace(request.Note)
            ? null
            : (request.Note.Trim().Length > 500 ? request.Note.Trim()[..500] : request.Note.Trim());

        var report = new UserReport
        {
            Id = Guid.NewGuid(),
            ShowtimeId = id,
            ReportType = reportType,
            Note = note,
            ReporterIpHash = ipHash,
            CreatedAt = timeProvider.GetUtcNow()
        };

        db.UserReports.Add(report);
        await db.SaveChangesAsync(ct);

        return Created($"/api/v1/showtimes/{id}/report/{report.Id}", new
        {
            report.Id,
            report.ShowtimeId,
            reportType = report.ReportType.ToString(),
            report.CreatedAt
        });
    }
}
