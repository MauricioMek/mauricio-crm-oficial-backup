using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Common.Models;
using M2K.Application.Features.Files.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Files.Queries.GetAttachments;

public record GetAttachmentsQuery(
    string? TargetEntityType = null,
    Guid? TargetEntityId = null,
    int PageNumber = 1,
    int PageSize = 20) : IRequest<OperationResult<PagedResult<AttachmentDto>>>;

public class GetAttachmentsQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetAttachmentsQuery, OperationResult<PagedResult<AttachmentDto>>>
{
    public async Task<OperationResult<PagedResult<AttachmentDto>>> Handle(GetAttachmentsQuery request, CancellationToken cancellationToken)
    {
        var query = context.Attachments.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.TargetEntityType))
        {
            var entityType = request.TargetEntityType.Trim();
            query = query.Where(a => a.TargetEntityType != null && a.TargetEntityType.ToLower() == entityType.ToLower());
        }

        if (request.TargetEntityId.HasValue && request.TargetEntityId.Value != Guid.Empty)
        {
            query = query.Where(a => a.TargetEntityId == request.TargetEntityId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 20 : (request.PageSize > 100 ? 100 : request.PageSize);

        var items = await query
            .OrderByDescending(a => a.CreatedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AttachmentDto(
                a.Id,
                a.FileName,
                a.ContentType,
                a.FileSizeBytes,
                a.TargetEntityType,
                a.TargetEntityId,
                a.Description,
                a.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        var result = new PagedResult<AttachmentDto>(items, totalCount, pageNumber, pageSize);
        return OperationResult<PagedResult<AttachmentDto>>.Success(result);
    }
}
