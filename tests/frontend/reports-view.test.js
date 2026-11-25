const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..', 'wwwroot');
const app = fs.readFileSync(path.join(root, 'app.js'), 'utf8');
const css = fs.readFileSync(path.join(root, 'app.css'), 'utf8');

describe('Métricas & Vendas (/app/reports): Rota, Sidebar e Planos', () => {
  test('/app/reports é uma rota protegida no Grupo 3 da Sidebar', () => {
    assert.ok(app.includes("{ path: '/app/reports', type: 'protected', name: 'crm-reports' }"), 'rota registrada');
    assert.ok(app.includes("{ id: 'reports', path: '/app/reports', label: 'Métricas & Vendas'"), 'item na sidebar Grupo 3');
    assert.ok(app.includes("activeSection === 'reports'") && app.includes('Views.renderReports(contentBody)'), 'dispatch no shell');
  });

  test('Liberado nos planos Pro e Enterprise e exibe demonstração visual no Start', () => {
    assert.ok(app.includes('reports: 4096'), 'NAV_MODULE_BITS libera no Pro e Enterprise');
    assert.ok(app.includes("reports: { plan: 'Pro'"), 'PlanGate.COPY aponta para plano Pro');
    assert.ok(app.includes('rep-upgrade-preview'), 'card de upgrade possui demonstração visual das métricas');
    assert.ok(app.includes("reports: { level: 'Real'"), 'MODULE_STATUS configurado como Real');
  });
});

describe('Métricas & Vendas: Cliente de API (Zero Paper Endpoints)', () => {
  test('Api.crm.reports expõe dailySales e monthlySummary', () => {
    assert.ok(app.includes('dailySales: date => Api.request(`/api/crm/reports/daily-sales'), 'endpoint daily-sales');
    assert.ok(app.includes('monthlySummary: (year, month) => Api.request(`/api/crm/reports/monthly-summary'), 'endpoint monthly-summary');
  });
});

describe('Métricas & Vendas: Interface Zero Paper (Calendário, KPIs, Pagamentos e Tabela)', () => {
  test('Seletor de calendário no topo com botões Ontem, Hoje, DatePicker e Exportar CSV', () => {
    assert.ok(app.includes('id="repYesterdayBtn"'), 'botão rápido Ontem');
    assert.ok(app.includes('id="repTodayBtn"'), 'botão rápido Hoje');
    assert.ok(app.includes('id="repPrevDayBtn"'), 'botão dia anterior');
    assert.ok(app.includes('id="repNextDayBtn"'), 'botão próximo dia');
    assert.ok(app.includes('id="repDatePicker"'), 'seletor de data nativo');
    assert.ok(app.includes('id="repExportCsvBtn"'), 'botão de exportação CSV');
  });

  test('Grid de KPIs Gerenciais: Faturamento, Ticket Médio, Pedidos e Frete', () => {
    assert.ok(app.includes('id="repTotalSales"'), 'Faturamento do Dia');
    assert.ok(app.includes('id="repPaidAmount"'), 'Total Liquidado');
    assert.ok(app.includes('id="repPendingAmount"'), 'Total Pendente');
    assert.ok(app.includes('id="repAverageTicket"'), 'Ticket Médio por Cliente');
    assert.ok(app.includes('id="repOrdersCount"'), 'Total de Pedidos / Agendamentos');
    assert.ok(app.includes('id="repCancelledOrdersLabel"'), 'Pedidos Cancelados');
    assert.ok(app.includes('id="repFreightAmount"'), 'Total de Frete Arrecadado');
  });

  test('Divisão Produtos vs Serviços e Resumo Visual por Meio de Pagamento (% Pix, % Cartão, % Dinheiro)', () => {
    assert.ok(app.includes('id="repProductsTotal"'), 'total de produtos físicos');
    assert.ok(app.includes('id="repServicesTotal"'), 'total de serviços');
    assert.ok(app.includes('id="repBreakdownFreight"'), 'frete na divisão');
    assert.ok(app.includes('id="repSplitBar"'), 'barra proporcional produtos vs serviços');
    assert.ok(app.includes('id="repPaymentMethodsList"'), 'container de meios de pagamento');
    assert.ok(app.includes('rep-method-bar') && app.includes('rep-method-fill'), 'barras de progresso de pagamento');
  });

  test('Calendário Histórico Mensal e Tabela Discriminada de Pedidos do Dia', () => {
    assert.ok(app.includes('id="repMonthDaysGrid"'), 'grid de dias do calendário mensal');
    assert.ok(app.includes('id="repMonthTotalSales"'), 'acumulado mensal');
    assert.ok(app.includes('data-rep-day='), 'célula clicável de dia do mês');
    assert.ok(app.includes('id="repOrdersTableBody"'), 'tabela discriminada de pedidos do dia');
  });
});

describe('Métricas & Vendas: Estilos CSS', () => {
  test('app.css define as classes visuais do módulo de relatórios e calendário', () => {
    assert.ok(css.includes('.rep-page'), '.rep-page');
    assert.ok(css.includes('.rep-calendar-bar'), '.rep-calendar-bar');
    assert.ok(css.includes('.rep-kpi-grid'), '.rep-kpi-grid');
    assert.ok(css.includes('.rep-kpi-card'), '.rep-kpi-card');
    assert.ok(css.includes('.rep-split-grid'), '.rep-split-grid');
    assert.ok(css.includes('.rep-method-bar'), '.rep-method-bar');
    assert.ok(css.includes('.rep-month-grid'), '.rep-month-grid');
    assert.ok(css.includes('.rep-day-cell'), '.rep-day-cell');
    assert.ok(css.includes('.rep-upgrade-preview'), '.rep-upgrade-preview');
  });
});
