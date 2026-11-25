# AI Engineering Governance — M2K n8n SaaS

> **Branch:** `project/m2k-n8n-saas`
> **Context:** B2B Multi-tenant CRM SaaS integrated with n8n workflow engine and AI Copilot.

---

## Operational Architecture: Builder + Independent QA

This repository branch manages the AI governance and operational lifecycle for the M2K n8n SaaS backend and frontend.

```text
[ LOCAL BUILDER (PC) ]
  • Focus: Rapid construction & domain invariants.
  • Done Rule: Clean compile + happy path smoke test.
  • Output: Commit + .ai/handoffs/TASK-<ID>.yaml
         │
         ▼ (Git Push / PR)
[ INDEPENDENT QA (JULES ON GITHUB) ]
  • Focus: Adversarial validation & test reuse.
  • Rules: .ai/rules/qa-jules-governance.md
  • Skill: .ai/skills/jules-independent-qa/SKILL.md
  • Output: Extended tests, .ai/logs/QA-WORK-LOG.md, PR Verdict (PASS/FAIL)
```

---

## Governance Map

- **System Constitution & CRM Invariants:** `.ai/rules/m2k-core.md`
- **Builder Performance & Token Economy:** `.ai/rules/builder-efficiency.md`
- **Cloud QA Standards (Jules):** `.ai/rules/qa-jules-governance.md`
- **AppSec & Boundary Security:** `.ai/rules/security.md`
- **Handoff Contract Template:** `.ai/handoffs/TASK-TEMPLATE.yaml`
- **Work Logs:** `.ai/logs/`
