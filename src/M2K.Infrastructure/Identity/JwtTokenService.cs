using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Foundation.Core.Abstractions;
using Foundation.Core.Utilities;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using M2K.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace M2K.Infrastructure.Identity;

public sealed class JwtTokenService(
    IOptions<JwtOptions> options,
    IClock clock) : IJwtTokenService
{
    private const string DefaultDevKey = "m2k_super_secret_signing_key_for_development_purposes_only_12345!";
    private readonly JwtOptions _options = options.Value;

    public string GenerateToken(Account account, Tenant? tenant, out DateTime expiresAtUtc)
    {
        var secretKey = string.IsNullOrWhiteSpace(_options.SecretKey) ? DefaultDevKey : _options.SecretKey;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var now = clock.UtcNow;
        var expiryMinutes = _options.ExpiryMinutes > 0 ? _options.ExpiryMinutes : 720;
        expiresAtUtc = now.AddMinutes(expiryMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, account.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, account.Email),
            new(JwtRegisteredClaimNames.Name, account.DisplayName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (account.IsPlatformAdmin)
        {
            claims.Add(new Claim("platform_admin", "true"));
        }

        if (tenant is not null)
        {
            claims.Add(new Claim("tenant_id", tenant.Id.ToString()));
            claims.Add(new Claim("tenant_slug", tenant.Slug));
        }

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = expiresAtUtc,
            Issuer = string.IsNullOrWhiteSpace(_options.Issuer) ? "M2K.Api" : _options.Issuer,
            Audience = string.IsNullOrWhiteSpace(_options.Audience) ? "M2K.Client" : _options.Audience,
            SigningCredentials = credentials
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    public string ComputeTokenHash(string token)
    {
        return SecureCodeGenerator.ComputeSha256(token);
    }
}
