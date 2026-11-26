using DoomsDay.Api.Data;
using DoomsDay.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoomsDay.Api.Controllers;

[ApiController]
[Route("api/v1/health")]
public sealed class HealthController(AppDbContext db, TimeProvider timeProvider) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        var nowUtc = timeProvider.GetUtcNow();
        var dbHealthy = false;
        string? dbError = null;
        int activeCinemas = 0;
        DateTimeOffset? lastScrapeAt = null;
        var connectorHealth = new List<object>();

        try
        {
            dbHealthy = !db.Database.IsRelational() || await db.Database.CanConnectAsync(ct);

            if (dbHealthy)
            {
                activeCinemas = await db.Cinemas.CountAsync(c => c.IsActive, ct);

                var recentRuns = await db.ScrapeRuns
                    .AsNoTracking()
                    .OrderByDescending(r => r.StartedAt)
                    .Take(50)
                    .ToListAsync(ct);

                lastScrapeAt = recentRuns.FirstOrDefault()?.StartedAt;

                connectorHealth = recentRuns
                    .GroupBy(r => r.ConnectorKey)
                    .Select(g =>
                    {
                        var latest = g.First();
                        var lastSuccess = g.FirstOrDefault(r => r.Status == ScrapeStatus.Succeeded)?.FinishedAt;
                        var isStale = lastSuccess is null || nowUtc - lastSuccess.Value > TimeSpan.FromHours(2);
                        return (object)new
                        {
                            connectorKey = g.Key,
                            latestStatus = latest.Status.ToString(),
                            latestRunAt = latest.StartedAt,
                            lastSuccessAt = lastSuccess,
                            isStale
                        };
                    })
                    .ToList();
            }
        }
        catch (Exception ex)
        {
            dbHealthy = false;
            dbError = ex.Message;
        }

        var hasStaleConnectors = connectorHealth.Count > 0 &&
            connectorHealth.Cast<dynamic>().Any(c => (bool)c.isStale);

        var payload = new
        {
            status = !dbHealthy ? "unhealthy" : hasStaleConnectors ? "degraded_ingestion" : "ok",
            service = "screenscout-api",
            database = dbHealthy ? "connected" : "unreachable",
            activeCinemas,
            lastScrapeAt,
            connectors = connectorHealth,
            timestampUtc = nowUtc,
            error = dbError
        };

        return dbHealthy ? Ok(payload) : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
    }
}
