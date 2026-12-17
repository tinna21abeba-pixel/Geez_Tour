using GeezTour.Api.DTOs.Destinations;
using GeezTour.Api.DTOs.Lookups;

namespace GeezTour.Api.DTOs.Foods;

public record LinkedDestinationDto(
    Guid Id,
    string Slug,
    string Name,
    string Region);

public record LinkedRestaurantDto(
    Guid Id,
    string Slug,
    string Name,
    string DestinationName,
    short PriceLevel,
    decimal AverageRating,
    string? CoverImageUrl);

public record FoodListItemDto(
    Guid Id,
    string Slug,
    string Name,
    string Description,
    string CulturalBackground,
    IReadOnlyList<string> Ingredients,
    bool IsVegetarian,
    bool IsFastingFriendly,
    string Status,
    IReadOnlyList<LookupItemDto> DietaryTags,
    IReadOnlyList<DestinationImageDto> Images);

public record FoodDetailDto(
    Guid Id,
    string Slug,
    string Name,
    string Description,
    string CulturalBackground,
    IReadOnlyList<string> Ingredients,
    bool IsVegetarian,
    bool IsFastingFriendly,
    string Status,
    IReadOnlyList<LookupItemDto> DietaryTags,
    IReadOnlyList<DestinationImageDto> Images,
    IReadOnlyList<LinkedDestinationDto> Destinations,
    IReadOnlyList<LinkedRestaurantDto> Restaurants,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public class FoodQueryParameters
{
    public string? Search { get; set; }
    public string? DietaryTag { get; set; }
    public string? Destination { get; set; }
    public bool? IsVegetarian { get; set; }
    public bool? IsFastingFriendly { get; set; }
    public string? Status { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 9;
}

public class CreateFoodRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string Description { get; set; } = string.Empty;
    public string CulturalBackground { get; set; } = string.Empty;
    public List<string> Ingredients { get; set; } = new();
    public bool IsVegetarian { get; set; }
    public bool IsFastingFriendly { get; set; }
    public string? CoverImageUrl { get; set; }
    public string? CoverImageAlt { get; set; }
    public List<Guid> DietaryTagIds { get; set; } = new();
    public List<Guid> DestinationIds { get; set; } = new();
    public string Status { get; set; } = "Published";
}

public class UpdateFoodRequest : CreateFoodRequest
{
}

public class UpdateFoodStatusRequest
{
    public string Status { get; set; } = string.Empty;
}
