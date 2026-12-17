using FluentValidation;
using GeezTour.Api.DTOs.Accommodations;
using GeezTour.Api.DTOs.Common;
using GeezTour.Api.Models;
using GeezTour.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeezTour.Api.Controllers;

[ApiController]
[Route("api/v1/accommodations")]
public class AccommodationsController : ControllerBase
{
    private readonly IAccommodationService _accommodationService;
    private readonly IValidator<CreateAccommodationRequest> _createValidator;
    private readonly IValidator<UpdateAccommodationRequest> _updateValidator;
    private readonly IValidator<UpdateAccommodationStatusRequest> _statusValidator;

    public AccommodationsController(
        IAccommodationService accommodationService,
        IValidator<CreateAccommodationRequest> createValidator,
        IValidator<UpdateAccommodationRequest> updateValidator,
        IValidator<UpdateAccommodationStatusRequest> statusValidator)
    {
        _accommodationService = accommodationService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _statusValidator = statusValidator;
    }

    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AccommodationListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AccommodationListItemDto>>> GetListAsync(
        [FromQuery] AccommodationQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _accommodationService.GetPublishedAsync(query, cancellationToken);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("{slug}")]
    [ProducesResponseType(typeof(AccommodationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBySlugAsync(
        string slug,
        CancellationToken cancellationToken)
    {
        var accommodation = await _accommodationService.GetPublishedBySlugAsync(slug, cancellationToken);
        if (accommodation is null)
        {
            return Problem(detail: "Accommodation not found.", statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(accommodation);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpGet("admin")]
    [ProducesResponseType(typeof(PagedResult<AccommodationListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AccommodationListItemDto>>> GetAdminListAsync(
        [FromQuery] AccommodationQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _accommodationService.GetAllForAdminAsync(query, cancellationToken);
        return Ok(result);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpGet("admin/{id:guid}")]
    [ProducesResponseType(typeof(AccommodationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAdminByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var accommodation = await _accommodationService.GetByIdForAdminAsync(id, cancellationToken);
        if (accommodation is null)
        {
            return Problem(detail: "Accommodation not found.", statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(accommodation);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpPost]
    [ProducesResponseType(typeof(AccommodationDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateAccommodationRequest request,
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

        var result = await _accommodationService.CreateAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return CreatedAtAction(nameof(GetBySlugAsync), new { slug = result.Data!.Slug }, result.Data);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(AccommodationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateAsync(
        Guid id,
        [FromBody] UpdateAccommodationRequest request,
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

        var result = await _accommodationService.UpdateAsync(id, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(AccommodationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatusAsync(
        Guid id,
        [FromBody] UpdateAccommodationStatusRequest request,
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

        var result = await _accommodationService.UpdateStatusAsync(id, request.Status, cancellationToken);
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
        var result = await _accommodationService.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return NoContent();
    }
}
