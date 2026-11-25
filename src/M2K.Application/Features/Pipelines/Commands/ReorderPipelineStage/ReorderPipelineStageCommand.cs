using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Pipelines.Commands.ReorderPipelineStage;

public record ReorderPipelineStageCommand(
    Guid PipelineId,
    Guid StageId,
    int NewOrderIndex) : IRequest<OperationResult<Unit>>;

public class ReorderPipelineStageCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<ReorderPipelineStageCommand, OperationResult<Unit>>
{
    public async Task<OperationResult<Unit>> Handle(ReorderPipelineStageCommand request, CancellationToken cancellationToken)
    {
        var pipeline = await db.Pipelines
            .Include(p => p.Stages)
            .FirstOrDefaultAsync(p => p.Id == request.PipelineId, cancellationToken);

        if (pipeline is null)
        {
            return OperationResult<Unit>.Failure(
                OperationError.NotFound($"Pipeline with ID '{request.PipelineId}' was not found."));
        }

        try
        {
            var orderedStageIds = pipeline.Stages.OrderBy(s => s.OrderIndex).Select(s => s.Id).ToList();
            if (!orderedStageIds.Contains(request.StageId))
                return OperationResult<Unit>.Failure(OperationError.Validation("Stage not found in the specified pipeline."));
            if (request.NewOrderIndex < 0 || request.NewOrderIndex >= orderedStageIds.Count)
                return OperationResult<Unit>.Failure(OperationError.Validation($"Order index must be between 0 and {orderedStageIds.Count - 1}."));

            await using var transaction = await db.BeginTransactionAsync(cancellationToken);
            pipeline.ParkStageOrdersForReorder();
            await db.SaveChangesAsync(cancellationToken);
            pipeline.ReorderStage(request.StageId, request.NewOrderIndex);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            await auditService.RecordAsync(
                action: "crm.pipeline.stage.reorder",
                resourceType: "PipelineStage",
                resourceId: request.StageId.ToString(),
                data: new Dictionary<string, object?>
                {
                    ["pipelineId"] = pipeline.Id,
                    ["stageId"] = request.StageId,
                    ["newOrderIndex"] = request.NewOrderIndex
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
