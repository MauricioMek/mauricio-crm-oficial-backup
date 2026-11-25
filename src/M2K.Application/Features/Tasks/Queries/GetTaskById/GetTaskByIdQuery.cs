using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Tasks.DTOs;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Tasks.Queries.GetTaskById;

public record GetTaskByIdQuery(Guid Id) : IRequest<OperationResult<TaskDetailDto>>;

public class GetTaskByIdQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetTaskByIdQuery, OperationResult<TaskDetailDto>>
{
    public async Task<OperationResult<TaskDetailDto>> Handle(GetTaskByIdQuery request, CancellationToken cancellationToken)
    {
        var task = await db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);
        if (task == null)
        {
            return OperationResult<TaskDetailDto>.Failure(OperationError.NotFound("Task not found."));
        }

        var dto = new TaskDetailDto(
            task.Id,
            task.Title,
            task.Description,
            task.Status,
            task.Priority,
            task.DueAt,
            task.AssignedToId,
            task.Status == CrmTaskStatus.Completed,
            task.CompletedAt,
            task.LeadId,
            task.ContactId,
            task.OpportunityId,
            task.OrganizationId,
            task.CreatedAtUtc,
            task.CreatedBy,
            task.UpdatedAtUtc,
            task.UpdatedBy);

        return OperationResult<TaskDetailDto>.Success(dto);
    }
}
