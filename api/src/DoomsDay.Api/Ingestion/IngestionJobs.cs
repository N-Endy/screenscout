using DoomsDay.Api.Ingestion.Connectors;
using Hangfire;

namespace DoomsDay.Api.Ingestion;

public sealed class IngestionJobs(
    IngestionRunner runner,
    FilmhousePriceSyncJob filmhousePriceSyncJob)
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

    public static void RegisterRecurringJobs(IRecurringJobManager recurringJobs)
    {
        // Staggered every 20 minutes across the hour so a single container avoids load spikes
        recurringJobs.AddOrUpdate<IngestionJobs>(
            "ingest-genesis",
            j => j.RunGenesisAsync(CancellationToken.None),
            "0,20,40 * * * *");

        recurringJobs.AddOrUpdate<IngestionJobs>(
            "ingest-silverbird",
            j => j.RunSilverbirdAsync(CancellationToken.None),
            "5,25,45 * * * *");

        recurringJobs.AddOrUpdate<IngestionJobs>(
            "ingest-blue-pictures",
            j => j.RunBluePicturesAsync(CancellationToken.None),
            "10,30,50 * * * *");

        recurringJobs.AddOrUpdate<IngestionJobs>(
            "ingest-filmhouse-prices",
            j => j.RunFilmhousePricesAsync(CancellationToken.None),
            "15 */6 * * *");
    }
}
