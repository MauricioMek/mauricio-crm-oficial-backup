using System.Security.Cryptography;

namespace Foundation.Access.Accounts
{
    public enum AccountStatus
    {
        Pending = 0,
        Active = 1,
        Suspended = 2,
        Disabled = 3
    }

    public enum PlatformAccessRole
    {
        None = 0,
        Support = 1,
        PlatformAdmin = 2
    }
}

namespace Foundation.Access.Tenancy
{
    public enum TenantAccessRole
    {
        Member = 0,
        Billing = 1,
        Admin = 2,
        Owner = 3
    }
}

namespace Foundation.Access.Options
{
    public sealed class AccessModuleOptions
    {
        public int PasswordMinLength { get; set; } = 8;
        public bool RequireUppercaseInPassword { get; set; } = false;
        public bool RequireLowercaseInPassword { get; set; } = false;
        public bool RequireDigitInPassword { get; set; } = false;
        public int PasswordHashIterations { get; set; } = 100_000;
    }
}

namespace Foundation.Access.Security
{
    public sealed class PasswordCredential
    {
        public required string HashBase64 { get; set; }
        public required string SaltBase64 { get; set; }
        public int Iterations { get; set; } = 100_000;
        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    }

    public sealed record PasswordVerificationResult(bool IsSuccess, bool NeedsRehash = false);
}

namespace Foundation.Access.Abstractions
{
    using Foundation.Access.Security;

    public interface IPasswordHasher
    {
        PasswordCredential HashPassword(string rawPassword);
        PasswordVerificationResult Verify(string rawPassword, PasswordCredential credential);
    }
}

namespace Foundation.Access.Security
{
    using Foundation.Access.Abstractions;
    using Foundation.Access.Options;

    public sealed class Pbkdf2PasswordHasher(AccessModuleOptions? options = null) : IPasswordHasher
    {
        private readonly AccessModuleOptions _options = options ?? new AccessModuleOptions();

        public PasswordCredential HashPassword(string rawPassword)
        {
            if (string.IsNullOrEmpty(rawPassword))
                throw new ArgumentException("Password cannot be empty.", nameof(rawPassword));

            if (rawPassword.Length < _options.PasswordMinLength)
                throw new ArgumentException($"Password must be at least {_options.PasswordMinLength} characters.", nameof(rawPassword));

            if (_options.RequireUppercaseInPassword && !rawPassword.Any(char.IsUpper))
                throw new ArgumentException("Password must contain an uppercase character.", nameof(rawPassword));

            if (_options.RequireLowercaseInPassword && !rawPassword.Any(char.IsLower))
                throw new ArgumentException("Password must contain a lowercase character.", nameof(rawPassword));

            if (_options.RequireDigitInPassword && !rawPassword.Any(char.IsDigit))
                throw new ArgumentException("Password must contain a digit.", nameof(rawPassword));

            var iterations = _options.PasswordHashIterations > 0 ? _options.PasswordHashIterations : 100_000;
            var salt = RandomNumberGenerator.GetBytes(16);
            var hash = Rfc2898DeriveBytes.Pbkdf2(rawPassword, salt, iterations, HashAlgorithmName.SHA256, 32);

            return new PasswordCredential
            {
                HashBase64 = Convert.ToBase64String(hash),
                SaltBase64 = Convert.ToBase64String(salt),
                Iterations = iterations,
                UpdatedAtUtc = DateTime.UtcNow
            };
        }

        public PasswordVerificationResult Verify(string rawPassword, PasswordCredential credential)
        {
            if (string.IsNullOrEmpty(rawPassword) || credential is null)
                return new PasswordVerificationResult(false);

            try
            {
                var salt = Convert.FromBase64String(credential.SaltBase64);
                var expectedHash = Convert.FromBase64String(credential.HashBase64);
                var iterations = credential.Iterations > 0 ? credential.Iterations : 100_000;
                var actualHash = Rfc2898DeriveBytes.Pbkdf2(rawPassword, salt, iterations, HashAlgorithmName.SHA256, expectedHash.Length);
                var matches = CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
                if (!matches)
                    return new PasswordVerificationResult(false);

                var targetIterations = _options.PasswordHashIterations > 0 ? _options.PasswordHashIterations : 100_000;
                return new PasswordVerificationResult(true, iterations < targetIterations);
            }
            catch
            {
                return new PasswordVerificationResult(false);
            }
        }
    }
}

namespace Foundation.Access.Authorization
{
    public sealed class PermissionSet
    {
        private readonly HashSet<string> _grants;
        private readonly HashSet<string> _denials;

        public IReadOnlyCollection<string> Grants => _grants;
        public IReadOnlyCollection<string> Denials => _denials;

        public PermissionSet(IEnumerable<string>? grants = null, IEnumerable<string>? denials = null)
        {
            _grants = new HashSet<string>(
                (grants ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()),
                StringComparer.OrdinalIgnoreCase);
            _denials = new HashSet<string>(
                (denials ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()),
                StringComparer.OrdinalIgnoreCase);
        }

        public bool Allows(string permission)
        {
            if (string.IsNullOrWhiteSpace(permission))
                return false;

            var target = permission.Trim();

            if (MatchesAny(_denials, target))
                return false;

            return MatchesAny(_grants, target);
        }

        private static bool MatchesAny(HashSet<string> rules, string permission)
        {
            if (rules.Contains("*") || rules.Contains(permission))
                return true;

            foreach (var rule in rules)
            {
                if (rule.EndsWith(".*", StringComparison.Ordinal))
                {
                    var prefix = rule[..^1]; // keep trailing dot
                    if (permission.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(permission, rule[..^2], StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
