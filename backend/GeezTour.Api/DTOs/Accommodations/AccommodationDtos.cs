using GeezTour.Api.DTOs.Destinations;
using GeezTour.Api.DTOs.Lookups;

namespace GeezTour.Api.DTOs.Accommodations;

public record AccommodationListItemDto(
    Guid Id,
    string Slug,
    string Name,
    string Description,
    string Type,
    Guid DestinationId,
    string DestinationName,
    string DestinationSlug,
    string? Address,
    double Latitude,
    double Longitude,
    decimal PriceMin,
    decimal PriceMax,
    string Currency,
    short? StarRating,
    decimal AverageRating,
    int ReviewCount,
    string Status,
    IReadOnlyList<LookupItemDto> Facilities,
    IReadOnlyList<DestinationImageDto> Images);

public record AccommodationDetailDto(
    Guid Id,
    string Slug,
    string Name,
    string Description,
    string Type,
    Guid DestinationId,
    string DestinationName,
    string DestinationSlug,
    string? Address,
    double Latitude,
    double Longitude,
    string? Phone,
    string? Email,
    string? Website,
    decimal PriceMin,
    decimal PriceMax,
    string Currency,
    short? StarRating,
    decimal AverageRating,
    int ReviewCount,
    string Status,
    IReadOnlyList<LookupItemDto> Facilities,
    IReadOnlyList<DestinationImageDto> Images,
    DateTime CreatedAt,
    DateTime UpdatedAt);
