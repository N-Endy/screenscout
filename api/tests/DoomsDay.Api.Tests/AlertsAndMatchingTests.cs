using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DoomsDay.Api.Alerts;
using DoomsDay.Api.Data;
using DoomsDay.Api.Domain;
using DoomsDay.Api.Ingestion;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace DoomsDay.Api.Tests;

public sealed class AlertsAndMatchingTests
{
    private sealed class MutableTimeProvider(DateTimeOffset initial) : TimeProvider
    {
        public DateTimeOffset Current { get; set; } = initial;
        public override DateTimeOffset GetUtcNow() => Current;
    }

    private sealed class StubPushSender(PushDeliveryResult result) : IWebPushSender
    {
        public bool IsConfigured => true;
        public string? PublicKey => "test-public-key";
        public List<AlertNotificationPayload> Sent { get; } = [];

        public Task<PushDeliveryResult> SendAsync(
            string endpoint,
            string p256dh,
            string auth,
            AlertNotificationPayload payload,
            CancellationToken ct = default)
        {
            Sent.Add(payload);
            return Task.FromResult(result);
        }
    }

    private sealed class StubEmailSender : IEmailSender
    {
        public List<(string Email, AlertNotificationPayload Payload)> Sent { get; } = [];

        public Task SendAsync(string toEmail, AlertNotificationPayload payload, CancellationToken ct = default)
        {
            Sent.Add((toEmail, payload));
            return Task.CompletedTask;
        }
    }

    private sealed class StubConnector(IReadOnlyList<ScrapedShowtime> items) : ICinemaConnector
    {
        public string ConnectorKey => "genesis";
        public Task<IReadOnlyList<ScrapedShowtime>> FetchShowtimesAsync(CinemaTarget target, CancellationToken ct = default) =>
            Task.FromResult(items);
    }

    [Fact]
    public async Task AlertsEndpoints_CreateEmailAlertAndUnsubscribe()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        // Invalid email rejected
        var badResp = await client.PostAsJsonAsync("/api/v1/alerts", new
        {
            citySlug = "lagos",
            movieSlug = "avengers-doomsday",
            channel = "Email",
            email = "not-an-email"
        });
        Assert.Equal(HttpStatusCode.BadRequest, badResp.StatusCode);

        // Valid Email subscription for seeded Avengers: Doomsday
        var createResp = await client.PostAsJsonAsync("/api/v1/alerts", new
        {
            citySlug = "lagos",
            movieSlug = "avengers-doomsday",
            areaSlug = "lekki-ajah",
            maxPriceNgn = 8000,
            channel = "Email",
            email = "Fan@Example.com"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<JsonElement>();
        var token = created.GetProperty("unsubscribeToken").GetString()!;
        Assert.False(string.IsNullOrWhiteSpace(token));

        // Unsubscribe via POST
        var unsubResp = await client.PostAsJsonAsync("/api/v1/alerts/unsubscribe", new { token });
        Assert.Equal(HttpStatusCode.OK, unsubResp.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var sub = await db.AlertSubscriptions.SingleAsync(s => s.UnsubscribeToken == token);
        Assert.False(sub.IsActive);
        Assert.Equal("fan@example.com", sub.Email);
        Assert.Equal(800000, sub.MaxPriceKobo);
    }

    [Fact]
    public async Task AlertEvaluator_RespectsFiltersCooldownAndDeactivatesGonePush()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"alerts-eval-{Guid.NewGuid()}")
            .Options;
        await using var db = new AppDbContext(options);
        await LagosSeedData.SeedAsync(db);

        var t0 = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var clock = new MutableTimeProvider(t0);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["App:FrontendBaseUrl"] = "https://doomsday.test"
        }).Build();

        var movie = await db.Movies.FirstAsync(m => m.Slug == "avengers-doomsday");
        var lagos = await db.Cities.FirstAsync(c => c.Slug == "lagos");
        var lekkiArea = await db.Areas.FirstAsync(a => a.Slug == "lekki-ajah");
        var genesisLekki = await db.Cinemas.FirstAsync(c => c.Slug == "genesis-purple-lekki");

        // 1. Email sub matching Lekki <= ₦8,000
        db.AlertSubscriptions.Add(new AlertSubscription
        {
            Id = Guid.NewGuid(),
            CityId = lagos.Id,
            MovieId = movie.Id,
            AreaId = lekkiArea.Id,
            MaxPriceKobo = 800000,
            Channel = AlertChannel.Email,
            Email = "lekki@example.com",
            UnsubscribeToken = "tok-email",
            IsActive = true,
            CreatedAt = t0
        });

        // 2. Gone WebPush sub
        db.AlertSubscriptions.Add(new AlertSubscription
        {
            Id = Guid.NewGuid(),
            CityId = lagos.Id,
            MovieId = movie.Id,
            Channel = AlertChannel.WebPush,
            PushEndpoint = "https://fcm.googleapis.com/fcm/send/gone",
            PushP256dh = "k1",
            PushAuth = "a1",
            UnsubscribeToken = "tok-push",
            IsActive = true,
            CreatedAt = t0
        });
        await db.SaveChangesAsync();

        var pushSender = new StubPushSender(PushDeliveryResult.SubscriptionGone);
        var emailSender = new StubEmailSender();
        var evaluator = new AlertEvaluator(db, pushSender, emailSender, config, clock, NullLogger<AlertEvaluator>.Instance);

        var events = new List<ShowtimeChangeEvent>
        {
            new(Guid.NewGuid(), genesisLekki.Id, lekkiArea.Id, lagos.Id, movie.Id, movie.Slug, movie.Title,
                genesisLekki.Name, lekkiArea.Name, t0.AddHours(6), "2D", 750000, AvailabilityStatus.Available, ShowtimeChangeKind.NewShowtime),
            new(Guid.NewGuid(), genesisLekki.Id, lekkiArea.Id, lagos.Id, movie.Id, movie.Slug, movie.Title,
                genesisLekki.Name, lekkiArea.Name, t0.AddHours(9), "IMAX", 1200000, AvailabilityStatus.Available, ShowtimeChangeKind.NewShowtime)
        };

        var notified = await evaluator.ProcessEventsAsync(events);

        Assert.Equal(1, notified);
        Assert.Single(emailSender.Sent);
        Assert.Contains("₦7,500", emailSender.Sent[0].Payload.Body);
        Assert.False((await db.AlertSubscriptions.SingleAsync(s => s.UnsubscribeToken == "tok-push")).IsActive);

        // Cooldown blocks repeat notification 10 minutes later
        clock.Current = t0.AddMinutes(10);
        var repeatNotified = await evaluator.ProcessEventsAsync(events);
        Assert.Equal(0, repeatNotified);
        Assert.Single(emailSender.Sent);
    }

    [Fact]
    public async Task IngestionRunner_TriggersAlertAndExposesPriceHistory()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"ingest-alert-{Guid.NewGuid()}")
            .Options;
        await using var db = new AppDbContext(options);
        await LagosSeedData.SeedAsync(db);

        var t0 = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var clock = new MutableTimeProvider(t0);
        var config = new ConfigurationBuilder().Build();
        var movie = await db.Movies.FirstAsync(m => m.Slug == "avengers-doomsday");
        var lagos = await db.Cities.FirstAsync(c => c.Slug == "lagos");

        db.AlertSubscriptions.Add(new AlertSubscription
        {
            Id = Guid.NewGuid(),
            CityId = lagos.Id,
            MovieId = movie.Id,
            Channel = AlertChannel.Email,
            Email = "watcher@example.com",
            UnsubscribeToken = "tok-watch",
            IsActive = true,
            CreatedAt = t0
        });
        await db.SaveChangesAsync();

        var emailSender = new StubEmailSender();
        var evaluator = new AlertEvaluator(
            db,
            new StubPushSender(PushDeliveryResult.SkippedNotConfigured),
            emailSender,
            config,
            clock,
            NullLogger<AlertEvaluator>.Instance);

        var connector = new StubConnector([
            new ScrapedShowtime("Avengers: Doomsday", null, 165, t0.AddHours(6), "2D", null, 700000,
                PriceKind.BaseTicket, AvailabilityStatus.Available, "https://genesiscinemas.com/book/99",
                "https://genesiscinemas.com/maryland-mall-maryland/", "99")
        ]);

        var runner = new IngestionRunner(db, [connector], clock, NullLogger<IngestionRunner>.Instance, null, evaluator);
        await runner.RunConnectorAsync("genesis", "genesis-maryland");

        Assert.Single(emailSender.Sent);
        Assert.Equal("watcher@example.com", emailSender.Sent[0].Email);
        Assert.Contains("Avengers: Doomsday", emailSender.Sent[0].Payload.Title);
    }

    [Fact]
    public async Task PriceHistoryEndpoint_ReturnsSnapshotsForMovie()
    {
        await using var factory = new TestWebAppFactory();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var movie = await db.Movies.FirstAsync(m => m.Slug == "avengers-doomsday");
            var cinema = await db.Cinemas.FirstAsync(c => c.Slug == "genesis-maryland");
            var now = DateTimeOffset.UtcNow;

            var showtime = new Showtime
            {
                Id = Guid.NewGuid(),
                CinemaId = cinema.Id,
                MovieId = movie.Id,
                StartsAtUtc = now.AddDays(1),
                Format = "2D",
                PriceKobo = 650000,
                PriceKind = PriceKind.BaseTicket,
                AvailabilityStatus = AvailabilityStatus.Available,
                BookingUrl = "https://genesiscinemas.com/maryland-mall-maryland/booknow/123",
                SourceKey = "genesis",
                SourceUrl = "https://genesiscinemas.com/maryland-mall-maryland/",
                PayloadHash = "ph1",
                FirstSeenAt = now,
                LastVerifiedAt = now,
                IsActive = true
            };
            db.Showtimes.Add(showtime);
            db.PriceSnapshots.Add(new PriceSnapshot
            {
                Id = Guid.NewGuid(),
                ShowtimeId = showtime.Id,
                PriceKobo = 650000,
                PriceKind = PriceKind.BaseTicket,
                AvailabilityStatus = AvailabilityStatus.Available,
                CapturedAt = now
            });
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        var resp = await client.GetAsync("/api/v1/movies/avengers-doomsday/price-history");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Single(json.GetProperty("snapshots").EnumerateArray());
    }

    [Fact]
    public async Task EmailSender_ResolvesDeliveryModesAndHtmlEncodesSafely()
    {
        var devSender = new ResendOrLogEmailSender(
            new HttpClient(),
            new ConfigurationBuilder().AddInMemoryCollection([]).Build(),
            NullLogger<ResendOrLogEmailSender>.Instance);
        Assert.Equal(EmailDeliveryMode.DevLog, devSender.ResolveMode());

        var payload = new AlertNotificationPayload(
            "Price drop: <script>alert(1)</script>",
            "Showtimes from ₦5,000",
            "/movies/avengers-doomsday",
            "https://screenscout.up.railway.app/movies/avengers-doomsday",
            "https://screenscout.up.railway.app/alerts/unsubscribe?token=abc");
        await devSender.SendAsync("fan@example.com", payload);

        var html = ResendOrLogEmailSender.BuildHtmlBody(payload);
        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;", html);

        var smtpSender = new ResendOrLogEmailSender(
            new HttpClient(),
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Email:SmtpUsername"] = "screenscoutlagos@gmail.com",
                ["Email:SmtpPassword"] = "app-pass-placeholder"
            }).Build(),
            NullLogger<ResendOrLogEmailSender>.Instance);
        Assert.Equal(EmailDeliveryMode.Smtp, smtpSender.ResolveMode());
        Assert.Equal("screenscoutlagos@gmail.com", smtpSender.ResolveSmtpFromAddress("screenscoutlagos@gmail.com").Address);

        var resendSender = new ResendOrLogEmailSender(
            new HttpClient(),
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Email:ResendApiKey"] = "re_test_123",
                ["Email:SmtpUsername"] = "screenscoutlagos@gmail.com",
                ["Email:SmtpPassword"] = "app-pass-placeholder"
            }).Build(),
            NullLogger<ResendOrLogEmailSender>.Instance);
        Assert.Equal(EmailDeliveryMode.Resend, resendSender.ResolveMode());

        // Auto port resolution defaults to 587 -> 465 fallback unless explicitly pinned
        Assert.Equal([587, 465], ResendOrLogEmailSender.ResolveSmtpPorts(
            new ConfigurationBuilder().AddInMemoryCollection([]).Build()));
        Assert.Equal([465], ResendOrLogEmailSender.ResolveSmtpPorts(
            new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Email:SmtpPort"] = "465"
            }).Build()));
    }
}
