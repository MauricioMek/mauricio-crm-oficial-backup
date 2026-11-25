using Foundation.Access.Accounts;
using Foundation.Access.Abstractions;
using Foundation.Access.Tenancy;
using M2K.Domain.Entities;
using M2K.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Account = M2K.Domain.Entities.Account;
using Tenant = M2K.Domain.Entities.Tenant;
using TenantMembership = M2K.Domain.Entities.TenantMembership;

namespace M2K.IntegrationTests;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    public static readonly Guid ValidTenantId = Guid.NewGuid();
    public static readonly Guid UnauthorizedTenantId = Guid.NewGuid();
    public static readonly Guid AccountId = Guid.NewGuid();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "integration_test_super_secret_jwt_key_with_at_least_256_bits_12345!"
            });
        });

        builder.ConfigureServices(services =>
        {
            // Remove existing DbContext registration
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            var inMemoryServiceProvider = new ServiceCollection()
                .AddEntityFrameworkInMemoryDatabase()
                .BuildServiceProvider();

            // Register InMemory database for tests
            var inMemoryDbName = "IntegrationTestDb_" + Guid.NewGuid();
            services.AddDbContext<ApplicationDbContext>((sp, options) =>
            {
                options.UseInMemoryDatabase(inMemoryDbName)
                       .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
                       .UseInternalServiceProvider(inMemoryServiceProvider);
            });

            // Seed test data
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

            var tenantA = new Tenant(ValidTenantId) { Name = "Clinica Alpha", Slug = "clinica-alpha" };
            var tenantB = new Tenant(UnauthorizedTenantId) { Name = "Empresa Beta", Slug = "empresa-beta" };
            db.Tenants.AddRange(tenantA, tenantB);

            var credential = hasher.HashPassword("Password123");
            var account = new Account(AccountId)
            {
                Email = "dr.alpha@clinica.com",
                DisplayName = "Dr. Alpha",
                Status = AccountStatus.Active,
                PasswordHash = credential.HashBase64,
                PasswordSalt = credential.SaltBase64,
                PasswordIterations = credential.Iterations
            };
            db.Accounts.Add(account);

            // User belongs ONLY to Tenant A with Admin role (which has crm.* permissions)
            var membership = new TenantMembership
            {
                AccountId = account.Id,
                TenantId = tenantA.Id,
                Role = TenantAccessRole.Admin,
                IsPrimary = true
            };
            db.Memberships.Add(membership);

            // User in Tenant A with Billing role (lacks crm.leads permissions)
            var billingAccount = new Account(Guid.NewGuid())
            {
                Email = "billing@clinica.com",
                DisplayName = "Billing User",
                Status = AccountStatus.Active,
                PasswordHash = credential.HashBase64,
                PasswordSalt = credential.SaltBase64,
                PasswordIterations = credential.Iterations
            };
            db.Accounts.Add(billingAccount);
            db.Memberships.Add(new TenantMembership
            {
                AccountId = billingAccount.Id,
                TenantId = tenantA.Id,
                Role = TenantAccessRole.Billing,
                IsPrimary = true
            });

            // User belonging strictly to Tenant B
            var betaAccount = new Account(Guid.NewGuid())
            {
                Email = "user@beta.com",
                DisplayName = "Beta User",
                Status = AccountStatus.Active,
                PasswordHash = credential.HashBase64,
                PasswordSalt = credential.SaltBase64,
                PasswordIterations = credential.Iterations
            };
            db.Accounts.Add(betaAccount);
            db.Memberships.Add(new TenantMembership
            {
                AccountId = betaAccount.Id,
                TenantId = tenantB.Id,
                Role = TenantAccessRole.Admin,
                IsPrimary = true
            });

            db.SaveChanges();
        });
    }
}
