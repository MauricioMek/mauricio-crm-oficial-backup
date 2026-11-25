using Foundation.Core.Models;
using Foundation.Storage.Abstractions;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Files.Commands.DeleteAttachment;

public record DeleteAttachmentCommand(Guid Id) : IRequest<OperationResult<bool>>;

public class DeleteAttachmentCommandHandler(
    IApplicationDbContext context,
    IObjectStorage objectStorage) : IRequestHandler<DeleteAttachmentCommand, OperationResult<bool>>
{
    public async Task<OperationResult<bool>> Handle(DeleteAttachmentCommand request, CancellationToken cancellationToken)
    {
        var attachment = await context.Attachments
            .FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken);

        if (attachment is null)
        {
            return OperationResult<bool>.Failure(OperationError.NotFound($"Attachment with ID '{request.Id}' was not found."));
        }

        try
        {
            await objectStorage.DeleteAsync(attachment.StorageKey, cancellationToken);
        }
        catch
        {
            // Even if physical file cleanup fails, proceed with database deletion
        }

        context.Attachments.Remove(attachment);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<bool>.Success(true);
    }
}
