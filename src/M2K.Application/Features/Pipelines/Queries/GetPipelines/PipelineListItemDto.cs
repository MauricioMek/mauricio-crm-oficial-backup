namespace M2K.Application.Features.Pipelines.Queries.GetPipelines;

public record PipelineListItemDto(
    Guid Id,
    string Name,
    bool IsActive,
    int StageCount,
    DateTimeOffset CreatedAtUtc);
