# Catálogo Oficial de Skills (M2K SaaS)

> **Finalidade:** Registro único e auditável de todas as skills do projeto.
> **Regra:** Quando um agente criar ou sugerir uma nova skill, ele DEVE registrar uma entrada nesta tabela com a justificativa técnica. O Auditor e o Tech Lead revisam periodicamente para aprovar, consolidar ou arquivar.

---

## 1. Registro Histórico de Skills

| Data (UTC) | Nome da Skill | Caminho | Autor / Agente | Justificativa / Problema Resolvido | Status |
|---|---|---|---|---|---|
| 2026-10-08 | `implement-feature` | `.ai/skills/implement-feature/` | Claude | Fluxo padrão de implementação autônoma orientada por intenção | Ativa |
| 2026-10-08 | `backend-domain-feature` | `.ai/skills/backend-domain-feature/` | Claude | Padrões de entidades ricas, DTOs e persistência no EF Core | Ativa |
| 2026-10-08 | `frontend-workspace` | `.ai/skills/frontend-workspace/` | Claude | Convenções de UI do CRM Shell e Design System | Ativa |
| 2026-10-08 | `database-migration` | `.ai/skills/database-migration/` | Claude | Procedimentos de migrations com EF Core e PostgreSQL | Ativa |
| 2026-10-08 | `jules-independent-qa` | `.ai/skills/jules-independent-qa/` | Claude | Protocolo de validação adversarial e regressão remota | Ativa |
| 2026-10-08 | `bug-fix` | `.ai/skills/bug-fix/` | Claude | Ciclo de correção cirúrgica com teste de regressão | Ativa |
| 2026-10-08 | `security-review` | `.ai/skills/security-review/` | Claude | Checklist de AppSec, IDOR e isolamento multi-tenant | Ativa |
| 2026-10-08 | `release-validation` | `.ai/skills/release-validation/` | Claude | Validação de prontidão para release e merge | Ativa |
| 2026-10-08 | `finish-existing-work` | `.ai/skills/finish-existing-work/` | Claude | Procedimento de retomada de tarefas interrompidas | Ativa |
| 2026-10-08 | `work-attribution` | `.ai/skills/work-attribution/` | Claude | Rastreabilidade de commits e autoria de agentes | Ativa |
| 2026-10-28 | `zeropaper-ai-attendance` | `.ai/skills/zeropaper-ai-attendance/` | Cursor | Auditoria do atendimento IA validado no Zero Paper, para não reabrir o código-fonte a cada port | Ativa |
| 2026-10-28 | `m2k-whatsapp-ai-attendance` | `.ai/skills/m2k-whatsapp-ai-attendance/` | Cursor | Estado real do WhatsApp com IA no M2K e lacunas frente ao Zero Paper | Ativa |
| 2026-10-28 | `m2k-assistant-context-evolution` | `.ai/skills/m2k-assistant-context-evolution/` | Cursor | Ordem de implementação de horário, prazo, frete por CEP e fusível no assistant-context, com o n8n só executando | Em avaliação |
| 2026-10-30 | `m2k-attendance-voice-audit` | `.ai/skills/m2k-attendance-voice-audit/` | Cursor | Diferença de voz entre o prompt fixo do Zero Paper e o seletor de tom do M2K; seletor removido | Concluída, em avaliação |
| 2026-10-29 | `m2k-whatsapp-hub-settings` | `.ai/skills/m2k-whatsapp-hub-settings/` | Claude | Padrão de configurações do atendimento (horário, prazos, frete) no hub flutuante: contrato `settings` opcional no assistant-profile e UI no estilo do Zero Paper | Em avaliação |
| 2026-11-10 | `m2k-product-logic-blueprint` | `.ai/skills/m2k-product-logic-blueprint/` | Antigravity / Alexssander | Diretriz mestre de produto: separação de fluxos de agendamento vs delivery, matriz comercial de 3 planos (Start, Pro, Enterprise), caixa simples, análise de vendas e onboarding guiado | Ativa |

---

## 2. Critérios para Aprovação de Novas Skills
1. **Reutilização Real:** Aplica-se a mais de uma feature futura (não é solução de caso único).
2. **Estabilidade:** O padrão arquitetural é validado e consolidado no repositório.
3. **Não-Redundância:** Não duplica regras já existentes em `.ai/rules/`.
