using Foundation.Core.Models;
using Foundation.Storage.Abstractions;
using Foundation.Storage.Models;
using Foundation.Storage.Validation;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Files.DTOs;
using M2K.Domain.Entities;
using MediatR;

namespace M2K.Application.Features.Files.Commands.UploadAttachment;

public record UploadAttachmentCommand(
    string FileName,
    string ContentType,
    Stream ContentStream,
    long Length,
    string? TargetEntityType = null,
    Guid? TargetEntityId = null,
    string? Description = null) : IRequest<OperationResult<AttachmentDto>>;

public class UploadAttachmentCommandHandler(
    IApplicationDbContext context,
    ITenantContext tenantContext,
    IObjectStorage objectStorage,
    FileValidationPolicy? validationPolicy = null) : IRequestHandler<UploadAttachmentCommand, OperationResult<AttachmentDto>>
{
    public async Task<OperationResult<AttachmentDto>> Handle(UploadAttachmentCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is null)
        {
            return OperationResult<AttachmentDto>.Failure(OperationError.Unauthorized("A valid tenant context is required."));
        }

        var tenantId = tenantContext.TenantId.Value;
        var safeFileName = Path.GetFileName(request.FileName);
        var storageKey = $"tenants/{tenantId}/{Guid.NewGuid():N}_{safeFileName}";

        var mimeType = string.IsNullOrWhiteSpace(request.ContentType)
            ? "application/octet-stream"
            : request.ContentType.Split(';')[0].Trim().ToLowerInvariant();

        try
        {
            validationPolicy?.Validate(storageKey, request.Length, mimeType);
        }
        catch (Exception ex)
        {
            return OperationResult<AttachmentDto>.Failure(OperationError.Validation($"File validation failed: {ex.Message}"));
        }

        StoredObject stored;
        try
        {
            stored = await objectStorage.StoreAsync(
                new StoreObjectRequest(storageKey, request.ContentStream, mimeType),
                cancellationToken);
        }
        catch (Exception ex)
        {
            return OperationResult<AttachmentDto>.Failure(OperationError.External($"Failed to store file: {ex.Message}"));
        }

        var attachment = new CrmAttachment(
            safeFileName,
            mimeType,
            stored.Length,
            stored.Key,
            stored.Hash ?? string.Empty,
            request.TargetEntityType,
            request.TargetEntityId,
            request.Description);

        context.Attachments.Add(attachment);
        await context.SaveChangesAsync(cancellationToken);

        var dto = new AttachmentDto(
            attachment.Id,
            attachment.FileName,
            attachment.ContentType,
            attachment.FileSizeBytes,
            attachment.TargetEntityType,
            attachment.TargetEntityId,
            attachment.Description,
            attachment.CreatedAtUtc);

        return OperationResult<AttachmentDto>.Success(dto);
    }
}
