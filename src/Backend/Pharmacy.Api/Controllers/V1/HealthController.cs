using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Api.Contracts;

namespace Pharmacy.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public ActionResult<ApiResponse<object>> Get()
    {
        return Ok(ApiResponse<object>.Ok(
            new
            {
                Service = "Pharmacy.Api",
                Version = "1.0",
                UtcNow = DateTime.UtcNow,
                Status = "Healthy"
            },
            traceId: HttpContext.TraceIdentifier));
    }
}
