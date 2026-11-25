# M2K SaaS Frontend Design System & Workspace Interaction

> **Status:** Frontend interaction architecture & Design System V1 guidelines.
> **Audience:** AI agents and frontend engineers building or modifying M2K SaaS UI screens and components.
> **Scope:** Operational workspace philosophy, interaction hierarchy, design tokens, portal CSS scoping, and validation lifecycle.

---

## 1. Core Philosophy: Operational Workspace

M2K SaaS is an operational ERP interface optimized for transaction speed and operator density.

### Primary Design Principle
> **"Work in context instead of navigating away."**

Operators frequently process repetitive high-volume ERP workflows (orders, catalog items, pricing, inventory movements, settlements). The UI MUST minimize unnecessary screen transitions, heavy multi-step wizards, and blocking modal loops.

---

## 2. Interaction Hierarchy

M2K SaaS organizes UI interactions according to operational complexity:

```text
1. INLINE (Fastest) -> 2. DRAWER (Contextual) -> 3. MODAL (Confirmation) -> 4. PAGE (Independent)
```

1. **INLINE (Highest Priority for Routine Operations):**
   - Spreadsheet-like cell editing, quick status toggles, in-table creation rows, and fast filtering.
   - Used for frequent micro-edits where context loss impairs efficiency.
2. **DRAWER (Medium Complexity / Contextual Details):**
   - Slide-over panels for detailed item configuration, price breakdowns, history audit logs, or supplementary side-by-side data.
   - Keeps the main grid or list visible behind the overlay.
3. **MODAL (Focused / Critical Confirmations):**
   - High-impact decisions (destructive deletion confirmation, complex posting confirmation, initial company creation).
   - MUST be compact and focused. Avoid deeply nested modal chains.
4. **PAGE (Complex Full Workspaces):**
   - Independent multi-section workflows (e.g., Company Overview, Order Management, Financial Dashboard).

---

## 3. Design System V1 Tokens & Scoping

- **CSS Variables & Tokens:** Design tokens are defined in `tokens.css` and scoped under the `.m2k` class (e.g., `--cz-primary`, `--cz-surface`, `--cz-border`, `--cz-text`, `--cz-space-*`, `--cz-radius-*`).
- **Typography & Motion:** Clean sans typography, subtle entry transitions (`cz-rise`), and responsive table scroll containers.
- **Form Controls:** Use standard `.m2k-input`, `.m2k-field`, `.m2k-btn` variants (`primary`, `secondary`, `ghost`, `danger`), and `.m2k-status` badges.

---

## 4. CRITICAL PORTAL & OVERLAY RULE

### React Portals & `.m2k` Scope
Because M2K SaaS design tokens are scoped under `.m2k`, **React Portals (`createPortal(..., document.body)`) will NOT inherit `--cz-*` CSS variables if rendered outside `.m2k`.**

- **Shared Overlay Primitives (`Modal.tsx`, `Drawer.tsx`, `Popover.tsx`):**
  - Overlay containers MUST wrap their portal contents in `.m2k` or ensure root-level token availability.
  - Modals and drawers MUST use the shared `useOverlay` hook for `Escape` dismissal, focus trapping, initial focus, scroll locking, and accessibility attributes (`role="dialog"`, `aria-modal="true"`).
- **No Local Patching of Broken Overlays:**
  - If a modal or popover renders unstyled or without proper colors/fonts, DO NOT apply ad-hoc screen-local inline CSS overrides.
  - Fix the portal DOM wrapper or shared component primitive centrally.

---

## 5. Component Reuse & Structure

- **Reuse Before Rebuild:**
  - Use shared UI components from `frontend/src/app/components/` (`Button.tsx`, `Modal.tsx`, `ProfileMenu.tsx`, `ManagementShell.tsx`).
  - Do not introduce parallel button, modal, or input implementations in individual screens.
- **Responsive Behavior:**
  - Use layout-based media queries (`@media (max-width: ...)`), container queries, and flex/grid wraps.
  - Never sniff browser user agents or operating systems.

---

## 6. Frontend Integration & Human Validation

- **Lifecycle:** Isolated Branch -> Automated & Browser Validation -> Merge to `develop` -> Human Manual Validation on `develop`.
- **Developer Workspace:** `develop` is the developer's integrated testbench to manually exercise UX flows, observe visual rhythm, and inspect multi-feature interactions.
- **Explicit Checkpoints:** AI agents must not claim a screen is `HUMAN VALIDATED` or `CLIENT-READY` prior to real human operator confirmation.

---

## 7. Internationalization (i18n)

- Support `pt-BR` and `es-PY` language strings using `useTranslation()`.
- Never hardcode user-facing strings in screens when existing i18n conventions are in place.

---

## 8. Related Rules

- Constitution: `.ai/rules/M2K SaaS-core.md`
- Architecture: `.ai/rules/architecture.md`
- Agent Efficiency: `.ai/rules/agent-efficiency.md`
- Git Workflow: `.ai/rules/git-workflow.md`

