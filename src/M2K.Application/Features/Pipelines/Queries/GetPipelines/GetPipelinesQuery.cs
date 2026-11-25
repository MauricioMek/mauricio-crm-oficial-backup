using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Pipelines.Queries.GetPipelines;

public record GetPipelinesQuery(bool? ActiveOnly = true) : IRequest<OperationResult<IReadOnlyList<PipelineListItemDto>>>;
