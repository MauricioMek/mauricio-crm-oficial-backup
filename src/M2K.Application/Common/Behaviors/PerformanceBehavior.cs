using System.Diagnostics;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace M2K.Application.Common.Behaviors;

public sealed class PerformanceBehavior<TRequest, TResponse>(
    ILogger<PerformanceBehavior<TRequest, TResponse>> logger,
    ICurrentUser currentUser,
    ITenantContext tenantContext)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const int ThresholdMilliseconds = 500;

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var response = await next();
        stopwatch.Stop();

        if (stopwatch.ElapsedMilliseconds > ThresholdMilliseconds)
        {
            var requestName = typeof(TRequest).Name;
            var userId = currentUser.UserId ?? "Anonymous";
            var tenantId = tenantContext.TenantId?.ToString() ?? "None";

            logger.LogWarning(
                "Long Running Request: {RequestName} ({ElapsedMilliseconds} ms) [Tenant: {TenantId}, User: {UserId}]",
                requestName, stopwatch.ElapsedMilliseconds, tenantId, userId);
        }

        return response;
    }
}
