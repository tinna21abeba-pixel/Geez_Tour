namespace GeezTour.Api.DTOs.Destinations;

public class DestinationQueryParameters
{
    public string? Search { get; set; }
    public string? Category { get; set; }
    public string? Region { get; set; }
    public string? Season { get; set; }
    public string? Status { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 9;
}

public class CreateDestinationRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid RegionId { get; set; }
    public Guid CategoryId { get; set; }
    public string? City { get; set; }
    public string? Address { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string BestTimeToVisit { get; set; } = string.Empty;
    public string? EntryFeeInfo { get; set; }
    public decimal? VisitDurationHours { get; set; }
    public int? ElevationM { get; set; }
    public string? CoverImageUrl { get; set; }
    public string? CoverImageAlt { get; set; }
    public List<string> Activities { get; set; } = new();
    public string Status { get; set; } = "Published";
}

public class UpdateDestinationRequest : CreateDestinationRequest
{
}

public class UpdateDestinationStatusRequest
{
    public string Status { get; set; } = string.Empty;
}
