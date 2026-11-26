using DoomsDay.Api.Domain;
using DoomsDay.Api.Ingestion;

namespace DoomsDay.Api.Tests;

public sealed class MovieTitleNormalizerTests
{
    [Theory]
    [InlineData("FIVE FIGURINES", "Five Figurines", "five figurines", "five-figurines", null, null)]
    [InlineData("GHOST SOLDIER (VIP)", "Ghost Soldier", "ghost soldier", "ghost-soldier", "VIP", "VIP")]
    [InlineData("GHOST SOLDIERVIP", "Ghost Soldier", "ghost soldier", "ghost-soldier", "VIP", "VIP")]
    [InlineData("The Secret Lives of Baba Segi's Wives (Release Dec 4th)", "The Secret Lives of Baba Segi's Wives", "the secret lives of baba segi s wives", "the-secret-lives-of-baba-segi-s-wives", null, null)]
    [InlineData("Avengers: Doomsday (IMAX)", "Avengers: Doomsday", "avengers doomsday", "avengers-doomsday", "IMAX", null)]
    public void Parse_NormalizesTitleAndExtractsFormat(
        string raw,
        string expectedCanonical,
        string expectedNormalized,
        string expectedSlug,
        string? expectedFormat,
        string? expectedTier)
    {
        var info = MovieTitleNormalizer.Parse(raw);

        Assert.Equal(expectedCanonical, info.CanonicalTitle);
        Assert.Equal(expectedNormalized, info.NormalizedTitle);
        Assert.Equal(expectedSlug, info.Slug);
        Assert.Equal(expectedFormat, info.DetectedFormat);
        Assert.Equal(expectedTier, info.DetectedSeatTier);
    }

    [Fact]
    public void ComputePayloadHash_ChangesWhenPriceOrAvailabilityChanges()
    {
        var baseItem = new ScrapedShowtime(
            "Five Figurines", null, null,
            new DateTimeOffset(2026, 11, 26, 15, 0, 0, TimeSpan.Zero),
            "2D", null, 600000, PriceKind.BaseTicket, AvailabilityStatus.Available,
            "https://example.com/book/1", "https://example.com", "1");

        var same = baseItem with { };
        var priceChanged = baseItem with { PriceKobo = 650000 };
        var soldOut = baseItem with { AvailabilityStatus = AvailabilityStatus.SoldOut };

        Assert.Equal(ShowtimeHasher.ComputePayloadHash(baseItem), ShowtimeHasher.ComputePayloadHash(same));
        Assert.NotEqual(ShowtimeHasher.ComputePayloadHash(baseItem), ShowtimeHasher.ComputePayloadHash(priceChanged));
        Assert.NotEqual(ShowtimeHasher.ComputePayloadHash(baseItem), ShowtimeHasher.ComputePayloadHash(soldOut));
    }
}
