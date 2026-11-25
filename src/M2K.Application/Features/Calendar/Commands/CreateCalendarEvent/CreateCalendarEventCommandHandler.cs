using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Calendar.Commands.CreateCalendarEvent;

public class CreateCalendarEventCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<CreateCalendarEventCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(CreateCalendarEventCommand request, CancellationToken cancellationToken)
    {
        if (request.LeadId.HasValue && !await db.Leads.AnyAsync(l => l.Id == request.LeadId.Value, cancellationToken))
        {
            return OperationResult<Guid>.Failure(OperationError.Validation("The specified lead does not exist in the current tenant."));
        }

        if (request.ContactId.HasValue && !await db.Contacts.AnyAsync(c => c.Id == request.ContactId.Value, cancellationToken))
        {
            return OperationResult<Guid>.Failure(OperationError.Validation("The specified contact does not exist in the current tenant."));
        }

        if (request.OpportunityId.HasValue && !await db.Opportunities.AnyAsync(o => o.Id == request.OpportunityId.Value, cancellationToken))
        {
            return OperationResult<Guid>.Failure(OperationError.Validation("The specified opportunity does not exist in the current tenant."));
        }

        if (request.OrganizationId.HasValue && !await db.Organizations.AnyAsync(o => o.Id == request.OrganizationId.Value, cancellationToken))
        {
            return OperationResult<Guid>.Failure(OperationError.Validation("The specified organization does not exist in the current tenant."));
        }

        var calendarEvent = new CalendarEvent(
            request.Title,
            request.Description,
            request.Type,
            request.StartAt,
            request.EndAt,
            request.OrganizerId,
            request.LeadId,
            request.ContactId,
            request.OpportunityId,
            request.OrganizationId);

        db.CalendarEvents.Add(calendarEvent);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.calendar.create",
            resourceType: "CalendarEvent",
            resourceId: calendarEvent.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["title"] = calendarEvent.Title,
                ["type"] = calendarEvent.Type.ToString(),
                ["startAt"] = calendarEvent.StartAt.ToString("o"),
                ["endAt"] = calendarEvent.EndAt.ToString("o"),
                ["organizerId"] = calendarEvent.OrganizerId
            },
            cancellationToken: cancellationToken);

        return OperationResult<Guid>.Success(calendarEvent.Id);
    }
}
