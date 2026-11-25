---
name: m2k-assistant-context-evolution
description: Checklist para evoluir o POST assistant-context do M2K com horário, prazo, frete por CEP e fusível, deixando o n8n só executar. Use quando for implementar frete, prazo ou controle de conversa no WhatsApp com IA.
---

# Evolução do assistant-context

Leia antes `.ai/skills/zeropaper-ai-attendance/SKILL.md` e `.ai/skills/m2k-whatsapp-ai-attendance/SKILL.md`. Não reimplemente o Zero Paper. Uma etapa por commit, na ordem abaixo. Teste focado e handoff em cada uma.

## Contrato alvo

`POST /api/public/webhooks/whatsapp/assistant-context` deve passar a responder, além do que já responde:

- `withinServiceWindow` (bool)
- `cannedReply` (string ou null): texto pronto fora do horário ou no fusível
- `estimates`: `{ pickupMinutes, deliveryMinutes }` ambos int ou null
- `freight`: `{ available, amount, currency: "BRL", message }` ou null quando a empresa não cobra frete
- `replyAllowed`: false se IA desligada, número em silêncio, fora da janela ou fusível aberto

O n8n não interpreta CEP, não soma km e não decide horário. Se `cannedReply` vier preenchido, envia esse texto. Se `replyAllowed` for false e `cannedReply` for null, não responde. Se a OpenAI falhar, envia `fallbackMessage`.

## Etapas

1. Consumir o contrato atual no workflow `GyetCwpAQPqSPzza` antes de criar campo novo.
2. Janela de atendimento no tenant. Fora do expediente `withinServiceWindow` fica falso e o `systemPrompt` manda acolher, citar o horário e avisar o retorno humano. `replyAllowed` continua verdadeiro (a IA atende 24/7). `cannedReply` fica só para o fusível. O prompt também leva o nome da empresa e o link `/catalog.html?c={slug}` para reenviar quando houver intenção de compra, catálogo ou preço.
3. Minutos estimados de retirada e entrega, só citados se o cliente perguntar. Feito na Parte 1 (`PickupEstimateMinutes`, `DeliveryEstimateMinutes`).
4. Cotação de frete por CEP. Feito na Parte 2: `DeliveryOriginZipCode`, `DeliveryBaseFee`, `DeliveryFranchiseKm`, `DeliveryPricePerKm`, cache em `delivery_distance_cache`, ViaCEP + Nominatim. O contexto devolve `freight` quando o texto recente tem CEP ou pergunta frete. Sem preço por km o campo fica null. O n8n já envia a mensagem atual; o valor chega ao modelo dentro do `systemPrompt` ("Frete já calculado pelo sistema"). Feito na Parte 4.
5. Fusível por número: 5 respostas automáticas em 1 minuto deixam `replyAllowed=false` e preenchem `cannedReply`. Feito na Parte 1. Não desliga a IA da empresa. O n8n honra o flag (envia o aviso do fusível). Só funciona porque o inbound grava a resposta enviada (`replyText`, Parte 4).

6. Interface de configuração: módulo **Atendimento Virtual** (`/app/attendance`, sidebar) com horário, prazos, frete e instruções, gravando em `PUT assistant-profile` com o bloco opcional `settings`. O hub flutuante guarda só conexão, liga/desliga da IA e lista de silêncio. Padrão em `.ai/skills/m2k-whatsapp-hub-settings/SKILL.md`.

7. Parte 4, n8n executor (feito): workflow `GyetCwpAQPqSPzza` chama `assistant-context` logo depois de mapear/normalizar a mensagem e roteia em 3 caminhos. `cannedReply` preenchido: envia o texto e não chama a OpenAI. `replyAllowed=false` sem `cannedReply` (IA desligada ou número em silêncio): só registra a mensagem no CRM. `replyAllowed=true`: OpenAI com `systemPrompt` (system), `recentTurns` e a mensagem atual (user). OpenAI com `onError: continueRegularOutput` e timeout de 25 s; em erro, timeout ou resposta vazia o cliente recebe `fallbackMessage`. Toda resposta enviada volta ao M2K em `replyText` no webhook de inbound, que a grava como mensagem de saída; sem isso o fusível nunca dispara e o histórico perde as falas do assistente.

## Armadilhas já corrigidas

- Casar telefone por `Contains(DDD + 8 últimos dígitos)` nunca acerta celular de 9 dígitos (`1199998888` não é substring de `11999998888`). Use começa com DDD e termina com os 8 dígitos.
- A cópia de teste do workflow (outro id, webhook `asstctx-test`) aponta OpenAI e Evolution para um stub local; nunca teste enviando para o WhatsApp real.

## Fora desta skill

Pix, cardápio, link de pedido, rastreio de pedido e chamar a OpenAI dentro do C#. O modelo continua no n8n.
