namespace GeezTour.Api.Models;

public class Trip : BaseEntity
{
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? Notes { get; set; }
    public bool IsPublic { get; set; }
    public string? ShareToken { get; set; }
    public List<TripDay> Days { get; set; } = new();
}

public class TripDay
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TripId { get; set; }
    public Trip Trip { get; set; } = null!;
    public int DayNumber { get; set; }
    public string? Title { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public List<TripItem> Items { get; set; } = new();
}

public class TripItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TripDayId { get; set; }
    public TripDay TripDay { get; set; } = null!;
    public FavoriteTargetType TargetType { get; set; }
    public Guid TargetId { get; set; }
    public int SortOrder { get; set; }
    public string? StartTime { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
