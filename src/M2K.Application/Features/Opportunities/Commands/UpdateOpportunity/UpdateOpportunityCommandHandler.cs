using Foundation.Core.Models;
using Foundation.Domain.Primitives;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Opportunities.Commands.UpdateOpportunity;

public sealed class UpdateOpportunityCommandHandler(IApplicationDbContext db, IAuditService auditService)
    : IRequestHandler<UpdateOpportunityCommand, OperationResult<Unit>>
{
    public async Task<OperationResult<Unit>> Handle(UpdateOpportunityCommand request, CancellationToken cancellationToken)
    {
        var opportunity = await db.Opportunities.FirstOrDefaultAsync(o => o.Id == request.OpportunityId, cancellationToken);
        if (opportunity is null)
            return OperationResult<Unit>.Failure(OperationError.NotFound($"Opportunity with ID '{request.OpportunityId}' was not found."));

        if (opportunity.Status != OpportunityStatus.Open)
            return OperationResult<Unit>.Failure(OperationError.Validation("Only open opportunities can be updated."));

        if (request.ContactId.HasValue && !await db.Contacts.AnyAsync(c => c.Id == request.ContactId.Value, cancellationToken))
            return OperationResult<Unit>.Failure(OperationError.Validation("The specified contact does not exist in the current tenant."));

        if (request.OrganizationId.HasValue && !await db.Organizations.AnyAsync(o => o.Id == request.OrganizationId.Value, cancellationToken))
            return OperationResult<Unit>.Failure(OperationError.Validation("The specified organization does not exist in the current tenant."));

        opportunity.UpdateDetails(request.Name, new Money(request.Amount, request.Currency));
        opportunity.UpdateAssociations(request.ContactId, request.OrganizationId);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync("crm.opportunity.update", "Opportunity", opportunity.Id.ToString(),
            new Dictionary<string, object?>
            {
                ["name"] = opportunity.Name, ["amount"] = opportunity.Amount, ["currency"] = opportunity.Currency,
                ["contactId"] = opportunity.ContactId, ["organizationId"] = opportunity.OrganizationId
            }, cancellationToken);

        return OperationResult<Unit>.Success(Unit.Value);
    }
}
