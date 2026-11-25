# Skill: Finish Existing Work

> **Role:** High-priority procedure for continuing and completing work started by another agent or developer.
> **Scope:** Resuming partial feature branches, fixing broken implementation attempts, or finalizing pending deliveries.

---

## 1. Purpose

Enable an incoming agent to rapidly understand active state, preserve valid work, avoid unnecessary full-codebase re-audits, and complete the remaining scope efficiently without destroying concurrent changes.

---

## 2. When to Use

- Resuming an in-progress feature branch or active task.
- Taking over a task left incomplete by another agent or session.
- Addressing review feedback on a pending pull request or branch.

---

## 3. Required Context

- Operational Efficiency: `.ai/rules/agent-efficiency.md`
- Git Workflow: `.ai/rules/git-workflow.md`
- Architecture Standards: `.ai/rules/architecture.md`
- Testing Standards: `.ai/rules/testing.md`

---

## 4. Procedure

1. **Inspect Active Workspace & Git State:**
   - Check `git status`, current branch, and recent commit messages.
   - Inspect the unstaged/staged diff (`git diff`) to understand what was touched.
   - NEVER run `git clean -fd`, `git reset --hard`, or stash commands that destroy unfinished work.
2. **Classify Implementation State Internally:**
   - **DONE:** Verified working code and passing tests (preserve untouched).
   - **PARTIAL:** Half-implemented methods, missing mappings, or pending UI wires (continue and complete).
   - **MISSING:** Features, validations, tests, or migrations not yet started (implement).
   - **BROKEN:** Syntax errors, failing tests, or schema conflicts (fix directly).
3. **Preserve Valid Work & Continue Direction:**
   - Do NOT restart the entire audit from scratch.
   - Do NOT rewrite working code merely for stylistic preference.
   - Follow the established architecture pattern if it is sound and compliant with `.ai/rules/`.
4. **Complete Remaining Scope:**
   - Implement only the missing, partial, or broken scope.
   - Ensure domain invariants, permissions, and DTO contracts are complete.
5. **Focused Validation:**
   - Run Level 1 focused tests on touched components.
   - Run typecheck / build on affected projects.
   - Expand to Level 2/3 only if core domain invariants or shared persistence changed.
6. **Integrate & Report:**
   - Follow `.ai/rules/git-workflow.md` for merging into `develop`.
   - Produce the standard final report highlighting what was completed.

---

## 5. Stop Conditions

- Existing uncommitted work contains severe merge collisions or contradictory changes from another active branch.
- Critical security or tenancy invariants are intentionally broken in the previous diff.

---

## 6. Expected Output

- Completed and working feature branch.
- No regression in existing tests.
- Standard final report specifying previous state, changes completed, and validation results.
