using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Forms.Commands.ActivateForm;

public record ActivateFormCommand(Guid Id) : IRequest<OperationResult>;

public class ActivateFormCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<ActivateFormCommand, OperationResult>
{
    public async Task<OperationResult> Handle(ActivateFormCommand request, CancellationToken cancellationToken)
    {
        var form = await db.Forms.FirstOrDefaultAsync(f => f.Id == request.Id, cancellationToken);
        if (form == null)
        {
            return OperationResult.Failure(OperationError.NotFound("Form not found."));
        }

        form.Activate();
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.form.activate",
            resourceType: "CrmForm",
            resourceId: form.Id.ToString(),
            data: new Dictionary<string, object?> { ["isActive"] = true },
            cancellationToken: cancellationToken);

        return OperationResult.Success();
    }
}
