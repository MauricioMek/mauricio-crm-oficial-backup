using Foundation.Core.Models;
using M2K.Domain.Enums;
using MediatR;

namespace M2K.Application.Features.Calendar.Commands.CreateCalendarEvent;

public record CreateCalendarEventCommand(
    string Title,
    string? Description,
    CalendarEventType Type,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    Guid? OrganizerId = null,
    Guid? LeadId = null,
    Guid? ContactId = null,
    Guid? OpportunityId = null,
    Guid? OrganizationId = null) : IRequest<OperationResult<Guid>>;
