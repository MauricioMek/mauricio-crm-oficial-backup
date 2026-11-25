using System.Text.RegularExpressions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Catalog.PersonalLinks;
using M2K.Application.Features.Webhooks.WhatsApp;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Attendance;

public record PersonalLinkConsentResult(string Code, string ShortPath);

public record GrantPersonalLinkConsentCommand(string Slug, Guid OrderId, bool Consent)
    : IRequest<OperationResult<PersonalLinkConsentResult>>;

public class GrantPersonalLinkConsentCommandHandler(IApplicationDbContext db)
    : IRequestHandler<GrantPersonalLinkConsentCommand, OperationResult<PersonalLinkConsentResult>>
{
    public const string Source = "catalog_post_checkout";

    public async Task<OperationResult<PersonalLinkConsentResult>> Handle(GrantPersonalLinkConsentCommand request, CancellationToken cancellationToken)
    {
        if (!request.Consent)
            return OperationResult<PersonalLinkConsentResult>.Failure(OperationError.Validation("O link pessoal só é criado com consentimento explícito."));

        var slug = request.Slug.Trim().ToLowerInvariant();
        var tenant = await db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Slug == slug && t.IsActive, cancellationToken);
        if (tenant is null)
            return OperationResult<PersonalLinkConsentResult>.Failure(OperationError.NotFound("Catálogo não encontrado."));

        // Catalog orders live on the operational belt now; older ones were sales opportunities.
        var order = await db.CustomerOrders.IgnoreQueryFilters().AsNoTracking()
                .Where(o => o.Id == request.OrderId && o.TenantId == tenant.Id)
                .Select(o => new { o.LeadId })
                .FirstOrDefaultAsync(cancellationToken)
            ?? await db.Opportunities.IgnoreQueryFilters().AsNoTracking()
                .Where(o => o.Id == request.OrderId && o.TenantId == tenant.Id)
                .Select(o => new { o.LeadId })
                .FirstOrDefaultAsync(cancellationToken);
        if (order is null)
            return OperationResult<PersonalLinkConsentResult>.Failure(OperationError.NotFound("Pedido não encontrado."));

        var lead = await db.Leads.IgnoreQueryFilters().AsNoTracking()
            .Where(l => l.Id == order.LeadId && l.TenantId == tenant.Id)
            .Select(l => new { l.Name, l.Phone, l.Notes })
            .FirstOrDefaultAsync(cancellationToken);
        if (lead?.Phone is null || WhatsAppPhone.Normalize(lead.Phone) is null)
            return OperationResult<PersonalLinkConsentResult>.Failure(OperationError.Validation("O pedido não tem um telefone válido para o link pessoal."));

        var issued = await new IssuePersonalDeliveryLinkCommandHandler(db).Handle(
            new IssuePersonalDeliveryLinkCommand(tenant.Id, lead.Phone, lead.Name), cancellationToken);
        if (issued.IsFailure)
            return OperationResult<PersonalLinkConsentResult>.Failure(issued.Error!);

        var link = await db.CustomerPersonalLinks.IgnoreQueryFilters()
            .FirstAsync(l => l.TenantId == tenant.Id && l.Code == issued.Value!.Code, cancellationToken);
        link.RecordConsent(DateTime.UtcNow, Source);
        var address = DeliveryNoteParser.Parse(lead.Notes);
        link.RememberAddress(address.Zip, address.Street, address.Number, address.District, address.City, address.Complement);
        await db.SaveChangesAsync(cancellationToken);

        return OperationResult<PersonalLinkConsentResult>.Success(
            new PersonalLinkConsentResult(link.Code, issued.Value!.ShortPath));
    }
}

internal static partial class DeliveryNoteParser
{
    public static (string? Zip, string? Street, string? Number, string? District, string? City, string? Complement) Parse(string? notes)
    {
        if (string.IsNullOrWhiteSpace(notes)) return default;
        var match = Pattern().Match(notes);
        if (!match.Success) return default;
        return (
            match.Groups["zip"].Value.Replace("-", ""),
            match.Groups["street"].Value.Trim(),
            match.Groups["number"].Value.Trim(),
            match.Groups["district"].Value.Trim(),
            match.Groups["city"].Value.Trim(),
            null);
    }

    [GeneratedRegex(@"Entrega:\s*(?<street>[^,]+),\s*(?<number>[^-]+)-\s*(?<district>[^,]+),\s*(?<city>[^-]+)-\s*CEP\s*(?<zip>\d{5}-?\d{3})", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}
