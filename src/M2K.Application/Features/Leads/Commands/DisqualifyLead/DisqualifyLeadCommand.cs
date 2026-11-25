using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Leads.Commands.DisqualifyLead;

public record DisqualifyLeadCommand(Guid Id, string? Reason = null) : IRequest<OperationResult<Unit>>;

public class DisqualifyLeadCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<DisqualifyLeadCommand, OperationResult<Unit>>
{
    public async Task<OperationResult<Unit>> Handle(DisqualifyLeadCommand request, CancellationToken cancellationToken)
    {
        var lead = await db.Leads.FirstOrDefaultAsync(l => l.Id == request.Id, cancellationToken);
        if (lead is null)
        {
            return OperationResult<Unit>.Failure(
                OperationError.NotFound($"Lead with ID '{request.Id}' was not found."));
        }

        try
        {
            lead.Disqualify(request.Reason);
            await db.SaveChangesAsync(cancellationToken);

            await auditService.RecordAsync(
                action: "crm.lead.disqualify",
                resourceType: "Lead",
                resourceId: lead.Id.ToString(),
                data: new Dictionary<string, object?>
                {
                    ["status"] = lead.Status.ToString(),
                    ["reason"] = request.Reason
                },
                cancellationToken: cancellationToken);

            return OperationResult<Unit>.Success(Unit.Value);
        }
        catch (DomainException dex)
        {
            return OperationResult<Unit>.Failure(OperationError.Validation(dex.Message));
        }
    }
}
