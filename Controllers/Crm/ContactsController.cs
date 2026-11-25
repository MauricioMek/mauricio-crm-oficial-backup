using M2K.Application.Features.Contacts.Commands.CreateContact;
using M2K.Application.Features.Contacts.Commands.UpdateContact;
using M2K.Application.Features.Contacts.Queries.GetContactById;
using M2K.Application.Features.Contacts.Queries.GetContactsPaged;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/contacts")]
[Authorize]
public sealed class ContactsController(ISender mediator) : ControllerBase
{
    [HttpPost]
    [RequirePermission(CrmPermissions.Contacts.Create)]
    public async Task<IActionResult> Create(
        [FromBody] CreateContactCommand command,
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
    [RequirePermission(CrmPermissions.Contacts.Update)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody] UpdateContactBody body,
        CancellationToken cancellationToken)
    {
        var command = new UpdateContactCommand(id, body.Name, body.Email, body.Phone, body.OrganizationId);
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "contact_not_found")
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

        return Ok(new { success = true, message = "Contact updated successfully." });
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(CrmPermissions.Contacts.Read)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetContactByIdQuery(id), cancellationToken);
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
    [RequirePermission(CrmPermissions.Contacts.Read)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] GetContactsPagedQuery query,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(query, cancellationToken);
        return Ok(result.Value);
    }
}

public record UpdateContactBody(
    string Name,
    string? Email,
    string? Phone,
    Guid? OrganizationId = null);
