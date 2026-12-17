namespace GeezTour.Api.DTOs.Accommodations;

public class AccommodationQueryParameters
{
    public string? Search { get; set; }
    public string? Type { get; set; }
    public string? Destination { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public decimal? MinRating { get; set; }
    public string? Facilities { get; set; }
    public string? Status { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 9;
}

public class CreateAccommodationRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Type { get; set; } = "Standard";
    public Guid DestinationId { get; set; }
    public string? Address { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public decimal PriceMin { get; set; }
    public decimal PriceMax { get; set; }
    public string Currency { get; set; } = "USD";
    public short? StarRating { get; set; }
    public string? CoverImageUrl { get; set; }
    public string? CoverImageAlt { get; set; }
    public List<Guid> FacilityIds { get; set; } = new();
    public string Status { get; set; } = "Published";
}

public class UpdateAccommodationRequest : CreateAccommodationRequest
{
}

public class UpdateAccommodationStatusRequest
{
    public string Status { get; set; } = string.Empty;
}
