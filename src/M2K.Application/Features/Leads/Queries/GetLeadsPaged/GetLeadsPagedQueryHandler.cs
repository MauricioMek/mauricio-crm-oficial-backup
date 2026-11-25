using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Leads.Queries.GetLeadsPaged;

public class GetLeadsPagedQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetLeadsPagedQuery, OperationResult<PagedResult<LeadListItemDto>>>
{
    public async Task<OperationResult<PagedResult<LeadListItemDto>>> Handle(
        GetLeadsPagedQuery request,
        CancellationToken cancellationToken)
    {
        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 10 : (request.PageSize > 100 ? 100 : request.PageSize);

        var query = db.Leads.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim().ToLower();
            query = query.Where(l => l.Name.ToLower().Contains(term) ||
                                     (l.Email != null && l.Email.ToLower().Contains(term)) ||
                                     (l.CompanyName != null && l.CompanyName.ToLower().Contains(term)));
        }

        if (request.Status.HasValue)
        {
            query = query.Where(l => l.Status == request.Status.Value);
        }

        if (request.CreatedFrom.HasValue)
        {
            query = query.Where(l => l.CreatedAtUtc >= request.CreatedFrom.Value);
        }

        if (request.CreatedTo.HasValue)
        {
            query = query.Where(l => l.CreatedAtUtc <= request.CreatedTo.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(l => l.CreatedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new LeadListItemDto(
                l.Id,
                l.Name,
                l.Email,
                l.Phone,
                l.CompanyName,
                l.Status,
                l.CreatedAtUtc,
                l.Source))
            .ToListAsync(cancellationToken);

        var pagedResult = new PagedResult<LeadListItemDto>(items, totalCount, pageNumber, pageSize);
        return OperationResult<PagedResult<LeadListItemDto>>.Success(pagedResult);
    }
}
