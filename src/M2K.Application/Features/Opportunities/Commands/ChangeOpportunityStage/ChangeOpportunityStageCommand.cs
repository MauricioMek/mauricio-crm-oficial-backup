using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Opportunities.Commands.ChangeOpportunityStage;

public record ChangeOpportunityStageCommand(
    Guid OpportunityId,
    Guid NewStageId) : IRequest<OperationResult<Unit>>;

public class ChangeOpportunityStageCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<ChangeOpportunityStageCommand, OperationResult<Unit>>
{
    public async Task<OperationResult<Unit>> Handle(ChangeOpportunityStageCommand request, CancellationToken cancellationToken)
    {
        var opportunity = await db.Opportunities.FirstOrDefaultAsync(o => o.Id == request.OpportunityId, cancellationToken);
        if (opportunity is null)
        {
            return OperationResult<Unit>.Failure(
                OperationError.NotFound($"Opportunity with ID '{request.OpportunityId}' was not found."));
        }

        // Validate that new stage exists and belongs to the opportunity's pipeline
        var stageExists = await db.PipelineStages.AnyAsync(
            s => s.Id == request.NewStageId && s.PipelineId == opportunity.PipelineId,
            cancellationToken);

        if (!stageExists)
        {
            return OperationResult<Unit>.Failure(
                OperationError.Validation("The target stage does not exist or does not belong to this opportunity's pipeline."));
        }

        try
        {
            var oldStageId = opportunity.PipelineStageId;
            var oldStatus = opportunity.Status;
            opportunity.ChangeStage(request.NewStageId);
            var wasReopened = oldStatus != opportunity.Status;
            await db.SaveChangesAsync(cancellationToken);

            if (wasReopened)
            {
                await auditService.RecordAsync(
                    action: "crm.opportunity.reopened",
                    resourceType: "Opportunity",
                    resourceId: opportunity.Id.ToString(),
                    data: new Dictionary<string, object?>
                    {
                        ["oldStatus"] = oldStatus.ToString(),
                        ["newStatus"] = opportunity.Status.ToString(),
                        ["targetStageId"] = request.NewStageId
                    },
                    cancellationToken: cancellationToken);
            }

            await auditService.RecordAsync(
                action: "crm.opportunity.stage_changed",
                resourceType: "Opportunity",
                resourceId: opportunity.Id.ToString(),
                data: new Dictionary<string, object?>
                {
                    ["oldStageId"] = oldStageId,
                    ["newStageId"] = request.NewStageId,
                    ["reopened"] = wasReopened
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
