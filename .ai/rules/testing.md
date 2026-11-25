# M2K SaaS Testing Standards & Validation Strategy

> **Status:** Risk-based validation & testing standards.
> **Audience:** AI agents and human developers writing unit, integration, and UI tests.
> **Scope:** Test level classification, browser validation, assertion standards, and blast-radius management.

---

## 1. Purpose

This document defines M2K SaaS's risk-based validation strategy. It ensures rigorous verification of business invariants, real browser behavioral checks, and regression safety without incurring wasteful, repetitive full-suite runs for minor localized edits.

---

## 2. Risk-Based Validation Levels

Validation effort MUST be proportional to the blast radius of the change:

```text
Level 1 (Focused) -> Level 2 (Module Regression) -> Level 3 (Broad Integration) -> Level 4 (Release)
```

### Level 1 â€” Focused Validation
- **Scope:** Localized bug fixes, single endpoint changes, specific domain method edits, or isolated UI component updates.
- **Action:**
  - Backend: Run only the specific test class or method (`dotnet test --filter FullyQualifiedName~...`).
  - Frontend: Run typecheck / targeted unit test (`npm test -- <file>`) and real browser check when browser tools are available.
- **When to use:** Default for localized feature edits.

### Level 2 â€” Module Regression
- **Scope:** Changes affecting an entire domain aggregate (e.g., `Purchasing`, `Finance`, `Catalog`, `Pricing`), cross-service calls within a module, or shared UI hooks.
- **Action:** Execute all test fixtures for the affected domain module (e.g., `dotnet test --filter FullyQualifiedName~Purchasing`).

### Level 3 â€” Broad Integration
- **Scope:** Changes to shared persistence (`M2KDbContext`), global query filters (`TenantId`), identity/authorization core, database migrations, or cross-module workflows (e.g., Purchase Order posting to Finance).
- **Action:** Run the complete backend integration test suite (`dotnet test M2K n8n Saas.sln`) and frontend build check (`npm run build`).

### Level 4 â€” Release Validation
- **Scope:** Preparing a validated `develop` branch for promotion to `main` or production deployment.
- **Action:** Full clean build, complete test suite execution, migration verification, and end-to-end smoke checks.

---

## 3. Real Browser Validation for Frontend Changes

- When an agent environment supports real browser capabilities (e.g., Chrome DevTools, Playwright, or browser tooling), agents SHOULD validate visual layouts, responsive reflows, modal portal renders, and interactive flows directly in the browser.
- **Agent Browser Validation vs. Human Validation:** Browser validation by an AI agent proves that code behaves as expected in the tested environment; it **does NOT replace** the human developer's manual validation step on `develop`.

---

## 4. Testing Principles & Guidelines

1. **Test Invariants, Not Implementation Trivia:**
   - Focus tests on state transitions, validation errors, calculations, authorization boundaries, and tenant isolation.
   - Do NOT test private implementation details or trivial property getters/setters.

2. **Regression Coverage for Bugs:**
   - Every fixed bug SHOULD include a regression test reproducing the original defect and verifying the fix.

3. **Database & Migration Tests:**
   - Tests exercising EF Core queries with complex filtering or raw SQL MUST run against PostgreSQL (using Testcontainers or local test DB) to ensure dialect and index compatibility.
   - Schema changes MUST verify that migrations apply cleanly from empty state.

4. **Multi-Tenancy & Authorization Invariants:**
   - New endpoints MUST have tests verifying that unauthorized roles are rejected (`403 Forbidden` or `401 Unauthorized`).
   - Cross-tenant data isolation MUST be verified (Tenant A cannot see Tenant B's data).

5. **No Meaningless "Count-Padding" Tests:**
   - Write tests that provide genuine assertion coverage. Avoid writing tautological tests merely to increase test counts.

6. **Report Skipped Validation:**
   - If any standard validation level was intentionally skipped during a task (e.g., due to local environment constraints), report it explicitly in the final delivery report.

7. **Lifecycle Validation & Definition of Done for Integrations:**
   - **No Static Mocks as Proof of Readiness:** Mocks that only test happy-path data structures do NOT prove that an external integration works.
   - **Ephemeral Resource Handling:** Integrations with transient data (e.g., QR codes, short-lived tokens, webhooks, session polling) MUST account for token expiration, rotation, and lifecycle state changes in both backend and frontend.
   - **Autonomous Verification Mindset:** An integration is NOT complete until the full lifecycle (creation, auto-refresh, polling expiration, teardown, and fallback) is verified end-to-end to prevent dead states for the end user.

---

## 5. Related Rules

- Constitution: `.ai/rules/M2K SaaS-core.md`
- Architecture: `.ai/rules/architecture.md`
- Agent Efficiency: `.ai/rules/agent-efficiency.md`
- Git Workflow: `.ai/rules/git-workflow.md`

