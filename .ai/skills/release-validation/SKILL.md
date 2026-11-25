# Skill: Release Validation

> **Role:** Procedure for validating release candidates and preparing integrated `develop` branches for human approval.
> **Scope:** Full-stack integration validation, migration chain checks, and release readiness reporting.

---

## 1. Purpose

Guide the comprehensive validation of M2K SaaS before promoting changes to `main` or deploying. This skill evaluates readiness; **it DOES NOT grant automatic permission to merge to `main` or deploy.**

---

## 2. When to Use

- Validating `develop` after integrating major feature sets or fixes.
- Preparing a release candidate for user acceptance and production deployment review.

---

## 3. Required Context

- Git Workflow: `.ai/rules/git-workflow.md`
- Testing Standards: `.ai/rules/testing.md`
- Security Standards: `.ai/rules/security.md`

---

## 4. Procedure

1. **Verify Integration & Migration State:**
   - Verify `develop` is up to date and all feature branches are cleanly integrated.
   - Inspect migration history to ensure schema migrations form a linear, non-conflicting chain.
2. **Backend Release Validation (Level 3/4):**
   - Clean build of the complete solution:
     ```powershell
     dotnet build M2K n8n Saas.sln --configuration Release
     ```
   - Execute full test suite:
     ```powershell
     dotnet test M2K n8n Saas.sln --configuration Release
     ```
3. **Frontend Release Validation:**
   - Run typecheck and production build:
     ```powershell
     cd frontend
     npm run build
     npm run test:sites
     ```
4. **Configuration & Health Check Inspection:**
   - Verify required environment configurations (`.env.example`, `.env.production.example`).
   - Check endpoint registration and `/health` probe configuration.
5. **Review Open Risks & Unresolved Findings:**
   - Review any deferred findings or open security warnings.
6. **Generate Release Readiness Report:**
   - Produce a structured readiness report.
   - Explicitly note: **"Promotion to main and deployment require explicit user approval."**

---

## 5. Non-Negotiable Invariants

- **NEVER** automatically merge `develop` into `main` as part of this skill.
- **NEVER** trigger production deployment or run destructive production scripts automatically.
- **ISOLATED GREEN != INTEGRATED GREEN:** Always validate against the integrated `develop` branch.

---

## 6. Expected Output

- Structured Release Readiness Report summarizing:
  - Solution build status (.NET & Frontend).
  - Test suite results (total passed/failed/skipped).
  - Migration chain status.
  - Open risks and security posture.
  - Final readiness recommendation for human review.

