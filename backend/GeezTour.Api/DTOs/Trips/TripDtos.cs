namespace GeezTour.Api.DTOs.Trips;

public record TripSummaryDto(
    Guid Id,
    string Title,
    DateOnly? StartDate,
    DateOnly? EndDate,
    string? Notes,
    bool IsPublic,
    string? ShareToken,
    int DayCount,
    int ItemCount,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record TripDetailDto(
    Guid Id,
    string Title,
    DateOnly? StartDate,
    DateOnly? EndDate,
    string? Notes,
    bool IsPublic,
    string? ShareToken,
    string OwnerName,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<TripDayDto> Days);

public record TripDayDto(
    Guid Id,
    int DayNumber,
    string? Title,
    IReadOnlyList<TripItemDto> Items);

public record TripItemDto(
    Guid Id,
    Guid TripDayId,
    string TargetType,
    Guid TargetId,
    string Slug,
    string Title,
    string? Subtitle,
    string? ImageUrl,
    string? ImageAlt,
    double? Latitude,
    double? Longitude,
    int SortOrder,
    string? StartTime,
    string? Notes);

public record CreateTripRequest(
    string Title,
    DateOnly? StartDate,
    DateOnly? EndDate,
    string? Notes,
    int? InitialDays);

public record UpdateTripRequest(
    string Title,
    DateOnly? StartDate,
    DateOnly? EndDate,
    string? Notes,
    bool IsPublic);

public record UpdateTripShareRequest(
    bool IsPublic,
    bool RegenerateToken = false);

public record CreateTripDayRequest(
    string? Title,
    int? DayNumber);

public record UpdateTripDayRequest(
    string? Title);

public record CreateTripItemRequest(
    string TargetType,
    Guid TargetId,
    int? SortOrder,
    string? StartTime,
    string? Notes);

public record UpdateTripItemRequest(
    Guid? TripDayId,
    int? SortOrder,
    string? StartTime,
    string? Notes);

public record ReorderTripItemsRequest(
    IReadOnlyList<Guid> ItemIds);
