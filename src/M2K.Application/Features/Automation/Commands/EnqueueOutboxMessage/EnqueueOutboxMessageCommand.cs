using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;

namespace M2K.Application.Features.Automation.Commands.EnqueueOutboxMessage;

public record EnqueueOutboxMessageCommand(
    string EventType,
    string Payload) : IRequest<OperationResult<Guid>>;

public class EnqueueOutboxMessageCommandHandler(IApplicationDbContext context)
    : IRequestHandler<EnqueueOutboxMessageCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(
        EnqueueOutboxMessageCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.EventType))
        {
            return OperationResult<Guid>.Failure(OperationError.Validation("EventType is required."));
        }

        if (string.IsNullOrWhiteSpace(request.Payload))
        {
            return OperationResult<Guid>.Failure(OperationError.Validation("Payload is required."));
        }

        var message = new CrmOutboxMessage(request.EventType, request.Payload);
        context.OutboxMessages.Add(message);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<Guid>.Success(message.Id);
    }
}
