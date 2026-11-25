# Cursor Work Log

> **Agent:** Cursor (Builder / Frontend & Fullstack)  
> **Repository:** M2K n8n SaaS  
> **Purpose:** Append-only log tracking commits and features authored by Cursor.

| Date (UTC) | Task | Commit | Scope / Description | Handoff Manifest |
|---|---|---|---|---|
| 2026-10-14 | TASK-EVOLUTION-WHATSAPP | 76b1a1d | Evolution API v2.3.7 local na porta 8082, cache local sem Redis, script de QR e workflow n8n para /api/public/leads | .ai/handoffs/TASK-EVOLUTION-WHATSAPP.yaml |
| 2026-10-20 | TASK-WHATSAPP-CRM-UI | PARTIAL | Kanban com badge WhatsApp, última mensagem e waButton; conversa no modal da oportunidade; inbox lê /api/crm/communication/messages com balões wa-in/wa-out. Frontend 111/111. Sem commit. | — |
| 2026-10-21 | TASK-EVOLUTION-QR | PARTIAL | QR nativo por tenant em /app/whatsapp: GET status, POST prepare e POST disconnect na Evolution (instância m2k-{slug}, webhook n8n). Backend 137 e frontend verdes. Sem commit. | — |
| 2026-10-22 | TASK-EVOLUTION-QR-REFRESH | PARTIAL | Status busca QR vivo em instance/connect enquanto não está open; após 6 falhas faz logout e novo QR. A tela troca a imagem e mostra "QR Code atualizado". Polling limpo ao sair de /app/whatsapp. Sem commit. | — |
| 2026-10-22 | TASK-WHATSAPP-LIFECYCLE | PARTIAL | Status devolve o QR rotacionado; polling de 8s atualiza a imagem e morre ao sair do WhatsApp. Webhook resolve tenant zerado pelo slug da instância m2k-{slug}. Workflow n8n deixa de exigir TENANT_ID fixo e repassa instance. Sem commit. | — |
| 2026-10-26 | TASK-WHATSAPP-CHATBOT | PARTIAL | Workflow n8n pede resposta+resumo ao gpt-4o-mini, devolve texto via Evolution sendText e grava lead no webhook. Publicado GyetCwpAQPqSPzza. OPENAI_API_KEY ausente na máquina. Sem commit. | — |
| 2026-10-27 | TASK-AI-ON-EVERY-PLAN | cc8d9a8 | PlanModule.Ai em Basic, Professional e Custom. Migration liga o bit 32. Respostas sugeridas do CRM em português do Brasil. | .ai/handoffs/TASK-AI-ON-EVERY-PLAN.yaml |
| 2026-10-28 | TASK-WHATSAPP-AI-OFF | 6cf594c | A lista de silêncio não era consultada pelo workflow publicado. O n8n agora pergunta /whatsapp/ignored antes da IA. Botão Desativar inteligência artificial grava WhatsappAiEnabled e silencia todo mundo. | .ai/handoffs/TASK-WHATSAPP-AI-OFF.yaml |
| 2026-10-28 | TASK-WA-AI-CONTEXT | 2a33f27 | Auditoria Zero Paper vs M2K em duas skills. Instruções da empresa e POST assistant-context (prompt, fallback, últimas falas). O node OpenAI do n8n ainda não consome esse contexto. | .ai/handoffs/TASK-WA-AI-CONTEXT.yaml |
| 2026-10-28 | TASK-ZP-M2K-FREIGHT-GAP | cb57f85 | Diagnóstico sem código de negócio. Zero Paper cobra frete por CEP/km com cache, prazo é minuto configurado, conversa tem janela e fusível. M2K não tem nada disso. Checklist na skill m2k-assistant-context-evolution. | .ai/skills/m2k-assistant-context-evolution/SKILL.md |
| 2026-10-28 | TASK-WA-SERVICE-WINDOW | 546b900 | Parte 1: janela, prazos de retirada/entrega e fusível por número no assistant-context. Frete ficou para a parte seguinte. | .ai/handoffs/TASK-WA-SERVICE-WINDOW.yaml |
| 2026-10-28 | TASK-WA-FREIGHT | 93f6702 | Parte 2: frete por CEP com cache e objeto freight no assistant-context. Sem tela e sem o n8n lendo o campo. | .ai/handoffs/TASK-WA-FREIGHT.yaml |
| 2026-10-30 | TASK-WA-VOICE-AUDIT | a46732b | Auditoria da voz: Zero Paper tem tom fixo; M2K deixa o Teste IA escolher Profissional, Amigável ou Objetivo, e essa sugestão não é a conversa do WhatsApp. | .ai/skills/m2k-attendance-voice-audit/SKILL.md |
| 2026-10-30 | TASK-WA-VOICE-UNIFY | b84b217 | Seletor de tom removido. A sugestão usa voz fixa e as instruções da empresa. | .ai/handoffs/TASK-WA-VOICE-UNIFY.yaml |
| 2026-10-30 | TASK-WA-24-7 | 85ffe3e | Prompt cita o nome da empresa. Fora do expediente a IA acolhe e informa o horário em vez de ficar muda. | .ai/handoffs/TASK-WA-24-7.yaml |
| 2026-10-30 | TASK-WA-CATALOG-LINK | b1012e2 | Prompt e DTO levam o link do catálogo /catalog.html?c={slug}. A IA se apresenta com o nome da empresa e reenvia o link em intenção de compra. | .ai/handoffs/TASK-WA-CATALOG-LINK.yaml |
| 2026-10-30 | TASK-WA-CATALOG-HUB | 7c07010 | Tela de produtos mostra o link do catálogo, copiar, visualizar e a cor/tema gravados em catalog-appearance. | .ai/handoffs/TASK-WA-CATALOG-HUB.yaml |
| 2026-11-02 | TASK-PERSONAL-LINK | ca2e88d | Telefone normalizado ancora um código pessoal por tenant. O catalogUrl da IA leva esse código e o endpoint público devolve nome mascarado e último endereço. | .ai/handoffs/TASK-PERSONAL-LINK.yaml |
| 2026-11-02 | TASK-CATALOG-WELCOME | 88cab82 | O catálogo em /d/{código} e ?k= cumprimenta o cliente e preenche nome, WhatsApp e endereço. A lembrança no aparelho só grava com o checkbox. | .ai/handoffs/TASK-CATALOG-WELCOME.yaml |
| 2026-11-06 | TASK-SIDEBAR-COLLAPSIBLE-AND-NAV-REDESIGN | — | Sidebar: SVG no lugar do glifo ab/bb, grupos em acordeão com Operação do Lojista aberto e o resto fechado no localStorage. Sem commit. | .ai/handoffs/TASK-SIDEBAR-COLLAPSIBLE-AND-NAV-REDESIGN.yaml |
| 2026-11-06 | TASK-ORDERS-LIVE-TEST-SIMULATOR | — | Esteira: atalho do cardápio e POST simulate-test com tag Teste e bip. Sem commit. | .ai/handoffs/TASK-ORDERS-LIVE-TEST-SIMULATOR.yaml |
| 2026-11-06 | TASK-PROFILE-PAGE-REDESIGN | — | Perfil virou a página /app/profile com abas Meu Perfil e Minha Empresa. O modal openProfileModal saiu. Sem commit. | .ai/handoffs/TASK-PROFILE-PAGE-REDESIGN.yaml |
| 2026-11-06 | TASK-PROFILE-FULLWIDTH-REDESIGN | — | Perfil em 1300px. Abas isoladas com hidden de verdade. Segurança da conta separada. Sem commit. | .ai/handoffs/TASK-PROFILE-FULLWIDTH-REDESIGN.yaml |
| 2026-11-09 | HTTP-SECURITY-HEADERS | — | SecurityHeadersMiddleware: nosniff, SAMEORIGIN, referrer, permissions e CSP com unsafe-inline para o SPA e Google Fonts. Sem commit. | — |
| 2026-11-10 | META-AI-BRIDGE | — | Webhook da Meta dispara o contexto da IA e responde pelo canal da empresa. SimulationMode no Development não chama a Graph API e grava a saída como simulada. Sem commit. | — |
