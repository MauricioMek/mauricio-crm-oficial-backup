using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Forms.Commands.DeactivateForm;

public record DeactivateFormCommand(Guid Id) : IRequest<OperationResult>;

public class DeactivateFormCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<DeactivateFormCommand, OperationResult>
{
    public async Task<OperationResult> Handle(DeactivateFormCommand request, CancellationToken cancellationToken)
    {
        var form = await db.Forms.FirstOrDefaultAsync(f => f.Id == request.Id, cancellationToken);
        if (form == null)
        {
            return OperationResult.Failure(OperationError.NotFound("Form not found."));
        }

        form.Deactivate();
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.form.deactivate",
            resourceType: "CrmForm",
            resourceId: form.Id.ToString(),
            data: new Dictionary<string, object?> { ["isActive"] = false },
            cancellationToken: cancellationToken);

        return OperationResult.Success();
    }
}
