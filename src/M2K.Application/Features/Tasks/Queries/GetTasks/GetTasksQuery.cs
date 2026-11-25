using Foundation.Core.Models;
using M2K.Application.Common.Models;
using M2K.Application.Features.Tasks.DTOs;
using M2K.Domain.Enums;
using MediatR;

namespace M2K.Application.Features.Tasks.Queries.GetTasks;

public record GetTasksQuery : PagedRequest, IRequest<OperationResult<PagedResult<TaskSummaryDto>>>
{
    public CrmTaskStatus? Status { get; init; }
    public TaskPriority? Priority { get; init; }
    public Guid? AssignedToId { get; init; }
    public bool? IsOverdue { get; init; }
    public DateTimeOffset? DueFrom { get; init; }
    public DateTimeOffset? DueTo { get; init; }
    public Guid? LeadId { get; init; }
    public Guid? ContactId { get; init; }
    public Guid? OpportunityId { get; init; }
    public Guid? OrganizationId { get; init; }
    public string? SearchTerm { get; init; }
}
