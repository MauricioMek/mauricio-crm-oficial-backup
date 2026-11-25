using Foundation.Core.Models;
using Foundation.Storage.Abstractions;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Files.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Files.Queries.GetAttachmentDownload;

public record GetAttachmentDownloadQuery(Guid Id) : IRequest<OperationResult<FileDownloadDto>>;

public class GetAttachmentDownloadQueryHandler(
    IApplicationDbContext context,
    IObjectStorage objectStorage) : IRequestHandler<GetAttachmentDownloadQuery, OperationResult<FileDownloadDto>>
{
    public async Task<OperationResult<FileDownloadDto>> Handle(GetAttachmentDownloadQuery request, CancellationToken cancellationToken)
    {
        var attachment = await context.Attachments
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken);

        if (attachment is null)
        {
            return OperationResult<FileDownloadDto>.Failure(OperationError.NotFound($"Attachment with ID '{request.Id}' was not found."));
        }

        var storageObj = await objectStorage.OpenReadAsync(attachment.StorageKey, cancellationToken);
        if (storageObj is null)
        {
            return OperationResult<FileDownloadDto>.Failure(OperationError.NotFound($"Underlying file for attachment '{request.Id}' was not found in storage."));
        }

        var dto = new FileDownloadDto(
            storageObj.Content,
            attachment.FileName,
            attachment.ContentType);

        return OperationResult<FileDownloadDto>.Success(dto);
    }
}
