using DoomsDay.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DoomsDay.Api.Controllers;

[ApiController]
[Route("api/v1/cities")]
public sealed class CitiesController(AppDbContext db, IMemoryCache cache) : ControllerBase
{
    [HttpGet("{citySlug}/meta")]
    public async Task<IActionResult> GetMeta(string citySlug, CancellationToken ct)
    {
        var normalizedSlug = citySlug.Trim().ToLowerInvariant();
        Response.Headers.CacheControl = "public, max-age=300, stale-while-revalidate=600";
        var cacheKey = $"city_meta:{normalizedSlug}";

        if (cache.TryGetValue(cacheKey, out object? cached) && cached is not null)
        {
            return Ok(cached);
        }

        var city = await db.Cities
            .AsNoTracking()
            .Where(c => c.Slug == normalizedSlug && c.IsActive)
            .Select(c => new
            {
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

        cache.Set(cacheKey, city, TimeSpan.FromMinutes(15));
        return Ok(city);
    }
}
