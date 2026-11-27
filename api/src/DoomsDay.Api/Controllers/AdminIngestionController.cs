using System.ComponentModel.DataAnnotations;
using DoomsDay.Api.Alerts;
using DoomsDay.Api.Data;
using DoomsDay.Api.Ingestion;
using DoomsDay.Api.Ingestion.Connectors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoomsDay.Api.Controllers;

[ApiController]
[Route("api/v1/admin/ingest")]
public sealed class AdminIngestionController(
    IngestionRunner runner,
    FilmhousePriceSyncJob filmhousePriceSyncJob,
    IEmailSender emailSender,
    AppDbContext db,
    IHostEnvironment env,
    IConfiguration configuration) : ControllerBase
{
    public sealed record TestEmailRequest(string? ToEmail);
    [HttpPost("{connectorKey}")]
    public async Task<IActionResult> Trigger(
        string connectorKey,
        [FromQuery] string? cinemaSlug,
        CancellationToken ct)
    {
        if (!IsAuthorized())
        {
            return Unauthorized(new { error = "Admin authorization required." });
        }

        if (string.Equals(connectorKey, "filmhouse-prices", StringComparison.OrdinalIgnoreCase))
        {
            var count = await filmhousePriceSyncJob.SyncAsync(ct);
            return Ok(new { connectorKey, updatedCinemas = count });
        }

        try
        {
            var results = await runner.RunConnectorAsync(connectorKey, cinemaSlug, ct);
            return Ok(new { connectorKey, results });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpGet("runs")]
    public async Task<IActionResult> GetRecentRuns([FromQuery] int limit = 25, CancellationToken ct = default)
    {
        if (!IsAuthorized())
        {
            return Unauthorized(new { error = "Admin authorization required." });
        }

        var boundedLimit = Math.Clamp(limit, 1, 100);
        var runs = await db.ScrapeRuns
            .AsNoTracking()
            .OrderByDescending(r => r.StartedAt)
            .Take(boundedLimit)
            .Select(r => new
            {
                r.Id,
                r.ConnectorKey,
                cinemaSlug = r.Cinema != null ? r.Cinema.Slug : null,
                r.StartedAt,
                r.FinishedAt,
                status = r.Status.ToString(),
                r.ItemsFound,
                r.ItemsUpdated,
                r.DurationMs,
                r.ErrorMessage
            })
            .ToListAsync(ct);

        return Ok(new { runs });
    }

    [HttpPost("test-email")]
    public async Task<IActionResult> TestEmail(
        [FromBody] TestEmailRequest? request = null,
        CancellationToken ct = default)
    {
        if (!IsAuthorized())
        {
            return Unauthorized(new { error = "Admin authorization required." });
        }

        var targetEmail = request?.ToEmail?.Trim();
        if (string.IsNullOrWhiteSpace(targetEmail))
        {
            targetEmail = configuration["Email:SmtpUsername"]?.Trim();
        }

        var emailValidator = new EmailAddressAttribute();
        if (string.IsNullOrWhiteSpace(targetEmail) || !emailValidator.IsValid(targetEmail))
        {
            return BadRequest(new { error = "Provide a valid toEmail or configure Email:SmtpUsername." });
        }

        var frontendBase = (configuration["App:FrontendBaseUrl"] ?? "https://screenscout.up.railway.app").TrimEnd('/');
        var payload = new AlertNotificationPayload(
            "ScreenScout Container Email Verification",
            "Live outbound email delivery check from ScreenScout API.",
            "/",
            $"{frontendBase}/",
            $"{frontendBase}/");

        var result = await emailSender.SendDetailedAsync(targetEmail, payload, ct);
        return Ok(new
        {
            toEmail = targetEmail,
            mode = result.Mode.ToString(),
            result.Sent,
            result.Error,
            portConfigured = configuration["Email:SmtpPort"] ?? "auto (587 -> 465)"
        });
    }

    private bool IsAuthorized()
    {
        if (env.IsDevelopment())
        {
            return true;
        }

        var configuredKey = configuration["Admin:ApiKey"];
        if (string.IsNullOrWhiteSpace(configuredKey))
        {
            return false;
        }

        return Request.Headers.TryGetValue("X-Admin-Key", out var provided)
            && string.Equals(provided.ToString(), configuredKey, StringComparison.Ordinal);
    }
}
