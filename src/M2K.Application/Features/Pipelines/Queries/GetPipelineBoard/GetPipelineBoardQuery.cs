using Foundation.Core.Models;
using MediatR;

namespace M2K.Application.Features.Pipelines.Queries.GetPipelineBoard;

public record GetPipelineBoardQuery(Guid? PipelineId = null) : IRequest<OperationResult<PipelineBoardDto>>;

public record PipelineBoardDto(Guid Id, string Name, bool IsActive, IReadOnlyList<PipelineBoardStageDto> Stages);

public record PipelineBoardStageDto(
    Guid Id,
    string Name,
    int OrderIndex,
    IReadOnlyList<PipelineBoardOpportunityDto> Opportunities);

public record PipelineBoardOpportunityDto(
    Guid Id,
    string Name,
    decimal Amount,
    string Currency,
    string Status,
    Guid? ContactId,
    string? ContactName,
    Guid? OrganizationId,
    string? OrganizationName,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    Guid StageId,
    Guid? LeadId,
    string? LeadName,
    string? LeadPhone = null,
    string? LeadSource = null,
    string? LastMessage = null);
