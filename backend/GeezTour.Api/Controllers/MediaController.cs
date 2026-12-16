using System.IdentityModel.Tokens.Jwt;
using GeezTour.Api.DTOs.Media;
using GeezTour.Api.Models;
using GeezTour.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeezTour.Api.Controllers;

[ApiController]
[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
[Route("api/v1/media")]
public class MediaController : ControllerBase
{
    private readonly IMediaService _mediaService;

    public MediaController(IMediaService mediaService)
    {
        _mediaService = mediaService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MediaItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MediaItemDto>>> GetByOwnerAsync(
        [FromQuery] MediaOwnerType ownerType,
        [FromQuery] Guid ownerId,
        CancellationToken cancellationToken)
    {
        var items = await _mediaService.GetByOwnerAsync(ownerType, ownerId, cancellationToken);
        return Ok(items);
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [ProducesResponseType(typeof(MediaItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UploadAsync(
        [FromForm] UploadMediaFormRequest request,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        Guid? uploadedBy = Guid.TryParse(userIdClaim, out var parsed) ? parsed : null;

        var result = await _mediaService.UploadAsync(request, uploadedBy, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return StatusCode(result.StatusCode, result.Data);
    }

    [HttpPatch("{id:guid}/cover")]
    [ProducesResponseType(typeof(MediaItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetCoverAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediaService.SetCoverAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediaService.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return NoContent();
    }
}
