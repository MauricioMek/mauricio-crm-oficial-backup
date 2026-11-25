/**
 * Mock Automation & Workflows Service (Isolated UX Prototype for CP6-F)
 * Generic Automation: Triggers, Conditions, Actions, Execution Log & n8n Bridge
 */
(function () {
  const initialWorkflows = [
    {
      id: 'wf-1',
      name: 'Qualificação Instantânea via Webhook n8n',
      status: 'active',
      trigger: {
        type: 'lead_created',
        label: 'Quando novo Lead é criado (qualquer canal)',
        source: 'CRM Core'
      },
      condition: {
        field: 'estimatedValue',
        operator: 'greater_than',
        value: '10000',
        label: 'Se Valor Estimado > R$ 10.000'
      },
      action: {
        type: 'webhook_n8n',
        label: 'Disparar Webhook n8n & Atribuir SDR Sênior',
        target: 'https://n8n.m2k.cloud/webhook/crm-lead-enrich'
      },
      stats: {
        executions: 284,
        successRate: '99.3%',
        lastRun: 'Há 12 minutos'
      },
      createdAt: '2026-02-10'
    },
    {
      id: 'wf-2',
      name: 'Alerta de Negócio Parado (SLA 72h)',
      status: 'active',
      trigger: {
        type: 'stage_idle_time',
        label: 'Oportunidade parada há mais de 3 dias',
        source: 'Pipeline Kanban'
      },
      condition: {
        field: 'stage',
        operator: 'equals',
        value: 'Proposta Apresentada',
        label: 'Estágio é "Proposta Apresentada"'
      },
      action: {
        type: 'create_task',
        label: 'Criar Tarefa Urgente para o Closer & Notificar WhatsApp',
        target: 'Closer Responsável'
      },
      stats: {
        executions: 87,
        successRate: '100%',
        lastRun: 'Há 2 horas'
      },
      createdAt: '2026-02-28'
    },
    {
      id: 'wf-3',
      name: 'Boas-vindas Automáticas pós-Conversão Ganho (Won)',
      status: 'paused',
      trigger: {
        type: 'opportunity_won',
        label: 'Quando negócio é marcado como Ganho (Won)',
        source: 'CRM Core'
      },
      condition: {
        field: 'organization',
        operator: 'is_not_empty',
        value: '',
        label: 'Empresa vinculada existe'
      },
      action: {
        type: 'send_template',
        label: 'Enviar E-mail de Onboarding & Criar Atividade no CRM',
        target: 'Contato Principal'
      },
      stats: {
        executions: 45,
        successRate: '97.8%',
        lastRun: 'Há 3 dias'
      },
      createdAt: '2026-03-05'
    }
  ];

  const initialExecutions = [
    { id: 'exec-1', workflowId: 'wf-1', workflowName: 'Qualificação Instantânea via Webhook n8n', timestamp: '2026-03-21 17:15', status: 'success', duration: '240ms', details: 'Payload enviado para webhook n8n com ID lead_4412.' },
    { id: 'exec-2', workflowId: 'wf-2', workflowName: 'Alerta de Negócio Parado (SLA 72h)', timestamp: '2026-03-21 15:30', status: 'success', duration: '85ms', details: 'Tarefa de follow-up criada com sucesso no pipeline.' },
    { id: 'exec-3', workflowId: 'wf-1', workflowName: 'Qualificação Instantânea via Webhook n8n', timestamp: '2026-03-21 13:40', status: 'success', duration: '310ms', details: 'Lead enriquecido com dados da Receita Federal via n8n.' },
    { id: 'exec-4', workflowId: 'wf-3', workflowName: 'Boas-vindas Automáticas pós-Conversão Ganho', timestamp: '2026-03-18 10:20', status: 'failed', duration: '1200ms', details: 'Servidor SMTP retornou timeout temporário.' }
  ];

  class MockAutomationService {
    constructor() {
      this.workflows = JSON.parse(JSON.stringify(initialWorkflows));
      this.executions = JSON.parse(JSON.stringify(initialExecutions));
    }

    async getWorkflows() {
      return JSON.parse(JSON.stringify(this.workflows));
    }

    async getExecutions() {
      return JSON.parse(JSON.stringify(this.executions));
    }

    async toggleWorkflowStatus(id) {
      const wf = this.workflows.find(w => w.id === id);
      if (wf) {
        wf.status = wf.status === 'active' ? 'paused' : 'active';
        return JSON.parse(JSON.stringify(wf));
      }
      return null;
    }

    async createWorkflow(wfData) {
      const newWf = {
        id: `wf-${Date.now()}`,
        name: wfData.name || 'Novo Fluxo Automatizado',
        status: 'active',
        trigger: {
          type: wfData.triggerType || 'lead_created',
          label: wfData.triggerLabel || 'Disparo manual ou criação de lead',
          source: 'CRM'
        },
        condition: {
          field: wfData.conditionField || 'status',
          operator: 'equals',
          value: 'Novo',
          label: 'Condição padrão'
        },
        action: {
          type: wfData.actionType || 'webhook_n8n',
          label: wfData.actionLabel || 'Disparo de Ação / Webhook n8n',
          target: wfData.actionTarget || 'Endpoint de Automação'
        },
        stats: {
          executions: 0,
          successRate: '100%',
          lastRun: 'Nunca executado'
        },
        createdAt: new Date().toISOString().split('T')[0]
      };
      this.workflows.unshift(newWf);
      return JSON.parse(JSON.stringify(newWf));
    }
  }

  window.M2K_Mocks = window.M2K_Mocks || {};
  window.M2K_Mocks.automation = new MockAutomationService();
})();
