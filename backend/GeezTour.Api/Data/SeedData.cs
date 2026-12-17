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
        await SeedFacilitiesAndAccommodationsAsync(dbContext);
        await SeedFoodsAndRestaurantsAsync(dbContext);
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

    private static async Task SeedFacilitiesAndAccommodationsAsync(AppDbContext dbContext)
    {
        var facilitySeeds = new[]
        {
            new Facility { Slug = "wifi", Name = "Wi-Fi", Description = "Wireless internet access in rooms and common areas." },
            new Facility { Slug = "breakfast", Name = "Breakfast Included", Description = "Complimentary morning breakfast." },
            new Facility { Slug = "airport-shuttle", Name = "Airport Shuttle", Description = "Scheduled or on-request airport transfers." },
            new Facility { Slug = "restaurant", Name = "Restaurant", Description = "On-site dining serving Ethiopian and international dishes." },
            new Facility { Slug = "parking", Name = "Free Parking", Description = "Secure private parking for guests." },
            new Facility { Slug = "hot-shower", Name = "Hot Shower", Description = "Reliable hot water showers." },
            new Facility { Slug = "garden", Name = "Garden Terrace", Description = "Outdoor garden or scenic terrace." },
            new Facility { Slug = "tour-desk", Name = "Tour Desk", Description = "Local guide and excursion assistance." }
        };

        foreach (var seed in facilitySeeds)
        {
            if (!await dbContext.Facilities.IgnoreQueryFilters().AnyAsync(f => f.Slug == seed.Slug))
            {
                dbContext.Facilities.Add(seed);
            }
        }

        await dbContext.SaveChangesAsync();

        var facilities = await dbContext.Facilities.ToDictionaryAsync(f => f.Slug, f => f.Id);
        var destinations = await dbContext.Destinations.ToDictionaryAsync(d => d.Slug, d => d.Id);

        var accommodationSeeds = new[]
        {
            CreateSeedAccommodation(
                "mezena-resort-lalibela",
                "Mezena Resort and Spa",
                "Hillside resort offering sweeping views over the Lasta mountains, stone cottages, and a serene spa just minutes from the rock-hewn churches.",
                AccommodationType.Resort,
                destinations["lalibela"],
                "Kuriftu Road, Lalibela",
                12.0256,
                39.0412,
                "+251 33 336 0880",
                "stay@mezenalalibela.et",
                "https://mezenalalibela.example.et",
                110,
                195,
                "USD",
                4,
                4.8m,
                64,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Ethiopia_-_sunset_at_Church_of_Saint_George,_Lalibela_01.jpg?width=1200",
                "Scenic hillside near Lalibela",
                [facilities["wifi"], facilities["breakfast"], facilities["airport-shuttle"], facilities["restaurant"], facilities["garden"], facilities["hot-shower"]]),
            CreateSeedAccommodation(
                "tukul-village-lalibela",
                "Tukul Village Hotel",
                "Traditional circular two-story stone tukuls designed in authentic northern Ethiopian highland style within walking distance of Bete Giyorgis.",
                AccommodationType.Traditional,
                destinations["lalibela"],
                "Church Trail, Lalibela",
                12.0352,
                39.0491,
                "+251 33 336 0114",
                "bookings@tukulvillage.et",
                null,
                55,
                95,
                "USD",
                3,
                4.6m,
                52,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Bete_Giyorgis_03.jpg?width=1200",
                "Traditional Lalibela architecture",
                [facilities["wifi"], facilities["breakfast"], facilities["restaurant"], facilities["hot-shower"], facilities["tour-desk"]]),
            CreateSeedAccommodation(
                "lalibela-stone-guesthouse",
                "Lasta Sunrise Guest House",
                "Friendly family-run guest house offering clean rooms, home-cooked injera breakfasts, and guided church walks.",
                AccommodationType.GuestHouse,
                destinations["lalibela"],
                "Center Market Road, Lalibela",
                12.0298,
                39.0518,
                "+251 91 142 3301",
                "hello@lastasunrise.et",
                null,
                25,
                45,
                "USD",
                null,
                4.5m,
                39,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Ethiopia_-_sunset_at_Church_of_Saint_George,_Lalibela_02.jpg?width=1200",
                "View around Lalibela town",
                [facilities["wifi"], facilities["breakfast"], facilities["hot-shower"], facilities["tour-desk"]]),
            CreateSeedAccommodation(
                "gondar-hills-resort",
                "Gondar Hills Resort",
                "Upscale hillside property overlooking Gondar with panoramic terraces, full-service restaurant, and spacious modern suites.",
                AccommodationType.Luxury,
                destinations["gondar"],
                "Hilltop Drive, Gondar",
                12.6125,
                37.4582,
                "+251 58 111 4500",
                "reservations@gondarhills.et",
                "https://gondarhills.example.et",
                130,
                240,
                "USD",
                5,
                4.7m,
                71,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Church_of_Debra_Berhan_Selassie_01.jpg?width=1200",
                "Historic stone architecture in Gondar",
                [facilities["wifi"], facilities["breakfast"], facilities["airport-shuttle"], facilities["restaurant"], facilities["parking"], facilities["hot-shower"], facilities["garden"]]),
            CreateSeedAccommodation(
                "fasil-heritage-hotel",
                "Fasil Heritage Hotel",
                "Comfortable central hotel located a short walk from Fasil Ghebbi Royal Enclosure with reliable Wi-Fi and airport transfers.",
                AccommodationType.Standard,
                destinations["gondar"],
                "Piazza Avenue, Gondar",
                12.6012,
                37.4694,
                "+251 58 111 2290",
                "desk@fasilheritage.et",
                null,
                48,
                85,
                "USD",
                3,
                4.3m,
                41,
                "https://commons.wikimedia.org/wiki/Special:FilePath/ET_Gondar_asv2018-02_img42_Debre_Berhan_Selassie.jpg?width=1200",
                "Gondar heritage stay",
                [facilities["wifi"], facilities["breakfast"], facilities["parking"], facilities["hot-shower"]]),
            CreateSeedAccommodation(
                "yeha-heritage-axum",
                "Yeha Heritage Hotel",
                "Classic hotel situated on a quiet ridge overlooking Axum's Northern Stelae Park with courtyard dining and tour support.",
                AccommodationType.Standard,
                destinations["axum"],
                "Stelae Park Road, Axum",
                14.1264,
                38.7195,
                "+251 34 775 2310",
                "stay@yehaheritage.et",
                null,
                50,
                90,
                "USD",
                3,
                4.4m,
                35,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Rome_Stele.jpg?width=1200",
                "View near Northern Stelae Park in Axum",
                [facilities["wifi"], facilities["breakfast"], facilities["restaurant"], facilities["parking"], facilities["tour-desk"]]),
            CreateSeedAccommodation(
                "harar-jugol-traditional-house",
                "Rewda Cultural Guest House",
                "Restored traditional Harari residence inside the Jugol city walls featuring hand-painted alcoves, woven baskets, and fresh Harari coffee.",
                AccommodationType.Traditional,
                destinations["harar"],
                "Jugol Old Town, Harar",
                9.3118,
                42.1205,
                "+251 25 666 1940",
                "stay@rewdahouse.et",
                null,
                35,
                65,
                "USD",
                null,
                4.8m,
                49,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Town_of_Harar_with_Citywall.jpg?width=1200",
                "Traditional house inside Harar Jugol",
                [facilities["wifi"], facilities["breakfast"], facilities["garden"], facilities["tour-desk"]]),
            CreateSeedAccommodation(
                "simien-lodge",
                "Simien Eco Lodge",
                "High-altitude mountain lodge perched at 3,260 meters inside Simien Mountains National Park with fireplace lounges and trail access.",
                AccommodationType.Resort,
                destinations["simien-mountains"],
                "Buyit Ras, Simien Mountains National Park",
                13.1924,
                38.0542,
                "+251 58 117 0300",
                "bookings@simieneco.et",
                null,
                140,
                220,
                "USD",
                4,
                4.9m,
                88,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Simien_Mountains,_Ethiopia.jpg?width=1200",
                "Simien Mountains escarpment lodge",
                [facilities["breakfast"], facilities["restaurant"], facilities["hot-shower"], facilities["tour-desk"]]),
            CreateSeedAccommodation(
                "tana-lakeside-resort",
                "Tana Waterfront Resort",
                "Relaxed lakeside resort along the palm-lined shore of Lake Tana in Bahir Dar with boat jetty access to island monasteries.",
                AccommodationType.Luxury,
                destinations["lake-tana"],
                "Lake Shore Drive, Bahir Dar",
                11.5992,
                37.3865,
                "+251 58 220 7700",
                "info@tanawaterfront.et",
                null,
                115,
                210,
                "USD",
                4,
                4.7m,
                63,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Blue_Nile_Falls_Ethiopia.jpg?width=1200",
                "Lake Tana and Blue Nile region",
                [facilities["wifi"], facilities["breakfast"], facilities["airport-shuttle"], facilities["restaurant"], facilities["parking"], facilities["garden"]]),
            CreateSeedAccommodation(
                "bale-budget-backpackers",
                "Dinsho Basecamp Hostel",
                "Affordable eco-friendly rooms and dorms near Bale Mountains park headquarters for trekkers and wildlife researchers.",
                AccommodationType.Budget,
                destinations["bale-mountains"],
                "Main Road, Dinsho",
                6.8891,
                39.7795,
                "+251 22 665 0821",
                "camp@dinshobasecamp.et",
                null,
                18,
                35,
                "USD",
                null,
                4.2m,
                27,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Ethiopian_wolf_(Canis_simensis_citernii)_2.jpg?width=1200",
                "Basecamp near Bale Mountains National Park",
                [facilities["breakfast"], facilities["parking"], facilities["hot-shower"], facilities["tour-desk"]])
        };

        foreach (var seed in accommodationSeeds)
        {
            var existing = await dbContext.Accommodations
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(a => a.Slug == seed.Slug);

            if (existing is null)
            {
                dbContext.Accommodations.Add(seed);
                await dbContext.SaveChangesAsync();
                existing = seed;
            }

            var hasMedia = await dbContext.Media.AnyAsync(
                m => m.OwnerType == MediaOwnerType.Accommodation && m.OwnerId == existing.Id);

            if (!hasMedia && !string.IsNullOrWhiteSpace(seed.CoverImageUrl))
            {
                dbContext.Media.Add(new Media
                {
                    OwnerType = MediaOwnerType.Accommodation,
                    OwnerId = existing.Id,
                    Url = seed.CoverImageUrl,
                    AltText = seed.CoverImageAlt ?? existing.Name,
                    SortOrder = 0,
                    IsCover = true
                });
                await dbContext.SaveChangesAsync();
            }
        }
    }

    private static Accommodation CreateSeedAccommodation(
        string slug,
        string name,
        string description,
        AccommodationType type,
        Guid destinationId,
        string address,
        double latitude,
        double longitude,
        string? phone,
        string? email,
        string? website,
        decimal priceMin,
        decimal priceMax,
        string currency,
        short? starRating,
        decimal averageRating,
        int reviewCount,
        string coverImageUrl,
        string coverImageAlt,
        List<Guid> facilityIds)
    {
        return new Accommodation
        {
            Slug = slug,
            Name = name,
            Description = description,
            Type = type,
            DestinationId = destinationId,
            Address = address,
            Latitude = latitude,
            Longitude = longitude,
            Location = new Point(longitude, latitude) { SRID = 4326 },
            Phone = phone,
            Email = email,
            Website = website,
            PriceMin = priceMin,
            PriceMax = priceMax,
            Currency = currency,
            StarRating = starRating,
            AverageRating = averageRating,
            ReviewCount = reviewCount,
            CoverImageUrl = coverImageUrl,
            CoverImageAlt = coverImageAlt,
            Status = DestinationStatus.Published,
            AccommodationFacilities = facilityIds
                .Select(fid => new AccommodationFacility { FacilityId = fid })
                .ToList()
        };
    }

    private static async Task SeedFoodsAndRestaurantsAsync(AppDbContext dbContext)
    {
        var dietaryTagSeeds = new[]
        {
            new DietaryTag { Slug = "vegetarian", Name = "Vegetarian", Description = "Contains no meat, poultry, or fish." },
            new DietaryTag { Slug = "fasting", Name = "Fasting", Description = "Ethiopian Orthodox Tsom dishes free of meat and dairy." },
            new DietaryTag { Slug = "vegan", Name = "Vegan", Description = "100% plant-based ingredients." },
            new DietaryTag { Slug = "contains-meat", Name = "Contains Meat", Description = "Prepared with beef, lamb, or poultry." }
        };

        foreach (var seed in dietaryTagSeeds)
        {
            if (!await dbContext.DietaryTags.IgnoreQueryFilters().AnyAsync(t => t.Slug == seed.Slug))
            {
                dbContext.DietaryTags.Add(seed);
            }
        }

        var cuisineSeeds = new[]
        {
            new Cuisine { Slug = "traditional-ethiopian", Name = "Traditional Ethiopian", Description = "Classic highland and regional Ethiopian dishes served on injera." },
            new Cuisine { Slug = "fasting-vegan", Name = "Fasting and Vegan", Description = "Plant-based stews and platters ideal during fasting seasons." },
            new Cuisine { Slug = "regional-specialties", Name = "Regional Specialties", Description = "Local dishes unique to Harar, Amhara, Tigray, and southern Ethiopia." },
            new Cuisine { Slug = "coffee-cafe", Name = "Coffee and Cafe", Description = "Traditional jebena coffee ceremonies and local snacks." }
        };

        foreach (var seed in cuisineSeeds)
        {
            if (!await dbContext.Cuisines.IgnoreQueryFilters().AnyAsync(c => c.Slug == seed.Slug))
            {
                dbContext.Cuisines.Add(seed);
            }
        }

        await dbContext.SaveChangesAsync();

        var tags = await dbContext.DietaryTags.ToDictionaryAsync(t => t.Slug, t => t.Id);
        var cuisines = await dbContext.Cuisines.ToDictionaryAsync(c => c.Slug, c => c.Id);
        var destinations = await dbContext.Destinations.ToDictionaryAsync(d => d.Slug, d => d.Id);

        var foodSeeds = new[]
        {
            CreateSeedFood(
                "doro-wat",
                "Doro Wat",
                "Ethiopia's iconic slow-simmered spicy chicken stew served with hard-boiled eggs and warm injera.",
                "Doro Wat is the centerpiece of major Ethiopian celebrations, holidays such as Genna and Fasika, and family gatherings. Preparation takes hours of caramelizing red onions before adding berbere, niter kibbeh (spiced clarified butter), and tender chicken.",
                ["Chicken", "Red onions", "Berbere spice blend", "Niter kibbeh", "Hard-boiled eggs", "Garlic", "Ginger", "Korerima"],
                false,
                false,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Injera_and_doro_wat.jpg?width=1200",
                "Doro Wat served on injera",
                [tags["contains-meat"]],
                [destinations["lalibela"], destinations["gondar"], destinations["axum"]]),
            CreateSeedFood(
                "kitfo",
                "Kitfo",
                "Finely minced lean beef warmed in spiced clarified butter and mitmita chili, often paired with ayib cheese.",
                "Originating from the Gurage people of central-southern Ethiopia, Kitfo is treasured for festive meals and Meskel celebrations. It can be ordered raw (tire), lightly seared (leb leb), or fully cooked (yebesele), accompanied by collard greens and fresh cottage cheese.",
                ["Lean beef", "Niter kibbeh", "Mitmita chili", "Korerima", "Ayib cottage cheese", "Gomen collard greens"],
                false,
                false,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Kitfo.jpg?width=1200",
                "Traditional Ethiopian Kitfo dish",
                [tags["contains-meat"]],
                [destinations["konso"], destinations["bale-mountains"], destinations["lake-tana"]]),
            CreateSeedFood(
                "beyaynetu",
                "Beyaynetu",
                "Colorful communal platter of lentil, split pea, vegetable, and greens stews arranged over sourdough injera.",
                "Meaning 'a bit of everything', Beyaynetu showcases Ethiopia's deep plant-based culinary heritage, shaped by over 180 annual fasting days when animal products are avoided.",
                ["Teff injera", "Misir wat (red lentils)", "Kik alicha (yellow split peas)", "Shiro", "Gomen (collard greens)", "Key sir (beetroot)"],
                true,
                true,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Beyaynetu_ethiopian_food.jpg?width=1200",
                "Vibrant Beyaynetu fasting platter",
                [tags["vegetarian"], tags["fasting"], tags["vegan"]],
                [destinations["lalibela"], destinations["gondar"], destinations["axum"], destinations["lake-tana"], destinations["harar"]]),
            CreateSeedFood(
                "shiro-wat",
                "Shiro Wat",
                "Velvety, aromatic stew made from roasted chickpea flour, garlic, onions, and mild or spiced berbere.",
                "Shiro is a beloved everyday staple across Ethiopian homes and roadside eateries, cooked in clay pots (shekla) and enjoyed year-round during both fasting and non-fasting periods.",
                ["Roasted chickpea flour", "Red onions", "Garlic", "Berbere", "Olive oil", "Injera"],
                true,
                true,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Enjera_be_shiro_wot.jpg?width=1200",
                "Shiro Wat served with injera",
                [tags["vegetarian"], tags["fasting"], tags["vegan"]],
                [destinations["lalibela"], destinations["gondar"], destinations["axum"], destinations["simien-mountains"]]),
            CreateSeedFood(
                "shekla-tibs",
                "Shekla Tibs",
                "Sizzling seared beef or lamb cubes sauteed with rosemary, onions, and jalapeno, served in a clay brazier.",
                "Brought straight to the table over glowing charcoal in a terracotta dish, Shekla Tibs is one of the most popular dishes for travelers exploring Ethiopia's highlands and Rift Valley towns.",
                ["Beef or lamb", "Fresh rosemary", "Red onions", "Green chili", "Garlic", "Awaze sauce"],
                false,
                false,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Ethiopian_wat.jpg?width=1200",
                "Traditional Ethiopian meat platter",
                [tags["contains-meat"]],
                [destinations["harar"], destinations["gondar"], destinations["lake-tana"], destinations["bale-mountains"]]),
            CreateSeedFood(
                "injera",
                "Injera",
                "Light, spongy sourdough flatbread fermented from ancient iron-rich teff grain.",
                "More than bread, injera is the edible plate and utensil of Ethiopian dining, uniting diners around a shared mesob basket.",
                ["Teff flour", "Water", "Ersho starter"],
                true,
                true,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Ready_to_be_served,_fresh_Injera.JPG?width=1200",
                "Freshly baked teff injera",
                [tags["vegetarian"], tags["fasting"], tags["vegan"]],
                [destinations["lalibela"], destinations["axum"], destinations["gondar"], destinations["lake-tana"]]),
            CreateSeedFood(
                "chechebsa",
                "Chechebsa",
                "Warm shredded flatbread tossed with spiced butter or oil, berbere, and a drizzle of wildflower honey.",
                "A classic Ethiopian breakfast favorite, especially popular across Oromia and Addis Ababa, offering a comforting balance of warmth, spice, and sweetness.",
                ["Wheat flatbread (kita)", "Berbere", "Niter kibbeh or oil", "Ethiopian honey"],
                true,
                false,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Injera_be_wat.jpg?width=1200",
                "Traditional Ethiopian flatbread meal",
                [tags["vegetarian"]],
                [destinations["bale-mountains"], destinations["harar"], destinations["konso"]]),
            CreateSeedFood(
                "ethiopian-coffee-ceremony",
                "Ethiopian Coffee Ceremony (Buna)",
                "Cultural ritual of washing, roasting, grinding, and brewing green coffee beans in a clay jebena pot.",
                "Originating in Ethiopia—the birthplace of Coffea arabica—the coffee ceremony is an expression of hospitality and community. Fresh grass is spread on the floor, frankincense burns softly, and three traditional rounds (Abol, Tona, and Bereka) are poured into small finjan cups.",
                ["Green Arabica coffee beans", "Spring water", "Frankincense", "Kolo roasted barley", "Rue herb (tena adam)"],
                true,
                true,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Ethiopian_coffee_ceremony_jebena_and_finjan.jpg?width=1200",
                "Ethiopian coffee ceremony with jebena and finjan cups",
                [tags["vegetarian"], tags["fasting"], tags["vegan"]],
                [destinations["lalibela"], destinations["harar"], destinations["gondar"], destinations["axum"], destinations["lake-tana"], destinations["konso"]])
        };

        foreach (var seed in foodSeeds)
        {
            var existing = await dbContext.Foods
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(f => f.Slug == seed.Slug);

            if (existing is null)
            {
                dbContext.Foods.Add(seed);
                await dbContext.SaveChangesAsync();
                existing = seed;
            }

            var hasMedia = await dbContext.Media.AnyAsync(
                m => m.OwnerType == MediaOwnerType.Food && m.OwnerId == existing.Id);

            if (!hasMedia && !string.IsNullOrWhiteSpace(seed.CoverImageUrl))
            {
                dbContext.Media.Add(new Media
                {
                    OwnerType = MediaOwnerType.Food,
                    OwnerId = existing.Id,
                    Url = seed.CoverImageUrl,
                    AltText = seed.CoverImageAlt ?? existing.Name,
                    SortOrder = 0,
                    IsCover = true
                });
                await dbContext.SaveChangesAsync();
            }
        }

        var foods = await dbContext.Foods.ToDictionaryAsync(f => f.Slug, f => f.Id);

        var restaurantSeeds = new[]
        {
            CreateSeedRestaurant(
                "ben-abeba-lalibela",
                "Ben Abeba Restaurant",
                "Iconic sculptural hilltop restaurant in Lalibela offering panoramic valley views, classic Ethiopian platters, and sunset coffee ceremonies.",
                destinations["lalibela"],
                "Mountain Ridge Road, Lalibela",
                12.0289,
                39.0439,
                "+251 91 124 8920",
                "{\"mon_sun\":\"08:00 - 21:30\"}",
                3,
                4.8m,
                92,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Ethiopia_-_sunset_at_Church_of_Saint_George,_Lalibela_01.jpg?width=1200",
                "Hillside dining view in Lalibela",
                [cuisines["traditional-ethiopian"], cuisines["fasting-vegan"], cuisines["coffee-cafe"]],
                [foods["doro-wat"], foods["beyaynetu"], foods["shiro-wat"], foods["injera"], foods["ethiopian-coffee-ceremony"]]),
            CreateSeedRestaurant(
                "seven-olives-dining-lalibela",
                "Seven Olives Traditional Kitchen",
                "Historic garden dining room serving clay-pot Shiro, Beyaynetu fasting platters, and freshly roasted Lasta highland coffee.",
                destinations["lalibela"],
                "Central Church Road, Lalibela",
                12.0331,
                39.0458,
                "+251 33 336 0031",
                "{\"mon_sun\":\"07:00 - 21:00\"}",
                2,
                4.5m,
                54,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Beyaynetu_ethiopian_food.jpg?width=1200",
                "Traditional platter at Seven Olives",
                [cuisines["traditional-ethiopian"], cuisines["fasting-vegan"]],
                [foods["beyaynetu"], foods["shiro-wat"], foods["injera"], foods["ethiopian-coffee-ceremony"]]),
            CreateSeedRestaurant(
                "four-sisters-gondar",
                "Four Sisters Restaurant",
                "Celebrated family-run restaurant near Fasil Ghebbi known for Doro Wat, Shekla Tibs, honey wine (tej), and evening cultural music.",
                destinations["gondar"],
                "Near Fasil Ghebbi, Gondar",
                12.6054,
                37.4682,
                "+251 58 111 8840",
                "{\"mon_sun\":\"11:00 - 22:30\"}",
                2,
                4.8m,
                104,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Injera_and_doro_wat.jpg?width=1200",
                "Doro Wat served at Four Sisters in Gondar",
                [cuisines["traditional-ethiopian"], cuisines["regional-specialties"]],
                [foods["doro-wat"], foods["shekla-tibs"], foods["beyaynetu"], foods["shiro-wat"], foods["ethiopian-coffee-ceremony"]]),
            CreateSeedRestaurant(
                "antika-cultural-axum",
                "Antika Cultural Restaurant",
                "Stone-walled dining courtyard in Axum serving northern Tigrayan specialties, fasting stews, and traditional jebena coffee.",
                destinations["axum"],
                "Main Boulevard, Axum",
                14.1229,
                38.7258,
                "+251 34 775 1820",
                "{\"mon_sun\":\"08:00 - 21:30\"}",
                2,
                4.6m,
                47,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Enjera_be_shiro_wot.jpg?width=1200",
                "Northern Ethiopian shiro and injera",
                [cuisines["traditional-ethiopian"], cuisines["regional-specialties"], cuisines["fasting-vegan"]],
                [foods["doro-wat"], foods["beyaynetu"], foods["shiro-wat"], foods["injera"], foods["ethiopian-coffee-ceremony"]]),
            CreateSeedRestaurant(
                "hirut-harari-kitchen",
                "Jugol Heritage Kitchen",
                "Intimate Harari courtyard eatery inside the old walls offering spiced Harari meat dishes, Chechebsa, and single-origin Harar coffee.",
                destinations["harar"],
                "Erer Gate Lane, Harar Jugol",
                9.3148,
                42.1211,
                "+251 25 666 4102",
                "{\"mon_sun\":\"08:30 - 21:00\"}",
                2,
                4.7m,
                61,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Ethiopian_coffee_ceremony_jebena_and_finjan.jpg?width=1200",
                "Harari coffee ceremony and dining",
                [cuisines["regional-specialties"], cuisines["coffee-cafe"]],
                [foods["shekla-tibs"], foods["chechebsa"], foods["beyaynetu"], foods["ethiopian-coffee-ceremony"]]),
            CreateSeedRestaurant(
                "kuriftu-lakeview-bahirdar",
                "Tana Breeze Lakeside Dining",
                "Open-air lakeside restaurant along Lake Tana serving freshly grilled Nile tilapia, Kitfo, Shekla Tibs, and weekend coffee ceremonies.",
                destinations["lake-tana"],
                "Waterfront Promenade, Bahir Dar",
                11.5968,
                37.3881,
                "+251 58 220 9400",
                "{\"mon_sun\":\"07:30 - 22:00\"}",
                3,
                4.6m,
                76,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Kitfo.jpg?width=1200",
                "Lakeside Ethiopian dining",
                [cuisines["traditional-ethiopian"], cuisines["regional-specialties"]],
                [foods["kitfo"], foods["shekla-tibs"], foods["beyaynetu"], foods["injera"], foods["ethiopian-coffee-ceremony"]]),
            CreateSeedRestaurant(
                "debark-highland-bistro",
                "Debark Highland Table",
                "Warm mountain eatery near the Simien Mountains park gate serving hearty Shiro, lentils, and spiced tea for trekkers.",
                destinations["simien-mountains"],
                "Park Gate Road, Debark",
                13.1538,
                37.8981,
                "+251 58 117 0144",
                "{\"mon_sun\":\"06:30 - 21:00\"}",
                1,
                4.4m,
                33,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Ready_to_be_served,_fresh_Injera.JPG?width=1200",
                "Fresh highland injera platter",
                [cuisines["traditional-ethiopian"], cuisines["fasting-vegan"]],
                [foods["shiro-wat"], foods["beyaynetu"], foods["injera"]]),
            CreateSeedRestaurant(
                "dinsho-bale-cafe",
                "Bale Mountain Hearth",
                "Cozy timber-and-stone dining stop in Dinsho serving Chechebsa breakfast, Kitfo, Shekla Tibs, and organic Bale wildflower honey tea.",
                destinations["bale-mountains"],
                "Dinsho Center, Bale Zone",
                6.8861,
                39.7811,
                "+251 22 665 0399",
                "{\"mon_sun\":\"07:00 - 20:30\"}",
                2,
                4.5m,
                41,
                "https://commons.wikimedia.org/wiki/Special:FilePath/Ethiopian_wat.jpg?width=1200",
                "Hearty highland dining in Bale",
                [cuisines["traditional-ethiopian"], cuisines["regional-specialties"], cuisines["coffee-cafe"]],
                [foods["chechebsa"], foods["kitfo"], foods["shekla-tibs"], foods["ethiopian-coffee-ceremony"]])
        };

        foreach (var seed in restaurantSeeds)
        {
            var existing = await dbContext.Restaurants
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.Slug == seed.Slug);

            if (existing is null)
            {
                dbContext.Restaurants.Add(seed);
                await dbContext.SaveChangesAsync();
                existing = seed;
            }

            var hasMedia = await dbContext.Media.AnyAsync(
                m => m.OwnerType == MediaOwnerType.Restaurant && m.OwnerId == existing.Id);

            if (!hasMedia && !string.IsNullOrWhiteSpace(seed.CoverImageUrl))
            {
                dbContext.Media.Add(new Media
                {
                    OwnerType = MediaOwnerType.Restaurant,
                    OwnerId = existing.Id,
                    Url = seed.CoverImageUrl,
                    AltText = seed.CoverImageAlt ?? existing.Name,
                    SortOrder = 0,
                    IsCover = true
                });
                await dbContext.SaveChangesAsync();
            }
        }
    }

    private static Food CreateSeedFood(
        string slug,
        string name,
        string description,
        string culturalBackground,
        List<string> ingredients,
        bool isVegetarian,
        bool isFastingFriendly,
        string coverImageUrl,
        string coverImageAlt,
        List<Guid> dietaryTagIds,
        List<Guid> destinationIds)
    {
        return new Food
        {
            Slug = slug,
            Name = name,
            Description = description,
            CulturalBackground = culturalBackground,
            Ingredients = ingredients,
            IsVegetarian = isVegetarian,
            IsFastingFriendly = isFastingFriendly,
            CoverImageUrl = coverImageUrl,
            CoverImageAlt = coverImageAlt,
            Status = DestinationStatus.Published,
            FoodDietaryTags = dietaryTagIds.Select(id => new FoodDietaryTag { DietaryTagId = id }).ToList(),
            DestinationFoods = destinationIds.Select(id => new DestinationFood { DestinationId = id }).ToList()
        };
    }

    private static Restaurant CreateSeedRestaurant(
        string slug,
        string name,
        string description,
        Guid destinationId,
        string address,
        double latitude,
        double longitude,
        string? phone,
        string openingHoursJson,
        short priceLevel,
        decimal averageRating,
        int reviewCount,
        string coverImageUrl,
        string coverImageAlt,
        List<Guid> cuisineIds,
        List<Guid> foodIds)
    {
        return new Restaurant
        {
            Slug = slug,
            Name = name,
            Description = description,
            DestinationId = destinationId,
            Address = address,
            Latitude = latitude,
            Longitude = longitude,
            Location = new Point(longitude, latitude) { SRID = 4326 },
            Phone = phone,
            OpeningHoursJson = openingHoursJson,
            PriceLevel = priceLevel,
            AverageRating = averageRating,
            ReviewCount = reviewCount,
            CoverImageUrl = coverImageUrl,
            CoverImageAlt = coverImageAlt,
            Status = DestinationStatus.Published,
            RestaurantCuisines = cuisineIds.Select(id => new RestaurantCuisine { CuisineId = id }).ToList(),
            RestaurantFoods = foodIds.Select(id => new RestaurantFood { FoodId = id }).ToList()
        };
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
