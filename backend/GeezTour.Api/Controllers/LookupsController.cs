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

    public LookupsController(
        IDestinationService destinationService,
        IAccommodationService accommodationService)
    {
        _destinationService = destinationService;
        _accommodationService = accommodationService;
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
}
