using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Forms.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Forms.Queries.GetFormSubmissions;

public record GetFormSubmissionsQuery(Guid FormId) : IRequest<OperationResult<IReadOnlyList<FormSubmissionDto>>>;

public class GetFormSubmissionsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetFormSubmissionsQuery, OperationResult<IReadOnlyList<FormSubmissionDto>>>
{
    public async Task<OperationResult<IReadOnlyList<FormSubmissionDto>>> Handle(
        GetFormSubmissionsQuery request,
        CancellationToken cancellationToken)
    {
        var formExists = await db.Forms.AnyAsync(f => f.Id == request.FormId, cancellationToken);
        if (!formExists)
        {
            return OperationResult<IReadOnlyList<FormSubmissionDto>>.Failure(OperationError.NotFound("Form not found."));
        }

        var items = await db.FormSubmissions
            .AsNoTracking()
            .Where(s => s.FormId == request.FormId)
            .OrderByDescending(s => s.SubmittedAtUtc)
            .Select(s => new FormSubmissionDto(
                s.Id,
                s.FormId,
                s.SubmittedAtUtc,
                s.PayloadJson,
                s.CreatedLeadId))
            .ToListAsync(cancellationToken);

        return OperationResult<IReadOnlyList<FormSubmissionDto>>.Success(items);
    }
}
