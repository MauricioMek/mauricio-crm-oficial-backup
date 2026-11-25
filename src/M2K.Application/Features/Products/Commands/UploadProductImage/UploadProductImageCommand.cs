using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;

namespace M2K.Application.Features.Products.Commands.UploadProductImage;

public record ProductImageDto(string Url);

public record UploadProductImageCommand(
    string FileName,
    string ContentType,
    Stream Content,
    long Length) : IRequest<OperationResult<ProductImageDto>>;

public class UploadProductImageCommandHandler(
    ITenantContext tenantContext,
    IProductImageStorage storage,
    IAuditService auditService) : IRequestHandler<UploadProductImageCommand, OperationResult<ProductImageDto>>
{
    public async Task<OperationResult<ProductImageDto>> Handle(UploadProductImageCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
            return OperationResult<ProductImageDto>.Failure(OperationError.Unauthorized("É necessário uma empresa ativa."));

        if (request.Length > ProductImageRules.MaxBytes)
            return OperationResult<ProductImageDto>.Failure(OperationError.Validation($"A imagem passa de {ProductImageRules.MaxBytes / (1024 * 1024)} MB."));

        // Never trust the declared length: buffer at most MaxBytes + 1 and judge what was really received.
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await request.Content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (buffer.Length > ProductImageRules.MaxBytes)
                return OperationResult<ProductImageDto>.Failure(OperationError.Validation($"A imagem passa de {ProductImageRules.MaxBytes / (1024 * 1024)} MB."));
        }

        var bytes = buffer.GetBuffer().AsSpan(0, (int)buffer.Length);
        var error = ProductImageRules.Validate(
            request.FileName, request.ContentType, buffer.Length,
            bytes[..Math.Min(ProductImageRules.HeaderLength, bytes.Length)], out var extension);
        if (error is not null)
            return OperationResult<ProductImageDto>.Failure(OperationError.Validation(error));

        buffer.Position = 0;
        var url = await storage.SaveAsync(tenantId, extension, buffer, cancellationToken);

        await auditService.RecordAsync(
            action: "crm.product.image.upload",
            resourceType: "Product",
            data: new Dictionary<string, object?> { ["url"] = url, ["bytes"] = buffer.Length },
            cancellationToken: cancellationToken);

        return OperationResult<ProductImageDto>.Success(new ProductImageDto(url));
    }
}
