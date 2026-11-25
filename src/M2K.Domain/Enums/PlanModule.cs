namespace M2K.Domain.Enums;

[Flags]
public enum PlanModule
{
    None = 0,
    CoreCrm = 1,          // 1 << 0
    Scheduling = 2,       // 1 << 1
    Communication = 4,    // 1 << 2
    Forms = 8,            // 1 << 3
    Automation = 16,      // 1 << 4
    Ai = 32,              // 1 << 5
    Catalog = 64,         // 1 << 6
    Storage = 128,        // 1 << 7
    Reports = 256,        // 1 << 8
    Customization = 512,  // 1 << 9
    Team = 1024,          // 1 << 10
    Integrations = 2048,  // 1 << 11
    Alerts = 4096,        // 1 << 12  Central de Alertas e aviso no WhatsApp do dono
    Pipeline = 8192,      // 1 << 13  Funil de vendas (Kanban) e oportunidades
    BrandColors = 16384,  // 1 << 14  Cores da marca na vitrine
    AiTone = 32768,       // 1 << 15  Tom, boas-vindas e regras próprias da IA

    // Soma explícita de todos os módulos atuais
    All = CoreCrm | Scheduling |
    Communication | Forms | Automation | Ai |
    Catalog | Storage | Reports | Customization | Team | Integrations |
    Alerts | Pipeline | BrandColors | AiTone
}
