using M2K.Application.Features.Automation.Commands.CreateAutomationRule;
using M2K.Application.Features.Automation.Commands.DeleteAutomationRule;
using M2K.Application.Features.Automation.Commands.EnqueueOutboxMessage;
using M2K.Application.Features.Automation.Commands.ProcessOutboxBatch;
using M2K.Application.Features.Automation.Commands.ToggleAutomationRule;
using M2K.Application.Features.Automation.Commands.UpdateAutomationRule;
using M2K.Application.Features.Automation.Queries.GetAutomationRules;
using M2K.Application.Features.Automation.Queries.GetOutboxMessages;
using M2K.Domain.Enums;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/automations")]
[Authorize]
[RequirePlanModule(PlanModule.Automation)]
public sealed class AutomationController(ISender mediator) : ControllerBase
{
    [HttpGet("rules")]
    [RequirePermission(CrmPermissions.Automation.Read)]
    public async Task<IActionResult> GetRules([FromQuery] string? triggerEvent = null, CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetAutomationRulesQuery(triggerEvent), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPost("rules")]
    [RequirePermission(CrmPermissions.Automation.Manage)]
    public async Task<IActionResult> CreateRule(
        [FromBody] CreateAutomationRuleCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPut("rules/{id:guid}")]
    [RequirePermission(CrmPermissions.Automation.Manage)]
    public async Task<IActionResult> UpdateRule(
        Guid id,
        [FromBody] UpdateAutomationRuleCommand command,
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

    [HttpDelete("rules/{id:guid}")]
    [RequirePermission(CrmPermissions.Automation.Manage)]
    public async Task<IActionResult> DeleteRule(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteAutomationRuleCommand(id), cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { success = true, message = "Automation rule deleted successfully." });
    }

    [HttpPost("rules/{id:guid}/toggle")]
    [RequirePermission(CrmPermissions.Automation.Manage)]
    public async Task<IActionResult> ToggleRule(Guid id, [FromQuery] bool enable, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ToggleAutomationRuleCommand(id, enable), cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { isEnabled = result.Value, message = $"Automation rule is now {(result.Value ? "enabled" : "disabled")}." });
    }

    [HttpGet("outbox")]
    [RequirePermission(CrmPermissions.Automation.Read)]
    public async Task<IActionResult> GetOutboxMessages(
        [FromQuery] OutboxMessageStatus? status = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 30,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetOutboxMessagesQuery(status, pageNumber, pageSize), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPost("outbox/enqueue")]
    [RequirePermission(CrmPermissions.Automation.Manage)]
    public async Task<IActionResult> EnqueueMessage(
        [FromBody] EnqueueOutboxMessageCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(new { id = result.Value, message = "Outbox message enqueued successfully." });
    }

    [HttpPost("outbox/process")]
    [RequirePermission(CrmPermissions.Automation.Manage)]
    public async Task<IActionResult> ProcessBatch(
        [FromQuery] int batchSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new ProcessOutboxBatchCommand(batchSize), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(new { processedCount = result.Value, message = $"Processed {result.Value} outbox messages." });
    }
}
