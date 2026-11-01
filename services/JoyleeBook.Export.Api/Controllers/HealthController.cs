using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JoyleeBook.Export.Api.Controllers;

[ApiController]
[Route("api/export/health")]
[AllowAnonymous]
public sealed class HealthController : ControllerBase
{
    // Export không có database; health của service chỉ xác nhận tiến trình đang chạy.
    [HttpGet]
    [ProducesResponseType(typeof(ServiceHealth), StatusCodes.Status200OK)]
    public IActionResult Get() => Ok(new ServiceHealth("Export", "Healthy"));
}

public sealed record ServiceHealth(string Service, string Status);
