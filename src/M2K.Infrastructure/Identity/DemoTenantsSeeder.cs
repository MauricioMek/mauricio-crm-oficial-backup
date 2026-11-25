using Foundation.Access.Abstractions;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Common;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using AccountStatus = Foundation.Access.Accounts.AccountStatus;
using PlatformAccessRole = Foundation.Access.Accounts.PlatformAccessRole;
using TenantAccessRole = Foundation.Access.Tenancy.TenantAccessRole;

namespace M2K.Infrastructure.Identity;

public static class DemoTenantsSeeder
{
    public static async Task SeedAsync(
        IApplicationDbContext dbContext,
        IPasswordHasher passwordHasher,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        var demoTenants = new[]
        {
            new
            {
                Name = "Clínica Vida & Saúde",
                Slug = "clinica-vida-saude",
                Email = "dr.clinica@m2kmatrix.com",
                DisplayName = "Dr. Roberto Mendes",
                Password = "Password123!",
                PrimaryColorHex = "#0ea5e9", // Sky Blue
                ThemeMode = "dark",
                Whatsapp = "5511991110001"
            },
            new
            {
                Name = "Kinetika Academia & Performance",
                Slug = "kinetika-academia",
                Email = "contato@kinetika.com.br",
                DisplayName = "Coach Marcos Kinetika",
                Password = "Password123!",
                PrimaryColorHex = "#f59e0b", // Amber / Volt Orange
                ThemeMode = "dark",
                Whatsapp = "5511991110002"
            },
            new
            {
                Name = "Solar Imóveis de Alto Padrão",
                Slug = "solar-imobiliaria",
                Email = "contato@solarimoveis.com.br",
                DisplayName = "Juliana Solar",
                Password = "Password123!",
                PrimaryColorHex = "#8b5cf6", // Purple / Violet
                ThemeMode = "dark",
                Whatsapp = "5511991110003"
            }
        };

        foreach (var spec in demoTenants)
        {
            var existingTenant = await dbContext.Tenants
                .FirstOrDefaultAsync(t => t.Slug == spec.Slug, cancellationToken);

            Guid tenantId;
            Tenant tenantEntity;
            if (existingTenant == null)
            {
                tenantId = Guid.NewGuid();
                tenantEntity = new Tenant(tenantId)
                {
                    Name = spec.Name,
                    Slug = spec.Slug,
                    PrimaryEmail = spec.Email,
                    IsActive = true,
                    PrimaryColorHex = spec.PrimaryColorHex,
                    ThemeMode = spec.ThemeMode,
                    WhatsappNumber = spec.Whatsapp,
                    Plan = PlanTier.Professional,
                    EnabledModules = PlanCatalog.GetDefaultModulesForTier(PlanTier.Professional)
                };
                dbContext.Tenants.Add(tenantEntity);

                // Default pipeline
                var pipeline = new Pipeline("Pipeline Comercial")
                {
                    TenantId = tenantId
                };
                string[] stageNames = ["Novo", "Qualificação", "Proposta", "Fechamento"];
                for (var order = 0; order < stageNames.Length; order++)
                {
                    pipeline.AddStage(stageNames[order], order).TenantId = tenantId;
                }
                dbContext.Pipelines.Add(pipeline);

                logger.LogInformation("Demo tenant '{TenantName}' ({TenantId}) created with color {Color}.", spec.Name, tenantId, spec.PrimaryColorHex);
            }
            else
            {
                tenantEntity = existingTenant;
                tenantId = existingTenant.Id;
                existingTenant.PrimaryColorHex = spec.PrimaryColorHex;
                existingTenant.ThemeMode = spec.ThemeMode;
                existingTenant.WhatsappNumber = spec.Whatsapp;
                existingTenant.EnableModule(PlanModule.Ai);
            }

            if (spec.Slug == "clinica-vida-saude")
            {
                tenantEntity.PickupAddress = "Av. Paulista, 1000 - Bela Vista, São Paulo";
                tenantEntity.PickupEstimateMinutes = 20;
                tenantEntity.DeliveryEstimateMinutes = 60;
                tenantEntity.DeliveryOriginZipCode = "01310100";
                tenantEntity.DeliveryBaseFee = 8m;
                tenantEntity.DeliveryFranchiseKm = 3m;
                tenantEntity.DeliveryPricePerKm = 2.5m;
            }

            // Check Account
            var existingAccount = await dbContext.Accounts
                .FirstOrDefaultAsync(a => a.Email.ToLower() == spec.Email.ToLower(), cancellationToken);

            if (existingAccount == null)
            {
                var cred = passwordHasher.HashPassword(spec.Password);
                var account = new Account(Guid.NewGuid())
                {
                    Email = spec.Email.ToLowerInvariant(),
                    DisplayName = spec.DisplayName,
                    Status = AccountStatus.Active,
                    PlatformRole = PlatformAccessRole.None,
                    PasswordHash = cred.HashBase64,
                    PasswordSalt = cred.SaltBase64,
                    PasswordIterations = cred.Iterations,
                    ActivatedAtUtc = DateTime.UtcNow
                };
                dbContext.Accounts.Add(account);

                dbContext.Memberships.Add(new TenantMembership(Guid.NewGuid())
                {
                    AccountId = account.Id,
                    Account = account,
                    TenantId = tenantId,
                    Role = TenantAccessRole.Admin,
                    IsPrimary = true,
                    IsActive = true
                });

                logger.LogInformation("Demo account '{AccountEmail}' provisioned for tenant '{TenantName}'.", spec.Email, spec.Name);
            }

            if (spec.Slug == "clinica-vida-saude")
            {
                await SyncClinicCatalogAsync(dbContext, tenantId, logger, cancellationToken);
            }
            else if (!await dbContext.Products.IgnoreQueryFilters().AnyAsync(p => p.TenantId == tenantId, cancellationToken))
            {
                var sampleProducts = spec.Slug switch
                {
                    "kinetika-academia" => new[]
                    {
                        new Product("Plano Mensal Musculação", "PLN-MENSAL", "Planos", ProductType.Service, 129.90m, "BRL", "monthly", "Acesso ilimitado à área de pesos livres e esteiras.") { TenantId = tenantId },
                        new Product("Personal Trainer Individual", "SRV-PERSONAL", "Serviços", ProductType.Service, 350.00m, "BRL", "monthly", "Acompanhamento exclusivo 3x por semana.") { TenantId = tenantId },
                        new Product("Avaliação Física por Bioimpedância", "AV-BIOIMP", "Avaliações", ProductType.Service, 80.00m, "BRL", "one-time", "Medição de gordura corporal, massa magra e taxa metabólica.") { TenantId = tenantId }
                    },
                    _ => new[]
                    {
                        new Product("Consultoria Comercial Premium", "SRV-CONS-01", "Consultoria", ProductType.Service, 500.00m, "BRL", "one-time", "Diagnóstico estratégico e estruturação de funil comercial.") { TenantId = tenantId },
                        new Product("Implantação de Automação n8n", "SRV-AUTO-01", "Automação", ProductType.Service, 1200.00m, "BRL", "one-time", "Integração ponta a ponta com WhatsApp e pipelines.") { TenantId = tenantId }
                    }
                };

                dbContext.Products.AddRange(sampleProducts);
                logger.LogInformation("Demo products seeded for tenant '{TenantName}'.", spec.Name);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task SyncClinicCatalogAsync(
        IApplicationDbContext dbContext,
        Guid tenantId,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var current = await dbContext.Products.IgnoreQueryFilters()
            .Where(p => p.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        var desired = new ClinicCatalogItem[]
        {
            new("Consulta Médica Presencial", "SRV-MED-01", "Consultas", ProductType.Service, 250m,
                "Consulta clínica presencial com avaliação completa e orientações preventivas.", 40, ServiceModality.InPerson),
            new("Teleconsulta Online", "SRV-TELE-01", "Consultas", ProductType.Service, 180m,
                "Atendimento médico online com data e horário agendados.", 30, ServiceModality.Online),
            new("Procedimento Dermatológico", "PRC-DERM-01", "Procedimentos", ProductType.Service, 350m,
                "Avaliação e pequenos procedimentos dermatológicos com acompanhamento.", 60, ServiceModality.InPerson),
            new("Protetor Solar Facial FPS 50", "PRD-SOLAR-FPS50", "Cuidados", ProductType.Product, 89.90m,
                "Proteção facial diária com FPS 50.", null, ServiceModality.None),
            new("Vitamina C Imunológica 60 Cápsulas", "PRD-VITC-60", "Bem-estar", ProductType.Product, 65m,
                "Suplemento de vitamina C em frasco com 60 cápsulas.", null, ServiceModality.None),
            new("Termômetro Digital Infravermelho", "PRD-TERM-IR", "Equipamentos", ProductType.Product, 120m,
                "Medição rápida de temperatura sem contato.", null, ServiceModality.None)
        };

        foreach (var spec in desired)
        {
            var product = current.FirstOrDefault(p => string.Equals(p.Sku, spec.Sku, StringComparison.OrdinalIgnoreCase));
            if (product is null)
            {
                product = new Product(spec.Name, spec.Sku, spec.Category, spec.Type, spec.Price, "BRL", "one-time",
                    spec.Description, estimatedDurationMinutes: spec.DurationMinutes)
                {
                    TenantId = tenantId
                };
                dbContext.Products.Add(product);
                current.Add(product);
            }
            else
            {
                product.Update(spec.Name, spec.Sku, spec.Category, spec.Type, spec.Price, "BRL", "one-time", spec.Description);
                product.UpdateShowcase(null, null, 0, spec.DurationMinutes);
                product.Activate();
            }

            if (spec.Type == ProductType.Service)
                product.SetServiceDetails(spec.Modalities, null);
        }

        var obsoleteDemoSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "EXA-LAB-01",
            "CKP-ANUAL-01"
        };
        foreach (var product in current.Where(p => obsoleteDemoSkus.Contains(p.Sku)))
            product.Deactivate();

        logger.LogInformation("Hybrid demo catalog synchronized for tenant 'Clínica Vida & Saúde'.");
    }

    private sealed record ClinicCatalogItem(
        string Name,
        string Sku,
        string Category,
        ProductType Type,
        decimal Price,
        string Description,
        int? DurationMinutes,
        ServiceModality Modalities);
}

