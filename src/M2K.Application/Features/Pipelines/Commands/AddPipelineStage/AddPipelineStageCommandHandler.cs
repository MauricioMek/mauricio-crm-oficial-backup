using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Pipelines.Commands.AddPipelineStage;

public class AddPipelineStageCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<AddPipelineStageCommand, OperationResult<Unit>>
{
    public async Task<OperationResult<Unit>> Handle(AddPipelineStageCommand request, CancellationToken cancellationToken)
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
            var stage = pipeline.AddStage(request.Name, request.OrderIndex);
            db.PipelineStages.Add(stage);
            await db.SaveChangesAsync(cancellationToken);

            await auditService.RecordAsync(
                action: "crm.pipeline.stage.add",
                resourceType: "PipelineStage",
                resourceId: pipeline.Id.ToString(),
                data: new Dictionary<string, object?>
                {
                    ["pipelineId"] = pipeline.Id,
                    ["stageName"] = request.Name,
                    ["orderIndex"] = request.OrderIndex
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
