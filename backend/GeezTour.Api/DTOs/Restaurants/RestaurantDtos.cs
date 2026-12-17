using GeezTour.Api.DTOs.Destinations;
using GeezTour.Api.DTOs.Lookups;

namespace GeezTour.Api.DTOs.Restaurants;

public record LinkedFoodDto(
    Guid Id,
    string Slug,
    string Name,
    bool IsVegetarian,
    bool IsFastingFriendly,
    string? CoverImageUrl);

public record RestaurantListItemDto(
    Guid Id,
    string Slug,
    string Name,
    string Description,
    Guid DestinationId,
    string DestinationName,
    string DestinationSlug,
    string? Address,
    double Latitude,
    double Longitude,
    short PriceLevel,
    decimal AverageRating,
    int ReviewCount,
    string Status,
    IReadOnlyList<LookupItemDto> Cuisines,
    IReadOnlyList<DestinationImageDto> Images);

public record RestaurantDetailDto(
    Guid Id,
    string Slug,
    string Name,
    string Description,
    Guid DestinationId,
    string DestinationName,
    string DestinationSlug,
    string? Address,
    double Latitude,
    double Longitude,
    string? Phone,
    Dictionary<string, string> OpeningHours,
    short PriceLevel,
    decimal AverageRating,
    int ReviewCount,
    string Status,
    IReadOnlyList<LookupItemDto> Cuisines,
    IReadOnlyList<DestinationImageDto> Images,
    IReadOnlyList<LinkedFoodDto> Foods,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public class RestaurantQueryParameters
{
    public string? Search { get; set; }
    public string? Cuisine { get; set; }
    public short? PriceLevel { get; set; }
    public decimal? MinRating { get; set; }
    public string? DietaryTag { get; set; }
    public string? Destination { get; set; }
    public string? Status { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 9;
}

public class CreateRestaurantRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid DestinationId { get; set; }
    public string? Address { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? Phone { get; set; }
    public Dictionary<string, string> OpeningHours { get; set; } = new();
    public short PriceLevel { get; set; } = 2;
    public string? CoverImageUrl { get; set; }
    public string? CoverImageAlt { get; set; }
    public List<Guid> CuisineIds { get; set; } = new();
    public List<Guid> FoodIds { get; set; } = new();
    public string Status { get; set; } = "Published";
}

public class UpdateRestaurantRequest : CreateRestaurantRequest
{
}

public class UpdateRestaurantStatusRequest
{
    public string Status { get; set; } = string.Empty;
}
