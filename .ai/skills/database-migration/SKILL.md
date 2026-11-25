# Skill: Database Migration

> **Role:** Procedure for evolving the PostgreSQL schema using Entity Framework Core migrations.
> **Scope:** EF Core migrations, database constraints, indexes, and PostgreSQL schema safety.

---

## 1. Purpose

Guide the creation, inspection, and application of EF Core database migrations, ensuring forward-only evolution, multi-tenant index safety, non-destructive transitions, and zero history corruption.

---

## 2. When to Use

- Adding, modifying, or removing entities, columns, relationships, or indexes in `M2KDbContext`.
- Introducing new database constraints or check constraints.

---

## 3. Required Context

- Architecture & Persistence: `.ai/rules/architecture.md`
- Security & Tenancy: `.ai/rules/security.md`
- Git Workflow: `.ai/rules/git-workflow.md`

---

## 4. Procedure

1. **Verify Necessity:**
   - Verify whether schema change is actually required before altering the database model.
2. **Update Domain & Model Mapping:**
   - Update domain entities in `Domain/`.
   - Update EF Core fluent configuration in `Infrastructure/Persistence/M2KDbContext.cs` (table names, constraints, foreign keys, cascade/restrict rules, unique indexes with tenant scoping).
3. **Generate Migration:**
   - Generate a new migration using standard dotnet tools:
     ```powershell
     dotnet ef migrations add <MigrationName> --project . --startup-project .
     ```
4. **Inspect Generated Migration Code:**
   - Inspect the generated `<Timestamp>_<MigrationName>.cs` file.
   - **Check Up/Down Methods:** Ensure `Up` performs intended changes and `Down` provides a safe rollback path where applicable.
   - **Check Non-Destructive Behavior:** Ensure existing columns or tables are not dropped accidentally.
   - **Check Multi-Tenant Indexes:** Ensure unique indexes include `TenantId` or `CompanyId` where appropriate.
5. **Validate Migration Locally:**
   - Confirm the target database belongs to the current feature worktree. A feature branch MUST NOT use the root `develop` integration database/container (`M2K SaaS-postgres`).
   - Use a branch-specific Compose project/database name and port, or an explicitly assigned disposable test database.
   - Apply migrations to the local development database:
     ```powershell
     dotnet ef database update
     ```
   - Verify that the application boots, builds, and existing tests pass.
6. **Commit with Feature Branch:**
   - The migration files MUST be committed as part of the feature branch introducing the schema change.
   - NEVER edit or rewrite already-applied migrations in `develop` or `main`.
   - Do not merge or push directly to `develop`; provide the validated feature branch for the integration coordinator.

---

## 5. Stop Conditions (True Blockers)

Stop and ask human operator if:
- The migration requires dropping or altering existing production columns with potential data loss.
- There is a timestamp or naming collision with applied migrations in `develop`.

---

## 6. Expected Output

- Clean EF Core migration file and Designer file in `Infrastructure/Persistence/Migrations/`.
- Updated `M2KDbContextModelSnapshot.cs`.
- Passing compilation and local database update verification.

