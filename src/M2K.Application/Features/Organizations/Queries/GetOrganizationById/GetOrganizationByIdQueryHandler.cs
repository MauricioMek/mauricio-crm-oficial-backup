using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Organizations.Queries.GetOrganizationById;

public class GetOrganizationByIdQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetOrganizationByIdQuery, OperationResult<OrganizationDetailDto>>
{
    public async Task<OperationResult<OrganizationDetailDto>> Handle(
        GetOrganizationByIdQuery request,
        CancellationToken cancellationToken)
    {
        var org = await db.Organizations.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);

        if (org is null)
        {
            return OperationResult<OrganizationDetailDto>.Failure(
                OperationError.NotFound($"Organization with ID '{request.Id}' was not found."));
        }

        var contacts = await db.Contacts.AsNoTracking()
            .Where(c => c.OrganizationId == org.Id)
            .OrderBy(c => c.Name)
            .Select(c => new OrganizationContactSummaryDto(c.Id, c.Name, c.Email, c.Phone))
            .ToListAsync(cancellationToken);

        var opportunities = await db.Opportunities.AsNoTracking()
            .Where(o => o.OrganizationId == org.Id)
            .OrderByDescending(o => o.CreatedAtUtc)
            .Select(o => new OrganizationOpportunitySummaryDto(o.Id, o.Name, o.Amount, o.Currency, o.Status.ToString()))
            .ToListAsync(cancellationToken);

        var activities = await db.Activities.AsNoTracking()
            .Where(a => a.OrganizationId == org.Id)
            .OrderByDescending(a => a.OccurredAt)
            .Take(20)
            .Select(a => new OrganizationActivitySummaryDto(a.Id, a.Type.ToString(), a.Title, a.Description, a.OccurredAt))
            .ToListAsync(cancellationToken);

        var dto = new OrganizationDetailDto(
            org.Id,
            org.Name,
            org.Industry,
            org.Website,
            contacts,
            opportunities,
            activities,
            org.CreatedAtUtc,
            org.UpdatedAtUtc);

        return OperationResult<OrganizationDetailDto>.Success(dto);
    }
}
