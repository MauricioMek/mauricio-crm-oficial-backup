# Builder Efficiency & Minimal Validation

> **Status:** Mandatory operating rules for local Builders (Cursor, Claude, Gemini, human devs).
> **Objective:** Maximize development throughput, minimize token consumption, and avoid duplicate testing on local machines.

---

## 1. Builder Core Philosophy

> **"Build correctly, verify minimally, and hand off quickly to Independent QA."**

Local Builders must focus 90% of their context window on designing and implementing solid domain logic, robust handlers, and clean controllers. They MUST NOT exhaust tokens running broad regression test suites or adversary pentests.

---

## 2. Minimal Obligatory Validation (Done Definition)

Before considering a task finished and generating a handoff, the Builder MUST verify:

1. **Clean Compilation:** `dotnet build` succeeds with zero errors and zero critical warnings.
2. **Direct Unit Smoke Test:** The happy path directly introduced by the new code passes.
3. **Full Operational Autonomy:** The Builder has full autonomy and authority to execute database migrations (`dotnet ef database update`), script executions, or dependency updates required by the feature without asking for prior permission, as long as it stays within the task scope.
4. **No Regressions in Directly Modified Tests:** Existing tests directly covering the touched classes continue to pass.
5. **Handoff Generation:** Generates the manifest `.ai/handoffs/TASK-<ID>.yaml` describing the delta.
6. **Audit Work-Log Entry:** Append a row in `.ai/logs/<agent-name>.md` (e.g., `codex.md`, `claude.md`, `cursor.md`, `antigravity.md`) recording: Date, Task ID, Commit hash, and files/scope altered.

---

## 3. Strict Prohibitions for Builders

Local Builders are **STRICTLY PROHIBITED** from:
- Running full integration suites (`M2K.IntegrationTests`) or broad regression across unrelated modules.
- Creating dozens of ad-hoc test files or speculative edge-case tests.
- Performing exhaustive adversarial security tests (IDOR, timing attacks, bypasses) — this belongs to Independent QA.
- Spending context on deep repository-wide architectural audits.
- Conducting long manual browser testing loops — local human or smoke test only.
