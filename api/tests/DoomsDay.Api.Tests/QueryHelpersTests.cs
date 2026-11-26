using DoomsDay.Api.Domain;
using DoomsDay.Api.Services;

namespace DoomsDay.Api.Tests;

public sealed class QueryHelpersTests
{
    [Theory]
    [InlineData(5, FreshnessHelper.Fresh, AvailabilityStatus.Available, AvailabilityStatus.Available)]
    [InlineData(45, FreshnessHelper.Aging, AvailabilityStatus.Limited, AvailabilityStatus.Limited)]
    [InlineData(200, FreshnessHelper.StaleWarning, AvailabilityStatus.SoldOut, AvailabilityStatus.SoldOut)]
    [InlineData(800, FreshnessHelper.Expired, AvailabilityStatus.Available, AvailabilityStatus.Unknown)]
    public void FreshnessHelper_EvaluatesAgeAndOverridesExpiredAvailability(
        int ageMinutes,
        string expectedLevel,
        AvailabilityStatus stored,
        AvailabilityStatus expectedEffective)
    {
        var now = new DateTimeOffset(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);
        var verifiedAt = now.AddMinutes(-ageMinutes);

        var info = FreshnessHelper.Evaluate(verifiedAt, now, "genesis", "https://genesiscinemas.com");
        var effective = FreshnessHelper.EffectiveAvailability(stored, info.StalenessLevel);

        Assert.Equal(expectedLevel, info.StalenessLevel);
        Assert.Equal(ageMinutes, info.AgeMinutes);
        Assert.Equal(expectedEffective, effective);
    }

    [Fact]
    public void GeoDistance_CalculatesLagosDistanceReasonably()
    {
        // Victoria Island (6.4281, 3.4219) to Ikeja (6.6018, 3.3515) is roughly ~20-21 km
        var km = GeoDistance.CalculateKm(6.4281, 3.4219, 6.6018, 3.3515);

        Assert.NotNull(km);
        Assert.InRange(km.Value, 18.0, 23.0);
    }

    [Theory]
    [InlineData("https://genesiscinemas.com/maryland-mall-maryland/booknow/94317", "https://genesiscinemas.com", true)]
    [InlineData("https://hive-silverbird-nigeria.cap.reachcinema.io/book/1234", "https://silverbirdcinemas.com", true)]
    [InlineData("https://ticketing.eu.veezi.com/purchase/123?siteToken=abc", "https://silverbirdcinemas.com", true)]
    [InlineData("https://evil-phishing.example.com/login", "https://genesiscinemas.com", false)]
    [InlineData("javascript:alert(1)", "https://genesiscinemas.com", false)]
    public void BookingRedirectGuard_EnforcesTrustedHostAllowlist(string candidate, string cinemaBase, bool expected)
    {
        Assert.Equal(expected, BookingRedirectGuard.IsAllowedBookingUrl(candidate, cinemaBase));
    }
}
