using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Cash;

public record GetDailyCashQuery(DateOnly? Date = null) : IRequest<OperationResult<DailyCashReportDto>>;

public class GetDailyCashQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDailyCashQuery, OperationResult<DailyCashReportDto>>
{
    public async Task<OperationResult<DailyCashReportDto>> Handle(GetDailyCashQuery request, CancellationToken cancellationToken)
    {
        var (startUtc, endUtc, dateString) = CashMappingExtensions.GetDayUtcRange(request.Date);

        var orders = await db.CustomerOrders.AsNoTracking()
            .Where(o => o.CreatedAtUtc >= startUtc && o.CreatedAtUtc < endUtc)
            .Where(o => o.Status != OrderStatus.Cancelled)
            .OrderBy(o => o.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var report = CashMappingExtensions.BuildReport(dateString, orders);
        return OperationResult<DailyCashReportDto>.Success(report);
    }
}
