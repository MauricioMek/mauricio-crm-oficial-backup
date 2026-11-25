using System.Diagnostics;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging;

namespace M2K.Application.Common.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger,
    ICurrentUser currentUser,
    ITenantContext tenantContext)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var userId = currentUser.UserId ?? "Anonymous";
        var tenantId = tenantContext.TenantId?.ToString() ?? "None";

        logger.LogInformation(
            "Executing request {RequestName} [Tenant: {TenantId}, User: {UserId}]",
            requestName, tenantId, userId);

        var stopwatch = Stopwatch.StartNew();
        try
        {
            var response = await next();
            stopwatch.Stop();

            logger.LogInformation(
                "Handled request {RequestName} in {ElapsedMs}ms",
                requestName, stopwatch.ElapsedMilliseconds);

            return response;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            logger.LogError(
                ex,
                "Request {RequestName} failed after {ElapsedMs}ms [Tenant: {TenantId}, User: {UserId}]",
                requestName, stopwatch.ElapsedMilliseconds, tenantId, userId);
            throw;
        }
    }
}
