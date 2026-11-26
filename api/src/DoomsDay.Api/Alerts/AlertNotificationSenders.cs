using System.Net;
using System.Net.Http.Headers;
using System.Net.Mail;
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

public enum EmailDeliveryMode
{
    DevLog = 0,
    Resend = 1,
    Smtp = 2
}

public sealed class ResendOrLogEmailSender(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<ResendOrLogEmailSender> logger) : IEmailSender
{
    public EmailDeliveryMode ResolveMode()
    {
        if (!string.IsNullOrWhiteSpace(configuration["Email:ResendApiKey"]))
        {
            return EmailDeliveryMode.Resend;
        }

        if (!string.IsNullOrWhiteSpace(configuration["Email:SmtpUsername"]) &&
            !string.IsNullOrWhiteSpace(configuration["Email:SmtpPassword"]))
        {
            return EmailDeliveryMode.Smtp;
        }

        return EmailDeliveryMode.DevLog;
    }

    public async Task SendAsync(
        string toEmail,
        AlertNotificationPayload payload,
        CancellationToken ct = default)
    {
        var html = BuildHtmlBody(payload);

        switch (ResolveMode())
        {
            case EmailDeliveryMode.Resend:
                await SendViaResendAsync(toEmail, payload, html, ct);
                break;
            case EmailDeliveryMode.Smtp:
                await SendViaSmtpAsync(toEmail, payload, html, ct);
                break;
            default:
                logger.LogInformation(
                    "[Email DevLog] To={ToEmail} | Subject={Title} | Body={Body} | Link={Url} | Unsubscribe={Unsub}",
                    toEmail, payload.Title, payload.Body, payload.AbsoluteUrl, payload.UnsubscribeUrl);
                break;
        }
    }

    private async Task SendViaResendAsync(
        string toEmail,
        AlertNotificationPayload payload,
        string html,
        CancellationToken ct)
    {
        var apiKey = configuration["Email:ResendApiKey"]!;
        var fromAddress = configuration["Email:FromAddress"] ?? "ScreenScout Lagos <alerts@screenscout.local>";

        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        var body = JsonSerializer.Serialize(new
        {
            from = fromAddress,
            to = new[] { toEmail },
            subject = payload.Title,
            html
        });

        req.Content = new StringContent(body, Encoding.UTF8, "application/json");
        try
        {
            using var resp = await httpClient.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                var err = await resp.Content.ReadAsStringAsync(ct);
                logger.LogWarning("Resend email delivery failed ({StatusCode}): {Error}", (int)resp.StatusCode, err);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Resend email delivery threw an exception.");
        }
    }

    private async Task SendViaSmtpAsync(
        string toEmail,
        AlertNotificationPayload payload,
        string html,
        CancellationToken ct)
    {
        var host = configuration["Email:SmtpHost"];
        if (string.IsNullOrWhiteSpace(host))
        {
            host = "smtp.gmail.com";
        }

        var port = configuration.GetValue("Email:SmtpPort", 587);
        var username = configuration["Email:SmtpUsername"]!.Trim();
        var password = configuration["Email:SmtpPassword"]!;
        var fromAddress = ResolveSmtpFromAddress(username);

        try
        {
            using var message = new MailMessage
            {
                From = fromAddress,
                Subject = payload.Title,
                Body = html,
                IsBodyHtml = true
            };
            message.To.Add(new MailAddress(toEmail));
            message.Headers.Add("List-Unsubscribe", $"<{payload.UnsubscribeUrl}>");

            using var client = new SmtpClient(host.Trim(), port)
            {
                EnableSsl = true,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(username, password),
                Timeout = 10_000
            };

            await client.SendMailAsync(message, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "SMTP email delivery via {Host}:{Port} failed.", host, port);
        }
    }

    public MailAddress ResolveSmtpFromAddress(string smtpUsername)
    {
        var explicitFrom = configuration["Email:SmtpFromAddress"];
        if (!string.IsNullOrWhiteSpace(explicitFrom) &&
            MailAddress.TryCreate(explicitFrom.Trim(), out var parsedExplicit))
        {
            return parsedExplicit;
        }

        return new MailAddress(smtpUsername, "ScreenScout Lagos");
    }

    public static string BuildHtmlBody(AlertNotificationPayload payload) =>
        $"""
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
}
