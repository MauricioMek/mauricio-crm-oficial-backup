using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Forms.Commands.UpdateForm;

public record UpdateFormCommand(
    Guid Id,
    string Title,
    string Slug,
    string FieldsJson,
    Guid? TargetPipelineId = null,
    Guid? TargetStageId = null) : IRequest<OperationResult>;

public class UpdateFormCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<UpdateFormCommand, OperationResult>
{
    public async Task<OperationResult> Handle(UpdateFormCommand request, CancellationToken cancellationToken)
    {
        var form = await db.Forms.FirstOrDefaultAsync(f => f.Id == request.Id, cancellationToken);
        if (form == null)
        {
            return OperationResult.Failure(OperationError.NotFound("Form not found."));
        }

        var slug = request.Slug.ToLowerInvariant().Trim();
        var slugConflict = await db.Forms.AnyAsync(f => f.Slug == slug && f.Id != request.Id, cancellationToken);
        if (slugConflict)
        {
            return OperationResult.Failure(OperationError.Conflict("A form with this slug already exists in the current tenant."));
        }

        form.Update(request.Title, slug, request.TargetPipelineId, request.TargetStageId, request.FieldsJson);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.form.update",
            resourceType: "CrmForm",
            resourceId: form.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["title"] = form.Title,
                ["slug"] = form.Slug
            },
            cancellationToken: cancellationToken);

        return OperationResult.Success();
    }
}
