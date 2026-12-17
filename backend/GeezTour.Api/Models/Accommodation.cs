using NetTopologySuite.Geometries;

namespace GeezTour.Api.Models;

public class Accommodation : BaseEntity
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public AccommodationType Type { get; set; } = AccommodationType.Standard;
    public Guid DestinationId { get; set; }
    public Destination Destination { get; set; } = null!;
    public string? Address { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public Point Location { get; set; } = null!;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public decimal PriceMin { get; set; }
    public decimal PriceMax { get; set; }
    public string Currency { get; set; } = "USD";
    public short? StarRating { get; set; }
    public string? CoverImageUrl { get; set; }
    public string? CoverImageAlt { get; set; }
    public DestinationStatus Status { get; set; } = DestinationStatus.Draft;
    public decimal AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public ICollection<AccommodationFacility> AccommodationFacilities { get; set; } = new List<AccommodationFacility>();
}
