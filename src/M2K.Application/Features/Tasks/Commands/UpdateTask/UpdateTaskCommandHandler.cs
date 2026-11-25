using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Tasks.Commands.UpdateTask;

public class UpdateTaskCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<UpdateTaskCommand, OperationResult>
{
    public async Task<OperationResult> Handle(UpdateTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);
        if (task == null)
        {
            return OperationResult.Failure(OperationError.NotFound("Task not found."));
        }

        task.Update(request.Title, request.Description, request.Priority, request.DueAt, request.AssignedToId);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.task.update",
            resourceType: "CrmTask",
            resourceId: task.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["title"] = task.Title,
                ["priority"] = task.Priority.ToString(),
                ["dueAt"] = task.DueAt.ToString("o"),
                ["assignedToId"] = task.AssignedToId
            },
            cancellationToken: cancellationToken);

        return OperationResult.Success();
    }
}
