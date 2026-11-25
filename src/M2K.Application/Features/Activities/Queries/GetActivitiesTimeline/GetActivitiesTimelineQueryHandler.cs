using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Activities.Queries.GetActivitiesTimeline;

public class GetActivitiesTimelineQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetActivitiesTimelineQuery, OperationResult<PagedResult<ActivityTimelineItemDto>>>
{
    public async Task<OperationResult<PagedResult<ActivityTimelineItemDto>>> Handle(
        GetActivitiesTimelineQuery request,
        CancellationToken cancellationToken)
    {
        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 20 : (request.PageSize > 100 ? 100 : request.PageSize);

        var query = db.Activities.AsNoTracking().AsQueryable();

        if (request.LeadId.HasValue)
        {
            query = query.Where(a => a.LeadId == request.LeadId.Value);
        }

        if (request.ContactId.HasValue)
        {
            query = query.Where(a => a.ContactId == request.ContactId.Value);
        }

        if (request.OpportunityId.HasValue)
        {
            query = query.Where(a => a.OpportunityId == request.OpportunityId.Value);
        }

        if (request.OrganizationId.HasValue)
        {
            query = query.Where(a => a.OrganizationId == request.OrganizationId.Value);
        }

        if (request.Type.HasValue)
        {
            query = query.Where(a => a.Type == request.Type.Value);
        }

        if (request.From.HasValue)
        {
            query = query.Where(a => a.OccurredAt >= request.From.Value);
        }

        if (request.To.HasValue)
        {
            query = query.Where(a => a.OccurredAt <= request.To.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(a => a.OccurredAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new ActivityTimelineItemDto(
                a.Id,
                a.Type,
                a.Title,
                a.Description,
                a.OccurredAt,
                a.LeadId,
                a.ContactId,
                a.OpportunityId,
                a.OrganizationId,
                a.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var pagedResult = new PagedResult<ActivityTimelineItemDto>(items, totalCount, pageNumber, pageSize);
        return OperationResult<PagedResult<ActivityTimelineItemDto>>.Success(pagedResult);
    }
}
