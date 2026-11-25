using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers;

/// <summary>
/// Minimal, dependency-free endpoint used as a liveness smoke test and as a
/// stable target for integration tests. Replace/remove once real modules exist.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class PingController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "ok", service = "M2K n8n SaaS API" });
}
