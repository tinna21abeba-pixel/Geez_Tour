using FluentValidation;
using GeezTour.Api.DTOs.Common;
using GeezTour.Api.DTOs.Destinations;
using GeezTour.Api.DTOs.Map;
using GeezTour.Api.Models;
using GeezTour.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeezTour.Api.Controllers;

[ApiController]
[Route("api/v1/destinations")]
public class DestinationsController : ControllerBase
{
    private readonly IDestinationService _destinationService;
    private readonly IMapService _mapService;
    private readonly IValidator<CreateDestinationRequest> _createValidator;
    private readonly IValidator<UpdateDestinationRequest> _updateValidator;
    private readonly IValidator<UpdateDestinationStatusRequest> _statusValidator;

    public DestinationsController(
        IDestinationService destinationService,
        IMapService mapService,
        IValidator<CreateDestinationRequest> createValidator,
        IValidator<UpdateDestinationRequest> updateValidator,
        IValidator<UpdateDestinationStatusRequest> statusValidator)
    {
        _destinationService = destinationService;
        _mapService = mapService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _statusValidator = statusValidator;
    }

    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<DestinationListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<DestinationListItemDto>>> GetListAsync(
        [FromQuery] DestinationQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _destinationService.GetPublishedAsync(query, cancellationToken);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("{slug}")]
    [ProducesResponseType(typeof(DestinationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBySlugAsync(
        string slug,
        CancellationToken cancellationToken)
    {
        var destination = await _destinationService.GetPublishedBySlugAsync(slug, cancellationToken);
        if (destination is null)
        {
            return Problem(detail: "Destination not found.", statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(destination);
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}/nearby")]
    [ProducesResponseType(typeof(IReadOnlyList<MapPlaceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetNearbyAsync(
        Guid id,
        [FromQuery] string? type,
        [FromQuery] double radiusKm = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _mapService.GetNearbyByDestinationAsync(id, type, radiusKm, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpGet("admin")]
    [ProducesResponseType(typeof(PagedResult<DestinationListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<DestinationListItemDto>>> GetAdminListAsync(
        [FromQuery] DestinationQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _destinationService.GetAllForAdminAsync(query, cancellationToken);
        return Ok(result);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpGet("admin/{id:guid}")]
    [ProducesResponseType(typeof(DestinationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAdminByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var destination = await _destinationService.GetByIdForAdminAsync(id, cancellationToken);
        if (destination is null)
        {
            return Problem(detail: "Destination not found.", statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(destination);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpPost]
    [ProducesResponseType(typeof(DestinationDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateDestinationRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
            return ValidationProblem(ModelState);
        }

        var result = await _destinationService.CreateAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return CreatedAtAction(nameof(GetBySlugAsync), new { slug = result.Data!.Slug }, result.Data);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(DestinationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateAsync(
        Guid id,
        [FromBody] UpdateDestinationRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
            return ValidationProblem(ModelState);
        }

        var result = await _destinationService.UpdateAsync(id, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(DestinationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatusAsync(
        Guid id,
        [FromBody] UpdateDestinationStatusRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await _statusValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
            return ValidationProblem(ModelState);
        }

        var result = await _destinationService.UpdateStatusAsync(id, request.Status, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await _destinationService.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return NoContent();
    }
}
