using GeezTour.Api.Data;
using GeezTour.Api.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace GeezTour.Api.Controllers;

[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public HealthController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [ProducesResponseType(typeof(HealthCheckResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HealthCheckResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<HealthCheckResponse>> CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            var connected = await _dbContext.Database.CanConnectAsync(cancellationToken);
            if (!connected)
            {
                return StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    new HealthCheckResponse("Unhealthy", "Disconnected", DateTime.UtcNow));
            }

            return Ok(new HealthCheckResponse("Healthy", "Connected", DateTime.UtcNow));
        }
        catch
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new HealthCheckResponse("Unhealthy", "Disconnected", DateTime.UtcNow));
        }
    }
}
