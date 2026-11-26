using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WebPush;

namespace DoomsDay.Api.Alerts;

public sealed record AlertNotificationPayload(
    string Title,
    string Body,
    string RelativeUrl,
    string AbsoluteUrl,
    string UnsubscribeUrl);

public enum PushDeliveryResult
{
    Sent = 0,
    SkippedNotConfigured = 1,
    SubscriptionGone = 2,
    Failed = 3
}

public interface IWebPushSender
{
    bool IsConfigured { get; }
    string? PublicKey { get; }

    Task<PushDeliveryResult> SendAsync(
        string endpoint,
        string p256dh,
        string auth,
        AlertNotificationPayload payload,
        CancellationToken ct = default);
}

public interface IEmailSender
{
    Task SendAsync(
        string toEmail,
        AlertNotificationPayload payload,
        CancellationToken ct = default);
}

public sealed class VapidWebPushSender(
    IConfiguration configuration,
    ILogger<VapidWebPushSender> logger) : IWebPushSender
{
    private readonly string? _subject = configuration["Push:VapidSubject"];
    private readonly string? _publicKey = configuration["Push:VapidPublicKey"];
    private readonly string? _privateKey = configuration["Push:VapidPrivateKey"];

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_subject) &&
        !string.IsNullOrWhiteSpace(_publicKey) &&
        !string.IsNullOrWhiteSpace(_privateKey);

    public string? PublicKey => IsConfigured ? _publicKey : null;

    public async Task<PushDeliveryResult> SendAsync(
        string endpoint,
        string p256dh,
        string auth,
        AlertNotificationPayload payload,
        CancellationToken ct = default)
    {
        if (!IsConfigured)
        {
            logger.LogInformation("WebPush skipped (VAPID keys not configured) for {Url}", payload.RelativeUrl);
            return PushDeliveryResult.SkippedNotConfigured;
        }

        try
        {
            var client = new WebPushClient();
            var subscription = new PushSubscription(endpoint, p256dh, auth);
            var vapid = new VapidDetails(_subject, _publicKey, _privateKey);
            var json = JsonSerializer.Serialize(new
            {
                title = payload.Title,
                body = payload.Body,
                url = payload.RelativeUrl
            });

            await client.SendNotificationAsync(subscription, json, vapid, ct);
            return PushDeliveryResult.Sent;
        }
        catch (WebPushException ex) when (ex.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
        {
            logger.LogInformation("WebPush subscription expired ({StatusCode}); deactivating.", ex.StatusCode);
            return PushDeliveryResult.SubscriptionGone;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "WebPush delivery failed for endpoint {Endpoint}", endpoint);
            return PushDeliveryResult.Failed;
        }
    }
}

public sealed class ResendOrLogEmailSender(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<ResendOrLogEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(
        string toEmail,
        AlertNotificationPayload payload,
        CancellationToken ct = default)
    {
        var apiKey = configuration["Email:ResendApiKey"];
        var fromAddress = configuration["Email:FromAddress"] ?? "ScreenScout Lagos <alerts@screenscout.local>";

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            logger.LogInformation(
                "[Email DevLog] To={ToEmail} | Subject={Title} | Body={Body} | Link={Url} | Unsubscribe={Unsub}",
                toEmail, payload.Title, payload.Body, payload.AbsoluteUrl, payload.UnsubscribeUrl);
            return;
        }

        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var html = $"""
            <div style="font-family:system-ui,sans-serif;max-width:520px;margin:0 auto;padding:16px;color:#09090b;">
              <h2 style="margin:0 0 8px;">{WebUtility.HtmlEncode(payload.Title)}</h2>
              <p style="margin:0 0 16px;color:#3f3f46;">{WebUtility.HtmlEncode(payload.Body)}</p>
              <a href="{WebUtility.HtmlEncode(payload.AbsoluteUrl)}" style="display:inline-block;background:#18181b;color:#fff;padding:10px 18px;border-radius:10px;text-decoration:none;font-weight:600;">View showtimes &amp; prices</a>
              <p style="margin-top:24px;font-size:12px;color:#71717a;">
                You asked ScreenScout for movie ticket alerts in Lagos.
                <a href="{WebUtility.HtmlEncode(payload.UnsubscribeUrl)}">Unsubscribe</a>
              </p>
            </div>
            """;

        var body = JsonSerializer.Serialize(new
        {
            from = fromAddress,
            to = new[] { toEmail },
            subject = payload.Title,
            html
        });

        req.Content = new StringContent(body, Encoding.UTF8, "application/json");
        using var resp = await httpClient.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var err = await resp.Content.ReadAsStringAsync(ct);
            logger.LogWarning("Resend email delivery failed ({StatusCode}): {Error}", (int)resp.StatusCode, err);
        }
    }
}
