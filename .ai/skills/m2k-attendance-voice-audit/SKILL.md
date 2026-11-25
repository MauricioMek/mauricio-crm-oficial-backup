---
name: m2k-attendance-voice-audit
description: Auditoria da voz do atendimento WhatsApp. Compara o prompt fixo do Zero Paper com o tom escolhível do Teste IA no M2K. Use antes de mudar tom, prompt ou a resposta automática.
---

# Voz do atendimento: Zero Paper e M2K (2026-10-30)

Pesquisa lida em `C:\Users\Alexssander\Desktop\Programação\ZeroPaper\backend\Services\AiAssistantService.cs` (`BuildSystemPrompt`) e no M2K em `wwwroot/app.js` (`#waHubAiTone`), `CrmAiService.SuggestReplyAsync` e `WhatsAppAssistantPrompt`.

## O que diferencia

| Critério | Zero Paper | M2K hoje |
|---|---|---|
| Quem fala com o cliente no WhatsApp | OpenAI Responses, um prompt só | n8n, prompt genérico de extração (`resposta`, `nome`, `intencao`). O `assistant-context` já tem prompt fixo, mas o fluxo publicado não usa |
| Tom | Fixo no código: cordial, curto, 2 a 4 frases, poucos emojis. A empresa só acrescenta instruções | O Teste IA deixa escolher Profissional, Amigável ou Objetivo. Isso troca o texto inteiro da sugestão |
| O que o tom troca | Nada. Não existe seletor | `CrmAiService` devolve um modelo pronto em português, sem chamar a OpenAI. Não é a conversa real do WhatsApp |
| Continuidade | Últimas 10 falas; saudação só na primeira | O Teste IA não tem histórico. O contexto do WhatsApp tem 8 falas, ainda não ligadas ao n8n |
| Fatos | Horário, prazo, frete e Pix entram como texto já decidido. A IA não escolhe o tom nem recalcula | Janela, prazo e frete existem no contexto. A conversa ao vivo ainda não recebe isso |
| Risco do tom | Não há | Dois estados: o teste mostra um tom e o WhatsApp responde com outro |

## Correção pedida

Concluída. O select `#waHubAiTone` saiu. `SuggestReplyAsync` não recebe tom. A sugestão inclui `Tenant.WhatsappAiInstructions` e segue a voz fixa: português, cordial, sem inventar preço ou prazo.
