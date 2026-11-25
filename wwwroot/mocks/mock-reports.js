/**
 * Mock Reports & Analytics Service (Isolated UX Prototype for CP6-F)
 * Generic CRM Analytics: Conversion Funnel by Source, Sales Velocity,
 * Win/Loss Analysis & Time Period Filtering
 */
(function () {
  const initialReportData = {
    overview: {
      totalRevenue: 'R$ 384.500',
      avgDealSize: 'R$ 28.900',
      winRate: '34.2%',
      salesCycleDays: '19 dias'
    },
    sourcesRoi: [
      { source: 'Landing Page V4 (Orgânico/SEO)', leads: 240, wonDeals: 18, revenue: 'R$ 152.000', conversionRate: '7.5%' },
      { source: 'Indicação / Parceiros B2B', leads: 65, wonDeals: 14, revenue: 'R$ 126.000', conversionRate: '21.5%' },
      { source: 'Campanhas Pagas (Google/Meta)', leads: 380, wonDeals: 12, revenue: 'R$ 78.500', conversionRate: '3.1%' },
      { source: 'Prospecção Ativa Outbound', leads: 95, wonDeals: 6, revenue: 'R$ 28.000', conversionRate: '6.3%' }
    ],
    funnelStages: [
      { stage: 'Leads Captados', count: 780, dropoffRate: '0%' },
      { stage: 'Qualificação Comercial', count: 420, dropoffRate: '46.1%' },
      { stage: 'Reunião Realizada', count: 210, dropoffRate: '50.0%' },
      { stage: 'Proposta Comercial Enviada', count: 115, dropoffRate: '45.2%' },
      { stage: 'Negócios Ganhos (Won)', count: 50, dropoffRate: '56.5%' }
    ],
    lossReasons: [
      { reason: 'Preço / Restrição Orçamentária', percentage: '42%' },
      { reason: 'Optou por Concorrente Tradicional', percentage: '26%' },
      { reason: 'Timing / Projeto Adiado', percentage: '18%' },
      { reason: 'Falta de Funcionalidade Específica', percentage: '14%' }
    ]
  };

  class MockReportsService {
    constructor() {
      this.data = JSON.parse(JSON.stringify(initialReportData));
    }

    async getReport(period = 'last_30_days') {
      // Simulate filtering by period
      const copy = JSON.parse(JSON.stringify(this.data));
      if (period === 'last_7_days') {
        copy.overview.totalRevenue = 'R$ 82.400';
        copy.overview.winRate = '38.0%';
      } else if (period === 'this_year') {
        copy.overview.totalRevenue = 'R$ 1.420.000';
        copy.overview.winRate = '32.8%';
      }
      return copy;
    }
  }

  window.M2K_Mocks = window.M2K_Mocks || {};
  window.M2K_Mocks.reports = new MockReportsService();
})();
