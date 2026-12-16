using GeezTour.Api.Data;
using GeezTour.Api.DTOs.Admin;
using GeezTour.Api.DTOs.Auth;
using GeezTour.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GeezTour.Api.Controllers;

[ApiController]
[Route("api/v1/admin")]
public class AdminController : ControllerBase
{
    private readonly UserManager<AppUser> _userManager;
    private readonly AppDbContext _dbContext;

    public AdminController(UserManager<AppUser> userManager, AppDbContext dbContext)
    {
        _userManager = userManager;
        _dbContext = dbContext;
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpGet("overview")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetOverviewAsync(CancellationToken cancellationToken)
    {
        var userCount = await _userManager.Users.CountAsync(u => !u.IsDeleted, cancellationToken);
        var publishedDestinations = await _dbContext.Destinations.CountAsync(d => d.Status == DestinationStatus.Published, cancellationToken);
        var draftDestinations = await _dbContext.Destinations.CountAsync(d => d.Status == DestinationStatus.Draft, cancellationToken);
        var archivedDestinations = await _dbContext.Destinations.CountAsync(d => d.Status == DestinationStatus.Archived, cancellationToken);
        var totalMedia = await _dbContext.Media.CountAsync(cancellationToken);

        return Ok(new
        {
            totalUsers = userCount,
            publishedDestinations,
            draftDestinations,
            archivedDestinations,
            totalMedia,
            roles = AppRoles.All,
            timestamp = DateTime.UtcNow
        });
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet("users")]
    [ProducesResponseType(typeof(IReadOnlyList<UserSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<UserSummaryDto>>> GetUsersAsync(CancellationToken cancellationToken)
    {
        var users = await _userManager.Users
            .Where(u => !u.IsDeleted)
            .OrderBy(u => u.Email)
            .ToListAsync(cancellationToken);

        var result = new List<UserSummaryDto>(users.Count);
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            result.Add(new UserSummaryDto(
                user.Id,
                user.Email ?? string.Empty,
                user.FullName,
                user.PreferredLanguage,
                roles.ToList()));
        }

        return Ok(result);
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPatch("users/{id:guid}/role")]
    [ProducesResponseType(typeof(UserSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUserRoleAsync(
        Guid id,
        [FromBody] UpdateUserRoleRequest request)
    {
        if (!AppRoles.All.Contains(request.Role))
        {
            return Problem(
                detail: $"Role must be one of: {string.Join(", ", AppRoles.All)}.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null || user.IsDeleted)
        {
            return Problem(detail: "User not found.", statusCode: StatusCodes.Status404NotFound);
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        await _userManager.AddToRoleAsync(user, request.Role);

        var updatedRoles = await _userManager.GetRolesAsync(user);
        return Ok(new UserSummaryDto(
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            user.PreferredLanguage,
            updatedRoles.ToList()));
    }
}
