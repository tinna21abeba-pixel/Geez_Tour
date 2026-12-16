namespace GeezTour.Api.DTOs.Destinations;

public record DestinationImageDto(Guid Id, string Url, string AltText, bool IsCover, int SortOrder);

public record DestinationListItemDto(
    Guid Id,
    string Slug,
    string Name,
    string Summary,
    string Category,
    string Region,
    string? City,
    double Latitude,
    double Longitude,
    string BestTimeToVisit,
    decimal? VisitDurationHours,
    decimal AverageRating,
    int ReviewCount,
    string Status,
    IReadOnlyList<DestinationImageDto> Images);

public record DestinationDetailDto(
    Guid Id,
    string Slug,
    string Name,
    string Summary,
    string Description,
    Guid CategoryId,
    string Category,
    Guid RegionId,
    string Region,
    string? City,
    string? Address,
    double Latitude,
    double Longitude,
    string BestTimeToVisit,
    string? EntryFeeInfo,
    decimal? VisitDurationHours,
    int? ElevationM,
    decimal AverageRating,
    int ReviewCount,
    string Status,
    IReadOnlyList<DestinationImageDto> Images,
    IReadOnlyList<string> Activities,
    DateTime CreatedAt,
    DateTime UpdatedAt);
