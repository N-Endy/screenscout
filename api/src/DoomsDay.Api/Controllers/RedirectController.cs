using DoomsDay.Api.Data;
using DoomsDay.Api.Domain;
using DoomsDay.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace DoomsDay.Api.Controllers;

[ApiController]
public sealed class RedirectController(
    AppDbContext db,
    TimeProvider timeProvider) : ControllerBase
{
    [HttpGet("/go/{showtimeId:guid}")]
    [EnableRateLimiting("public-read")]
    public async Task<IActionResult> RedirectToBooking(Guid showtimeId, CancellationToken ct)
    {
        Response.Headers.CacheControl = "no-store";
        var showtime = await db.Showtimes
            .AsNoTracking()
            .Include(s => s.Cinema)
            .FirstOrDefaultAsync(s => s.Id == showtimeId, ct);

        if (showtime is null)
        {
            return NotFound(new { error = $"Showtime '{showtimeId}' not found." });
        }

        if (!BookingRedirectGuard.IsAllowedBookingUrl(showtime.BookingUrl, showtime.Cinema.BookingBaseUrl))
        {
            return BadRequest(new { error = "Untrusted booking redirect target." });
        }

        var referrer = Request.Headers.Referer.ToString();
        if (referrer.Length > 500)
        {
            referrer = referrer[..500];
        }

        db.OutboundClicks.Add(new OutboundClick
        {
            Id = Guid.NewGuid(),
            ShowtimeId = showtime.Id,
            ReferrerPage = string.IsNullOrWhiteSpace(referrer) ? null : referrer,
            CreatedAt = timeProvider.GetUtcNow()
        });

        await db.SaveChangesAsync(ct);
        return Redirect(showtime.BookingUrl);
    }
}
