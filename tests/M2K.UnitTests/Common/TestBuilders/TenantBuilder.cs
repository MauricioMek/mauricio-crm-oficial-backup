using M2K.Domain.Entities;

namespace M2K.UnitTests.Common.TestBuilders;

public class TenantBuilder
{
    private Guid _id = Guid.NewGuid();
    private string _name = "Clinica Modelo";
    private string _slug = "clinica-modelo";
    private string? _primaryEmail = "contato@clinica.com";
    private bool _isActive = true;

    public TenantBuilder WithId(Guid id)
    {
        _id = id;
        return this;
    }

    public TenantBuilder WithName(string name, string? slug = null)
    {
        _name = name;
        _slug = slug ?? name.ToLowerInvariant().Replace(" ", "-");
        return this;
    }

    public TenantBuilder WithPrimaryEmail(string email)
    {
        _primaryEmail = email;
        return this;
    }

    public TenantBuilder Inactive()
    {
        _isActive = false;
        return this;
    }

    public Tenant Build()
    {
        return new Tenant(_id)
        {
            Name = _name,
            Slug = _slug,
            PrimaryEmail = _primaryEmail,
            IsActive = _isActive
        };
    }
}
