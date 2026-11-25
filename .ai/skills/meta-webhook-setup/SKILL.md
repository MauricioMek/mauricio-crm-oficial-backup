---
name: meta-webhook-setup
description: "Guia passo a passo definitivo para conectar a Meta Cloud API ao M2K SaaS local ou em produção."
---

# Skill: Configuração do Webhook da Meta Cloud API (M2K SaaS)

Use esta skill quando precisar validar o Webhook do WhatsApp na Meta Developers ou colocar a integração oficial para rodar.

---

## 1. Dados Prontos no Backend

O backend já está 100% preparado e escutando na porta **5298**:
* **Verify Token:** `m2k_meta_webhook_verify_2026_sec`
* **Phone Number ID do Teste:** `1465777389949619`
* **Rotas ativas:**
  * `GET /api/webhooks/whatsapp`
  * `GET /api/public/webhooks/whatsapp`

---

## 2. Passo a Passo Rápido (Quando você voltar)

### Passo A: Abrir o Túnel Público (1 comando)
No PowerShell, rode:
```powershell
ssh -o StrictHostKeyChecking=no -R 80:localhost:5298 nokey@localhost.run
```
Ele vai te dar uma URL HTTPS pública na tela, por exemplo:
`https://xxxxxxxxxx.lhr.life`

### Passo B: Preencher na Meta Developers
Acesse:
👉 **https://developers.facebook.com/apps/** $\rightarrow$ Seu App $\rightarrow$ **WhatsApp** $\rightarrow$ **Configuração** (Webhook).

1. Clique em **Editar Webhook**:
   * **URL de Retorno de Chamada:** `https://SUA-URL.lhr.life/api/webhooks/whatsapp`
   * **Verificar Token:** `m2k_meta_webhook_verify_2026_sec`
2. Clique em **Verificar e Salvar** (valida com HTTP 200 na hora).
3. Clique em **Gerenciar campos** e marque a caixa **`messages`**.

---

## 3. Arquivos Envolvidos
* `appsettings.Development.json`: Onde o `AccessToken` e `VerifyToken` ficam salvos.
* `Controllers/PublicWhatsAppController.cs`: Controller que responde ao handshake GET e aos eventos POST.

