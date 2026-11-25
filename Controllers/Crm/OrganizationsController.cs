using M2K.Application.Features.Organizations.Commands.CreateOrganization;
using M2K.Application.Features.Organizations.Commands.UpdateOrganization;
using M2K.Application.Features.Organizations.Queries.GetOrganizationById;
using M2K.Application.Features.Organizations.Queries.GetOrganizationsPaged;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/organizations")]
[Authorize]
public sealed class OrganizationsController(ISender mediator) : ControllerBase
{
    [HttpPost]
    [RequirePermission(CrmPermissions.Organizations.Create)]
    public async Task<IActionResult> Create(
        [FromBody] CreateOrganizationCommand command,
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

    [HttpPut("{id:guid}")]
    [RequirePermission(CrmPermissions.Organizations.Update)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody] UpdateOrganizationBody body,
        CancellationToken cancellationToken)
    {
        var command = new UpdateOrganizationCommand(id, body.Name, body.Industry, body.Website);
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "organization_not_found")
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

        return Ok(new { success = true, message = "Organization updated successfully." });
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(CrmPermissions.Organizations.Read)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetOrganizationByIdQuery(id), cancellationToken);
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
    [RequirePermission(CrmPermissions.Organizations.Read)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] GetOrganizationsPagedQuery query,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(query, cancellationToken);
        return Ok(result.Value);
    }
}

public record UpdateOrganizationBody(
    string Name,
    string? Industry = null,
    string? Website = null);
