namespace GeezTour.Api.DTOs.Lookups;

public record LookupItemDto(
    Guid Id,
    string Slug,
    string Name,
    string? Description);
