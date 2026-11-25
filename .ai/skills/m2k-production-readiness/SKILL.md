---
name: m2k-production-readiness
description: "Diretrizes de prontidão para produção: drag-and-drop da esteira, bilhetagem de cota da Meta API, grade de horário semanal e consolidação dos planos comerciais."
---

# M2K Production Readiness & Commercial Launch Blueprint

Este documento orienta os agentes executores (Claude, Cursor, Antigravity) na finalização dos requisitos críticos para o lançamento comercial do M2K SaaS.

## 1. Esteira Operacional (Pedidos ao Vivo /app/orders)
- **Drag-and-Drop Nativo:** Permitir arrastar e soltar cards entre as colunas [Recebido] -> [Em Preparo] -> [Pronto] -> [Entregue], sincronizando o status via API.
- **Diferenciação Visual Estrita (Produtos vs Serviços):**
  - Card de Produto: Itens, Quantidade, Modalidade (Delivery com endereço ou Retirada no balcão), Tempo decorrido.
  - Card de Serviço: Data/Hora do agendamento, Nome completo do cliente, Modalidade do atendimento (Presencial, Domiciliar ou Online), profissional responsável e atalho wa.me.

## 2. Horário de Atendimento e Atendimento Virtual
- **Grade Visual Semanal:** Interface com toggle por dia (Segunda a Domingo), inputs com horário de início e fim, e mensagem personalizada de plantão/fora de expediente.
- **Alerta de Espera:** Exibição clara do tempo estimado de resposta.

## 3. Gestão de Cotas da API Oficial da Meta (WhatsApp Cloud API)
- **Metering / Bilhetagem por Tenant:**
  - Registrar e auditar cada conversa/mensagem faturável da Meta atribuída ao Tenant.
  - Tabela ou campos de consumo mensal (TenantUsage / QuotaLimit).
  - Alerta visual no painel do cliente quando o consumo atingir 80% e 100% da franquia do plano contratado.
  - Proteção financeira para o dono da plataforma (impedir estouro sem repasse de custo).

## 4. Matriz de Planos Comerciais
- **Básico:** IA 24h padrão, Vitrine/Catálogo, Esteira ao Vivo, cota de entrada.
- **Pro:** Personalização de Boas-Vindas e tom da IA, Central de Alertas no WhatsApp do Dono (OwnerAlertPhone), cota intermediária.
- **Avançado / Enterprise:** Suporte à API Oficial da Meta, multi-atendentes, automações n8n customizadas e cota expandida de conversas.

