namespace GeezTour.Api.Models;

public class AccommodationFacility
{
    public Guid AccommodationId { get; set; }
    public Accommodation Accommodation { get; set; } = null!;
    public Guid FacilityId { get; set; }
    public Facility Facility { get; set; } = null!;
}
