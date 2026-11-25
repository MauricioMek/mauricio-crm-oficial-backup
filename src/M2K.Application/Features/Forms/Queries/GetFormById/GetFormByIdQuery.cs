using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Forms.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Forms.Queries.GetFormById;

public record GetFormByIdQuery(Guid Id) : IRequest<OperationResult<FormDetailDto>>;

public class GetFormByIdQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetFormByIdQuery, OperationResult<FormDetailDto>>
{
    public async Task<OperationResult<FormDetailDto>> Handle(
        GetFormByIdQuery request,
        CancellationToken cancellationToken)
    {
        var form = await db.Forms.AsNoTracking().FirstOrDefaultAsync(f => f.Id == request.Id, cancellationToken);
        if (form == null)
        {
            return OperationResult<FormDetailDto>.Failure(OperationError.NotFound("Form not found."));
        }

        var dto = new FormDetailDto(
            form.Id,
            form.Title,
            form.Slug,
            form.PublicToken,
            form.IsActive,
            form.SubmissionsCount,
            form.TargetPipelineId,
            form.TargetStageId,
            form.FieldsJson,
            form.CreatedAtUtc,
            form.CreatedBy,
            form.UpdatedAtUtc,
            form.UpdatedBy);

        return OperationResult<FormDetailDto>.Success(dto);
    }
}
