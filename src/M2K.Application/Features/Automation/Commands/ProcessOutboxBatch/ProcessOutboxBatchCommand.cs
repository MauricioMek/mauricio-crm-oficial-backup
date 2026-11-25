using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Automation.Commands.ProcessOutboxBatch;

public record ProcessOutboxBatchCommand(int BatchSize = 20) : IRequest<OperationResult<int>>;

public class ProcessOutboxBatchCommandHandler(IApplicationDbContext context)
    : IRequestHandler<ProcessOutboxBatchCommand, OperationResult<int>>
{
    public async Task<OperationResult<int>> Handle(
        ProcessOutboxBatchCommand request,
        CancellationToken cancellationToken)
    {
        var batchSize = Math.Clamp(request.BatchSize, 1, 100);

        var pending = await context.OutboxMessages
            .Where(m => m.Status == OutboxMessageStatus.Pending)
            .OrderBy(m => m.CreatedAtUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        if (pending.Count == 0)
        {
            return OperationResult<int>.Success(0);
        }

        foreach (var msg in pending)
        {
            try
            {
                // In production, dispatch event via HTTP client to configured webhooks / n8n instances
                msg.MarkProcessed();
            }
            catch (Exception ex)
            {
                msg.RecordFailure(ex.Message);
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<int>.Success(pending.Count);
    }
}
