using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Communication.Commands.DeleteMessageTemplate;

public record DeleteMessageTemplateCommand(Guid Id) : IRequest<OperationResult<bool>>;

public class DeleteMessageTemplateCommandHandler(IApplicationDbContext context)
    : IRequestHandler<DeleteMessageTemplateCommand, OperationResult<bool>>
{
    public async Task<OperationResult<bool>> Handle(DeleteMessageTemplateCommand request, CancellationToken cancellationToken)
    {
        var template = await context.MessageTemplates
            .FirstOrDefaultAsync(t => t.Id == request.Id, cancellationToken);

        if (template is null)
        {
            return OperationResult<bool>.Failure(OperationError.NotFound($"Message template with ID '{request.Id}' was not found."));
        }

        context.MessageTemplates.Remove(template);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<bool>.Success(true);
    }
}
