const { describe, test } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '..', '..', 'wwwroot');
const app = fs.readFileSync(path.join(root, 'app.js'), 'utf8');
const css = fs.readFileSync(path.join(root, 'app.css'), 'utf8');

describe('Live orders belt (landing screen)', () => {
  test('/app and /app/orders open the belt and login lands there', () => {
    assert.ok(app.includes("{ path: '/app', type: 'protected', name: 'crm-orders' }"));
    assert.ok(app.includes("{ path: '/app/orders', type: 'protected', name: 'crm-orders' }"));
    assert.ok(app.includes("AuthStore.isPlatformAdmin ? '/admin' : '/app/orders'"));
    assert.ok(app.includes("activeSection === 'orders'") && app.includes('Views.renderOrders(contentBody)'));
    assert.ok(app.includes("{ id: 'orders', path: '/app/orders', label: 'Pedidos ao Vivo'"));
  });

  test('the belt has the four operational stages and talks to /api/crm/orders', () => {
    for (const label of ['Recebido', 'Em Preparo', 'Pronto', 'Entregue / Concluído']) assert.ok(app.includes(`title: '${label}'`), label);
    assert.ok(app.includes("/api/crm/orders"));
    assert.ok(app.includes("method: 'PATCH', body: JSON.stringify({ status })"));
    assert.ok(app.includes('Iniciar preparo') && app.includes('Marcar pronto'));
  });

  test('new orders are watched everywhere with an optional sound and a WhatsApp shortcut', () => {
    assert.ok(app.includes('const OrderWatch = {'));
    assert.ok(app.includes('OrderWatch.start();'));
    assert.ok(app.includes('OrderWatch.stop();'));
    assert.ok(app.includes('m2k_orders_sound_'));
    assert.ok(app.includes('createOscillator'));
    assert.ok(app.includes('https://wa.me/${encodeURIComponent(o.whatsappPhone)}'));
    assert.ok(app.includes("'navOrdersCount'"));
    assert.ok(app.includes('id="ordCatalog"') && app.includes('/c/'));
    assert.ok(app.includes('id="ordSimulate"') && app.includes('/api/crm/orders/simulate-test'));
    assert.ok(app.includes('ord-tag is-test'));
  });

  test('orders are escaped before they reach the DOM', () => {
    assert.ok(app.includes('${escapeHtml(o.customerName)}'));
    assert.ok(app.includes('${escapeHtml(i)}'));
    assert.ok(!app.includes('<strong class="ord-name">${o.customerName}'));
  });

  test('belt columns scroll on their own', () => {
    assert.ok(css.includes('.ord-col-body'));
    assert.match(css, /\.ord-col-body \{[^}]*overflow-y: auto/);
    assert.ok(css.includes('.nav-live-count'));
  });
});

describe('Kanban stays the sales funnel', () => {
  test('columns are fixed to the viewport and scroll independently', () => {
    assert.match(css, /\.kanban-board \{ height: calc\(100vh - 290px\)/);
    assert.match(css, /\.kanban-dropzone \{[^}]*overflow-y: auto/);
  });

  test('search covers title, customer, value and phone; columns load 15 cards at a time', () => {
    assert.ok(app.includes('placeholder="Buscar por título, cliente, valor ou telefone..."'));
    assert.ok(app.includes("String(amount), amount.toLocaleString('pt-BR', { minimumFractionDigits: 2 })"));
    assert.ok(app.includes('const pageSize = 15;'));
    assert.ok(app.includes('data-col-more="${stage.id}">Carregar mais'));
    assert.ok(!app.includes('data-col-prev'));
  });

  test('catalog orders are no longer described as pipeline deals', () => {
    assert.ok(app.includes('Pedidos do catálogo ficam em Pedidos ao Vivo.'));
  });
});

describe('Live orders belt: native drag and drop', () => {
  test('active cards are draggable, cancelled ones are not', () => {
    assert.ok(app.includes(`\${cancelled ? '' : 'draggable="true"'}`));
    assert.ok(app.includes('.ord-card[draggable="true"]'));
  });

  test('drag lifecycle: dragstart, dragend, dragover, dragenter, dragleave and drop', () => {
    for (const evt of ['dragstart', 'dragend', 'dragover', 'dragenter', 'dragleave', 'drop']) assert.ok(app.includes(`'${evt}'`), evt);
    assert.ok(app.includes("e.dataTransfer.setData('text/plain', dragId)"));
    assert.ok(app.includes("e.dataTransfer.dropEffect = ok ? 'move' : 'none'"));
    assert.ok(app.includes('data-drop="${col.key}"'));
    assert.ok(app.includes("classList.add('is-dragging')"));
    assert.ok(app.includes("zone.classList.add('is-dragover')"));
  });

  test('drops move the card with an optimistic update and roll back when the API refuses', () => {
    assert.ok(app.includes('const moveOrder = async (id, target)'));
    assert.ok(app.includes('Api.crm.orders.setStatus(id, target)'));
    assert.ok(app.includes('order.status = before.status;'));
    assert.ok(app.includes('Ele voltou para a coluna anterior.'));
    assert.ok(app.includes('inflight.forEach((status, id)'), 'a poll must not undo a move that is still being saved');
  });

  test('only moves the backend accepts are drop targets, and cancelling asks first', () => {
    assert.ok(app.includes("received: ['preparing', 'cancelled']"));
    assert.ok(app.includes("ready: ['preparing', 'completed', 'cancelled']"));
    assert.ok(app.includes('id="ordCancelZone" data-drop="cancelled"'));
    assert.ok(app.includes("if (target === 'cancelled' && !(await confirmModal("));
  });

  test('the board is not rebuilt in the middle of a drag, and the buttons stay for touch screens', () => {
    assert.ok(app.includes('repaintAfterDrag = true'));
    assert.ok(app.includes("btn.addEventListener('click', () => moveOrder(card.dataset.id, btn.dataset.move))"));
    assert.ok(app.includes('data-move="${next}"'));
  });

  test('styles for the dragging card and the highlighted column', () => {
    assert.ok(css.includes('.ord-card.is-dragging'));
    assert.match(css, /\.ord-col\.is-dragover \{[^}]*var\(--brand-primary\)/);
    assert.ok(css.includes('.ord-cancel-zone'));
  });
});

describe('Live orders belt: products and services look different', () => {
  test('product card: delivery or counter pickup badge, items first, delay warning after 10 minutes', () => {
    assert.ok(app.includes("'🛵 Entrega' : '🏪 Retirada no Balcão'"));
    assert.ok(app.includes("ord-card ${service ? 'is-service' : 'is-product'}"));
    assert.ok(app.includes('Date.now() - new Date(o.createdAtUtc).getTime() > 10 * 60000'));
    assert.ok(app.includes('<ul class="ord-items">'));
    assert.ok(app.includes('${ICON.pin} ${escapeHtml(o.fulfillmentText'), 'delivery address');
  });

  test('service card: appointment banner, modality chip and a confirmation WhatsApp text', () => {
    assert.ok(app.includes('<div class="ord-slot'));
    assert.ok(app.includes('dayLabel(o.scheduledAt)') && app.includes('timeLabel(o.scheduledAt)'));
    for (const label of ['Presencial', 'Online', 'Em Domicílio']) assert.ok(app.includes(`'${label}'`), label);
    assert.ok(app.includes('ord-chip-mod is-${modalityKey(o)}'));
    assert.ok(app.includes('Podemos confirmar esse horário?'));
    assert.ok(app.includes("received: 'Aguardando confirmação', preparing: 'Confirmado'"));
  });

  test('services are ordered by the time of the appointment and flagged when the time has passed', () => {
    assert.ok(app.includes('isService(o) && o.scheduledAt ? o.scheduledAt : o.createdAtUtc'));
    assert.ok(app.includes('untilSlot(o.scheduledAt) < 0'));
    assert.ok(css.includes('.ord-card.is-service') && css.includes('.ord-slot.is-late'));
  });

  test('the transitions in the client mirror the backend rules', () => {
    const entity = fs.readFileSync(path.resolve(__dirname, '..', '..', 'src', 'M2K.Domain', 'Entities', 'CustomerOrder.cs'), 'utf8');
    assert.ok(entity.includes('OrderStatus.Received => Status is OrderStatus.Preparing or OrderStatus.Cancelled'));
    assert.ok(app.includes("completed: ['ready']"));
  });
});
