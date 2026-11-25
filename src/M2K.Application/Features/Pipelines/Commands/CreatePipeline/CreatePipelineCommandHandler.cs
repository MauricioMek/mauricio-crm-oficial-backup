using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;

namespace M2K.Application.Features.Pipelines.Commands.CreatePipeline;

public class CreatePipelineCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<CreatePipelineCommand, OperationResult<Guid>>
{
    private static readonly string[] DefaultStageNames = ["Novo", "Qualificação", "Proposta", "Fechamento"];

    public async Task<OperationResult<Guid>> Handle(CreatePipelineCommand request, CancellationToken cancellationToken)
    {
        var pipeline = new Pipeline(request.Name);

        if (request.InitialStages != null && request.InitialStages.Count > 0)
        {
            for (var i = 0; i < request.InitialStages.Count; i++)
            {
                var stageName = request.InitialStages[i];
                if (!string.IsNullOrWhiteSpace(stageName))
                {
                    pipeline.AddStage(stageName.Trim(), i);
                }
            }
        }

        if (pipeline.Stages.Count == 0)
        {
            for (var i = 0; i < DefaultStageNames.Length; i++)
            {
                pipeline.AddStage(DefaultStageNames[i], i);
            }
        }

        db.Pipelines.Add(pipeline);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.pipeline.create",
            resourceType: "Pipeline",
            resourceId: pipeline.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["name"] = pipeline.Name,
                ["stageCount"] = pipeline.Stages.Count
            },
            cancellationToken: cancellationToken);

        return OperationResult<Guid>.Success(pipeline.Id);
    }
}
