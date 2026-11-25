using M2K.Application.Features.Leads.Commands.CreateLead;
using M2K.Application.Features.Leads.Commands.QualifyLead;
using M2K.Application.Features.Leads.Queries.GetLeadById;
using M2K.Application.Features.Leads.Queries.GetLeadsPaged;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/leads")]
[Authorize]
public sealed class LeadsController(ISender mediator) : ControllerBase
{
    [HttpPost]
    [RequirePermission(CrmPermissions.Leads.Create)]
    public async Task<IActionResult> Create(
        [FromBody] CreateLeadCommand command,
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

    [HttpGet("{id:guid}")]
    [RequirePermission(CrmPermissions.Leads.Read)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetLeadByIdQuery(id), cancellationToken);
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
    [RequirePermission(CrmPermissions.Leads.Read)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] GetLeadsPagedQuery query,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(query, cancellationToken);
        return Ok(result.Value);
    }

    /// <summary>Customer sheet of the lead (same WhatsApp number): data, saved address, preference notes and order history.</summary>
    [HttpGet("{id:guid}/history")]
    [RequirePermission(CrmPermissions.Leads.Read)]
    public async Task<IActionResult> History(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new M2K.Application.Features.Customers.GetCustomerHistoryQuery(id), cancellationToken);
        if (result.IsFailure)
        {
            return NotFound(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPut("{id:guid}/qualify")]
    [RequirePermission(CrmPermissions.Leads.Update)]
    public async Task<IActionResult> Qualify(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new QualifyLeadCommand(id), cancellationToken);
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

        return Ok(new { success = true, message = "Lead qualified successfully." });
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(CrmPermissions.Leads.Update)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody] UpdateLeadBody body,
        CancellationToken cancellationToken)
    {
        var command = new M2K.Application.Features.Leads.Commands.UpdateLead.UpdateLeadCommand(
            id, body.Name, body.Email, body.Phone, body.CompanyName, body.Notes);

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

        return Ok(new { success = true, message = "Lead updated successfully." });
    }

    [HttpPut("{id:guid}/disqualify")]
    [RequirePermission(CrmPermissions.Leads.Update)]
    public async Task<IActionResult> Disqualify(
        [FromRoute] Guid id,
        [FromBody] DisqualifyLeadBody? body,
        CancellationToken cancellationToken)
    {
        var command = new M2K.Application.Features.Leads.Commands.DisqualifyLead.DisqualifyLeadCommand(id, body?.Reason);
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

        return Ok(new { success = true, message = "Lead disqualified successfully." });
    }

    [HttpPost("{id:guid}/convert")]
    [RequirePermission(CrmPermissions.Leads.Update)]
    public async Task<IActionResult> Convert(
        [FromRoute] Guid id,
        [FromBody] ConvertLeadBody body,
        CancellationToken cancellationToken)
    {
        var command = new M2K.Application.Features.Leads.Commands.ConvertLead.ConvertLeadCommand(
            id,
            body.PipelineId,
            body.PipelineStageId,
            body.CreateContact ?? true,
            body.ExistingContactId,
            body.ExistingOrganizationId,
            body.OrganizationName,
            body.OpportunityName,
            body.OpportunityAmount ?? 0m,
            body.OpportunityCurrency ?? "USD");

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

        return Ok(result.Value);
    }
}

public record UpdateLeadBody(
    string Name,
    string? Email,
    string? Phone,
    string? CompanyName,
    string? Notes);

public record DisqualifyLeadBody(string? Reason);

public record ConvertLeadBody(
    Guid PipelineId,
    Guid PipelineStageId,
    bool? CreateContact,
    Guid? ExistingContactId,
    Guid? ExistingOrganizationId,
    string? OrganizationName,
    string? OpportunityName,
    decimal? OpportunityAmount,
    string? OpportunityCurrency);
