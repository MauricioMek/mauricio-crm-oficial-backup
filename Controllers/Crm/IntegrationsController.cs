using M2K.Application.Features.Integrations.Commands.CreateIntegrationConnection;
using M2K.Application.Features.Integrations.Commands.DeleteIntegrationConnection;
using M2K.Application.Features.Integrations.Commands.RegenerateWebhookToken;
using M2K.Application.Features.Integrations.Commands.UpdateIntegrationConnection;
using M2K.Application.Features.Integrations.Queries.GetIntegrationConnectionById;
using M2K.Application.Features.Integrations.Queries.GetIntegrationConnections;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/integrations")]
[Authorize]
public sealed class IntegrationsController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [RequirePermission(CrmPermissions.Integrations.Read)]
    public async Task<IActionResult> GetIntegrations(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetIntegrationConnectionsQuery(), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(CrmPermissions.Integrations.Read)]
    public async Task<IActionResult> GetIntegrationById(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetIntegrationConnectionByIdQuery(id), cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPost]
    [RequirePermission(CrmPermissions.Integrations.Manage)]
    public async Task<IActionResult> CreateIntegration(
        [FromBody] CreateIntegrationConnectionCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(CrmPermissions.Integrations.Manage)]
    public async Task<IActionResult> UpdateIntegration(
        Guid id,
        [FromBody] UpdateIntegrationConnectionCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.Id)
        {
            return BadRequest(new { error = "invalid_id", message = "URL ID does not match body ID." });
        }

        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(CrmPermissions.Integrations.Manage)]
    public async Task<IActionResult> DeleteIntegration(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteIntegrationConnectionCommand(id), cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { success = true, message = "Integration connection deleted successfully." });
    }

    [HttpPost("{id:guid}/regenerate-token")]
    [RequirePermission(CrmPermissions.Integrations.Manage)]
    public async Task<IActionResult> RegenerateWebhookToken(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new RegenerateWebhookTokenCommand(id), cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { webhookToken = result.Value, message = "Webhook token regenerated successfully." });
    }
}
