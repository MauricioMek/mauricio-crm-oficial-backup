using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using MediatR;

namespace M2K.Application.Features.Communication.Commands.ReceiveInboundMessage;

public record ReceiveInboundMessageCommand(
    CommunicationChannel Channel,
    string Sender,
    string Body,
    string? Subject = null,
    Guid? ContactId = null,
    Guid? LeadId = null) : IRequest<OperationResult<Guid>>;

public class ReceiveInboundMessageCommandHandler(
    IApplicationDbContext context) : IRequestHandler<ReceiveInboundMessageCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(ReceiveInboundMessageCommand request, CancellationToken cancellationToken)
    {
        var recipientIdentity = "crm-inbox@m2k.io";

        var message = new CommunicationMessage(
            request.Channel,
            MessageDirection.Inbound,
            request.Sender,
            recipientIdentity,
            request.Body,
            request.Subject,
            request.ContactId,
            request.LeadId);

        context.CommunicationMessages.Add(message);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<Guid>.Success(message.Id);
    }
}
