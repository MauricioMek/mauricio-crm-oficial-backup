using System.Security.Claims;
using M2K.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace M2K.Infrastructure.Identity;

/// <summary>
/// Reads the authenticated user from the current HTTP context.
/// </summary>
public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public string? UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier);

    public string? UserName => User?.FindFirstValue(ClaimTypes.Name) ?? User?.Identity?.Name;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;
}
