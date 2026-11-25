using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Forms.Commands.CreateForm;

public class CreateFormCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<CreateFormCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(CreateFormCommand request, CancellationToken cancellationToken)
    {
        var slug = request.Slug.ToLowerInvariant().Trim();
        var slugExists = await db.Forms.AnyAsync(f => f.Slug == slug, cancellationToken);
        if (slugExists)
        {
            return OperationResult<Guid>.Failure(OperationError.Conflict("A form with this slug already exists in the current tenant."));
        }

        var form = new CrmForm(
            request.Title,
            slug,
            request.FieldsJson,
            request.TargetPipelineId,
            request.TargetStageId);

        db.Forms.Add(form);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.form.create",
            resourceType: "CrmForm",
            resourceId: form.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["title"] = form.Title,
                ["slug"] = form.Slug,
                ["publicToken"] = form.PublicToken
            },
            cancellationToken: cancellationToken);

        return OperationResult<Guid>.Success(form.Id);
    }
}
