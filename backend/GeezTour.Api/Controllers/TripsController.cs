using System.IdentityModel.Tokens.Jwt;
using FluentValidation;
using GeezTour.Api.DTOs.Trips;
using GeezTour.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeezTour.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/trips")]
public class TripsController : ControllerBase
{
    private readonly ITripService _tripService;
    private readonly IValidator<CreateTripRequest> _createTripValidator;
    private readonly IValidator<UpdateTripRequest> _updateTripValidator;
    private readonly IValidator<CreateTripDayRequest> _createDayValidator;
    private readonly IValidator<UpdateTripDayRequest> _updateDayValidator;
    private readonly IValidator<CreateTripItemRequest> _createItemValidator;
    private readonly IValidator<UpdateTripItemRequest> _updateItemValidator;
    private readonly IValidator<ReorderTripItemsRequest> _reorderValidator;

    public TripsController(
        ITripService tripService,
        IValidator<CreateTripRequest> createTripValidator,
        IValidator<UpdateTripRequest> updateTripValidator,
        IValidator<CreateTripDayRequest> createDayValidator,
        IValidator<UpdateTripDayRequest> updateDayValidator,
        IValidator<CreateTripItemRequest> createItemValidator,
        IValidator<UpdateTripItemRequest> updateItemValidator,
        IValidator<ReorderTripItemsRequest> reorderValidator)
    {
        _tripService = tripService;
        _createTripValidator = createTripValidator;
        _updateTripValidator = updateTripValidator;
        _createDayValidator = createDayValidator;
        _updateDayValidator = updateDayValidator;
        _createItemValidator = createItemValidator;
        _updateItemValidator = updateItemValidator;
        _reorderValidator = reorderValidator;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TripSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyTripsAsync(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _tripService.GetMyTripsAsync(userId, cancellationToken);
        return Ok(result.Data);
    }

    [AllowAnonymous]
    [HttpGet("shared/{token}")]
    [ProducesResponseType(typeof(TripDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSharedTripAsync(string token, CancellationToken cancellationToken)
    {
        var result = await _tripService.GetSharedTripAsync(token, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TripDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _tripService.GetTripByIdAsync(userId, id, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpPost]
    [ProducesResponseType(typeof(TripDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateTripRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validation = await _createTripValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
        }

        var result = await _tripService.CreateTripAsync(userId, request, cancellationToken);
        return StatusCode(result.StatusCode, result.Data);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TripDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateAsync(
        Guid id,
        [FromBody] UpdateTripRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validation = await _updateTripValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
        }

        var result = await _tripService.UpdateTripAsync(userId, id, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpPost("{id:guid}/share")]
    [ProducesResponseType(typeof(TripDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateShareAsync(
        Guid id,
        [FromBody] UpdateTripShareRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _tripService.UpdateShareAsync(userId, id, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _tripService.DeleteTripAsync(userId, id, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return NoContent();
    }

    [HttpPost("{id:guid}/days")]
    [ProducesResponseType(typeof(TripDayDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddDayAsync(
        Guid id,
        [FromBody] CreateTripDayRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validation = await _createDayValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
        }

        var result = await _tripService.AddDayAsync(userId, id, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return StatusCode(result.StatusCode, result.Data);
    }

    [HttpPut("{id:guid}/days/{dayId:guid}")]
    [ProducesResponseType(typeof(TripDayDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateDayAsync(
        Guid id,
        Guid dayId,
        [FromBody] UpdateTripDayRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validation = await _updateDayValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
        }

        var result = await _tripService.UpdateDayAsync(userId, id, dayId, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpDelete("{id:guid}/days/{dayId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteDayAsync(
        Guid id,
        Guid dayId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _tripService.DeleteDayAsync(userId, id, dayId, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return NoContent();
    }

    [HttpPost("{id:guid}/days/{dayId:guid}/items")]
    [ProducesResponseType(typeof(TripItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddItemAsync(
        Guid id,
        Guid dayId,
        [FromBody] CreateTripItemRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validation = await _createItemValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
        }

        var result = await _tripService.AddItemAsync(userId, id, dayId, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return StatusCode(result.StatusCode, result.Data);
    }

    [HttpPut("{id:guid}/items/{itemId:guid}")]
    [ProducesResponseType(typeof(TripItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateItemAsync(
        Guid id,
        Guid itemId,
        [FromBody] UpdateTripItemRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validation = await _updateItemValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
        }

        var result = await _tripService.UpdateItemAsync(userId, id, itemId, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpPut("{id:guid}/days/{dayId:guid}/items/reorder")]
    [ProducesResponseType(typeof(TripDayDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReorderDayItemsAsync(
        Guid id,
        Guid dayId,
        [FromBody] ReorderTripItemsRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var validation = await _reorderValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));
        }

        var result = await _tripService.ReorderDayItemsAsync(userId, id, dayId, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpDelete("{id:guid}/items/{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteItemAsync(
        Guid id,
        Guid itemId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _tripService.DeleteItemAsync(userId, id, itemId, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return NoContent();
    }

    private bool TryGetUserId(out Guid userId)
    {
        var claim = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return Guid.TryParse(claim, out userId);
    }
}
