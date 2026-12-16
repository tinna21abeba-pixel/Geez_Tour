namespace GeezTour.Api.Models;

public class Media
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public MediaOwnerType OwnerType { get; set; }
    public Guid OwnerId { get; set; }
    public string Url { get; set; } = string.Empty;
    public string? PublicId { get; set; }
    public string? AltText { get; set; }
    public int SortOrder { get; set; }
    public bool IsCover { get; set; }
    public Guid? UploadedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
