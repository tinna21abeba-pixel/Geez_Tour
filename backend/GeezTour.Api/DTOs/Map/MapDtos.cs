namespace GeezTour.Api.DTOs.Map;

public record MapPlaceDto(
    Guid Id,
    string Type,
    string Slug,
    string Name,
    string Summary,
    string Category,
    string Region,
    string? City,
    double Latitude,
    double Longitude,
    decimal AverageRating,
    int ReviewCount,
    string? ImageUrl,
    string? ImageAlt,
    double? DistanceKm,
    decimal? PriceMin = null,
    decimal? PriceMax = null,
    string? Currency = null,
    short? PriceLevel = null);
