# M2K SaaS Security & Access Control

> **Status:** Authoritative security standards & access control rules.
> **Audience:** AI agents and human engineers implementing authentication, authorization, endpoints, or data models.
> **Scope:** Multi-tenant boundaries, RBAC, company scoping, parameter tamper-proofing, sensitive operations, and auditability.

---

## 1. Purpose

This document defines the security architecture of M2K SaaS. It establishes non-negotiable authorization rules, data isolation boundaries, and safe coding standards to prevent IDOR, privilege escalation, cross-tenant data leaks, and unauthorized state tampering.

---

## 2. Backend as Authoritative Security Authority

- **Backend Enforcement:** The backend ASP.NET Core API is the sole authority for security, identity, tenancy, and permission enforcement.
- **Frontend Untrusted:** The frontend UI is purely representational. Hiding buttons, links, or navigation items in React does NOT provide security. Every mutation and query MUST be guarded on the backend.
- **Public API Protection:** All controllers and endpoints MUST be explicitly protected with `[Authorize]` or specific policies (`[Authorize(Policy = PermissionCodes....)]`), unless intentionally open (e.g., authentication login, health checks).

---

## 3. Tenancy & Company Scoping

M2K SaaS enforces strict two-tier isolation:

1. **Tenant Boundary (`TenantId`):**
   - Every tenant-scoped entity MUST include `TenantId`.
   - EF Core Global Query Filters (`HasQueryFilter(x => CurrentTenantId == null || x.TenantId == CurrentTenantId)`) MUST be configured in `M2KDbContext`.
   - Cross-tenant queries or mutations MUST fail immediately.

2. **Company Boundary (`CompanyId`):**
   - Company resources (e.g., financial accounts, catalog items, purchase orders, documents, categories) MUST be partitioned by `CompanyId`.
   - Requests targeting company resources MUST validate that the calling user has active membership (`CompanyMembership`) and valid permissions in that specific company.
   - Cross-company reference validation: services MUST verify that all foreign keys (e.g., `FinancialCategoryId`, `PaymentMethodId`, `SupplierOfferingId`) belong to the authorized `CompanyId` or are marked globally accessible.

---

## 4. RBAC & Granular Permissions

- **System Roles:**
  - `SuperAdmin`: System-wide governance; manages tenants, global companies, and top-level user provisioning.
  - `Admin`: Company administrator; manages company-specific users, roles, and settings.
  - `Operator`: Operational staff restricted to designated company permissions.
- **Granular Permissions (`PermissionCodes`):**
  - Fine-grained permission codes (e.g., `finance.read`, `finance.manage`, `catalog.manage`, `documents.manage`) MUST guard business operations via `IPermissionEvaluator` and ASP.NET Core Authorization Policies.
  - **Explicit Overrides (`CompanyMembershipPermission`):** Allows explicit `Allow` or `Deny` overrides at the individual membership level, evaluated alongside role permissions.

---

## 5. Input Validation & Mass-Assignment Prevention

- **Explicit DTOs / Request Records:** Entities MUST NEVER be bound directly from HTTP inputs (`[FromBody]`, `[FromForm]`).
- **Strict Allowlisting:** API request DTOs MUST declare only intended fields.
- **Identifier Protection:** Critical identifiers (`TenantId`, `CompanyId`, `CreatedByUserId`, `FiscalHistoryStartedAt`) MUST NOT be modifiable via generic update payloads. They are set server-side from authenticated context.

---

## 6. Sensitive Operations & Irreversibility

- **Financial & Fiscal Immutability:** Once an operation is confirmed or posted to finance, critical financial values (amounts, settled items, applied rates) MUST NOT be mutated in place. Reversals or adjustments require explicit offsetting records (`AccountMovement` with `Kind = Reversal`).
- **Fiscal History Marker (`FiscalHistoryStartedAt`):**
  - Once established, `FiscalHistoryStartedAt` MUST NOT be cleared or set to null.
  - Physical hard-delete of a company is FORBIDDEN once financial or fiscal records exist.

---

## 7. Audit Logging

- **Audit Trail (`AuditEvent`):** All significant lifecycle events (company creation/updates, status changes, financial postings, purchase order approvals/cancellations, permission grants) MUST record an audit entry.
- **Actor Attribution:** Audit records MUST capture the authenticated user ID (`ICurrentUserContext.UserId`), tenant ID, target entity type, entity ID, action name, and relevant changes.

---

## 8. Secrets, Credentials & External Integrations

- **Secrets Management:** Database passwords, API tokens, and signing keys MUST NOT be hardcoded in source files. They are provided via environment variables (`.env`, Docker secrets, or configuration providers).
- **External Trust Boundary:** External data (e.g., CNPJ lookups, FX rate APIs, bank responses) MUST be sanitized and validated before entering domain models. External failures MUST fail securely without leaking internal infrastructure details.

---

## 9. Related Rules

- Constitution & Invariants: `.ai/rules/M2K SaaS-core.md`
- Architecture & Layers: `.ai/rules/architecture.md`
- Agent Guidelines: `.ai/rules/agent-efficiency.md`
- Testing Standards: `.ai/rules/testing.md`

