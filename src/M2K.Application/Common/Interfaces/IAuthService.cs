using Foundation.Core.Models;
using M2K.Domain.Enums;

namespace M2K.Application.Common.Interfaces;

public record LoginRequest(string Email, string Password, Guid? TenantId = null);

public record UserDto(Guid Id, string Email, string DisplayName, string PlatformRole)
{
    public string Name => DisplayName;
}

public record ActiveTenantDto(
    Guid Id,
    string Name,
    string Slug,
    string Role,
    TenantBrandingDto? Branding = null,
    PlanTier Plan = PlanTier.Basic,
    PlanModule EnabledModules = PlanModule.None,
    string? WhatsappNumber = null);

public record TenantMembershipSummaryDto(Guid TenantId, string Name, string Slug, string Role, bool IsPrimary);

public record LoginResponse(
    string Token,
    DateTime ExpiresAtUtc,
    UserDto User,
    ActiveTenantDto? ActiveTenant,
    List<TenantMembershipSummaryDto> AvailableTenants,
    List<string> Permissions)
{
    public UserDto Account => User;
    public ActiveTenantDto? Tenant => ActiveTenant;
    public List<string> Roles => ActiveTenant is not null ? [ActiveTenant.Role] : [];
}

public record CurrentUserResponse(
    UserDto User,
    ActiveTenantDto? ActiveTenant,
    List<TenantMembershipSummaryDto> AvailableTenants,
    bool IsPlatformAdmin);

public interface IAuthService
{
    Task<OperationResult<LoginResponse>> LoginAsync(
        LoginRequest request,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default);

    Task<OperationResult<CurrentUserResponse>> GetCurrentUserInfoAsync(
        CancellationToken cancellationToken = default);

    Task<OperationResult<bool>> LogoutAsync(
        string rawToken,
        CancellationToken cancellationToken = default);
}
