using GeezTour.Api.DTOs.Map;
using GeezTour.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GeezTour.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/map")]
public class MapController : ControllerBase
{
    private readonly IMapService _mapService;

    public MapController(IMapService mapService)
    {
        _mapService = mapService;
    }

    [HttpGet("places")]
    [ProducesResponseType(typeof(IReadOnlyList<MapPlaceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetPlacesAsync(
        [FromQuery] string? bbox,
        [FromQuery] string? types,
        CancellationToken cancellationToken)
    {
        var result = await _mapService.GetPlacesInBoundingBoxAsync(bbox, types, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }

    [HttpGet("nearby")]
    [ProducesResponseType(typeof(IReadOnlyList<MapPlaceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetNearbyAsync(
        [FromQuery] double lat,
        [FromQuery] double lng,
        [FromQuery] string? type,
        [FromQuery] double radiusKm = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _mapService.GetNearbyByCoordinatesAsync(lat, lng, type, radiusKm, null, cancellationToken);
        if (!result.Succeeded)
        {
            return Problem(detail: result.ErrorMessage, statusCode: result.StatusCode);
        }

        return Ok(result.Data);
    }
}
