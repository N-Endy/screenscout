using DoomsDay.Api.Data;
using DoomsDay.Api.Domain;
using DoomsDay.Api.Ingestion;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace DoomsDay.Api.Tests;

public sealed class IngestionRunnerTests
{
    private sealed class MutableTimeProvider(DateTimeOffset initial) : TimeProvider
    {
        public DateTimeOffset Current { get; set; } = initial;
        public override DateTimeOffset GetUtcNow() => Current;
    }

    private sealed class StubConnector(string key, Func<CinemaTarget, IReadOnlyList<ScrapedShowtime>> handler) : ICinemaConnector
    {
        public string ConnectorKey => key;
        public Task<IReadOnlyList<ScrapedShowtime>> FetchShowtimesAsync(CinemaTarget target, CancellationToken ct = default) =>
            Task.FromResult(handler(target));
    }

    private static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"ingest-test-{Guid.NewGuid()}")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task RunConnector_TracksSnapshots_AndDeactivatesAfterTwoConsecutiveMisses()
    {
        await using var db = CreateDb();
        await LagosSeedData.SeedAsync(db);

        var t0 = new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero);
        var clock = new MutableTimeProvider(t0);

        var show1Time = new DateTimeOffset(2026, 11, 26, 15, 0, 0, TimeSpan.Zero);
        var show2Time = new DateTimeOffset(2026, 11, 26, 18, 0, 0, TimeSpan.Zero);

        var currentItems = new List<ScrapedShowtime>
        {
            new("FIVE FIGURINES", null, null, show1Time, "2D", null, 500000, PriceKind.BaseTicket, AvailabilityStatus.Available, "https://genesiscinemas.com/book/1", "https://genesiscinemas.com", "1"),
            new("GHOST SOLDIER (VIP)", null, null, show2Time, "", null, 800000, PriceKind.BaseTicket, AvailabilityStatus.Available, "https://genesiscinemas.com/book/2", "https://genesiscinemas.com", "2")
        };

        var connector = new StubConnector("genesis", _ => currentItems);
        var runner = new IngestionRunner(db, [connector], clock, NullLogger<IngestionRunner>.Instance);

        // Run 1: inserts 2 showtimes & 2 snapshots
        var run1 = await runner.RunConnectorAsync("genesis", "genesis-maryland");
        Assert.Single(run1);
        Assert.Equal(ScrapeStatus.Succeeded, run1[0].Status);
        Assert.Equal(2, run1[0].ItemsFound);
        Assert.Equal(2, run1[0].ItemsUpdated);
        Assert.Equal(2, await db.PriceSnapshots.CountAsync());

        // Run 2 (unchanged): 0 updates, still 2 snapshots
        clock.Current = t0.AddMinutes(20);
        var run2 = await runner.RunConnectorAsync("genesis", "genesis-maryland");
        Assert.Equal(0, run2[0].ItemsUpdated);
        Assert.Equal(2, await db.PriceSnapshots.CountAsync());

        // Run 3 (show1 price drops, show2 missing once): show1 updated + 1 snapshot, show2 still active!
        clock.Current = t0.AddMinutes(40);
        currentItems =
        [
            new("FIVE FIGURINES", null, null, show1Time, "2D", null, 450000, PriceKind.BaseTicket, AvailabilityStatus.Available, "https://genesiscinemas.com/book/1", "https://genesiscinemas.com", "1")
        ];
        var run3 = await runner.RunConnectorAsync("genesis", "genesis-maryland");
        Assert.Equal(1, run3[0].ItemsUpdated);
        Assert.Equal(0, run3[0].ItemsDeactivated);
        Assert.Equal(3, await db.PriceSnapshots.CountAsync());
        Assert.True((await db.Showtimes.SingleAsync(s => s.ExternalShowtimeId == "2")).IsActive);

        // Run 4 (show2 missing a 2nd consecutive time): show2 deactivated!
        clock.Current = t0.AddMinutes(60);
        var run4 = await runner.RunConnectorAsync("genesis", "genesis-maryland");
        Assert.Equal(1, run4[0].ItemsDeactivated);
        Assert.False((await db.Showtimes.SingleAsync(s => s.ExternalShowtimeId == "2")).IsActive);
        Assert.True((await db.Showtimes.SingleAsync(s => s.ExternalShowtimeId == "1")).IsActive);
    }

    [Fact]
    public async Task RunConnector_BlockedScrape_RecordsBlockedAndPreservesExistingShowtimes()
    {
        await using var db = CreateDb();
        await LagosSeedData.SeedAsync(db);

        var t0 = new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero);
        var clock = new MutableTimeProvider(t0);
        var shouldBlock = false;

        var connector = new StubConnector("genesis", _ =>
        {
            if (shouldBlock)
            {
                throw new ScrapeBlockedException("Cloudflare gate");
            }
            return
            [
                new ScrapedShowtime("FIVE FIGURINES", null, null, t0.AddHours(5), "2D", null, null, PriceKind.Unknown, AvailabilityStatus.Available, "https://genesiscinemas.com/book/1", "https://genesiscinemas.com", "1")
            ];
        });

        var runner = new IngestionRunner(db, [connector], clock, NullLogger<IngestionRunner>.Instance);
        await runner.RunConnectorAsync("genesis", "genesis-maryland");

        shouldBlock = true;
        clock.Current = t0.AddMinutes(20);
        var blockedRun = await runner.RunConnectorAsync("genesis", "genesis-maryland");

        Assert.Equal(ScrapeStatus.Blocked, blockedRun[0].Status);
        Assert.True((await db.Showtimes.SingleAsync(s => s.ExternalShowtimeId == "1")).IsActive);
    }
}
