using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Tasks.Commands.ReopenTask;

public record ReopenTaskCommand(Guid Id) : IRequest<OperationResult>;

public class ReopenTaskCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<ReopenTaskCommand, OperationResult>
{
    public async Task<OperationResult> Handle(ReopenTaskCommand request, CancellationToken cancellationToken)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);
        if (task == null)
        {
            return OperationResult.Failure(OperationError.NotFound("Task not found."));
        }

        task.Reopen();
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.task.reopen",
            resourceType: "CrmTask",
            resourceId: task.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["status"] = task.Status.ToString()
            },
            cancellationToken: cancellationToken);

        return OperationResult.Success();
    }
}
