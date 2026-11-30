using System.Threading.RateLimiting;
using DoomsDay.Api.Alerts;
using DoomsDay.Api.Data;
using DoomsDay.Api.Ingestion;
using DoomsDay.Api.Ingestion.Connectors;
using DoomsDay.Api.Services;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

if (builder.Environment.IsProduction())
{
    builder.Logging.ClearProviders();
    builder.Logging.AddJsonConsole();
}

var useInMemoryForTests = builder.Configuration.GetValue<bool>("Testing:UseInMemoryDatabase");
var connectionString = useInMemoryForTests
    ? null
    : ConnectionStringHelper.ResolveConnectionString(builder.Configuration);
var enableHangfire = builder.Configuration.GetValue("Hangfire:Enabled", true)
    && !useInMemoryForTests
    && !string.IsNullOrWhiteSpace(connectionString);

builder.Services.AddControllers();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});
builder.Services.AddProblemDetails();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<CacheVersionTracker>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("public-read", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 120,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.AddPolicy("report", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0
            }));

    options.AddPolicy("alerts", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 15,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0
            }));
});

builder.Services.AddHttpClient<PoliteHttpFetcher>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddHttpClient<IEmailSender, ResendOrLogEmailSender>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddSingleton<IWebPushSender, VapidWebPushSender>();
builder.Services.AddScoped<AlertEvaluator>();
builder.Services.AddScoped<AlertDispatchJob>();

builder.Services.AddScoped<ICinemaConnector, GenesisConnector>();
builder.Services.AddScoped<ICinemaConnector, SilverbirdConnector>();
builder.Services.AddScoped<ICinemaConnector, BluePicturesConnector>();
builder.Services.AddScoped<FilmhousePriceSyncJob>();
builder.Services.AddScoped<DatabaseRetentionPruner>();
builder.Services.AddScoped<IngestionRunner>();
builder.Services.AddScoped<IngestionJobs>();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:3000"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("WebFrontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

if (!useInMemoryForTests)
{
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "Database connection string must be configured via ConnectionStrings:DefaultConnection, DATABASE_PUBLIC_URL, or DATABASE_URL.");
    }

    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(connectionString));
}

if (enableHangfire)
{
    builder.Services.AddHangfire(config =>
        config.SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(
                options => options.UseNpgsqlConnection(connectionString),
                new PostgreSqlStorageOptions
                {
                    DistributedLockTimeout = TimeSpan.FromSeconds(15),
                    QueuePollInterval = TimeSpan.FromMinutes(1),
                    JobExpirationCheckInterval = TimeSpan.FromHours(6),
                    CountersAggregateInterval = TimeSpan.FromMinutes(15)
                }));

    builder.Services.AddHangfireServer(options =>
    {
        options.WorkerCount = builder.Configuration.GetValue("Hangfire:WorkerCount", 1);
        options.SchedulePollingInterval = TimeSpan.FromMinutes(1);
    });

    builder.Services.AddHostedService<RecurringJobRegistrationService>();
}

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

app.UseCors("WebFrontend");
app.UseResponseCompression();
app.UseRateLimiter();
app.MapControllers();

if (app.Configuration.GetValue("Database:AutoMigrateAndSeed", false))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsRelational())
    {
        await db.Database.MigrateAsync();
    }
    await LagosSeedData.SeedAsync(db);
}

app.Run();

public partial class Program;
