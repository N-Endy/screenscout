using DoomsDay.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace DoomsDay.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<City> Cities => Set<City>();
    public DbSet<Area> Areas => Set<Area>();
    public DbSet<Cinema> Cinemas => Set<Cinema>();
    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<MovieAlias> MovieAliases => Set<MovieAlias>();
    public DbSet<Showtime> Showtimes => Set<Showtime>();
    public DbSet<PriceSnapshot> PriceSnapshots => Set<PriceSnapshot>();
    public DbSet<ScrapeRun> ScrapeRuns => Set<ScrapeRun>();
    public DbSet<CinemaPriceTier> CinemaPriceTiers => Set<CinemaPriceTier>();
    public DbSet<AlertSubscription> AlertSubscriptions => Set<AlertSubscription>();
    public DbSet<UserReport> UserReports => Set<UserReport>();
    public DbSet<OutboundClick> OutboundClicks => Set<OutboundClick>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<City>(e =>
        {
            e.ToTable("cities");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Slug).HasMaxLength(64);
            e.Property(x => x.Name).HasMaxLength(128);
            e.Property(x => x.CountryCode).HasMaxLength(8);
            e.Property(x => x.CurrencyCode).HasMaxLength(8);
            e.Property(x => x.TimezoneId).HasMaxLength(64);
        });

        modelBuilder.Entity<Area>(e =>
        {
            e.ToTable("areas");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CityId, x.Slug }).IsUnique();
            e.Property(x => x.Slug).HasMaxLength(64);
            e.Property(x => x.Name).HasMaxLength(128);
            e.HasOne(x => x.City)
                .WithMany(c => c.Areas)
                .HasForeignKey(x => x.CityId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Cinema>(e =>
        {
            e.ToTable("cinemas");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => new { x.CityId, x.IsActive });
            e.Property(x => x.Slug).HasMaxLength(128);
            e.Property(x => x.Name).HasMaxLength(160);
            e.Property(x => x.ChainName).HasMaxLength(80);
            e.Property(x => x.Address).HasMaxLength(300);
            e.Property(x => x.ConnectorKey).HasMaxLength(64);
            e.Property(x => x.ExternalCinemaId).HasMaxLength(128);
            e.Property(x => x.BookingBaseUrl).HasMaxLength(500);
            e.Property(x => x.PromoNotes).HasMaxLength(500);
            e.Property(x => x.LastScrapeStatus).HasConversion<string>().HasMaxLength(32);

            e.HasOne(x => x.City)
                .WithMany(c => c.Cinemas)
                .HasForeignKey(x => x.CityId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Area)
                .WithMany(a => a.Cinemas)
                .HasForeignKey(x => x.AreaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Movie>(e =>
        {
            e.ToTable("movies");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => x.NormalizedTitle);
            e.Property(x => x.Slug).HasMaxLength(160);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.NormalizedTitle).HasMaxLength(200);
            e.Property(x => x.Rating).HasMaxLength(32);
            e.Property(x => x.PosterUrl).HasMaxLength(500);
        });

        modelBuilder.Entity<MovieAlias>(e =>
        {
            e.ToTable("movie_aliases");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.SourceKey, x.RawTitle }).IsUnique();
            e.Property(x => x.SourceKey).HasMaxLength(64);
            e.Property(x => x.RawTitle).HasMaxLength(240);
            e.HasOne(x => x.Movie)
                .WithMany(m => m.Aliases)
                .HasForeignKey(x => x.MovieId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Showtime>(e =>
        {
            e.ToTable("showtimes");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CinemaId, x.StartsAtUtc, x.IsActive });
            e.HasIndex(x => new { x.MovieId, x.StartsAtUtc, x.IsActive });
            e.HasIndex(x => new { x.StartsAtUtc, x.PriceKobo });
            e.Property(x => x.Format).HasMaxLength(32);
            e.Property(x => x.SeatTier).HasMaxLength(64);
            e.Property(x => x.PriceKind).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.AvailabilityStatus).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.BookingUrl).HasMaxLength(1000);
            e.Property(x => x.SourceKey).HasMaxLength(64);
            e.Property(x => x.SourceUrl).HasMaxLength(1000);
            e.Property(x => x.ExternalShowtimeId).HasMaxLength(128);
            e.Property(x => x.PayloadHash).HasMaxLength(64);

            e.HasOne(x => x.Cinema)
                .WithMany(c => c.Showtimes)
                .HasForeignKey(x => x.CinemaId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Movie)
                .WithMany(m => m.Showtimes)
                .HasForeignKey(x => x.MovieId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PriceSnapshot>(e =>
        {
            e.ToTable("price_snapshots");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.ShowtimeId, x.CapturedAt });
            e.Property(x => x.PriceKind).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.AvailabilityStatus).HasConversion<string>().HasMaxLength(32);
            e.HasOne(x => x.Showtime)
                .WithMany(s => s.PriceSnapshots)
                .HasForeignKey(x => x.ShowtimeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ScrapeRun>(e =>
        {
            e.ToTable("scrape_runs");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.ConnectorKey, x.StartedAt });
            e.Property(x => x.ConnectorKey).HasMaxLength(64);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.ErrorMessage).HasMaxLength(2000);
            e.HasOne(x => x.Cinema)
                .WithMany(c => c.ScrapeRuns)
                .HasForeignKey(x => x.CinemaId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<CinemaPriceTier>(e =>
        {
            e.ToTable("cinema_price_tiers");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.CinemaId, x.Format });
            e.Property(x => x.Format).HasMaxLength(32);
            e.Property(x => x.SeatTier).HasMaxLength(64);
            e.Property(x => x.Label).HasMaxLength(128);
            e.Property(x => x.ConditionNote).HasMaxLength(128);
            e.Property(x => x.SourceUrl).HasMaxLength(1000);
            e.Property(x => x.PriceKind).HasConversion<string>().HasMaxLength(32);

            e.HasOne(x => x.Cinema)
                .WithMany(c => c.PriceTiers)
                .HasForeignKey(x => x.CinemaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AlertSubscription>(e =>
        {
            e.ToTable("alert_subscriptions");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.UnsubscribeToken).IsUnique();
            e.HasIndex(x => new { x.MovieId, x.IsActive });
            e.Property(x => x.Channel).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Email).HasMaxLength(256);
            e.Property(x => x.PushEndpoint).HasMaxLength(1000);
            e.Property(x => x.PushP256dh).HasMaxLength(256);
            e.Property(x => x.PushAuth).HasMaxLength(256);
            e.Property(x => x.UnsubscribeToken).HasMaxLength(128);

            e.HasOne(x => x.City)
                .WithMany()
                .HasForeignKey(x => x.CityId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Movie)
                .WithMany()
                .HasForeignKey(x => x.MovieId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Cinema)
                .WithMany()
                .HasForeignKey(x => x.CinemaId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(x => x.Area)
                .WithMany()
                .HasForeignKey(x => x.AreaId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<UserReport>(e =>
        {
            e.ToTable("user_reports");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.ShowtimeId, x.CreatedAt });
            e.Property(x => x.ReportType).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.Note).HasMaxLength(500);
            e.Property(x => x.ReporterIpHash).HasMaxLength(64);
            e.HasOne(x => x.Showtime)
                .WithMany(s => s.Reports)
                .HasForeignKey(x => x.ShowtimeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OutboundClick>(e =>
        {
            e.ToTable("outbound_clicks");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.ShowtimeId, x.CreatedAt });
            e.Property(x => x.ReferrerPage).HasMaxLength(500);
            e.HasOne(x => x.Showtime)
                .WithMany()
                .HasForeignKey(x => x.ShowtimeId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
