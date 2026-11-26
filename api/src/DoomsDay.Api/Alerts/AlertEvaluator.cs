using DoomsDay.Api.Data;
using DoomsDay.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace DoomsDay.Api.Alerts;

public enum ShowtimeChangeKind
{
    NewShowtime = 0,
    Reopened = 1,
    PriceDrop = 2
}

public sealed record ShowtimeChangeEvent(
    Guid ShowtimeId,
    Guid CinemaId,
    Guid AreaId,
    Guid CityId,
    Guid MovieId,
    string MovieSlug,
    string MovieTitle,
    string CinemaName,
    string AreaName,
    DateTimeOffset StartsAtUtc,
    string Format,
    int? PriceKobo,
    AvailabilityStatus AvailabilityStatus,
    ShowtimeChangeKind Kind);

public sealed class AlertEvaluator(
    AppDbContext db,
    IWebPushSender webPushSender,
    IEmailSender emailSender,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<AlertEvaluator> logger)
{
    private static readonly TimeSpan CooldownWindow = TimeSpan.FromMinutes(30);

    public async Task<int> ProcessEventsAsync(
        IReadOnlyList<ShowtimeChangeEvent> events,
        CancellationToken ct = default)
    {
        if (events.Count == 0)
        {
            return 0;
        }

        var movieIds = events.Select(e => e.MovieId).Distinct().ToList();
        var subscriptions = await db.AlertSubscriptions
            .Where(s => s.IsActive && movieIds.Contains(s.MovieId))
            .ToListAsync(ct);

        if (subscriptions.Count == 0)
        {
            return 0;
        }

        var now = timeProvider.GetUtcNow();
        var frontendBase = (configuration["App:FrontendBaseUrl"] ?? "http://localhost:3000").TrimEnd('/');
        var notifiedCount = 0;

        foreach (var sub in subscriptions)
        {
            if (sub.LastNotifiedAt is DateTimeOffset lastSent && now - lastSent < CooldownWindow)
            {
                continue;
            }

            var matching = events
                .Where(e =>
                    e.MovieId == sub.MovieId &&
                    e.CityId == sub.CityId &&
                    e.AvailabilityStatus != AvailabilityStatus.SoldOut &&
                    (sub.CinemaId is null || e.CinemaId == sub.CinemaId) &&
                    (sub.AreaId is null || e.AreaId == sub.AreaId) &&
                    (sub.MaxPriceKobo is null || (e.PriceKobo is not null && e.PriceKobo <= sub.MaxPriceKobo)))
                .ToList();

            if (matching.Count == 0)
            {
                continue;
            }

            var payload = BuildPayload(matching, frontendBase, sub.UnsubscribeToken);
            var deliveredAny = false;

            if (sub.Channel is AlertChannel.WebPush or AlertChannel.Both &&
                !string.IsNullOrWhiteSpace(sub.PushEndpoint) &&
                !string.IsNullOrWhiteSpace(sub.PushP256dh) &&
                !string.IsNullOrWhiteSpace(sub.PushAuth))
            {
                var pushResult = await webPushSender.SendAsync(
                    sub.PushEndpoint,
                    sub.PushP256dh,
                    sub.PushAuth,
                    payload,
                    ct);

                if (pushResult == PushDeliveryResult.SubscriptionGone)
                {
                    sub.IsActive = false;
                }
                else if (pushResult == PushDeliveryResult.Sent)
                {
                    deliveredAny = true;
                }
            }

            if (sub.Channel is AlertChannel.Email or AlertChannel.Both &&
                !string.IsNullOrWhiteSpace(sub.Email))
            {
                await emailSender.SendAsync(sub.Email, payload, ct);
                deliveredAny = true;
            }

            if (deliveredAny)
            {
                sub.LastNotifiedAt = now;
                notifiedCount++;
            }
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Processed {EventCount} showtime change events; notified {NotifiedCount} subscribers.",
            events.Count, notifiedCount);
        return notifiedCount;
    }

    private static AlertNotificationPayload BuildPayload(
        IReadOnlyList<ShowtimeChangeEvent> matching,
        string frontendBase,
        string unsubscribeToken)
    {
        var first = matching[0];
        var hasDrop = matching.Any(m => m.Kind == ShowtimeChangeKind.PriceDrop);
        var hasReopened = matching.Any(m => m.Kind == ShowtimeChangeKind.Reopened);

        var title = hasDrop
            ? $"Price drop: {first.MovieTitle}"
            : hasReopened
                ? $"Tickets reopened: {first.MovieTitle}"
                : $"Tickets available: {first.MovieTitle}";

        var cinemas = matching.Select(m => m.CinemaName).Distinct().Take(2).ToList();
        var cinemaText = cinemas.Count == 1
            ? cinemas[0]
            : $"{cinemas[0]} & {cinemas[1]}" + (matching.Select(m => m.CinemaName).Distinct().Count() > 2 ? " + more" : "");

        var cheapestKobo = matching.Where(m => m.PriceKobo is not null).Min(m => m.PriceKobo);
        var priceText = cheapestKobo is int kobo
            ? $" from ₦{Math.Round(kobo / 100.0):N0}"
            : string.Empty;

        var body = $"{matching.Count} showtime{(matching.Count == 1 ? "" : "s")} at {cinemaText}{priceText}.";
        var relativeUrl = $"/movies/{first.MovieSlug}";
        var absoluteUrl = $"{frontendBase}{relativeUrl}";
        var unsubscribeUrl = $"{frontendBase}/alerts/unsubscribe?token={Uri.EscapeDataString(unsubscribeToken)}";

        return new AlertNotificationPayload(title, body, relativeUrl, absoluteUrl, unsubscribeUrl);
    }
}

public sealed class AlertDispatchJob(AlertEvaluator evaluator)
{
    public Task ProcessEventsAsync(IReadOnlyList<ShowtimeChangeEvent> events, CancellationToken ct = default) =>
        evaluator.ProcessEventsAsync(events, ct);
}
