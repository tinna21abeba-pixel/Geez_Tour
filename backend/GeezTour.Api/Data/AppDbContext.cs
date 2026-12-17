using GeezTour.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GeezTour.Api.Data;

public class AppDbContext : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Region> Regions => Set<Region>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Destination> Destinations => Set<Destination>();
    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<Accommodation> Accommodations => Set<Accommodation>();
    public DbSet<AccommodationFacility> AccommodationFacilities => Set<AccommodationFacility>();
    public DbSet<Cuisine> Cuisines => Set<Cuisine>();
    public DbSet<DietaryTag> DietaryTags => Set<DietaryTag>();
    public DbSet<Food> Foods => Set<Food>();
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<FoodDietaryTag> FoodDietaryTags => Set<FoodDietaryTag>();
    public DbSet<DestinationFood> DestinationFoods => Set<DestinationFood>();
    public DbSet<RestaurantCuisine> RestaurantCuisines => Set<RestaurantCuisine>();
    public DbSet<RestaurantFood> RestaurantFoods => Set<RestaurantFood>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<TripDay> TripDays => Set<TripDay>();
    public DbSet<TripItem> TripItems => Set<TripItem>();
    public DbSet<Media> Media => Set<Media>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasPostgresExtension("postgis");

        builder.Entity<AppUser>(entity =>
        {
            entity.ToTable("users");
            entity.Property(u => u.FullName).HasMaxLength(150).IsRequired();
            entity.Property(u => u.PreferredLanguage).HasMaxLength(10).IsRequired();
        });

        builder.Entity<IdentityRole<Guid>>().ToTable("roles");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("user_roles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");

        builder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("refresh_tokens");
            entity.HasKey(rt => rt.Id);
            entity.Property(rt => rt.TokenHash).HasMaxLength(128).IsRequired();
            entity.Property(rt => rt.ReplacedByTokenHash).HasMaxLength(128);
            entity.HasIndex(rt => rt.TokenHash).IsUnique();
            entity.HasOne(rt => rt.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(rt => rt.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Region>(entity =>
        {
            entity.ToTable("regions");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Slug).HasMaxLength(150).IsRequired();
            entity.Property(r => r.Name).HasMaxLength(200).IsRequired();
            entity.HasIndex(r => r.Slug).IsUnique();
            entity.HasQueryFilter(r => !r.IsDeleted);
        });

        builder.Entity<Category>(entity =>
        {
            entity.ToTable("categories");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Slug).HasMaxLength(150).IsRequired();
            entity.Property(c => c.Name).HasMaxLength(200).IsRequired();
            entity.HasIndex(c => c.Slug).IsUnique();
            entity.HasQueryFilter(c => !c.IsDeleted);
        });

        builder.Entity<Destination>(entity =>
        {
            entity.ToTable("destinations");
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Slug).HasMaxLength(150).IsRequired();
            entity.Property(d => d.Name).HasMaxLength(200).IsRequired();
            entity.Property(d => d.Summary).HasMaxLength(500).IsRequired();
            entity.Property(d => d.City).HasMaxLength(150);
            entity.Property(d => d.Address).HasMaxLength(300);
            entity.Property(d => d.BestTimeToVisit).HasMaxLength(200);
            entity.Property(d => d.VisitDurationHours).HasColumnType("numeric(6,1)");
            entity.Property(d => d.AverageRating).HasColumnType("numeric(2,1)");
            entity.Property(d => d.CoverImageUrl).HasMaxLength(500);
            entity.Property(d => d.CoverImageAlt).HasMaxLength(250);
            entity.Property(d => d.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(d => d.Activities).HasColumnType("text[]");
            entity.Property(d => d.Location).HasColumnType("geography(Point, 4326)");

            entity.HasIndex(d => d.Slug).IsUnique();
            entity.HasIndex(d => d.Location).HasMethod("gist");
            entity.HasIndex(d => new { d.Status, d.CategoryId, d.RegionId });

            entity.HasOne(d => d.Region)
                .WithMany(r => r.Destinations)
                .HasForeignKey(d => d.RegionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.Category)
                .WithMany(c => c.Destinations)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasQueryFilter(d => !d.IsDeleted);
        });

        builder.Entity<Media>(entity =>
        {
            entity.ToTable("media");
            entity.HasKey(m => m.Id);
            entity.Property(m => m.OwnerType).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(m => m.Url).HasMaxLength(500).IsRequired();
            entity.Property(m => m.PublicId).HasMaxLength(255);
            entity.Property(m => m.AltText).HasMaxLength(250);
            entity.HasIndex(m => new { m.OwnerType, m.OwnerId });
        });

        builder.Entity<Facility>(entity =>
        {
            entity.ToTable("facilities");
            entity.HasKey(f => f.Id);
            entity.Property(f => f.Slug).HasMaxLength(150).IsRequired();
            entity.Property(f => f.Name).HasMaxLength(200).IsRequired();
            entity.HasIndex(f => f.Slug).IsUnique();
            entity.HasQueryFilter(f => !f.IsDeleted);
        });

        builder.Entity<Accommodation>(entity =>
        {
            entity.ToTable("accommodations");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Slug).HasMaxLength(150).IsRequired();
            entity.Property(a => a.Name).HasMaxLength(200).IsRequired();
            entity.Property(a => a.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(a => a.Address).HasMaxLength(300);
            entity.Property(a => a.Phone).HasMaxLength(50);
            entity.Property(a => a.Email).HasMaxLength(200);
            entity.Property(a => a.Website).HasMaxLength(300);
            entity.Property(a => a.PriceMin).HasColumnType("numeric(10,2)");
            entity.Property(a => a.PriceMax).HasColumnType("numeric(10,2)");
            entity.Property(a => a.Currency).HasMaxLength(3).IsRequired();
            entity.Property(a => a.CoverImageUrl).HasMaxLength(500);
            entity.Property(a => a.CoverImageAlt).HasMaxLength(250);
            entity.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(a => a.AverageRating).HasColumnType("numeric(2,1)");
            entity.Property(a => a.Location).HasColumnType("geography(Point, 4326)");

            entity.HasIndex(a => a.Slug).IsUnique();
            entity.HasIndex(a => a.Location).HasMethod("gist");
            entity.HasIndex(a => new { a.Status, a.Type, a.PriceMin });

            entity.HasOne(a => a.Destination)
                .WithMany()
                .HasForeignKey(a => a.DestinationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasQueryFilter(a => !a.IsDeleted);
        });

        builder.Entity<AccommodationFacility>(entity =>
        {
            entity.ToTable("accommodation_facilities");
            entity.HasKey(af => new { af.AccommodationId, af.FacilityId });

            entity.HasOne(af => af.Accommodation)
                .WithMany(a => a.AccommodationFacilities)
                .HasForeignKey(af => af.AccommodationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(af => af.Facility)
                .WithMany(f => f.AccommodationFacilities)
                .HasForeignKey(af => af.FacilityId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasQueryFilter(af => !af.Accommodation.IsDeleted && !af.Facility.IsDeleted);
        });

        builder.Entity<Cuisine>(entity =>
        {
            entity.ToTable("cuisines");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Slug).HasMaxLength(150).IsRequired();
            entity.Property(c => c.Name).HasMaxLength(200).IsRequired();
            entity.HasIndex(c => c.Slug).IsUnique();
            entity.HasQueryFilter(c => !c.IsDeleted);
        });

        builder.Entity<DietaryTag>(entity =>
        {
            entity.ToTable("dietary_tags");
            entity.HasKey(dt => dt.Id);
            entity.Property(dt => dt.Slug).HasMaxLength(150).IsRequired();
            entity.Property(dt => dt.Name).HasMaxLength(200).IsRequired();
            entity.HasIndex(dt => dt.Slug).IsUnique();
            entity.HasQueryFilter(dt => !dt.IsDeleted);
        });

        builder.Entity<Food>(entity =>
        {
            entity.ToTable("foods");
            entity.HasKey(f => f.Id);
            entity.Property(f => f.Slug).HasMaxLength(150).IsRequired();
            entity.Property(f => f.Name).HasMaxLength(200).IsRequired();
            entity.Property(f => f.Ingredients).HasColumnType("text[]");
            entity.Property(f => f.CoverImageUrl).HasMaxLength(500);
            entity.Property(f => f.CoverImageAlt).HasMaxLength(250);
            entity.Property(f => f.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(f => f.Slug).IsUnique();
            entity.HasIndex(f => f.Status);
            entity.HasQueryFilter(f => !f.IsDeleted);
        });

        builder.Entity<Restaurant>(entity =>
        {
            entity.ToTable("restaurants");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Slug).HasMaxLength(150).IsRequired();
            entity.Property(r => r.Name).HasMaxLength(200).IsRequired();
            entity.Property(r => r.Address).HasMaxLength(300);
            entity.Property(r => r.Phone).HasMaxLength(50);
            entity.Property(r => r.OpeningHoursJson).HasColumnName("opening_hours").HasColumnType("jsonb");
            entity.Property(r => r.CoverImageUrl).HasMaxLength(500);
            entity.Property(r => r.CoverImageAlt).HasMaxLength(250);
            entity.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(r => r.AverageRating).HasColumnType("numeric(2,1)");
            entity.Property(r => r.Location).HasColumnType("geography(Point, 4326)");

            entity.HasIndex(r => r.Slug).IsUnique();
            entity.HasIndex(r => r.Location).HasMethod("gist");
            entity.HasIndex(r => new { r.Status, r.PriceLevel });

            entity.HasOne(r => r.Destination)
                .WithMany()
                .HasForeignKey(r => r.DestinationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasQueryFilter(r => !r.IsDeleted);
        });

        builder.Entity<FoodDietaryTag>(entity =>
        {
            entity.ToTable("food_dietary_tags");
            entity.HasKey(fdt => new { fdt.FoodId, fdt.DietaryTagId });

            entity.HasOne(fdt => fdt.Food)
                .WithMany(f => f.FoodDietaryTags)
                .HasForeignKey(fdt => fdt.FoodId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(fdt => fdt.DietaryTag)
                .WithMany(dt => dt.FoodDietaryTags)
                .HasForeignKey(fdt => fdt.DietaryTagId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasQueryFilter(fdt => !fdt.Food.IsDeleted && !fdt.DietaryTag.IsDeleted);
        });

        builder.Entity<DestinationFood>(entity =>
        {
            entity.ToTable("destination_foods");
            entity.HasKey(df => new { df.DestinationId, df.FoodId });

            entity.HasOne(df => df.Destination)
                .WithMany()
                .HasForeignKey(df => df.DestinationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(df => df.Food)
                .WithMany(f => f.DestinationFoods)
                .HasForeignKey(df => df.FoodId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasQueryFilter(df => !df.Destination.IsDeleted && !df.Food.IsDeleted);
        });

        builder.Entity<RestaurantCuisine>(entity =>
        {
            entity.ToTable("restaurant_cuisines");
            entity.HasKey(rc => new { rc.RestaurantId, rc.CuisineId });

            entity.HasOne(rc => rc.Restaurant)
                .WithMany(r => r.RestaurantCuisines)
                .HasForeignKey(rc => rc.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(rc => rc.Cuisine)
                .WithMany(c => c.RestaurantCuisines)
                .HasForeignKey(rc => rc.CuisineId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasQueryFilter(rc => !rc.Restaurant.IsDeleted && !rc.Cuisine.IsDeleted);
        });

        builder.Entity<RestaurantFood>(entity =>
        {
            entity.ToTable("restaurant_foods");
            entity.HasKey(rf => new { rf.RestaurantId, rf.FoodId });

            entity.HasOne(rf => rf.Restaurant)
                .WithMany(r => r.RestaurantFoods)
                .HasForeignKey(rf => rf.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(rf => rf.Food)
                .WithMany(f => f.RestaurantFoods)
                .HasForeignKey(rf => rf.FoodId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasQueryFilter(rf => !rf.Restaurant.IsDeleted && !rf.Food.IsDeleted);
        });

        builder.Entity<Favorite>(entity =>
        {
            entity.ToTable("favorites");
            entity.HasKey(f => f.Id);
            entity.Property(f => f.TargetType).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.HasIndex(f => new { f.UserId, f.TargetType, f.TargetId }).IsUnique();
            entity.HasIndex(f => f.UserId);

            entity.HasOne(f => f.User)
                .WithMany()
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Trip>(entity =>
        {
            entity.ToTable("trips");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Title).HasMaxLength(200).IsRequired();
            entity.Property(t => t.ShareToken).HasMaxLength(64);
            entity.HasIndex(t => t.UserId);
            entity.HasIndex(t => t.ShareToken).IsUnique();

            entity.HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasQueryFilter(t => !t.IsDeleted);
        });

        builder.Entity<TripDay>(entity =>
        {
            entity.ToTable("trip_days");
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Title).HasMaxLength(200);
            entity.HasIndex(d => new { d.TripId, d.DayNumber }).IsUnique();

            entity.HasOne(d => d.Trip)
                .WithMany(t => t.Days)
                .HasForeignKey(d => d.TripId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasQueryFilter(d => !d.Trip.IsDeleted);
        });

        builder.Entity<TripItem>(entity =>
        {
            entity.ToTable("trip_items");
            entity.HasKey(i => i.Id);
            entity.Property(i => i.TargetType).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.Property(i => i.StartTime).HasMaxLength(16);
            entity.HasIndex(i => new { i.TripDayId, i.SortOrder });

            entity.HasOne(i => i.TripDay)
                .WithMany(d => d.Items)
                .HasForeignKey(i => i.TripDayId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasQueryFilter(i => !i.TripDay.Trip.IsDeleted);
        });
    }
}
