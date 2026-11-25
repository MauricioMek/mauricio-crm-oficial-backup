using FluentValidation;
using Foundation.Core.Models;
using Foundation.Domain.Primitives;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Webhooks.WhatsApp;

/// <summary>An inbound WhatsApp message relayed by n8n (Evolution API) to a specific tenant.</summary>
public record ProcessWhatsAppInboundCommand(
    Guid TenantId,
    string Phone,
    string? CustomerName = null,
    string? MessageText = null,
    string? MessageId = null,
    DateTimeOffset? TimestampUtc = null,
    string? Intent = null,
    string? Summary = null,
    string? Instance = null,
    string? ReplyText = null) : IRequest<OperationResult<ProcessWhatsAppInboundResult>>;

public static class WhatsAppInstanceNames
{
    public static string? SlugFrom(string? instance)
    {
        if (string.IsNullOrWhiteSpace(instance)) return null;
        var name = instance.Trim();
        const string prefix = "m2k-";
        if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || name.Length == prefix.Length) return null;
        return name[prefix.Length..].ToLowerInvariant();
    }
}

public record ProcessWhatsAppInboundResult(
    Guid? LeadId,
    Guid? OpportunityId,
    bool IsNewLead,
    bool IsDuplicateMessage,
    bool IsIgnored = false);

public static class WhatsAppPhone
{
    /// <summary>National number (DDD + 8/9 digits) without the 55 country code, or null when invalid.</summary>
    public static string? Normalize(string? raw)
    {
        var digits = new string((raw ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.Length is 12 or 13 && digits.StartsWith("55")) digits = digits[2..];
        return digits.Length is 10 or 11 ? digits : null;
    }

    /// <summary>DDD + last 8 digits: tolerant to the Brazilian optional ninth digit and to formatting.</summary>
    public static string? MatchKey(string? raw)
    {
        var national = Normalize(raw);
        return national is null ? null : national[..2] + national[^8..];
    }
}

public class ProcessWhatsAppInboundCommandValidator : AbstractValidator<ProcessWhatsAppInboundCommand>
{
    public ProcessWhatsAppInboundCommandValidator()
    {
        RuleFor(x => x).Must(x => x.TenantId != Guid.Empty || WhatsAppInstanceNames.SlugFrom(x.Instance) is not null)
            .WithMessage("Informe o tenant ou a instância WhatsApp (m2k-{slug}).");
        RuleFor(x => x.Phone).Must(p => WhatsAppPhone.Normalize(p) is not null)
            .WithMessage("Telefone do WhatsApp inválido. Use DDD + número.");
        RuleFor(x => x.CustomerName).MaximumLength(200);
        RuleFor(x => x.MessageText).MaximumLength(4000);
        RuleFor(x => x.MessageId).MaximumLength(200);
        RuleFor(x => x.Intent).MaximumLength(200);
        RuleFor(x => x.Summary).MaximumLength(2000);
        RuleFor(x => x.ReplyText).MaximumLength(4000);
    }
}

public class ProcessWhatsAppInboundCommandHandler(IApplicationDbContext db)
    : IRequestHandler<ProcessWhatsAppInboundCommand, OperationResult<ProcessWhatsAppInboundResult>>
{
    public const string SourceName = "WhatsApp";

    public async Task<OperationResult<ProcessWhatsAppInboundResult>> Handle(
        ProcessWhatsAppInboundCommand request,
        CancellationToken cancellationToken)
    {
        var tenantId = await ResolveTenantIdAsync(request, cancellationToken);
        if (tenantId is null)
            return OperationResult<ProcessWhatsAppInboundResult>.Failure(OperationError.NotFound("Empresa não encontrada."));

        var phone = WhatsAppPhone.Normalize(request.Phone)!;
        var key = WhatsAppPhone.MatchKey(phone)!;

        // Numbers on the tenant's silent list are still recorded in the CRM history, but flagged so
        // no automation (AI reply) is triggered for them.
        var silence = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.Id == tenantId.Value)
            .Select(t => new { t.WhatsappIgnoredNumbers, t.WhatsappAiTestMode, t.WhatsappAiTestNumbers })
            .FirstOrDefaultAsync(cancellationToken);
        // Homologation mode: anyone outside the authorized test numbers is recorded but never answered.
        var isIgnored = WhatsAppIgnoredNumbers.Contains(silence?.WhatsappIgnoredNumbers, phone)
            || (silence?.WhatsappAiTestMode == true && !WhatsAppIgnoredNumbers.Contains(silence.WhatsappAiTestNumbers, phone));
        var body = string.IsNullOrWhiteSpace(request.MessageText) ? "[mensagem sem texto]" : request.MessageText.Trim();
        var marker = string.IsNullOrWhiteSpace(request.MessageId) ? null : $"whatsapp:{request.MessageId.Trim()}";
        var occurredAt = (request.TimestampUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        // The webhook is anonymous (no tenant in context), so every query filters by tenant explicitly.
        // n8n/Evolution may retry: the same MessageId is recorded only once.
        if (marker is not null)
        {
            var existing = await db.CommunicationMessages.IgnoreQueryFilters().AsNoTracking()
                .Where(m => m.TenantId == tenantId.Value && m.Subject == marker)
                .Select(m => new { m.LeadId, m.OpportunityId })
                .FirstOrDefaultAsync(cancellationToken);
            if (existing?.LeadId is { } existingLead)
            {
                return OperationResult<ProcessWhatsAppInboundResult>.Success(
                    new ProcessWhatsAppInboundResult(existingLead, existing.OpportunityId, false, true, isIgnored));
            }
        }

        // Stored phones are formatted by hand ("(11) 99999-8888"), so match on normalized digits.
        var leadCandidates = await db.Leads.IgnoreQueryFilters().AsNoTracking()
            .Where(l => l.TenantId == tenantId.Value && l.Phone != null)
            .Select(l => new { l.Id, l.Phone, l.CreatedAtUtc })
            .ToListAsync(cancellationToken);
        var leadId = leadCandidates
            .Where(l => WhatsAppPhone.MatchKey(l.Phone) == key)
            .OrderBy(l => l.CreatedAtUtc)
            .Select(l => (Guid?)l.Id)
            .FirstOrDefault();

        Guid? contactId = null;
        if (leadId is null)
        {
            var contactCandidates = await db.Contacts.IgnoreQueryFilters().AsNoTracking()
                .Where(c => c.TenantId == tenantId.Value && c.Phone != null)
                .Select(c => new { c.Id, c.Phone, c.CreatedAtUtc })
                .ToListAsync(cancellationToken);
            contactId = contactCandidates
                .Where(c => WhatsAppPhone.MatchKey(c.Phone) == key)
                .OrderBy(c => c.CreatedAtUtc)
                .Select(c => (Guid?)c.Id)
                .FirstOrDefault();
        }

        Guid? opportunityId = null;
        var isNew = false;

        if (leadId is { } knownLead)
        {
            opportunityId = await db.Opportunities.IgnoreQueryFilters().AsNoTracking()
                .Where(o => o.TenantId == tenantId.Value && o.LeadId == knownLead && o.Status == OpportunityStatus.Open)
                .OrderByDescending(o => o.CreatedAtUtc)
                .Select(o => (Guid?)o.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }
        else if (contactId is { } knownContact)
        {
            opportunityId = await db.Opportunities.IgnoreQueryFilters().AsNoTracking()
                .Where(o => o.TenantId == tenantId.Value && o.ContactId == knownContact && o.Status == OpportunityStatus.Open)
                .OrderByDescending(o => o.CreatedAtUtc)
                .Select(o => (Guid?)o.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (leadId is null && contactId is null)
        {
            // A first message is a customer, not a deal: the lead shows up in Clientes and the conversation in the hub.
            // The sales Kanban only receives opportunities somebody creates on purpose.
            var name = string.IsNullOrWhiteSpace(request.CustomerName) ? $"WhatsApp {phone}" : request.CustomerName.Trim();
            var lead = new Lead(name, null, phone, companyName: null, source: SourceName) { TenantId = tenantId.Value };
            lead.UpdateDetails(lead.Name, null, phone, null, "Primeiro contato pelo WhatsApp: " + body);
            db.Leads.Add(lead);
            leadId = lead.Id;
            isNew = true;
        }

        var message = new CommunicationMessage(
            CommunicationChannel.WhatsApp, MessageDirection.Inbound,
            phone, "whatsapp-business", body, marker, contactId, leadId, opportunityId)
        { TenantId = tenantId.Value };
        db.CommunicationMessages.Add(message);

        var details = new List<string> { body };
        if (!string.IsNullOrWhiteSpace(request.Summary)) details.Add($"Resumo da IA: {request.Summary.Trim()}");
        if (!string.IsNullOrWhiteSpace(request.Intent)) details.Add($"Intenção: {request.Intent.Trim()}");
        db.Activities.Add(new Activity(
            ActivityType.Note, "Mensagem recebida via WhatsApp", string.Join("\n", details), occurredAt,
            leadId: leadId, contactId: contactId, opportunityId: opportunityId)
        { TenantId = tenantId.Value });

        await db.SaveChangesAsync(cancellationToken);

        // The automatic reply n8n just sent is stored as an outbound message, so the per-number fuse can count it
        // and the next assistant-context carries both sides of the conversation. A second save keeps the order
        // inbound -> reply in the history.
        if (!string.IsNullOrWhiteSpace(request.ReplyText))
        {
            var reply = new CommunicationMessage(
                CommunicationChannel.WhatsApp, MessageDirection.Outbound,
                "whatsapp-business", phone, request.ReplyText.Trim(), null, contactId, leadId, opportunityId)
            { TenantId = tenantId.Value };
            reply.MarkSent();
            db.CommunicationMessages.Add(reply);
            await db.SaveChangesAsync(cancellationToken);
        }

        return OperationResult<ProcessWhatsAppInboundResult>.Success(
            new ProcessWhatsAppInboundResult(leadId, opportunityId, isNew, false, isIgnored));
    }

    private async Task<Guid?> ResolveTenantIdAsync(ProcessWhatsAppInboundCommand request, CancellationToken cancellationToken)
    {
        return await WhatsAppTenantResolver.ResolveAsync(db, request.TenantId, request.Instance, cancellationToken);
    }
}
