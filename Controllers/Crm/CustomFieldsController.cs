using M2K.Application.Features.CustomFields.Commands.CreateCustomFieldDefinition;
using M2K.Application.Features.CustomFields.Commands.DeleteCustomFieldDefinition;
using M2K.Application.Features.CustomFields.Commands.SetEntityCustomFields;
using M2K.Application.Features.CustomFields.Commands.UpdateCustomFieldDefinition;
using M2K.Application.Features.CustomFields.Queries.GetCustomFieldDefinitions;
using M2K.Application.Features.CustomFields.Queries.GetEntityCustomFields;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/custom-fields")]
[Authorize]
public sealed class CustomFieldsController(ISender mediator) : ControllerBase
{
    [HttpPost("definitions")]
    [RequirePermission(CrmPermissions.CustomFields.Manage)]
    public async Task<IActionResult> CreateDefinition(
        [FromBody] CreateCustomFieldDefinitionCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "conflict")
            {
                return Conflict(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { id = result.Value, message = "Custom field definition created successfully." });
    }

    [HttpPut("definitions/{id:guid}")]
    [RequirePermission(CrmPermissions.CustomFields.Manage)]
    public async Task<IActionResult> UpdateDefinition(
        Guid id,
        [FromBody] UpdateCustomFieldDefinitionDto body,
        CancellationToken cancellationToken)
    {
        var command = new UpdateCustomFieldDefinitionCommand(id, body.Label, body.IsRequired, body.Options, body.DefaultValue);
        var result = await mediator.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { success = true, message = "Custom field definition updated successfully." });
    }

    [HttpDelete("definitions/{id:guid}")]
    [RequirePermission(CrmPermissions.CustomFields.Manage)]
    public async Task<IActionResult> DeleteDefinition(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteCustomFieldDefinitionCommand(id), cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { success = true, message = "Custom field definition deleted successfully." });
    }

    [HttpGet("definitions")]
    [RequirePermission(CrmPermissions.CustomFields.Read)]
    public async Task<IActionResult> GetDefinitions(
        [FromQuery] string? entityType = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetCustomFieldDefinitionsQuery(entityType), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpGet("values/{entityType}/{entityId:guid}")]
    [RequirePermission(CrmPermissions.CustomFields.Read)]
    public async Task<IActionResult> GetValues(
        string entityType,
        Guid entityId,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetEntityCustomFieldsQuery(entityType, entityId), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPost("values/{entityType}/{entityId:guid}")]
    [RequirePermission(CrmPermissions.CustomFields.Manage)]
    public async Task<IActionResult> SetValues(
        string entityType,
        Guid entityId,
        [FromBody] Dictionary<string, string?> values,
        CancellationToken cancellationToken)
    {
        var command = new SetEntityCustomFieldsCommand(entityType, entityId, values);
        var result = await mediator.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(new { success = true, message = "Custom field values saved successfully." });
    }
}

public record UpdateCustomFieldDefinitionDto(
    string Label,
    bool IsRequired,
    List<string>? Options = null,
    string? DefaultValue = null);
