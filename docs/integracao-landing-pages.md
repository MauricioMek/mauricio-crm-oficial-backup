# Integração de landing pages com o CRM (captura de leads)

Qualquer landing page (HTML estático, WordPress, Webflow, React, domínio do cliente) envia leads ao CRM do tenant
pelo **formulário público** do próprio CRM. Não existe `POST /api/public/leads` com `tenantId` no corpo: o tenant é
resolvido **no servidor** a partir do token do formulário (regra de `m2k-core.md`: o payload nunca declara o tenant).

## 1. Criar o formulário no CRM do cliente
Em *CRM > Formulários*, crie e ative um formulário. Copie o **token público** dele. Os campos obrigatórios definidos
no formulário (por `id` ou `label`) precisam ser enviados no JSON.

## 2. Enviar o lead
```js
await fetch('https://SEU-DOMINIO/api/public/forms/TOKEN/submit', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({ nome: 'Maria', email: 'maria@empresa.com', whatsapp: '11999999999', empresa: 'Opcional', mensagem: 'Quero uma demonstração' })
});
```
Chaves reconhecidas (sem diferenciar maiúsculas): `nome|name`, `email`, `whatsapp|telefone|phone`,
`empresa|company` (opcional), `mensagem|message|notes` (vira a nota do lead). Demais campos ficam no payload da
submissão. O lead é criado com origem `web_form`.

## 3. Regras do endpoint (anônimo)
- **CORS** liberado para qualquer origem, apenas `GET`/`POST` e header `Content-Type`, sem credenciais.
- **Rate limit** por IP: 30 requisições/minuto (`PublicForms:RateLimitPerMinute`). Excedido retorna `429`.
- **Tamanho**: até 30 campos, chave até 100 e valor até 2000 caracteres; acima disso retorna `400`.
- Formulário inexistente ou inativo retorna `404`.

## 4. Landing oficial do M2K Nexus
`wwwroot/index.html` lê o token de `<meta name="m2k-lead-form-token" content="">`. Preencha o `content` com o token
de um formulário criado no tenant da plataforma. Com o token vazio, o formulário abre o WhatsApp como alternativa.

## 5. Pendente (Fase 3 do plano)
SDK `lead-capture.js` e o campo de landing page em *Workspace/Personalização* ainda não foram implementados.
