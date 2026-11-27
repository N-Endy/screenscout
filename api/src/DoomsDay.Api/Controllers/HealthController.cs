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
        var connectorHealth = new List<ConnectorHealthItem>();

        try
        {
            dbHealthy = !db.Database.IsRelational() || await db.Database.CanConnectAsync(ct);

            if (dbHealthy)
            {
                activeCinemas = await db.Cinemas.CountAsync(c => c.IsActive, ct);

                var connectorKeys = await db.ScrapeRuns
                    .AsNoTracking()
                    .Select(r => r.ConnectorKey)
                    .Distinct()
                    .OrderBy(k => k)
                    .ToListAsync(ct);

                foreach (var key in connectorKeys)
                {
                    var latest = await db.ScrapeRuns
                        .AsNoTracking()
                        .Where(r => r.ConnectorKey == key)
                        .OrderByDescending(r => r.StartedAt)
                        .FirstOrDefaultAsync(ct);

                    if (latest is null)
                    {
                        continue;
                    }

                    var lastSuccessRun = await db.ScrapeRuns
                        .AsNoTracking()
                        .Where(r => r.ConnectorKey == key && r.Status == ScrapeStatus.Succeeded)
                        .OrderByDescending(r => r.FinishedAt ?? r.StartedAt)
                        .FirstOrDefaultAsync(ct);

                    var lastSuccess = lastSuccessRun?.FinishedAt ?? lastSuccessRun?.StartedAt;
                    var isStale = lastSuccess is null || nowUtc - lastSuccess.Value > TimeSpan.FromHours(2);
                    var isBlocked = latest.Status == ScrapeStatus.Blocked;

                    connectorHealth.Add(new ConnectorHealthItem(
                        key,
                        latest.Status.ToString(),
                        latest.StartedAt,
                        lastSuccess,
                        isStale,
                        isBlocked));
                }

                lastScrapeAt = connectorHealth.Count > 0
                    ? connectorHealth.Max(c => c.latestRunAt)
                    : null;
            }
        }
        catch (Exception ex)
        {
            dbHealthy = false;
            dbError = ex.Message;
        }

        var hasStaleConnectors = connectorHealth.Any(c => c.isStale);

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

    private sealed record ConnectorHealthItem(
        string connectorKey,
        string latestStatus,
        DateTimeOffset latestRunAt,
        DateTimeOffset? lastSuccessAt,
        bool isStale,
        bool isBlocked);
}
