namespace GeezTour.Api.Models;

public class Facility : BaseEntity
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ICollection<AccommodationFacility> AccommodationFacilities { get; set; } = new List<AccommodationFacility>();
}
