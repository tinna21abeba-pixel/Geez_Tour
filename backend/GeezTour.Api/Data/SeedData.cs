using GeezTour.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace GeezTour.Api.Data;

public static class SeedData
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("SeedData");
        var dbContext = provider.GetRequiredService<AppDbContext>();

        if (!await dbContext.Database.CanConnectAsync())
        {
            logger.LogWarning("Skipping database migration and seeding because PostgreSQL is unavailable.");
            return;
        }

        await dbContext.Database.MigrateAsync();

        await SeedIdentityAsync(provider);
        await SeedLookupsAndDestinationsAsync(dbContext);
    }

    private static async Task SeedIdentityAsync(IServiceProvider provider)
    {
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var roleName in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
            }
        }

        var configuration = provider.GetRequiredService<IConfiguration>();
        var adminEmail = configuration["SeedAdmin:Email"] ?? "admin@geeztour.et";
        var adminPassword = configuration["SeedAdmin:Password"] ?? "Admin@123456";
        var adminName = configuration["SeedAdmin:FullName"] ?? "Geez Tour Admin";

        var userManager = provider.GetRequiredService<UserManager<AppUser>>();
        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser is null)
        {
            adminUser = new AppUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = adminName,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(adminUser, adminPassword);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to seed admin user: {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(adminUser, AppRoles.Admin))
        {
            await userManager.AddToRoleAsync(adminUser, AppRoles.Admin);
        }
    }

    private static async Task SeedLookupsAndDestinationsAsync(AppDbContext dbContext)
    {
        var regionSeeds = new[]
        {
            new Region { Slug = "amhara", Name = "Amhara", Description = "Northern highlands home to Lalibela, Gondar, Lake Tana, and the Simien Mountains." },
            new Region { Slug = "tigray", Name = "Tigray", Description = "Ancient northern cradle of the Aksumite Empire and rock-hewn cliff churches." },
            new Region { Slug = "oromia", Name = "Oromia", Description = "Expansive highlands, rift valley lakes, Bale Mountains, and Sof Omar Caves." },
            new Region { Slug = "harari", Name = "Harari", Description = "Historic walled city of Harar Jugol in eastern Ethiopia." },
            new Region { Slug = "afar", Name = "Afar", Description = "Dramatic desert landscapes of the Danakil Depression and Erta Ale." },
            new Region { Slug = "south-ethiopia", Name = "South Ethiopia", Description = "Cultural mosaic of terraced landscapes, Omo Valley communities, and rift lakes." },
            new Region { Slug = "addis-ababa", Name = "Addis Ababa", Description = "Ethiopia's vibrant capital, home to museums, markets, and historic landmarks." }
        };

        foreach (var seed in regionSeeds)
        {
            if (!await dbContext.Regions.IgnoreQueryFilters().AnyAsync(r => r.Slug == seed.Slug))
            {
                dbContext.Regions.Add(seed);
            }
        }

        var categorySeeds = new[]
        {
            new Category { Slug = "historical", Name = "Historical", Description = "Ancient monuments, royal enclosures, and archaeological wonders." },
            new Category { Slug = "cultural", Name = "Cultural", Description = "Living heritage towns, markets, and traditional communities." },
            new Category { Slug = "natural", Name = "Natural", Description = "National parks, lakes, waterfalls, and geological formations." },
            new Category { Slug = "religious", Name = "Religious", Description = "Sacred churches, monasteries, mosques, and pilgrimage sites." },
            new Category { Slug = "adventure", Name = "Adventure", Description = "High-altitude trekking, volcanoes, and expedition routes." }
        };

        foreach (var seed in categorySeeds)
        {
            if (!await dbContext.Categories.IgnoreQueryFilters().AnyAsync(c => c.Slug == seed.Slug))
            {
                dbContext.Categories.Add(seed);
            }
        }

        await dbContext.SaveChangesAsync();

        var regions = await dbContext.Regions.ToDictionaryAsync(r => r.Slug, r => r.Id);
        var categories = await dbContext.Categories.ToDictionaryAsync(c => c.Slug, c => c.Id);

        var destinationSeeds = new[]
        {
            new DestinationSeed(
                CreateSeedDestination(
                    "lalibela",
                    "Lalibela",
                    "Home to eleven medieval monolithic rock-hewn churches carved from living volcanic tuff.",
                    "Situated in the Lasta mountains of northern Ethiopia, Lalibela is one of the world's most extraordinary spiritual and architectural wonders. Commissioned in the late 12th and early 13th centuries, eleven interconnected churches including the cross-shaped Bete Giyorgis (Church of St. George) remain active places of worship and pilgrimage, especially during Timkat and Genna.",
                    regions["amhara"],
                    categories["religious"],
                    "Lalibela",
                    "Lalibela Town, North Wollo Zone",
                    12.0319,
                    39.0473,
                    "October to March",
                    "Approx. USD 100 foreign visitor ticket (valid 5 days); discounted for Ethiopian residents",
                    16,
                    2500,
                    "https://commons.wikimedia.org/wiki/Special:FilePath/Bete_Giyorgis_03.jpg?width=1200",
                    "Church of St. George in Lalibela",
                    ["Church tours", "Asheton Maryam hike", "Timkat and Genna festivals", "Local coffee ceremony"],
                    4.9m,
                    128),
                [
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Bete_Giyorgis_03.jpg?width=1200", "Church of St. George (Bete Giyorgis) in Lalibela"),
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Ethiopia_-_sunset_at_Church_of_Saint_George,_Lalibela_01.jpg?width=1200", "Sunset over Bete Giyorgis rock-hewn church"),
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Ethiopia_-_sunset_at_Church_of_Saint_George,_Lalibela_02.jpg?width=1200", "Evening light at Lalibela monolithic church")
                ]),
            new DestinationSeed(
                CreateSeedDestination(
                    "axum",
                    "Axum",
                    "Ancient capital of the Aksumite Empire featuring towering granite stelae and royal tombs.",
                    "Axum served as the political and religious heart of the Aksumite civilization from the 1st to 8th centuries CE. Visitors can explore the Northern Stelae Park, the Church of St. Mary of Zion, Queen of Sheba's Bath, and the Ezana Stone inscribed in Ge'ez, Sabaean, and Greek.",
                    regions["tigray"],
                    categories["historical"],
                    "Axum",
                    "Central Axum, Tigray",
                    14.1211,
                    38.7234,
                    "October to March",
                    "Approx. USD 20-30 site pass including stelae field and museum",
                    12,
                    2131,
                    "https://commons.wikimedia.org/wiki/Special:FilePath/Rome_Stele.jpg?width=1200",
                    "Aksumite obelisk in Axum",
                    ["Stelae Park tour", "Archaeological museum", "Dungur Palace ruins", "St. Mary of Zion visit"],
                    4.7m,
                    84),
                [
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Rome_Stele.jpg?width=1200", "Obelisk of Axum in Northern Stelae Park")
                ]),
            new DestinationSeed(
                CreateSeedDestination(
                    "gondar",
                    "Gondar (Fasil Ghebbi)",
                    "The 17th-century Camelot of Africa with stone castles, royal baths, and painted churches.",
                    "Founded by Emperor Fasilides in 1636, Gondar flourished as Ethiopia's imperial capital for over two centuries. The walled Fasil Ghebbi compound houses granite palaces, banquet halls, and libraries, while nearby Debre Berhan Selassie Church features iconic ceiling murals of winged angels.",
                    regions["amhara"],
                    categories["historical"],
                    "Gondar",
                    "Fasil Ghebbi Royal Enclosure, Gondar",
                    12.6030,
                    37.4661,
                    "October to March",
                    "Approx. ETB 1,000-1,500 for Fasil Ghebbi and Fasilides Bath",
                    8,
                    2133,
                    "https://commons.wikimedia.org/wiki/Special:FilePath/ET_Gondar_asv2018-02_img42_Debre_Berhan_Selassie.jpg?width=1200",
                    "Debre Berhan Selassie Church in Gondar",
                    ["Castle enclosure tour", "Debre Berhan Selassie", "Fasilides Bath", "Timkat celebration"],
                    4.8m,
                    96),
                [
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/ET_Gondar_asv2018-02_img42_Debre_Berhan_Selassie.jpg?width=1200", "Debre Berhan Selassie Church in Gondar"),
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Church_of_Debra_Berhan_Selassie_01.jpg?width=1200", "Exterior stone walls of Debre Berhan Selassie"),
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Gondar_Debre_Berhan_Selassie_Church_5_(28502652705).jpg?width=1200", "Painted interior murals in Gondar")
                ]),
            new DestinationSeed(
                CreateSeedDestination(
                    "harar",
                    "Harar Jugol",
                    "Centuries-old walled city famed for 82 mosques, colorful alleyways, and coffee heritage.",
                    "Harar Jugol is a UNESCO-listed fortified historic town in eastern Ethiopia, revered as the fourth holiest city of Islam. Its maze of whitewashed and ochre lanes conceals traditional Harari homes, bustling spice markets, the Arthur Rimbaud House, and the nightly hyena feeding tradition outside the city gates.",
                    regions["harari"],
                    categories["cultural"],
                    "Harar",
                    "Jugol Old Town, Harar",
                    9.3139,
                    42.1182,
                    "October to February",
                    "Museum entry fees approx. ETB 300-500 per site; walking the old town is free",
                    10,
                    1885,
                    "https://commons.wikimedia.org/wiki/Special:FilePath/Town_of_Harar_with_Citywall.jpg?width=1200",
                    "Historic walled town of Harar Jugol",
                    ["Jugol walking tour", "Sherif Harar City Museum", "Spice and basket market", "Traditional Harari coffee"],
                    4.8m,
                    73),
                [
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Town_of_Harar_with_Citywall.jpg?width=1200", "Historic Jugol city wall in Harar"),
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Harar_city_(Ethiopia).jpg?width=1200", "Panoramic view of Harar old town")
                ]),
            new DestinationSeed(
                CreateSeedDestination(
                    "simien-mountains",
                    "Simien Mountains National Park",
                    "Dramatic jagged escarpments, endemic Gelada baboons, and Ras Dashen trekking routes.",
                    "Carved by millennia of erosion on the Ethiopian plateau, the Simien Mountains offer sweeping cliffside panoramas above 3,000 meters. Trekkers encounter troops of Gelada baboons, Walia ibex, and Ethiopian wolves while hiking between Sankaber, Geech, and Imet Gogo.",
                    regions["amhara"],
                    categories["adventure"],
                    "Debark",
                    "Debark Park Headquarters, North Gondar",
                    13.1833,
                    38.0667,
                    "October to March",
                    "Park entry plus mandatory scout and guide fees starting around USD 30-50 per day",
                    48,
                    4550,
                    "https://commons.wikimedia.org/wiki/Special:FilePath/Simien_Mountains,_Ethiopia.jpg?width=1200",
                    "Escarpment view in the Simien Mountains",
                    ["Multi-day trekking", "Gelada wildlife watching", "Imet Gogo viewpoint", "Jinbar Waterfall"],
                    4.9m,
                    112),
                [
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Simien_Mountains,_Ethiopia.jpg?width=1200", "Highland escarpment in the Simien Mountains")
                ]),
            new DestinationSeed(
                CreateSeedDestination(
                    "bale-mountains",
                    "Bale Mountains National Park",
                    "Afro-alpine Sanetti Plateau, Harenna Cloud Forest, and the rare Ethiopian wolf.",
                    "Located in southeastern Oromia, Bale Mountains National Park protects Africa's largest expanse of Afro-alpine moorland alongside the lush Harenna Forest. It is the premier stronghold of the endangered Ethiopian wolf and mountain nyala, with unforgettable drives and hikes across the Sanetti Plateau.",
                    regions["oromia"],
                    categories["natural"],
                    "Dinsho",
                    "Dinsho Headquarters, Bale Zone",
                    6.8833,
                    39.7833,
                    "November to March",
                    "Park conservation fee approx. ETB 1,000-1,500 per day plus guide",
                    36,
                    4377,
                    "https://commons.wikimedia.org/wiki/Special:FilePath/Ethiopian_wolf_(Canis_simensis_citernii)_2.jpg?width=1200",
                    "Ethiopian wolf in Bale Mountains National Park",
                    ["Ethiopian wolf spotting", "Sanetti Plateau drive", "Harenna Forest walk", "Birdwatching"],
                    4.8m,
                    61),
                [
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Ethiopian_wolf_(Canis_simensis_citernii)_2.jpg?width=1200", "Endemic Ethiopian wolf in Bale Mountains"),
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Bale_mountains_two-horned_chameleon_(Trioceros_balebicornutus).jpg?width=1200", "Endemic wildlife in Bale Mountains National Park")
                ]),
            new DestinationSeed(
                CreateSeedDestination(
                    "danakil-depression",
                    "Danakil Depression",
                    "Otherworldly sulfur springs of Dallol, vast salt flats, and the Erta Ale lava lake.",
                    "Lying more than 100 meters below sea level in the Afar Rift, the Danakil Depression is one of Earth's lowest and hottest landscapes. Expeditions visit the neon mineral pools of Dallol, camel salt caravans on Lake Karum, and the glowing volcanic crater of Erta Ale.",
                    regions["afar"],
                    categories["adventure"],
                    "Hamed Ela",
                    "Afar Region Expedition Route",
                    14.2417,
                    40.3000,
                    "November to February",
                    "Organized expedition with local Afar permits and armed escort required",
                    48,
                    -125,
                    "https://commons.wikimedia.org/wiki/Special:FilePath/Ethiopia_-_Dallol.jpg?width=1200",
                    "Hydrothermal sulfur formations at Dallol",
                    ["Dallol geothermal walk", "Erta Ale crater trek", "Lake Karum salt flats", "Stargazing camp"],
                    4.7m,
                    67),
                [
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Ethiopia_-_Dallol.jpg?width=1200", "Mineral deposits and hydrothermal pools at Dallol"),
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/The_Danakil_Depression.jpg?width=1200", "Aerial view of the Danakil Depression")
                ]),
            new DestinationSeed(
                CreateSeedDestination(
                    "lake-tana",
                    "Lake Tana and Blue Nile Falls",
                    "Ethiopia's largest lake dotted with island monasteries and the roaring Tis Abay waterfall.",
                    "Lake Tana forms the source of the Blue Nile and shelters over 30 islands, many hosting 14th-to-17th-century painted monasteries such as Ura Kidane Mehret and Azwa Maryam. A short drive south from Bahir Dar reveals Tis Abay, the dramatic Blue Nile Falls.",
                    regions["amhara"],
                    categories["natural"],
                    "Bahir Dar",
                    "Bahir Dar Waterfront and Tis Abay",
                    11.5936,
                    37.3908,
                    "September to January",
                    "Boat charter plus monastery and falls entry fees approx. ETB 500-1,200",
                    10,
                    1800,
                    "https://commons.wikimedia.org/wiki/Special:FilePath/Blue_Nile_Falls_Ethiopia.jpg?width=1200",
                    "Blue Nile Falls near Lake Tana",
                    ["Island monastery boat trip", "Blue Nile Falls hike", "Hippo spotting", "Lakeside sunset"],
                    4.6m,
                    79),
                [
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Blue_Nile_Falls_Ethiopia.jpg?width=1200", "Blue Nile Falls (Tis Abay)"),
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Blue_Nile_Falls_Ethiopia_II.jpg?width=1200", "Cascading waters of the Blue Nile Falls")
                ]),
            new DestinationSeed(
                CreateSeedDestination(
                    "konso",
                    "Konso Cultural Landscape",
                    "Centuries-old dry-stone agricultural terraces and fortified walled hilltop villages.",
                    "Recognized as a UNESCO World Heritage site, the Konso Cultural Landscape showcases generations of community engineering across arid highlands. Visitors explore walled Mora gathering squares, carved wooden Waka memorial statues, and traditional weaving cooperatives.",
                    regions["south-ethiopia"],
                    categories["cultural"],
                    "Karat-Konso",
                    "Konso Zone, South Ethiopia",
                    5.3333,
                    37.4333,
                    "October to March",
                    "Village guide and community preservation fee approx. ETB 500-1,000",
                    8,
                    1650,
                    "https://commons.wikimedia.org/wiki/Special:FilePath/Konso.jpg?width=1200",
                    "Konso Cultural Landscape in South Ethiopia",
                    ["Walled village tour", "Konso Museum", "Terrace viewpoints", "Traditional weaving visit"],
                    4.6m,
                    42),
                [
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Konso.jpg?width=1200", "Hilltop landscape of Konso"),
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Entrance_to_a_traditional_Konso_village,_Ethiopia.jpg?width=1200", "Stone-walled entrance to a Konso village")
                ]),
            new DestinationSeed(
                CreateSeedDestination(
                    "sof-omar-caves",
                    "Sof Omar Caves",
                    "One of Africa's longest underground limestone cave systems carved by the Weyib River.",
                    "Located east of Robe in Bale, the Sof Omar Caves stretch for more than 15 kilometers beneath desert limestone cliffs. Visitors walk through soaring pillared chambers and river crossings where the Weyib River winds through sacred caverns.",
                    regions["oromia"],
                    categories["natural"],
                    "Robe",
                    "Sof Omar Village, Bale Zone",
                    6.9069,
                    40.8444,
                    "November to March",
                    "Modest entrance and local guide fee at the visitor center",
                    5,
                    1300,
                    "https://commons.wikimedia.org/wiki/Special:FilePath/Chamber_of_Columns,_Sof_Omar_Caves.jpg?width=1200",
                    "Chamber of Columns inside Sof Omar Caves",
                    ["Guided cave walk", "Chamber of Columns", "River ford crossing", "Canyon photography"],
                    4.5m,
                    38),
                [
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Chamber_of_Columns,_Sof_Omar_Caves.jpg?width=1200", "Chamber of Columns in Sof Omar Caves"),
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Underground_River,_Sof_Omer_Cave,_Ethiopia_(11562528124).jpg?width=1200", "Weyib underground river in Sof Omar Caves"),
                    ("https://commons.wikimedia.org/wiki/Special:FilePath/Sof_Omar_Cave,_Ethiopia_(53017150133).jpg?width=1200", "Limestone cavern at Sof Omar")
                ])
        };

        foreach (var item in destinationSeeds)
        {
            var existing = await dbContext.Destinations
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(d => d.Slug == item.Destination.Slug);

            if (existing is null)
            {
                dbContext.Destinations.Add(item.Destination);
                await dbContext.SaveChangesAsync();
                existing = item.Destination;
            }

            var hasMedia = await dbContext.Media.AnyAsync(
                m => m.OwnerType == MediaOwnerType.Destination && m.OwnerId == existing.Id);

            if (!hasMedia && item.Gallery.Count > 0)
            {
                existing.CoverImageUrl = item.Gallery[0].Url;
                existing.CoverImageAlt = item.Gallery[0].AltText;

                for (var index = 0; index < item.Gallery.Count; index++)
                {
                    dbContext.Media.Add(new Media
                    {
                        OwnerType = MediaOwnerType.Destination,
                        OwnerId = existing.Id,
                        Url = item.Gallery[index].Url,
                        AltText = item.Gallery[index].AltText,
                        SortOrder = index,
                        IsCover = index == 0
                    });
                }

                await dbContext.SaveChangesAsync();
            }
        }
    }

    private sealed record DestinationSeed(Destination Destination, IReadOnlyList<(string Url, string AltText)> Gallery);

    private static Destination CreateSeedDestination(
        string slug,
        string name,
        string summary,
        string description,
        Guid regionId,
        Guid categoryId,
        string city,
        string address,
        double latitude,
        double longitude,
        string bestTimeToVisit,
        string entryFeeInfo,
        decimal visitDurationHours,
        int elevationM,
        string coverImageUrl,
        string coverImageAlt,
        List<string> activities,
        decimal averageRating,
        int reviewCount)
    {
        return new Destination
        {
            Slug = slug,
            Name = name,
            Summary = summary,
            Description = description,
            RegionId = regionId,
            CategoryId = categoryId,
            City = city,
            Address = address,
            Latitude = latitude,
            Longitude = longitude,
            Location = new Point(longitude, latitude) { SRID = 4326 },
            BestTimeToVisit = bestTimeToVisit,
            EntryFeeInfo = entryFeeInfo,
            VisitDurationHours = visitDurationHours,
            ElevationM = elevationM,
            CoverImageUrl = coverImageUrl,
            CoverImageAlt = coverImageAlt,
            Activities = activities,
            Status = DestinationStatus.Published,
            AverageRating = averageRating,
            ReviewCount = reviewCount
        };
    }
}
