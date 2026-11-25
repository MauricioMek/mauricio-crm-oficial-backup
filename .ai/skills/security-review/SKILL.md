# Skill: Security Review

> **Role:** Audit and assessment procedure for reviewing security, authorization, tenancy, and data isolation.
> **Scope:** ASP.NET Core controllers, EF Core persistence, Identity RBAC, and public API surfaces.

---

## 1. Purpose

Provide a structured, evidence-based security auditing procedure for M2K SaaS. This is an **AUDIT-ONLY** skill by default; agents MUST NOT modify code unless explicitly authorized.

---

## 2. When to Use

- Performing security audits on new or existing modules.
- Validating authorization, multi-tenant boundaries, or IDOR/BOLA protection before releases.
- Reviewing sensitive financial, fiscal, or identity capabilities.

---

## 3. Required Context

- Security Rules: `.ai/rules/security.md`
- Architecture Standards: `.ai/rules/architecture.md`
- Constitution & Tenancy: `.ai/rules/M2K SaaS-core.md`

---

## 4. Audit Checklist & Procedure

Inspect the target codebase for:

1. **Authentication & Authorization Gates:**
   - Are endpoints protected with `[Authorize]` or policy attributes (`[Authorize(Policy = PermissionCodes....)]`)?
   - Is least privilege enforced across `SuperAdmin`, `Admin`, and `Operator` roles?
2. **Multi-Tenant Isolation (`TenantId`):**
   - Are entities covered by EF Core global query filters for `CurrentTenantId`?
   - Are tenant identifiers bound server-side rather than accepted blindly from client request bodies?
3. **Company Scoping & IDOR / BOLA Prevention:**
   - Does the service verify that the calling user has active membership in the target `CompanyId`?
   - Are foreign key references (`CategoryId`, `SupplierId`, `PaymentMethodId`, `CatalogItemId`) validated to belong to the caller's authorized company?
4. **Input Validation & Mass-Assignment:**
   - Are explicit request DTOs/records used instead of binding entities directly?
   - Are system properties (`Id`, `TenantId`, `CreatedAt`, `Version`, `FiscalHistoryStartedAt`) shielded from client modification?
5. **State Transition & Financial Integrity:**
   - Are state transitions (e.g. `Draft -> Confirmed`) guarded server-side against unauthorized calls?
   - Are financial postings and settlements guarded against duplicate execution (idempotency)?
6. **Auditability & Sensitive Operations:**
   - Are critical operations recording audit records (`AuditEvent`) with actor attribution?
7. **Secrets & External Trust:**
   - Are credentials, connection strings, and tokens absent from source code?
   - Is external data (e.g., CNPJ lookups, FX rates) sanitized before persistence?

---

## 5. Finding Classification & Report Format

Findings MUST be grounded in actual code evidence and categorized by severity:

- **Critical:** Direct cross-tenant data leak, unauthenticated remote execution, or arbitrary financial balance modification.
- **High:** IDOR/BOLA allowing cross-company data access or missing authorization on destructive actions.
- **Medium:** Missing audit logging on state mutations, mass-assignment vulnerability without immediate privilege escalation.
- **Low:** Inconsistent error status codes or informational leaks.

### Report Structure:
For each finding, output:
- **Title & Severity:** `[Severity] Title`
- **Affected Boundary / File:** `[File path / Symbol]`
- **Evidence:** Code excerpt or logic trace showing the issue.
- **Impact:** What an attacker or unauthorized user could achieve.
- **Recommended Remediation:** Concrete fix proposal.

---

## 6. Stop Conditions

- Do NOT execute code modifications, refactorings, or database updates during a Security Review task unless explicitly authorized by the user.

