using M2K.Application.Features.Calendar.Commands.CancelCalendarEvent;
using M2K.Application.Features.Calendar.Commands.CreateCalendarEvent;
using M2K.Application.Features.Calendar.Commands.UpdateCalendarEvent;
using M2K.Application.Features.Calendar.Queries.GetCalendarEventById;
using M2K.Application.Features.Calendar.Queries.GetCalendarEvents;
using M2K.Domain.Enums;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/calendar/events")]
[Authorize]
public sealed class CalendarController(ISender mediator) : ControllerBase
{
    [HttpPost]
    [RequirePermission(CrmPermissions.Calendar.Create)]
    public async Task<IActionResult> Create(
        [FromBody] CreateCalendarEventCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(new { id = result.Value, message = "Calendar event created successfully." });
    }

    [HttpGet]
    [RequirePermission(CrmPermissions.Calendar.Read)]
    public async Task<IActionResult> GetEvents(
        [FromQuery] GetCalendarEventsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(query, cancellationToken);
        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(CrmPermissions.Calendar.Read)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetCalendarEventByIdQuery(id), cancellationToken);
        if (result.IsFailure)
        {
            return NotFound(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(CrmPermissions.Calendar.Update)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateCalendarEventDto dto,
        CancellationToken cancellationToken)
    {
        var command = new UpdateCalendarEventCommand(id, dto.Title, dto.Description, dto.Type, dto.StartAt, dto.EndAt, dto.OrganizerId);
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error?.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error?.Code, message = result.Error?.Message });
        }

        return Ok(new { message = "Calendar event updated successfully." });
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(CrmPermissions.Calendar.Delete)]
    public async Task<IActionResult> Cancel(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new CancelCalendarEventCommand(id), cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error?.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error?.Code, message = result.Error?.Message });
        }

        return Ok(new { message = "Calendar event cancelled successfully." });
    }
}

public record UpdateCalendarEventDto(
    string Title,
    string? Description,
    CalendarEventType Type,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    Guid? OrganizerId);
