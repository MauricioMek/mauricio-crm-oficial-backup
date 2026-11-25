/**
 * M2K Matrix CRM - Dashboard Mock Service
 * Clean architecture boundary: Provides representative operational CRM metrics,
 * pipeline summaries, and lead source distribution for the generic executive workspace.
 */

(function () {
  'use strict';

  const MockDashboardService = {
    async getMetrics() {
      // Simulate micro async tick
      await new Promise(resolve => setTimeout(resolve, 30));

      return {
        summary: [
          { label: 'Leads Ativos', value: '148', change: '+12.5%', isPositive: true, subtext: '34 qualificados nesta semana' },
          { label: 'Valor em Pipeline', value: 'R$ 842.000', change: '+8.1%', isPositive: true, subtext: '52 oportunidades abertas' },
          { label: 'Deals Ganhos (Mês)', value: 'R$ 215.400', change: '+19.4%', isPositive: true, subtext: '18 contratos fechados' },
          { label: 'Taxa de Conversão', value: '24.8%', change: '+2.3%', isPositive: true, subtext: 'Média de ciclo: 14 dias' }
        ],
        funnel: [
          { stage: 'Prospecção / Novos', count: 64, value: 'R$ 280.000', percentage: 100 },
          { stage: 'Contato Realizado', count: 42, value: 'R$ 210.000', percentage: 65 },
          { stage: 'Proposta Enviada', count: 28, value: 'R$ 195.000', percentage: 43 },
          { stage: 'Negociação Final', count: 14, value: 'R$ 157.000', percentage: 22 },
          { stage: 'Ganhos / Fechados', count: 18, value: 'R$ 215.400', percentage: 28 }
        ],
        leadSources: [
          { source: 'Campanhas Digitais / Ads', count: 68, percentage: 46, color: '#10b981' },
          { source: 'Indicação / Parceiros', count: 34, percentage: 23, color: '#3b82f6' },
          { source: 'Inbound / Site Orgânico', count: 26, percentage: 17, color: '#8b5cf6' },
          { source: 'Outbound / Prospecção Ativa', count: 20, percentage: 14, color: '#f59e0b' }
        ],
        recentEvents: [
          { title: 'Oportunidade fechada: Contrato Enterprise Alpha', entity: 'M2K Soluções', time: 'Há 25 minutos', type: 'won', amount: 'R$ 48.000' },
          { title: 'Novo lead qualificado: Grupo Vanguarda', entity: 'Diretoria Comercial', time: 'Há 1 hora', type: 'lead', amount: null },
          { title: 'Reunião estratégica agendada', entity: 'TechCorp Brasil', time: 'Hoje às 16:30', type: 'meeting', amount: null },
          { title: 'Proposta enviada: Modernização Digital', entity: 'Consultoria Nexus', time: 'Hoje às 11:15', type: 'proposal', amount: 'R$ 32.500' },
          { title: 'Follow-up de negociação pendente', entity: 'Serviços Globais Ltda', time: 'Ontem', type: 'task', amount: null }
        ],
        upcomingTasks: [
          { title: 'Apresentar demo comercial para diretoria', due: 'Hoje, 15:00', priority: 'high', assignee: 'Alex Silva' },
          { title: 'Enviar minuta contratual revisada', due: 'Hoje, 17:30', priority: 'medium', assignee: 'Dra. Beatriz' },
          { title: 'Alinhar SLA de onboarding com novos clientes', due: 'Amanhã, 10:00', priority: 'low', assignee: 'Equipe CS' }
        ]
      };
    }
  };

  if (!window.M2K_Mocks) window.M2K_Mocks = {};
  window.M2K_Mocks.DashboardService = MockDashboardService;
})();
