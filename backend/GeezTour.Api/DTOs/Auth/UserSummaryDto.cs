namespace GeezTour.Api.DTOs.Auth;

public record UserSummaryDto(
    Guid Id,
    string Email,
    string FullName,
    string PreferredLanguage,
    IReadOnlyList<string> Roles);
