# M2K — Plataforma SaaS/CRM para Clínicas

Plataforma multiempresa de **CRM, atendimento (WhatsApp), agenda, automações e IA** para clínicas.
O **backend é a fonte da verdade** (regras de negócio, validações, autorização e persistência);
o **n8n** atua apenas como camada de orquestração/automação.

## Arquitetura

Backend em **ASP.NET Core (.NET 10)** seguindo **Clean Architecture**:

```
src/
  M2K.Domain/          # Entidades e contratos, sem dependências
  M2K.Application/     # Casos de uso, interfaces, validações (FluentValidation)
  M2K.Infrastructure/  # EF Core + PostgreSQL, multi-tenant, auditoria, JWT, n8n
M2K n8n Saas.csproj    # API host (ASP.NET Core Web API + landing page em wwwroot/)
tests/
  M2K.UnitTests/
  M2K.IntegrationTests/
```

Fundações prontas: multi-tenant, auditoria, autenticação/autorização JWT, health checks,
logging (Serilog), tratamento global de erros e ponto de integração com n8n.

## Modelos de Landing Page (Explorações Visuais)

Cada versão foi desenvolvida de forma autocontida em `wwwroot/index.html`, servida nativamente pela API em `http://localhost:5298/`, e registrada em sua própria branch no Git para apresentação e validação:

| Versão | Direção Visual & Conceito | Destaque Interativo / Tipologia | Branch |
|--------|---------------------------|----------------------------------|--------|
| **V1** | Clean / Medical Premium | Tons Teal, visual clean para clínicas | [`frontend/landing-v1-clean-medical`](https://github.com/AlexssanderLX/M2K-N8N-Saas/tree/frontend/landing-v1-clean-medical) |
| **V2** | Modern SaaS / Technology | Dark mode, gradientes violeta e ciano | [`frontend/landing-v2-modern-saas`](https://github.com/AlexssanderLX/M2K-N8N-Saas/tree/frontend/landing-v2-modern-saas) |
| **V3** | Black & Gold Executive Core | Preto obsidiana & dourado metálico, demonstrador interativo com alternância entre 3 clientes | [`frontend/landing-v3-black-gold`](https://github.com/AlexssanderLX/M2K-N8N-Saas/tree/frontend/landing-v3-black-gold) |
| **V4** | Titanium Emerald Matrix OS | Preto titânio & esmeralda institucional, simulador de ROI/Time-to-market e logs de terminal | [`frontend/landing-v4-emerald-enterprise`](https://github.com/AlexssanderLX/M2K-N8N-Saas/tree/frontend/landing-v4-emerald-enterprise) |
| **V5** | Obsidian & Cobalt Nexus Monolith | Preto & azul cobalto elétrico, configurador visual de módulos (*Stack Builder*) e FAQ técnico | [`frontend/landing-v5-cobalt-nexus`](https://github.com/AlexssanderLX/M2K-N8N-Saas/tree/frontend/landing-v5-cobalt-nexus) |

A landing ativa na branch atual é servida diretamente pela API em `/` (arquivo único `wwwroot/index.html`).

## Fluxo de trabalho (Git Flow)

- **`main`** — produção; espelhada no GitHub.
- **`develop`** — workspace de integração e testes; recebe o merge de todas as features.
- **`feature/*`** e **`frontend/*`** — trabalho isolado por escopo (segurança, aplicação,
  persistência, front-end...), sempre partindo de e mesclando de volta em `develop`.

Promoção: `feature/* → develop → main → origin`.

## Como rodar

```bash
dotnet restore
dotnet run --project "M2K n8n Saas.csproj" --urls http://localhost:5298
# Landing:    http://localhost:5298/
# Health:     http://localhost:5298/health
# API (ping): http://localhost:5298/api/ping
```
