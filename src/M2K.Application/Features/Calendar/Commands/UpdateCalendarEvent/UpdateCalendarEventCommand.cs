using Foundation.Core.Models;
using M2K.Domain.Enums;
using MediatR;

namespace M2K.Application.Features.Calendar.Commands.UpdateCalendarEvent;

public record UpdateCalendarEventCommand(
    Guid Id,
    string Title,
    string? Description,
    CalendarEventType Type,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    Guid? OrganizerId = null) : IRequest<OperationResult>;
