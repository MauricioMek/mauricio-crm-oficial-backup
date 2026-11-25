# Skill: Backend Domain Feature

> **Role:** Implementation procedure for backend capabilities involving domain models, business logic, and API endpoints.
> **Scope:** ASP.NET Core C#, EF Core persistence, domain aggregates, and application services.

---

## 1. Purpose

Guide the development of backend domain features ensuring clean layer separation, pure business invariants, strong multi-tenant security, optimistic concurrency, and direct EF Core persistence without leaky repository abstractions.

---

## 2. When to Use

- Adding or modifying business logic, state machines, or domain entities in C#.
- Creating new API endpoints, controllers, and application services.
- Implementing financial, purchasing, pricing, stock, catalog, or identity backend capabilities.

---

## 3. Required Context

- Architecture: `.ai/rules/architecture.md`
- Security & Tenancy: `.ai/rules/security.md`
- Financial Domain (if financial): `.ai/rules/financial-domain.md`
- Documents & Fiscal (if fiscal/documents): `.ai/rules/documents-fiscal-boundary.md`
- Testing Standards: `.ai/rules/testing.md`

---

## 4. Procedure

1. **Identify Owning Domain & Aggregates:**
   - Locate the target domain module (`Companies`, `Purchasing`, `Pricing`, `Finance`, `Catalog`, `Stock`, `Documents`).
   - Check existing entities before creating new ones.
2. **Implement Domain Logic (`Domain/`):**
   - Encapsulate invariants in pure entities or value objects.
   - Use constructor validation and guarded state transitions (e.g., `Approve()`, `Confirm()`, `Cancel()`).
   - Use deterministic calculations with appropriate decimal precision.
   - Add a concurrency token (`Guid Version { get; private set; }`) if the entity undergoes concurrent mutations.
3. **Define Application Contracts (`Application/`):**
   - Create explicit request and response records/DTOs.
   - Define service interfaces returning typed results (e.g., `Result<T>`).
4. **Implement Service & Persistence (`Infrastructure/`):**
   - Implement application service interfaces using `M2KDbContext` directly.
   - Enforce tenant and company isolation via `TenantId` and `CompanyId` checks.
   - Wrap multi-entity state updates in an explicit transaction (`BeginTransactionAsync`).
   - Handle optimistic concurrency collisions (`DbUpdateConcurrencyException`).
   - Add audit logging (`db.AuditEvents.Add(...)`) for significant mutations.
5. **Configure EF Core & Database Mapping (`M2KDbContext.cs`):**
   - Configure table names, keys, precision, check constraints, foreign keys, and indexes.
   - If schema changed, generate migration per `.ai/skills/database-migration/SKILL.md`.
6. **Expose Controller Endpoints (`Controllers/`):**
   - Expose thin controllers applying authorization policies (`[Authorize(Policy = PermissionCodes....)]`).
   - Map domain/application results to standard HTTP status codes (`200`, `201`, `400`, `403`, `404`, `409`).
7. **Focused Validation:**
   - Run Level 1 focused unit/integration tests (`dotnet test --filter FullyQualifiedName~...`).
   - Verify unauthorized access is blocked (`403 Forbidden`).

---

## 5. Stop Conditions

- Requires breaking changes to existing applied database migrations.
- Requires weakening tenant isolation or security policies.

---

## 6. Expected Output

- Clean C# domain and application service implementation.
- EF Core mappings configured in `M2KDbContext`.
- Thin API controller with policy-based authorization and explicit DTOs.
- Passing unit and integration tests for new business invariants.

