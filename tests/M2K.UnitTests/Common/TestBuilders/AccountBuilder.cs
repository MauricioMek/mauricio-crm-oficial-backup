using Foundation.Access.Accounts;
using Foundation.Access.Options;
using Foundation.Access.Security;
using M2K.Domain.Entities;
using Account = M2K.Domain.Entities.Account;

namespace M2K.UnitTests.Common.TestBuilders;

public class AccountBuilder
{
    private static readonly Pbkdf2PasswordHasher DefaultHasher = new(new AccessModuleOptions
    {
        PasswordMinLength = 8,
        PasswordHashIterations = 1000
    });

    private Guid _id = Guid.NewGuid();
    private string _email = "medico@clinica.com";
    private string _displayName = "Dr. Silva";
    private AccountStatus _status = AccountStatus.Active;
    private bool _isPlatformAdmin = false;
    private string _password = "Password123!";

    public AccountBuilder WithId(Guid id)
    {
        _id = id;
        return this;
    }

    public AccountBuilder WithEmail(string email)
    {
        _email = email;
        return this;
    }

    public AccountBuilder WithDisplayName(string name)
    {
        _displayName = name;
        return this;
    }

    public AccountBuilder AsPlatformAdmin()
    {
        _isPlatformAdmin = true;
        return this;
    }

    public AccountBuilder Suspended()
    {
        _status = AccountStatus.Suspended;
        return this;
    }

    public AccountBuilder WithPassword(string password)
    {
        _password = password;
        return this;
    }

    public Account Build()
    {
        var credential = DefaultHasher.HashPassword(_password);
        return new Account(_id)
        {
            Email = _email,
            DisplayName = _displayName,
            Status = _status,
            PlatformRole = _isPlatformAdmin ? PlatformAccessRole.PlatformAdmin : PlatformAccessRole.None,
            PasswordHash = credential.HashBase64,
            PasswordSalt = credential.SaltBase64,
            PasswordIterations = credential.Iterations
        };
    }
}
