namespace GeezTour.Api.DTOs.Favorites;

public record FavoriteItemDto(
    Guid Id,
    string TargetType,
    Guid TargetId,
    string Slug,
    string Name,
    string Summary,
    string Subtitle,
    string? ImageUrl,
    string? ImageAlt,
    DateTime CreatedAt);
