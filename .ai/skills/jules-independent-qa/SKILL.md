# Skill: Jules Independent QA

> **Role:** Execution procedure for Jules (Cloud QA Agent on GitHub).
> **Trigger:** Triggered on Pull Requests or explicit command: *"Jules, execute .ai/skills/jules-independent-qa/SKILL.md on .ai/handoffs/TASK-<ID>.yaml"*.

---

## 1. Branch Freshness & Input Inspection
 
0. **Branch Freshness (Obrigatório):**
   - Jules **deve** obrigatoriamente executar a validação garantindo que a base é a mais recente de `origin/develop`:
     ```bash
     git fetch origin develop
     git checkout origin/develop
     ```
   - Nunca iniciar análise a partir de commits defasados no histórico.

1. Read the target handoff manifest: `.ai/handoffs/TASK-<ID>.yaml`.
2. Inspect the git diff using the declared commit range:
   ```bash
   git diff <base_commit>..<head_commit>
   ```
3. Identify touched modules, entities, and controllers.

---

## 2. Test Reuse Check

1. Search `tests/M2K.UnitTests` and `tests/M2K.IntegrationTests` for existing suites matching the modified domain entities.
2. Determine if existing test fixtures (e.g. `TenantContext`, `MoneyBuilder`) can be extended.
3. Prohibit generating redundant standalone test files when existing test classes can accommodate parameterized cases (`[Theory]`).

---

## 3. Negative Path & Invariant Validation

1. **Negative Validation:** Test invalid inputs, required boundary breaches, and unauthorized transitions.
2. **Tenant Filter Verification:** Verify that queries cannot return records belonging to another tenant (`TenantId` mismatch).
3. **Run Suite:** Execute the affected module test suite:
   ```bash
   dotnet test --filter "FullyQualifiedName~<ModuleName>"
   ```

---

## 4. Work Attribution & Verdict Emission

1. Append a short summary to `.ai/logs/QA-WORK-LOG.md`.
2. Emit the final verdict on the GitHub Pull Request:
   - `PASS` / `PASS_WITH_WARNINGS` / `FAIL` / `BLOCKED`.
