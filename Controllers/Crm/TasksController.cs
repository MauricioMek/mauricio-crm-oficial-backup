using M2K.Application.Features.Tasks.Commands.AssignTask;
using M2K.Application.Features.Tasks.Commands.CompleteTask;
using M2K.Application.Features.Tasks.Commands.CreateTask;
using M2K.Application.Features.Tasks.Commands.ReopenTask;
using M2K.Application.Features.Tasks.Commands.UpdateTask;
using M2K.Application.Features.Tasks.Queries.GetTaskById;
using M2K.Application.Features.Tasks.Queries.GetTasks;
using M2K.Domain.Enums;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/tasks")]
[Authorize]
public sealed class TasksController(ISender mediator) : ControllerBase
{
    [HttpPost]
    [RequirePermission(CrmPermissions.Tasks.Create)]
    public async Task<IActionResult> Create(
        [FromBody] CreateTaskCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(new { id = result.Value, message = "Task created successfully." });
    }

    [HttpGet]
    [RequirePermission(CrmPermissions.Tasks.Read)]
    public async Task<IActionResult> GetPaged(
        [FromQuery] GetTasksQuery query,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(query, cancellationToken);
        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(CrmPermissions.Tasks.Read)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetTaskByIdQuery(id), cancellationToken);
        if (result.IsFailure)
        {
            return NotFound(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(CrmPermissions.Tasks.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateTaskDto dto,
        CancellationToken cancellationToken)
    {
        var command = new UpdateTaskCommand(id, dto.Title, dto.Description, dto.Priority, dto.DueAt, dto.AssignedToId);
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error?.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error?.Code, message = result.Error?.Message });
        }

        return Ok(new { message = "Task updated successfully." });
    }

    [HttpPost("{id:guid}/complete")]
    [RequirePermission(CrmPermissions.Tasks.Update)]
    public async Task<IActionResult> Complete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new CompleteTaskCommand(id), cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error?.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error?.Code, message = result.Error?.Message });
        }

        return Ok(new { message = "Task completed successfully." });
    }

    [HttpPost("{id:guid}/reopen")]
    [RequirePermission(CrmPermissions.Tasks.Update)]
    public async Task<IActionResult> Reopen(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new ReopenTaskCommand(id), cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error?.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error?.Code, message = result.Error?.Message });
        }

        return Ok(new { message = "Task reopened successfully." });
    }

    [HttpPost("{id:guid}/assign")]
    [RequirePermission(CrmPermissions.Tasks.Update)]
    public async Task<IActionResult> Assign(
        Guid id,
        [FromBody] AssignTaskDto dto,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new AssignTaskCommand(id, dto.AssigneeId), cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error?.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error?.Code, message = result.Error?.Message });
        }

        return Ok(new { message = "Task assigned successfully." });
    }
}

public record UpdateTaskDto(string Title, string? Description, TaskPriority Priority, DateTimeOffset DueAt, Guid? AssignedToId);
public record AssignTaskDto(Guid? AssigneeId);
