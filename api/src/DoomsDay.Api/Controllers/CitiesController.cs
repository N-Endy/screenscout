using DoomsDay.Api.Data;
using DoomsDay.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DoomsDay.Api.Controllers;

[ApiController]
[Route("api/v1/cities")]
public sealed class CitiesController(
    AppDbContext db,
    IMemoryCache cache,
    CacheVersionTracker cacheVersion,
    TimeProvider timeProvider) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        Response.Headers.CacheControl = "public, max-age=300, stale-while-revalidate=600";
        var cacheKey = $"v{cacheVersion.Current}:cities:list";

        if (cache.TryGetValue(cacheKey, out object? cached) && cached is not null)
        {
            return Ok(cached);
        }

        var cities = await db.Cities
            .AsNoTracking()
            .Where(c => c.IsActive)
            .Select(c => new
            {
                c.Slug,
                c.Name,
                c.CountryCode,
                c.CurrencyCode,
                c.TimezoneId,
                cinemaCount = c.Cinemas.Count(cin => cin.IsActive)
            })
            .ToListAsync(ct);

        var ordered = cities
            .OrderBy(c => c.Slug switch
            {
                "lagos" => 0,
                "abuja" => 1,
                "port-harcourt" => 2,
                "ibadan" => 3,
                _ => 99
            })
            .ThenBy(c => c.Name)
            .ToList();

        var result = new { items = ordered };
        cache.Set(cacheKey, result, TimeSpan.FromMinutes(15));
        return Ok(result);
    }

    [HttpGet("{citySlug}/meta")]
    public async Task<IActionResult> GetMeta(string citySlug, CancellationToken ct)
    {
        var normalizedSlug = citySlug.Trim().ToLowerInvariant();
        Response.Headers.CacheControl = "public, max-age=300, stale-while-revalidate=600";
        var cacheKey = $"v{cacheVersion.Current}:city_meta:{normalizedSlug}";

        if (cache.TryGetValue(cacheKey, out object? cached) && cached is not null)
        {
            return Ok(cached);
        }

        var city = await db.Cities
            .AsNoTracking()
            .Where(c => c.Slug == normalizedSlug && c.IsActive)
            .Select(c => new
            {
                c.Id,
                c.Slug,
                c.Name,
                c.CountryCode,
                c.CurrencyCode,
                c.TimezoneId,
                areas = c.Areas
                    .OrderBy(a => a.Name)
                    .Select(a => new
                    {
                        a.Slug,
                        a.Name,
                        a.CenterLat,
                        a.CenterLng,
                        cinemaCount = a.Cinemas.Count(cin => cin.IsActive)
                    })
                    .ToList(),
                totalCinemas = c.Cinemas.Count(cin => cin.IsActive)
            })
            .FirstOrDefaultAsync(ct);

        if (city is null)
        {
            return NotFound(new { error = $"City '{citySlug}' not found." });
        }

        var cutoffUtc = timeProvider.GetUtcNow().AddMinutes(-15);
        var showtimeFormats = await db.Showtimes
            .AsNoTracking()
            .Where(s => s.IsActive && s.Cinema.IsActive && s.Cinema.CityId == city.Id && s.StartsAtUtc >= cutoffUtc)
            .Select(s => s.Format)
            .Distinct()
            .ToListAsync(ct);

        var tierFormats = await db.CinemaPriceTiers
            .AsNoTracking()
            .Where(t => t.Cinema.IsActive && t.Cinema.CityId == city.Id)
            .Select(t => t.Format)
            .Distinct()
            .ToListAsync(ct);

        var result = new
        {
            city.Slug,
            city.Name,
            city.CountryCode,
            city.CurrencyCode,
            city.TimezoneId,
            city.areas,
            city.totalCinemas,
            formats = ExperienceHelper.OrderFormats(showtimeFormats.Concat(tierFormats))
        };

        cache.Set(cacheKey, result, TimeSpan.FromMinutes(15));
        return Ok(result);
    }
}
