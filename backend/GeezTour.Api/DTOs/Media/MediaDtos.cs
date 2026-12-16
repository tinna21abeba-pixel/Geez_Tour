using System.ComponentModel.DataAnnotations;
using GeezTour.Api.Models;

namespace GeezTour.Api.DTOs.Media;

public record MediaItemDto(
    Guid Id,
    string OwnerType,
    Guid OwnerId,
    string Url,
    string? PublicId,
    string? AltText,
    int SortOrder,
    bool IsCover,
    Guid? UploadedBy,
    DateTime CreatedAt);

public class UploadMediaFormRequest
{
    [Required]
    public IFormFile File { get; set; } = null!;

    [Required]
    public MediaOwnerType OwnerType { get; set; } = MediaOwnerType.Destination;

    [Required]
    public Guid OwnerId { get; set; }

    [MaxLength(250)]
    public string? AltText { get; set; }

    public int SortOrder { get; set; }
    public bool IsCover { get; set; }
}
