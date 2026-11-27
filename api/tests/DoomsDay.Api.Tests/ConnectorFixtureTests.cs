using DoomsDay.Api.Domain;
using DoomsDay.Api.Ingestion.Connectors;

namespace DoomsDay.Api.Tests;

public sealed class ConnectorFixtureTests
{
    private static string ReadFixture(string fileName) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName));

    [Fact]
    public void GenesisHtmlParser_ParsesMarylandScheduleWithoutDuplicates()
    {
        var html = ReadFixture("genesis-maryland.html");
        var now = new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero);

        var showtimes = GenesisHtmlParser.Parse(
            html,
            "https://genesiscinemas.com/maryland-mall-maryland/",
            "Africa/Lagos",
            now);

        Assert.NotEmpty(showtimes);
        Assert.Contains(showtimes, s => s.MovieTitle.Contains("FIVE FIGURINES", StringComparison.OrdinalIgnoreCase));
        Assert.All(showtimes, s =>
        {
            Assert.Contains("genesiscinemas.com/maryland-mall-maryland/booknow/", s.BookingUrl);
            Assert.Null(s.PriceKobo);
            Assert.Equal(PriceKind.Unknown, s.PriceKind);
            Assert.NotNull(s.ExternalShowtimeId);
        });

        // Ensure mobile + desktop duplicates are collapsed
        var uniqueIds = showtimes.Select(s => s.ExternalShowtimeId).Distinct().Count();
        Assert.Equal(showtimes.Count, uniqueIds);
    }

    [Fact]
    public void SilverbirdHtmlParser_ParsesGalleriaReachLinksAndVvipText()
    {
        var html = ReadFixture("silverbird-galleria.html");
        var now = new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero);

        var showtimes = SilverbirdHtmlParser.Parse(
            html,
            "https://silverbirdcinemas.com/cinema/galleria/",
            "Africa/Lagos",
            now);

        Assert.NotEmpty(showtimes);
        Assert.Contains(showtimes, s => s.BookingUrl.Contains("reachcinema.io/book/", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(showtimes, s => s.SeatTier == "VVIP" && s.Format == "VIP");
        Assert.Contains(showtimes, s => s.RuntimeMinutes == 127);

        // Dec 4 release should not be scheduled in November
        var releaseMovie = showtimes.Where(s => s.MovieTitle.Contains("Baba Segi", StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.NotEmpty(releaseMovie);
        Assert.All(releaseMovie, s => Assert.True(s.StartsAtUtc >= new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void SilverbirdHtmlParser_ParsesIkejaVeeziLinks()
    {
        var html = ReadFixture("silverbird-ikeja.html");
        var now = new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero);

        var showtimes = SilverbirdHtmlParser.Parse(
            html,
            "https://silverbirdcinemas.com/cinema/ikeja/",
            "Africa/Lagos",
            now);

        Assert.NotEmpty(showtimes);
        Assert.Contains(showtimes, s => s.BookingUrl.Contains("ticketing.eu.veezi.com/purchase/", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void BluePicturesHtmlParser_ParsesTicketPriceAndMovieShowtime()
    {
        var ticketHtml = ReadFixture("bluepictures-ticket.html");
        var movieHtml = ReadFixture("bluepictures-movie.html");
        var now = new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero);

        var priceKobo = BluePicturesHtmlParser.ParseLowestTicketPriceKobo(ticketHtml);
        Assert.Equal(700000, priceKobo);

        var showtimes = BluePicturesHtmlParser.ParseMoviePage(
            movieHtml,
            "https://bluepicturesng.com/movie/loving-itohan/",
            priceKobo,
            "Africa/Lagos",
            now);

        Assert.Single(showtimes);
        Assert.Equal(700000, showtimes[0].PriceKobo);
        Assert.Equal(PriceKind.EstimatedRange, showtimes[0].PriceKind);
        Assert.Contains("bluepicturesng.com/value/regular-movie-ticket/", showtimes[0].BookingUrl);
    }

    [Fact]
    public void FilmhousePriceParser_ExtractsLagosBranchPriceSummaries()
    {
        var html = ReadFixture("filmhouse-prices.html");
        var summaries = FilmhousePriceParser.ParseBranchSummaries(html);

        Assert.True(summaries.ContainsKey("lekki"));
        Assert.True(summaries.ContainsKey("landmark"));
        Assert.True(summaries.ContainsKey("circle mall"));
        Assert.Contains("₦10,000", summaries["lekki"]);
        Assert.Contains("₦4,500", summaries["circle mall"]);

        var tiers = FilmhousePriceParser.ParseBranchTiers(html);
        Assert.Contains(tiers["lekki"], t => t.Format == "IMAX" && t.PriceKobo == 1000000);
        Assert.Contains(tiers["landmark"], t => t.Format == "MX4D" && t.PriceKobo == 1000000);
        Assert.Contains(tiers["circle mall"], t => t.SeatTier == "Student / Corper" && t.ConditionNote == "Wednesdays" && t.PriceKobo == 450000);

        // Verify Filmhouse Surulere dot separator typo ("₦7.500") parses cleanly to 750,000 kobo
        var surulereParsed = FilmhousePriceParser.ParseTierSummary("Standard - ₦7,000 · Blockbuster - ₦7.500 · D-Box - ₦8,000");
        Assert.Contains(surulereParsed, t => t.SeatTier == "Blockbuster" && t.PriceKobo == 750000);
        Assert.Contains(surulereParsed, t => t.Format == "D-Box" && t.PriceKobo == 800000);
    }
}
