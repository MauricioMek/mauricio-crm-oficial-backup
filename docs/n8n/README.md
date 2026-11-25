# n8n local (Docker) ⇄ M2K

- Subir: `docker compose up -d m2k-n8n` — UI em http://localhost:5678 (somente loopback). No primeiro acesso o n8n pede para criar o usuário administrador.
- Saída (M2K → n8n): `N8n:BaseUrl` / `N8n:Enabled` em `appsettings.Development.json`. O `N8nAutomationClient` faz `POST {BaseUrl}webhook/{eventName}`; falhas são só logadas e nunca quebram a requisição.
- Entrada (n8n → M2K): `workflow-inbound-lead-test.json` recebe um webhook, normaliza e chama `POST http://host.docker.internal:5298/api/public/leads` (o M2K precisa estar rodando na porta 5298).

## Testar a entrada
1. n8n: *Add workflow → Import from File* → `docs/n8n/workflow-inbound-lead-test.json`. Abra o node **Webhook** e clique em *Listen for test event* (URL de teste), ou ative o workflow para usar a URL de produção.
2. Envie (troque o `tenantId` por um tenant ativo real):
```powershell
Invoke-RestMethod -Uri "http://localhost:5678/webhook-test/inbound-lead-test" -Method Post -ContentType "application/json" -Body '{"tenantId":"GUID-DO-TENANT","name":"Lead Vindo do n8n","phone":"11988887777"}'
```
Workflow ativo: use `/webhook/inbound-lead-test` em vez de `/webhook-test/...`.
3. No CRM (`/app`) o lead aparece em Leads com origem `n8n_automation`.

Observações: a imagem usa `n8nio/n8n:latest` (fixe uma versão para ambientes além do local); a porta é publicada só em `127.0.0.1` para ninguém na rede criar a conta de dono antes de você.

## WhatsApp (Evolution API) → CRM

`workflow-whatsapp-lead.json` recebe o webhook `MESSAGES_UPSERT` da Evolution (`/webhook/evolution-messages`), ignora mensagens enviadas por você e de grupos, pergunta ao M2K o que fazer (`POST /api/public/webhooks/whatsapp/assistant-context`) e só então age. O n8n não decide horário, silêncio, fusível nem frete; ele executa o que o M2K devolve:

- `cannedReply` preenchido (fora do horário ou fusível aberto): envia esse texto pelo `sendText` e **não** chama a OpenAI.
- `replyAllowed=false` sem `cannedReply` (IA desligada ou número na lista de silêncio): só registra a mensagem no CRM.
- `replyAllowed=true`: chama a OpenAI com `systemPrompt` (system), `recentTurns` (histórico) e a mensagem atual (user) e envia a resposta.
- OpenAI com erro ou timeout (25 s): o cliente recebe a `fallbackMessage` do M2K.
- Toda resposta enviada volta ao M2K em `replyText` (`POST /api/public/webhooks/whatsapp`), que a grava como mensagem de saída. É o que alimenta o fusível e o histórico.

- No node **Mapear Mensagem** troque o `TENANT_ID` pelo GUID da empresa.
- O M2K deduplica pelo telefone (ignora formatação, DDI 55 e o nono dígito): 1ª mensagem cria Lead (origem `WhatsApp`) + card na 1ª etapa ("Novo") do pipeline ativo; as seguintes entram na timeline do mesmo lead/oportunidade. O mesmo `messageId` reenviado não duplica.
- Segredo opcional: defina `WhatsApp:IngressSecret` no M2K e o mesmo valor no header `X-Webhook-Secret` do node **Enviar ao M2K**.
- Áudio: o node **Transcrever audio (extensao)** é um ponto de extensão (hoje registra "[audio recebido...]"). O node de IA (resumo/intenção) vem **desativado**; ative e crie a credencial Header Auth se quiser.
- Simular: `docs/n8n/test-whatsapp-flow.ps1 -TenantId <GUID> -Phone 11988887777 -Via n8n|backend`.
