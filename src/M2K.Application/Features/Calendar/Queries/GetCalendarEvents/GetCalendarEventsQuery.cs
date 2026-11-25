using Foundation.Core.Models;
using M2K.Application.Features.Calendar.DTOs;
using M2K.Domain.Enums;
using MediatR;

namespace M2K.Application.Features.Calendar.Queries.GetCalendarEvents;

public record GetCalendarEventsQuery : IRequest<OperationResult<IReadOnlyList<CalendarEventSummaryDto>>>
{
    public DateTimeOffset? StartFrom { get; init; }
    public DateTimeOffset? StartTo { get; init; }
    public CalendarEventType? Type { get; init; }
    public Guid? OrganizerId { get; init; }
    public Guid? LeadId { get; init; }
    public Guid? ContactId { get; init; }
    public Guid? OpportunityId { get; init; }
    public Guid? OrganizationId { get; init; }
    public bool IncludeCancelled { get; init; } = false;
}
