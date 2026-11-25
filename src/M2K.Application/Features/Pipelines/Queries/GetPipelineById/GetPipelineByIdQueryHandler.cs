using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Pipelines.Queries.GetPipelineById;

public class GetPipelineByIdQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetPipelineByIdQuery, OperationResult<PipelineDetailDto>>
{
    public async Task<OperationResult<PipelineDetailDto>> Handle(
        GetPipelineByIdQuery request,
        CancellationToken cancellationToken)
    {
        var pipeline = await db.Pipelines.AsNoTracking()
            .Include(p => p.Stages)
            .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

        if (pipeline is null)
        {
            return OperationResult<PipelineDetailDto>.Failure(
                OperationError.NotFound($"Pipeline with ID '{request.Id}' was not found."));
        }

        var stages = pipeline.Stages
            .OrderBy(s => s.OrderIndex)
            .Select(s => new PipelineStageDto(s.Id, s.Name, s.OrderIndex))
            .ToList();

        var dto = new PipelineDetailDto(
            pipeline.Id,
            pipeline.Name,
            pipeline.IsActive,
            stages,
            pipeline.CreatedAtUtc);

        return OperationResult<PipelineDetailDto>.Success(dto);
    }
}
