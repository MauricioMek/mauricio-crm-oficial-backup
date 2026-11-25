using System.Text.Json;
using M2K.Application.Features.Integrations.Commands.ProcessPublicWebhook;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers;

[ApiController]
[Route("api/public/webhooks")]
[AllowAnonymous]
public sealed class PublicWebhooksController(ISender mediator) : ControllerBase
{
    [HttpPost("{token}")]
    public async Task<IActionResult> ReceiveWebhook(
        string token,
        [FromBody] JsonElement payload,
        [FromQuery] string? eventType = null,
        [FromHeader(Name = "X-Event-Type")] string? headerEventType = null,
        CancellationToken cancellationToken = default)
    {
        var resolvedEventType = eventType ?? headerEventType ?? "webhook";
        var command = new ProcessPublicWebhookCommand(token, resolvedEventType, payload);
        var result = await mediator.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error?.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            if (result.Error?.Code == "inactive")
            {
                return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error?.Code, message = result.Error?.Message });
        }

        return Ok(result.Value);
    }
}
