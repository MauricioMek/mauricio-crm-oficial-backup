using Foundation.Core.Models;
using M2K.Application.Common.Models;
using M2K.Domain.Enums;
using MediatR;

namespace M2K.Application.Features.Activities.Queries.GetActivitiesTimeline;

public record GetActivitiesTimelineQuery : PagedRequest, IRequest<OperationResult<PagedResult<ActivityTimelineItemDto>>>
{
    public Guid? LeadId { get; init; }
    public Guid? ContactId { get; init; }
    public Guid? OpportunityId { get; init; }
    public Guid? OrganizationId { get; init; }
    public ActivityType? Type { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
}
