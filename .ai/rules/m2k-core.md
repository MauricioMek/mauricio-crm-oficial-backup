# M2K Core & Architecture Invariants

> **Status:** Stable architecture & system invariants for M2K n8n SaaS.
> **Audience:** AI agents (Builder, Jules QA, Human Engineers).
> **Scope:** Multi-tenancy, CRM modules (M1-M14), n8n automations, Webhooks, and AI Copilot (M7).

---

## 1. Product Context & Technology Stack

M2K is a multi-tenant B2B CRM SaaS integrated natively with n8n workflow automations, featuring an AI Copilot engine and robust communication pipelines.

- **Backend:** ASP.NET Core (.NET 8/9), C# Clean Architecture.
- **Persistence:** Entity Framework Core with PostgreSQL (`Npgsql`), physical tenant isolation support, and global query filters.
- **Patterns:** Vertical slices / Handlers with `OperationResult<T>`, Outbox Pattern (`CrmOutboxMessage`), Clean Architecture (Domain -> Application -> Infrastructure -> Web API).
- **Core Libraries (`Foundation`):**
  - `Foundation.Domain.Primitives.Money` for currencies and monetary operations.
  - `Foundation.Auditing` for change logging.
  - `Foundation.Assistant` for generative AI completion bridging.
  - `Foundation.Storage` for tenant-partitioned object/file storage (`tenants/{tenantId}/crm/attachments/...`).

---

## 2. Invariants & Multi-Tenancy

1. **Strict Tenant Isolation (`TenantId`):**
   - Every entity inherits from `TenantAuditableEntity` or `TenantChildEntity`.
   - EF Core Global Query Filters (`HasQueryFilter(e => e.TenantId == CurrentTenantContext.TenantId)`) are mandatory.
   - Cross-tenant data leakage is classified as a CRITICAL security flaw.
2. **Public Ingestion Boundaries (M5 & M13):**
   - Forms (`/api/public/forms/{token}/submit`) and Webhooks (`/api/public/webhooks/{token}`) are anonymous (`[AllowAnonymous]`).
   - The token must resolve the `TenantId` securely on the server. Request payloads must NEVER declare or override `TenantId`.
3. **Outbox Pattern for Automations (M6 & n8n):**
   - All async events targeting n8n or external services MUST be persisted within the same database transaction in `CrmOutboxMessage`.
   - Dispatch workers deliver events idempotently. Direct synchronous external HTTP calls during business mutations are FORBIDDEN.
4. **AI & Generative Assistant (Módulo 7):**
   - Generative interactions (`/api/crm/ai/*`) must record audit entries in `AiInteractionLog` with token consumption metrics and tenant attribution.
   - Autonomous agent actions with real-world side effects (e.g. mass messaging, deal stage changes) require human confirmation flags.

---

## 3. Layering & Clean Architecture Rules

- **Domain:** Pure business rules, invariant guards, state transition methods (`Complete()`, `Cancel()`, `Qualify()`, `Convert()`). ZERO external framework dependencies.
- **Application:** Use cases, service contracts (`ICrmAiService`, `IAuthService`), commands, queries, and DTO mappings.
- **Infrastructure:** EF Core configurations, migrations, Npgsql mappings, Outbox dispatchers, Serilog.
- **Web API (Controllers):** Route mappings, parameter binding, permission enforcement (`[RequirePermission("crm.xxx")]`), and RFC 7807 `ProblemDetails` error formatting.
