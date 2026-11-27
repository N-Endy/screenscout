using DoomsDay.Api.Domain;
using DoomsDay.Api.Ingestion.Connectors;
using Microsoft.EntityFrameworkCore;

namespace DoomsDay.Api.Data;

public static class LagosSeedData
{
    public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        var lagos = await db.Cities.FirstOrDefaultAsync(c => c.Slug == "lagos", ct);
        if (lagos is null)
        {
            lagos = new City
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111101"),
                Slug = "lagos",
                Name = "Lagos",
                CountryCode = "NG",
                CurrencyCode = "NGN",
                TimezoneId = "Africa/Lagos",
                IsActive = true
            };
            db.Cities.Add(lagos);
            await db.SaveChangesAsync(ct);
        }

        var areaDefs = new (Guid Id, string Slug, string Name, double Lat, double Lng)[]
        {
            (Guid.Parse("22222222-2222-2222-2222-222222222201"), "vi-ikoyi", "Victoria Island & Ikoyi", 6.4281, 3.4219),
            (Guid.Parse("22222222-2222-2222-2222-222222222202"), "lekki-ajah", "Lekki & Ajah", 6.4474, 3.5416),
            (Guid.Parse("22222222-2222-2222-2222-222222222203"), "ikeja-maryland", "Ikeja & Maryland", 6.6018, 3.3515),
            (Guid.Parse("22222222-2222-2222-2222-222222222204"), "yaba-surulere", "Yaba & Surulere", 6.5095, 3.3669),
            (Guid.Parse("22222222-2222-2222-2222-222222222205"), "festac-mainland", "Festac & Mainland West", 6.4664, 3.2835)
        };

        var existingAreas = await db.Areas
            .Where(a => a.CityId == lagos.Id)
            .ToDictionaryAsync(a => a.Slug, ct);

        foreach (var def in areaDefs)
        {
            if (!existingAreas.ContainsKey(def.Slug))
            {
                var area = new Area
                {
                    Id = def.Id,
                    CityId = lagos.Id,
                    Slug = def.Slug,
                    Name = def.Name,
                    CenterLat = def.Lat,
                    CenterLng = def.Lng
                };
                db.Areas.Add(area);
                existingAreas[def.Slug] = area;
            }
        }
        await db.SaveChangesAsync(ct);

        var cinemaDefs = new (
            Guid Id,
            string Slug,
            string Name,
            string ChainName,
            string AreaSlug,
            string Address,
            double Lat,
            double Lng,
            string ConnectorKey,
            string? ExternalCinemaId,
            string BookingUrl,
            string? PromoNotes)[]
        {
            (Guid.Parse("33333333-3333-3333-3333-333333333301"), "filmhouse-imax-lekki", "Filmhouse IMAX Lekki", "Filmhouse", "lekki-ajah", "The Rock Drive, Lekki Phase 1, Lagos", 6.4375, 3.4573, "filmhouse", "lekki", "https://www.filmhouseng.com", "IMAX 2D ₦10,000 · Premium 2D ₦9,500 · Pop Wednesday ₦5,000"),
            (Guid.Parse("33333333-3333-3333-3333-333333333302"), "filmhouse-landmark-vi", "Filmhouse Landmark", "Filmhouse", "vi-ikoyi", "Plot 2 & 3, Water Corporation Drive, Victoria Island, Lagos", 6.4227, 3.4452, "filmhouse", "landmark", "https://www.filmhouseng.com", "MX4D ₦10,000 · Premium 2D ₦9,500 · Pop Wednesday ₦5,000"),
            (Guid.Parse("33333333-3333-3333-3333-333333333303"), "filmhouse-circle-mall", "Filmhouse Circle Mall", "Filmhouse", "lekki-ajah", "Circle Mall, Jakande, Lekki-Epe Expressway, Lagos", 6.4370, 3.5162, "filmhouse", "circle", "https://www.filmhouseng.com", "IMAX 2D ₦10,000 · Premium 2D ₦8,000 · Student/Corper Wed ₦4,500"),
            (Guid.Parse("33333333-3333-3333-3333-333333333304"), "filmhouse-surulere", "Filmhouse Surulere", "Filmhouse", "yaba-surulere", "Adeniran Ogunsanya Mall, Surulere, Lagos", 6.4979, 3.3589, "filmhouse", "surulere", "https://www.filmhouseng.com", "Standard ₦7,000 · Blockbuster ₦7,500 · Student/Corper Wed ₦5,000"),
            (Guid.Parse("33333333-3333-3333-3333-333333333305"), "silverbird-galleria-vi", "Silverbird Galleria", "Silverbird", "vi-ikoyi", "133 Ahmadu Bello Way, Victoria Island, Lagos", 6.4293, 3.4106, "silverbird", "galleria", "https://silverbirdcinemas.com/cinema/galleria/", null),
            (Guid.Parse("33333333-3333-3333-3333-333333333306"), "silverbird-ikeja", "Silverbird Ikeja City Mall", "Silverbird", "ikeja-maryland", "Ikeja City Mall, Obafemi Awolowo Way, Alausa, Ikeja, Lagos", 6.6143, 3.3581, "silverbird", "ikeja", "https://silverbirdcinemas.com/cinema/ikeja/", null),
            (Guid.Parse("33333333-3333-3333-3333-333333333307"), "genesis-maryland", "Genesis Cinemas Maryland", "Genesis", "ikeja-maryland", "Maryland Mall, 350 Ikorodu Road, Maryland, Lagos", 6.5750, 3.3672, "genesis", "maryland-mall-maryland", "https://genesiscinemas.com/maryland-mall-maryland/", null),
            (Guid.Parse("33333333-3333-3333-3333-333333333308"), "genesis-festac", "Genesis Cinemas Festival Mall", "Genesis", "festac-mainland", "Festival Mall, Amuwo Odofin, Festac Town, Lagos", 6.4648, 3.2836, "genesis", "festival-mall-festac-lagos", "https://genesiscinemas.com/festival-mall-festac-lagos/", null),
            (Guid.Parse("33333333-3333-3333-3333-333333333309"), "genesis-purple-lekki", "Genesis Cinemas Purple Lekki", "Genesis", "lekki-ajah", "Purple Lekki Mall, Freedom Way, Lekki Phase 1, Lagos", 6.4417, 3.4799, "genesis", "freedom-way-lekki", "https://genesiscinemas.com/freedom-way-lekki/", null),
            (Guid.Parse("33333333-3333-3333-3333-333333333310"), "viva-ikeja", "Viva Cinemas Ikeja", "Viva", "ikeja-maryland", "Jara Shopping Mall, 22 Simbiat Abiola Way, Ikeja, Lagos", 6.5976, 3.3464, "viva", null, "https://www.vivacinemas.com", null),
            (Guid.Parse("33333333-3333-3333-3333-333333333311"), "viva-palms-lekki", "Viva Cinemas The Palms", "Viva", "lekki-ajah", "The Palms Shopping Mall, Bisway Street, Maroko, Lekki, Lagos", 6.4357, 3.4508, "viva", null, "https://www.vivacinemas.com", null),
            (Guid.Parse("33333333-3333-3333-3333-333333333312"), "ebonylife-vi", "EbonyLife Cinemas", "EbonyLife", "vi-ikoyi", "EbonyLife Place, 1637 Ademola Adetokunbo Street, Victoria Island, Lagos", 6.4307, 3.4310, "ebonylife", null, "https://ebonylifeplace.com", null),
            (Guid.Parse("33333333-3333-3333-3333-333333333313"), "ozone-yaba", "Ozone Cinemas Yaba", "Ozone", "yaba-surulere", "E-Centre, 1-11 Commercial Avenue, Sabo, Yaba, Lagos", 6.5078, 3.3775, "reach_cinema", "ozo-a4239533", "https://ozone.reachcinema.io", null),
            (Guid.Parse("33333333-3333-3333-3333-333333333314"), "sky-sangotedo", "Sky Cinemas Sangotedo", "Sky", "lekki-ajah", "Sky Mall, Sangotedo, Lekki-Epe Expressway, Lagos", 6.4698, 3.6339, "reach_cinema", null, "https://skycinemas.reachcinema.io", null),
            (Guid.Parse("33333333-3333-3333-3333-333333333315"), "blue-pictures-onikan", "Blue Pictures Cinema", "Blue Pictures", "vi-ikoyi", "2nd Floor, Lagos City Mall, Onikan, Lagos Island, Lagos", 6.4470, 3.4018, "blue_pictures", null, "https://bluepicturesng.com", null)
        };

        var existingCinemas = await db.Cinemas
            .Where(c => c.CityId == lagos.Id)
            .ToDictionaryAsync(c => c.Slug, ct);

        foreach (var def in cinemaDefs)
        {
            if (existingCinemas.TryGetValue(def.Slug, out var existing))
            {
                if (existing.ExternalCinemaId is null && def.ExternalCinemaId is not null)
                {
                    existing.ExternalCinemaId = def.ExternalCinemaId;
                }
                if (existing.PromoNotes is null && def.PromoNotes is not null)
                {
                    existing.PromoNotes = FilmhousePriceParser.NormalizePromoSummary(def.PromoNotes);
                }
                else if (existing.PromoNotes is not null)
                {
                    var normalizedPromo = FilmhousePriceParser.NormalizePromoSummary(existing.PromoNotes);
                    if (!string.Equals(normalizedPromo, existing.PromoNotes, StringComparison.Ordinal))
                    {
                        existing.PromoNotes = normalizedPromo;
                    }
                }
                if (!string.Equals(existing.BookingBaseUrl, def.BookingUrl, StringComparison.OrdinalIgnoreCase))
                {
                    existing.BookingBaseUrl = def.BookingUrl;
                }
                continue;
            }

            db.Cinemas.Add(new Cinema
            {
                Id = def.Id,
                CityId = lagos.Id,
                AreaId = existingAreas[def.AreaSlug].Id,
                Slug = def.Slug,
                Name = def.Name,
                ChainName = def.ChainName,
                Address = def.Address,
                Latitude = def.Lat,
                Longitude = def.Lng,
                ConnectorKey = def.ConnectorKey,
                ExternalCinemaId = def.ExternalCinemaId,
                BookingBaseUrl = def.BookingUrl,
                PromoNotes = def.PromoNotes,
                IsActive = true
            });
        }

        await db.SaveChangesAsync(ct);

        // Backfill structured price tiers from published PromoNotes when a cinema has none yet
        var seedTime = DateTimeOffset.UtcNow;
        var lagosCinemas = await db.Cinemas
            .Include(c => c.PriceTiers)
            .Where(c => c.CityId == lagos.Id && c.PromoNotes != null)
            .ToListAsync(ct);

        var addedTiers = false;
        foreach (var cinema in lagosCinemas)
        {
            if (cinema.PriceTiers.Count > 0)
            {
                continue;
            }

            var parsed = FilmhousePriceParser.ParseTierSummary(cinema.PromoNotes);
            foreach (var tier in parsed)
            {
                db.CinemaPriceTiers.Add(new CinemaPriceTier
                {
                    Id = Guid.NewGuid(),
                    CinemaId = cinema.Id,
                    Format = tier.Format,
                    SeatTier = tier.SeatTier,
                    Label = tier.Label,
                    PriceKobo = tier.PriceKobo,
                    PriceKind = tier.PriceKind,
                    ConditionNote = tier.ConditionNote,
                    SourceUrl = cinema.ConnectorKey == "filmhouse"
                        ? FilmhousePriceParser.TicketPricesUrl
                        : cinema.BookingBaseUrl,
                    LastVerifiedAt = seedTime
                });
                addedTiers = true;
            }
        }

        if (addedTiers)
        {
            await db.SaveChangesAsync(ct);
        }

        // Seed featured upcoming blockbuster so users can set opening-night alerts before showtimes drop
        const string doomsdaySlug = "avengers-doomsday";
        var doomsday = await db.Movies.FirstOrDefaultAsync(m => m.Slug == doomsdaySlug, ct);
        if (doomsday is null)
        {
            db.Movies.Add(new Movie
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444401"),
                Slug = doomsdaySlug,
                Title = "Avengers: Doomsday",
                NormalizedTitle = "avengers doomsday",
                ReleaseDate = new DateOnly(2026, 12, 18),
                IsFeatured = true,
                CreatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync(ct);
        }
        else if (!doomsday.IsFeatured)
        {
            doomsday.IsFeatured = true;
            await db.SaveChangesAsync(ct);
        }
    }
}
