using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DoomsDay.Api.Data;
using DoomsDay.Api.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace DoomsDay.Api.Tests;

public sealed class HardeningTests
{
    [Fact]
    public async Task SecurityAndCacheHeaders_AreAppliedProperly()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var moviesResp = await client.GetAsync("/api/v1/movies?city=lagos");
        Assert.Equal(HttpStatusCode.OK, moviesResp.StatusCode);
        Assert.Contains("nosniff", moviesResp.Headers.GetValues("X-Content-Type-Options"));
        Assert.Contains("DENY", moviesResp.Headers.GetValues("X-Frame-Options"));
        Assert.Contains("public", moviesResp.Headers.CacheControl?.ToString() ?? string.Empty);

        var healthResp = await client.GetAsync("/api/v1/health");
        Assert.Equal(HttpStatusCode.OK, healthResp.StatusCode);
        Assert.True(healthResp.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task HealthEndpoint_DetectsStaleConnectorWithoutFailingLiveness()
    {
        await using var factory = new TestWebAppFactory();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var oldTime = DateTimeOffset.UtcNow.AddHours(-5);
            db.ScrapeRuns.Add(new ScrapeRun
            {
                Id = Guid.NewGuid(),
                ConnectorKey = "genesis",
                StartedAt = oldTime,
                FinishedAt = oldTime.AddSeconds(3),
                Status = ScrapeStatus.Succeeded,
                ItemsFound = 10,
                ItemsUpdated = 2,
                DurationMs = 3000
            });
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        var resp = await client.GetAsync("/api/v1/health");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("degraded_ingestion", json.GetProperty("status").GetString());
        Assert.True(json.GetProperty("connectors")[0].GetProperty("isStale").GetBoolean());
    }

    [Fact]
    public async Task HealthEndpoint_PreservesOlderLastSuccessBeyondGlobal50Runs()
    {
        await using var factory = new TestWebAppFactory();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var oldSuccess = DateTimeOffset.UtcNow.AddHours(-3);
            db.ScrapeRuns.Add(new ScrapeRun
            {
                Id = Guid.NewGuid(),
                ConnectorKey = "silverbird",
                StartedAt = oldSuccess.AddSeconds(-5),
                FinishedAt = oldSuccess,
                Status = ScrapeStatus.Succeeded,
                ItemsFound = 12,
                ItemsUpdated = 4,
                DurationMs = 1500
            });
            db.ScrapeRuns.Add(new ScrapeRun
            {
                Id = Guid.NewGuid(),
                ConnectorKey = "silverbird",
                StartedAt = DateTimeOffset.UtcNow.AddMinutes(-15),
                FinishedAt = DateTimeOffset.UtcNow.AddMinutes(-15),
                Status = ScrapeStatus.Blocked,
                ItemsFound = 0,
                ItemsUpdated = 0,
                DurationMs = 300,
                ErrorMessage = "HTTP 403"
            });

            for (var i = 0; i < 60; i++)
            {
                var runAt = DateTimeOffset.UtcNow.AddMinutes(-10).AddSeconds(i);
                db.ScrapeRuns.Add(new ScrapeRun
                {
                    Id = Guid.NewGuid(),
                    ConnectorKey = "genesis",
                    StartedAt = runAt,
                    FinishedAt = runAt.AddSeconds(1),
                    Status = ScrapeStatus.Succeeded,
                    ItemsFound = 20,
                    ItemsUpdated = 0,
                    DurationMs = 1000
                });
            }

            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        var resp = await client.GetAsync("/api/v1/health");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
        var silverbird = json.GetProperty("connectors").EnumerateArray()
            .First(c => c.GetProperty("connectorKey").GetString() == "silverbird");

        Assert.Equal("Blocked", silverbird.GetProperty("latestStatus").GetString());
        Assert.True(silverbird.GetProperty("isBlocked").GetBoolean());
        Assert.True(silverbird.GetProperty("isStale").GetBoolean());
        Assert.NotEqual(JsonValueKind.Null, silverbird.GetProperty("lastSuccessAt").ValueKind);
    }

    [Theory]
    [InlineData("https://localhost/push")]
    [InlineData("https://127.0.0.1/push")]
    [InlineData("https://169.254.169.254/latest")]
    [InlineData("https://postgres.railway.internal/push")]
    [InlineData("https://fcm.googleapis.com:8443/fcm/send/abc")]
    public async Task AlertsCreate_RejectsUnsafePushEndpoints(string endpoint)
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var moviesResp = await client.GetFromJsonAsync<JsonElement>("/api/v1/movies?city=lagos&featured=true");
        var movieSlug = moviesResp.GetProperty("items")[0].GetProperty("slug").GetString();

        var resp = await client.PostAsJsonAsync("/api/v1/alerts", new
        {
            citySlug = "lagos",
            movieSlug,
            channel = "WebPush",
            pushSubscription = new
            {
                endpoint,
                keys = new { p256dh = "test-p256dh-key", auth = "test-auth-key" }
            }
        });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }
}
