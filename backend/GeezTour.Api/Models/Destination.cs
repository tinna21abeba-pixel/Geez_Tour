using NetTopologySuite.Geometries;

namespace GeezTour.Api.Models;

public class Destination : BaseEntity
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid RegionId { get; set; }
    public Region Region { get; set; } = null!;
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public string? City { get; set; }
    public string? Address { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public Point Location { get; set; } = null!;
    public string BestTimeToVisit { get; set; } = string.Empty;
    public string? EntryFeeInfo { get; set; }
    public decimal? VisitDurationHours { get; set; }
    public int? ElevationM { get; set; }
    public string? CoverImageUrl { get; set; }
    public string? CoverImageAlt { get; set; }
    public List<string> Activities { get; set; } = new();
    public DestinationStatus Status { get; set; } = DestinationStatus.Draft;
    public decimal AverageRating { get; set; }
    public int ReviewCount { get; set; }
}
