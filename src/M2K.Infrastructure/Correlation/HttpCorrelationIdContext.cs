using M2K.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace M2K.Infrastructure.Correlation;

/// <summary>
/// Retrieves the correlation ID from the current HTTP request or generates a fallback if outside HTTP.
/// </summary>
public sealed class HttpCorrelationIdContext(IHttpContextAccessor httpContextAccessor) : ICorrelationIdContext
{
    public string CorrelationId
    {
        get
        {
            var ctx = httpContextAccessor.HttpContext;
            if (ctx?.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var val) == true && val is string str && !string.IsNullOrWhiteSpace(str))
            {
                return str;
            }

            if (ctx?.Request.Headers.TryGetValue(CorrelationIdMiddleware.HeaderKey, out var headerVal) == true && !string.IsNullOrWhiteSpace(headerVal))
            {
                return headerVal!;
            }

            return Guid.NewGuid().ToString("D");
        }
    }
}
