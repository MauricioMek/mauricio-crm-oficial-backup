using M2K.Application.Common.Interfaces;
using M2K.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace M2K_n8n_Saas.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();

        var result = await authService.LoginAsync(request, ipAddress, userAgent, cancellationToken);
        if (result.IsFailure)
        {
            var statusCode = result.Error!.Code switch
            {
                "VALIDATION_ERROR" => StatusCodes.Status400BadRequest,
                "FORBIDDEN" => StatusCodes.Status403Forbidden,
                _ => StatusCodes.Status401Unauthorized
            };

            return StatusCode(statusCode, new
            {
                error = result.Error.Code,
                message = result.Error.Message
            });
        }

        return Ok(result.Value);
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken)
    {
        var result = await authService.GetCurrentUserInfoAsync(cancellationToken);
        if (result.IsFailure)
        {
            return Unauthorized(new
            {
                error = result.Error!.Code,
                message = result.Error.Message
            });
        }

        return Ok(result.Value);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var authHeader = Request.Headers.Authorization.FirstOrDefault();
        var rawToken = authHeader?.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) == true
            ? authHeader["Bearer ".Length..].Trim()
            : string.Empty;

        await authService.LogoutAsync(rawToken, cancellationToken);
        return Ok(new { message = "Sessão encerrada com sucesso." });
    }

    [HttpGet("test-permission")]
    [RequirePermission("crm.leads.read")]
    public IActionResult TestPermission()
    {
        return Ok(new
        {
            success = true,
            message = "Permissão crm.leads.read validada com sucesso."
        });
    }
}
