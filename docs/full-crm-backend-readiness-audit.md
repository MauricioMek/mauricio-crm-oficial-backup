# Full CRM Backend Readiness Audit

> **Audit Execution Mode**: READ-ONLY  
> **Repository Baseline**: M2K n8n Saas (`develop` branch @ `d46999a`)  
> **Foundation Library Baseline**: Foundation repository (`c:\Users\Alexssander\Desktop\Programação\Foundation`)  
> **Test Baseline**: 112 tests passing (59 Unit Tests + 53 Integration Tests, 0 failures)

---

## 1. Executive Summary

This audit establishes the concrete technical baseline for transitioning M2K from its current architectural core into a functional, multi-tenant B2B CRM covering **all 14 product modules**.

### Key Findings:
1. **Modules 1 & 2 Baseline Verified**: Modules 1 (**Leads & Contacts**) and 2 (**Pipelines & Opportunities**) are fully functional V1 operational backend slices on `develop`. They include complete Clean Architecture layers, 21 secured REST endpoints, tenant isolation, EF Core query filtering, and `Foundation.Domain.Primitives.Money` integration.
2. **Modules 3–14 Frontend Prototype Mocks**: Modules 3 through 14 have complete HTML/JS SPA mock interfaces in `wwwroot/app.js` (Checkpoint 5 and Checkpoint 6 deliveries). These UI prototypes provide exact contract specifications (entities, attributes, workflow states, and user actions) to drive rapid backend implementation.
3. **Foundation Leverage**: The Foundation library provides high-maturity primitives across .NET (`Foundation.Core`, `Foundation.Domain`, `Foundation.Access`, `Foundation.Auditing`, `Foundation.Storage`, `Foundation.ExternalApis`, `Foundation.Catalog`, `Foundation.SecureLinks`, `Foundation.Assistant`), TypeScript packages (`@foundation/kanban`, `@foundation/data-workspace`, `@foundation/ai`, `@foundation/versioning`), and Python modules (`foundation-discovery`).
4. **Backend Readiness**: The system is ready for rapid, incremental backend expansion across Modules 3–14 without architectural refactoring.

---

## 2. Current Repository State

- **Branch Inspected**: `develop` (Clean, up-to-date with `origin/develop`).
- **Commit**: `d46999a` (*"Merge branch 'feature/cp6-admin-integrations-ux' into develop"*).
- **Projects Structure**:
  - `M2K n8n Saas.csproj` (Web Host / Controller Layer / Static File Server)
  - `src/M2K.Domain/M2K.Domain.csproj` (Entities, Value Objects, Domain Events, Enums)
  - `src/M2K.Application/M2K.Application.csproj` (CQRS Use Cases, Interfaces, Validators)
  - `src/M2K.Infrastructure/M2K.Infrastructure.csproj` (EF Core PostgreSQL, Multitenancy, Auth, Auditing, Foundation Bridges)
  - `tests/M2K.UnitTests/M2K.UnitTests.csproj` (Unit Test Suite)
  - `tests/M2K.IntegrationTests/M2K.IntegrationTests.csproj` (Integration Test Suite with SQLite In-Memory)
- **Frontend App**: `wwwroot/index.html` (Landing V4) + `wwwroot/app.js` (SPA App Shell covering all 14 modules).

---

## 3. Current Test Baseline

- **Unit Tests**: 59 passing (0 failures, 0 skipped)
  - Cores: `Lead`, `Contact`, `Organization`, `Pipeline`, `Opportunity`, `Activity`, `Money`, `VersionToken`, `Guard`, `PermissionSet`, `Pbkdf2PasswordHasher`.
- **Integration Tests**: 53 passing (0 failures, 0 skipped)
  - Cores: Auth login/register, JWT token validation, Tenant isolation, Lead lifecycle (Create/Qualify/Convert/Lose), Contact/Org CRUD, Pipeline stage reordering, Opportunity stage movement/Win/Lose, Activity creation, Audit logging, Permission checks (403).
- **Total Test Baseline**: **112 backend tests passing**.

---

## 4. 14-Module Coverage Matrix

| Module | Current Status | Backend Completion | Existing M2K Baseline | Foundation Reuse | Frontend Mock UX | MVP Gap | V1 Gap |
|---|---|---|---|---|---|---|---|
| **1. Leads & Contacts** | V1 COMPLETE | 100% | `Lead`, `Contact`, `Organization`, Commands, Queries, Controllers, 360 Projection | `Foundation.Domain`, `Foundation.Registries` | Real API Connected | None | Import/Export, Deduplication service |
| **2. Pipelines & Opportunities** | V1 COMPLETE | 100% | `Pipeline`, `PipelineStage`, `Opportunity`, `Money`, Stage Movement, Kanban API | `Foundation.Domain.Money`, `VersionToken`, `@foundation/kanban` | Real API Connected | None | Multi-currency exchange rate conversions |
| **3. Calendar & Tasks** | FRONTEND-MOCK-ONLY | 0% | `Activity` (Timeline concept only) | `Foundation.Domain.DateRange`, `Foundation.Core.IClock` | Tasks & Calendar views in `app.js` | `CrmTask` & `CrmEvent` entities, Commands, Queries, Endpoints | Calendar sync (iCal/Google), Recurrence engine |
| **4. Communication** | FRONTEND-MOCK-ONLY | 0% | None | `Foundation.Assistant.IMessageChannelClient`, `InboundConversationMessage` | Inbox, WhatsApp, Email, Templates views | `CommunicationMessage` entity, Inbox Queries, Outbound queue | Provider adapters (Evolution API, SMTP) |
| **5. Forms & Capture** | FRONTEND-MOCK-ONLY | 0% | Public Registration Endpoint (`/api/auth/register`) | `Foundation.SecureLinks` (`SecureLinkService`), `QRCoderSvgGenerator` | Forms & Lead Sources views | `CrmForm` & `FormSubmission` entities, Public submit endpoint | Visual Form Builder schema, QR generation API |
| **6. Automation** | FOUNDATION-READY | 25% | `DrainDomainEvents()` in `AggregateRoot`, `CorrelationIdMiddleware` | `Foundation.ExternalApis`, `Foundation.Core.SecureCodeGenerator` | Workflow Builder & Executions views | Outbox Pattern worker, `AutomationRule` entity, n8n webhook dispatcher | Visual workflow engine, Trigger condition evaluator |
| **7. AI** | FOUNDATION-READY | 0% | None | `Foundation.Assistant`, `@foundation/ai` (`OpenAiCompatibleProvider`) | AI Copilot, Lead Scoring & Summary views | `AiAgent` entity, Completion Provider Bridge, Endpoint | CRM Prompt Engineering, Automated sentiment analysis |
| **8. Products & Services** | FOUNDATION-READY | 0% | `Money` Value Object | `Foundation.Catalog` (`CatalogItem`, `CatalogCategory`, `CatalogVariant`) | Products & Services Catalog views | `Product` entity, EF Mappings, Line Items in Opportunity | Discount rules, Price Books |
| **9. Files & Documents** | FOUNDATION-READY | 0% | File upload policy placeholders | `Foundation.Storage` (`IObjectStorage`, `LocalObjectStorage`, `FileValidationPolicy`) | Attachments & Files views | `CrmAttachment` entity, Storage bridge, Upload/Download APIs | Signed URLs, S3/Cloud Storage Provider |
| **10. Dashboards & Reporting** | PARTIAL | 25% | Paged queries, Count aggregations | `@foundation/data-workspace` (`DataSource`, `Column`, `SelectionModel`) | Executive Dashboard & Reports views | CRM Metrics Read-Model Queries (Win rate, Velocity) | Custom Report Builder, Export to CSV/PDF |
| **11. CRM Customization** | FOUNDATION-READY | 0% | `Tenant` settings placeholders | `Foundation.Catalog` (`CatalogAttributeDefinition`, `CatalogAttributeType`) | Custom Fields & Workspace views | `CustomFieldDefinition` entity, Dynamic EAV/JSONB storage | Custom View Builder, Field-level permissions |
| **12. Users, Teams & Permissions** | MVP COMPLETE | 75% | `Tenant`, `Account`, `TenantMembership`, `UserSession`, `PermissionSet` | `Foundation.Access` (`SaasAccessService`, `Pbkdf2PasswordHasher`) | Collaborators & Roles Matrix views | `Team` entity, Invite token endpoint | Custom Role Builder, Department hierarchies |
| **13. Integrations** | FOUNDATION-READY | 0% | `ExternalApiExecutor` bridge | `Foundation.ExternalApis`, `Foundation.Registries` | Integrations Catalog view | `IntegrationConnection` entity, Webhook Receiver API | OAuth2 Token Manager, Ready-made App Connectors |
| **14. Administration & Security** | V1 COMPLETE | 100% | `AuditEventRecord`, `IAuditStore`, `CorrelationId`, JWT, Tenant Query Filters | `Foundation.Auditing`, `Foundation.Access` | Security & Audit Log views | None | Advanced Rate Limiting, IP Whitelisting |

---

## 5. Detailed Module Analysis (Modules 1–14)

### Module 1 — Leads & Contacts
- **Current**: 100% Backend V1 Complete (`Lead`, `Contact`, `Organization`, 6 REST Controllers, full CQRS, 360-degree projections, FluentValidation, 100% test passing).
- **Foundation**: `Foundation.Domain`, `Foundation.Registries` (`BrazilianCnpj`).
- **Missing**: Batch import/export service, background deduplication.
- **MVP Scope**: Operational (Already delivered in V1).
- **V1 Scope**: Operational (Already delivered in V1).
- **Security**: Tenant-scoped via `ITenantEntity` EF filter; `crm.leads.read`, `crm.leads.write`, `crm.contacts.read`, `crm.contacts.write`, `crm.organizations.read`, `crm.organizations.write` permissions.
- **Tests**: High coverage (Unit & Integration).

---

### Module 2 — Pipelines & Opportunities
- **Current**: 100% Backend V1 Complete (`Pipeline`, `PipelineStage`, `Opportunity`, stage reordering, Won/Lost status transitions, Money value object, 4 REST Controllers).
- **Foundation**: `Foundation.Domain.Primitives.Money`, `VersionToken`, `@foundation/kanban`.
- **Missing**: Multi-currency exchange rate conversion service.
- **MVP Scope**: Operational (Already delivered in V1).
- **V1 Scope**: Operational (Already delivered in V1).
- **Security**: Tenant-scoped; `crm.pipelines.read`, `crm.pipelines.write`, `crm.opportunities.read`, `crm.opportunities.write`.
- **Tests**: High coverage (Unit & Integration).

---

### Module 3 — Calendar & Tasks
- **Current**: 0% Backend (Frontend Mock exists in `app.js` for `/app/calendar` and `/app/tasks`). Existing `Activity` entity handles past timeline audit events, NOT future actionable tasks.
- **Foundation**: `Foundation.Domain.Primitives.DateRange`, `Foundation.Core.Abstractions.IClock`.
- **Missing**: `CrmTask` and `CrmEvent` entities, EF Mappings, Task CQRS Commands/Queries, TasksController, CalendarController.
- **MVP Scope**: `CrmTask` entity (Title, Description, DueDate, Priority, Status, AssigneeId, RelatedEntityId) + CRUD endpoints + Overdue/Pending queries.
- **V1 Scope**: Recurrence rules (RRULE), Google Calendar / Outlook OAuth sync, Meeting invite notifications.
- **Security**: Tenant-scoped (`ITenantEntity`); `crm.tasks.read`, `crm.tasks.write`.
- **Tests**: Currently 0% coverage.

---

### Module 4 — Communication
- **Current**: 0% Backend (Frontend Mock exists in `app.js` for `/app/inbox`, `/app/whatsapp`, `/app/email`, `/app/templates`).
- **Foundation**: `Foundation.Assistant.Abstractions.IMessageChannelClient`, `InboundConversationMessage`, `OutboundConversationMessage`, `AssistantBusinessHours`.
- **Missing**: `Conversation`, `CommunicationMessage`, `MessageTemplate` entities, Channel status enums, Inbox API endpoints.
- **MVP Scope**: Provider-independent `CommunicationMessage` entity + Inbox Query (grouped by contact) + Send Message Command + Message Template CRUD.
- **V1 Scope**: Evolution API / WhatsApp Webhook Receiver, SMTP/Resend Email dispatch worker, Human handoff state machine.
- **Security**: Tenant-scoped; `crm.communication.read`, `crm.communication.write`.
- **Tests**: Currently 0% coverage.

---

### Module 5 — Forms & Lead Capture
- **Current**: 0% Form Builder Backend (Public account registration `/api/auth/register` exists; Frontend Mock in `/app/forms`).
- **Foundation**: `Foundation.SecureLinks.Services.SecureLinkService`, `Foundation.SecureLinks.Qr.QRCoderSvgGenerator`.
- **Missing**: `CrmForm`, `FormField`, `FormSubmission` entities, Public Submit API endpoint (`POST /api/public/forms/{token}/submit`).
- **MVP Scope**: `CrmForm` entity with JSON schema fields + Public submit endpoint mapping submissions directly to `Lead` creation.
- **V1 Scope**: Visual drag-and-drop form schema builder, Embeddable JS widget script, QR code generation endpoint.
- **Security**: Public submit endpoint (Rate-limited, CAPTCHA/Honeypot, no tenant auth required, internal tenant resolution via token).
- **Tests**: Currently 0% coverage.

---

### Module 6 — Automation
- **Current**: 25% Backend (`DrainDomainEvents()` on `AggregateRoot`, `CorrelationIdMiddleware`). Missing transactional Outbox and rule execution engine. Frontend Mock in `/app/automation`.
- **Foundation**: `Foundation.ExternalApis.Services.ExternalApiExecutor`, `Foundation.Core.Utilities.SecureCodeGenerator`.
- **Missing**: `OutboxMessage` entity, `AutomationRule` entity, Outbox Background Processing Worker, n8n Webhook Dispatcher.
- **MVP Scope**: Transactional `OutboxMessage` table populated on `DbContext.SaveChangesAsync()` + Background Worker dispatching HTTP POST webhooks to n8n.
- **V1 Scope**: In-app Trigger-Condition-Action evaluator, Execution log history, Idempotency retry policy.
- **Security**: Tenant-scoped rules; Webhook signing using HMAC SHA-256.
- **Tests**: Currently 0% coverage for Outbox.

---

### Module 7 — AI
- **Current**: 0% Backend (Frontend Mock in `/app/ai` for Copilot, Summaries, and Scoring).
- **Foundation**: `Foundation.Assistant`, `@foundation/ai` (`OpenAiCompatibleProvider`, `LimitedAiProvider`).
- **Missing**: `AiCompletionService` bridge in Infrastructure, AI Proxy Controller (`POST /api/crm/ai/complete`, `POST /api/crm/ai/summarize-lead`).
- **MVP Scope**: Server-side bridge to Gemini/OpenAI API + Lead Summary & Reply Suggestion endpoints with tenant rate limiting.
- **V1 Scope**: Automated Lead Scoring background worker, CRM Context Injection engine, Autonomous Agent actions with human confirmation.
- **Security**: Tenant-scoped; Token usage quotas per tenant; `crm.ai.execute`.
- **Tests**: Currently 0% coverage.

---

### Module 8 — Products & Services
- **Current**: 0% Backend (Frontend Mock in `/app/products`). `Money` Value Object is available.
- **Foundation**: `Foundation.Catalog.Models.CatalogItem`, `CatalogCategory`, `CatalogVariant`, `Foundation.Domain.Primitives.Money`.
- **Missing**: `Product` entity, EF Core Mappings, `OpportunityItem` (Line Item) association, ProductsController.
- **MVP Scope**: `Product` entity (Name, SKU, UnitPrice, Currency, IsActive) + Products CRUD API + Attach Products to `Opportunity`.
- **V1 Scope**: Hierarchical Categories (`CategoryTree`), Product Variants, Price Books, Volume Discounts.
- **Security**: Tenant-scoped (`ITenantEntity`); `crm.products.read`, `crm.products.write`.
- **Tests**: Currently 0% coverage.

---

### Module 9 — Files & Documents
- **Current**: 0% Backend (Frontend Mock in `/app/files`).
- **Foundation**: `Foundation.Storage.Abstractions.IObjectStorage`, `LocalObjectStorage`, `FileValidationPolicy`.
- **Missing**: `CrmAttachment` entity, Storage Service registration in DI, Upload/Download REST endpoints (`POST /api/crm/files/upload`).
- **MVP Scope**: `CrmAttachment` entity + `LocalObjectStorage` provider + Upload API with `FileValidationPolicy` (MIME/size checks) + Attachment list query by entity.
- **V1 Scope**: Cloud Storage Adapters (AWS S3 / Azure Blob / GCS), Presigned temporary download URLs, File Versioning (`@foundation/versioning`).
- **Security**: Tenant-scoped; File key path-traversal protection; `crm.files.read`, `crm.files.write`.
- **Tests**: Currently 0% coverage.

---

### 10. Dashboards & Reporting
- **Current**: 25% Backend (Paged queries and count aggregations exist in CQRS). Frontend Mock in `/app/dashboard` and `/app/reports`.
- **Foundation**: `@foundation/data-workspace` (`DataSource`, `Column`, `SelectionModel`).
- **Missing**: Dedicated Read-Model Analytics Queries (`GetSalesFunnelMetricsQuery`, `GetVelocityMetricsQuery`), Executive Dashboard API.
- **MVP Scope**: Aggregated SQL Queries returning Win Rate, Total Pipeline Value, Conversion Rate by Lead Source, and Monthly Sales Volume.
- **V1 Scope**: Custom Report Builder API with dynamic filters, CSV/PDF export generation, Scheduled email reports.
- **Security**: Tenant-scoped queries; `crm.reports.read`.
- **Tests**: Partially covered by CQRS query integration tests.

---

### 11. CRM Customization
- **Current**: 0% Backend (Frontend Mock in `/app/custom-fields`).
- **Foundation**: `Foundation.Catalog.Models.CatalogAttributeDefinition`, `CatalogAttributeType`.
- **Missing**: `CustomFieldDefinition` entity, Dynamic attribute storage (JSONB dictionary property on Entities), CustomFieldsController.
- **MVP Scope**: `CustomFieldDefinition` entity (EntityName, FieldName, DataType, Options) + JSONB dictionary on `Lead`/`Opportunity` + Validation against definitions.
- **V1 Scope**: Field-level access permissions, Custom View preferences per user (`ColumnPreference`), Dynamic UI layout definitions.
- **Security**: Tenant-scoped definitions; `crm.customfields.manage`.
- **Tests**: Currently 0% coverage.

---

### 12. Users, Teams & Permissions
- **Current**: 75% Backend (`Tenant`, `Account`, `TenantMembership`, `UserSession`, `PermissionSet`, `Pbkdf2PasswordHasher` operational). Frontend Mock in `/app/team`.
- **Foundation**: `Foundation.Access.Services.SaasAccessService`, `Foundation.Access.Authorization.PermissionSet`.
- **Missing**: `Team` entity, `TeamMember` junction, Tenant User Invite flow (`POST /api/crm/team/invite`).
- **MVP Scope**: `Team` entity (Name, Description, LeaderId) + User Invite Endpoint + Collaborator Directory API.
- **V1 Scope**: Custom Role Creator UI, Department/Territory hierarchies, Multi-team membership.
- **Security**: Tenant-scoped; Platform Admin vs Tenant Owner/Admin checks; `crm.team.manage`.
- **Tests**: High coverage for Auth/Tenant core; 0% for Teams.

---

### 13. Integrations
- **Current**: 0% Connection Management (Infrastructure bridge `ExternalApiExecutor` exists; Frontend Mock in `/app/integrations`).
- **Foundation**: `Foundation.ExternalApis.Services.ExternalApiExecutor`, `Foundation.Registries`.
- **Missing**: `IntegrationConnection` entity (ProviderKey, CredentialsJson, Status), IntegrationsController, Inbound Webhook Receiver Controller.
- **MVP Scope**: `IntegrationConnection` entity + Connection Credentials Storage (Encrypted) + Generic Inbound Webhook Receiver (`POST /api/public/webhooks/{token}`).
- **V1 Scope**: OAuth2 authorization code flow manager for external services (Google, Meta, HubSpot, ERPs), Health check pingers.
- **Security**: Encrypted storage of API keys/tokens; Webhook token verification; `crm.integrations.manage`.
- **Tests**: Currently 0% coverage.

---

### 14. Administration & Security
- **Current**: 100% Backend V1 Complete (`AuditEventRecord`, `IAuditStore`, `CorrelationIdMiddleware`, `TenantResolutionMiddleware`, JWT, Global Query Filters). Frontend Mock in `/app/security` and `/app/audit`.
- **Foundation**: `Foundation.Auditing`, `Foundation.Access`.
- **Missing**: Admin Tenant Settings API (`PUT /api/crm/workspace/settings`).
- **MVP Scope**: `TenantSettings` entity/property + Audit Log Query API (`GET /api/crm/audit-logs` with date/actor/action filters).
- **V1 Scope**: IP Whitelisting enforcement, Session revocation admin panel, Security compliance reporting.
- **Security**: Tenant Owner / Admin exclusive; `crm.admin.manage`.
- **Tests**: High coverage for Auditing & Security Middleware.

---

## 6. Domain Inventory (Current M2K Domain)

| Domain Type | Type Class | Tenant-Aware? | Auditable? | EF Mapped? | API Exposed? | Tests? | Foundation Dependency |
|---|---|---|---|---|---|---|---|
| `Tenant` | Entity / AR | No (Is Tenant) | Yes | Yes (`Tenants`) | Yes | Yes | `Foundation.Access` |
| `Account` | Entity / AR | No (Global User) | Yes | Yes (`Accounts`) | Yes | Yes | `Foundation.Access` |
| `TenantMembership` | Entity | Yes (`TenantId`) | Yes | Yes (`Memberships`) | Yes | Yes | `Foundation.Access` |
| `UserSession` | Entity | Yes (`TenantId`) | Yes | Yes (`Sessions`) | Yes | Yes | `Foundation.Access` |
| `Lead` | AggregateRoot | Yes (`TenantAuditable`) | Yes | Yes (`Leads`) | Yes | Yes | `Foundation.Domain` |
| `Contact` | AggregateRoot | Yes (`TenantAuditable`) | Yes | Yes (`Contacts`) | Yes | Yes | `Foundation.Domain` |
| `Organization` | AggregateRoot | Yes (`TenantAuditable`) | Yes | Yes (`Organizations`) | Yes | Yes | `Foundation.Domain` |
| `Pipeline` | AggregateRoot | Yes (`TenantAuditable`) | Yes | Yes (`Pipelines`) | Yes | Yes | `Foundation.Domain` |
| `PipelineStage` | Entity | Yes (`TenantChild`) | No | Yes (`PipelineStages`) | Yes | Yes | `Foundation.Domain` |
| `Opportunity` | AggregateRoot | Yes (`TenantAuditable`) | Yes | Yes (`Opportunities`) | Yes | Yes | `Foundation.Domain.Money` |
| `Activity` | AggregateRoot | Yes (`TenantAuditable`) | Yes | Yes (`Activities`) | Yes | Yes | `Foundation.Domain` |
| `AuditEventRecord` | Entity | Yes (`TenantId`) | Self | Yes (`AuditEvents`) | Yes | Yes | `Foundation.Auditing` |

---

## 7. API Inventory (Current Endpoints)

### Auth & System (4 Endpoints)
- `POST /api/auth/login` (Public, Anonymous)
- `POST /api/auth/register` (Public, Anonymous)
- `GET /api/auth/me` (Authenticated)
- `POST /api/auth/logout` (Authenticated)

### CRM Operations (21 Endpoints)
- `POST /api/crm/leads` (`crm.leads.write`)
- `GET /api/crm/leads` (`crm.leads.read`)
- `GET /api/crm/leads/{id}` (`crm.leads.read`)
- `PUT /api/crm/leads/{id}/qualify` (`crm.leads.write`)
- `POST /api/crm/leads/{id}/convert` (`crm.leads.write`)
- `PUT /api/crm/leads/{id}/lose` (`crm.leads.write`)
- `POST /api/crm/contacts` (`crm.contacts.write`)
- `GET /api/crm/contacts` (`crm.contacts.read`)
- `GET /api/crm/contacts/{id}` (`crm.contacts.read`)
- `POST /api/crm/organizations` (`crm.organizations.write`)
- `GET /api/crm/organizations` (`crm.organizations.read`)
- `GET /api/crm/organizations/{id}` (`crm.organizations.read`)
- `POST /api/crm/pipelines` (`crm.pipelines.write`)
- `GET /api/crm/pipelines` (`crm.pipelines.read`)
- `GET /api/crm/pipelines/{id}` (`crm.pipelines.read`)
- `POST /api/crm/pipelines/{id}/stages` (`crm.pipelines.write`)
- `PUT /api/crm/pipelines/{id}/stages/{stageId}/reorder` (`crm.pipelines.write`)
- `POST /api/crm/opportunities` (`crm.opportunities.write`)
- `GET /api/crm/opportunities` (`crm.opportunities.read`)
- `GET /api/crm/opportunities/{id}` (`crm.opportunities.read`)
- `PUT /api/crm/opportunities/{id}/stage` (`crm.opportunities.write`)
- `PUT /api/crm/opportunities/{id}/won` (`crm.opportunities.write`)
- `PUT /api/crm/opportunities/{id}/lost` (`crm.opportunities.write`)
- `POST /api/crm/activities` (`crm.activities.write`)
- `GET /api/crm/activities` (`crm.activities.read`)

---

## 8. Database / Persistence Inventory

- **DbContext**: `ApplicationDbContext` (Single Context, Clean Architecture).
- **Database Engine**: PostgreSQL (`Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3) in Production/Docker; SQLite In-Memory in Integration Tests.
- **Tenant Query Filter**: `e.TenantId == CurrentTenantId` applied dynamically to all `ITenantEntity` instances in `OnModelCreating`.
- **Automatic Tenant Stamping**: `StampTenant()` executed inside `SaveChanges()` / `SaveChangesAsync()`.
- **Money Mapping**: `Opportunity.Amount` mapped using `Foundation.Domain.Primitives.Money` (Decimal amount + Currency ISO 4217 string).
- **Audit Storage**: `AuditEventRecord` mapped to `AuditEvents` table via EF Core Interceptor.

---

## 9. Foundation Reuse Matrix

| Reusable Component | Package / Module | Purpose in CRM | Target CRM Module(s) | Reuse Type |
|---|---|---|---|---|
| `Money` | `Foundation.Domain` | Currency + Amount arithmetic & validation | Module 2 (Opportunities), Module 8 (Products) | **A — DIRECT REUSE** |
| `VersionToken` | `Foundation.Domain` | Optimistic concurrency token | Module 2 (Pipelines), Module 11 (Customization) | **A — DIRECT REUSE** |
| `DateRange` | `Foundation.Domain` | Temporal inclusion & calendar bounds | Module 3 (Calendar & Tasks) | **A — DIRECT REUSE** |
| `OperationResult<T>` | `Foundation.Core` | Railway-oriented error & result handling | All 14 Modules | **A — DIRECT REUSE** |
| `Guard` | `Foundation.Core` | Argument validation & invariant guards | All 14 Modules | **A — DIRECT REUSE** |
| `IClock` / `SystemClock` | `Foundation.Core` | Abstraction of UTC time for tests | All 14 Modules | **A — DIRECT REUSE** |
| `SecureCodeGenerator` | `Foundation.Core` | Token & SHA-256 hash generation | Module 5 (Forms), Module 13 (Integrations) | **A — DIRECT REUSE** |
| `PermissionSet` | `Foundation.Access` | Wildcard permission evaluation (`crm.*`) | Module 12 (Permissions), All Modules | **A — DIRECT REUSE** |
| `Pbkdf2PasswordHasher` | `Foundation.Access` | Secure password hashing & verification | Module 12 (Users & Auth) | **A — DIRECT REUSE** |
| `IAuditStore` / `AuditEvent` | `Foundation.Auditing` | Structured security & operation logging | Module 14 (Administration & Security) | **B — REUSE WITH ADAPTER** |
| `IObjectStorage` / `LocalObject` | `Foundation.Storage` | Binary file stream storage & validation | Module 9 (Files & Documents) | **B — REUSE WITH ADAPTER** |
| `FileValidationPolicy` | `Foundation.Storage` | Upload size & MIME restriction policy | Module 9 (Files & Documents) | **A — DIRECT REUSE** |
| `CatalogAttributeDefinition` | `Foundation.Catalog` | Dynamic custom field type definition | Module 11 (CRM Customization) | **B — REUSE WITH ADAPTER** |
| `CatalogCategory` / `CategoryTree` | `Foundation.Catalog` | Hierarchical category tree with cycle guard | Module 8 (Products & Services) | **B — REUSE WITH ADAPTER** |
| `SecureLinkService` | `Foundation.SecureLinks` | Public expiring links with usage limits | Module 5 (Forms & Lead Capture) | **B — REUSE WITH ADAPTER** |
| `QRCoderSvgGenerator` | `Foundation.SecureLinks` | Vector SVG QR Code generation | Module 5 (Forms & Lead Capture) | **A — DIRECT REUSE** |
| `ExternalApiExecutor` | `Foundation.ExternalApis` | Resilient HTTP execution & failure mapping | Module 6 (Automation), Module 13 (Integrations)| **A — DIRECT REUSE** |
| `BrazilianCnpj` | `Foundation.Registries` | CNPJ validation & normalization | Module 1 (Contacts & Organizations) | **A — DIRECT REUSE** |
| `AssistantBusinessHours` | `Foundation.Assistant` | Business hours evaluation (`IsOpenAt`) | Module 3 (Tasks), Module 4 (Communication) | **A — DIRECT REUSE** |
| `IMessageChannelClient` | `Foundation.Assistant` | Messaging channel abstraction | Module 4 (Communication) | **B — REUSE WITH ADAPTER** |
| `@foundation/kanban` | `@foundation/kanban` | Headless Kanban movement & WIP limit | Module 2 (Pipelines & Opportunities) | **A — DIRECT REUSE** |
| `@foundation/data-workspace` | `@foundation/data-workspace` | Grid datasource, selection, sorting | Module 10 (Dashboards & Grids) | **A — DIRECT REUSE** |
| `@foundation/ai` | `@foundation/ai` | OpenAI-compatible client & token tracking | Module 7 (AI) | **A — DIRECT REUSE** |
| `foundation-discovery` | `python/foundation-discovery`| Contact deduplication fuzzy matching | Module 1 (Leads & Contacts) | **C — BUILDING BLOCK** |

---

## 10. DO NOT REIMPLEMENT

Future backend implementation tasks **MUST NOT** recreate the following verified types/capabilities:

1. ❌ **`Foundation.Domain.Primitives.Money`**: Do NOT create a custom Money struct or class.
2. ❌ **`Foundation.Domain.Primitives.VersionToken`**: Do NOT write custom concurrency tokens.
3. ❌ **`Foundation.Access.Authorization.PermissionSet`**: Do NOT build custom permission matchers.
4. ❌ **`Foundation.Access.Security.Pbkdf2PasswordHasher`**: Do NOT write custom password hashing algorithms.
5. ❌ **`Foundation.Storage.Providers.LocalObjectStorage`**: Do NOT write raw `File.WriteAllBytes` logic.
6. ❌ **`Foundation.Storage.Validation.FileValidationPolicy`**: Do NOT write custom file upload validators.
7. ❌ **`Foundation.Registries.Documents.BrazilianCnpj`**: Do NOT write CNPJ regex or digit calculation.
8. ❌ **`Foundation.SecureLinks.Qr.QRCoderSvgGenerator`**: Do NOT add third-party QR code libraries.
9. ❌ **`Foundation.Assistant.Models.AssistantBusinessHours`**: Do NOT write custom business hour evaluation logic.
10. ❌ **`Foundation.Catalog.Models.CatalogAttributeDefinition`**: Do NOT model dynamic attribute types from scratch.
11. ❌ **`Foundation.Core.Utilities.SecureCodeGenerator`**: Do NOT use `System.Random` for cryptographic tokens.
12. ❌ **`Foundation.ExternalApis.Services.ExternalApiExecutor`**: Do NOT write raw `HttpClient` error handlers.

---

## 11. Security Reuse Matrix

| Security Mechanism | Verified Implementation | Required Reuse in Modules 3–14 |
|---|---|---|
| **Tenant Query Filter** | `ApplicationDbContext.OnModelCreating` (`ITenantEntity`) | Mandatory for ALL new entities (`CrmTask`, `CrmForm`, `Product`, `CrmAttachment`, etc.). |
| **Automatic Tenant Stamping** | `ApplicationDbContext.StampTenant()` | Automatic on `DbContext.SaveChangesAsync()` for all `ITenantEntity` instances. |
| **JWT Authorization** | `JwtTokenService` + `[Authorize]` | Mandatory on all new REST Controllers (except public Form submit / Webhooks). |
| **Wildcard Permissions** | `[RequirePermission("crm.*")]` | Mandatory for all new endpoints (`crm.tasks.read`, `crm.products.write`, etc.). |
| **Audit Logging** | `AuditEventListener` + `AuditEventRecord` | Automatic on `DbContext.SaveChangesAsync()` for all `AuditableEntity` mutations. |
| **Correlation ID Tracking** | `CorrelationIdMiddleware` | Automatically attached to all HTTP requests and log events. |
| **Mass-Assignment Protection** | Explicit CQRS DTOs | Mandatory use of separate Request DTOs (never expose domain entities in APIs). |
| **SSRF URL Protection** | `@foundation/web-capture.validatePublicUrl` | Mandatory for public webhooks and URL input fields. |

---

## 12. Frontend Mock → Backend Contract Gaps

Comparing the frontend prototypes (`wwwroot/app.js`) against missing backend contracts:

1. **Tasks / Calendar (`/app/tasks`, `/app/calendar`)**:
   - *Mock expects*: `GET /api/crm/tasks`, `POST /api/crm/tasks`, `PUT /api/crm/tasks/{id}/complete`.
   - *Backend state*: Missing `TasksController` and `CrmTask` entity.
2. **Inbox / Communication (`/app/inbox`, `/app/whatsapp`, `/app/email`)**:
   - *Mock expects*: `GET /api/crm/communication/messages`, `POST /api/crm/communication/send`.
   - *Backend state*: Missing `CommunicationController` and `CommunicationMessage` entity.
3. **Forms (`/app/forms`)**:
   - *Mock expects*: `GET /api/crm/forms`, `POST /api/crm/forms`, `POST /api/public/forms/{token}/submit`.
   - *Backend state*: Missing `FormsController` and `CrmForm` entity.
4. **Automation (`/app/automation`)**:
   - *Mock expects*: `GET /api/crm/automation/rules`, `POST /api/crm/automation/rules`.
   - *Backend state*: Missing Outbox Processor and `AutomationRule` entity.
5. **Products (`/app/products`)**:
   - *Mock expects*: `GET /api/crm/products`, `POST /api/crm/products`.
   - *Backend state*: Missing `ProductsController` and `Product` entity.
6. **Files (`/app/files`)**:
   - *Mock expects*: `GET /api/crm/files`, `POST /api/crm/files/upload`.
   - *Backend state*: Missing `FilesController` and `CrmAttachment` entity.
7. **Custom Fields (`/app/custom-fields`)**:
   - *Mock expects*: `GET /api/crm/custom-fields`, `POST /api/crm/custom-fields`.
   - *Backend state*: Missing `CustomFieldsController` and JSONB property mapping.
8. **Team (`/app/team`)**:
   - *Mock expects*: `GET /api/crm/team/collaborators`, `POST /api/crm/team/invite`.
   - *Backend state*: Missing `TeamController` and Invite Command.

---

## 13. Module Dependency Graph

```
[Module 12: Users, Teams & Auth] ──> [Module 14: Administration & Security]
            │
            ▼
[Module 1: Leads & Contacts] ──────> [Module 8: Products & Services]
            │                                     │
            ▼                                     ▼
[Module 2: Pipelines & Opps] <────────────────────┘
            │
            ├───────────────────────┬───────────────────────┐
            ▼                       ▼                       ▼
[Module 3: Calendar & Tasks]  [Module 9: Files]    [Module 11: Custom Fields]
            │                       │                       │
            ▼                       │                       │
[Module 4: Communication] <─────────┼───────────────────────┘
            │                       │
            ▼                       ▼
[Module 5: Forms & Capture]   [Module 13: Integrations]
            │                       │
            └───────────┬───────────┘
                        ▼
            [Module 6: Automation (Outbox)]
                        │
                        ├───────────────────────┐
                        ▼                       ▼
            [Module 10: Reporting]     [Module 7: AI]
```

---

## 14. MVP Scope Across All 14 Modules

1. **Module 1 (Leads & Contacts)**: Already V1 Operational.
2. **Module 2 (Pipelines & Opps)**: Already V1 Operational.
3. **Module 3 (Calendar & Tasks)**: `CrmTask` entity + CRUD API + Overdue/Pending CQRS Queries.
4. **Module 4 (Communication)**: `CommunicationMessage` entity + Inbox Query + Provider-independent Send Message Command.
5. **Module 5 (Forms & Capture)**: `CrmForm` entity + Public Submit Endpoint mapping submissions to `Lead` creation via `SecureLinkService`.
6. **Module 6 (Automation)**: Transactional `OutboxMessage` table + Background Worker dispatching POST webhooks to n8n.
7. **Module 7 (AI)**: Server-side Gemini/OpenAI bridge + Lead Summary & Reply Suggestion endpoints with tenant rate limits.
8. **Module 8 (Products & Services)**: `Product` entity + Products CRUD API + Opportunity Line Items association.
9. **Module 9 (Files & Documents)**: `CrmAttachment` entity + `LocalObjectStorage` bridge + Upload/Download REST APIs with MIME checks.
10. **Module 10 (Dashboards & Reporting)**: Aggregated Read-Model Queries (Win Rate, Pipeline Value, Source Conversion).
11. **Module 11 (CRM Customization)**: `CustomFieldDefinition` entity + JSONB property dictionary on `Lead`/`Opportunity`.
12. **Module 12 (Users & Teams)**: `Team` entity + User Invite Endpoint + Collaborator Directory API.
13. **Module 13 (Integrations)**: `IntegrationConnection` entity + Generic Inbound Webhook Receiver Endpoint.
14. **Module 14 (Administration & Security)**: Audit Log Query API + Tenant Settings endpoint.

---

## 15. V1 Scope Across All 14 Modules

1. **Module 1**: Batch CSV import/export worker, Contact deduplication service (`foundation-discovery`).
2. **Module 2**: Multi-currency exchange rate conversion worker (`Foundation.ExchangeRates`).
3. **Module 3**: Google Calendar / Outlook OAuth sync, Recurrence rules engine (RRULE).
4. **Module 4**: Evolution API WhatsApp webhook receiver, SMTP/Resend Email dispatch worker, Human handoff state machine.
5. **Module 5**: Visual schema form builder API, Embeddable JS form widget, QR code generation endpoint.
6. **Module 6**: In-app Trigger-Condition-Action evaluator, Execution history log, Idempotency retries.
7. **Module 7**: Automated Lead Scoring worker, CRM Context Injection engine, Autonomous Agent actions.
8. **Module 8**: Hierarchical product categories (`CategoryTree`), Product variants, Price Books.
9. **Module 9**: Cloud Storage Adapters (S3/GCS), Presigned temporary download URLs, File versioning (`@foundation/versioning`).
10. **Module 10**: Custom Report Builder API, Scheduled email reports, Export to CSV/PDF.
11. **Module 11**: Field-level permissions, Custom View preferences per user (`ColumnPreference`).
12. **Module 12**: Custom Role Creator UI, Department/Territory hierarchies.
13. **Module 13**: OAuth2 authorization code flow manager for external apps, Health pingers.
14. **Module 14**: IP Whitelisting enforcement, Admin session revocation panel.

---

## 16. Rapid Implementation Risks

### Blockers (Must Address During MVP Implementation)
1. **Tenant Isolation Gaps**: Every new entity MUST inherit from `ITenantEntity` or `TenantAuditableEntity` to ensure Global Query Filtering.
2. **Outbox Transactionality**: Webhook dispatch MUST write to `OutboxMessage` table within the DB transaction to avoid ghost events.

### Important (Address Before V1 Release)
1. **File Upload Path Traversal**: `LocalObjectStorage` MUST be configured with strict root directory constraints and `FileValidationPolicy`.
2. **Secret Storage**: Webhook tokens and Integration API keys MUST be encrypted at rest using AES-256.

### Later Hardening
1. **Public Form Rate Limiting**: Add IP rate limiting on `POST /api/public/forms/{token}/submit` to prevent spam submissions.
2. **AI Cost Control**: Enforce `LimitedAiProvider` daily quotas per tenant to prevent LLM bill spikes.

---

## 17. Recommended Backend Implementation Order

1. **Phase A (Core Operations Expansion)**:
   - Module 3 (Calendar & Tasks)
   - Module 8 (Products & Services)
   - Module 9 (Files & Documents)
2. **Phase B (Customization & Collaboration)**:
   - Module 11 (CRM Customization)
   - Module 12 (Teams & Invites)
3. **Phase C (Captures & Integrations)**:
   - Module 5 (Forms & Lead Capture)
   - Module 13 (Integrations & Webhooks)
4. **Phase D (Communication & Automation)**:
   - Module 4 (Communication & Inbox)
   - Module 6 (Automation & Outbox Worker)
5. **Phase E (Intelligence & Analytics)**:
   - Module 10 (Dashboards & Reporting)
   - Module 7 (AI & Summaries)

---

## 18. Final Implementation Checklist (All 14 Modules)

- [x] **Module 1 (Leads & Contacts)**: V1 Complete.
- [x] **Module 2 (Pipelines & Opps)**: V1 Complete.
- [ ] **Module 3 (Calendar & Tasks)**: Create `CrmTask` entity, CQRS use cases, `TasksController`.
- [ ] **Module 4 (Communication)**: Create `CommunicationMessage` entity, Inbox Query, `CommunicationController`.
- [ ] **Module 5 (Forms & Capture)**: Create `CrmForm` entity, Public Submit API, integrate `SecureLinkService`.
- [ ] **Module 6 (Automation)**: Create `OutboxMessage` table, Outbox Background Worker, n8n Dispatcher.
- [ ] **Module 7 (AI)**: Register `AiCompletionService`, create AI Proxy Controller, implement Lead Summaries.
- [ ] **Module 8 (Products & Services)**: Create `Product` entity, `OpportunityItem` association, `ProductsController`.
- [ ] **Module 9 (Files & Documents)**: Create `CrmAttachment` entity, register `LocalObjectStorage`, `FilesController`.
- [ ] **Module 10 (Reporting)**: Implement `GetSalesAnalyticsQuery`, `GetFunnelMetricsQuery`, Reports API.
- [ ] **Module 11 (Customization)**: Create `CustomFieldDefinition` entity, JSONB property dictionary, CustomFields API.
- [ ] **Module 12 (Users & Teams)**: Create `Team` entity, Invite Endpoint, `TeamController`.
- [ ] **Module 13 (Integrations)**: Create `IntegrationConnection` entity, Public Webhook Receiver API.
- [x] **Module 14 (Administration & Security)**: V1 Complete (Audit & Auth ready; add Tenant Settings API).

