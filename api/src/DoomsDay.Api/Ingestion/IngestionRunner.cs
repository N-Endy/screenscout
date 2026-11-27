using System.Diagnostics;
using DoomsDay.Api.Alerts;
using DoomsDay.Api.Data;
using DoomsDay.Api.Domain;
using DoomsDay.Api.Services;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace DoomsDay.Api.Ingestion;

public sealed class IngestionRunner(
    AppDbContext db,
    IEnumerable<ICinemaConnector> connectors,
    TimeProvider timeProvider,
    ILogger<IngestionRunner> logger,
    CacheVersionTracker? cacheVersion = null,
    AlertEvaluator? alertEvaluator = null,
    IBackgroundJobClient? backgroundJobs = null)
{
    public async Task<IReadOnlyList<IngestionRunSummary>> RunConnectorAsync(
        string connectorKey,
        string? cinemaSlug = null,
        CancellationToken ct = default)
    {
        var connector = connectors.FirstOrDefault(c =>
            string.Equals(c.ConnectorKey, connectorKey, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"No connector registered for key '{connectorKey}'.");

        var query = db.Cinemas
            .Include(c => c.City)
            .Include(c => c.Area)
            .Where(c => c.IsActive && c.ConnectorKey == connector.ConnectorKey);

        if (!string.IsNullOrWhiteSpace(cinemaSlug))
        {
            var normalizedSlug = cinemaSlug.Trim().ToLowerInvariant();
            query = query.Where(c => c.Slug == normalizedSlug);
        }

        var cinemas = await query.OrderBy(c => c.Name).ToListAsync(ct);
        var summaries = new List<IngestionRunSummary>(cinemas.Count);

        for (var i = 0; i < cinemas.Count; i++)
        {
            if (i > 0)
            {
                // Polite jittered inter-branch spacing
                await Task.Delay(TimeSpan.FromMilliseconds(Random.Shared.Next(1200, 2201)), ct);
            }

            var summary = await RunSingleCinemaAsync(connector, cinemas[i], ct);
            summaries.Add(summary);
        }

        return summaries;
    }

    private async Task<IngestionRunSummary> RunSingleCinemaAsync(
        ICinemaConnector connector,
        Cinema cinema,
        CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var startedAt = timeProvider.GetUtcNow();

        var previousSuccessStart = await db.ScrapeRuns
            .Where(r => r.CinemaId == cinema.Id && r.ConnectorKey == connector.ConnectorKey && r.Status == ScrapeStatus.Succeeded)
            .OrderByDescending(r => r.StartedAt)
            .Select(r => (DateTimeOffset?)r.StartedAt)
            .FirstOrDefaultAsync(ct);

        var run = new ScrapeRun
        {
            Id = Guid.NewGuid(),
            ConnectorKey = connector.ConnectorKey,
            CinemaId = cinema.Id,
            StartedAt = startedAt,
            Status = ScrapeStatus.Running
        };
        db.ScrapeRuns.Add(run);
        await db.SaveChangesAsync(ct);

        try
        {
            var target = new CinemaTarget(
                cinema.Id,
                cinema.Slug,
                cinema.Name,
                cinema.BookingBaseUrl,
                cinema.ExternalCinemaId,
                cinema.City.TimezoneId);

            var scraped = await connector.FetchShowtimesAsync(target, ct);
            var now = timeProvider.GetUtcNow();

            var (updated, deactivated, changeEvents) = await UpsertShowtimesAsync(
                cinema,
                connector.ConnectorKey,
                scraped,
                now,
                previousSuccessStart,
                ct);

            sw.Stop();
            run.FinishedAt = now;
            run.Status = ScrapeStatus.Succeeded;
            run.ItemsFound = scraped.Count;
            run.ItemsUpdated = updated;
            run.DurationMs = (int)sw.ElapsedMilliseconds;

            cinema.LastScrapedAt = now;
            cinema.LastScrapeStatus = ScrapeStatus.Succeeded;

            await SyncConnectorPriceTiersAsync(cinema, connector.ConnectorKey, scraped, now, ct);

            await db.SaveChangesAsync(ct);
            cacheVersion?.Bump();

            if (changeEvents.Count > 0)
            {
                if (backgroundJobs is not null)
                {
                    backgroundJobs.Enqueue<AlertDispatchJob>(job =>
                        job.ProcessEventsAsync(changeEvents, CancellationToken.None));
                }
                else if (alertEvaluator is not null)
                {
                    await alertEvaluator.ProcessEventsAsync(changeEvents, ct);
                }
            }

            logger.LogInformation(
                "Ingested {ConnectorKey}/{CinemaSlug}: found={Found}, updated={Updated}, deactivated={Deactivated} in {DurationMs}ms",
                connector.ConnectorKey, cinema.Slug, scraped.Count, updated, deactivated, run.DurationMs);

            return new IngestionRunSummary(
                connector.ConnectorKey,
                cinema.Id,
                cinema.Slug,
                ScrapeStatus.Succeeded,
                scraped.Count,
                updated,
                deactivated,
                run.DurationMs ?? 0,
                null);
        }
        catch (Exception ex)
        {
            sw.Stop();
            var finishedAt = timeProvider.GetUtcNow();
            var status = ex is ScrapeBlockedException ? ScrapeStatus.Blocked : ScrapeStatus.Failed;

            run.FinishedAt = finishedAt;
            run.Status = status;
            run.ErrorMessage = ex.Message.Length > 1900 ? ex.Message[..1900] : ex.Message;
            run.DurationMs = (int)sw.ElapsedMilliseconds;

            cinema.LastScrapedAt = finishedAt;
            cinema.LastScrapeStatus = status;

            await db.SaveChangesAsync(ct);

            logger.LogWarning(ex, "Ingestion {Status} for {ConnectorKey}/{CinemaSlug}",
                status, connector.ConnectorKey, cinema.Slug);

            return new IngestionRunSummary(
                connector.ConnectorKey,
                cinema.Id,
                cinema.Slug,
                status,
                0,
                0,
                0,
                run.DurationMs ?? 0,
                run.ErrorMessage);
        }
    }

    private async Task<(int Updated, int Deactivated, List<ShowtimeChangeEvent> ChangeEvents)> UpsertShowtimesAsync(
        Cinema cinema,
        string sourceKey,
        IReadOnlyList<ScrapedShowtime> scraped,
        DateTimeOffset now,
        DateTimeOffset? previousSuccessStart,
        CancellationToken ct)
    {
        var updatedCount = 0;
        var changeEvents = new List<ShowtimeChangeEvent>();

        // Preload existing movies & aliases for fast resolution
        var aliases = await db.MovieAliases
            .Include(a => a.Movie)
            .Where(a => a.SourceKey == sourceKey)
            .ToDictionaryAsync(a => a.RawTitle, a => a.Movie, StringComparer.OrdinalIgnoreCase, ct);

        var moviesByNormalized = await db.Movies
            .ToDictionaryAsync(m => m.NormalizedTitle, m => m, StringComparer.OrdinalIgnoreCase, ct);

        var moviesBySlug = moviesByNormalized.Values
            .ToDictionary(m => m.Slug, m => m, StringComparer.OrdinalIgnoreCase);

        // Preload existing showtimes for this cinema & source
        var existingShowtimes = await db.Showtimes
            .Where(s => s.CinemaId == cinema.Id && s.SourceKey == sourceKey)
            .ToListAsync(ct);

        var byExternalId = existingShowtimes
            .Where(s => !string.IsNullOrWhiteSpace(s.ExternalShowtimeId))
            .GroupBy(s => s.ExternalShowtimeId!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var byComposite = existingShowtimes
            .GroupBy(s => CompositeKey(s.MovieId, s.StartsAtUtc, s.Format, s.SeatTier))
            .ToDictionary(g => g.Key, g => g.First());

        var touchedShowtimeIds = new HashSet<Guid>();

        foreach (var item in scraped)
        {
            var rawTitle = item.MovieTitle.Trim();
            if (string.IsNullOrWhiteSpace(rawTitle))
            {
                continue;
            }

            var norm = MovieTitleNormalizer.Parse(rawTitle);
            if (string.IsNullOrWhiteSpace(norm.Slug))
            {
                continue;
            }

            var format = !string.IsNullOrWhiteSpace(item.Format)
                ? item.Format.Trim()
                : norm.DetectedFormat ?? "2D";
            var seatTier = !string.IsNullOrWhiteSpace(item.SeatTier)
                ? item.SeatTier.Trim()
                : norm.DetectedSeatTier;

            var normalizedItem = item with { Format = format, SeatTier = seatTier };

            if (!aliases.TryGetValue(rawTitle, out var movie))
            {
                if (!moviesByNormalized.TryGetValue(norm.NormalizedTitle, out movie) &&
                    !moviesBySlug.TryGetValue(norm.Slug, out movie))
                {
                    movie = new Movie
                    {
                        Id = Guid.NewGuid(),
                        Slug = norm.Slug,
                        Title = norm.CanonicalTitle,
                        NormalizedTitle = norm.NormalizedTitle,
                        PosterUrl = normalizedItem.PosterUrl,
                        RuntimeMinutes = normalizedItem.RuntimeMinutes,
                        CreatedAt = now
                    };
                    db.Movies.Add(movie);
                    moviesByNormalized[movie.NormalizedTitle] = movie;
                    moviesBySlug[movie.Slug] = movie;
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(movie.PosterUrl) && !string.IsNullOrWhiteSpace(normalizedItem.PosterUrl))
                    {
                        movie.PosterUrl = normalizedItem.PosterUrl;
                    }
                    if (movie.RuntimeMinutes is null && normalizedItem.RuntimeMinutes is not null)
                    {
                        movie.RuntimeMinutes = normalizedItem.RuntimeMinutes;
                    }
                }

                var alias = new MovieAlias
                {
                    Id = Guid.NewGuid(),
                    MovieId = movie.Id,
                    SourceKey = sourceKey,
                    RawTitle = rawTitle
                };
                db.MovieAliases.Add(alias);
                aliases[rawTitle] = movie;
            }

            var hash = ShowtimeHasher.ComputePayloadHash(normalizedItem);
            Showtime? existing = null;

            if (!string.IsNullOrWhiteSpace(normalizedItem.ExternalShowtimeId))
            {
                byExternalId.TryGetValue(normalizedItem.ExternalShowtimeId, out existing);
            }

            existing ??= byComposite.GetValueOrDefault(
                CompositeKey(movie.Id, normalizedItem.StartsAtUtc, normalizedItem.Format, normalizedItem.SeatTier));

            if (existing is null)
            {
                var created = new Showtime
                {
                    Id = Guid.NewGuid(),
                    CinemaId = cinema.Id,
                    MovieId = movie.Id,
                    StartsAtUtc = normalizedItem.StartsAtUtc.ToUniversalTime(),
                    Format = normalizedItem.Format,
                    SeatTier = normalizedItem.SeatTier,
                    PriceKobo = normalizedItem.PriceKobo,
                    PriceKind = normalizedItem.PriceKind,
                    AvailabilityStatus = normalizedItem.AvailabilityStatus,
                    BookingUrl = normalizedItem.BookingUrl,
                    SourceKey = sourceKey,
                    SourceUrl = normalizedItem.SourceUrl,
                    ExternalShowtimeId = normalizedItem.ExternalShowtimeId,
                    PayloadHash = hash,
                    FirstSeenAt = now,
                    LastVerifiedAt = now,
                    IsActive = true
                };
                db.Showtimes.Add(created);
                db.PriceSnapshots.Add(new PriceSnapshot
                {
                    Id = Guid.NewGuid(),
                    ShowtimeId = created.Id,
                    PriceKobo = created.PriceKobo,
                    PriceKind = created.PriceKind,
                    AvailabilityStatus = created.AvailabilityStatus,
                    CapturedAt = now
                });

                byComposite[CompositeKey(created.MovieId, created.StartsAtUtc, created.Format, created.SeatTier)] = created;
                if (!string.IsNullOrWhiteSpace(created.ExternalShowtimeId))
                {
                    byExternalId[created.ExternalShowtimeId] = created;
                }
                touchedShowtimeIds.Add(created.Id);
                updatedCount++;

                if (created.AvailabilityStatus != AvailabilityStatus.SoldOut && created.StartsAtUtc > now)
                {
                    changeEvents.Add(new ShowtimeChangeEvent(
                        created.Id,
                        cinema.Id,
                        cinema.AreaId,
                        cinema.CityId,
                        movie.Id,
                        movie.Slug,
                        movie.Title,
                        cinema.Name,
                        cinema.Area?.Name ?? string.Empty,
                        created.StartsAtUtc,
                        created.Format,
                        created.PriceKobo,
                        created.AvailabilityStatus,
                        ShowtimeChangeKind.NewShowtime));
                }
            }
            else
            {
                touchedShowtimeIds.Add(existing.Id);

                if (existing.PayloadHash != hash || !existing.IsActive)
                {
                    var prevAvailability = existing.AvailabilityStatus;
                    var prevPrice = existing.PriceKobo;

                    existing.MovieId = movie.Id;
                    existing.StartsAtUtc = normalizedItem.StartsAtUtc.ToUniversalTime();
                    existing.Format = normalizedItem.Format;
                    existing.SeatTier = normalizedItem.SeatTier;
                    existing.PriceKobo = normalizedItem.PriceKobo;
                    existing.PriceKind = normalizedItem.PriceKind;
                    existing.AvailabilityStatus = normalizedItem.AvailabilityStatus;
                    existing.BookingUrl = normalizedItem.BookingUrl;
                    existing.SourceUrl = normalizedItem.SourceUrl;
                    existing.ExternalShowtimeId = normalizedItem.ExternalShowtimeId ?? existing.ExternalShowtimeId;
                    existing.PayloadHash = hash;
                    existing.IsActive = true;
                    existing.LastVerifiedAt = now;

                    db.PriceSnapshots.Add(new PriceSnapshot
                    {
                        Id = Guid.NewGuid(),
                        ShowtimeId = existing.Id,
                        PriceKobo = existing.PriceKobo,
                        PriceKind = existing.PriceKind,
                        AvailabilityStatus = existing.AvailabilityStatus,
                        CapturedAt = now
                    });

                    if (existing.StartsAtUtc > now && existing.AvailabilityStatus != AvailabilityStatus.SoldOut)
                    {
                        if (prevAvailability == AvailabilityStatus.SoldOut)
                        {
                            changeEvents.Add(new ShowtimeChangeEvent(
                                existing.Id, cinema.Id, cinema.AreaId, cinema.CityId,
                                movie.Id, movie.Slug, movie.Title, cinema.Name, cinema.Area?.Name ?? string.Empty,
                                existing.StartsAtUtc, existing.Format, existing.PriceKobo,
                                existing.AvailabilityStatus, ShowtimeChangeKind.Reopened));
                        }
                        else if (prevPrice is int oldKobo && existing.PriceKobo is int newKobo && newKobo < oldKobo)
                        {
                            changeEvents.Add(new ShowtimeChangeEvent(
                                existing.Id, cinema.Id, cinema.AreaId, cinema.CityId,
                                movie.Id, movie.Slug, movie.Title, cinema.Name, cinema.Area?.Name ?? string.Empty,
                                existing.StartsAtUtc, existing.Format, existing.PriceKobo,
                                existing.AvailabilityStatus, ShowtimeChangeKind.PriceDrop));
                        }
                    }

                    updatedCount++;
                }
                else
                {
                    existing.LastVerifiedAt = now;
                }
            }
        }

        // Deactivate future showtimes absent across 2 consecutive successful runs
        var deactivatedCount = 0;
        if (previousSuccessStart is DateTimeOffset prevStart)
        {
            foreach (var showtime in existingShowtimes)
            {
                if (showtime.IsActive &&
                    showtime.StartsAtUtc > now &&
                    !touchedShowtimeIds.Contains(showtime.Id) &&
                    showtime.LastVerifiedAt < prevStart)
                {
                    showtime.IsActive = false;
                    deactivatedCount++;
                }
            }
        }

        return (updatedCount, deactivatedCount, changeEvents);
    }

    private async Task SyncConnectorPriceTiersAsync(
        Cinema cinema,
        string connectorKey,
        IReadOnlyList<ScrapedShowtime> scraped,
        DateTimeOffset now,
        CancellationToken ct)
    {
        var pricedGroups = scraped
            .Where(s => s.PriceKobo is > 0)
            .GroupBy(s => (
                Format: string.IsNullOrWhiteSpace(s.Format) ? "2D" : s.Format.Trim(),
                SeatTier: ExperienceHelper.NormalizeSeatTier(s.Format, s.SeatTier)))
            .Select(g => new
            {
                g.Key.Format,
                g.Key.SeatTier,
                PriceKobo = g.Min(x => x.PriceKobo!.Value),
                PriceKind = g.First().PriceKind,
                SourceUrl = g.First().BookingUrl
            })
            .ToList();

        if (pricedGroups.Count == 0)
        {
            return;
        }

        var existingTiers = await db.CinemaPriceTiers
            .Where(t => t.CinemaId == cinema.Id)
            .ToListAsync(ct);
        db.CinemaPriceTiers.RemoveRange(existingTiers);

        foreach (var pg in pricedGroups)
        {
            var label = string.IsNullOrWhiteSpace(pg.SeatTier)
                ? $"{pg.Format} Ticket"
                : $"{pg.SeatTier} ({pg.Format})";

            db.CinemaPriceTiers.Add(new CinemaPriceTier
            {
                Id = Guid.NewGuid(),
                CinemaId = cinema.Id,
                Format = pg.Format,
                SeatTier = pg.SeatTier,
                Label = label,
                PriceKobo = pg.PriceKobo,
                PriceKind = pg.PriceKind,
                ConditionNote = connectorKey == "blue_pictures" ? "Standard screening rate" : null,
                SourceUrl = pg.SourceUrl,
                LastVerifiedAt = now
            });
        }
    }

    private static string CompositeKey(Guid movieId, DateTimeOffset startsAtUtc, string format, string? seatTier) =>
        $"{movieId:N}|{startsAtUtc.ToUniversalTime():O}|{format.Trim().ToUpperInvariant()}|{(seatTier ?? string.Empty).Trim().ToUpperInvariant()}";
}
