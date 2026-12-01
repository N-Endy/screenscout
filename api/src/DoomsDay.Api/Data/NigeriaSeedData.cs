using DoomsDay.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace DoomsDay.Api.Data;

/// <summary>
/// Idempotently seeds additional Nigerian cities (Abuja, Port Harcourt, Ibadan),
/// their areas, and verified cinema branches.
/// </summary>
public static class NigeriaSeedData
{
    public static async Task SeedAdditionalCitiesAsync(AppDbContext db, CancellationToken ct = default)
    {
        var cityDefs = new (Guid Id, string Slug, string Name, double Lat, double Lng)[]
        {
            (Guid.Parse("11111111-1111-1111-1111-111111111102"), "abuja", "Abuja", 9.0765, 7.3986),
            (Guid.Parse("11111111-1111-1111-1111-111111111103"), "port-harcourt", "Port Harcourt", 4.8156, 7.0498),
            (Guid.Parse("11111111-1111-1111-1111-111111111104"), "ibadan", "Ibadan", 7.3775, 3.9470)
        };

        var existingCities = await db.Cities.ToDictionaryAsync(c => c.Slug, ct);
        foreach (var def in cityDefs)
        {
            if (!existingCities.ContainsKey(def.Slug))
            {
                var city = new City
                {
                    Id = def.Id,
                    Slug = def.Slug,
                    Name = def.Name,
                    CountryCode = "NG",
                    CurrencyCode = "NGN",
                    TimezoneId = "Africa/Lagos",
                    IsActive = true
                };
                db.Cities.Add(city);
                existingCities[def.Slug] = city;
            }
        }
        await db.SaveChangesAsync(ct);

        var areaDefs = new (Guid Id, string CitySlug, string Slug, string Name, double Lat, double Lng)[]
        {
            (Guid.Parse("22222222-2222-2222-2222-222222222206"), "abuja", "cbd-wuse", "Central Area & Wuse", 9.0579, 7.4951),
            (Guid.Parse("22222222-2222-2222-2222-222222222207"), "abuja", "jabi-utako", "Jabi & Utako", 9.0643, 7.4234),
            (Guid.Parse("22222222-2222-2222-2222-222222222208"), "port-harcourt", "gra-tombia", "New GRA & Tombia", 4.8242, 7.0014),
            (Guid.Parse("22222222-2222-2222-2222-222222222209"), "port-harcourt", "rumuola-trans-amadi", "Old GRA & Trans-Amadi", 4.8050, 7.0220),
            (Guid.Parse("22222222-2222-2222-2222-222222222210"), "ibadan", "dugbe-ring-road", "Dugbe & Ring Road", 7.3878, 3.8794),
            (Guid.Parse("22222222-2222-2222-2222-222222222211"), "ibadan", "bodija-samonda", "Samonda & Bodija", 7.4294, 3.9022)
        };

        var existingAreas = await db.Areas.ToDictionaryAsync(a => a.Slug, ct);
        foreach (var def in areaDefs)
        {
            if (!existingAreas.ContainsKey(def.Slug))
            {
                var area = new Area
                {
                    Id = def.Id,
                    CityId = existingCities[def.CitySlug].Id,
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
            string CitySlug,
            string Slug,
            string Name,
            string ChainName,
            string AreaSlug,
            string Address,
            double Lat,
            double Lng,
            string ConnectorKey,
            string? ExternalCinemaId,
            string BookingUrl)[]
        {
            (Guid.Parse("33333333-3333-3333-3333-333333333316"), "abuja", "silverbird-sec-abuja", "Silverbird Entertainment Centre Abuja", "Silverbird", "cbd-wuse", "Plot 1161 Memorial Drive, Central Business District, Abuja", 9.0485, 7.4926, "silverbird", "sec-abuja", "https://silverbirdcinemas.com/cinema/sec-abuja/"),
            (Guid.Parse("33333333-3333-3333-3333-333333333317"), "abuja", "silverbird-jabi-abuja", "Silverbird Jabi Lake Mall", "Silverbird", "jabi-utako", "Jabi Lake Mall, Bala Sokoto Way, Jabi, Abuja", 9.0695, 7.4244, "silverbird", "jabi", "https://silverbirdcinemas.com/cinema/jabi/"),
            (Guid.Parse("33333333-3333-3333-3333-333333333318"), "abuja", "genesis-ceddi-abuja", "Genesis Cinemas Ceddi Plaza", "Genesis", "cbd-wuse", "Ceddi Plaza, 264 Tafawa Balewa Way, Central Business District, Abuja", 9.0537, 7.4932, "genesis", "ceddi-plaza-abuja", "https://genesiscinemas.com/ceddi-plaza-abuja/"),
            (Guid.Parse("33333333-3333-3333-3333-333333333319"), "port-harcourt", "genesis-port-harcourt", "Genesis Cinemas Port Harcourt", "Genesis", "gra-tombia", "Genesis Centre, 39 Tombia Extension, GRA Phase 2, Port Harcourt", 4.8246, 6.9994, "genesis", "genesis-center-port-harcourt", "https://genesiscinemas.com/genesis-center-port-harcourt/"),
            (Guid.Parse("33333333-3333-3333-3333-333333333320"), "port-harcourt", "filmhouse-port-harcourt", "Filmhouse Cinemas Port Harcourt", "Filmhouse", "rumuola-trans-amadi", "Port Harcourt Mall, 1 Azikiwe Road, Old GRA, Port Harcourt", 4.7788, 7.0124, "filmhouse", null, "https://www.filmhouseng.com"),
            (Guid.Parse("33333333-3333-3333-3333-333333333321"), "ibadan", "filmhouse-dugbe-ibadan", "Filmhouse Cinemas Dugbe", "Filmhouse", "dugbe-ring-road", "Heritage Mall, Cocoa House Complex, Dugbe, Ibadan", 7.3894, 3.8787, "filmhouse", "dugbe", "https://www.filmhouseng.com"),
            (Guid.Parse("33333333-3333-3333-3333-333333333322"), "ibadan", "filmhouse-samonda-ibadan", "Filmhouse Cinemas Samonda", "Filmhouse", "bodija-samonda", "Ventura Mall, Samonda, Sango-UI Road, Ibadan", 7.4285, 3.9016, "filmhouse", "samonda", "https://www.filmhouseng.com"),
            (Guid.Parse("33333333-3333-3333-3333-333333333323"), "ibadan", "viva-palms-ibadan", "Viva Cinemas The Palms Ibadan", "Viva", "dugbe-ring-road", "The Palms Shopping Mall, Ring Road, Ibadan", 7.3592, 3.8617, "viva", null, "https://www.vivacinemas.com")
        };

        var existingCinemas = await db.Cinemas.ToDictionaryAsync(c => c.Slug, ct);
        foreach (var def in cinemaDefs)
        {
            if (existingCinemas.ContainsKey(def.Slug))
            {
                continue;
            }

            db.Cinemas.Add(new Cinema
            {
                Id = def.Id,
                CityId = existingCities[def.CitySlug].Id,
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
                PromoNotes = null,
                IsActive = true
            });
        }

        await db.SaveChangesAsync(ct);
    }
}
