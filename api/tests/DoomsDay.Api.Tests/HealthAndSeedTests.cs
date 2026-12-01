using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DoomsDay.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DoomsDay.Api.Tests;

public sealed class HealthAndSeedTests
{
    [Fact]
    public async Task HealthEndpoint_ReturnsOkWithSeededLagosCinemas()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ok", json.GetProperty("status").GetString());
        Assert.True(json.GetProperty("activeCinemas").GetInt32() >= 15);
    }

    [Fact]
    public async Task CityMetaEndpoint_ReturnsLagosAreasAndCurrency()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/cities/lagos/meta");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("lagos", json.GetProperty("slug").GetString());
        Assert.Equal("NGN", json.GetProperty("currencyCode").GetString());
        Assert.Equal("Africa/Lagos", json.GetProperty("timezoneId").GetString());
        Assert.Equal(5, json.GetProperty("areas").GetArrayLength());
    }

    [Fact]
    public async Task CityMetaEndpoint_ReturnsNotFoundForUnknownCity()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/cities/unknown-city/meta");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task LagosSeedData_IsIdempotent()
    {
        await using var factory = new TestWebAppFactory();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var countBefore = await db.Cinemas.CountAsync();
        await LagosSeedData.SeedAsync(db);
        var countAfter = await db.Cinemas.CountAsync();

        Assert.Equal(countBefore, countAfter);
        Assert.Equal(23, countAfter);
        Assert.Equal(15, await db.Cinemas.CountAsync(c => c.City.Slug == "lagos"));
    }
}
