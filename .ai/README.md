# M2K SaaS AI Governance & Engineering Foundation

> **Status:** Authoritative AI context, rules, and skills for M2K SaaS.
> **Audience:** AI agents (Cursor, Claude, Codex, Antigravity, etc.) and human developers.

---

## 1. Overview

This directory (`.ai/`) provides a shared, vendor-agnostic governance and operational framework for all AI agents working on M2K SaaS.

- **Rules (`.ai/rules/`):** Stable project constitution, domain invariants, architecture standards, and non-negotiable constraints.
- **Skills (`.ai/skills/`):** Reusable, operational execution procedures for recurring categories of work.
- **Logs (`.ai/logs/`):** Lightweight navigation and attribution layer indexing meaningful Git commits by contributor.

---

## 2. Governance Hierarchy

When executing work in M2K SaaS, decisions flow strictly through this hierarchy:

```text
GLOBAL CONSTITUTION (M2K SaaS-core.md)
              â”‚
              â–¼
SPECIALIZED RULES (architecture, security, git, testing, domain)
              â”‚
              â–¼
REUSABLE SKILL (execution procedure)
              â”‚
              â–¼
SPECIFIC TASK / USER REQUEST
```

> **Rule:** A Skill or Task prompt MUST NOT override or weaken a Rule.

---

## 3. Rules Directory (`.ai/rules/`)

| Rule File | Scope |
| :--- | :--- |
| [`M2K SaaS-core.md`](rules/M2K SaaS-core.md) | Stable project constitution, tech stack, tenancy model, and core invariants. |
| [`architecture.md`](rules/architecture.md) | Clean layering, EF Core persistence, optimistic concurrency, and service boundaries. |
| [`security.md`](rules/security.md) | Backend authority, tenant/company isolation, RBAC permissions, and audit trails. |
| [`git-workflow.md`](rules/git-workflow.md) | Local-only `develop`, published `main`, isolated branches/worktrees, integration-runtime ownership, merge safety, and release governance. |
| [`testing.md`](rules/testing.md) | 4-level risk-based validation strategy, assertion rules, and regression tests. |
| [`frontend-design-system.md`](rules/frontend-design-system.md) | Workspace interaction hierarchy, Design System V1, and portal `.m2k` scoping. |
| [`financial-domain.md`](rules/financial-domain.md) | Operations, obligations, settlements, account movements, and multi-currency. |
| [`documents-fiscal-boundary.md`](rules/documents-fiscal-boundary.md) | Generic document management vs. BR/PY fiscal regulatory capabilities. |
| [`agent-efficiency.md`](rules/agent-efficiency.md) | Agent operational loop, autonomy, scope control, and cross-agent safety. |

---

## 4. Skills Directory (`.ai/skills/`)

| Task Category | Recommended Skill |
| :--- | :--- |
| New capability / feature | [`implement-feature/SKILL.md`](skills/implement-feature/SKILL.md) |
| Continuing / taking over partial work | [`finish-existing-work/SKILL.md`](skills/finish-existing-work/SKILL.md) |
| Backend domain logic / API endpoints | [`backend-domain-feature/SKILL.md`](skills/backend-domain-feature/SKILL.md) |
| Frontend ERP screen / data workspace | [`frontend-workspace/SKILL.md`](skills/frontend-workspace/SKILL.md) |
| Security audit & vulnerability review | [`security-review/SKILL.md`](skills/security-review/SKILL.md) |
| Database schema change & EF migration | [`database-migration/SKILL.md`](skills/database-migration/SKILL.md) |
| Defect triage & root-cause fix | [`bug-fix/SKILL.md`](skills/bug-fix/SKILL.md) |
| Pre-release validation & readiness check | [`release-validation/SKILL.md`](skills/release-validation/SKILL.md) |
| AI commit attribution & log update | [`work-attribution/SKILL.md`](skills/work-attribution/SKILL.md) |

---

## 5. Work Attribution (`.ai/logs/`)

When an AI agent creates a meaningful commit:
- Execute [`work-attribution/SKILL.md`](skills/work-attribution/SKILL.md) after the commit exists.
- Append a lightweight record to the agent's dedicated log file:
  - [`antigravity.md`](logs/antigravity.md)
  - [`codex.md`](logs/codex.md)
  - [`claude.md`](logs/claude.md)
  - [`cursor.md`](logs/cursor.md)
- Git remains the single authoritative source of truth.

