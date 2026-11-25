using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Calendar.Commands.CancelCalendarEvent;

public record CancelCalendarEventCommand(Guid Id) : IRequest<OperationResult>;

public class CancelCalendarEventCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<CancelCalendarEventCommand, OperationResult>
{
    public async Task<OperationResult> Handle(CancelCalendarEventCommand request, CancellationToken cancellationToken)
    {
        var ev = await db.CalendarEvents.FirstOrDefaultAsync(e => e.Id == request.Id, cancellationToken);
        if (ev == null)
        {
            return OperationResult.Failure(OperationError.NotFound("Calendar event not found."));
        }

        ev.Cancel();
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.calendar.cancel",
            resourceType: "CalendarEvent",
            resourceId: ev.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["title"] = ev.Title,
                ["isCancelled"] = true
            },
            cancellationToken: cancellationToken);

        return OperationResult.Success();
    }
}
