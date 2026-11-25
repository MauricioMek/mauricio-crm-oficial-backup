using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Calendar.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Calendar.Queries.GetCalendarEventById;

public record GetCalendarEventByIdQuery(Guid Id) : IRequest<OperationResult<CalendarEventDetailDto>>;

public class GetCalendarEventByIdQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetCalendarEventByIdQuery, OperationResult<CalendarEventDetailDto>>
{
    public async Task<OperationResult<CalendarEventDetailDto>> Handle(
        GetCalendarEventByIdQuery request,
        CancellationToken cancellationToken)
    {
        var ev = await db.CalendarEvents.AsNoTracking().FirstOrDefaultAsync(e => e.Id == request.Id, cancellationToken);
        if (ev == null)
        {
            return OperationResult<CalendarEventDetailDto>.Failure(OperationError.NotFound("Calendar event not found."));
        }

        var lead = ev.LeadId is null ? null
            : await db.Leads.AsNoTracking().Where(l => l.Id == ev.LeadId).Select(l => new { l.Name, l.Phone }).FirstOrDefaultAsync(cancellationToken);
        var opportunity = ev.OpportunityId is null ? null
            : await db.Opportunities.AsNoTracking().Where(o => o.Id == ev.OpportunityId).Select(o => new { o.Name, o.Amount, o.Currency }).FirstOrDefaultAsync(cancellationToken);

        var dto = new CalendarEventDetailDto(
            ev.Id,
            ev.Title,
            ev.Description,
            ev.Type,
            ev.StartAt,
            ev.EndAt,
            ev.OrganizerId,
            ev.IsCancelled,
            ev.LeadId,
            ev.ContactId,
            ev.OpportunityId,
            ev.OrganizationId,
            ev.CreatedAtUtc,
            ev.CreatedBy,
            ev.UpdatedAtUtc,
            ev.UpdatedBy,
            lead?.Name,
            lead?.Phone,
            opportunity?.Name,
            opportunity?.Amount,
            opportunity?.Currency);

        return OperationResult<CalendarEventDetailDto>.Success(dto);
    }
}
