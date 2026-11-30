using DoomsDay.Api.Ingestion.Connectors;
using Hangfire;

namespace DoomsDay.Api.Ingestion;

public sealed class IngestionJobs(
    IngestionRunner runner,
    FilmhousePriceSyncJob filmhousePriceSyncJob,
    DatabaseRetentionPruner retentionPruner)
{
    [AutomaticRetry(Attempts = 0)]
    public Task RunGenesisAsync(CancellationToken ct = default) =>
        runner.RunConnectorAsync("genesis", ct: ct);

    [AutomaticRetry(Attempts = 0)]
    public Task RunSilverbirdAsync(CancellationToken ct = default) =>
        runner.RunConnectorAsync("silverbird", ct: ct);

    [AutomaticRetry(Attempts = 0)]
    public Task RunBluePicturesAsync(CancellationToken ct = default) =>
        runner.RunConnectorAsync("blue_pictures", ct: ct);

    [AutomaticRetry(Attempts = 0)]
    public Task RunFilmhousePricesAsync(CancellationToken ct = default) =>
        filmhousePriceSyncJob.SyncAsync(ct);

    [AutomaticRetry(Attempts = 0)]
    public Task RunRetentionPruneAsync(CancellationToken ct = default) =>
        retentionPruner.PruneAsync(30, ct);

    public static void RegisterRecurringJobs(IRecurringJobManager recurringJobs)
    {
        var lagosTz = ResolveLagosTimeZone();
        var watOptions = new RecurringJobOptions { TimeZone = lagosTz };

        // Hourly staggered runs during Lagos daytime/evening (08:00-23:59 WAT) + one overnight refresh (03:00 WAT)
        // to stay well within freshness budgets while avoiding aggressive cloud-IP polling cadence.
        recurringJobs.AddOrUpdate<IngestionJobs>(
            "ingest-genesis",
            j => j.RunGenesisAsync(CancellationToken.None),
            "0 3,8-23 * * *",
            watOptions);

        recurringJobs.AddOrUpdate<IngestionJobs>(
            "ingest-silverbird",
            j => j.RunSilverbirdAsync(CancellationToken.None),
            "15 3,8-23 * * *",
            watOptions);

        recurringJobs.AddOrUpdate<IngestionJobs>(
            "ingest-blue-pictures",
            j => j.RunBluePicturesAsync(CancellationToken.None),
            "30 3,8-23 * * *",
            watOptions);

        recurringJobs.RemoveIfExists("ingest-filmhouse-prices");

        recurringJobs.AddOrUpdate<IngestionJobs>(
            "maintenance-prune-30d",
            j => j.RunRetentionPruneAsync(CancellationToken.None),
            "0 4 * * 0",
            watOptions);
    }

    private static TimeZoneInfo ResolveLagosTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Africa/Lagos");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
