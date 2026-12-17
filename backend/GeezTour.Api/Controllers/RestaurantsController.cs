using FluentValidation;
using GeezTour.Api.DTOs.Common;
using GeezTour.Api.DTOs.Restaurants;
using GeezTour.Api.Models;
using GeezTour.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeezTour.Api.Controllers;

[ApiController]
[Route("api/v1/restaurants")]
public class RestaurantsController : ControllerBase
{
    private readonly IRestaurantService _restaurantService;
    private readonly IValidator<CreateRestaurantRequest> _createValidator;
    private readonly IValidator<UpdateRestaurantRequest> _updateValidator;
    private readonly IValidator<UpdateRestaurantStatusRequest> _statusValidator;

    public RestaurantsController(
        IRestaurantService restaurantService,
        IValidator<CreateRestaurantRequest> createValidator,
        IValidator<UpdateRestaurantRequest> updateValidator,
        IValidator<UpdateRestaurantStatusRequest> statusValidator)
    {
        _restaurantService = restaurantService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _statusValidator = statusValidator;
    }

    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<RestaurantListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<RestaurantListItemDto>>> GetListAsync(
        [FromQuery] RestaurantQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _restaurantService.GetPublishedAsync(query, cancellationToken);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("{slug}")]
    [ProducesResponseType(typeof(RestaurantDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBySlugAsync(
        string slug,
        CancellationToken cancellationToken)
    {
        var restaurant = await _restaurantService.GetPublishedBySlugAsync(slug, cancellationToken);
        if (restaurant is null)
        {
            return Problem(detail: "Restaurant not found.", statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(restaurant);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpGet("admin")]
    [ProducesResponseType(typeof(PagedResult<RestaurantListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<RestaurantListItemDto>>> GetAdminListAsync(
        [FromQuery] RestaurantQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _restaurantService.GetAllForAdminAsync(query, cancellationToken);
        return Ok(result);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpGet("admin/{id:guid}")]
    [ProducesResponseType(typeof(RestaurantDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAdminByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var restaurant = await _restaurantService.GetByIdForAdminAsync(id, cancellationToken);
        if (restaurant is null)
        {
            return Problem(detail: "Restaurant not found.", statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(restaurant);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpPost]
    [ProducesResponseType(typeof(RestaurantDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateRestaurantRequest request,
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

        var result = await _restaurantService.CreateAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return CreatedAtAction(nameof(GetBySlugAsync), new { slug = result.Data!.Slug }, result.Data);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(RestaurantDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateAsync(
        Guid id,
        [FromBody] UpdateRestaurantRequest request,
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

        var result = await _restaurantService.UpdateAsync(id, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(RestaurantDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatusAsync(
        Guid id,
        [FromBody] UpdateRestaurantStatusRequest request,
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

        var result = await _restaurantService.UpdateStatusAsync(id, request.Status, cancellationToken);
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
        var result = await _restaurantService.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return NoContent();
    }
}
