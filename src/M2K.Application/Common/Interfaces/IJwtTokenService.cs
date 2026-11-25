using M2K.Domain.Entities;

namespace M2K.Application.Common.Interfaces;

public interface IJwtTokenService
{
    string GenerateToken(Account account, Tenant? tenant, out DateTime expiresAtUtc);
    string ComputeTokenHash(string token);
}
