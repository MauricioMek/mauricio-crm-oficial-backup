using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Pipelines.Queries.GetPipelineById;

public record GetPipelineByIdQuery(Guid Id) : IRequest<OperationResult<PipelineDetailDto>>;
