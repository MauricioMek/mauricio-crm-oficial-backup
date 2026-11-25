const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..', 'wwwroot');
const app = fs.readFileSync(path.join(root, 'app.js'), 'utf8');
const css = fs.readFileSync(path.join(root, 'app.css'), 'utf8');

describe('Agenda ao Vivo: route and navigation', () => {
  test('/app/agenda is a protected route rendered by the shared live board', () => {
    assert.ok(app.includes("{ path: '/app/agenda', type: 'protected', name: 'crm-agenda' }"));
    assert.ok(app.includes("activeSection === 'agenda'") && app.includes('Views.renderAgenda(contentBody)'));
    assert.ok(app.includes("renderAgenda(container) { Views.renderLiveBoard(container, 'agenda'); }"));
    assert.ok(app.includes("renderOrders(container) { Views.renderLiveBoard(container, 'orders'); }"));
    assert.ok(app.includes("agenda: 'Agenda ao Vivo'"));
  });

  test('the sidebar lists Agenda ao Vivo right below Pedidos ao Vivo', () => {
    const orders = app.indexOf("{ id: 'orders', path: '/app/orders', label: 'Pedidos ao Vivo'");
    const agenda = app.indexOf("{ id: 'agenda', path: '/app/agenda', label: 'Agenda ao Vivo'");
    assert.ok(orders > 0 && agenda > orders, 'orders then agenda');
    const between = app.slice(app.indexOf('\n', orders) + 1, agenda);
    assert.ok(between.trim() === '', 'nothing sits between the two items');
  });

  test('both live screens have a one-click switch with the waiting count of each side', () => {
    assert.ok(app.includes('id="ordSwitch"'));
    assert.ok(app.includes('href="/app/orders" data-link class="ord-switch-btn'));
    assert.ok(app.includes('href="/app/agenda" data-link class="ord-switch-btn'));
    assert.ok(app.includes('📦 Pedidos ao Vivo') && app.includes('🗓️ Agenda ao Vivo'));
    assert.ok(app.includes("setBadge('ordSwitchOrders'") && app.includes("setBadge('ordSwitchAgenda'"));
    assert.ok(css.includes('.ord-switch-btn.is-active'));
  });
});

describe('Agenda ao Vivo: the board', () => {
  test('four service columns map to the four backend statuses', () => {
    const block = app.slice(app.indexOf('const AGENDA_COLUMNS = ['), app.indexOf('const COLUMNS = agendaMode'));
    assert.match(block, /key: 'received', title: 'Aguardando Confirmação'/);
    assert.match(block, /key: 'preparing', title: 'Confirmado'/);
    assert.match(block, /key: 'ready', title: 'Em Atendimento'/);
    assert.match(block, /key: 'completed', title: 'Atendido \/ Concluído'/);
  });

  test('the agenda shows only service bookings and the orders board only products', () => {
    assert.ok(app.includes('const items = all.filter(o => agendaMode === isService(o));'));
    assert.ok(app.includes("const isServiceOrder = o => o.kind === 'service'"));
  });

  test('same drag and drop as the orders belt, with the agenda wording on the cancel strip', () => {
    assert.ok(app.includes("renderLiveBoard(container, mode = 'orders')"));
    assert.ok(app.includes('Solte aqui para cancelar o agendamento'));
    assert.ok(app.includes("cancelTitle: 'Cancelar agendamento'"));
    assert.ok(app.includes('Api.crm.orders.setStatus(id, target)'), 'a drop persists through PATCH /api/crm/orders/{id}/status');
    assert.ok(app.includes('draggable="true"') && app.includes('const moveOrder = async (id, target)'));
    assert.ok(app.includes('order.status = before.status;'), 'rollback when the API refuses');
  });

  test('cards: appointment banner with relative time, modality, phone and a confirmation WhatsApp', () => {
    assert.ok(app.includes('<div class="ord-slot'));
    assert.ok(app.includes('começa em ${Math.max(min, 1)} min') && app.includes('horário passou há'));
    assert.ok(app.includes("📞 ${escapeHtml(o.phone)}"));
    assert.ok(app.includes('Podemos confirmar esse horário?'));
    assert.ok(app.includes('isService(o) && o.scheduledAt ? o.scheduledAt : o.createdAtUtc'), 'nearest appointment first');
  });
});

describe('Agenda ao Vivo: real time and sound', () => {
  test('the shared watcher tells services apart in bubbles and toasts', () => {
    assert.ok(app.includes("bubbleOn('/app/agenda', 'navAgendaCount', agenda)"));
    assert.ok(app.includes('Novo agendamento de ${fresh[0].customerName}'));
    assert.ok(app.includes('received.filter(isServiceOrder).length'));
    assert.ok(app.includes("document.getElementById('navAgendaCount')?.remove()"));
  });

  test('a new booking, or one reopened from cancelled, rings in Aguardando Confirmação', () => {
    assert.ok(app.includes("this.known.get(o.id) === 'cancelled'"));
    assert.ok(app.includes('this.known = new Map(board.items.map(o => [o.id, o.status]))'));
    assert.ok(app.includes('this.beep();'));
    assert.ok(app.includes('const off = OrderWatch.subscribe(receive);'));
  });
});
