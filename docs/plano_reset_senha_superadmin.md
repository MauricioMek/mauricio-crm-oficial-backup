# Plano de Implementação: Reset/Troca Segura de Senha do SuperAdmin (Fullstack)

## 📌 Contexto & Regra de Negócio
- O SuperAdmin inicial é provisionado via seed com credenciais padrão (`admin@m2kmatrix.com` / `AdminSecure2026!`).
- Antes de entrar em produção na VPS do cliente, essa senha precisa ser alterada.
- **Segurança Restrita:** A troca de senha **NÃO é um reset público aberto**. Ela só é acessível **de dentro da tela do Admin (autenticado com `PlatformAdmin`)**.
- **Fluxo com OTP de 6 Dígitos:**
  1. O SuperAdmin clica em "Solicitar Código de Segurança" dentro do painel administrativo.
  2. O backend gera um código criptográfico aleatório de 6 dígitos (numérico), salva com validade curta (ex: 10 a 15 minutos) e envia por e-mail (usando template com link `mailto:` / SMTP configurado, ou logado em ambiente dev).
  3. O SuperAdmin digita o código de 6 dígitos recebido e a nova senha (mínimo 12 caracteres).
  4. O backend valida o código, calcula o novo hash Pbkdf2, atualiza a conta e invalida o código utilizado.

---

## 🛠️ Arquitetura da Solução

```text
┌────────────────────────────────────────────────────────┐
│                   BACKEND (.NET 10)                    │
│ 1. Entidade/Tabela AdminPasswordResetOtp (AccountId,   │
│    CodeHash, ExpiresAtUtc, UsedAtUtc, Attempts)        │
│ 2. Endpoints em AdminTenantController (ou AdminAuth):  │
│    • POST /api/admin/security/request-password-otp     │
│    • POST /api/admin/security/change-password          │
│ 3. Gerador seguro de 6 dígitos (RandomNumberGenerator) │
│ 4. Serviço de envio de e-mail / Logger dev fallback    │
└───────────────────────────┬────────────────────────────┘
                            │
                            ▼
┌────────────────────────────────────────────────────────┐
│                   FRONTEND (app.js / SPA)              │
│ 1. Nova seção na tela do SuperAdmin:                   │
│    "Segurança da VPS · Alterar Senha Mestre"           │
│ 2. Botão "Enviar Código de Verificação (6 dígitos)"    │
│ 3. Inputs: [Código 6 dígitos] [Nova Senha]             │
│ 4. Feedback visual de sucesso e re-login seguro        │
└────────────────────────────────────────────────────────┘
```

---

## 📋 Detalhamento das Tarefas (Para Copiar e Colar para o Agente)

### TASK 1: Backend (.NET 10)
1. **Entidade & Persistência de OTP:**
   - Criar `AdminPasswordResetCode` com:
     - `AccountId` (Guid)
     - `Code` (armazena o código ou hash do código de 6 dígitos)
     - `ExpiresAtUtc` (DateTime - expira em 10 minutos)
     - `IsUsed` (bool)
     - `CreatedAtUtc` (DateTime)
   - Adicionar ao `ApplicationDbContext`.

2. **Geração Segura do Código de 6 Dígitos:**
   - Usar `System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString()` (garante sempre 6 dígitos sem viés).

3. **Endpoints com `[Authorize]` e `PlatformRole == PlatformAdmin`:**
   - **`POST /api/admin/security/request-password-otp`**:
     - Identifica o usuário logado via JWT.
     - Invalida códigos anteriores pendentes.
     - Gera novo código de 6 dígitos, grava no banco.
     - Dispara o e-mail para o e-mail do SuperAdmin (em dev, grava no log com destaque para testes rápidos).
     - Retorna `200 OK` com mensagem informativa.
   - **`POST /api/admin/security/change-password`**:
     - Body: `{ code: "123456", newPassword: "NovaSenhaForte2026!" }`.
     - Valida se a nova senha atende os requisitos (mínimo 12 caracteres, maiúscula, minúscula, dígito, símbolo).
     - Valida o código (se bate, se não expirou, se não foi usado).
     - Aplica o novo hash via `IPasswordHasher`.
     - Marca o código como utilizado.
     - Retorna `200 OK`.

---

### TASK 2: Frontend (`wwwroot/app.js` & `app.css`)
1. **UI no Painel Administrativo:**
   - Na tela do SuperAdmin (aba "Configurações / Segurança"):
     - Card destacado: **"Segurança da Conta Master"**.
     - Passo 1: Botão `Solicitar código de 6 dígitos no e-mail`.
     - Passo 2: Ao clicar, exibe contador regressivo (ex: "Código válido por 10 minutos") e os campos:
       - Campo `Código de Verificação` (input com `maxlength="6"` e estilo espaçado/numérico).
       - Campo `Nova Senha` (com indicador visual de requisitos: mín. 12 dígitos).
       - Botão `Confirmar Alteração de Senha`.
2. **Integração com a API:**
   - Conectar os botões aos endpoints `/api/admin/security/request-password-otp` e `/api/admin/security/change-password`.
   - Exibir toast/notificação de sucesso orientando que a senha mestre foi alterada.

---

## 🔒 Regras de Segurança
- Código expira estritamente em **10 minutos**.
- Limite de **3 tentativas incorretas** invalida o código (proteção contra brute-force de 6 dígitos).
- Rota acessível **exclusivamente com token JWT de PlatformAdmin** (zero exposição pública).
