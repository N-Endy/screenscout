using System.Text;
using DoomsDay.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace DoomsDay.Api.Controllers;

[ApiController]
[Route("api/v1/analytics")]
[EnableRateLimiting("public-read")]
public sealed class AnalyticsController(
    AppDbContext db,
    TimeProvider timeProvider,
    IHostEnvironment env,
    IConfiguration configuration) : ControllerBase
{
    [HttpGet("outbound")]
    public async Task<IActionResult> GetOutboundSummary(
        [FromQuery] string? city = null,
        [FromQuery] int days = 30,
        CancellationToken ct = default)
    {
        Response.Headers.CacheControl = "public, max-age=120, stale-while-revalidate=300";

        var boundedDays = Math.Clamp(days, 1, 90);
        var sinceUtc = timeProvider.GetUtcNow().AddDays(-boundedDays);
        var cityFilter = city?.Trim().ToLowerInvariant();

        var query = db.OutboundClicks
            .AsNoTracking()
            .Where(c => c.CreatedAt >= sinceUtc);

        if (!string.IsNullOrWhiteSpace(cityFilter))
        {
            query = query.Where(c => c.Showtime.Cinema.City.Slug == cityFilter);
        }

        var rows = await query
            .Select(c => new
            {
                c.CreatedAt,
                chainName = c.Showtime.Cinema.ChainName,
                cinemaSlug = c.Showtime.Cinema.Slug,
                cinemaName = c.Showtime.Cinema.Name,
                citySlug = c.Showtime.Cinema.City.Slug,
                cityName = c.Showtime.Cinema.City.Name,
                format = c.Showtime.Format
            })
            .ToListAsync(ct);

        var byChain = rows
            .GroupBy(r => r.chainName)
            .Select(g => new { chainName = g.Key, clicks = g.Count() })
            .OrderByDescending(x => x.clicks)
            .ThenBy(x => x.chainName)
            .ToList();

        var byCity = rows
            .GroupBy(r => new { r.citySlug, r.cityName })
            .Select(g => new { g.Key.citySlug, g.Key.cityName, clicks = g.Count() })
            .OrderByDescending(x => x.clicks)
            .ThenBy(x => x.cityName)
            .ToList();

        var byFormat = rows
            .GroupBy(r => string.IsNullOrWhiteSpace(r.format) ? "2D" : r.format)
            .Select(g => new { format = g.Key, clicks = g.Count() })
            .OrderByDescending(x => x.clicks)
            .ThenBy(x => x.format)
            .ToList();

        var topCinemas = rows
            .GroupBy(r => new { r.cinemaSlug, r.cinemaName, r.chainName, r.cityName })
            .Select(g => new
            {
                g.Key.cinemaSlug,
                g.Key.cinemaName,
                g.Key.chainName,
                g.Key.cityName,
                clicks = g.Count()
            })
            .OrderByDescending(x => x.clicks)
            .ThenBy(x => x.cinemaName)
            .Take(10)
            .ToList();

        var daily = rows
            .GroupBy(r => r.CreatedAt.ToOffset(TimeSpan.FromHours(1)).ToString("yyyy-MM-dd"))
            .Select(g => new { date = g.Key, clicks = g.Count() })
            .OrderBy(x => x.date)
            .ToList();

        return Ok(new
        {
            days = boundedDays,
            city = string.IsNullOrWhiteSpace(cityFilter) ? null : cityFilter,
            totalClicks = rows.Count,
            byChain,
            byCity,
            byFormat,
            topCinemas,
            daily
        });
    }

    [HttpGet("outbound.csv")]
    public async Task<IActionResult> ExportOutboundCsv(
        [FromQuery] string? city = null,
        [FromQuery] int days = 30,
        CancellationToken ct = default)
    {
        if (!IsAuthorized())
        {
            return Unauthorized(new { error = "Admin authorization required." });
        }

        var boundedDays = Math.Clamp(days, 1, 90);
        var sinceUtc = timeProvider.GetUtcNow().AddDays(-boundedDays);
        var cityFilter = city?.Trim().ToLowerInvariant();

        var query = db.OutboundClicks
            .AsNoTracking()
            .Where(c => c.CreatedAt >= sinceUtc);

        if (!string.IsNullOrWhiteSpace(cityFilter))
        {
            query = query.Where(c => c.Showtime.Cinema.City.Slug == cityFilter);
        }

        var rows = await query
            .GroupBy(c => new
            {
                c.Showtime.Cinema.City.Slug,
                c.Showtime.Cinema.ChainName,
                CinemaSlug = c.Showtime.Cinema.Slug,
                c.Showtime.Cinema.Name,
                c.Showtime.Format
            })
            .Select(g => new
            {
                citySlug = g.Key.Slug,
                chainName = g.Key.ChainName,
                cinemaSlug = g.Key.CinemaSlug,
                cinemaName = g.Key.Name,
                format = g.Key.Format,
                clicks = g.Count()
            })
            .OrderByDescending(x => x.clicks)
            .ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine("city_slug,chain_name,cinema_slug,cinema_name,format,clicks");
        foreach (var r in rows)
        {
            sb.AppendLine($"{EscapeCsv(r.citySlug)},{EscapeCsv(r.chainName)},{EscapeCsv(r.cinemaSlug)},{EscapeCsv(r.cinemaName)},{EscapeCsv(r.format)},{r.clicks}");
        }

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv; charset=utf-8", $"screenscout-outbound-{boundedDays}d.csv");
    }

    private bool IsAuthorized()
    {
        if (env.IsDevelopment())
        {
            return true;
        }

        var configuredKey = configuration["Admin:ApiKey"];
        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            return false;
        }

        return Request.Headers.TryGetValue("X-Admin-Key", out var header) &&
               string.Equals(header.ToString(), configuredKey, StringComparison.Ordinal);
    }

    private static string EscapeCsv(string value)
    {
        var sanitized = value.Replace("\"", "\"\"");
        return sanitized.Contains(',') || sanitized.Contains('"') || sanitized.Contains('\n')
            ? $"\"{sanitized}\""
            : sanitized;
    }
}
