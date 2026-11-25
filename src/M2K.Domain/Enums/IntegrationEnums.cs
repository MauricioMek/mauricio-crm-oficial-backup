namespace M2K.Domain.Enums;

public enum IntegrationProvider
{
    N8n = 1,
    EvolutionApi = 2,
    Stripe = 3,
    Zapier = 4,
    CustomWebhook = 5
}

public enum IntegrationStatus
{
    Active = 1,
    Inactive = 2,
    Error = 3
}
