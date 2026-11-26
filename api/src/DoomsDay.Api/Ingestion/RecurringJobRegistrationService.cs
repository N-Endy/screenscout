using Hangfire;

namespace DoomsDay.Api.Ingestion;

/// <summary>
/// Registers Hangfire recurring ingestion jobs asynchronously after host startup
/// so transient database lock contention never blocks Kestrel readiness.
/// </summary>
public sealed class RecurringJobRegistrationService(
    IServiceProvider services,
    ILogger<RecurringJobRegistrationService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        for (var attempt = 1; attempt <= 5 && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                using var scope = services.CreateScope();
                var recurringJobs = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();
                IngestionJobs.RegisterRecurringJobs(recurringJobs);
                logger.LogInformation("Registered Hangfire recurring ingestion jobs.");
                return;
            }
            catch (Exception ex) when (attempt < 5)
            {
                logger.LogWarning(ex,
                    "Failed to register Hangfire recurring jobs on attempt {Attempt}; retrying in 5s.",
                    attempt);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
