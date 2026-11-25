---
name: m2k-product-logic-blueprint
description: Diretriz mestre de produto, lógica de domínio e estratégia comercial do M2K SaaS. Define a separação estrita entre o fluxo de Agendamento de Serviços e Pedidos de Produtos, a matriz oficial dos 3 Planos Comerciais (Start, Pro, Enterprise) com custos e bloqueios, o caixa simplificado, a análise de vendas e o onboarding com tours interativos.
---

# M2K Product Logic & Commercial Blueprint

> **Propósito:** Documento de referência e governança da lógica de negócio do M2K SaaS, alinhado diretamente com o arquiteto do projeto em 10/11/2026.
> **Regra:** Todo agente (Antigravity, Claude, Cursor) DEVE consultar este documento antes de criar ou refatorar telas, fluxos de checkout, regras de catálogo ou bloqueios de planos.

---

## 1. O Core Real do M2K (Os 6 Pilares)

Em vez de 14 micro-funcionalidades diluídas, o M2K opera comercial e tecnicamente sobre **6 Pilares Fortes**:

| # | Pilar | O que entrega ao lojista/cliente | Local no Painel |
|---|---|---|---|
| **1** | **Vitrine Digital Híbrida** | Link próprio (`/c/{slug}`) com fluxo duplo: Agendamento ou Delivery/Retirada. | `catalog.html` / `/app/products` |
| **2** | **Atendimento com IA 24h** | Robô no WhatsApp que atende 24/7, tira dúvidas e envia o link da vitrine. | `/app/attendance` |
| **3** | **Esteira de Pedidos (KDS)** | Gestão visual de produtos físicos em colunas (`Recebido -> Preparando -> Pronto -> Entregue`). | `/app/orders` |
| **4** | **Agenda ao Vivo** | Gestão de horários de especialistas, com confirmação rápida via WhatsApp. | `/app/agenda` |
| **5** | **Central de Alertas & Transbordo** | Campainha sonoro/visual no painel e notificação no WhatsApp do dono (`OwnerAlertPhone`). | `/app/alerts` (Sininho) |
| **6** | **CRM & Histórico Unificado** | Histórico de conversas do WhatsApp, cadastro de clientes e registros de pedidos. | `/app/leads` e `/app/attendance` |

---

## 2. Separação de Fluxos: Serviços vs. Produtos no Catálogo

### 2.1 O Problema
Misturar agendamento de serviços (data, hora e cadeira) com produtos físicos (entrega ou retirada) no mesmo carrinho de e-commerce gera confusão operacional (ex: cliente querendo agendar dois serviços em dias diferentes ou misturar entrega de comida com agendamento de exame).

### 2.2 A Solução Arquitetural
Na vitrine pública (`/c/{slug}`), o cliente encontra dois caminhos nítidos:

```text
                  ┌──────────────────────────────┐
                  │      Vitrine do Negócio      │
                  │   [ ✂️ Serviços ]  [ 🛍️ Produtos ] │
                  └──────────────┬───────────────┘
                                 │
         ┌───────────────────────┴───────────────────────┐
         ▼                                               ▼
[ Fluxo de Agendamento de Serviços ]          [ Fluxo de Pedido de Produtos ]
1. Seleciona o serviço (ou combo)             1. Adiciona itens à sacola
2. Soma durações (ex: 30 min + 30 min)        2. Observações / Adicionais
3. Seleciona Especialista + Data + Horário    3. Escolhe Entrega (CEP) ou Retirada
4. Confirma dados do cliente                  4. Forma de pagamento (Pix, Dinheiro, Cartão)
5. Gera agendamento                           5. Gera pedido físico
         │                                               │
         ▼                                               ▼
Cai na [ 🗓️ Agenda ao Vivo ]                   Cai na [ 📦 Esteira de Pedidos (KDS) ]
```

* **Venda Casada (Upsell Limpo):** Ao concluir um agendamento de serviço, a tela de confirmação pode oferecer produtos com o botão: *"Deseja encomendar produtos para retirar no dia do seu atendimento?"*. Se comprado, gera um pedido físico de retirada anexado ao cliente, mantendo a cozinha/expedição separada da recepção/agenda.

---

## 3. Matriz dos 3 Planos Comerciais & Estrutura de Custos

### 3.1 Custos Operacionais Reais
* **OpenAI (`gpt-4o-mini`):** Média de R$ 0,005 a R$ 0,01 por resposta. 1.000 mensagens custam ~R$ 5,00 a R$ 10,00.
* **Mensageria WhatsApp:**
  * **Evolution API (QR Code):** Custo de disparo da Meta = **R$ 0,00** (utiliza o chip do próprio cliente).
  * **Meta Cloud API (Oficial):** Custo variável por conversa faturada pela Meta (apenas para planos grandes).

### 3.2 Distribuição dos Planos

```
[ START ] ──────────────────> [ PRO ] ──────────────────> [ ENTERPRISE ]
Entrada & Automação Base      Expansão & Marca Própria     Controle Total & Franquias
```

#### 🥉 Plano Start (R$ 97 a R$ 147/mês) — *A Porta de Entrada*
* **Foco:** Autônomos e pequenos comércios querendo parar de perder vendas.
* **Incluso:**
  * Vitrine de Produtos OU Catálogo de Serviços básico.
  * IA no WhatsApp 24h com **limites claros** (franquia base de mensagens, prompt padrão institucional).
  * Esteira de Pedidos OU Agenda ao Vivo básica.
  * CRM básico de clientes.
* **Bloqueado (`🔒`):**
  * Alertas no WhatsApp do Dono (`OwnerAlertPhone`).
  * Personalização profunda da IA (tom de voz, boas-vindas customizada).
  * Caixa diário e relatórios de vendas.

#### 🥈 Plano Pro (R$ 197 a R$ 297/mês) — *O Carro-Chefe de Vendas*
* **Foco:** Empresas estruturadas que buscam valorização de marca e gestão.
* **Destrava além do Start:**
  * **Landing Page Institucional Própria:** Mini-site da loja com fotos, depoimentos, mapa e links diretos para o WhatsApp e Vitrine.
  * **Personalização Total da IA:** Instruções detalhadas da loja, boas-vindas personalizada e regras próprias de atendimento.
  * **Caixa Diário Simplificado (Padrão Zero Paper):** Abertura de caixa, registro de entradas (Pix, dinheiro, cartão), sangrias e fechamento do dia.
  * **Análise de Vendas:** Relatório de faturamento, ticket médio, itens mais vendidos e horários de pico.
  * **Acesso Completo a Ambos os Painéis:** Esteira de Pedidos E Agenda ao Vivo.
  * **Franquia Confortável de IA:** ~2.000 mensagens/mês inclusas.

#### 🥇 Plano Enterprise (R$ 497+/mês ou Negociado) — *Escala e Franquias*
* **Foco:** Clínicas grandes, redes de delivery, franquias.
* **Destrava além do Pro:**
  * **Central de Alertas no WhatsApp do Dono:** O celular do lojista recebe alerta instantâneo de cada transbordo ou venda urgente.
  * **Configuração de Múltiplos Atendentes:** Roteamento por setor.
  * **Suporte à Meta Cloud API Oficial** (quando homologada).
  * **Suporte Prioritário e Franquia Expandida de Mensagens.**

---

## 4. Visão de Mercado: Competir com o AnotaAí

O AnotaAí cobra caro e foca exclusivamente em restaurantes/delivery, sem CRM real.  
O M2K possui uma vantagem competitiva estrutural:
1. **Multi-nicho:** O mesmo motor atende uma hamburgueria, uma barbearia ou uma clínica odontológica.
2. **CRM com Reengajamento:** O M2K sabe quem comprou no passado e permite que a IA reconecte clientes inativos.
3. **Evolução de Delivery:** Com a evolução da impressão automática e gestão de entregadores, o M2K se torna uma alternativa mais completa, flexível e acessível para o comerciante.

---

## 5. Onboarding Interativo: Balõezinhos Explicativos (Tours)

Para garantir que o lojista use o sistema sem depender de suporte técnico:
* **Conceito:** Na primeira visita a qualquer tela chave (`/app/orders`, `/app/agenda`, `/app/attendance`), balõezinhos flutuantes elegantes destacam os pontos de ação.
  * *Exemplo na Esteira:* "Bem-vindo à sua Esteira! Quando entra um pedido no WhatsApp ou no catálogo, ele aparece aqui com campainha sonora. Arraste para o lado para avançar o preparo."
* **Tecnologia:** Implementação leve no frontend (estilo Driver.js ou tooltips CSS puros) com persistência em `localStorage` ou flag no backend `tenant_memberships.has_seen_tour`.

---

## 6. Backlog de Execução (Roteiro de Retomada)

Ao retomar este projeto, a ordem de execução acordada é:

1. [ ] **Afunilamento do Catálogo:** Refatorar o front do catálogo (`catalog.js`) para separar a aba de **Agendar Serviço** da aba de **Pedir Produtos**, garantindo carrinhos independentes.
2. [ ] **Consolidação dos Planos na Sidebar:** Exibir visualmente os 3 planos oficiais (Start, Pro, Enterprise) e ajustar os cadeados de upgrade de acordo com a matriz acima.
3. [ ] **Implementação do Caixa Diário Simples:** Criar a tela de abertura/fechamento de caixa com entradas e saídas no padrão funcional do Zero Paper.
4. [ ] **Módulo de Análise de Vendas:** Criar o painel visual com faturamento do dia/mês, ticket médio e itens campeões.
5. [ ] **Balõezinhos de Onboarding:** Adicionar o tour guiado nas telas de Esteira, Agenda e WhatsApp.
6. [ ] **Conexão Real da Evolution:** Escanear o QR Code em um número real para validação ao vivo com a IA.

