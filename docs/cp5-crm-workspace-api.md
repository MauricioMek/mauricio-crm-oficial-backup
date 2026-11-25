# Checkpoint 5-B — CRM Workspace API

Base path: `/api/crm`. All endpoints require a bearer token and resolve the tenant from the authenticated membership. Client-supplied tenant IDs are never accepted. IDs outside the current tenant are treated as unavailable; association validation returns `400` without disclosing the foreign record.

Paged responses use `{ items, totalCount, pageNumber, pageSize, totalPages }`. `pageNumber` defaults to 1 and `pageSize` is capped at 100. Validation failures use the existing ProblemDetails/validation pipeline or `{ error, message }` command response. Enum values are serialized using the API's current numeric JSON convention.

## Leads

| Method | Route | Permission | Request / filters | Response | Important rules |
|---|---|---|---|---|---|
| POST | `/leads` | `crm.leads.create` | `{ name, email?, phone?, companyName? }` | `201 { id }` | Creates with `New` status. |
| GET | `/leads/{id}` | `crm.leads.read` | — | Lead detail | Tenant-scoped. |
| GET | `/leads` | `crm.leads.read` | `pageNumber`, `pageSize`, `searchTerm`, `status`, `createdFrom`, `createdTo` | Paged lead summaries | Search covers name, email, phone and company. |
| PUT | `/leads/{id}` | `crm.leads.update` | `{ name, email?, phone?, companyName?, notes? }` | `200` | Explicit fields only. |
| PUT | `/leads/{id}/qualify` | `crm.leads.update` | — | `200` | Converted or lost leads cannot be qualified. |
| PUT | `/leads/{id}/disqualify` | `crm.leads.update` | `{ reason? }` | `200` | Converted leads cannot be lost. Reason is retained in notes. |
| POST | `/leads/{id}/convert` | `crm.leads.update` | `{ pipelineId, pipelineStageId, createContact?, existingContactId?, existingOrganizationId?, organizationName?, opportunityName?, opportunityAmount?, opportunityCurrency? }` | `{ leadId, contactId?, organizationId?, opportunityId }` | Atomic. Pipeline/stage and all associations must belong to the tenant. Stage must belong to pipeline. |

## Contacts

| Method | Route | Permission | Request / filters | Response | Important rules |
|---|---|---|---|---|---|
| POST | `/contacts` | `crm.contacts.create` | `{ name, email?, phone?, organizationId? }` | `201 { id }` | Organization must be visible in the tenant. |
| GET | `/contacts/{id}` | `crm.contacts.read` | — | Contact, organization display data, opportunity summaries, 20 most recent activities | Cross-aggregate data is a read projection, not aggregate loading. |
| GET | `/contacts` | `crm.contacts.read` | `pageNumber`, `pageSize`, `searchTerm`, `organizationId` | Paged contact summaries | Search covers name, email and phone. |
| PUT | `/contacts/{id}` | `crm.contacts.update` | `{ name, email?, phone?, organizationId? }` | `200` | A null organization removes the association. |

## Organizations

| Method | Route | Permission | Request / filters | Response | Important rules |
|---|---|---|---|---|---|
| POST | `/organizations` | `crm.organizations.create` | `{ name, industry?, website? }` | `201 { id }` | No fiscal or country-specific field is required. |
| GET | `/organizations/{id}` | `crm.organizations.read` | — | Organization, contacts, opportunity summaries, 20 most recent activities | Operational 360° projection. |
| GET | `/organizations` | `crm.organizations.read` | `pageNumber`, `pageSize`, `searchTerm` | Paged organization summaries | Search covers name, industry and website. |
| PUT | `/organizations/{id}` | `crm.organizations.update` | `{ name, industry?, website? }` | `200` | Explicit fields only. |

## Pipelines and board

| Method | Route | Permission | Request / filters | Response | Important rules |
|---|---|---|---|---|---|
| GET | `/pipelines` | `crm.pipeline.read` | `activeOnly` (default true) | Pipeline summaries | Pass false to include inactive pipelines. |
| GET | `/pipelines/{id}` | `crm.pipeline.read` | — | Pipeline with stages ordered by `orderIndex` | Tenant-scoped. |
| GET | `/pipelines/{id}/board` | `crm.pipeline.read` | — | Pipeline → ordered stages → opportunity cards | One focused Kanban read. Cards include money, status, contact/organization summaries and timestamps. |
| POST | `/pipelines` | `crm.pipeline.manage` | `{ name, initialStages? }` | `201 { id }` | Initial stage order follows array order. |
| POST | `/pipelines/{id}/stages` | `crm.pipeline.manage` | `{ name, orderIndex }` | `200` | Order index must be non-negative and unique in the pipeline. |
| PUT | `/pipelines/{id}/stages/{stageId}/rename` | `crm.pipeline.manage` | `{ newName }` | `200` | Stage must belong to pipeline. |
| PUT | `/pipelines/{id}/stages/{stageId}/reorder` | `crm.pipeline.manage` | `{ newOrderIndex }` | `200` | Moves the stage and compacts all stage indexes to a contiguous zero-based order. Stage/pipeline relationship is enforced. |

## Opportunities

| Method | Route | Permission | Request / filters | Response | Important rules |
|---|---|---|---|---|---|
| POST | `/opportunities` | `crm.opportunities.create` | `{ name, amount, currency, pipelineId, pipelineStageId, leadId?, contactId?, organizationId? }` | `201 { id }` | Uses Foundation `Money`; three-letter currency; stage belongs to pipeline; associations are tenant-scoped. |
| GET | `/opportunities/{id}` | `crm.opportunities.read` | — | Opportunity with pipeline, stage, lead/contact/organization display data and 20 most recent activities | Operational detail projection. |
| GET | `/opportunities` | `crm.opportunities.read` | `pageNumber`, `pageSize`, `searchTerm`, `pipelineId`, `stageId`, `status`, `contactId`, `organizationId` | Paged opportunity summaries | Filters can be combined. |
| PUT | `/opportunities/{id}` | `crm.opportunities.update` | `{ name, amount, currency, contactId?, organizationId? }` | `200` | Only open opportunities are editable. Pipeline/stage/lead are not mass-assigned. |
| PUT | `/opportunities/{id}/stage` | `crm.opportunities.update` | `{ newStageId }` | `200` | Destination belongs to the opportunity pipeline. Only open opportunities can move. |
| PUT | `/opportunities/{id}/won` | `crm.opportunities.update` | — | `200` | Closes as won; no implicit reopen. |
| PUT | `/opportunities/{id}/lost` | `crm.opportunities.update` | `{ reason }` | `200` | Non-empty reason required; no implicit reopen. |

## Activity timeline

| Method | Route | Permission | Request / filters | Response | Important rules |
|---|---|---|---|---|---|
| POST | `/activities` | `crm.activities.create` | `{ type, title, description?, occurredAt?, leadId?, contactId?, opportunityId?, organizationId? }` | `200 { id, message }` | At least one related CRM entity is required. Every supplied association must be tenant-visible. |
| GET | `/activities` | `crm.activities.read` | `pageNumber`, `pageSize`, `leadId`, `contactId`, `opportunityId`, `organizationId`, `type`, `from`, `to` | Paged timeline | Reverse chronological by `occurredAt`; filters can be combined. |

## End-to-end workflow

1. Create a lead with `POST /leads` and qualify it with `PUT /leads/{id}/qualify`.
2. Create or select a pipeline and obtain a valid stage from `GET /pipelines/{id}`.
3. Convert using `POST /leads/{id}/convert`. Use the returned contact, organization and opportunity IDs for immediate navigation.
4. Render the board with one `GET /pipelines/{id}/board` request.
5. Persist card movement with `PUT /opportunities/{id}/stage`.
6. Add business history through `POST /activities`; retrieve it globally or by related entity through `GET /activities`.
7. Close the deal using `/won` or `/lost`. Closed opportunities cannot be moved or edited and are never silently reopened.

## Error and consistency notes

- `401`: no valid authentication; `403`: permission denied; `404`: primary resource unavailable/not visible; `400`: validation, invalid association or domain transition; `500`: unexpected error through the existing exception middleware.
- Audit events remain separate from CRM activities. Create/update/transition/conversion operations record operational audit events through the existing Foundation audit integration.
- Optimistic concurrency tokens were not added in this checkpoint because the current entities and persistence model do not yet expose Foundation `VersionToken`; introducing it would be a cross-cutting migration. This remains a future hardening item.
