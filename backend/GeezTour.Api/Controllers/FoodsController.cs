using FluentValidation;
using GeezTour.Api.DTOs.Common;
using GeezTour.Api.DTOs.Foods;
using GeezTour.Api.Models;
using GeezTour.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeezTour.Api.Controllers;

[ApiController]
[Route("api/v1/foods")]
public class FoodsController : ControllerBase
{
    private readonly IFoodService _foodService;
    private readonly IValidator<CreateFoodRequest> _createValidator;
    private readonly IValidator<UpdateFoodRequest> _updateValidator;
    private readonly IValidator<UpdateFoodStatusRequest> _statusValidator;

    public FoodsController(
        IFoodService foodService,
        IValidator<CreateFoodRequest> createValidator,
        IValidator<UpdateFoodRequest> updateValidator,
        IValidator<UpdateFoodStatusRequest> statusValidator)
    {
        _foodService = foodService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _statusValidator = statusValidator;
    }

    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<FoodListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<FoodListItemDto>>> GetListAsync(
        [FromQuery] FoodQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _foodService.GetPublishedAsync(query, cancellationToken);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("{slug}")]
    [ProducesResponseType(typeof(FoodDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBySlugAsync(
        string slug,
        CancellationToken cancellationToken)
    {
        var food = await _foodService.GetPublishedBySlugAsync(slug, cancellationToken);
        if (food is null)
        {
            return Problem(detail: "Food not found.", statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(food);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpGet("admin")]
    [ProducesResponseType(typeof(PagedResult<FoodListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<FoodListItemDto>>> GetAdminListAsync(
        [FromQuery] FoodQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _foodService.GetAllForAdminAsync(query, cancellationToken);
        return Ok(result);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpGet("admin/{id:guid}")]
    [ProducesResponseType(typeof(FoodDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAdminByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var food = await _foodService.GetByIdForAdminAsync(id, cancellationToken);
        if (food is null)
        {
            return Problem(detail: "Food not found.", statusCode: StatusCodes.Status404NotFound);
        }

        return Ok(food);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpPost]
    [ProducesResponseType(typeof(FoodDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateFoodRequest request,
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

        var result = await _foodService.CreateAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return CreatedAtAction(nameof(GetBySlugAsync), new { slug = result.Data!.Slug }, result.Data);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(FoodDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateAsync(
        Guid id,
        [FromBody] UpdateFoodRequest request,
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

        var result = await _foodService.UpdateAsync(id, request, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.ContentManager}")]
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(FoodDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatusAsync(
        Guid id,
        [FromBody] UpdateFoodStatusRequest request,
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

        var result = await _foodService.UpdateStatusAsync(id, request.Status, cancellationToken);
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
        var result = await _foodService.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return NoContent();
    }
}
