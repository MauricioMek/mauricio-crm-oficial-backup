using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Common.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Contacts.Queries.GetContactsPaged;

public class GetContactsPagedQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetContactsPagedQuery, OperationResult<PagedResult<ContactListItemDto>>>
{
    public async Task<OperationResult<PagedResult<ContactListItemDto>>> Handle(
        GetContactsPagedQuery request,
        CancellationToken cancellationToken)
    {
        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 10 : (request.PageSize > 100 ? 100 : request.PageSize);

        var query = db.Contacts.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim().ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(term) ||
                                     (c.Email != null && c.Email.ToLower().Contains(term)) ||
                                     (c.Phone != null && c.Phone.ToLower().Contains(term)));
        }

        if (request.OrganizationId.HasValue)
        {
            query = query.Where(c => c.OrganizationId == request.OrganizationId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(c => c.CreatedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new ContactListItemDto(
                c.Id,
                c.Name,
                c.Email,
                c.Phone,
                c.OrganizationId,
                c.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var pagedResult = new PagedResult<ContactListItemDto>(items, totalCount, pageNumber, pageSize);
        return OperationResult<PagedResult<ContactListItemDto>>.Success(pagedResult);
    }
}
