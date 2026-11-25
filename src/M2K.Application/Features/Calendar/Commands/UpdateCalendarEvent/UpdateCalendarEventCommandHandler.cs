using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Calendar.Commands.UpdateCalendarEvent;

public class UpdateCalendarEventCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<UpdateCalendarEventCommand, OperationResult>
{
    public async Task<OperationResult> Handle(UpdateCalendarEventCommand request, CancellationToken cancellationToken)
    {
        var ev = await db.CalendarEvents.FirstOrDefaultAsync(e => e.Id == request.Id, cancellationToken);
        if (ev == null)
        {
            return OperationResult.Failure(OperationError.NotFound("Calendar event not found."));
        }

        ev.Update(request.Title, request.Description, request.Type, request.StartAt, request.EndAt, request.OrganizerId);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.calendar.update",
            resourceType: "CalendarEvent",
            resourceId: ev.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["title"] = ev.Title,
                ["type"] = ev.Type.ToString(),
                ["startAt"] = ev.StartAt.ToString("o"),
                ["endAt"] = ev.EndAt.ToString("o")
            },
            cancellationToken: cancellationToken);

        return OperationResult.Success();
    }
}
