using System.ComponentModel.DataAnnotations;

namespace GeezTour.Api.DTOs.Admin;

public class UpdateUserRoleRequest
{
    [Required]
    public string Role { get; set; } = string.Empty;
}
