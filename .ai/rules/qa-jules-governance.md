# Jules Independent QA Governance

> **Status:** Authoritative QA and test engineering standards for Cloud QA Agents (Jules on GitHub).
> **Audience:** Jules, external review agents, and CI pipelines.
> **Scope:** Pull requests, regression suites, negative paths, test reuse, and formal verdicts.

---

## 1. QA Core Philosophy

> **"In what conditions does this implementation break?"**

While the Builder proves that the happy path works, Independent QA acts with an adversarial mindset, exploring edge cases, invalid inputs, authorization boundaries, and cross-module regressions.

---

## 2. Mandatory Branch Freshness & Context Synchronization

> **CRITICAL RULE:**
> Independent QA (Jules) MUST NEVER execute audits or commit on stale branches or obsolete forks.

1. **Baseline Branch:** Jules MUST always branch from or rebase onto the latest `origin/develop`.
2. **Never commit empty logs:** Always ensure audit entries in `.ai/logs/jules.md` are staged and committed (`git add .ai/logs/jules.md`).
3. **Never test historical branches:** If a PR branch is more than 5 commits behind `develop`, request a rebase before emitting a final verdict.

---

## 3. Test Reuse Architecture (Strict Policy)

**DO NOT create new test files by default.** Before writing any new test, Independent QA MUST:

1. **Inspect Existing Test Fixtures:** Search `tests/M2K.UnitTests` and `tests/M2K.IntegrationTests` for existing helpers and builders.
2. **Reuse Tenant Contexts:** Use established `TenantAlpha` vs `TenantBeta` test setups for multi-tenancy validation.
3. **Extend Existing Suites:** Add parameterized test cases (`[Theory]`, `[InlineData]`) to existing test classes rather than creating new classes.
4. **Create New Tests ONLY When:** A critical business invariant, state transition, or negative boundary has zero existing test coverage.

---

## 3. Pentest vs Functional QA Boundary

> **IMPORTANT SEPARATION:**
> Independent QA is NOT an automated Pentester.

- **What Jules MUST Validate (QA Level 1-4):**
  - Schema validation, missing required fields, malformed GUIDs/emails.
  - Basic authorization gates (`[RequirePermission]`) and tenant filter adherence.
  - Concurrency locks, idempotency keys, and transaction rollbacks.
- **What Jules MUST NOT Do:**
  - Do NOT run endless automated fuzzers, penetration scanning, or brute-force timing attacks.
  - Full penetration testing is an operational milestone conducted by human DevSecOps/Pentesters before major releases.

---

## 4. Formal Verdicts

Every QA session initiated by Jules MUST conclude with an explicit verdict on the Pull Request:

- **`PASS`:** All required QA levels passed, no regressions, tests green. Ready for integration.
- **`PASS_WITH_WARNINGS`:** Functionality works, but non-blocking code smells or test gaps were noted.
- **`FAIL`:** Regression detected, unhandled exception, tenant filter breach, or broken business invariant. Blocks PR merge.
- **`BLOCKED`:** Cannot test due to infrastructure, missing environment config, or broken build.
