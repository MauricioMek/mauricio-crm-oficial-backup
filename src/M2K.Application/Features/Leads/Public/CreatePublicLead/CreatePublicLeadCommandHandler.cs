using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Leads.Public.CreatePublicLead;

public class CreatePublicLeadCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService)
    : IRequestHandler<CreatePublicLeadCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(
        CreatePublicLeadCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Verify that tenant exists and is active
        var tenantExists = await db.Tenants
            .AsNoTracking()
            .AnyAsync(t => t.Id == request.TenantId && t.IsActive, cancellationToken);

        if (!tenantExists)
        {
            return OperationResult<Guid>.Failure(
                OperationError.NotFound("Tenant não encontrado ou inativo."));
        }

        // 2. Instantiate Lead with explicit TenantId
        var lead = new Lead(
            name: request.Name.Trim(),
            email: request.Email?.Trim(),
            phone: request.Phone?.Trim(),
            companyName: null,
            source: string.IsNullOrWhiteSpace(request.Source) ? "landing_page" : request.Source.Trim())
        {
            TenantId = request.TenantId
        };

        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            lead.UpdateDetails(lead.Name, lead.Email, lead.Phone, lead.CompanyName, request.Notes.Trim());
        }

        db.Leads.Add(lead);
        await db.SaveChangesAsync(cancellationToken);

        // 3. Record audit trail
        await auditService.RecordAsync(
            action: "crm.lead.public_create",
            resourceType: "Lead",
            resourceId: lead.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["tenantId"] = request.TenantId.ToString(),
                ["name"] = lead.Name,
                ["email"] = lead.Email,
                ["phone"] = lead.Phone,
                ["source"] = lead.Source
            },
            cancellationToken: cancellationToken);

        return OperationResult<Guid>.Success(lead.Id);
    }
}

