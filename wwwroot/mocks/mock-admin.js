/**
 * Mock Admin & Integrations Service (Isolated UX Prototype for CP6-F)
 * Enterprise Integrations Catalog (n8n, WhatsApp Cloud, Webhooks, ERP, Stripe),
 * Tenant Settings, Active Sessions & System Audit Logs
 */
(function () {
  const initialIntegrations = [
    {
      id: 'int-n8n',
      name: 'n8n Workflow Engine (Self-Hosted / Cloud)',
      category: 'Automação & Orquestração',
      status: 'connected',
      description: 'Motor de automação nativo com webhooks bidirecionais e acionamento de fluxos autônomos.',
      endpoint: 'https://n8n.m2k.cloud/webhook/crm-core',
      lastSync: 'Há 5 minutos'
    },
    {
      id: 'int-wpp',
      name: 'WhatsApp Business Cloud API (Meta Oficial)',
      category: 'Comunicação Omnichannel',
      status: 'connected',
      description: 'Envio e recepção de mensagens, disparo de templates verificados e sincronização de janelas 24h.',
      endpoint: 'Número: +55 (11) 98765-4321',
      lastSync: 'Tempo real (Webhook Ativo)'
    },
    {
      id: 'int-stripe',
      name: 'Gateway de Pagamento & Cobrança (Stripe / Asaas)',
      category: 'Financeiro & Billing',
      status: 'disconnected',
      description: 'Geração de boletos, links de pagamento e liquidação automática de negócios ganhos.',
      endpoint: 'Não configurado',
      lastSync: 'Nunca'
    },
    {
      id: 'int-webhook',
      name: 'Webhooks Genéricos de Saída (Custom Outbound)',
      category: 'Desenvolvedor & API',
      status: 'connected',
      description: 'Disparo de payloads JSON para qualquer URL HTTPS externa em eventos de Lead e Oportunidade.',
      endpoint: '2 endpoints cadastrados',
      lastSync: 'Hoje às 14:00'
    }
  ];

  const initialAuditLogs = [
    { id: 'aud-1', timestamp: '2026-03-21 17:35:10', user: 'Alexssander (Admin)', ip: '177.136.24.10', action: 'CREATE_WORKFLOW', details: 'Novo workflow de qualificação via n8n ativado.' },
    { id: 'aud-2', timestamp: '2026-03-21 16:42:05', user: 'Alexssander (Admin)', ip: '177.136.24.10', action: 'LOGIN_SUCCESS', details: 'Autenticação JWT efetuada via tela de Login.' },
    { id: 'aud-3', timestamp: '2026-03-21 14:15:30', user: 'Mariana Costa', ip: '189.40.112.55', action: 'LEAD_CONVERT', details: 'Lead Roberto Silveira convertido em Contato e Oportunidade.' },
    { id: 'aud-4', timestamp: '2026-03-21 11:00:22', user: 'Sistema (Autônomo)', ip: '127.0.0.1', action: 'N8N_WEBHOOK_EXEC', details: 'Disparo automático de enriquecimento cadastral finalizado.' }
  ];

  const initialSessions = [
    { id: 'sess-1', device: 'Chrome 122 (Windows 11)', ip: '177.136.24.10', location: 'São Paulo, Brasil', isCurrent: true, startedAt: '2026-03-21 16:42' },
    { id: 'sess-2', device: 'Safari Mobile (iOS 17)', ip: '177.136.24.10', location: 'São Paulo, Brasil', isCurrent: false, startedAt: '2026-03-20 09:15' }
  ];

  class MockAdminService {
    constructor() {
      this.integrations = JSON.parse(JSON.stringify(initialIntegrations));
      this.auditLogs = JSON.parse(JSON.stringify(initialAuditLogs));
      this.sessions = JSON.parse(JSON.stringify(initialSessions));
    }

    async getIntegrations() {
      return JSON.parse(JSON.stringify(this.integrations));
    }

    async toggleIntegration(id) {
      const item = this.integrations.find(i => i.id === id);
      if (item) {
        item.status = item.status === 'connected' ? 'disconnected' : 'connected';
        item.lastSync = item.status === 'connected' ? 'Agora mesmo' : 'Desconectado';
        return JSON.parse(JSON.stringify(item));
      }
      return null;
    }

    async getAuditLogs() {
      return JSON.parse(JSON.stringify(this.auditLogs));
    }

    async getSessions() {
      return JSON.parse(JSON.stringify(this.sessions));
    }

    async revokeSession(id) {
      this.sessions = this.sessions.filter(s => s.id !== id);
      return true;
    }
  }

  window.M2K_Mocks = window.M2K_Mocks || {};
  window.M2K_Mocks.admin = new MockAdminService();
})();
