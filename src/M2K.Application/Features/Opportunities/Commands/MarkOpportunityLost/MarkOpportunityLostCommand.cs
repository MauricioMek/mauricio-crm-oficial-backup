using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Opportunities.Commands.MarkOpportunityLost;

public record MarkOpportunityLostCommand(
    Guid OpportunityId,
    string Reason) : IRequest<OperationResult<Unit>>;

public class MarkOpportunityLostCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<MarkOpportunityLostCommand, OperationResult<Unit>>
{
    public async Task<OperationResult<Unit>> Handle(MarkOpportunityLostCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return OperationResult<Unit>.Failure(
                OperationError.Validation("Reason is required when marking an opportunity as lost."));
        }

        var opportunity = await db.Opportunities.FirstOrDefaultAsync(o => o.Id == request.OpportunityId, cancellationToken);
        if (opportunity is null)
        {
            return OperationResult<Unit>.Failure(
                OperationError.NotFound($"Opportunity with ID '{request.OpportunityId}' was not found."));
        }

        try
        {
            opportunity.MarkAsLost(request.Reason.Trim());
            await db.SaveChangesAsync(cancellationToken);

            await auditService.RecordAsync(
                action: "crm.opportunity.lost",
                resourceType: "Opportunity",
                resourceId: opportunity.Id.ToString(),
                data: new Dictionary<string, object?>
                {
                    ["status"] = opportunity.Status.ToString(),
                    ["reason"] = request.Reason.Trim()
                },
                cancellationToken: cancellationToken);

            return OperationResult<Unit>.Success(Unit.Value);
        }
        catch (DomainException dex)
        {
            return OperationResult<Unit>.Failure(OperationError.Validation(dex.Message));
        }
    }
}
