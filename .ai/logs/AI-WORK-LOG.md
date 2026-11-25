# M2K AI Work Log

> **Repository:** M2K n8n SaaS
> **Purpose:** Append-only log tracking commits, tasks, agents, and architectural changes.
> **Rule:** Every builder MUST append an entry here before completing any task.

| Date (UTC) | Task | Agent / Author | Commit | Scope / Description | Handoff Manifest |
|---|---|---|---|---|---|
| 2026-10-08 | TASK-WL-001 | Claude Sonnet 3.7 | `481ec4f` | White-label foundation, removal of public register, SuperAdmin seeder via env, `/api/admin/tenants` | [TASK-WL-001.yaml](../handoffs/TASK-WL-001.yaml) |
| 2026-10-08 | TASK-SUPERADMIN-PASSWORD-OTP | Codex | `143fc63` | Endpoint e entidade `AdminPasswordResetCode`, gerador OTP 6 dígitos, limite 3 tentativas, expiração 10min | [TASK-SUPERADMIN-PASSWORD-OTP.yaml](../handoffs/TASK-SUPERADMIN-PASSWORD-OTP.yaml) |
| 2026-10-08 | TASK-DEV-SETTINGS | Antigravity | `f3035ce` | Configuração de credenciais padrão de dev e ajuste de asserções em testes | — |
| 2026-10-08 | TASK-ADMIN-PORTAL-REFACTOR | Antigravity | `0ec3227` | Portal SuperAdmin exclusivo fora do CRM, tokens de duas cores e isolamento de rotas | — |
| 2026-10-08 | TASK-TENANT-THEME-MODE | Codex | `b2f30fa` | Suporte a `ThemeMode` (light/dark) por tenant, migração EF Core, seletor de tema na tela e isolamento de cores do admin | [TASK-TENANT-THEME-MODE.yaml](../handoffs/TASK-TENANT-THEME-MODE.yaml) |
| 2026-10-08 | TASK-ADMIN-DASHBOARD-001 | Codex | `0b024e2` | Dashboard SuperAdmin com métricas reais, abas Clientes/White-Label/Segurança, busca, drawer, prévia isolada; migration TenantThemeMode aplicada no banco local; sem reset de credenciais de clientes | [TASK-ADMIN-DASHBOARD-001.yaml](../handoffs/TASK-ADMIN-DASHBOARD-001.yaml) |
