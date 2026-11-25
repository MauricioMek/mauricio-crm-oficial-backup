using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Tasks.Commands.CompleteTask;

public record CompleteTaskCommand(Guid Id) : IRequest<OperationResult>;

public class CompleteTaskCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService,
    IClock clock) : IRequestHandler<CompleteTaskCommand, OperationResult>
{
    public async Task<OperationResult> Handle(CompleteTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);
        if (task == null)
        {
            return OperationResult.Failure(OperationError.NotFound("Task not found."));
        }

        task.Complete(clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.task.complete",
            resourceType: "CrmTask",
            resourceId: task.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["completedAt"] = task.CompletedAt?.ToString("o")
            },
            cancellationToken: cancellationToken);

        return OperationResult.Success();
    }
}
