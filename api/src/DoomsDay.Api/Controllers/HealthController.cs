using DoomsDay.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoomsDay.Api.Controllers;

[ApiController]
[Route("api/v1/health")]
public sealed class HealthController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var dbHealthy = false;
        string? dbError = null;
        int activeCinemas = 0;
        DateTimeOffset? lastScrapeAt = null;

        try
        {
            if (db.Database.IsRelational())
            {
                dbHealthy = await db.Database.CanConnectAsync(ct);
            }
            else
            {
                dbHealthy = true;
            }

            if (dbHealthy)
            {
                activeCinemas = await db.Cinemas.CountAsync(c => c.IsActive, ct);
                lastScrapeAt = await db.ScrapeRuns
                    .OrderByDescending(r => r.StartedAt)
                    .Select(r => (DateTimeOffset?)r.StartedAt)
                    .FirstOrDefaultAsync(ct);
            }
        }
        catch (Exception ex)
        {
            dbHealthy = false;
            dbError = ex.Message;
        }

        var payload = new
        {
            status = dbHealthy ? "ok" : "degraded",
            service = "doomsday-api",
            database = dbHealthy ? "connected" : "unreachable",
            activeCinemas,
            lastScrapeAt,
            timestampUtc = DateTimeOffset.UtcNow,
            error = dbError
        };

        return dbHealthy ? Ok(payload) : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
    }
}
