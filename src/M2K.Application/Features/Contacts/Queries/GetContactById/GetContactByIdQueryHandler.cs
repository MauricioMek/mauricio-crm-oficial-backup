using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Contacts.Queries.GetContactById;

public class GetContactByIdQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetContactByIdQuery, OperationResult<ContactDetailDto>>
{
    public async Task<OperationResult<ContactDetailDto>> Handle(
        GetContactByIdQuery request,
        CancellationToken cancellationToken)
    {
        var contact = await db.Contacts.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (contact is null)
        {
            return OperationResult<ContactDetailDto>.Failure(
                OperationError.NotFound($"Contact with ID '{request.Id}' was not found."));
        }

        string? orgName = null;
        if (contact.OrganizationId.HasValue)
        {
            orgName = await db.Organizations.AsNoTracking()
                .Where(o => o.Id == contact.OrganizationId.Value)
                .Select(o => o.Name)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var opportunities = await db.Opportunities.AsNoTracking()
            .Where(o => o.ContactId == contact.Id)
            .OrderByDescending(o => o.CreatedAtUtc)
            .Select(o => new ContactOpportunitySummaryDto(o.Id, o.Name, o.Amount, o.Currency, o.Status.ToString()))
            .ToListAsync(cancellationToken);

        var activities = await db.Activities.AsNoTracking()
            .Where(a => a.ContactId == contact.Id)
            .OrderByDescending(a => a.OccurredAt)
            .Take(20)
            .Select(a => new ContactActivitySummaryDto(a.Id, a.Type.ToString(), a.Title, a.Description, a.OccurredAt))
            .ToListAsync(cancellationToken);

        var dto = new ContactDetailDto(
            contact.Id,
            contact.Name,
            contact.Email,
            contact.Phone,
            contact.OrganizationId,
            orgName,
            opportunities,
            activities,
            contact.CreatedAtUtc,
            contact.UpdatedAtUtc);

        return OperationResult<ContactDetailDto>.Success(dto);
    }
}
