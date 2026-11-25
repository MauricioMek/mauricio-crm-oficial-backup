using M2K.Application.Features.Opportunities.Commands.ChangeOpportunityStage;
using M2K.Application.Features.Opportunities.Commands.CreateOpportunity;
using M2K.Application.Features.Opportunities.Commands.MarkOpportunityLost;
using M2K.Application.Features.Opportunities.Commands.MarkOpportunityWon;
using M2K.Application.Features.Opportunities.Commands.UpdateOpportunity;
using M2K.Application.Features.Opportunities.Queries.GetOpportunitiesPaged;
using M2K.Application.Features.Opportunities.Queries.GetOpportunityById;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/opportunities")]
[Authorize]
public sealed class OpportunitiesController(ISender mediator) : ControllerBase
{
    [HttpPost]
    [RequirePermission(CrmPermissions.Opportunities.Create)]
    public async Task<IActionResult> Create(
        [FromBody] CreateOpportunityCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new
            {
                error = result.Error!.Code,
                message = result.Error.Message
            });
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value }, new { id = result.Value });
    }

    [HttpPut("{id:guid}/stage")]
    [RequirePermission(CrmPermissions.Opportunities.Update)]
    public async Task<IActionResult> ChangeStage(
        [FromRoute] Guid id,
        [FromBody] ChangeStageBody body,
        CancellationToken cancellationToken)
    {
        var targetStageId = body.StageId ?? body.NewStageId;
        if (targetStageId is null || targetStageId == Guid.Empty)
            return BadRequest(new { error = "validation", message = "stageId is required." });

        var command = new ChangeOpportunityStageCommand(id, targetStageId.Value);
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new
                {
                    error = result.Error.Code,
                    message = result.Error.Message
                });
            }

            return BadRequest(new
            {
                error = result.Error.Code,
                message = result.Error.Message
            });
        }

        return Ok(new { success = true, message = "Opportunity stage changed successfully." });
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(CrmPermissions.Opportunities.Update)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody] UpdateOpportunityBody body,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new UpdateOpportunityCommand(
            id, body.Name, body.Amount, body.Currency, body.ContactId, body.OrganizationId), cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { success = true, message = "Opportunity updated successfully." });
    }

    [HttpPut("{id:guid}/won")]
    [RequirePermission(CrmPermissions.Opportunities.Update)]
    public async Task<IActionResult> MarkAsWon(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var command = new MarkOpportunityWonCommand(id);
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new
                {
                    error = result.Error.Code,
                    message = result.Error.Message
                });
            }

            return BadRequest(new
            {
                error = result.Error.Code,
                message = result.Error.Message
            });
        }

        return Ok(new { success = true, message = "Opportunity marked as won." });
    }

    [HttpPut("{id:guid}/lost")]
    [RequirePermission(CrmPermissions.Opportunities.Update)]
    public async Task<IActionResult> MarkAsLost(
        [FromRoute] Guid id,
        [FromBody] MarkLostBody body,
        CancellationToken cancellationToken)
    {
        var command = new MarkOpportunityLostCommand(id, body.Reason);
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new
                {
                    error = result.Error.Code,
                    message = result.Error.Message
                });
            }

            return BadRequest(new
            {
                error = result.Error.Code,
                message = result.Error.Message
            });
        }

        return Ok(new { success = true, message = "Opportunity marked as lost." });
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(CrmPermissions.Opportunities.Read)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetOpportunityByIdQuery(id), cancellationToken);
        if (result.IsFailure)
        {
            return NotFound(new
            {
                error = result.Error!.Code,
                message = result.Error.Message
            });
        }

        return Ok(result.Value);
    }

    [HttpGet]
    [RequirePermission(CrmPermissions.Opportunities.Read)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] GetOpportunitiesPagedQuery query,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(query, cancellationToken);
        return Ok(result.Value);
    }
}

public record ChangeStageBody(Guid? StageId = null, Guid? NewStageId = null);
public record MarkLostBody(string Reason);
public record UpdateOpportunityBody(
    string Name,
    decimal Amount,
    string Currency,
    Guid? ContactId,
    Guid? OrganizationId);
