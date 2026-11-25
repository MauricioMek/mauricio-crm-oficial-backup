---
name: m2k-whatsapp-ai-attendance
description: Estado auditado do atendimento de WhatsApp com IA do M2K e o que ainda falta frente ao Zero Paper. Use antes de alterar o fluxo n8n, o prompt ou o botão de desligar a IA.
---

# Atendimento de IA do M2K (auditoria 2026-10-28)

## Onde a resposta nasce

No n8n, workflow `M2K - WhatsApp Lead (Evolution)`, id `GyetCwpAQPqSPzza`. Caminho publicado: Webhook, filtro de recebidas, mapear, verificar lista de silêncio, só então áudio/texto, OpenAI e `message/sendText` na Evolution. O CRM grava o lead no webhook `/api/public/webhooks/whatsapp`. O botão Teste IA do CRM (`CrmAiService`) é um texto pronto, não é a conversa do WhatsApp.

## O que já equivale ao Zero Paper

- Liga/desliga por empresa: `Tenant.WhatsappAiEnabled` e o botão do hub.
- Lista de silêncio: `WhatsappIgnoredNumbers`, conferida antes da IA. Número listado ou IA desligada faz o n8n só registrar no CRM.
- Instância `m2k-{slug}` e tenant resolvido pelo slug quando o id vem vazio.

## Adaptação iniciada nesta auditoria

`POST /api/public/webhooks/whatsapp/assistant-context` devolve `replyAllowed`, `systemPrompt`, `fallbackMessage` e `recentTurns` (até 8 mensagens do CRM). O prompt em `WhatsAppAssistantPrompt` copia as regras de CRM do Zero Paper: português, curto, sem inventar preço/prazo, saudação só na primeira fala, instruções da empresa no final. As instruções ficam em `Tenant.WhatsappAiInstructions` e no hub.

Desde a Parte 4 o workflow publicado consome esse endpoint: roteia por `cannedReply`/`replyAllowed`, chama a OpenAI com `systemPrompt`, `recentTurns` e a mensagem atual, e cai no `fallbackMessage` se a OpenAI falhar. O inbound grava a resposta enviada (`replyText`).

## Lacunas que continuam

- Chamada OpenAI segue no n8n (credencial Bearer), não no backend.
- Reenvio do mesmo webhook pela Evolution: o M2K não duplica a mensagem, mas o n8n responderia duas vezes. Ainda não há deduplicação no n8n.
- A chamada da OpenAI continua no n8n (credencial Bearer), não no backend. Transcrição de áudio segue como ponto de extensão.
- Histórico só existe depois que o webhook já gravou a mensagem anterior.

## Checklist sequencial (não pular etapa)

Regra: cálculo e texto mastigado nascem no C#. O n8n só decide enviar e chama a OpenAI com o que o endpoint devolveu. Não copie Pix, cardápio nem link de pedido.

1. Backend: ligar o node "Preparar texto" do workflow `GyetCwpAQPqSPzza` ao `POST /api/public/webhooks/whatsapp/assistant-context`. Se `replyAllowed` for false, não chamar OpenAI nem `sendText`. Se a OpenAI falhar, enviar `fallbackMessage`. Preservar a credencial Bearer.
2. Backend: campos no tenant `ServiceDays`, `ServiceStartTime`, `ServiceEndTime` (America/Sao_Paulo). O contexto passa a devolver `withinServiceWindow` e, fora da janela, `replyAllowed=false` com `cannedReply` pronto. O n8n envia esse texto e não chama o modelo.
3. Backend: `PickupEstimatedMinutes` e `DeliveryEstimatedMinutes` opcionais no tenant. O `systemPrompt` só autoriza citar esses números se o cliente perguntar prazo. Vazio significa "a empresa não informou estimativa".
4. Backend: frete por tenant, não por bairro. Campos `DeliveryFreightEnabled`, CEP de origem, taxa base, km de franquia, preço por km. Serviço de cotação com CEP de 8 dígitos, distância com cache, km cobrada = teto(distância) − franquia, valor = base + km × preço. O contexto, quando o texto tiver um CEP, devolve `freight: { available, amount, message }` já calculado. Sem CEP, `message` pede o CEP. A IA não faz conta.
5. Backend: fusível no contexto. Se a empresa teve 5 respostas automáticas no último minuto, `replyAllowed=false` e `WhatsappAiEnabled=false`.
6. n8n: uma única chamada ao contexto antes do modelo, usando `systemPrompt`, `recentTurns`, `cannedReply`, `fallbackMessage` e `freight.message`. Não recalcular frete no node.

Detalhe de execução para o agente: `.ai/skills/m2k-assistant-context-evolution/SKILL.md`.
