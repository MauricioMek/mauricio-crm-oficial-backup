using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Pipelines.Commands.RenamePipelineStage;

public record RenamePipelineStageCommand(
    Guid PipelineId,
    Guid StageId,
    string NewName) : IRequest<OperationResult<Unit>>;

public class RenamePipelineStageCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<RenamePipelineStageCommand, OperationResult<Unit>>
{
    public async Task<OperationResult<Unit>> Handle(RenamePipelineStageCommand request, CancellationToken cancellationToken)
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
            pipeline.RenameStage(request.StageId, request.NewName);
            await db.SaveChangesAsync(cancellationToken);

            await auditService.RecordAsync(
                action: "crm.pipeline.stage.rename",
                resourceType: "PipelineStage",
                resourceId: request.StageId.ToString(),
                data: new Dictionary<string, object?>
                {
                    ["pipelineId"] = pipeline.Id,
                    ["newName"] = request.NewName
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
