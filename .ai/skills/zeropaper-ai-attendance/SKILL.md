---
name: zeropaper-ai-attendance
description: Estado auditado do atendimento de IA do Zero Paper no PC. Use ao comparar ou portar o WhatsApp com IA do Zero Paper para o M2K.
---

# Atendimento de IA do Zero Paper (auditoria 2026-10-28)

Fonte lida: `C:\Users\Alexssander\Desktop\Programação\ZeroPaper`. A pasta `Documents\ZeroPaper` só tem previews.

## Onde a resposta nasce

No backend, não no n8n. `WhatsAppIntegrationService` grava a mensagem recebida e chama `AiAssistantService.GenerateReplyAsync`. A OpenAI é a API Responses (`POST responses`), modelo da unidade ou o padrão da config, chave `OPENAI_API_KEY`.

## O que entra no prompt

`BuildSystemPrompt` em `backend/Services/AiAssistantService.cs`:

- Nome da unidade, português do Brasil, 2 a 4 frases, 1 a 3 emojis.
- Não inventa item, preço, taxa, prazo nem confirma pagamento.
- Não faz cardápio no WhatsApp; manda o link oficial de pedido.
- Horário da unidade: fora da janela responde sem chamar o modelo.
- Pix só se o cliente perguntar, e a conferência é manual.
- Saudação, redirecionamento e fallback configurados na unidade.
- O texto livre da unidade vai no final (`AiAssistantSystemPrompt`).
- Histórico: últimas 10 falas. Na primeira mensagem, pede abertura curta; nas seguintes, proíbe repetir saudação.
- Contexto seguro do cliente (pedido/entrega) entra como mensagem à parte.

## Quando não chama a IA

- Assistente desligado (`EnableAiAssistant`).
- Fora do horário (resposta fixa).
- Pedido rastreável (texto montado no código).
- Falha da OpenAI: usa `AiAssistantFallbackMessage`.
- Fusível: muitas respostas automáticas em janela curta desligam o assistente.

## O que não portar para o M2K

Pix, link de cardápio, rastreio de pedido e regra de delivery de restaurante. O M2K é CRM. Frete e prazo só entram se o tenant vender com entrega.

## Frete e prazo (lidos em 2026-10-28)

Não existe tabela de bairro. `DeliveryFreightService.QuoteAsync` usa CEP de origem da unidade, CEP de destino com 8 dígitos, taxa base, franquia de km e preço por km. Distância vem de provedor (`approximate`: ViaCEP + Nominatim) com cache por empresa em `DeliveryDistanceCache`. A km cobrada é `teto(distância) - franquia`, também com teto. Valor = taxa base + km cobrada × preço/km, arredondado em 2 casas.

Prazo não é calculado. São dois inteiros na empresa: `PickupEstimatedMinutes` e `DeliveryEstimatedMinutes`. O prompt manda citar só se o cliente perguntar. Se estiver vazio, a IA diz que a unidade não informou.

Controle de conversa que evita alucinação: horário e dia fecham a loja sem chamar o modelo; histórico de 10 falas; saudação só na primeira; fallback se a OpenAI falhar; fusível de 5 respostas automáticas em 1 minuto desliga o assistente; pedido rastreável responde com texto fixo, sem modelo.
