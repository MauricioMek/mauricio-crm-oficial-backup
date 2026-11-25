using System.Security.Cryptography;
using Foundation.Core.Utilities;
using M2K.Domain.Common;
using M2K.Domain.Enums;

namespace M2K.Domain.Entities;

public class IntegrationConnection : TenantAuditableEntity
{
    public string Name { get; private set; }
    public IntegrationProvider Provider { get; private set; }
    public string WebhookToken { get; private set; }
    public string? BaseUrl { get; private set; }
    public string? ApiKeyOrSecret { get; private set; }
    public string? ConfigJson { get; private set; }
    public IntegrationStatus Status { get; private set; }
    public DateTimeOffset? LastSyncAtUtc { get; private set; }
    public string? LastErrorMessage { get; private set; }

    #pragma warning disable CS8618
    private IntegrationConnection() { }
    #pragma warning restore CS8618

    public IntegrationConnection(
        string name,
        IntegrationProvider provider,
        string? baseUrl = null,
        string? apiKeyOrSecret = null,
        string? configJson = null) : base(Guid.NewGuid())
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name)).Trim();
        Provider = provider;
        WebhookToken = GenerateSecureToken();
        BaseUrl = baseUrl?.Trim();
        ApiKeyOrSecret = apiKeyOrSecret?.Trim();
        ConfigJson = configJson?.Trim();
        Status = IntegrationStatus.Active;
    }

    public void Update(string name, string? baseUrl, string? apiKeyOrSecret, string? configJson)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name)).Trim();
        BaseUrl = baseUrl?.Trim();
        if (!string.IsNullOrWhiteSpace(apiKeyOrSecret))
        {
            ApiKeyOrSecret = apiKeyOrSecret.Trim();
        }
        ConfigJson = configJson?.Trim();
    }

    public void Activate()
    {
        Status = IntegrationStatus.Active;
        LastErrorMessage = null;
    }

    public void Deactivate()
    {
        Status = IntegrationStatus.Inactive;
    }

    public void RecordSyncSuccess()
    {
        Status = IntegrationStatus.Active;
        LastSyncAtUtc = DateTimeOffset.UtcNow;
        LastErrorMessage = null;
    }

    public void RecordSyncFailure(string error)
    {
        Status = IntegrationStatus.Error;
        LastSyncAtUtc = DateTimeOffset.UtcNow;
        LastErrorMessage = Guard.AgainstNullOrWhiteSpace(error, nameof(error)).Trim();
    }

    public void RegenerateWebhookToken()
    {
        WebhookToken = GenerateSecureToken();
    }

    private static string GenerateSecureToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
