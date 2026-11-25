using M2K.Application.Features.Pipelines.Commands.AddPipelineStage;
using M2K.Application.Features.Pipelines.Commands.CreatePipeline;
using M2K.Application.Features.Pipelines.Commands.RenamePipelineStage;
using M2K.Application.Features.Pipelines.Commands.ReorderPipelineStage;
using M2K.Application.Features.Pipelines.Queries.GetPipelineById;
using M2K.Application.Features.Pipelines.Queries.GetPipelineBoard;
using M2K.Application.Features.Pipelines.Queries.GetPipelines;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/pipelines")]
[Authorize]
public sealed class PipelinesController(ISender mediator) : ControllerBase
{
    [HttpPost]
    [RequirePermission(CrmPermissions.Pipeline.Manage)]
    public async Task<IActionResult> Create(
        [FromBody] CreatePipelineCommand command,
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

    [HttpGet]
    [RequirePermission(CrmPermissions.Pipeline.Read)]
    public async Task<IActionResult> GetAll(
        [FromQuery] bool? activeOnly,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetPipelinesQuery(activeOnly), cancellationToken);
        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(CrmPermissions.Pipeline.Read)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetPipelineByIdQuery(id), cancellationToken);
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

    [HttpGet("board")]
    [HttpGet("{id:guid}/board")]
    [RequirePermission(CrmPermissions.Pipeline.Read)]
    public async Task<IActionResult> GetBoard([FromRoute] Guid? id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetPipelineBoardQuery(id), cancellationToken);
        if (result.IsFailure)
            return NotFound(new { error = result.Error!.Code, message = result.Error.Message });

        return Ok(result.Value);
    }

    [HttpPost("{id:guid}/stages")]
    [RequirePermission(CrmPermissions.Pipeline.Manage)]
    public async Task<IActionResult> AddStage(
        [FromRoute] Guid id,
        [FromBody] AddStageBody body,
        CancellationToken cancellationToken)
    {
        var command = new AddPipelineStageCommand(id, body.Name, body.OrderIndex);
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

        return Ok(new { success = true, message = "Pipeline stage added successfully." });
    }

    [HttpPut("{id:guid}/stages/{stageId:guid}/rename")]
    [RequirePermission(CrmPermissions.Pipeline.Manage)]
    public async Task<IActionResult> RenameStage(
        [FromRoute] Guid id,
        [FromRoute] Guid stageId,
        [FromBody] RenameStageBody body,
        CancellationToken cancellationToken)
    {
        var command = new RenamePipelineStageCommand(id, stageId, body.NewName);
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

        return Ok(new { success = true, message = "Pipeline stage renamed successfully." });
    }

    [HttpPut("{id:guid}/stages/{stageId:guid}/reorder")]
    [RequirePermission(CrmPermissions.Pipeline.Manage)]
    public async Task<IActionResult> ReorderStage(
        [FromRoute] Guid id,
        [FromRoute] Guid stageId,
        [FromBody] ReorderStageBody body,
        CancellationToken cancellationToken)
    {
        var command = new ReorderPipelineStageCommand(id, stageId, body.NewOrderIndex);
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

        return Ok(new { success = true, message = "Pipeline stage reordered successfully." });
    }
}

public record AddStageBody(string Name, int OrderIndex);
public record RenameStageBody(string NewName);
public record ReorderStageBody(int NewOrderIndex);
