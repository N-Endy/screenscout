using DoomsDay.Api.Data;
using DoomsDay.Api.Domain;
using DoomsDay.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DoomsDay.Api.Controllers;

[ApiController]
[Route("api/v1/movies")]
[EnableRateLimiting("public-read")]
public sealed class MoviesController(
    AppDbContext db,
    IMemoryCache cache,
    CacheVersionTracker cacheVersion,
    TimeProvider timeProvider) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string city = "lagos",
        [FromQuery] string? q = null,
        [FromQuery] string? area = null,
        [FromQuery] string? date = null,
        [FromQuery] string? format = null,
        [FromQuery] bool? featured = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        Response.Headers.CacheControl = "public, max-age=60, stale-while-revalidate=120";
        var citySlug = city.Trim().ToLowerInvariant();
        var boundedPage = Math.Max(1, page);
        var boundedPageSize = Math.Clamp(pageSize, 1, 50);
        var searchQ = q?.Trim().ToLowerInvariant();
        var areaSlug = area?.Trim().ToLowerInvariant();
        var formatFilter = format?.Trim();

        DateOnly? filterDate = null;
        if (!string.IsNullOrWhiteSpace(date))
        {
            if (!DateOnly.TryParseExact(date.Trim(), "yyyy-MM-dd", out var parsedDate))
            {
                return BadRequest(new { error = "Invalid date format. Use YYYY-MM-DD." });
            }
            filterDate = parsedDate;
        }

        var cacheKey = $"v{cacheVersion.Current}:movies:{citySlug}:{searchQ}:{areaSlug}:{filterDate}:{formatFilter?.ToLowerInvariant()}:{featured}:{boundedPage}:{boundedPageSize}";
        if (cache.TryGetValue(cacheKey, out object? cached) && cached is not null)
        {
            return Ok(cached);
        }

        var cityEntity = await db.Cities
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Slug == citySlug && c.IsActive, ct);

        if (cityEntity is null)
        {
            return NotFound(new { error = $"City '{city}' not found." });
        }

        var tz = TimeZoneInfo.FindSystemTimeZoneById(cityEntity.TimezoneId);
        var nowUtc = timeProvider.GetUtcNow();
        var cutoffUtc = nowUtc.AddMinutes(-15);

        var showtimesQuery = db.Showtimes
            .AsNoTracking()
            .Include(s => s.Cinema).ThenInclude(c => c.Area)
            .Include(s => s.Movie)
            .Where(s => s.IsActive && s.Cinema.IsActive && s.Cinema.CityId == cityEntity.Id && s.StartsAtUtc >= cutoffUtc);

        if (!string.IsNullOrWhiteSpace(areaSlug))
        {
            showtimesQuery = showtimesQuery.Where(s => s.Cinema.Area.Slug == areaSlug);
        }

        var showtimes = await showtimesQuery.ToListAsync(ct);

        if (filterDate is DateOnly targetDate)
        {
            showtimes = showtimes
                .Where(s => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(s.StartsAtUtc, tz).DateTime) == targetDate)
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(formatFilter))
        {
            showtimes = showtimes
                .Where(s => ExperienceHelper.MatchesFormat(s.Format, s.SeatTier, formatFilter))
                .ToList();
        }

        var showtimesByMovie = showtimes
            .GroupBy(s => s.MovieId)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Include movies with matching showtimes, or featured/upcoming/search matches when no date/area/format filter restricts them
        var allMovies = await db.Movies
            .AsNoTracking()
            .ToListAsync(ct);

        var allowZeroShowtimeMovies = filterDate is null &&
            string.IsNullOrWhiteSpace(areaSlug) &&
            string.IsNullOrWhiteSpace(formatFilter);

        var projected = new List<MovieListItemDto>();
        foreach (var movie in allMovies)
        {
            if (featured is true && !movie.IsFeatured)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(searchQ) &&
                !movie.Title.Contains(searchQ, StringComparison.OrdinalIgnoreCase) &&
                !movie.NormalizedTitle.Contains(searchQ, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            showtimesByMovie.TryGetValue(movie.Id, out var movieShowtimes);
            movieShowtimes ??= [];

            if (movieShowtimes.Count == 0 && !allowZeroShowtimeMovies)
            {
                continue;
            }

            if (movieShowtimes.Count == 0 && !movie.IsFeatured && string.IsNullOrWhiteSpace(searchQ))
            {
                continue;
            }

            var nonExpired = movieShowtimes
                .Where(s => FreshnessHelper.Evaluate(s.LastVerifiedAt, nowUtc, s.SourceKey, s.SourceUrl).StalenessLevel != FreshnessHelper.Expired)
                .ToList();

            var lowestPrice = nonExpired
                .Where(s => s.AvailabilityStatus != AvailabilityStatus.SoldOut && s.PriceKobo is not null)
                .Min(s => s.PriceKobo);

            var availableCinemaCount = nonExpired
                .Where(s => s.AvailabilityStatus != AvailabilityStatus.SoldOut)
                .Select(s => s.CinemaId)
                .Distinct()
                .Count();

            var earliest = movieShowtimes
                .OrderBy(s => s.StartsAtUtc)
                .Select(s => (DateTimeOffset?)s.StartsAtUtc)
                .FirstOrDefault();

            var formats = movieShowtimes
                .Select(s => s.Format)
                .Where(f => !string.IsNullOrWhiteSpace(f))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(f => f)
                .ToArray();

            var lastVerified = movieShowtimes.Count > 0
                ? movieShowtimes.Max(s => s.LastVerifiedAt)
                : (DateTimeOffset?)null;

            projected.Add(new MovieListItemDto(
                movie.Id,
                movie.Slug,
                movie.Title,
                movie.PosterUrl,
                movie.RuntimeMinutes,
                movie.Rating,
                movie.ReleaseDate,
                movie.IsFeatured,
                movieShowtimes.Count,
                availableCinemaCount,
                lowestPrice,
                earliest,
                formats,
                lastVerified));
        }

        var ordered = projected
            .OrderByDescending(m => m.IsFeatured)
            .ThenByDescending(m => m.AvailableCinemaCount > 0)
            .ThenBy(m => m.LowestPriceKobo ?? int.MaxValue)
            .ThenBy(m => m.Title)
            .ToList();

        var totalCount = ordered.Count;
        var items = ordered
            .Skip((boundedPage - 1) * boundedPageSize)
            .Take(boundedPageSize)
            .ToList();

        var response = new
        {
            city = cityEntity.Slug,
            currencyCode = cityEntity.CurrencyCode,
            timezoneId = cityEntity.TimezoneId,
            items,
            page = boundedPage,
            pageSize = boundedPageSize,
            totalCount,
            hasMore = boundedPage * boundedPageSize < totalCount
        };

        cache.Set(cacheKey, response, TimeSpan.FromMinutes(2));
        return Ok(response);
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> GetBySlug(
        string slug,
        [FromQuery] string city = "lagos",
        [FromQuery] string? date = null,
        [FromQuery] string? area = null,
        [FromQuery] double? lat = null,
        [FromQuery] double? lng = null,
        [FromQuery] string? format = null,
        [FromQuery] bool hideSoldOut = false,
        [FromQuery] string sort = "price",
        CancellationToken ct = default)
    {
        Response.Headers.CacheControl = "public, max-age=60, stale-while-revalidate=120";
        var citySlug = city.Trim().ToLowerInvariant();
        var movieSlug = slug.Trim().ToLowerInvariant();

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

        var movie = await db.Movies
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Slug == movieSlug, ct);

        if (movie is null)
        {
            return NotFound(new { error = $"Movie '{slug}' not found." });
        }

        var baseCacheKey = $"v{cacheVersion.Current}:movie_detail:{citySlug}:{movie.Id:N}";
        if (!cache.TryGetValue(baseCacheKey, out List<Showtime>? rawShowtimes) || rawShowtimes is null)
        {
            var cutoffUtc = timeProvider.GetUtcNow().AddMinutes(-15);
            rawShowtimes = await db.Showtimes
                .AsNoTracking()
                .Include(s => s.Cinema).ThenInclude(c => c.Area)
                .Where(s => s.MovieId == movie.Id &&
                            s.IsActive &&
                            s.Cinema.IsActive &&
                            s.Cinema.CityId == cityEntity.Id &&
                            s.StartsAtUtc >= cutoffUtc)
                .OrderBy(s => s.StartsAtUtc)
                .ToListAsync(ct);

            cache.Set(baseCacheKey, rawShowtimes, TimeSpan.FromSeconds(60));
        }

        var tz = TimeZoneInfo.FindSystemTimeZoneById(cityEntity.TimezoneId);
        var nowUtc = timeProvider.GetUtcNow();

        var availableDates = rawShowtimes
            .Select(s => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(s.StartsAtUtc, tz).DateTime))
            .Distinct()
            .OrderBy(d => d)
            .Select(d => d.ToString("yyyy-MM-dd"))
            .ToList();

        var filtered = rawShowtimes.AsEnumerable();

        if (filterDate is DateOnly targetDate)
        {
            filtered = filtered.Where(s =>
                DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(s.StartsAtUtc, tz).DateTime) == targetDate);
        }

        if (!string.IsNullOrWhiteSpace(area))
        {
            var areaSlug = area.Trim().ToLowerInvariant();
            filtered = filtered.Where(s => s.Cinema.Area.Slug == areaSlug);
        }

        var preFormatList = filtered.ToList();

        var tierBreakdown = ExperienceHelper.BuildTierBreakdown(
            preFormatList
                .Select(s =>
                {
                    var freshness = FreshnessHelper.Evaluate(s.LastVerifiedAt, nowUtc, s.SourceKey, s.SourceUrl);
                    var effectiveAvailability = FreshnessHelper.EffectiveAvailability(s.AvailabilityStatus, freshness.StalenessLevel);
                    return (s.Format, s.SeatTier, effectiveAvailability.ToString(), s.PriceKobo);
                })
                .Where(x => !hideSoldOut || x.Item3 != nameof(AvailabilityStatus.SoldOut)));

        var afterFormat = preFormatList.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(format))
        {
            var fmt = format.Trim();
            afterFormat = afterFormat.Where(s => ExperienceHelper.MatchesFormat(s.Format, s.SeatTier, fmt));
        }

        var mapped = afterFormat.Select(s =>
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
                cinema = new
                {
                    s.Cinema.Id,
                    s.Cinema.Slug,
                    s.Cinema.Name,
                    s.Cinema.ChainName,
                    s.Cinema.Address,
                    s.Cinema.Latitude,
                    s.Cinema.Longitude,
                    s.Cinema.PromoNotes,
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
            mapped = mapped.Where(x => x.availabilityStatus != nameof(AvailabilityStatus.SoldOut));
        }

        var normalizedSort = sort.Trim().ToLowerInvariant();
        var sorted = normalizedSort switch
        {
            "distance" when lat is not null && lng is not null => mapped
                .OrderBy(x => x.distanceKm ?? double.MaxValue)
                .ThenBy(x => x.StartsAtUtc)
                .ToList(),
            "time" => mapped
                .OrderBy(x => x.StartsAtUtc)
                .ThenBy(x => x.PriceKobo ?? int.MaxValue)
                .ToList(),
            _ => mapped
                .OrderBy(x => x.freshness.StalenessLevel == FreshnessHelper.Expired ? 1 : 0)
                .ThenBy(x => x.PriceKobo is null ? 1 : 0)
                .ThenBy(x => x.PriceKobo ?? int.MaxValue)
                .ThenBy(x => x.distanceKm ?? double.MaxValue)
                .ThenBy(x => x.StartsAtUtc)
                .ToList()
        };

        var summaryCinemaIds = sorted.Select(x => x.cinema.Id).Distinct().ToList();
        var cinemaPriceTiers = summaryCinemaIds.Count == 0
            ? new Dictionary<Guid, List<CinemaPriceTierDto>>()
            : (await db.CinemaPriceTiers
                    .AsNoTracking()
                    .Where(t => summaryCinemaIds.Contains(t.CinemaId))
                    .OrderBy(t => t.PriceKobo)
                    .ToListAsync(ct))
                .GroupBy(t => t.CinemaId)
                .ToDictionary(g => g.Key, g => g.Select(ExperienceHelper.ToDto).ToList());

        var cinemasSummary = sorted
            .GroupBy(x => x.cinema.Id)
            .Select(g =>
            {
                var first = g.First();
                var cheapest = g
                    .Where(x => x.availabilityStatus != nameof(AvailabilityStatus.SoldOut) && x.PriceKobo is not null)
                    .Min(x => x.PriceKobo);
                return new
                {
                    first.cinema.Id,
                    first.cinema.Slug,
                    first.cinema.Name,
                    first.cinema.ChainName,
                    first.cinema.Address,
                    first.cinema.Latitude,
                    first.cinema.Longitude,
                    first.cinema.area,
                    first.distanceKm,
                    lowestPriceKobo = cheapest,
                    showtimeCount = g.Count(),
                    hasAvailable = g.Any(x => x.availabilityStatus == nameof(AvailabilityStatus.Available) || x.availabilityStatus == nameof(AvailabilityStatus.Limited)),
                    priceTiers = cinemaPriceTiers.GetValueOrDefault(first.cinema.Id, [])
                };
            })
            .ToList();

        return Ok(new
        {
            city = new
            {
                cityEntity.Slug,
                cityEntity.Name,
                cityEntity.CurrencyCode,
                cityEntity.TimezoneId
            },
            movie = new
            {
                movie.Id,
                movie.Slug,
                movie.Title,
                movie.PosterUrl,
                movie.RuntimeMinutes,
                movie.Rating,
                movie.ReleaseDate,
                movie.IsFeatured
            },
            availableDates,
            tierBreakdown,
            showtimes = sorted,
            cinemasSummary
        });
    }

    [HttpGet("{slug}/price-history")]
    public async Task<IActionResult> GetPriceHistory(
        string slug,
        [FromQuery] string? city = null,
        CancellationToken ct = default)
    {
        var movieSlug = slug.Trim().ToLowerInvariant();
        var movie = await db.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Slug == movieSlug, ct);
        if (movie is null)
        {
            return NotFound(new { error = $"Movie '{slug}' not found." });
        }

        var query = db.PriceSnapshots
            .AsNoTracking()
            .Where(p => p.Showtime.MovieId == movie.Id && p.PriceKobo != null);

        var cityFilter = city?.Trim().ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(cityFilter))
        {
            query = query.Where(p => p.Showtime.Cinema.City.Slug == cityFilter);
        }

        var snapshots = await query
            .OrderByDescending(p => p.CapturedAt)
            .Take(100)
            .Select(p => new
            {
                p.ShowtimeId,
                cinemaName = p.Showtime.Cinema.Name,
                cinemaSlug = p.Showtime.Cinema.Slug,
                citySlug = p.Showtime.Cinema.City.Slug,
                p.Showtime.Format,
                seatTier = ExperienceHelper.NormalizeSeatTier(p.Showtime.Format, p.Showtime.SeatTier),
                p.Showtime.StartsAtUtc,
                p.PriceKobo,
                priceKind = p.PriceKind.ToString(),
                availabilityStatus = p.AvailabilityStatus.ToString(),
                p.CapturedAt
            })
            .ToListAsync(ct);

        var summary = snapshots.Count > 0
            ? new
            {
                snapshotCount = snapshots.Count,
                minPriceKobo = snapshots.Min(s => s.PriceKobo),
                maxPriceKobo = snapshots.Max(s => s.PriceKobo),
                latestCapturedAt = (DateTimeOffset?)snapshots.Max(s => s.CapturedAt)
            }
            : new
            {
                snapshotCount = 0,
                minPriceKobo = (int?)null,
                maxPriceKobo = (int?)null,
                latestCapturedAt = (DateTimeOffset?)null
            };

        return Ok(new { movieSlug = movie.Slug, movieTitle = movie.Title, city = cityFilter, summary, snapshots });
    }

    private sealed record MovieListItemDto(
        Guid Id,
        string Slug,
        string Title,
        string? PosterUrl,
        int? RuntimeMinutes,
        string? Rating,
        DateOnly? ReleaseDate,
        bool IsFeatured,
        int ActiveShowtimeCount,
        int AvailableCinemaCount,
        int? LowestPriceKobo,
        DateTimeOffset? EarliestStartsAtUtc,
        string[] Formats,
        DateTimeOffset? LastVerifiedAt);
}
