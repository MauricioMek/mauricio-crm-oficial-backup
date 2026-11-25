using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using MediatR;

namespace M2K.Application.Features.Communication.Commands.SendMessage;

public record SendMessageCommand(
    CommunicationChannel Channel,
    string Recipient,
    string Body,
    string? Subject = null,
    Guid? ContactId = null,
    Guid? LeadId = null,
    Guid? OpportunityId = null) : IRequest<OperationResult<Guid>>;

public class SendMessageCommandHandler(
    IApplicationDbContext context,
    ICurrentUser currentUser) : IRequestHandler<SendMessageCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        var senderIdentity = currentUser.UserName ?? "crm-outbound@m2k.io";

        var message = new CommunicationMessage(
            request.Channel,
            MessageDirection.Outbound,
            senderIdentity,
            request.Recipient,
            request.Body,
            request.Subject,
            request.ContactId,
            request.LeadId,
            request.OpportunityId);

        message.MarkSent();

        context.CommunicationMessages.Add(message);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<Guid>.Success(message.Id);
    }
}
