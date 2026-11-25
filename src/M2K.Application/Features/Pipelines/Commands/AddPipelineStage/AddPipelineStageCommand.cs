using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Pipelines.Commands.AddPipelineStage;

public record AddPipelineStageCommand(
    Guid PipelineId,
    string Name,
    int OrderIndex) : IRequest<OperationResult<Unit>>;
