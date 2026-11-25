using System.Security.Cryptography;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Webhooks.WhatsApp;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Catalog.PersonalLinks;

public static class PersonalDeliveryCodes
{
    public const int LifetimeDays = 30;
    private const string Base62 = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
    public const int CodeLength = 10;

    /// <summary>Opaque Base62 code. GetInt32 draws without modulo bias; the code carries no meaning, it is only a lookup key.</summary>
    public static string Create()
    {
        var chars = new char[CodeLength];
        for (var i = 0; i < chars.Length; i++) chars[i] = Base62[RandomNumberGenerator.GetInt32(Base62.Length)];
        return new string(chars);
    }

    /// <summary>
    /// The code is used only as a parameterized lookup value, but anything that is not 6 to 12 letters/digits
    /// (dots, slashes, encoded traversal, SQL-looking text) is rejected before it reaches the database.
    /// </summary>
    public static bool IsWellFormed(string? code) =>
        code is { Length: >= 6 and <= 12 } && code.All(char.IsAsciiLetterOrDigit);

    /// <summary>Exact match first; legacy 8-character codes were uppercase-only, so they are also found when typed in lowercase.</summary>
    public static async Task<CustomerPersonalLink?> FindAsync(IQueryable<CustomerPersonalLink> links, string? code, CancellationToken cancellationToken)
    {
        if (!IsWellFormed(code)) return null;
        var found = await links.FirstOrDefaultAsync(x => x.Code == code, cancellationToken);
        if (found is null && code!.Length == 8)
        {
            var legacy = code.ToUpperInvariant();
            found = await links.FirstOrDefaultAsync(x => x.Code == legacy, cancellationToken);
        }
        return found;
    }

    /// <summary>Clean customer path: no extension and no query string.</summary>
    public static string CatalogUrl(string slug, string code) => ShortPath(slug, code);

    public static string ShortPath(string slug, string code) => "/c/" + Uri.EscapeDataString(slug) + "/" + code;

    public static string MaskPhone(string phone) =>
        phone.Length < 4 ? "****" : new string('*', phone.Length - 4) + phone[^4..];
}

public record PersonalDeliveryLinkDto(string Code, string CatalogUrl, string ShortPath, DateTime ExpiresAtUtc);

public record PersonalDeliveryAddressDto(string? ZipCode, string? Street, string? Number, string? District, string? City, string? Complement);

public record ResolvedPersonalDeliveryLinkDto(
    string DisplayName,
    string PhoneMasked,
    string CatalogUrl,
    PersonalDeliveryAddressDto LastAddress,
    string Phone);

public record IssuePersonalDeliveryLinkCommand(Guid TenantId, string Phone, string? DisplayName = null)
    : IRequest<OperationResult<PersonalDeliveryLinkDto>>;

public class IssuePersonalDeliveryLinkCommandHandler(IApplicationDbContext db)
    : IRequestHandler<IssuePersonalDeliveryLinkCommand, OperationResult<PersonalDeliveryLinkDto>>
{
    public async Task<OperationResult<PersonalDeliveryLinkDto>> Handle(IssuePersonalDeliveryLinkCommand request, CancellationToken cancellationToken)
    {
        var phone = WhatsAppPhone.Normalize(request.Phone);
        var key = WhatsAppPhone.MatchKey(request.Phone);
        if (phone is null || key is null || request.TenantId == Guid.Empty)
            return OperationResult<PersonalDeliveryLinkDto>.Failure(OperationError.Validation("Telefone do cliente inválido."));

        var slug = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.Id == request.TenantId && t.IsActive)
            .Select(t => t.Slug)
            .FirstOrDefaultAsync(cancellationToken);
        if (slug is null)
            return OperationResult<PersonalDeliveryLinkDto>.Failure(OperationError.NotFound("Empresa não encontrada."));

        var expires = DateTime.UtcNow.AddDays(PersonalDeliveryCodes.LifetimeDays);
        var displayName = request.DisplayName;
        if (string.IsNullOrWhiteSpace(displayName))
        {
            var leads = await db.Leads.IgnoreQueryFilters().AsNoTracking()
                .Where(l => l.TenantId == request.TenantId && l.Phone != null)
                .Select(l => new { l.Phone, l.Name, l.CreatedAtUtc })
                .ToListAsync(cancellationToken);
            displayName = leads
                .Where(l => WhatsAppPhone.MatchKey(l.Phone) == key)
                .OrderBy(l => l.CreatedAtUtc)
                .Select(l => l.Name)
                .FirstOrDefault();
        }
        var row = await db.CustomerPersonalLinks.IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.TenantId == request.TenantId && x.PhoneKey == key, cancellationToken);
        if (row is null)
        {
            row = new CustomerPersonalLink(request.TenantId, key, phone, await UniqueCodeAsync(cancellationToken), displayName, expires);
            db.CustomerPersonalLinks.Add(row);
        }
        else
        {
            row.Renew(displayName, expires);
        }

        await db.SaveChangesAsync(cancellationToken);
        return OperationResult<PersonalDeliveryLinkDto>.Success(new PersonalDeliveryLinkDto(
            row.Code,
            PersonalDeliveryCodes.CatalogUrl(slug, row.Code),
            PersonalDeliveryCodes.ShortPath(slug, row.Code),
            row.ExpiresAtUtc));
    }

    private async Task<string> UniqueCodeAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var code = PersonalDeliveryCodes.Create();
            var taken = await db.CustomerPersonalLinks.IgnoreQueryFilters().AnyAsync(x => x.Code == code, cancellationToken);
            if (!taken) return code;
        }
        throw new InvalidOperationException("Não foi possível gerar um código pessoal livre.");
    }
}

public record ResolvePersonalDeliveryLinkQuery(string Code, string? Slug = null) : IRequest<OperationResult<ResolvedPersonalDeliveryLinkDto>>;

public class ResolvePersonalDeliveryLinkQueryHandler(IApplicationDbContext db)
    : IRequestHandler<ResolvePersonalDeliveryLinkQuery, OperationResult<ResolvedPersonalDeliveryLinkDto>>
{
    public async Task<OperationResult<ResolvedPersonalDeliveryLinkDto>> Handle(ResolvePersonalDeliveryLinkQuery request, CancellationToken cancellationToken)
    {
        var row = await PersonalDeliveryCodes.FindAsync(db.CustomerPersonalLinks.IgnoreQueryFilters().AsNoTracking(), (request.Code ?? string.Empty).Trim(), cancellationToken);
        if (row is null || row.ExpiresAtUtc <= DateTime.UtcNow)
            return OperationResult<ResolvedPersonalDeliveryLinkDto>.Failure(OperationError.NotFound("Link não encontrado."));

        var slug = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.Id == row.TenantId && t.IsActive)
            .Select(t => t.Slug)
            .FirstOrDefaultAsync(cancellationToken);
        // /c/{slug}/{code}: a code of another company never unlocks this company's catalog.
        if (slug is null || (!string.IsNullOrWhiteSpace(request.Slug) && !string.Equals(request.Slug.Trim(), slug, StringComparison.OrdinalIgnoreCase)))
            return OperationResult<ResolvedPersonalDeliveryLinkDto>.Failure(OperationError.NotFound("Link não encontrado."));

        return OperationResult<ResolvedPersonalDeliveryLinkDto>.Success(new ResolvedPersonalDeliveryLinkDto(
            string.IsNullOrWhiteSpace(row.DisplayName) ? "Cliente" : row.DisplayName,
            PersonalDeliveryCodes.MaskPhone(row.Phone),
            PersonalDeliveryCodes.CatalogUrl(slug, row.Code),
            new PersonalDeliveryAddressDto(row.LastZipCode, row.LastStreet, row.LastNumber, row.LastDistrict, row.LastCity, row.LastComplement),
            row.Phone));
    }
}
