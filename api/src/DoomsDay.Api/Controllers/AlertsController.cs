using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using DoomsDay.Api.Alerts;
using DoomsDay.Api.Data;
using DoomsDay.Api.Domain;
using DoomsDay.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace DoomsDay.Api.Controllers;

[ApiController]
[Route("api/v1/alerts")]
public sealed class AlertsController(
    AppDbContext db,
    IWebPushSender webPushSender,
    TimeProvider timeProvider) : ControllerBase
{
    public sealed record PushKeysDto(string P256dh, string Auth);
    public sealed record PushSubscriptionDto(string Endpoint, PushKeysDto Keys);

    public sealed record CreateAlertRequest(
        string? CitySlug,
        Guid? MovieId,
        string? MovieSlug,
        Guid? CinemaId,
        string? AreaSlug,
        int? MaxPriceNgn,
        string Channel,
        string? Email,
        PushSubscriptionDto? PushSubscription);

    public sealed record UnsubscribeRequest(string Token);

    [HttpGet("vapid-public-key")]
    public IActionResult GetVapidPublicKey() =>
        Ok(new
        {
            enabled = webPushSender.IsConfigured,
            publicKey = webPushSender.PublicKey
        });

    [HttpPost]
    [EnableRateLimiting("alerts")]
    public async Task<IActionResult> Create([FromBody] CreateAlertRequest request, CancellationToken ct)
    {
        var citySlug = (request.CitySlug ?? "lagos").Trim().ToLowerInvariant();
        var city = await db.Cities.AsNoTracking().FirstOrDefaultAsync(c => c.Slug == citySlug && c.IsActive, ct);
        if (city is null)
        {
            return NotFound(new { error = $"City '{citySlug}' not found." });
        }

        Movie? movie = null;
        if (request.MovieId is Guid mid)
        {
            movie = await db.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == mid, ct);
        }
        else if (!string.IsNullOrWhiteSpace(request.MovieSlug))
        {
            var mSlug = request.MovieSlug.Trim().ToLowerInvariant();
            movie = await db.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Slug == mSlug, ct);
        }

        if (movie is null)
        {
            return NotFound(new { error = "Movie not found." });
        }

        if (!Enum.TryParse<AlertChannel>(request.Channel?.Trim(), ignoreCase: true, out var channel))
        {
            return BadRequest(new { error = "Invalid channel. Use WebPush, Email, or Both." });
        }

        string? normalizedEmail = null;
        if (channel is AlertChannel.Email or AlertChannel.Both)
        {
            var emailValidator = new EmailAddressAttribute();
            var candidateEmail = request.Email?.Trim();
            if (string.IsNullOrWhiteSpace(candidateEmail) ||
                candidateEmail.Length > 320 ||
                !emailValidator.IsValid(candidateEmail))
            {
                return BadRequest(new { error = "A valid email address is required for Email alerts." });
            }
            normalizedEmail = candidateEmail.ToLowerInvariant();
        }

        string? pushEndpoint = null;
        string? pushP256dh = null;
        string? pushAuth = null;
        if (channel is AlertChannel.WebPush or AlertChannel.Both)
        {
            var sub = request.PushSubscription;
            if (sub is null ||
                !BookingRedirectGuard.IsAllowedPushEndpoint(sub.Endpoint) ||
                string.IsNullOrWhiteSpace(sub.Keys?.P256dh) ||
                sub.Keys.P256dh.Trim().Length > 512 ||
                string.IsNullOrWhiteSpace(sub.Keys?.Auth) ||
                sub.Keys.Auth.Trim().Length > 256)
            {
                return BadRequest(new { error = "A valid public HTTPS Web Push subscription is required." });
            }

            pushEndpoint = sub.Endpoint.Trim();
            pushP256dh = sub.Keys.P256dh.Trim();
            pushAuth = sub.Keys.Auth.Trim();
        }

        Guid? areaId = null;
        if (!string.IsNullOrWhiteSpace(request.AreaSlug))
        {
            var areaSlug = request.AreaSlug.Trim().ToLowerInvariant();
            var area = await db.Areas.AsNoTracking()
                .FirstOrDefaultAsync(a => a.CityId == city.Id && a.Slug == areaSlug, ct);
            if (area is null)
            {
                return BadRequest(new { error = $"Area '{request.AreaSlug}' not found in {city.Name}." });
            }
            areaId = area.Id;
        }

        if (request.CinemaId is Guid cinemaId)
        {
            var cinemaExists = await db.Cinemas.AnyAsync(c => c.Id == cinemaId && c.CityId == city.Id && c.IsActive, ct);
            if (!cinemaExists)
            {
                return BadRequest(new { error = "Selected cinema was not found." });
            }
        }

        int? maxPriceKobo = request.MaxPriceNgn is int ngn && ngn > 0 ? ngn * 100 : null;

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var subscription = new AlertSubscription
        {
            Id = Guid.NewGuid(),
            CityId = city.Id,
            MovieId = movie.Id,
            CinemaId = request.CinemaId,
            AreaId = areaId,
            MaxPriceKobo = maxPriceKobo,
            Channel = channel,
            Email = normalizedEmail,
            PushEndpoint = pushEndpoint,
            PushP256dh = pushP256dh,
            PushAuth = pushAuth,
            UnsubscribeToken = token,
            IsActive = true,
            CreatedAt = timeProvider.GetUtcNow()
        };

        db.AlertSubscriptions.Add(subscription);
        await db.SaveChangesAsync(ct);

        return Created($"/api/v1/alerts/{subscription.Id}", new
        {
            subscription.Id,
            movieSlug = movie.Slug,
            movieTitle = movie.Title,
            channel = subscription.Channel.ToString(),
            unsubscribeToken = subscription.UnsubscribeToken,
            subscription.CreatedAt
        });
    }

    [HttpPost("unsubscribe")]
    public async Task<IActionResult> UnsubscribePost([FromBody] UnsubscribeRequest request, CancellationToken ct) =>
        await UnsubscribeCoreAsync(request.Token, ct);

    [HttpGet("unsubscribe")]
    public async Task<IActionResult> UnsubscribeGet([FromQuery] string token, CancellationToken ct) =>
        await UnsubscribeCoreAsync(token, ct);

    private async Task<IActionResult> UnsubscribeCoreAsync(string? token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return BadRequest(new { error = "Unsubscribe token is required." });
        }

        var trimmed = token.Trim();
        var subscription = await db.AlertSubscriptions
            .FirstOrDefaultAsync(s => s.UnsubscribeToken == trimmed, ct);

        if (subscription is null)
        {
            return NotFound(new { error = "Alert subscription not found." });
        }

        subscription.IsActive = false;
        await db.SaveChangesAsync(ct);

        return Ok(new { unsubscribed = true });
    }
}
