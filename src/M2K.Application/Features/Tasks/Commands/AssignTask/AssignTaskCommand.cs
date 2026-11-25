using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Tasks.Commands.AssignTask;

public record AssignTaskCommand(Guid Id, Guid? AssigneeId) : IRequest<OperationResult>;

public class AssignTaskCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<AssignTaskCommand, OperationResult>
{
    public async Task<OperationResult> Handle(AssignTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);
        if (task == null)
        {
            return OperationResult.Failure(OperationError.NotFound("Task not found."));
        }

        task.AssignTo(request.AssigneeId);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.task.assign",
            resourceType: "CrmTask",
            resourceId: task.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["assignedToId"] = request.AssigneeId
            },
            cancellationToken: cancellationToken);

        return OperationResult.Success();
    }
}
