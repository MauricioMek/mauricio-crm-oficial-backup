using M2K.Application.Common.Interfaces;
using M2K.Infrastructure.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers;

[ApiController]
[Route("api/admin/security")]
[Authorize(Policy = "PlatformAdminOnly")]
public sealed class AdminSecurityController(IAdminPasswordSecurityService securityService) : ControllerBase
{
    [HttpPost("request-password-otp")]
    public async Task<ActionResult<AdminPasswordOtpRequestResult>> RequestPasswordOtp(CancellationToken cancellationToken)
    {
        var result = await securityService.RequestOtpAsync(cancellationToken);
        return result.ToActionResult();
    }

    [HttpPost("change-password")]
    public async Task<ActionResult<ChangeAdminPasswordResult>> ChangePassword(
        [FromBody] ChangeAdminPasswordRequest request, CancellationToken cancellationToken)
    {
        var result = await securityService.ChangePasswordAsync(request, cancellationToken);
        return result.ToActionResult();
    }
}
