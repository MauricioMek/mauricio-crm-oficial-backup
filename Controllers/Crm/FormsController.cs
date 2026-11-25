using M2K.Application.Features.Forms.Commands.ActivateForm;
using M2K.Application.Features.Forms.Commands.CreateForm;
using M2K.Application.Features.Forms.Commands.DeactivateForm;
using M2K.Application.Features.Forms.Commands.UpdateForm;
using M2K.Application.Features.Forms.Queries.GetFormById;
using M2K.Application.Features.Forms.Queries.GetForms;
using M2K.Application.Features.Forms.Queries.GetFormSubmissions;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/forms")]
[Authorize]
public sealed class FormsController(ISender mediator) : ControllerBase
{
    [HttpPost]
    [RequirePermission(CrmPermissions.Forms.Create)]
    public async Task<IActionResult> Create(
        [FromBody] CreateFormCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(new { id = result.Value, message = "Form created successfully." });
    }

    [HttpGet]
    [RequirePermission(CrmPermissions.Forms.Read)]
    public async Task<IActionResult> GetForms(
        [FromQuery] bool? activeOnly,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetFormsQuery(activeOnly), cancellationToken);
        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(CrmPermissions.Forms.Read)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetFormByIdQuery(id), cancellationToken);
        if (result.IsFailure)
        {
            return NotFound(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(CrmPermissions.Forms.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateFormDto dto,
        CancellationToken cancellationToken)
    {
        var command = new UpdateFormCommand(id, dto.Title, dto.Slug, dto.FieldsJson, dto.TargetPipelineId, dto.TargetStageId);
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error?.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error?.Code, message = result.Error?.Message });
        }

        return Ok(new { message = "Form updated successfully." });
    }

    [HttpPost("{id:guid}/activate")]
    [RequirePermission(CrmPermissions.Forms.Update)]
    public async Task<IActionResult> Activate(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ActivateFormCommand(id), cancellationToken);
        if (result.IsFailure)
        {
            return NotFound(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(new { message = "Form activated successfully." });
    }

    [HttpPost("{id:guid}/deactivate")]
    [RequirePermission(CrmPermissions.Forms.Update)]
    public async Task<IActionResult> Deactivate(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeactivateFormCommand(id), cancellationToken);
        if (result.IsFailure)
        {
            return NotFound(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(new { message = "Form deactivated successfully." });
    }

    [HttpGet("{id:guid}/submissions")]
    [RequirePermission(CrmPermissions.Forms.Read)]
    public async Task<IActionResult> GetSubmissions(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetFormSubmissionsQuery(id), cancellationToken);
        if (result.IsFailure)
        {
            return NotFound(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }
}

public record UpdateFormDto(
    string Title,
    string Slug,
    string FieldsJson,
    Guid? TargetPipelineId = null,
    Guid? TargetStageId = null);
