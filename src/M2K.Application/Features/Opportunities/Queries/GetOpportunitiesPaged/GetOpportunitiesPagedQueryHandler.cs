using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Opportunities.Queries.GetOpportunitiesPaged;

public class GetOpportunitiesPagedQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetOpportunitiesPagedQuery, OperationResult<PagedResult<OpportunityListItemDto>>>
{
    public async Task<OperationResult<PagedResult<OpportunityListItemDto>>> Handle(
        GetOpportunitiesPagedQuery request,
        CancellationToken cancellationToken)
    {
        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 10 : (request.PageSize > 100 ? 100 : request.PageSize);

        var query = db.Opportunities.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim().ToLower();
            query = query.Where(o => o.Name.ToLower().Contains(term));
        }

        if (request.PipelineId.HasValue)
        {
            query = query.Where(o => o.PipelineId == request.PipelineId.Value);
        }

        if (request.StageId.HasValue)
        {
            query = query.Where(o => o.PipelineStageId == request.StageId.Value);
        }

        if (request.Status.HasValue)
        {
            query = query.Where(o => o.Status == request.Status.Value);
        }

        if (request.ContactId.HasValue)
        {
            query = query.Where(o => o.ContactId == request.ContactId.Value);
        }

        if (request.OrganizationId.HasValue)
        {
            query = query.Where(o => o.OrganizationId == request.OrganizationId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(o => o.CreatedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OpportunityListItemDto(
                o.Id,
                o.Name,
                o.Amount,
                o.Currency,
                o.Status,
                o.PipelineId,
                o.PipelineStageId,
                o.LeadId,
                o.ContactId,
                o.OrganizationId,
                o.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var pagedResult = new PagedResult<OpportunityListItemDto>(items, totalCount, pageNumber, pageSize);
        return OperationResult<PagedResult<OpportunityListItemDto>>.Success(pagedResult);
    }
}
