using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Calendar.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Calendar.Queries.GetCalendarEvents;

public class GetCalendarEventsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetCalendarEventsQuery, OperationResult<IReadOnlyList<CalendarEventSummaryDto>>>
{
    public async Task<OperationResult<IReadOnlyList<CalendarEventSummaryDto>>> Handle(
        GetCalendarEventsQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.CalendarEvents.AsNoTracking().AsQueryable();

        if (!request.IncludeCancelled)
        {
            query = query.Where(e => !e.IsCancelled);
        }

        if (request.StartFrom.HasValue)
        {
            query = query.Where(e => e.StartAt >= request.StartFrom.Value);
        }

        if (request.StartTo.HasValue)
        {
            query = query.Where(e => e.StartAt <= request.StartTo.Value);
        }

        if (request.Type.HasValue)
        {
            query = query.Where(e => e.Type == request.Type.Value);
        }

        if (request.OrganizerId.HasValue)
        {
            query = query.Where(e => e.OrganizerId == request.OrganizerId.Value);
        }

        if (request.LeadId.HasValue)
        {
            query = query.Where(e => e.LeadId == request.LeadId.Value);
        }

        if (request.ContactId.HasValue)
        {
            query = query.Where(e => e.ContactId == request.ContactId.Value);
        }

        if (request.OpportunityId.HasValue)
        {
            query = query.Where(e => e.OpportunityId == request.OpportunityId.Value);
        }

        if (request.OrganizationId.HasValue)
        {
            query = query.Where(e => e.OrganizationId == request.OrganizationId.Value);
        }

        var items = await query
            .OrderBy(e => e.StartAt)
            .Select(e => new CalendarEventSummaryDto(
                e.Id,
                e.Title,
                e.Description,
                e.Type,
                e.StartAt,
                e.EndAt,
                e.OrganizerId,
                e.IsCancelled,
                e.LeadId,
                e.ContactId,
                e.OpportunityId,
                e.OrganizationId,
                e.CreatedAtUtc,
                db.Leads.Where(l => l.Id == e.LeadId).Select(l => l.Name).FirstOrDefault(),
                db.Opportunities.Where(o => o.Id == e.OpportunityId).Select(o => o.Name).FirstOrDefault(),
                db.Opportunities.Where(o => o.Id == e.OpportunityId).Select(o => (decimal?)o.Amount).FirstOrDefault(),
                db.Opportunities.Where(o => o.Id == e.OpportunityId).Select(o => o.Currency).FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return OperationResult<IReadOnlyList<CalendarEventSummaryDto>>.Success(items);
    }
}
