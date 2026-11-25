using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Common.Models;
using M2K.Application.Features.Tasks.DTOs;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Tasks.Queries.GetTasks;

public class GetTasksQueryHandler(
    IApplicationDbContext db,
    IClock clock) : IRequestHandler<GetTasksQuery, OperationResult<PagedResult<TaskSummaryDto>>>
{
    public async Task<OperationResult<PagedResult<TaskSummaryDto>>> Handle(
        GetTasksQuery request,
        CancellationToken cancellationToken)
    {
        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 10 : (request.PageSize > 100 ? 100 : request.PageSize);

        var query = db.Tasks.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim().ToLower();
            query = query.Where(t => t.Title.ToLower().Contains(term) ||
                                     (t.Description != null && t.Description.ToLower().Contains(term)));
        }

        if (request.Status.HasValue)
        {
            query = query.Where(t => t.Status == request.Status.Value);
        }

        if (request.Priority.HasValue)
        {
            query = query.Where(t => t.Priority == request.Priority.Value);
        }

        if (request.AssignedToId.HasValue)
        {
            query = query.Where(t => t.AssignedToId == request.AssignedToId.Value);
        }

        if (request.IsOverdue.HasValue && request.IsOverdue.Value)
        {
            var now = clock.UtcNow;
            query = query.Where(t => t.Status != CrmTaskStatus.Completed &&
                                     t.Status != CrmTaskStatus.Cancelled &&
                                     t.DueAt < now);
        }

        if (request.DueFrom.HasValue)
        {
            query = query.Where(t => t.DueAt >= request.DueFrom.Value);
        }

        if (request.DueTo.HasValue)
        {
            query = query.Where(t => t.DueAt <= request.DueTo.Value);
        }

        if (request.LeadId.HasValue)
        {
            query = query.Where(t => t.LeadId == request.LeadId.Value);
        }

        if (request.ContactId.HasValue)
        {
            query = query.Where(t => t.ContactId == request.ContactId.Value);
        }

        if (request.OpportunityId.HasValue)
        {
            query = query.Where(t => t.OpportunityId == request.OpportunityId.Value);
        }

        if (request.OrganizationId.HasValue)
        {
            query = query.Where(t => t.OrganizationId == request.OrganizationId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(t => t.DueAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TaskSummaryDto(
                t.Id,
                t.Title,
                t.Description,
                t.Status,
                t.Priority,
                t.DueAt,
                t.AssignedToId,
                t.Status == CrmTaskStatus.Completed,
                t.CompletedAt,
                t.LeadId,
                t.ContactId,
                t.OpportunityId,
                t.OrganizationId,
                t.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var pagedResult = new PagedResult<TaskSummaryDto>(items, totalCount, pageNumber, pageSize);
        return OperationResult<PagedResult<TaskSummaryDto>>.Success(pagedResult);
    }
}
