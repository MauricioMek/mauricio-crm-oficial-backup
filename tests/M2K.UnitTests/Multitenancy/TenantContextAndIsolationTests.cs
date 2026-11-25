using Foundation.Access.Tenancy;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using M2K.Infrastructure.Multitenancy;
using M2K.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Account = M2K.Domain.Entities.Account;
using Tenant = M2K.Domain.Entities.Tenant;
using TenantMembership = M2K.Domain.Entities.TenantMembership;

namespace M2K.UnitTests.Multitenancy;

public class TenantContextAndIsolationTests
{
    private (ApplicationDbContext db, HttpTenantContext context) CreateContext(Guid? tenantId)
    {
        var tenantContext = new HttpTenantContext();
        if (tenantId.HasValue)
        {
            tenantContext.SetTenant(tenantId.Value, TenantAccessRole.Admin, new(["*"], []));
        }

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new ApplicationDbContext(options, tenantContext);
        return (db, tenantContext);
    }

    [Fact]
    public async Task QueryFilter_IsolatesEntitiesAcrossTenants()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var (dbA, _) = CreateContext(tenantA);

        var account1 = new Account { Email = "u1@test.com", DisplayName = "User 1", PasswordHash = "h", PasswordSalt = "s" };
        var account2 = new Account { Email = "u2@test.com", DisplayName = "User 2", PasswordHash = "h", PasswordSalt = "s" };
        dbA.Accounts.AddRange(account1, account2);

        // Membership for Tenant A
        var memberA = new TenantMembership
        {
            AccountId = account1.Id,
            TenantId = tenantA,
            Role = TenantAccessRole.Admin
        };

        // Membership for Tenant B
        var memberB = new TenantMembership
        {
            AccountId = account2.Id,
            TenantId = tenantB,
            Role = TenantAccessRole.Member
        };

        dbA.Memberships.AddRange(memberA, memberB);
        await dbA.SaveChangesAsync();

        // Under Tenant A scope, query should return ONLY Tenant A membership
        var scopedMembers = await dbA.Memberships.ToListAsync();
        Assert.Single(scopedMembers);
        Assert.Equal(tenantA, scopedMembers[0].TenantId);

        // IgnoreQueryFilters exposes all
        var allMembers = await dbA.Memberships.IgnoreQueryFilters().ToListAsync();
        Assert.Equal(2, allMembers.Count);
    }

    [Fact]
    public async Task SaveChanges_AutomaticallyStampsTenantId_FromTrustedContext()
    {
        var tenantId = Guid.NewGuid();
        var (db, _) = CreateContext(tenantId);

        var account = new Account { Email = "auto@test.com", DisplayName = "Auto User", PasswordHash = "h", PasswordSalt = "s" };
        db.Accounts.Add(account);

        // Intentionally create membership without explicit TenantId (Guid.Empty)
        var member = new TenantMembership
        {
            AccountId = account.Id,
            Role = TenantAccessRole.Member
        };
        Assert.Equal(Guid.Empty, member.TenantId);

        db.Memberships.Add(member);
        await db.SaveChangesAsync();

        // Stamped automatically with current tenantId
        Assert.Equal(tenantId, member.TenantId);
    }
}
