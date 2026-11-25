using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Organizations.Queries.GetOrganizationsPaged;

public class GetOrganizationsPagedQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetOrganizationsPagedQuery, OperationResult<PagedResult<OrganizationListItemDto>>>
{
    public async Task<OperationResult<PagedResult<OrganizationListItemDto>>> Handle(
        GetOrganizationsPagedQuery request,
        CancellationToken cancellationToken)
    {
        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 10 : (request.PageSize > 100 ? 100 : request.PageSize);

        var query = db.Organizations.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim().ToLower();
            query = query.Where(o => o.Name.ToLower().Contains(term) ||
                                     (o.Industry != null && o.Industry.ToLower().Contains(term)) ||
                                     (o.Website != null && o.Website.ToLower().Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(o => o.CreatedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrganizationListItemDto(
                o.Id,
                o.Name,
                o.Industry,
                o.Website,
                o.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var pagedResult = new PagedResult<OrganizationListItemDto>(items, totalCount, pageNumber, pageSize);
        return OperationResult<PagedResult<OrganizationListItemDto>>.Success(pagedResult);
    }
}
