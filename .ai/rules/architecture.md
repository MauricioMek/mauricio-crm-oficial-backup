# M2K SaaS Architecture

> **Status:** Authoritative architecture standards & engineering guidelines.
> **Audience:** AI agents and human engineers implementing backend, frontend, or integration capabilities.
> **Scope:** Layering, invariants, persistence, contracts, concurrency, and service boundaries.

---

## 1. Purpose

This document defines how code in M2K SaaS MUST be architected, structured, and bounded. It translates the constitutional principles of `m2k-core.md` into concrete, enforceable software engineering patterns.

---

## 2. Architectural Model & Layer Responsibilities

M2K SaaS adheres to clean separation of concerns within a modular ASP.NET Core solution.

```text
[ API / Controllers / Endpoints ]
       â”‚                â”‚
       â–¼                â–¼
[ Application Layer ]   [ Infrastructure (EF Core, Identity, PostgreSQL, External I/O) ]
       â”‚                â”‚
       â””â”€â”€â”€â”€â”€â”€â–º [ Domain (Pure Business Logic, Invariants, Entities) ]
```

### Layer Responsibilities

1. **Domain (`Domain/`):**
   - Pure domain entities, value objects, domain events, domain-level validations, and state transition invariants.
   - MUST NOT depend on EF Core, ASP.NET Core, HTTP abstractions, or infrastructure libraries.
   - Rich domain model: state transitions, totals calculation, and invariant guards MUST be encapsulated in entities and domain records (e.g., `FinancialOperation.Confirm()`, `PurchaseOrder.Approve()`).

2. **Application (`Application/`):**
   - Service interfaces, use cases, business orchestrations, DTO contracts, and contextual abstractions (`ICurrentUserContext`, `ICurrentCompanyContext`, `ICurrentTenantContext`).
   - Coordinates domain entities, enforces company/tenant validation, and specifies transactional boundary interfaces.
   - Contains no direct database or I/O implementations.

3. **Infrastructure (`Infrastructure/`):**
   - Implements application interfaces, EF Core DbContext (`M2KDbContext`), entity mappings, Identity stores, migrations, and external service clients.
   - Handles transactions, optimistic concurrency checks, and persistence plumbing.

4. **API / Controllers (`Controllers/`, `Api/`):**
   - HTTP routing, API request validation, model binding, policy-based authorization enforcement (`Authorize(Policy = ...)`), HTTP status codes, and audit trail dispatching.
   - Controllers MUST remain thin, delegating business orchestration to application services or domain aggregates.

5. **Frontend Boundary (`frontend/`):**
   - Single-Page Application (SPA) consuming the backend JSON API.
   - Backend is authoritative: the frontend MUST treat its state as representational and MUST NOT replicate or assume authoritative execution of business rules, permissions, or calculations.

---

## 3. Dependency Direction

Dependencies MUST point inward toward the Domain:

- `API` depends on `Application`, `Infrastructure`, and `Domain`.
- `Infrastructure` depends on `Application` and `Domain`.
- `Application` depends on `Domain`.
- `Domain` depends on NOTHING external.

Circular dependencies between namespaces or layers MUST NOT be introduced.

---

## 4. Domain Rules & Invariant Placement

- **Encapsulated Invariants:** Business rules that protect the consistency of an aggregate MUST live inside the Domain entity.
- **Factory/Constructor Validation:** Entities MUST validate required parameters and format constraints upon instantiation and mutation.
- **State Machine Transitions:** Status transitions (e.g., `Draft -> Confirmed -> Cancelled`) MUST be guarded by domain methods that throw descriptive exceptions when transitions are illegal.
- - **Pure Calculations:** Calculations that represent M2K SaaS-owned business invariants SHOULD be deterministic and centralized in domain logic or dedicated domain services. Regulatory or external-source calculations MAY depend on bounded external engines/providers, but their results MUST enter M2K SaaS through explicit validated contracts.

---

## 5. Application & API Contracts

- **Explicit DTOs:** Every API endpoint MUST declare explicit request and response DTOs/records. Domain entities MUST NOT be exposed directly as API contracts.
- **Result Pattern:** Application services SHOULD return explicit typed result objects (e.g., `OperationResult<T>`) indicating success, errors, missing requirements, or validation codes rather than throwing control-flow exceptions.
- **Consistent Error Codes:** Operational rejections MUST return machine-readable error codes (e.g., `TENANT_ACCESS_DENIED`, `INVALID_STATUS_TRANSITION`) alongside user-facing messages.

---

## 6. Persistence & EF Core Conventions

- **DbContext as Unit of Work:** `M2KDbContext` manages transactions and change tracking.
- **Direct Entity Queries:** M2K SaaS uses EF Core LINQ queries directly within application services and infrastructure repositories without gratuitous, leaky repository abstractions over `DbSet<T>`.
- **Global Query Filters:** Multi-tenancy isolation (`TenantId`) MUST be enforced via EF Core global query filters on all tenant-scoped entities.
- **Relationship Deletion:**
  - Delete behavior MUST be chosen according to ownership and historical-integrity semantics.
  - Pure dependent/setup records MAY use cascade when their lifecycle is strictly owned by the parent.
  - Historical, transactional, financial, fiscal, or independently meaningful records MUST NOT be silently destroyed through cascading deletion.
  - Existing relationship semantics MUST be inspected before changing delete behavior.
- **Migrations:**
  - Migrations MUST be committed as part of the feature introducing schema changes.
  - Applied migrations MUST NOT be destructively edited; schema evolution MUST be forward-only.

---

## 7. Transactions & Concurrency

- **Atomic Transactions:** Multi-entity state transitions (e.g., converting a lead into an opportunity, moving pipeline stages, or enqueueing outbox messages) MUST execute within an explicit database transaction (`BeginTransactionAsync`).
- **Optimistic Concurrency:** Entities subject to concurrent edits or state transitions (e.g., `PurchaseOrder`, `FinancialOperation`, `FinancialAccount`, `PriceList`) MUST maintain a concurrency token (`Guid Version` or `FiscalHistoryVersion`) configured with `.IsConcurrencyToken().ValueGeneratedNever()`.
- **Concurrency Conflicts:** Mutation operations MUST accept the caller's known `Version` and return `409 Conflict` (`DbUpdateConcurrencyException`) when version mismatch occurs.

---

## 8. Idempotency

- Idempotency semantics MUST be explicit per operation.
- Repeated requests MUST NOT duplicate side effects.
- Depending on the domain contract, a repeated request MAY return the existing result or a deterministic domain rejection.
---

## 9. Historical Data vs. Mutable Master Data

- **Master Data:** Operational entities (Products, Customers, Suppliers, Price Lists) evolve over time.
- **Historical Snapshots:** Transactional and financial documents (Deals, Closed Opportunities, Outbox Messages, Form Submissions) MUST capture immutable snapshots of prices, counterparty names, tax numbers, and exchange rates at the moment of execution.
- Transaction records MUST NOT rely on live joins to mutable master data for historical amounts or applied terms.

---

## 10. Reuse Before Rebuild

Before creating new abstractions, entities, services, or infrastructure tables, agents MUST:

1. Inspect the existing domain model and application services.
2. Verify whether a compatible capability already exists (e.g., `CommercialParty`, `FinancialOperation`, `EffectiveExchangeRate`, `CompanyCapability`).
3. Extend or integrate with existing patterns rather than creating parallel or competing concepts.

---

## 11. Modular Domain Boundaries

- Domain modules (e.g., `Companies`, `Identity`, `Catalog`, `Pricing`, `Purchasing`, `Finance`, `Documents`, `Auditing`) MUST maintain distinct boundaries.
- Cross-module interactions SHOULD occur via explicit application interfaces, domain IDs, or neutral shared contracts (e.g., `CommercialPartyId`, `FinancialOperationId`).
- Avoid monolithic cross-domain services that bypass aggregate boundaries.

---

## 12. External Integrations

- Third-party APIs (CNPJ/RUC query services, exchange rate providers, banking or tax services) MUST be encapsulated behind bounded application interfaces (`ICnpjLookupService`, `IExchangeRateService`).
- Infrastructure implementations MUST handle network failures, timeouts, rate limits, and fallback strategies gracefully.
- External integration payloads MUST be mapped to internal domain records before entering core application logic.

---

## 13. Python Engine Boundary

When the supplementary Python Engine is used for specialized processing:

- **Authoritative Boundary:** ASP.NET Core remains strictly authoritative for authentication, authorization, Tenancy, CompanyScope, validation, persistence, and audit.
- **Bounded Computation:** The Python Engine MUST be treated as an isolated computational or parsing worker.
- The Python Engine MUST NOT possess direct access to production database credentials or bypass ASP.NET Core authorization gates.

---

## 14. Avoiding Premature Abstraction

- Write clear, direct, idiomatic C# and TypeScript code.
- DO NOT introduce generalized frameworks, reflection-heavy pipelines, or multi-layered indirection for hypothetical future requirements.
- Extract reusable abstractions only when there is concrete evidence across multiple implemented features.

---

## 15. Related Rules

For specialized policies, refer to:

- Constitution & Invariants: `.ai/rules/m2k-core.md`
- Security & RBAC: `.ai/rules/security.md`
- Git & Development Workflow: `.ai/rules/git-workflow.md`
- Testing Standards: `.ai/rules/testing.md`
- Frontend Design System: `.ai/rules/frontend-design-system.md`
- Financial Domain & Ledger: `.ai/rules/financial-domain.md`
- Fiscal & Document Boundaries: `.ai/rules/documents-fiscal-boundary.md`
- Agent Efficiency: `.ai/rules/agent-efficiency.md`


