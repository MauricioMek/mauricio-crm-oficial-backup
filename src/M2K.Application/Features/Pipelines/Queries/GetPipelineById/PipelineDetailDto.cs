namespace M2K.Application.Features.Pipelines.Queries.GetPipelineById;

public record PipelineDetailDto(
    Guid Id,
    string Name,
    bool IsActive,
    IReadOnlyList<PipelineStageDto> Stages,
    DateTimeOffset CreatedAtUtc);

public record PipelineStageDto(
    Guid Id,
    string Name,
    int OrderIndex);
