namespace GeezTour.Api.Models;

public class FoodDietaryTag
{
    public Guid FoodId { get; set; }
    public Food Food { get; set; } = null!;
    public Guid DietaryTagId { get; set; }
    public DietaryTag DietaryTag { get; set; } = null!;
}

public class DestinationFood
{
    public Guid DestinationId { get; set; }
    public Destination Destination { get; set; } = null!;
    public Guid FoodId { get; set; }
    public Food Food { get; set; } = null!;
}

public class RestaurantCuisine
{
    public Guid RestaurantId { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
    public Guid CuisineId { get; set; }
    public Cuisine Cuisine { get; set; } = null!;
}

public class RestaurantFood
{
    public Guid RestaurantId { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
    public Guid FoodId { get; set; }
    public Food Food { get; set; } = null!;
}
