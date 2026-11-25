using Foundation.Core.Models;
using M2K.Application.Common.Models;
using M2K.Domain.Enums;
using MediatR;

namespace M2K.Application.Features.Opportunities.Queries.GetOpportunitiesPaged;

public record GetOpportunitiesPagedQuery : PagedRequest, IRequest<OperationResult<PagedResult<OpportunityListItemDto>>>
{
    public string? SearchTerm { get; init; }
    public Guid? PipelineId { get; init; }
    public Guid? StageId { get; init; }
    public OpportunityStatus? Status { get; init; }
    public Guid? ContactId { get; init; }
    public Guid? OrganizationId { get; init; }
}
