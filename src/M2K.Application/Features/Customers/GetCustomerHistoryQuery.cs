using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Customers;

/// <summary>Side sheet of one customer: data, saved address, preference notes and every order/appointment of the same WhatsApp number.</summary>
public record GetCustomerHistoryQuery(Guid LeadId) : IRequest<OperationResult<CustomerHistoryDto>>;

public class GetCustomerHistoryQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetCustomerHistoryQuery, OperationResult<CustomerHistoryDto>>
{
    private const int MaxOrders = 30;

    public async Task<OperationResult<CustomerHistoryDto>> Handle(GetCustomerHistoryQuery request, CancellationToken cancellationToken)
    {
        // The tenant filter makes a lead of another company simply "not found".
        var reference = await db.Leads.AsNoTracking().FirstOrDefaultAsync(l => l.Id == request.LeadId, cancellationToken);
        if (reference is null)
        {
            return OperationResult<CustomerHistoryDto>.Failure(OperationError.NotFound("Cliente não encontrado."));
        }

        var key = CustomerKeys.KeyFor(reference.Id, reference.Phone);
        var all = await db.Leads.AsNoTracking().ToListAsync(cancellationToken);
        var group = all.Where(l => CustomerKeys.KeyFor(l.Id, l.Phone) == key).ToList();
        var ids = group.Select(l => l.Id).ToList();
        var latest = group.OrderByDescending(l => l.UpdatedAtUtc ?? l.CreatedAtUtc).First();
        var earliest = group.OrderBy(l => l.CreatedAtUtc).First();
        var name = group.OrderByDescending(l => l.UpdatedAtUtc ?? l.CreatedAtUtc)
            .FirstOrDefault(l => !string.IsNullOrWhiteSpace(l.Name) && !string.Equals(l.Name, "Cliente", StringComparison.OrdinalIgnoreCase))?.Name ?? latest.Name;
        var bestPhone = CustomerKeys.BestPhone(group.OrderByDescending(l => l.UpdatedAtUtc ?? l.CreatedAtUtc).Select(l => l.Phone));
        var email = group.OrderByDescending(l => l.UpdatedAtUtc ?? l.CreatedAtUtc).Select(l => l.Email).FirstOrDefault(e => !string.IsNullOrWhiteSpace(e));

        var opportunities = await db.Opportunities.AsNoTracking()
            .Where(o => o.LeadId != null && ids.Contains(o.LeadId.Value))
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var beltOrders = await db.CustomerOrders.AsNoTracking()
            .Where(o => o.LeadId != null && ids.Contains(o.LeadId.Value))
            .ToListAsync(cancellationToken);
        var events = await db.CalendarEvents.AsNoTracking()
            .Where(e => e.LeadId != null && ids.Contains(e.LeadId.Value))
            .ToListAsync(cancellationToken);

        var notesByLead = group.ToDictionary(l => l.Id, l => l.Notes);
        var timeline = new List<CustomerOrderDto>();
        foreach (var opportunity in opportunities)
        {
            var notes = opportunity.LeadId is { } leadId && notesByLead.TryGetValue(leadId, out var n) ? n : null;
            var appointment = events.FirstOrDefault(e => e.OpportunityId == opportunity.Id);
            timeline.Add(new CustomerOrderDto(
                opportunity.Id,
                "order",
                opportunity.CreatedAtUtc,
                opportunity.Name,
                opportunity.Amount,
                opportunity.Currency,
                StatusName(opportunity.Status),
                ItemLines(notes),
                PaymentLine(notes),
                appointment?.StartAt));
        }

        foreach (var order in beltOrders)
        {
            timeline.Add(new CustomerOrderDto(
                order.Id,
                order.Kind == "service" ? "appointment" : "order",
                order.CreatedAtUtc,
                order.ItemCount == 1 ? order.ItemsText.Split('\n')[0] : $"Pedido com {order.ItemCount} itens",
                order.Total,
                order.Currency,
                order.Status switch
                {
                    OrderStatus.Completed => "won",
                    OrderStatus.Cancelled => "lost",
                    _ => "open"
                },
                order.ItemsText.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                order.PaymentLabel,
                order.ScheduledAt));
        }

        // Appointments booked without an order still belong to the customer's history.
        var linkedEvents = opportunities.Select(o => o.Id).ToHashSet();
        foreach (var calendarEvent in events.Where(e => (e.OpportunityId is null || !linkedEvents.Contains(e.OpportunityId.Value))
                                                       && !beltOrders.Any(o => o.ScheduledAt == e.StartAt)))
        {
            timeline.Add(new CustomerOrderDto(
                calendarEvent.Id,
                "appointment",
                calendarEvent.StartAt,
                calendarEvent.Title,
                0m,
                "BRL",
                calendarEvent.IsCancelled ? "lost" : "open",
                [],
                null,
                calendarEvent.StartAt));
        }

        var counted = opportunities.Where(o => o.Status != OpportunityStatus.Lost).Select(o => o.Amount)
            .Concat(beltOrders.Where(o => o.Status != OrderStatus.Cancelled).Select(o => o.Total))
            .ToList();
        var link = await db.CustomerPersonalLinks.AsNoTracking()
            .FirstOrDefaultAsync(l => l.PhoneKey == key, cancellationToken);
        var hasAddress = link is not null && new[] { link.LastZipCode, link.LastStreet, link.LastCity }.Any(v => !string.IsNullOrWhiteSpace(v));
        var profile = await db.CustomerProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.CustomerKey == key, cancellationToken);

        return OperationResult<CustomerHistoryDto>.Success(new CustomerHistoryDto(
            reference.Id,
            name,
            email,
            CustomerKeys.Display(bestPhone),
            CustomerKeys.WhatsappNumber(bestPhone),
            CustomerKeys.Channel(earliest.Source),
            link is not null && link.ExpiresAtUtc > DateTime.UtcNow,
            hasAddress ? new CustomerAddressDto(link!.LastZipCode, link.LastStreet, link.LastNumber, link.LastDistrict, link.LastCity, link.LastComplement) : null,
            profile?.PreferenceNotes,
            counted.Count,
            counted.Sum(),
            CustomerKeys.Badge(counted.Count),
            earliest.CreatedAtUtc,
            timeline.OrderByDescending(t => t.At).Take(MaxOrders).ToList()));
    }

    private static string StatusName(OpportunityStatus status) => status switch
    {
        OpportunityStatus.Won => "won",
        OpportunityStatus.Lost => "lost",
        _ => "open"
    };

    // The catalog writes "- Item x2 = 100,00 BRL (observação)" lines in the lead notes.
    private static IReadOnlyList<string> ItemLines(string? notes) =>
        (notes ?? string.Empty).Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.StartsWith("- ", StringComparison.Ordinal))
            .Select(line => line[2..].Trim())
            .Take(20)
            .ToList();

    private static string? PaymentLine(string? notes) =>
        (notes ?? string.Empty).Split('\n')
            .Select(line => line.Trim())
            .FirstOrDefault(line => line.StartsWith("Pagamento:", StringComparison.OrdinalIgnoreCase))?["Pagamento:".Length..].Trim();
}
