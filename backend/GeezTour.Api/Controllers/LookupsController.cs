using GeezTour.Api.DTOs.Lookups;
using GeezTour.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeezTour.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1")]
public class LookupsController : ControllerBase
{
    private readonly IDestinationService _destinationService;
    private readonly IAccommodationService _accommodationService;
    private readonly IFoodService _foodService;
    private readonly IRestaurantService _restaurantService;

    public LookupsController(
        IDestinationService destinationService,
        IAccommodationService accommodationService,
        IFoodService foodService,
        IRestaurantService restaurantService)
    {
        _destinationService = destinationService;
        _accommodationService = accommodationService;
        _foodService = foodService;
        _restaurantService = restaurantService;
    }

    [HttpGet("regions")]
    [ProducesResponseType(typeof(IReadOnlyList<LookupItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LookupItemDto>>> GetRegionsAsync(CancellationToken cancellationToken)
    {
        var regions = await _destinationService.GetRegionsAsync(cancellationToken);
        return Ok(regions);
    }

    [HttpGet("categories")]
    [ProducesResponseType(typeof(IReadOnlyList<LookupItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LookupItemDto>>> GetCategoriesAsync(CancellationToken cancellationToken)
    {
        var categories = await _destinationService.GetCategoriesAsync(cancellationToken);
        return Ok(categories);
    }

    [HttpGet("facilities")]
    [ProducesResponseType(typeof(IReadOnlyList<LookupItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LookupItemDto>>> GetFacilitiesAsync(CancellationToken cancellationToken)
    {
        var facilities = await _accommodationService.GetFacilitiesAsync(cancellationToken);
        return Ok(facilities);
    }

    [HttpGet("cuisines")]
    [ProducesResponseType(typeof(IReadOnlyList<LookupItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LookupItemDto>>> GetCuisinesAsync(CancellationToken cancellationToken)
    {
        var cuisines = await _restaurantService.GetCuisinesAsync(cancellationToken);
        return Ok(cuisines);
    }

    [HttpGet("dietary-tags")]
    [ProducesResponseType(typeof(IReadOnlyList<LookupItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LookupItemDto>>> GetDietaryTagsAsync(CancellationToken cancellationToken)
    {
        var tags = await _foodService.GetDietaryTagsAsync(cancellationToken);
        return Ok(tags);
    }
}
