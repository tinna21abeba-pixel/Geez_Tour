namespace GeezTour.Api.Models;

public class Food : BaseEntity
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CulturalBackground { get; set; } = string.Empty;
    public List<string> Ingredients { get; set; } = new();
    public bool IsVegetarian { get; set; }
    public bool IsFastingFriendly { get; set; }
    public string? CoverImageUrl { get; set; }
    public string? CoverImageAlt { get; set; }
    public DestinationStatus Status { get; set; } = DestinationStatus.Draft;
    public ICollection<FoodDietaryTag> FoodDietaryTags { get; set; } = new List<FoodDietaryTag>();
    public ICollection<DestinationFood> DestinationFoods { get; set; } = new List<DestinationFood>();
    public ICollection<RestaurantFood> RestaurantFoods { get; set; } = new List<RestaurantFood>();
}
