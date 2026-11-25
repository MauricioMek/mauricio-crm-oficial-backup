using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Opportunities.Commands.MarkOpportunityWon;

public record MarkOpportunityWonCommand(Guid OpportunityId) : IRequest<OperationResult<Unit>>;

public class MarkOpportunityWonCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<MarkOpportunityWonCommand, OperationResult<Unit>>
{
    public async Task<OperationResult<Unit>> Handle(MarkOpportunityWonCommand request, CancellationToken cancellationToken)
    {
        var opportunity = await db.Opportunities.FirstOrDefaultAsync(o => o.Id == request.OpportunityId, cancellationToken);
        if (opportunity is null)
        {
            return OperationResult<Unit>.Failure(
                OperationError.NotFound($"Opportunity with ID '{request.OpportunityId}' was not found."));
        }

        try
        {
            opportunity.MarkAsWon();
            await db.SaveChangesAsync(cancellationToken);

            await auditService.RecordAsync(
                action: "crm.opportunity.won",
                resourceType: "Opportunity",
                resourceId: opportunity.Id.ToString(),
                data: new Dictionary<string, object?>
                {
                    ["status"] = opportunity.Status.ToString(),
                    ["amount"] = opportunity.Amount,
                    ["currency"] = opportunity.Currency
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
