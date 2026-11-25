using M2K.Application.Features.Attendance;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/attendance")]
[Authorize]
public sealed class AttendanceController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [RequirePermission(CrmPermissions.Communication.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ListAttendanceConversationsQuery(), cancellationToken);
        if (result.IsFailure) return Unauthorized(new { error = result.Error!.Code, message = result.Error.Message });
        return Ok(result.Value);
    }

    [HttpPatch("{phone}/ai-toggle")]
    [RequirePermission(CrmPermissions.Communication.Write)]
    public async Task<IActionResult> ToggleAi(string phone, [FromBody] ToggleAiBody? body, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ToggleConversationAiCommand(phone, body?.IsAiMuted), cancellationToken);
        if (result.IsFailure)
            return result.Error!.Code == "unauthorized"
                ? Unauthorized(new { error = result.Error.Code, message = result.Error.Message })
                : BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        return Ok(new { phone, isAiMuted = result.Value });
    }

    public sealed record ToggleAiBody(bool? IsAiMuted);
}
