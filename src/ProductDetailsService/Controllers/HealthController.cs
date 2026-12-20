using Microsoft.AspNetCore.Mvc;

namespace ProductDetailsService.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Get() =>
        Ok(new { status = "Healthy", service = "ProductDetailsService" });
}
