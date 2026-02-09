using Microsoft.AspNetCore.Mvc;
using PagueVeloz.Api.Extensions;

namespace PagueVeloz.Api.Controllers;

/// <summary>
/// Controller para verificação de saúde da aplicação.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public sealed class HealthController : ControllerBase
{
    /// <summary>
    /// Verifica se a aplicação está operacional.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        var healthInfo = new
        {
            Status = "Healthy",
            Service = "PagueVeloz Transaction Platform",
            Version = "1.0.0",
            Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production",
            Timestamp = DateTime.UtcNow
        };

        return Ok(ApiResponse<object>.Ok(healthInfo));
    }
}
