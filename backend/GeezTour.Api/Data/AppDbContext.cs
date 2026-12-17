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
    }
}
