# Skill: Bug Fix

> **Role:** Procedure for diagnosing, reproducing, and fixing defects across backend, frontend, and persistence layers.
> **Scope:** Bug triage, root cause analysis, targeted fixes, and regression test coverage.

---

## 1. Purpose

Guide the diagnosis and resolution of defects, ensuring fixes are implemented at the true authoritative boundary rather than applying superficial, fragile workarounds.

---

## 2. When to Use

- Resolving runtime exceptions, API errors, broken UI interactions, incorrect calculations, or query failures.
- Fixing regression defects reported during validation.

---

## 3. Required Context

- Operational Efficiency: `.ai/rules/agent-efficiency.md`
- Architecture Standards: `.ai/rules/architecture.md`
- Testing Standards: `.ai/rules/testing.md`
- Git Workflow: `.ai/rules/git-workflow.md`

---

## 4. Procedure

1. **Trace & Locate Owning Boundary:**
   ```text
   Symptom -> Trace Execution -> Identify Owning Layer -> Locate Root Cause
   ```
   - Do NOT assume the visible failing component is where the defect lives.
   - Investigate possible owning layers:
     - **Frontend Component:** Missing null check, unhandled promise, state desync.
     - **Shared UI Primitive:** Scoping bug (e.g. portal outside `.cz`), overlay focus trap.
     - **API Contract:** Serialization mismatch, missing DTO property, wrong HTTP status.
     - **Application Service:** Missing transaction, missing entity reload, incorrect authorization check.
     - **Domain Aggregate:** Invariant violation, state transition guard, rounding error.
     - **Persistence / Database:** Missing index, query filter conflict, constraint violation.
2. **Reproduce & Write Regression Test:**
   - Create a minimal test reproducing the failure before making code changes (Level 1 focused test).
3. **Implement Smallest Correct Fix:**
   - Fix the defect at the authoritative root layer.
   - Avoid creating multiple local compensations in downstream code when one central fix solves the root cause.
4. **Focused Validation:**
   - Run the new regression test and verify it passes.
   - Run affected module tests (Level 1 / Level 2) to ensure no regressions.
   - Run typecheck / build on affected projects.
5. **Report:**
   - Output standard summary specifying root cause, owning boundary fixed, and regression tests added.

---

## 5. Stop Conditions

- Fixing the bug requires changing established public API contracts or breaking authoritative domain invariants without clear direction.

---

## 6. Expected Output

- Small, precise code fix at the authoritative owning layer.
- Passing regression test verifying defect resolution.
- Standard Git report.
