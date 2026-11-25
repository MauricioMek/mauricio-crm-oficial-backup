using FluentValidation;
using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using M2K.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Customers;

/// <summary>Saves the attendant's preference notes for the customer behind a lead (shared by every lead of the same WhatsApp number).</summary>
public record SetCustomerPreferencesCommand(Guid LeadId, string? Notes) : IRequest<OperationResult>;

public class SetCustomerPreferencesCommandValidator : AbstractValidator<SetCustomerPreferencesCommand>
{
    public SetCustomerPreferencesCommandValidator()
    {
        RuleFor(x => x.Notes).MaximumLength(CustomerProfile.MaxNotesLength);
    }
}

public class SetCustomerPreferencesCommandHandler(
    IApplicationDbContext db,
    ITenantContext tenantContext,
    IAuditService auditService) : IRequestHandler<SetCustomerPreferencesCommand, OperationResult>
{
    public async Task<OperationResult> Handle(SetCustomerPreferencesCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
        {
            return OperationResult.Failure(OperationError.Unauthorized("A valid tenant context is required."));
        }

        var lead = await db.Leads.AsNoTracking().FirstOrDefaultAsync(l => l.Id == request.LeadId, cancellationToken);
        if (lead is null)
        {
            return OperationResult.Failure(OperationError.NotFound("Cliente não encontrado."));
        }

        var key = CustomerKeys.KeyFor(lead.Id, lead.Phone);
        var profile = await db.CustomerProfiles.FirstOrDefaultAsync(p => p.CustomerKey == key, cancellationToken);
        if (profile is null)
        {
            profile = new CustomerProfile(tenantId, key);
            db.CustomerProfiles.Add(profile);
        }

        try
        {
            profile.SetNotes(request.Notes);
        }
        catch (DomainException ex)
        {
            return OperationResult.Failure(OperationError.Validation(ex.Message));
        }

        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.customer.preferences",
            resourceType: "CustomerProfile",
            resourceId: profile.Id.ToString(),
            data: new Dictionary<string, object?> { ["leadId"] = lead.Id.ToString(), ["hasNotes"] = profile.PreferenceNotes is not null },
            cancellationToken: cancellationToken);

        return OperationResult.Success();
    }
}
