# Skill: Work Attribution

> **Role:** Procedure for recording lightweight commit attribution in `.ai/logs/AI-WORK-LOG.md`.
> **Scope:** Multi-agent commit indexing and traceability.

---

## 1. Purpose

Maintain a clean, lightweight navigation layer over Git history so developers and agents can rapidly determine which AI agent or human author created a specific commit when investigating regressions, domain changes, or design decisions.

---

## 2. When to Use

- Whenever an AI agent creates a meaningful commit in M2K SaaS as part of an implementation, fix, refactor, or documentation task.
- **Trigger:** Attribution happens **ONLY AFTER** a real Git commit has been created.
- **Do NOT use:** When a task is audit-only, produces no commits, or when modifying `.ai/logs/AI-WORK-LOG.md` itself (prevent recursive attribution loops).

---

## 3. Supported Agent Identities

Use standard, stable identity sections:
- `Claude`
- `Codex`
- `Cursor` â€” earlier Cursor-attributed work. Do not add new IDE-session work here.
- `IDE.Cursor` â€” the Cursor IDE agent working in the editor with the developer. Record that work here, not under `Cursor`.
- `Antigravity`
- `Human`
- `Other` (use when attribution is ambiguous or unverified)

---

## 4. Procedure

1. **Verify Existing Commit:**
   - Ensure the commit has already been executed via Git.
   - Extract the real commit short hash, ISO date (YYYY-MM-DD), and commit message:
     ```powershell
     git log -1 --format="%cd|%h|%s" --date=short
     ```
2. **Inspect Current Work Log:**
   - Read the agent's dedicated log file under `.ai/logs/` (e.g. `codex.md`, `claude.md`, `cursor.md`, `antigravity.md`).
3. **Append Attribution Entry:**
   - Append a new table row:
     `| YYYY-MM-DD | <task-id> | <commit-hash> | <scope-description> | <handoff-manifest-link> |`
4. **Safety & Concurrency Rules:**
   - **Append-Only:** NEVER delete, reorder, or rewrite existing entries.
   - **No Invented Hashes:** NEVER fabricate commit hashes, timestamps, or messages.
   - **Isolated by Agent:** Always write exclusively to your own agent's file to eliminate merge conflicts.

---

## 5. Non-Negotiable Invariants

- **Git is Authoritative:** The work log is an informational index only. Git commit history and cryptographic hashes remain the sole technical authority.
- **No Recursive Logging:** Commits created solely to update log files MUST NOT generate another attribution entry.

---

## 6. Expected Output

- Updated `.ai/logs/<agent>.md` with the new commit entry.

