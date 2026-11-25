using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Customers;

/// <summary>
/// Customers of the current tenant, one per WhatsApp number. Filter: todos | recorrentes | novos | whatsapp.
/// The tenant comes from the global query filter, so another company's leads can never be grouped in.
/// </summary>
public record GetCustomersQuery(string? Search = null, string? Filter = null, int Limit = 300)
    : IRequest<OperationResult<CustomersOverviewDto>>;

public class GetCustomersQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetCustomersQuery, OperationResult<CustomersOverviewDto>>
{
    public async Task<OperationResult<CustomersOverviewDto>> Handle(GetCustomersQuery request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var leads = await db.Leads.AsNoTracking()
            .Select(l => new { l.Id, l.Name, l.Phone, l.Source, l.CreatedAtUtc, l.UpdatedAtUtc })
            .ToListAsync(cancellationToken);
        var opportunities = await db.Opportunities.AsNoTracking()
            .Where(o => o.LeadId != null && o.Status != OpportunityStatus.Lost)
            .Select(o => new { LeadId = o.LeadId!.Value, o.Amount, o.CreatedAtUtc })
            .ToListAsync(cancellationToken);
        var beltOrders = await db.CustomerOrders.AsNoTracking()
            .Where(o => o.LeadId != null && o.Status != OrderStatus.Cancelled)
            .Select(o => new { LeadId = o.LeadId!.Value, o.Total, o.CreatedAtUtc })
            .ToListAsync(cancellationToken);
        var lastMessage = await db.CommunicationMessages.AsNoTracking()
            .Where(m => m.LeadId != null)
            .GroupBy(m => m.LeadId!.Value)
            .Select(g => new { LeadId = g.Key, At = g.Max(m => m.CreatedAtUtc) })
            .ToDictionaryAsync(x => x.LeadId, x => x.At, cancellationToken);
        var linkedKeys = (await db.CustomerPersonalLinks.AsNoTracking()
                .Where(l => l.ExpiresAtUtc > now.UtcDateTime)
                .Select(l => l.PhoneKey)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var oppsByLead = opportunities.Select(o => new { o.LeadId, Amount = o.Amount, o.CreatedAtUtc })
            .Concat(beltOrders.Select(o => new { o.LeadId, Amount = o.Total, o.CreatedAtUtc }))
            .ToLookup(o => o.LeadId);
        var customers = new List<CustomerListItemDto>();
        var firstSeen = new Dictionary<Guid, DateTimeOffset>();

        foreach (var group in leads.GroupBy(l => CustomerKeys.KeyFor(l.Id, l.Phone)))
        {
            var ordered = group.OrderByDescending(l => l.UpdatedAtUtc ?? l.CreatedAtUtc).ToList();
            var reference = ordered[0];
            var earliest = group.OrderBy(l => l.CreatedAtUtc).First();
            var name = ordered.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l.Name) && !string.Equals(l.Name, "Cliente", StringComparison.OrdinalIgnoreCase))?.Name
                       ?? reference.Name;
            var bestPhone = CustomerKeys.BestPhone(ordered.Select(l => l.Phone));
            var orders = group.SelectMany(l => oppsByLead[l.Id]).ToList();
            var last = group.Select(l => l.UpdatedAtUtc ?? l.CreatedAtUtc)
                .Concat(orders.Select(o => o.CreatedAtUtc))
                .Concat(group.Where(l => lastMessage.ContainsKey(l.Id)).Select(l => lastMessage[l.Id]))
                .Max();

            var item = new CustomerListItemDto(
                reference.Id,
                name,
                CustomerKeys.Display(bestPhone),
                CustomerKeys.WhatsappNumber(bestPhone),
                CustomerKeys.Channel(earliest.Source),
                orders.Count,
                orders.Sum(o => o.Amount),
                last,
                CustomerKeys.Badge(orders.Count),
                linkedKeys.Contains(group.Key));
            customers.Add(item);
            firstSeen[item.Id] = earliest.CreatedAtUtc;
        }

        var summary = new CustomersSummaryDto(
            customers.Count,
            customers.Count(c => firstSeen[c.Id] >= now.AddDays(-CustomerKeys.NewWindowDays)),
            customers.Count(c => c.TotalOrders >= CustomerKeys.RecurringFromOrders),
            customers.Sum(c => c.TotalSpent));

        IEnumerable<CustomerListItemDto> view = customers;
        view = (request.Filter ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "recorrentes" => view.Where(c => c.StatusBadge == "recorrente"),
            "novos" => view.Where(c => c.StatusBadge == "novo"),
            "whatsapp" => view.Where(c => c.SourceChannel == "whatsapp"),
            _ => view
        };

        var term = request.Search?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            var digits = new string(term.Where(char.IsDigit).ToArray());
            view = view.Where(c =>
                c.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                || (digits.Length >= 3 && c.WhatsappPhone is not null && c.WhatsappPhone.Contains(digits)));
        }

        var limit = Math.Clamp(request.Limit, 1, 500);
        var items = view.OrderByDescending(c => c.LastInteractionAt).Take(limit).ToList();
        return OperationResult<CustomersOverviewDto>.Success(new CustomersOverviewDto(summary, items));
    }
}
