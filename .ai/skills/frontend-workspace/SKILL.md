# Skill: Frontend Workspace

> **Role:** Implementation procedure for frontend ERP screens, dense data workspaces, and UI interactions.
> **Scope:** React 19, TypeScript, Vite, Design System V1, and workspace components.

---

## 1. Purpose

Guide the development of operational frontend workspaces in M2K SaaS, adhering to the "Work in context instead of navigating away" principle, Design System V1 tokens, portal scoping rules, browser validation, and integration into `develop` for human validation.

---

## 2. When to Use

- Building or updating ERP screens (orders, catalog items, suppliers, company settings).
- Implementing spreadsheet-like inline editing, contextual drawers, or confirmation modals.
- Integrating frontend screens with backend JSON APIs.

---

## 3. Required Context

- Frontend Design System: `.ai/rules/frontend-design-system.md`
- Architecture & Backend Authority: `.ai/rules/architecture.md`
- Agent Efficiency: `.ai/rules/agent-efficiency.md`
- Git Workflow & Validation Lifecycle: `.ai/rules/git-workflow.md`

---

## 4. Procedure

1. **Inspect Workspace & Reuse Shared Primitives:**
   - Inspect existing components in `frontend/src/app/components/` (`Button.tsx`, `Modal.tsx`, `ManagementShell.tsx`, etc.).
   - Use established design tokens from `tokens.css` scoped under `.m2k` (`--cz-primary`, `--cz-surface`, `--cz-border`, etc.).
2. **Select Appropriate Interaction Model:**
   - **INLINE:** Quick micro-edits, status changes, fast cell inputs in dense tables.
   - **DRAWER:** Side-by-side details, sub-item configuration, pricing breakdowns.
   - **MODAL:** High-impact confirmations or short focused creation forms.
   - **PAGE:** Full independent workspaces.
3. **Preserve Context & Avoid Modal Sprawl:**
   - Minimize full-page navigations for small operations.
   - Avoid nesting modals within modals.
4. **Implement Portal & Overlay Safety:**
   - For overlays using React Portals (`createPortal`), ensure the rendered portal root is scoped with the `.m2k` class to inherit `--cz-*` CSS variables.
   - Use the shared `useOverlay` hook for focus trap, Escape key handling, and scroll lock.
   - DO NOT write ad-hoc screen-local inline CSS workarounds for unstyled modals; fix the shared overlay primitive centrally.
5. **Manage UI States & Backend Authority:**
   - Explicitly handle `loading`, `error`, `empty`, and permission-restricted states.
   - Treat backend as authoritative: do not duplicate complex backend validation in frontend code; handle API error responses gracefully.
6. **Support i18n & Responsive Layouts:**
   - Use `useTranslation()` for user-facing text (`pt-BR` / `es-PY`).
   - Use fluid flex/grid layouts and media queries (`@media (max-width: ...)`).
7. **Focused Validation & Browser Check:**
   - Run typecheck and frontend build (`npm run build`).
   - Perform real browser verification (visual reflow, modal display, interactions) when browser tools are available.
8. **Merge to Develop for Human Manual Validation:**
   - Merge the green isolated work into `develop` following `.ai/rules/git-workflow.md`.
   - Run integrated automated checks.
   - **STOP:** Do not claim `HUMAN VALIDATED` or `CLIENT-READY`. Leave `develop` ready for developer manual verification.

---

## 5. Stop Conditions

- Requires adding heavy UI component frameworks that conflict with Design System V1.
- Involves redesigning existing approved screen workflows without human instruction.

---

## 6. Expected Output

- Clean, responsive TypeScript React workspace component.
- Proper `.m2k` scoping for portal elements.
- Clean integration with `api/client.ts`.
- Passing frontend build check (`npm run build`).
- Merge into `develop` ready for human manual validation.

