using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DoomsDay.Api.Data;
using DoomsDay.Api.Domain;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DoomsDay.Api.Tests;

public sealed class SearchAndRedirectApiTests
{
    private static async Task<(Guid CheapShowtimeId, Guid UntrustedShowtimeId)> SeedShowtimesAsync(TestWebAppFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var now = DateTimeOffset.UtcNow;

        var movie = await db.Movies.FirstOrDefaultAsync(m => m.Slug == "avengers-doomsday");
        if (movie is null)
        {
            movie = new Movie
            {
                Id = Guid.NewGuid(),
                Slug = "avengers-doomsday",
                Title = "Avengers: Doomsday",
                NormalizedTitle = "avengers doomsday",
                RuntimeMinutes = 165,
                IsFeatured = true,
                CreatedAt = now
            };
            db.Movies.Add(movie);
        }

        var genesisMaryland = await db.Cinemas.FirstAsync(c => c.Slug == "genesis-maryland");
        var silverbirdVi = await db.Cinemas.FirstAsync(c => c.Slug == "silverbird-galleria-vi");
        var bluePictures = await db.Cinemas.FirstAsync(c => c.Slug == "blue-pictures-onikan");

        var cheapShow = new Showtime
        {
            Id = Guid.NewGuid(),
            CinemaId = bluePictures.Id,
            MovieId = movie.Id,
            StartsAtUtc = now.AddHours(4),
            Format = "2D",
            SeatTier = "Regular",
            PriceKobo = 500000, // ₦5,000
            PriceKind = PriceKind.BaseTicket,
            AvailabilityStatus = AvailabilityStatus.Available,
            BookingUrl = "https://bluepicturesng.com/value/regular-movie-ticket/",
            SourceKey = "blue_pictures",
            SourceUrl = "https://bluepicturesng.com/",
            PayloadHash = "h1",
            FirstSeenAt = now,
            LastVerifiedAt = now.AddMinutes(-5),
            IsActive = true
        };

        var priceyEarlyShow = new Showtime
        {
            Id = Guid.NewGuid(),
            CinemaId = silverbirdVi.Id,
            MovieId = movie.Id,
            StartsAtUtc = now.AddHours(2),
            Format = "IMAX",
            SeatTier = "VIP",
            PriceKobo = 950000, // ₦9,500
            PriceKind = PriceKind.BaseTicket,
            AvailabilityStatus = AvailabilityStatus.Available,
            BookingUrl = "https://hive-silverbird-nigeria.cap.reachcinema.io/book/abc",
            SourceKey = "silverbird",
            SourceUrl = "https://silverbirdcinemas.com/cinema/galleria/",
            PayloadHash = "h2",
            FirstSeenAt = now,
            LastVerifiedAt = now.AddMinutes(-10),
            IsActive = true
        };

        var soldOutShow = new Showtime
        {
            Id = Guid.NewGuid(),
            CinemaId = genesisMaryland.Id,
            MovieId = movie.Id,
            StartsAtUtc = now.AddHours(3),
            Format = "2D",
            PriceKobo = 400000, // ₦4,000 but SoldOut
            PriceKind = PriceKind.BaseTicket,
            AvailabilityStatus = AvailabilityStatus.SoldOut,
            BookingUrl = "https://genesiscinemas.com/maryland-mall-maryland/booknow/1",
            SourceKey = "genesis",
            SourceUrl = "https://genesiscinemas.com/maryland-mall-maryland/",
            PayloadHash = "h3",
            FirstSeenAt = now,
            LastVerifiedAt = now.AddMinutes(-5),
            IsActive = true
        };

        var expiredUnknownUrlShow = new Showtime
        {
            Id = Guid.NewGuid(),
            CinemaId = genesisMaryland.Id,
            MovieId = movie.Id,
            StartsAtUtc = now.AddHours(5),
            Format = "2D",
            PriceKobo = 300000, // Cheaper, but >12h expired and untrusted booking URL
            PriceKind = PriceKind.BaseTicket,
            AvailabilityStatus = AvailabilityStatus.Available,
            BookingUrl = "https://untrusted-site.example.org/phish",
            SourceKey = "genesis",
            SourceUrl = "https://genesiscinemas.com/maryland-mall-maryland/",
            PayloadHash = "h4",
            FirstSeenAt = now.AddHours(-20),
            LastVerifiedAt = now.AddHours(-15),
            IsActive = true
        };

        db.Showtimes.AddRange(cheapShow, priceyEarlyShow, soldOutShow, expiredUnknownUrlShow);
        await db.SaveChangesAsync();

        return (cheapShow.Id, expiredUnknownUrlShow.Id);
    }

    [Fact]
    public async Task MoviesEndpoints_SearchAndDetailSortByPriceDistanceAndTime()
    {
        await using var factory = new TestWebAppFactory();
        await SeedShowtimesAsync(factory);
        using var client = factory.CreateClient();

        // 1. Movies list search
        var listResp = await client.GetAsync("/api/v1/movies?city=lagos&q=doomsday");
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var listJson = await listResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, listJson.GetProperty("totalCount").GetInt32());
        var firstMovie = listJson.GetProperty("items")[0];
        Assert.Equal("avengers-doomsday", firstMovie.GetProperty("slug").GetString());
        Assert.Equal(500000, firstMovie.GetProperty("lowestPriceKobo").GetInt32()); // Excludes SoldOut & >12h expired!

        // 2. Movie detail sorted by price with hideSoldOut=true
        var detailPriceResp = await client.GetAsync("/api/v1/movies/avengers-doomsday?city=lagos&hideSoldOut=true&sort=price");
        Assert.Equal(HttpStatusCode.OK, detailPriceResp.StatusCode);
        var detailPrice = await detailPriceResp.Content.ReadFromJsonAsync<JsonElement>();
        var showtimesByPrice = detailPrice.GetProperty("showtimes");
        Assert.Equal(3, showtimesByPrice.GetArrayLength());
        Assert.Equal(500000, showtimesByPrice[0].GetProperty("priceKobo").GetInt32()); // Fresh ₦5k first
        Assert.Equal(950000, showtimesByPrice[1].GetProperty("priceKobo").GetInt32()); // Fresh ₦9.5k second
        Assert.Equal("expired", showtimesByPrice[2].GetProperty("freshness").GetProperty("stalenessLevel").GetString()); // Expired demoted last
        Assert.Equal("Unknown", showtimesByPrice[2].GetProperty("availabilityStatus").GetString());

        // 3. Movie detail sorted by distance from Ikeja (6.6018, 3.3515)
        var detailDistResp = await client.GetAsync("/api/v1/movies/avengers-doomsday?city=lagos&lat=6.6018&lng=3.3515&sort=distance");
        Assert.Equal(HttpStatusCode.OK, detailDistResp.StatusCode);
        var detailDist = await detailDistResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("genesis-maryland", detailDist.GetProperty("showtimes")[0].GetProperty("cinema").GetProperty("slug").GetString());

        // 4. Movie detail filtered by format=IMAX
        var detailFmtResp = await client.GetAsync("/api/v1/movies/avengers-doomsday?city=lagos&format=IMAX");
        Assert.Equal(HttpStatusCode.OK, detailFmtResp.StatusCode);
        var detailFmt = await detailFmtResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Single(detailFmt.GetProperty("showtimes").EnumerateArray());
    }

    [Fact]
    public async Task ShowtimesSearchAndCinemasEndpoints_FilterByBudgetAndArea()
    {
        await using var factory = new TestWebAppFactory();
        await SeedShowtimesAsync(factory);
        using var client = factory.CreateClient();

        // Budget filter maxPriceNgn=6000 excludes ₦9,500 IMAX
        var searchResp = await client.GetAsync("/api/v1/showtimes/search?city=lagos&maxPriceNgn=6000&hideSoldOut=true");
        Assert.Equal(HttpStatusCode.OK, searchResp.StatusCode);
        var searchJson = await searchResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.All(searchJson.GetProperty("items").EnumerateArray(), item =>
        {
            Assert.True(item.GetProperty("priceKobo").GetInt32() <= 600000);
        });

        // Cinemas list filtered by area
        var cinemasResp = await client.GetAsync("/api/v1/cinemas?city=lagos&area=vi-ikoyi");
        Assert.Equal(HttpStatusCode.OK, cinemasResp.StatusCode);
        var cinemasJson = await cinemasResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(4, cinemasJson.GetProperty("items").GetArrayLength());

        // Cinema detail
        var cinemaDetailResp = await client.GetAsync("/api/v1/cinemas/silverbird-galleria-vi");
        Assert.Equal(HttpStatusCode.OK, cinemaDetailResp.StatusCode);
        var cinemaDetail = await cinemaDetailResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("silverbird-galleria-vi", cinemaDetail.GetProperty("cinema").GetProperty("slug").GetString());
        Assert.Single(cinemaDetail.GetProperty("showtimes").EnumerateArray());
        Assert.Single(cinemaDetail.GetProperty("tierBreakdown").EnumerateArray());

        // Format filtering on /movies, /movies/{slug}, /cinemas, and /cities/lagos/meta
        var metaResp = await client.GetFromJsonAsync<JsonElement>("/api/v1/cities/lagos/meta");
        var metaFormats = metaResp.GetProperty("formats").EnumerateArray().Select(x => x.GetString()).ToList();
        Assert.Contains("2D", metaFormats);
        Assert.Contains("IMAX", metaFormats);

        var moviesByImax = await client.GetFromJsonAsync<JsonElement>("/api/v1/movies?city=lagos&format=IMAX");
        Assert.Equal(1, moviesByImax.GetProperty("totalCount").GetInt32());

        var movieDetailJson = await client.GetFromJsonAsync<JsonElement>("/api/v1/movies/avengers-doomsday?city=lagos");
        var movieTiers = movieDetailJson.GetProperty("tierBreakdown").EnumerateArray().ToList();
        Assert.Equal(3, movieTiers.Count);
        Assert.Contains(movieTiers, t => t.GetProperty("format").GetString() == "IMAX" && t.GetProperty("seatTier").GetString() == "VIP");
        Assert.Contains(movieTiers, t => t.GetProperty("format").GetString() == "2D" && t.GetProperty("seatTier").GetString() == "Regular");

        var imaxCinemas = await client.GetFromJsonAsync<JsonElement>("/api/v1/cinemas?city=lagos&format=IMAX");
        Assert.Contains(imaxCinemas.GetProperty("items").EnumerateArray(),
            c => c.GetProperty("slug").GetString() == "silverbird-galleria-vi");
    }

    [Fact]
    public async Task GoRedirect_RecordsOutboundClickAndRejectsUntrustedUrls()
    {
        await using var factory = new TestWebAppFactory();
        var (validId, untrustedId) = await SeedShowtimesAsync(factory);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var okRedirect = await client.GetAsync($"/go/{validId}");
        Assert.Equal(HttpStatusCode.Redirect, okRedirect.StatusCode);
        Assert.Equal("https://bluepicturesng.com/value/regular-movie-ticket/", okRedirect.Headers.Location?.ToString());

        var badRedirect = await client.GetAsync($"/go/{untrustedId}");
        Assert.Equal(HttpStatusCode.BadRequest, badRedirect.StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.OutboundClicks.CountAsync(c => c.ShowtimeId == validId));
    }

    [Fact]
    public async Task ReportEndpoint_CreatesHashedReportAndEnforcesRateLimit()
    {
        await using var factory = new TestWebAppFactory();
        var (showId, _) = await SeedShowtimesAsync(factory);
        using var client = factory.CreateClient();

        for (var i = 0; i < 5; i++)
        {
            var resp = await client.PostAsJsonAsync($"/api/v1/showtimes/{showId}/report", new
            {
                reportType = "WrongPrice",
                note = "Cinema charges ₦6,000 now"
            });
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        }

        // 6th request in the same hour is rate-limited
        var limited = await client.PostAsJsonAsync($"/api/v1/showtimes/{showId}/report", new
        {
            reportType = "SoldOut",
            note = (string?)null
        });
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    }

    [Fact]
    public async Task MultiCityEndpoints_ReturnAllNigerianCitiesAndAbujaCinemas()
    {
        await using var factory = new TestWebAppFactory();
        using var client = factory.CreateClient();

        var citiesJson = await client.GetFromJsonAsync<JsonElement>("/api/v1/cities");
        var citySlugs = citiesJson.GetProperty("items").EnumerateArray()
            .Select(c => c.GetProperty("slug").GetString())
            .ToList();

        Assert.Contains("lagos", citySlugs);
        Assert.Contains("abuja", citySlugs);
        Assert.Contains("port-harcourt", citySlugs);
        Assert.Contains("ibadan", citySlugs);

        var abujaMeta = await client.GetFromJsonAsync<JsonElement>("/api/v1/cities/abuja/meta");
        Assert.Equal("Abuja", abujaMeta.GetProperty("name").GetString());
        Assert.Equal(3, abujaMeta.GetProperty("totalCinemas").GetInt32());

        var abujaCinemas = await client.GetFromJsonAsync<JsonElement>("/api/v1/cinemas?city=abuja");
        Assert.Contains(abujaCinemas.GetProperty("items").EnumerateArray(),
            c => c.GetProperty("slug").GetString() == "silverbird-sec-abuja");
    }

    [Fact]
    public async Task AnalyticsAndPriceHistory_ReturnCohortsAndSummary()
    {
        await using var factory = new TestWebAppFactory();
        var (validId, _) = await SeedShowtimesAsync(factory);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.PriceSnapshots.Add(new PriceSnapshot
            {
                Id = Guid.NewGuid(),
                ShowtimeId = validId,
                PriceKobo = 500000,
                PriceKind = PriceKind.BaseTicket,
                AvailabilityStatus = AvailabilityStatus.Available,
                CapturedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
        }

        using var redirectClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        await redirectClient.GetAsync($"/go/{validId}");

        using var client = factory.CreateClient();
        var analyticsJson = await client.GetFromJsonAsync<JsonElement>("/api/v1/analytics/outbound?city=lagos&days=30");
        Assert.Equal(1, analyticsJson.GetProperty("totalClicks").GetInt32());
        Assert.Single(analyticsJson.GetProperty("byChain").EnumerateArray());

        var historyJson = await client.GetFromJsonAsync<JsonElement>("/api/v1/movies/avengers-doomsday/price-history?city=lagos");
        Assert.Equal(500000, historyJson.GetProperty("summary").GetProperty("minPriceKobo").GetInt32());
        Assert.Single(historyJson.GetProperty("snapshots").EnumerateArray());
    }
}
