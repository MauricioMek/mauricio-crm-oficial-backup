# Skill: Implement Feature

> **Role:** Default procedure for implementing a new capability or requirement in M2K SaaS.
> **Scope:** Full-stack, backend, or frontend feature development.

---

## 1. Purpose

Guide the agent through implementing a new feature from requirements to integrated validation, ensuring architectural consistency, isolation, and minimal blast radius.

---

## 2. When to Use

- Implementing a newly requested business capability, endpoint, workflow, or screen.
- Extending an existing domain aggregate with new operations.

---

## 3. Required Context & Invariants

Before writing code, review relevant rules:
- Constitution: `.ai/rules/M2K SaaS-core.md`
- Architecture: `.ai/rules/architecture.md`
- Operational Efficiency: `.ai/rules/agent-efficiency.md`
- Security & Tenancy: `.ai/rules/security.md`
- Git Workflow: `.ai/rules/git-workflow.md`
- Testing Standards: `.ai/rules/testing.md`

---

## 4. Procedure (Autonomous Execution)

1. **Understand Intent & Context:**
   - Review the intent prompt and target boundaries.
   - Do NOT produce exhaustive multi-page plans. Dive directly into the code and architecture.
2. **Execute Autonomously (Inward -> Outward):**
   - **Domain:** Pure invariants, entities and business logic in `Domain/`.
   - **Application:** Use cases, records and interfaces in `Application/`.
   - **Infrastructure:** Mappings, migrations and external clients in `Infrastructure/`.
   - **API / Frontend:** Thin controllers and responsive UI adhering to `.ai/rules/frontend-design-system.md`.
3. **Minimal Direct Validation (Done Definition):**
   - Verify clean build (`dotnet build`).
   - Run targeted unit smoke tests for the touched code (`dotnet test --filter ...`).
4. **Handoff & Audit Log:**
   - Record the commit, scope and delta in `.ai/logs/<agent>.md`.
   - Leave deep regression and adversarial testing for Independent QA (Jules).

---

## 5. Stop Conditions (True Blockers)

Stop and ask human operator only if:
- Security or multi-tenancy boundaries are unclear.
- Operation requires destructive database drops or breaking public contracts without deprecation.
- Data schema requires irreversible destructive migration without authorization.
- Security or tenant isolation invariants would be compromised.

Do NOT stop merely to present an implementation plan. Proceed autonomously once authorized.

---

## 6. Expected Output

- Clean, tested implementation following layer separation.
- Appropriate focused tests added/updated.
- Standard final report formatted per `.ai/rules/git-workflow.md`.

