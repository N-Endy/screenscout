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
}
