using M2K.Application.Common.Interfaces;
using M2K.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace M2K.UnitTests.Common.TestBuilders;

public static class TestDbContextFactory
{
    public static ApplicationDbContext Create(
        ITenantContext? tenantContext = null,
        string? dbName = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName ?? Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options, tenantContext ?? new TestTenantContext());
    }
}
