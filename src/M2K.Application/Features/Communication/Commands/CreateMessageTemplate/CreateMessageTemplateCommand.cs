using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Communication.Commands.CreateMessageTemplate;

public record CreateMessageTemplateCommand(
    string Name,
    CommunicationChannel Channel,
    string Content,
    string? Subject = null,
    string? Category = null) : IRequest<OperationResult<Guid>>;

public class CreateMessageTemplateCommandHandler(IApplicationDbContext context)
    : IRequestHandler<CreateMessageTemplateCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(CreateMessageTemplateCommand request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var exists = await context.MessageTemplates
            .AnyAsync(t => t.Name.ToLower() == name.ToLower() && t.Channel == request.Channel, cancellationToken);

        if (exists)
        {
            return OperationResult<Guid>.Failure(OperationError.Conflict($"A template with name '{name}' already exists for this channel."));
        }

        var template = new MessageTemplate(
            name,
            request.Channel,
            request.Content,
            request.Subject,
            request.Category);

        context.MessageTemplates.Add(template);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<Guid>.Success(template.Id);
    }
}
