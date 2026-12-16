namespace GeezTour.Api.Models;

public class Category : BaseEntity
{
    public string Slug { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ICollection<Destination> Destinations { get; set; } = new List<Destination>();
}
