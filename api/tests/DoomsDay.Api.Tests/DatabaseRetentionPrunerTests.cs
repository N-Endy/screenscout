using DoomsDay.Api.Data;
using DoomsDay.Api.Domain;
using DoomsDay.Api.Ingestion;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace DoomsDay.Api.Tests;

public sealed class DatabaseRetentionPrunerTests
{
    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    [Fact]
    public async Task PruneAsync_DeletesExpiredRunsSnapshotsAndUnclickedInactiveShowtimesOnly()
    {
        var now = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
        var timeProvider = new FixedTimeProvider(now);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"prune_test_{Guid.NewGuid():N}")
            .Options;

        await using var db = new AppDbContext(options);

        var city = new City
        {
            Id = Guid.NewGuid(),
            Slug = "lagos",
            Name = "Lagos",
            CountryCode = "NG",
            CurrencyCode = "NGN",
            TimezoneId = "Africa/Lagos"
        };
        var area = new Area
        {
            Id = Guid.NewGuid(),
            CityId = city.Id,
            Slug = "vi-ikoyi",
            Name = "VI & Ikoyi",
            CenterLat = 6.428,
            CenterLng = 3.421
        };
        var cinema = new Cinema
        {
            Id = Guid.NewGuid(),
            CityId = city.Id,
            AreaId = area.Id,
            Slug = "test-cinema",
            Name = "Test Cinema",
            ChainName = "Test",
            Address = "Lagos",
            ConnectorKey = "genesis",
            BookingBaseUrl = "https://genesiscinemas.com"
        };
        var movie = new Movie
        {
            Id = Guid.NewGuid(),
            Slug = "test-movie",
            Title = "Test Movie",
            NormalizedTitle = "test movie",
            CreatedAt = now.AddDays(-60)
        };

        var oldUnclickedShow = new Showtime
        {
            Id = Guid.NewGuid(),
            CinemaId = cinema.Id,
            MovieId = movie.Id,
            StartsAtUtc = now.AddDays(-45),
            Format = "2D",
            BookingUrl = "https://genesiscinemas.com/book/1",
            SourceKey = "genesis",
            SourceUrl = "https://genesiscinemas.com",
            PayloadHash = "old1",
            FirstSeenAt = now.AddDays(-46),
            LastVerifiedAt = now.AddDays(-45),
            IsActive = false
        };

        var oldClickedShow = new Showtime
        {
            Id = Guid.NewGuid(),
            CinemaId = cinema.Id,
            MovieId = movie.Id,
            StartsAtUtc = now.AddDays(-45),
            Format = "2D",
            BookingUrl = "https://genesiscinemas.com/book/2",
            SourceKey = "genesis",
            SourceUrl = "https://genesiscinemas.com",
            PayloadHash = "old2",
            FirstSeenAt = now.AddDays(-46),
            LastVerifiedAt = now.AddDays(-45),
            IsActive = false
        };

        var recentShow = new Showtime
        {
            Id = Guid.NewGuid(),
            CinemaId = cinema.Id,
            MovieId = movie.Id,
            StartsAtUtc = now.AddDays(-5),
            Format = "2D",
            BookingUrl = "https://genesiscinemas.com/book/3",
            SourceKey = "genesis",
            SourceUrl = "https://genesiscinemas.com",
            PayloadHash = "new1",
            FirstSeenAt = now.AddDays(-6),
            LastVerifiedAt = now.AddDays(-5),
            IsActive = false
        };

        db.Cities.Add(city);
        db.Areas.Add(area);
        db.Cinemas.Add(cinema);
        db.Movies.Add(movie);
        db.Showtimes.AddRange(oldUnclickedShow, oldClickedShow, recentShow);

        db.OutboundClicks.Add(new OutboundClick
        {
            Id = Guid.NewGuid(),
            ShowtimeId = oldClickedShow.Id,
            CreatedAt = now.AddDays(-45)
        });

        db.PriceSnapshots.AddRange(
            new PriceSnapshot
            {
                Id = Guid.NewGuid(),
                ShowtimeId = oldClickedShow.Id,
                CapturedAt = now.AddDays(-40)
            },
            new PriceSnapshot
            {
                Id = Guid.NewGuid(),
                ShowtimeId = recentShow.Id,
                CapturedAt = now.AddDays(-5)
            });

        db.ScrapeRuns.AddRange(
            new ScrapeRun
            {
                Id = Guid.NewGuid(),
                ConnectorKey = "genesis",
                StartedAt = now.AddDays(-40),
                Status = ScrapeStatus.Succeeded
            },
            new ScrapeRun
            {
                Id = Guid.NewGuid(),
                ConnectorKey = "genesis",
                StartedAt = now.AddDays(-2),
                Status = ScrapeStatus.Succeeded
            });

        await db.SaveChangesAsync();

        var pruner = new DatabaseRetentionPruner(db, timeProvider, NullLogger<DatabaseRetentionPruner>.Instance);
        var (runsDeleted, snapshotsDeleted, showtimesDeleted) = await pruner.PruneAsync(retentionDays: 30);

        Assert.Equal(1, runsDeleted);
        Assert.Equal(1, snapshotsDeleted);
        Assert.Equal(1, showtimesDeleted);
        Assert.Equal(1, await db.ScrapeRuns.CountAsync());
        Assert.Equal(1, await db.PriceSnapshots.CountAsync());
        Assert.Equal(2, await db.Showtimes.CountAsync());
        Assert.True(await db.Showtimes.AnyAsync(s => s.Id == oldClickedShow.Id));
        Assert.True(await db.Showtimes.AnyAsync(s => s.Id == recentShow.Id));
    }
}
