using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Pipelines.Commands.CreatePipeline;

public record CreatePipelineCommand(
    string Name,
    List<string>? InitialStages = null) : IRequest<OperationResult<Guid>>;
