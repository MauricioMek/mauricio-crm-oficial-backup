# M2K N8N — Guia Completo de Backup, Segurança e Recuperação de Desastres (DRP)

Este documento descreve a arquitetura completa preservada do **M2K N8N**, os workflows de automação, a infraestrutura de containers Docker, a política de proteção de credenciais e o procedimento passo a passo para reconstruir o ambiente do zero em qualquer máquina ou servidor.

---

## 1. Tecnologias, Versões e Arquitetura

| Camada | Tecnologia / Imagem | Versão Identificada | Porta Local (Loopback) | Função no Ecossistema |
| :--- | :--- | :--- | :--- | :--- |
| **Backend + Frontend** | ASP.NET Core / C# + SPA | `.NET 10.0` (`10.0.404`) | `http://127.0.0.1:5298` | Fonte da verdade do CRM, Multi-Tenancy, Caixa, Catálogo, IA e Webhooks |
| **Orquestrador de Automações** | `n8nio/n8n` | `latest` (Container `m2k-n8n`) | `http://127.0.0.1:5678` | Recebe eventos da Evolution API e aciona endpoints de contexto/IA e entrada de leads no M2K |
| **Banco de Dados Relacional** | `postgres` | `17-alpine` (Container `m2k-postgres`) | `127.0.0.1:5433` -> `5432` | Armazena o banco `m2k_saas` (schema `public` do CRM + schema `evolution` do WhatsApp) |
| **Gateway WhatsApp** | `evoapicloud/evolution-api` | `v2.3.7` (Container `m2k-evolution`) | `127.0.0.1:8082` -> `8080` | Conexão WhatsApp (Baileys), gerenciamento de QR Code e disparo de webhooks `MESSAGES_UPSERT` |

---

## 2. Workflows do n8n e Prompts Preservados (`docs/n8n/`)

Todos os fluxos de automação do n8n foram preservados em formato JSON limpo (sem chaves de API em texto puro) dentro de `docs/n8n/`:

1. **`docs/n8n/workflow-whatsapp-lead.json`** (`M2K - WhatsApp Lead (Evolution)`, 12 nodes):
   - **Gatilho:** Webhook `POST /webhook/evolution-messages` acionado automaticamente pela Evolution API a cada evento `MESSAGES_UPSERT`.
   - **Filtragem:** Ignora mensagens enviadas pelo próprio número (`fromMe`) e mensagens de grupos (`@g.us`).
   - **Consulta de Governança ao M2K:** Chama `POST http://host.docker.internal:5298/api/public/webhooks/whatsapp/assistant-context` para verificar horário de atendimento, lista de silêncio, fusível anti-loop, regras de frete, prompt do tenant e histórico recente (`recentTurns`).
   - **Decisão Inteligente:**
     - Se `cannedReply` estiver preenchido: responde com a mensagem fixa sem consumir tokens da OpenAI.
     - Se `replyAllowed = false`: apenas grava a mensagem na timeline do CRM sem responder no WhatsApp.
     - Se `replyAllowed = true`: aciona a **OpenAI (`gpt-4o-mini`)** via credencial `httpBearerAuth` do cofre do n8n, extrai resposta estruturada em JSON (`resposta`, `nome`, `resumo`, `intencao`, `urgencia`), envia via Evolution API (`/message/sendText/{instance}`) e registra a interação no M2K (`POST /api/public/webhooks/whatsapp`).
2. **`docs/n8n/workflow-inbound-lead-test.json`** (`M2K - Inbound Lead (teste)`, 3 nodes):
   - **Gatilho:** Webhook `POST /webhook/inbound-lead-test`.
   - **Função:** Normaliza leads vindos de landing pages ou formulários externos e envia para `POST http://host.docker.internal:5298/api/public/leads` com origem `n8n_automation`.
3. **`docs/n8n/workflow-agente-atendimento-clinica-template.json`** (`Agente com UAZAPI Template Final`, 48 nodes):
   - **Função:** Template avançado de agente de atendimento clínico com suporte multimodal (transcrição de áudio, análise de imagens e documentos via Google Gemini, memória conversacional em PostgreSQL, controle de concorrência/debounce em Redis e divisão humanizada de mensagens com cálculo de tempo de digitação).
4. **`docs/n8n/prompt-clinica-consolidado.txt`**:
   - **Função:** Prompt estruturado em XML da assistente virtual clínica ("Sofia"), contendo regras de triagem (Fisioterapia, Pilates, Massoterapia), ferramentas (`get_available_slots`, `create_booking`, `update_crm_lead`, `transferir_para_humano`), política de cancelamento e conformidade LGPD.

---

## 3. Bancos de Dados e Volumes Docker Identificados

A persistência de dados do ambiente é dividida em **4 volumes Docker nomeados** (declarados em `docker-compose.yml`):

| Volume Docker | Container Associado | Caminho Interno | Conteúdo Crítico Armazenado |
| :--- | :--- | :--- | :--- |
| **`m2k_postgres_data`** | `m2k-postgres` | `/var/lib/postgresql/data` | Todas as tabelas do CRM (`tenants`, `accounts`, `leads`, `opportunities`, `crm_orders`, `crm_products`, `user_sessions`, etc.) e o schema `evolution`. |
| **`m2k_n8n_data`** | `m2k-n8n` | `/home/node/.n8n` | Banco interno SQLite do n8n (`database.sqlite`), histórico de execuções, conta de proprietário do n8n, credenciais criptografadas e o arquivo `config` contendo a `encryptionKey`. |
| **`m2k_evolution_instances`** | `m2k-evolution` | `/evolution/instances` | Chaves de sessão pareadas do WhatsApp (QR Code autenticado via Baileys). |
| **`m2k_evolution_store`** | `m2k-evolution` | `/evolution/store` | Cache local de mensagens e contatos da Evolution API. |

> [!IMPORTANT]
> **Recuperação de Credenciais Criptografadas do n8n:**
> O n8n criptografa todas as credenciais cadastradas na interface (como chave da OpenAI, Postgres, Redis, etc.) utilizando a chave `encryptionKey` gerada em `/home/node/.n8n/config` (no volume `m2k_n8n_data`) ou definida pela variável `N8N_ENCRYPTION_KEY`.
> - Nunca publique essa chave no GitHub.
> - Guarde o valor de `N8N_ENCRYPTION_KEY` no seu gerenciador de senhas pessoal. Ao restaurar `credentials_encrypted.json` em um novo servidor, basta configurar a mesma `N8N_ENCRYPTION_KEY` no `.env` local para que o n8n descriptografe todas as credenciais automaticamente.

---

## 4. Procedimento de Backup Consistente de Banco de Dados e Volumes

Quando os serviços estiverem em execução e você desejar gerar um snapshot completo dos dados locais (banco PostgreSQL + volume do n8n + sessões do WhatsApp), execute:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ".\scripts\Export-M2KDataBackup.ps1"
```

O script criará uma pasta datada em `backups/YYYY-MM-DD_HHmmss/` (ignorada pelo Git e protegida por ACL NTFS restrita ao seu usuário Windows) contendo:
- `m2k_saas_full.sql` (dump completo do PostgreSQL 17).
- `n8n-workflows/workflows_all.json` (todos os workflows cadastrados na instância n8n).
- `n8n-workflows/credentials_encrypted.json` (todas as credenciais do n8n criptografadas).
- `m2k_n8n_data.tar.gz`, `m2k_postgres_data.tar.gz`, `m2k_evolution_instances.tar.gz` e `m2k_evolution_store.tar.gz`.

---

## 5. Procedimento Passo a Passo para Restaurar o Ambiente do Zero

Em caso de troca de computador ou formatação:

1. **Instale os pré-requisitos no Windows:**
   - Git, Docker Desktop (com WSL 2) e .NET 10 SDK.
2. **Clone o repositório privado:**
   ```powershell
   git clone https://github.com/MauricioMek/M2K-N8N.git "C:\Users\MAURICIO\Desktop\M2K  SAS"
   cd "C:\Users\MAURICIO\Desktop\M2K  SAS"
   ```
3. **Execute o script de reconstrução do ambiente:**
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File ".\scripts\Restore-M2KEnvironment.ps1"
   ```
   *(Esse comando restaura automaticamente a biblioteca `Foundation` de `vendor/Foundation/src` para `../Foundation/src`, cria o `.env` inicial a partir de `.env.example` e valida todos os workflows e arquivos).*
4. **Configure sua senha administrativa exclusiva e crie os atalhos na Área de Trabalho:**
   ```powershell
   .\Configurar-Senha-Admin.bat
   powershell -NoProfile -ExecutionPolicy Bypass -File ".\scripts\Create-DesktopShortcuts.ps1"
   ```
5. **Inicie o sistema com dois cliques no atalho da Área de Trabalho:**
   - Clique duas vezes em **`M2K NEXUS — INICIAR SISTEMA`**.
6. **Importe os workflows no n8n (caso não esteja restaurando o volume `m2k_n8n_data.tar.gz`):**
   - Acesse `http://localhost:5678`, vá em *Add Workflow -> Import from File* e selecione os arquivos JSON em `docs/n8n/`.
   - Configure a credencial `Bearer Auth` da OpenAI na interface do n8n e atualize o `TENANT_ID` no node *Mapear Mensagem*.
