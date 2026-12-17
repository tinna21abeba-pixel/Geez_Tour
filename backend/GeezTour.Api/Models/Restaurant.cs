using NetTopologySuite.Geometries;

namespace GeezTour.Api.Models;

public class Restaurant : BaseEntity
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid DestinationId { get; set; }
    public Destination Destination { get; set; } = null!;
    public string? Address { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public Point Location { get; set; } = null!;
    public string? Phone { get; set; }
    public string? OpeningHoursJson { get; set; }
    public short PriceLevel { get; set; } = 2;
    public string? CoverImageUrl { get; set; }
    public string? CoverImageAlt { get; set; }
    public DestinationStatus Status { get; set; } = DestinationStatus.Draft;
    public decimal AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public ICollection<RestaurantCuisine> RestaurantCuisines { get; set; } = new List<RestaurantCuisine>();
    public ICollection<RestaurantFood> RestaurantFoods { get; set; } = new List<RestaurantFood>();
}
