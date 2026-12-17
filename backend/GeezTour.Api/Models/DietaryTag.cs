namespace GeezTour.Api.Models;

public class DietaryTag : BaseEntity
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ICollection<FoodDietaryTag> FoodDietaryTags { get; set; } = new List<FoodDietaryTag>();
}
