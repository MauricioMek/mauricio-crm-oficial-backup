# M2K CRM Core — Backend MVP API Specification (Modules 1–14)

Este documento descreve detalhadamente a especificação de API REST implementada para todos os 14 módulos do CRM Core do M2K SaaS.
Todas as rotas sob `/api/crm/*` exigem autenticação via Bearer JWT e operam com isolamento estrito de Tenant (`TenantId` extraído das claims do token e propagado via `ICurrentTenantContext`).
As rotas sob `/api/public/*` são anônimas e utilizam tokens dedicados e seguros (`FormToken`, `WebhookToken`) para resolver o tenant de destino.

---

## Sumário de Módulos e Endpoints

1. [Módulo 1 — Leads, Contatos e Organizações](#1-leads-contatos-e-organizações)
2. [Módulo 2 — Pipelines, Estágios e Oportunidades](#2-pipelines-estágios-e-oportunidades)
3. [Módulo 3 — Calendário, Agendamentos e Tarefas](#3-calendário-agendamentos-e-tarefas)
4. [Módulo 4 — Comunicações e Templates](#4-comunicações-e-templates)
5. [Módulo 5 — Formulários de Captura e Ingestão Pública](#5-formulários-de-captura-e-ingestão-pública)
6. [Módulo 6 — Automação e Outbox Pattern](#6-automação-e-outbox-pattern)
7. [Módulo 7 — IA e Assistente Generativo](#7-ia-e-assistente-generativo)
8. [Módulo 8 — Produtos, Catálogo e Itens de Oportunidade](#8-produtos-catálogo-e-itens-de-oportunidade)
9. [Módulo 9 — Arquivos, Anexos e Armazenamento](#9-arquivos-anexos-e-armazenamento)
10. [Módulo 10 — Dashboards e Relatórios Comerciais](#10-dashboards-e-relatórios-comerciais)
11. [Módulo 11 — Customização e Campos Personalizados](#11-customização-e-campos-personalizados)
12. [Módulo 12 — Gestão de Usuários, Times e Permissões](#12-gestão-de-usuários-times-e-permissões)
13. [Módulo 13 — Integrações e Webhooks Externos](#13-integrações-e-webhooks-externos)
14. [Módulo 14 — Segurança, Auditoria e Autenticação](#14-segurança-auditoria-e-autenticação)

---

## 1. Leads, Contatos e Organizações

### 1.1 Leads
- **`POST /api/crm/leads`**
  - **Permissão**: `crm.leads.create`
  - **Body**: `{ "name": "string", "email": "string?", "phone": "string?", "companyName": "string?" }`
  - **Retorno**: `200 OK` -> `{ "id": "uuid", "name": "string", ... }`
- **`GET /api/crm/leads`**
  - **Permissão**: `crm.leads.read`
  - **Query**: `pageNumber=1&pageSize=20&status=New`
  - **Retorno**: `200 OK` -> `PaginatedList<LeadDto>`
- **`GET /api/crm/leads/{id}`**
  - **Permissão**: `crm.leads.read`
  - **Retorno**: `200 OK` -> `LeadDto`
- **`PUT /api/crm/leads/{id}`**
  - **Permissão**: `crm.leads.update`
  - **Body**: `{ "name": "string", "email": "string?", "phone": "string?", "companyName": "string?" }`
  - **Retorno**: `200 OK` -> `LeadDto`
- **`POST /api/crm/leads/{id}/qualify`**
  - **Permissão**: `crm.leads.update`
  - **Retorno**: `200 OK` -> `LeadDto`
- **`POST /api/crm/leads/{id}/disqualify`**
  - **Permissão**: `crm.leads.update`
  - **Body**: `{ "reason": "string" }`
  - **Retorno**: `200 OK` -> `LeadDto`
- **`POST /api/crm/leads/{id}/convert`**
  - **Permissão**: `crm.leads.update`
  - **Body**: `{ "createOpportunity": true, "opportunityName": "string?", "pipelineId": "uuid?", "stageId": "uuid?", "amount": 1000.0 }`
  - **Retorno**: `200 OK` -> `{ "contactId": "uuid", "organizationId": "uuid?", "opportunityId": "uuid?" }`

### 1.2 Contatos & Organizações
- **`POST /api/crm/contacts`** / **`GET /api/crm/contacts`** / **`GET /api/crm/contacts/{id}`** / **`PUT /api/crm/contacts/{id}`**
- **`POST /api/crm/organizations`** / **`GET /api/crm/organizations`** / **`GET /api/crm/organizations/{id}`**

---

## 2. Pipelines, Estágios e Oportunidades

### 2.1 Pipelines & Estágios
- **`POST /api/crm/pipelines`**
  - **Permissão**: `crm.pipelines.manage`
  - **Body**: `{ "name": "Pipeline Comercial", "stages": [ { "name": "Prospecção", "orderIndex": 0 }, { "name": "Proposta", "orderIndex": 1 } ] }`
- **`GET /api/crm/pipelines`** / **`GET /api/crm/pipelines/{id}`**
  - **Permissão**: `crm.pipelines.read`
- **`POST /api/crm/pipelines/{id}/stages`**
  - **Body**: `{ "name": "Negociação", "orderIndex": 2 }`
- **`PUT /api/crm/pipelines/{id}/stages/{stageId}`**
- **`PUT /api/crm/pipelines/{id}/stages/reorder`**
  - **Body**: `{ "stageIds": ["uuid", "uuid", "uuid"] }`

### 2.2 Oportunidades
- **`POST /api/crm/opportunities`**
  - **Permissão**: `crm.opportunities.create`
  - **Body**: `{ "name": "Plano Enterprise", "amount": 12000.0, "currency": "BRL", "pipelineId": "uuid", "pipelineStageId": "uuid", "leadId": "uuid?", "contactId": "uuid?" }`
- **`GET /api/crm/opportunities`** / **`GET /api/crm/opportunities/{id}`**
  - **Permissão**: `crm.opportunities.read`
- **`PUT /api/crm/opportunities/{id}`**
- **`POST /api/crm/opportunities/{id}/move-stage`**
  - **Body**: `{ "newStageId": "uuid" }`
- **`POST /api/crm/opportunities/{id}/mark-won`**
- **`POST /api/crm/opportunities/{id}/mark-lost`**
  - **Body**: `{ "reason": "string" }`

---

## 3. Calendário, Agendamentos e Tarefas

### 3.1 Tarefas (Tasks)
- **`POST /api/crm/tasks`**
  - **Permissão**: `crm.tasks.create`
  - **Body**: `{ "title": "Follow-up Proposta", "description": "Ligar para decisor", "priority": "High", "dueAt": "2026-10-01T14:00:00Z", "assignedToId": "uuid?", "leadId": "uuid?" }`
- **`GET /api/crm/tasks`**
  - **Permissão**: `crm.tasks.read`
  - **Query**: `pageNumber=1&pageSize=20&status=Pending&assignedToId=uuid?`
- **`GET /api/crm/tasks/{id}`**
- **`PUT /api/crm/tasks/{id}`**
- **`POST /api/crm/tasks/{id}/complete`**
- **`POST /api/crm/tasks/{id}/cancel`**

### 3.2 Eventos de Calendário (Events)
- **`POST /api/crm/events`**
  - **Permissão**: `crm.events.create`
  - **Body**: `{ "title": "Reunião de Demonstração", "startAt": "2026-10-01T15:00:00Z", "endAt": "2026-10-01T16:00:00Z", "location": "Google Meet", "leadId": "uuid?" }`
- **`GET /api/crm/events`**
  - **Query**: `start=2026-10-01T00:00:00Z&end=2026-10-31T23:59:59Z`
- **`GET /api/crm/events/{id}`**
- **`PUT /api/crm/events/{id}`**
- **`POST /api/crm/events/{id}/cancel`**

---

## 4. Comunicações e Templates

### 4.1 Mensagens
- **`POST /api/crm/communication/messages`**
  - **Permissão**: `crm.communication.send`
  - **Body**: `{ "channel": "WhatsApp"|"Email"|"Sms", "recipient": "+5511999998888", "content": "Olá, sua proposta está pronta.", "direction": "Outbound", "leadId": "uuid?" }`
- **`GET /api/crm/communication/messages`**
  - **Permissão**: `crm.communication.read`
  - **Query**: `pageNumber=1&pageSize=50&channel=WhatsApp&leadId=uuid?`
- **`GET /api/crm/communication/messages/{id}`**

### 4.2 Templates de Mensagens
- **`POST /api/crm/communication/templates`**
  - **Permissão**: `crm.communication.manage`
  - **Body**: `{ "name": "Boas-vindas Lead", "channel": "WhatsApp", "subject": null, "body": "Olá {{lead.name}}, obrigado pelo contato!" }`
- **`GET /api/crm/communication/templates`**
- **`GET /api/crm/communication/templates/{id}`**
- **`PUT /api/crm/communication/templates/{id}`**
- **`DELETE /api/crm/communication/templates/{id}`**

---

## 5. Formulários de Captura e Ingestão Pública

### 5.1 Gestão de Formulários (Autenticado)
- **`POST /api/crm/forms`**
  - **Permissão**: `crm.forms.manage`
  - **Body**: `{ "name": "Formulário Landing Page", "description": "Captura Inbound", "schemaJson": "{\"fields\":[\"name\",\"email\"]}", "targetPipelineId": "uuid?", "targetStageId": "uuid?" }`
- **`GET /api/crm/forms`** / **`GET /api/crm/forms/{id}`** / **`PUT /api/crm/forms/{id}`** / **`DELETE /api/crm/forms/{id}`**

### 5.2 Submissão Pública (Anônimo)
- **`POST /api/public/forms/{token}/submit`**
  - **Anonimato**: Permitido (`[AllowAnonymous]`)
  - **Body**: `{ "payload": { "name": "Carlos Lead", "email": "carlos@gmail.com", "phone": "+5511988887777", "company": "Empresa XPTO" } }`
  - **Comportamento**: Localiza formulário por `Token`, resolve `TenantId`, cria `Lead` isolado no tenant e registra `FormSubmission`.
  - **Retorno**: `200 OK` -> `{ "message": "Form submission accepted.", "leadId": "uuid" }`

---

## 6. Automação e Outbox Pattern

### 6.1 Regras de Automação
- **`POST /api/crm/automations/rules`**
  - **Permissão**: `crm.automations.manage`
  - **Body**: `{ "name": "Novo Lead WhatsApp", "triggerEvent": "LeadCreated", "actionType": "SendWhatsApp", "actionPayloadJson": "{\"templateId\":\"uuid\"}" }`
- **`GET /api/crm/automations/rules`** / **`GET /api/crm/automations/rules/{id}`** / **`PUT /api/crm/automations/rules/{id}`** / **`DELETE /api/crm/automations/rules/{id}`**

### 6.2 Monitoramento de Outbox
- **`GET /api/crm/automations/outbox`**
  - **Permissão**: `crm.automations.read`
  - **Query**: `status=Pending&pageNumber=1&pageSize=50`
  - **Retorno**: Mensagens pendentes/processadas do padrão Outbox transacional (`CrmOutboxMessage`).

---

## 7. IA e Assistente Generativo

- **`POST /api/crm/ai/summarize-lead/{leadId}`**
  - **Permissão**: `crm.ai.use`
  - **Retorno**: `{ "summary": "Resumo inteligente do histórico e perfil do lead...", "model": "gemini-1.5-flash", "tokensUsed": 150 }`
- **`POST /api/crm/ai/suggest-reply`**
  - **Permissão**: `crm.ai.use`
  - **Body**: `{ "incomingMessage": "Quanto custa o plano enterprise e como funciona a implantação?", "tone": "professional"|"friendly"|"concise" }`
  - **Retorno**: `{ "suggestedReply": "string", "tone": "professional", "tokensUsed": 85 }`
- **`POST /api/crm/ai/extract-data`**
  - **Permissão**: `crm.ai.use`
  - **Body**: `{ "rawText": "Olá, meu nome é Ana Souza da Tech Solutions, meu telefone é 11987654321 e email ana@tech.com" }`
  - **Retorno**: `{ "extractedFields": { "name": "Ana Souza", "email": "ana@tech.com", "phone": "11987654321", "company": "Tech Solutions" } }`
- **`GET /api/crm/ai/history`**
  - **Permissão**: `crm.ai.use`
  - **Query**: `leadId=uuid?&pageNumber=1&pageSize=20`

---

## 8. Produtos, Catálogo e Itens de Oportunidade

### 8.1 Produtos e Serviços
- **`POST /api/crm/products`**
  - **Permissão**: `crm.products.create`
  - **Body**: `{ "name": "Licença SaaS Anual", "sku": "SAAS-ANNUAL-01", "category": "Software", "type": "Subscription", "unitPrice": 1200.0, "currency": "BRL", "billingFrequency": "yearly", "description": "Acesso anual completo" }`
- **`GET /api/crm/products`** / **`GET /api/crm/products/{id}`** / **`PUT /api/crm/products/{id}`** / **`DELETE /api/crm/products/{id}`**

### 8.2 Itens de Oportunidade (Deal Line Items)
- **`POST /api/crm/opportunities/{id}/items`**
  - **Permissão**: `crm.opportunities.update`
  - **Body**: `{ "productId": "uuid?", "description": "Customização n8n", "unitPrice": 1500.0, "quantity": 2, "discount": 200.0 }`
- **`DELETE /api/crm/opportunities/{id}/items/{itemId}`**

---

## 9. Arquivos, Anexos e Armazenamento

- **`POST /api/crm/files/upload`**
  - **Permissão**: `crm.files.upload`
  - **Content-Type**: `multipart/form-data`
  - **Form Data**: `file` (binary), `leadId` (uuid?), `contactId` (uuid?), `opportunityId` (uuid?)
  - **Retorno**: `200 OK` -> `{ "id": "uuid", "fileName": "proposta.pdf", "fileSize": 1048576, "storageKey": "tenants/.../proposta.pdf" }`
- **`GET /api/crm/files`**
  - **Query**: `leadId=uuid?&opportunityId=uuid?`
- **`GET /api/crm/files/{id}`**
- **`GET /api/crm/files/{id}/download`**
  - Retorna o arquivo binário com Content-Disposition attachment.
- **`DELETE /api/crm/files/{id}`**

---

## 10. Dashboards e Relatórios Comerciais

- **`GET /api/crm/dashboard`**
  - **Permissão**: `crm.reports.read`
  - **Retorno**: `{ "summary": [...], "funnel": [...], "leadSources": [...], "recentEvents": [...], "upcomingTasks": [...] }`
- **`GET /api/crm/reports`**
  - **Permissão**: `crm.reports.read`
  - **Query**: `period=last_30_days|this_month|this_quarter`
  - **Retorno**: `{ "overview": { "totalRevenue": "R$ 150.000,00", "avgDealSize": "R$ 15.000,00", "winRate": "33.3%", "avgSalesCycle": "19 dias" }, "sourcesRoi": [...], "funnelStages": [...], "lossReasons": [...] }`

---

## 11. Customização e Campos Personalizados

- **`POST /api/crm/customization/fields`**
  - **Permissão**: `crm.customization.manage`
  - **Body**: `{ "entityType": "Lead"|"Contact"|"Opportunity", "name": "Segmento Mercado", "fieldKey": "market_segment", "dataType": "Select", "isRequired": false, "optionsJson": "[\"Varejo\",\"Saúde\",\"Tech\"]" }`
- **`GET /api/crm/customization/fields`**
  - **Query**: `entityType=Lead`
- **`GET /api/crm/customization/fields/{id}`** / **`PUT /api/crm/customization/fields/{id}`** / **`DELETE /api/crm/customization/fields/{id}`**
- **`POST /api/crm/customization/values`**
  - **Body**: `{ "customFieldDefinitionId": "uuid", "entityId": "uuid", "value": "Saúde" }`
- **`GET /api/crm/customization/values?entityId=uuid`**

---

## 12. Gestão de Usuários, Times e Permissões

- **`POST /api/crm/teams`**
  - **Permissão**: `crm.users.manage`
  - **Body**: `{ "name": "Vendas Outbound", "description": "Equipe de SDRs", "leaderId": "uuid?" }`
- **`GET /api/crm/teams`** / **`GET /api/crm/teams/{id}`** / **`PUT /api/crm/teams/{id}`** / **`DELETE /api/crm/teams/{id}`**
- **`POST /api/crm/teams/{id}/members`**
  - **Body**: `{ "userId": "uuid" }`
- **`DELETE /api/crm/teams/{id}/members/{userId}`**
- **`GET /api/crm/users`**
  - **Permissão**: `crm.users.read`
- **`GET /api/crm/users/{id}/permissions`**
  - **Permissão**: `crm.users.manage`

---

## 13. Integrações e Webhooks Externos

### 13.1 Conexões de Integração (Autenticado)
- **`POST /api/crm/integrations`**
  - **Permissão**: `crm.integrations.manage`
  - **Body**: `{ "name": "WhatsApp Evolution API", "provider": "EvolutionApi", "settingsJson": "{\"apiKey\":\"secret\",\"instanceUrl\":\"https://...\"}", "isEnabled": true }`
- **`GET /api/crm/integrations`** / **`GET /api/crm/integrations/{id}`** / **`PUT /api/crm/integrations/{id}`** / **`DELETE /api/crm/integrations/{id}`**

### 13.2 Webhook Inbound Público
- **`POST /api/public/webhooks/{token}`**
  - **Anonimato**: Permitido (`[AllowAnonymous]`)
  - **Headers**: `X-Provider: EvolutionApi|Zapier|Custom` (opcional)
  - **Body**: JSON livre de payload externo
  - **Comportamento**: Localiza conexão pelo `WebhookToken`, isola o tenant, persiste o evento em `WebhookEventLog` para processamento e dispara autoinvocação de regras se aplicável.
  - **Retorno**: `200 OK` -> `{ "message": "Webhook processed successfully.", "logId": "uuid" }`
- **`GET /api/crm/integrations/webhooks/logs`**
  - **Permissão**: `crm.integrations.read`

---

## 14. Segurança, Auditoria e Autenticação

- **`POST /api/auth/register`** (Público, provisionamento de novo Tenant SaaS e User inicial)
- **`POST /api/auth/login`** (Público, emissão de JWT com claims de Tenant e Permissões)
- **`GET /api/auth/me`** (Perfil, permissões e Tenant do usuário logado)
- **`POST /api/auth/logout`**
- **`GET /api/audit-logs`** (Auditoria de trilha e mutações de dados via `Foundation.Auditing`)
- **`POST /api/crm/activities`** / **`GET /api/crm/activities`** / **`GET /api/crm/activities/{id}`** (Timeline comercial)
