using DoomsDay.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace DoomsDay.Api.Ingestion;

/// <summary>
/// Prunes expired historical logs and snapshots older than the retention window
/// so PostgreSQL volume disk and shared_buffers stay bounded on a solo-dev budget.
/// </summary>
public sealed class DatabaseRetentionPruner(
    AppDbContext db,
    TimeProvider timeProvider,
    ILogger<DatabaseRetentionPruner> logger)
{
    public async Task<(int ScrapeRunsDeleted, int SnapshotsDeleted, int ShowtimesDeleted)> PruneAsync(
        int retentionDays = 30,
        CancellationToken ct = default)
    {
        var cutoff = timeProvider.GetUtcNow().AddDays(-Math.Max(7, retentionDays));

        int runsDeleted;
        int snapshotsDeleted;
        int showtimesDeleted;

        if (db.Database.IsRelational())
        {
            runsDeleted = await db.ScrapeRuns
                .Where(r => r.StartedAt < cutoff)
                .ExecuteDeleteAsync(ct);

            snapshotsDeleted = await db.PriceSnapshots
                .Where(p => p.CapturedAt < cutoff)
                .ExecuteDeleteAsync(ct);

            showtimesDeleted = await db.Showtimes
                .Where(s => !s.IsActive &&
                            s.StartsAtUtc < cutoff &&
                            !db.OutboundClicks.Any(c => c.ShowtimeId == s.Id))
                .ExecuteDeleteAsync(ct);
        }
        else
        {
            var oldRuns = await db.ScrapeRuns.Where(r => r.StartedAt < cutoff).ToListAsync(ct);
            runsDeleted = oldRuns.Count;
            db.ScrapeRuns.RemoveRange(oldRuns);

            var oldSnapshots = await db.PriceSnapshots.Where(p => p.CapturedAt < cutoff).ToListAsync(ct);
            snapshotsDeleted = oldSnapshots.Count;
            db.PriceSnapshots.RemoveRange(oldSnapshots);

            var clickedIds = await db.OutboundClicks.Select(c => c.ShowtimeId).ToListAsync(ct);
            var oldShowtimes = await db.Showtimes
                .Where(s => !s.IsActive && s.StartsAtUtc < cutoff && !clickedIds.Contains(s.Id))
                .ToListAsync(ct);
            showtimesDeleted = oldShowtimes.Count;
            db.Showtimes.RemoveRange(oldShowtimes);

            await db.SaveChangesAsync(ct);
        }

        logger.LogInformation(
            "Retention prune (>{Days}d) removed {Runs} scrape runs, {Snapshots} price snapshots, {Showtimes} inactive past showtimes.",
            retentionDays, runsDeleted, snapshotsDeleted, showtimesDeleted);

        return (runsDeleted, snapshotsDeleted, showtimesDeleted);
    }
}
