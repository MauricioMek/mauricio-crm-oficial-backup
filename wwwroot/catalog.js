// CONTRAST-START (WCAG 2.1 relative luminance; the same block lives in catalog.js)
const relativeLuminance = hex => {
  const m = /^#?([0-9a-f]{6})$/i.exec(String(hex || '').trim());
  if (!m) return 0;
  const [r, g, b] = [0, 2, 4].map(i => {
    const c = parseInt(m[1].slice(i, i + 2), 16) / 255;
    return c <= 0.03928 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4);
  });
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
};
// Light backgrounds get dark text, dark backgrounds get white text.
const getContrastColor = hexColor => (relativeLuminance(hexColor) > 0.45 ? '#090d14' : '#ffffff');
// CONTRAST-END

window.PublicCatalog = {
  identifier() {
    const fromPath = window.location.pathname.split('/c/')[1];
    if (fromPath) return decodeURIComponent(fromPath.split('/')[0].split('?')[0]);
    const query = new URLSearchParams(location.search);
    return query.get('c') || query.get('t') || '';
  },

  personalCode() {
    const fromShort = window.location.pathname.match(/^\/d\/([^/]+)\/?$/i) || window.location.pathname.match(/^\/c\/[^/]+\/([^/]+)\/?$/i);
    if (fromShort) return decodeURIComponent(fromShort[1]).trim();
    return new URLSearchParams(location.search).get('k') || '';
  },

  mount(host, identifier, personalCode) {
    const $ = id => host.querySelector('#' + id);
    host.classList.add('cat-page', 'is-menu');
    const ic = (paths, size = 18) => `<svg width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${paths}</svg>`;
    const iconMenu = ic('<line x1="4" y1="7" x2="20" y2="7"/><line x1="4" y1="12" x2="20" y2="12"/><line x1="4" y1="17" x2="20" y2="17"/>');
    const iconCart = ic('<path d="M6 2L3 6v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V6l-3-4z"/><line x1="3" y1="6" x2="21" y2="6"/><path d="M16 10a4 4 0 0 1-8 0"/>');
    const iconCheck = ic('<polyline points="20 6 9 17 4 12"/>');
    const iconBack = ic('<line x1="19" y1="12" x2="5" y2="12"/><polyline points="12 19 5 12 12 5"/>', 16);
    host.innerHTML = `
      <div class="catalog-gate" id="catalogGate" role="dialog" aria-modal="true" aria-labelledby="catalogGateTitle" hidden>
        <div class="catalog-gate-card">
          <span class="catalog-gate-kicker">BEM-VINDO</span>
          <h2 id="catalogGateTitle">Como você deseja ser atendido hoje?</h2>
          <p>Selecione uma das opções abaixo para continuar:</p>
          <div class="catalog-gate-options">
            <button type="button" data-gate-flow="services">
              <span class="catalog-gate-icon" aria-hidden="true">🗓️</span>
              <span><strong>Catálogo de Serviços</strong><small>Consultas e procedimentos com agendamento de data e horário</small></span>
              <b aria-hidden="true">→</b>
            </button>
            <button type="button" data-gate-flow="products">
              <span class="catalog-gate-icon" aria-hidden="true">🛍️</span>
              <span><strong>Catálogo de Produtos</strong><small>Produtos para entrega em casa ou retirada na clínica</small></span>
              <b aria-hidden="true">→</b>
            </button>
          </div>
        </div>
      </div>
      <div class="cat-shell" id="shell" data-view="menu">
        <div class="cat-main-col">

          <section id="view-menu" class="cat-view">
            <header class="cat-header">
              <div class="cat-brand cat-skeleton-line" id="brand"></div>
              <div class="catalog-flow-switch" id="flowSwitch" role="tablist" aria-label="Tipo de catálogo" hidden>
                <button type="button" id="catalogModeServices" data-catalog-mode="services" role="tab">Serviços</button>
                <button type="button" id="catalogModeProducts" data-catalog-mode="products" role="tab">Produtos</button>
              </div>
              <span class="cat-badge" id="badge" hidden></span>
            </header>
            <div class="cat-profile" id="welcome" hidden></div>
            <div class="cat-chips" id="chips"></div>

            <div class="cat-sticky" id="menuTop">
              <div class="cat-search-box">
                <div class="cat-search-field">
                  <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><circle cx="11" cy="11" r="8"></circle><line x1="21" y1="21" x2="16.65" y2="16.65"></line></svg>
                  <input class="cat-search" id="q" type="search" placeholder="Buscar no cardápio..." aria-label="Buscar no cardápio" autocomplete="off">
                </div>
              </div>
              <div class="cat-tabs" id="tabs" role="tablist" aria-label="Categorias"></div>
            </div>

            <main class="cat-main" id="main">
              <div id="list" aria-live="polite"><div class="cat-grid">${'<div class="pcc-skeleton"></div>'.repeat(4)}</div></div>
              <p class="cat-err" id="err" role="alert" hidden></p>
            </main>
          </section>

          <section id="view-cart" class="cat-view cat-page-view" hidden></section>

          <section id="view-checkout" class="cat-view cat-page-view" hidden>
            <form class="cat-checkout" id="order" novalidate>
              <button type="button" class="cat-back" id="backToCart">${iconBack}<span>Voltar ao carrinho</span></button>
              <div class="cat-title-block">
                <span class="cat-kicker-chip">FINALIZAR</span>
                <h2 class="cat-serif" id="checkoutTitle">Finalizar pedido</h2>
              </div>

              <section class="cat-block">
                <h3>Seu pedido</h3>
                <div class="cart-lines" id="summary"></div>
              </section>

              <fieldset class="cat-block cat-fulfillment" id="fulfillBox">
                <legend>Como você prefere receber?</legend>
                <label class="cat-choice"><input type="radio" name="fulfillment" value="pickup" checked><span><strong>Retirada</strong><small id="pickupHint">Sem taxa de entrega</small></span></label>
                <label class="cat-choice" id="deliveryChoice"><input type="radio" name="fulfillment" value="delivery"><span><strong>Entrega</strong><small id="deliveryHint">Frete calculado pelo CEP</small></span></label>
              </fieldset>

              <section class="cat-block" id="pickupBox">
                <h3>Retirada na unidade</h3>
                <p id="pickupAddress"></p>
                <small class="cat-muted">Isento de frete.</small>
              </section>

              <section class="cat-block cat-fields" id="scheduleBox" hidden>
                <h3>Quando você prefere ser atendido?</h3>
                <div id="modalityBox" hidden>
                  <span class="cat-field-label">Como será o atendimento?</span>
                  <div class="cat-modalities" id="modalityChoices"></div>
                </div>
                <div class="cat-row">
                  <label>Data *<input type="date" name="scheduledDate" id="scheduledDate"></label>
                  <label>Turno
                    <select name="scheduledSlot" id="scheduledSlot">
                      <option value="manhã">Manhã (a partir das 09h)</option>
                      <option value="tarde">Tarde (a partir das 14h)</option>
                      <option value="noite">Noite (a partir das 18h30)</option>
                    </select>
                  </label>
                </div>
                <label>Horário preferencial (opcional)<input type="time" name="scheduledTime" min="07:00" max="20:00"></label>
                <p class="cat-service-duration" id="serviceDuration"></p>
                <div class="cat-place" id="placeBox" hidden></div>
              </section>

              <section class="cat-block cat-fields" id="deliveryBox" hidden>
                <h3 id="addressTitle">Endereço de entrega</h3>
                <label><span id="zipLabel">CEP *</span><input name="zip" id="zip" inputmode="numeric" maxlength="9" placeholder="00000-000" autocomplete="postal-code"></label>
                <p class="cat-freight" id="freightLine" role="status" aria-live="polite">Informe o CEP para calcular o frete.</p>
                <label>Rua *<input name="street" id="street" maxlength="200" autocomplete="address-line1"></label>
                <div class="cat-row">
                  <label>Número *<input name="number" id="number" maxlength="20" inputmode="numeric" autocomplete="off"></label>
                  <label>Complemento<input name="complement" maxlength="100" placeholder="Apto, bloco..." autocomplete="address-line2"></label>
                </div>
                <div class="cat-row">
                  <label>Bairro *<input name="district" id="district" maxlength="120"></label>
                  <label>Cidade *<input name="city" id="city" maxlength="120" autocomplete="address-level2"></label>
                </div>
              </section>

              <section class="cat-block cat-fields">
                <h3>Seus dados</h3>
                <label>Nome completo *<input name="name" required maxlength="200" placeholder="Ex: Maria Silva" autocomplete="name"></label>
                <label>WhatsApp para contato * <span class="cat-verified" id="phoneVerified" hidden><svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><polyline points="20 6 9 17 4 12"/></svg>WhatsApp Verificado</span><input name="phone" id="phone" required maxlength="16" inputmode="tel" placeholder="(11) 99999-9999" autocomplete="tel"></label>
                <label class="cat-extra-toggle" id="extraPhoneToggleBox" hidden><input type="checkbox" id="extraPhoneToggle"><span>Informar outro telefone para a entrega (recado/portaria)</span></label>
                <label id="extraPhoneBox" hidden>Telefone para o entregador<input name="deliveryContactPhone" id="deliveryContactPhone" maxlength="16" inputmode="tel" placeholder="(11) 99999-9999" autocomplete="off"></label>
                <label>E-mail (opcional)<input name="email" type="email" maxlength="200" placeholder="maria@exemplo.com" autocomplete="email"></label>
              </section>

              <fieldset class="cat-block cat-pay" id="payBox">
                <legend>Forma de pagamento</legend>
                <label class="cat-choice"><input type="radio" name="payment" value="pix"><span><strong>Pix</strong><small>A empresa envia a chave no WhatsApp</small></span></label>
                <label class="cat-choice"><input type="radio" name="payment" value="card"><span><strong>Cartão</strong><small>Na maquininha, na entrega ou retirada</small></span></label>
                <label class="cat-choice"><input type="radio" name="payment" value="cash"><span><strong>Dinheiro</strong><small>Informe o troco</small></span></label>
                <label class="cat-choice" id="payPickupChoice"><input type="radio" name="payment" value="pay_on_pickup" checked><span><strong id="payPickupTitle">Pagar no caixa</strong><small id="payPickupHint">Ao retirar no balcão</small></span></label>
                <label class="cat-change" id="changeBox" hidden>Troco para quanto?<input name="change" id="change" inputmode="decimal" placeholder="Ex: 100,00 (deixe vazio se não precisa)" maxlength="12"></label>
              </fieldset>

              <section class="cat-block cat-fields">
                <label>Observações gerais do pedido<textarea name="notes" maxlength="1000" rows="2" placeholder="Ex: Tocar a campainha..."></textarea></label>
                <label class="cat-remember"><input type="checkbox" id="remember"> <span>Lembrar meus dados para o próximo pedido (conforme LGPD). Ficam só neste aparelho e você pode apagar quando quiser.</span></label>
              </section>

              <dl class="cat-totals" id="totals"></dl>
              <p class="cat-err" id="orderErr" role="alert" hidden></p>
              <button type="submit" class="btn-ink" id="submitOrderBtn">Confirmar e Enviar Pedido</button>
            </form>
          </section>
        </div>

        <aside class="cat-side" id="cartSide" aria-label="Seu pedido"></aside>
      </div>

      <nav class="cat-bar" id="bar" aria-label="Etapas do pedido">
        <div class="cat-steps">
          <button type="button" class="cat-step active" data-step="menu">${iconMenu}<span id="menuStepLabel">Catálogo</span></button>
          <button type="button" class="cat-step" data-step="cart">${iconCart}<span id="cartStepLabel">Sacola</span><i class="cat-dot" id="barDot" hidden>0</i></button>
          <button type="button" class="cat-step" data-step="checkout" id="stepCheckout">${iconCheck}<span id="checkoutStepLabel">Finalizar</span></button>
        </div>
        <div class="cat-bar-total"><small>TOTAL</small><strong id="barTotal">R$ 0,00</strong></div>
      </nav>

      <div class="sheet" id="detailSheet" hidden>
        <div class="sheet-drawer item-detail" id="detailBody" role="dialog" aria-modal="true" aria-labelledby="detailTitle"></div>
      </div>
      <div class="cat-toast" id="toast" role="status" aria-live="polite" hidden></div>`;

    // Services and physical goods intentionally keep independent bags. They never share a checkout.
    const state = { catalog: null, view: 'menu', catalogMode: 'products', category: '', query: '', carts: { services: new Map(), products: new Map() }, mode: 'pickup', quote: null, modality: '', guest: null, personalCode: String(personalCode || PublicCatalog.personalCode() || '').trim() };
    let quoteSeq = 0;
    let lastFocus = null;
    const money = (value, currency) => new Intl.NumberFormat('pt-BR', { style: 'currency', currency: currency || 'BRL' }).format(value);
    const isDesktop = () => window.matchMedia('(min-width: 1024px)').matches;

    function maskBrPhone(value) {
      const d = String(value || '').replace(/\D/g, '').slice(0, 11);
      if (d.length < 3) return d;
      if (d.length < 8) return `(${d.slice(0, 2)}) ${d.slice(2)}`;
      return `(${d.slice(0, 2)}) ${d.slice(2, 7)}-${d.slice(7)}`;
    }
    const maskZip = value => { const d = String(value || '').replace(/\D/g, '').slice(0, 8); return d.length > 5 ? `${d.slice(0, 5)}-${d.slice(5)}` : d; };

    const digits = value => String(value || '').replace(/\D/g, '');
    // Catalog data comes from the tenant's database and this page is public: never trust it as HTML.
    const esc = value => String(value ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const safeHttpUrl = value => /^https?:\/\//i.test(value || '') ? value : '';
    // Product pictures: our own uploads (same origin) or https only. Anything else is dropped.
    const safeImageUrl = value => (/^\/uploads\/products\/[0-9a-f-]{36}\/[0-9a-f]{32}\.(jpg|png|webp)$/i.test(value || '') || /^https:\/\//i.test(value || '')) ? value : '';
    const initial = value => esc(Array.from(String(value || '?'))[0].toUpperCase());
    // Light vibration on touch devices; silently ignored elsewhere.
    const haptic = (ms = 10) => { try { navigator.vibrate && navigator.vibrate(ms); } catch (_) { /* unsupported */ } };
    // "100", "100,50", "1.250,00" -> number (NaN when it is not a number).
    const parseMoney = value => {
      let v = String(value || '').replace(/[^\d,.]/g, '');
      if (!v) return NaN;
      if (v.includes(',')) v = v.replace(/\./g, '').replace(',', '.');
      return Number(v);
    };
    const paymentLabels = { pix: 'Pix', card: 'Cartão', cash: 'Dinheiro', pay_on_pickup: 'Pagar no caixa/retirada', money: 'Dinheiro', credit_card: 'Cartão de crédito', debit_card: 'Cartão de débito', counter: 'Pagar no caixa/retirada' };

    function companyWa(text) {
      const phone = digits(state.catalog && state.catalog.whatsappNumber);
      if (!phone) return '';
      return `https://wa.me/${phone}?text=${encodeURIComponent(text)}`;
    }

    let toastTimer = null;
    function toast(message) {
      const el = $('toast');
      if (!el) return;
      el.textContent = message;
      el.hidden = false;
      clearTimeout(toastTimer);
      toastTimer = setTimeout(() => { el.hidden = true; }, 1600);
    }

    const fulfillment = () => (state.catalog && state.catalog.fulfillment) || {};
    const activeCart = () => state.carts[state.catalogMode];
    const currencyOf = () => (lines()[0]?.product.currency || state.catalog.products?.find(p => itemMatchesMode(p))?.currency || 'BRL');
    const qtyOf = id => (activeCart().get(id) || { qty: 0 }).qty;

    function lines() {
      return [...activeCart().entries()].map(([id, entry]) => {
        const product = (state.catalog.products || []).find(p => p.id === id);
        return product && entry.qty > 0 ? { product, quantity: entry.qty, note: entry.note || '', total: product.unitPrice * entry.qty } : null;
      }).filter(Boolean);
    }
    const subtotal = () => lines().reduce((n, i) => n + i.total, 0);
    const itemCount = () => lines().reduce((n, i) => n + i.quantity, 0);
    const freightNow = () => (hasPhysical() && state.mode === 'delivery' && state.quote && state.quote.available ? Number(state.quote.amount) || 0 : 0);
    const grandTotal = () => subtotal() + freightNow();

    // ---- services vs physical products (the catalog API tells them apart with `type`: 0 product, 1 service) ---------
    const isService = p => Number(p.type) === 1;
    const isPhysical = p => p.type === undefined || p.type === null || Number(p.type) === 0;
    const itemMatchesMode = p => state.catalogMode === 'services' ? isService(p) : isPhysical(p);
    const hasPhysical = () => lines().some(l => isPhysical(l.product));
    const hasServices = () => lines().some(l => isService(l.product));
    const catalogHas = test => ((state.catalog && state.catalog.products) || []).some(test);
    const MODALITY_LABEL = { presencial: 'Presencial na unidade', online: 'Online por vídeo', domicilio: 'Domiciliar' };
    const MODALITY_SHORT = { presencial: 'Presencial', online: 'Online', domicilio: 'Domicílio' };
    const modalitiesOf = p => (Array.isArray(p.serviceModalities) && p.serviceModalities.length ? p.serviceModalities : ['presencial']).filter(m => MODALITY_LABEL[m]);
    // Modalities every service in the cart can be delivered in.
    function cartModalities() {
      const sets = lines().filter(l => isService(l.product)).map(l => modalitiesOf(l.product));
      return sets.length ? sets.reduce((a, b) => a.filter(x => b.includes(x))) : [];
    }
    function chosenModality() {
      const list = cartModalities();
      return list.includes(state.modality) ? state.modality : (list[0] || '');
    }
    // 45 -> "45 min", 60 -> "1h", 90 -> "1h30"
    const durationLabel = min => {
      const n = Number(min) || 0;
      if (n < 60) return `${n} min`;
      const h = Math.floor(n / 60), m = n % 60;
      return m ? `${h}h${String(m).padStart(2, '0')}` : `${h}h`;
    };
    const needsAddress = () => (hasPhysical() && state.mode === 'delivery') || (hasServices() && chosenModality() === 'domicilio');
    const mapLinks = address => {
      const q = encodeURIComponent(address);
      return `<a href="https://www.google.com/maps/search/?api=1&query=${q}" target="_blank" rel="noopener">Google Maps ↗</a><a href="https://waze.com/ul?q=${q}&navigate=yes" target="_blank" rel="noopener">Waze ↗</a>`;
    };

    // ---- the three screens: Cardápio / Carrinho / Finalizar (no modals for cart or checkout) -----------------------
    const VIEWS = ['menu', 'cart', 'checkout'];
    function go(view) {
      if (!$('view-menu')) return; // the success screen replaced the page
      if (isDesktop() && view === 'cart') view = 'menu'; // on desktop the cart is always the side column
      if (view !== 'menu' && !lines().length) {
        view = 'menu';
        toast('Seu carrinho está vazio.');
      }
      state.view = view;
      $('shell').dataset.view = view;
      host.classList.toggle('is-menu', view === 'menu');
      VIEWS.forEach(v => { $('view-' + v).hidden = v !== view; });
      host.querySelectorAll('.cat-step').forEach(b => {
        const on = b.dataset.step === view;
        b.classList.toggle('active', on);
        b.setAttribute('aria-current', on ? 'page' : 'false');
      });
      if (view === 'cart') renderCartView();
      if (view === 'checkout') prepareCheckout();
      window.scrollTo({ top: 0, behavior: 'auto' });
    }

    function renderFlowSwitch() {
      if (!state.catalog) return;
      const hasServiceCatalog = catalogHas(isService);
      const hasProductCatalog = catalogHas(isPhysical);
      const switcher = $('flowSwitch');
      switcher.hidden = !(hasServiceCatalog && hasProductCatalog);
      const services = state.catalogMode === 'services';
      switcher.querySelectorAll('[data-catalog-mode]').forEach(button => {
        const active = button.dataset.catalogMode === state.catalogMode;
        button.classList.toggle('active', active);
        button.setAttribute('aria-selected', active ? 'true' : 'false');
        button.tabIndex = active ? 0 : -1;
      });
      $('q').placeholder = services ? 'Buscar serviços...' : 'Buscar produtos...';
      $('menuStepLabel').textContent = services ? 'Catálogo de Serviços' : 'Catálogo de Produtos';
      $('cartStepLabel').textContent = services ? 'Agendamento' : 'Sacola';
      $('checkoutStepLabel').textContent = services ? 'Agendar' : 'Finalizar';
    }

    function writeCatalogType(mode) {
      const url = new URL(location.href);
      url.searchParams.set('tipo', mode === 'services' ? 'servico' : 'produto');
      history.replaceState(null, '', url.pathname + url.search + url.hash);
    }

    function closeCatalogGate() {
      const gate = $('catalogGate');
      if (gate.hidden) return;
      gate.classList.add('is-closing');
      document.body.classList.remove('cat-gate-open');
      setTimeout(() => { gate.hidden = true; gate.classList.remove('is-closing'); }, 180);
    }

    function openCatalogGate() {
      const gate = $('catalogGate');
      gate.hidden = false;
      document.body.classList.add('cat-gate-open');
      gate.querySelector('[data-gate-flow="services"]').focus();
    }

    function switchCatalogMode(mode, syncUrl = true) {
      const available = mode === 'services' ? catalogHas(isService) : catalogHas(isPhysical);
      if (!available) return;
      const changed = mode !== state.catalogMode;
      state.catalogMode = mode;
      state.category = categoryOrder()[0] || '';
      state.query = '';
      state.mode = 'pickup';
      state.quote = null;
      state.modality = '';
      $('q').value = '';
      go('menu');
      if (syncUrl) writeCatalogType(mode);
      closeCatalogGate();
      renderFlowSwitch();
      if (changed) {
        renderHero();
        renderTabs();
        renderList();
        renderCart();
      }
    }

    $('flowSwitch').querySelectorAll('[data-catalog-mode]').forEach(button =>
      button.addEventListener('click', () => switchCatalogMode(button.dataset.catalogMode)));
    $('catalogGate').querySelectorAll('[data-gate-flow]').forEach(button =>
      button.addEventListener('click', () => switchCatalogMode(button.dataset.gateFlow)));

    // The single place where the cart changes: keeps cards, bar, side column and screens in sync.
    function setLine(id, qty, note, kind) {
      const product = (state.catalog.products || []).find(x => x.id === id);
      if (!product || !itemMatchesMode(product)) {
        toast('Escolha este item na seção correta do catálogo.');
        return;
      }
      const cart = activeCart();
      const current = cart.get(id);
      if (qty <= 0) cart.delete(id);
      else cart.set(id, { qty: Math.min(99, qty), note: note === undefined ? (current ? current.note : '') : note });
      haptic(kind === 'minus' ? 8 : 14);
      if (kind === 'add') toast(isService(product) ? 'Serviço adicionado ao agendamento' : 'Produto adicionado à sacola');
      updateCard(id);
      renderCart();
      renderFlowSwitch();
    }

    // ---- menu: category carousel + horizontal product cards ------------------------------------------------------
    function updateCard(id) {
      const card = $('list').querySelector(`[data-id="${CSS.escape(id)}"]`);
      if (!card) return;
      const qty = qtyOf(id);
      const product = (state.catalog.products || []).find(x => x.id === id) || {};
      const badge = card.querySelector('.pcc-count');
      badge.hidden = qty === 0;
      badge.textContent = isService(product) ? (qty === 1 ? '✓ Solicitado' : `✓ ${qty} solicitados`) : `+ ${qty} no pedido`;
      badge.classList.remove('pcc-pop');
      void badge.offsetWidth;
      if (qty > 0) badge.classList.add('pcc-pop');
    }

    // Categories keep the order the company set: first appearance in the (already ordered) product list.
    function categoryOrder() {
      return [...new Set((state.catalog.products || []).filter(itemMatchesMode).map(p => p.category))];
    }
    // Round thumbnail for a category: the company's category photo, else the first item photo, else the initial.
    function categoryThumb(name) {
      const fromApi = (state.catalog.categories || []).find(c => String(c.name || '').toLowerCase() === String(name).toLowerCase());
      const src = safeImageUrl(fromApi && fromApi.imageUrl)
        || safeImageUrl(((state.catalog.products || []).find(p => itemMatchesMode(p) && p.category === name && safeImageUrl(p.imageUrl)) || {}).imageUrl);
      return src ? `<img src="${esc(src)}" alt="" loading="lazy" decoding="async">` : `<b>${initial(name)}</b>`;
    }

    function renderTabs() {
      const cats = categoryOrder();
      const searching = !!state.query.trim();
      $('tabs').innerHTML = cats.map(c => `
        <button type="button" role="tab" aria-selected="${!searching && c === state.category}" data-cat="${esc(c)}" class="cat-tab ${!searching && c === state.category ? 'active' : ''}">
          <span class="cat-tab-thumb">${categoryThumb(c)}</span>
          <span>${esc(c)}</span>
        </button>`).join('');
      $('tabs').querySelectorAll('button').forEach(btn => btn.addEventListener('click', () => {
        state.category = btn.dataset.cat;
        state.query = '';
        $('q').value = '';
        renderTabs();
        renderList();
        btn.scrollIntoView({ inline: 'center', block: 'nearest' });
      }));
    }

    function cardHtml(p) {
      const src = safeImageUrl(p.imageUrl);
      const qty = qtyOf(p.id);
      const service = isService(p);
      const countText = service ? (qty === 1 ? '✓ Solicitado' : `✓ ${qty} solicitados`) : `+ ${qty} no pedido`;
      return `
        <div class="pcc-item-body">
          ${p.accentLabel ? `<span class="pcc-tag">${esc(p.accentLabel)}</span>` : ''}
          <h3>${esc(p.name)}</h3>
          <p class="pcc-item-desc">${esc(p.description || p.category)}</p>
          ${p.estimatedDurationMinutes ? `<span class="pcc-dur">⏱️ ${esc(durationLabel(p.estimatedDurationMinutes))}</span>` : ''}
          <span class="pcc-price-row">
            <span class="pcc-price">${money(p.unitPrice, p.currency)}</span>
            ${service ? `<button type="button" class="pcc-book" aria-label="Agendar ${esc(p.name)}">Agendar</button>` : ''}
          </span>
        </div>
        <div class="pcc-photo">
          ${src ? `<img src="${esc(src)}" alt="" loading="lazy" decoding="async">` : ''}<b>${initial(p.name)}</b>
          <span class="pcc-count" ${qty ? '' : 'hidden'}>${countText}</span>
          ${service ? '' : `<button type="button" class="pcc-quick" aria-label="Adicionar 1 ${esc(p.name)} ao pedido">+</button>`}
        </div>`;
    }

    function renderList() {
      const products = (state.catalog.products || []).filter(itemMatchesMode);
      const q = state.query.trim().toLowerCase();
      // The first category is selected by default. While searching, every category is searched.
      const visible = products.filter(p => q ? `${p.name} ${p.description || ''} ${p.category}`.toLowerCase().includes(q) : p.category === state.category);
      const list = $('list');
      list.innerHTML = '';
      if (!visible.length) {
        list.innerHTML = '<div class="cat-empty">Nenhum item encontrado.</div>';
        return;
      }
      const single = !q; // one category selected: no repeated heading
      const frag = document.createDocumentFragment();
      categoryOrder().forEach(category => {
        const group = visible.filter(p => p.category === category);
        if (!group.length) return;
        if (!single) {
          const title = document.createElement('h2');
          title.className = 'cat-section-title';
          title.textContent = category;
          frag.appendChild(title);
        }
        const grid = document.createElement('div');
        grid.className = 'cat-grid';
        group.forEach(p => {
          const card = document.createElement('article');
          card.className = 'pcc-item';
          card.dataset.id = p.id;
          card.tabIndex = 0;
          card.setAttribute('role', 'button');
          card.setAttribute('aria-label', `Escolher ${p.name}`);
          card.innerHTML = cardHtml(p);
          card.addEventListener('click', e => {
            if (e.target.closest('.pcc-quick')) { setLine(p.id, qtyOf(p.id) + 1, undefined, 'add'); return; }
            // A service needs its modality and preparation read first: the booking button opens the details.
            openItemDetailsModal(p);
          });
          card.addEventListener('keydown', e => {
            if ((e.key === 'Enter' || e.key === ' ') && e.target === card) { e.preventDefault(); openItemDetailsModal(p); }
          });
          grid.appendChild(card);
        });
        frag.appendChild(grid);
      });
      list.appendChild(frag);
      $('main').scrollTop = 0;
    }

    // ---- cart screen (and the desktop side column share the same markup) -----------------------------------------
    function cartLineHtml(l, editable) {
      const src = safeImageUrl(l.product.imageUrl);
      return `
        <div class="cl" data-id="${esc(l.product.id)}">
          <span class="cl-photo">${src ? `<img src="${esc(src)}" alt="" loading="lazy" decoding="async">` : `<b>${initial(l.product.name)}</b>`}</span>
          <div class="cl-main">
            <strong>${esc(l.product.name)}</strong>
            <span class="cl-line"><span class="cl-unit">${l.quantity}x · ${money(l.product.unitPrice, l.product.currency)} un.${l.product.estimatedDurationMinutes && isService(l.product) ? ` · ⏱️ ${esc(durationLabel(l.product.estimatedDurationMinutes))}` : ''}</span><b class="cl-total">${money(l.total, l.product.currency)}</b></span>
            ${l.note ? `<span class="cl-note">“${esc(l.note)}”</span>` : ''}
            ${editable ? `<div class="cl-actions">
              <div class="qty-soft">
                <button type="button" data-act="minus" aria-label="Diminuir ${esc(l.product.name)}">−</button>
                <span>${l.quantity}</span>
                <button type="button" data-act="plus" aria-label="Aumentar ${esc(l.product.name)}">+</button>
              </div>
              <button type="button" class="cl-link" data-act="edit">Editar</button>
              <button type="button" class="cl-remove" data-act="remove">Remover</button>
            </div>` : ''}
          </div>
        </div>`;
    }

    function cartCardHtml() {
      const items = lines();
      const cur = currencyOf();
      const count = itemCount();
      const services = state.catalogMode === 'services';
      return `
        <div class="cart-card">
          <div class="cart-card-head">
            <span class="cat-kicker-chip">${services ? 'SEU AGENDAMENTO' : 'SUA SACOLA'}</span>
            <span class="cart-card-count">${count} ${count === 1 ? 'item' : 'itens'} · ${money(subtotal(), cur)}</span>
          </div>
          <h2 class="cat-serif">${services ? 'Revise os serviços' : 'Revise os produtos'}</h2>
          <div class="cart-lines">
            ${items.length ? items.map(l => cartLineHtml(l, true)).join('') : `<p class="cart-empty">${services ? 'Seu agendamento está vazio. Escolha um serviço.' : 'Sua sacola está vazia. Escolha um produto.'}</p>`}
          </div>
          <div class="cart-subtotal"><span>Subtotal</span><strong>${money(subtotal(), cur)}</strong></div>
          <button type="button" class="btn-ink" data-act="checkout" ${items.length ? '' : 'disabled'}>${services ? 'Escolher data e horário' : 'Finalizar pedido'} ${iconCheck}</button>
          ${items.length ? '' : `<button type="button" class="cat-back is-center" data-act="menu">Voltar para ${services ? 'serviços' : 'produtos'}</button>`}
        </div>`;
    }

    function bindCartCard(container) {
      container.querySelectorAll('.cl').forEach(row => {
        const id = row.dataset.id;
        const product = (state.catalog.products || []).find(p => p.id === id);
        row.querySelector('[data-act="minus"]').addEventListener('click', () => setLine(id, qtyOf(id) - 1, undefined, 'minus'));
        row.querySelector('[data-act="plus"]').addEventListener('click', () => setLine(id, qtyOf(id) + 1, undefined, 'plus'));
        row.querySelector('[data-act="edit"]').addEventListener('click', () => openItemDetailsModal(product));
        row.querySelector('[data-act="remove"]').addEventListener('click', () => { setLine(id, 0, undefined, 'minus'); toast('Item removido'); });
      });
      container.querySelector('[data-act="checkout"]')?.addEventListener('click', () => go('checkout'));
      container.querySelector('[data-act="menu"]')?.addEventListener('click', () => go('menu'));
    }

    function renderCartView() {
      const view = $('view-cart');
      view.innerHTML = cartCardHtml();
      bindCartCard(view);
    }

    function renderCart() {
      const count = itemCount();
      $('barTotal').textContent = money(subtotal(), state.catalog ? currencyOf() : 'BRL');
      const dot = $('barDot');
      dot.hidden = count === 0;
      dot.textContent = String(count);

      $('cartSide').innerHTML = cartCardHtml();
      bindCartCard($('cartSide'));
      if (state.view !== 'menu' && !count) { go('menu'); return; }
      if (state.view === 'cart') renderCartView();
      if (state.view === 'checkout') renderCheckout();
      renderFlowSwitch();
    }

    // ---- item customization (the only modal left): quantity, live line total, per-item note ----------------------
    function openSheetEl(el) {
      lastFocus = document.activeElement;
      el.hidden = false;
      document.body.classList.add('cat-lock');
    }
    function closeSheetEl(el) {
      el.hidden = true;
      document.body.classList.remove('cat-lock');
      if (lastFocus && lastFocus.isConnected) lastFocus.focus({ preventScroll: true });
    }
    // Keep Tab inside the open sheet.
    function trapTab(e, el) {
      if (e.key !== 'Tab') return;
      const nodes = [...el.querySelectorAll('button:not([disabled]), input:not([disabled]):not([type="hidden"]), select, textarea, summary, a[href]')].filter(n => n.offsetParent !== null);
      if (!nodes.length) return;
      const first = nodes[0], last = nodes[nodes.length - 1];
      if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last.focus(); }
      else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first.focus(); }
    }
    function closeItemDetails() { closeSheetEl($('detailSheet')); }

    function openItemDetailsModal(p) {
      const existing = activeCart().get(p.id);
      let qty = Math.max(1, existing ? existing.qty : 1);
      const body = $('detailBody');
      const src = safeImageUrl(p.imageUrl);
      const service = isService(p);
      const modalities = modalitiesOf(p);
      let modality = modalities.includes(existing && existing.modality) ? existing.modality : (modalities.includes(state.modality) ? state.modality : modalities[0]);
      body.innerHTML = `
        <div class="item-detail-media">
          ${src ? `<img src="${esc(src)}" alt="" decoding="async">` : `<b>${initial(p.name)}</b>`}
          <button type="button" class="sheet-close item-detail-x" data-detail-close aria-label="Fechar">✕</button>
        </div>
        <div class="item-detail-content">
          <div class="item-detail-tags">
            ${p.accentLabel ? `<span class="pcc-tag">${esc(p.accentLabel)}</span>` : ''}
            ${p.estimatedDurationMinutes ? `<span class="item-detail-dur">⏱️ ${esc(durationLabel(p.estimatedDurationMinutes))}</span>` : ''}
          </div>
          <h3 id="detailTitle">${esc(p.name)}</h3>
          <p class="item-detail-desc">${esc(p.description || 'Sem descrição detalhada. Fale com a empresa para saber mais sobre este item.')}</p>
          <div class="item-detail-price">${money(p.unitPrice, p.currency)} <span class="cat-muted">${service ? 'por atendimento' : 'cada'}</span></div>
          ${service && p.preparationNotes ? `<div class="cat-prep"><strong>Orientações e requisitos prévios</strong><p>${esc(p.preparationNotes)}</p></div>` : ''}
          ${service ? `<div class="cat-modalities-wrap"><span class="cat-field-label">Como você prefere ser atendido?</span><div class="cat-modalities" id="detailModalities">${modalities.map(m => `<label class="cat-choice"><input type="radio" name="detailModality" value="${m}" ${m === modality ? 'checked' : ''}><span><strong>${MODALITY_LABEL[m]}</strong></span></label>`).join('')}</div></div>` : ''}
          <label>${service ? 'Observação para o atendimento' : 'Observação do item'}<textarea id="detailNote" maxlength="200" rows="2" placeholder="${service ? 'Ex: prefiro horário cedo, primeira consulta...' : 'Ex: sem cebola, ponto da carne...'}"></textarea></label>
          <div class="item-detail-qty">
            <strong>Quantidade</strong>
            <div class="qty-soft">
              <button type="button" data-act="minus" aria-label="Diminuir">−</button>
              <span id="detailQty" aria-live="polite">${qty}</span>
              <button type="button" data-act="plus" aria-label="Aumentar">+</button>
            </div>
          </div>
        </div>
        <div class="item-detail-foot"><button type="button" class="btn-ink" id="detailAdd"></button></div>`;
      body.querySelector('#detailNote').value = existing ? existing.note : '';
      const paint = () => {
        body.querySelector('#detailQty').textContent = qty;
        const verb = service ? (existing ? 'Atualizar solicitação' : 'Solicitar agendamento') : (existing ? 'Atualizar pedido' : 'Adicionar ao pedido');
        body.querySelector('#detailAdd').textContent = `${verb} · ${money(p.unitPrice * qty, p.currency)}`;
      };
      body.querySelectorAll('input[name="detailModality"]').forEach(r => r.addEventListener('change', () => { modality = r.value; }));
      paint();
      body.querySelector('[data-act="minus"]').addEventListener('click', () => { qty = Math.max(1, qty - 1); haptic(8); paint(); });
      body.querySelector('[data-act="plus"]').addEventListener('click', () => { qty = Math.min(99, qty + 1); haptic(12); paint(); });
      body.querySelector('[data-detail-close]').addEventListener('click', closeItemDetails);
      body.querySelector('#detailAdd').addEventListener('click', () => {
        const note = body.querySelector('#detailNote').value.trim().slice(0, 200);
        if (service) state.modality = modality;
        setLine(p.id, qty, note, existing ? 'plus' : 'add');
        closeItemDetails();
      });
      openSheetEl($('detailSheet'));
      body.querySelector('#detailAdd').focus({ preventScroll: true });
    }

    // ---- checkout screen -----------------------------------------------------------------------------------------
    function renderCheckout() {
      const box = $('summary');
      box.innerHTML = lines().map(l => cartLineHtml(l, false)).join('');
      syncCheckoutBlocks();
    }

    function renderTotals() {
      const cur = currencyOf();
      const sub = subtotal();
      const physical = hasPhysical();
      const delivery = physical && state.mode === 'delivery';
      const freight = freightNow();
      let freightRow = '';
      // Services never pay freight: the row only exists for physical products.
      if (delivery) {
        freightRow = state.quote && state.quote.available
          ? `<div><dt>Frete</dt><dd>${money(freight, cur)}</dd></div>`
          : '<div><dt>Frete</dt><dd class="cat-muted">a calcular</dd></div>';
      } else if (physical) {
        freightRow = '<div><dt>Frete</dt><dd class="cat-free">Grátis (retirada)</dd></div>';
      }
      $('totals').innerHTML = `
        <div><dt>Subtotal</dt><dd>${money(sub, cur)}</dd></div>
        ${freightRow}
        <div class="cat-total-row"><dt>Total</dt><dd>${money(sub + freight, cur)}</dd></div>`;
      $('submitOrderBtn').textContent = `${hasServices() && !physical ? 'Confirmar Agendamento' : 'Enviar Pedido'} · ${money(sub + freight, cur)}`;
    }

    const paymentValue = () => { const r = $('order').querySelector('input[name="payment"]:checked'); return r ? r.value : ''; };
    function syncPayment() {
      const physical = hasPhysical();
      const delivery = physical && state.mode === 'delivery';
      const onlineOnly = !physical && hasServices() && chosenModality() === 'online';
      // "Pagar no caixa" only exists when the customer comes to the store.
      $('payPickupChoice').hidden = delivery || onlineOnly;
      $('payPickupTitle').textContent = physical ? 'Pagar no caixa' : 'Pagar no atendimento';
      $('payPickupHint').textContent = physical ? 'Ao retirar no balcão' : 'No dia do atendimento';
      const radios = [...$('order').querySelectorAll('input[name="payment"]')];
      if ($('payPickupChoice').hidden && paymentValue() === 'pay_on_pickup') radios.find(r => r.value === 'pix').checked = true;
      if (!$('payPickupChoice').hidden && !paymentValue()) radios.find(r => r.value === 'pay_on_pickup').checked = true;
      $('changeBox').hidden = paymentValue() !== 'cash';
    }

    // Shows only what the cart needs: delivery/pickup for products, "Quando você prefere ser atendido?" for services.
    function renderModalityChoices() {
      const list = cartModalities();
      const box = $('modalityBox');
      box.hidden = list.length < 2;
      const current = chosenModality();
      $('modalityChoices').innerHTML = list.map(m => `<label class="cat-choice"><input type="radio" name="serviceModality" value="${m}" ${m === current ? 'checked' : ''}><span><strong>${MODALITY_LABEL[m]}</strong></span></label>`).join('');
      $('modalityChoices').querySelectorAll('input').forEach(r => r.addEventListener('change', () => { state.modality = r.value; syncCheckoutBlocks(); }));
    }
    function renderPlace() {
      const box = $('placeBox');
      const modality = chosenModality();
      const address = fulfillment().pickupAddress;
      if (!hasServices() || !modality) { box.hidden = true; box.innerHTML = ''; return; }
      box.hidden = false;
      if (modality === 'presencial') {
        box.innerHTML = address
          ? `<strong>Atendimento na unidade</strong><p>${esc(address)}</p><span class="cat-place-links">${mapLinks(address)}</span>`
          : '<strong>Atendimento na unidade</strong><p>A empresa confirma o endereço com você pelo WhatsApp.</p>';
      } else if (modality === 'online') {
        box.innerHTML = '<strong>Atendimento online</strong><p>A empresa envia o link da videochamada pelo WhatsApp.</p>';
      } else {
        box.innerHTML = '<strong>Atendimento em domicílio</strong><p>Informe o endereço do atendimento abaixo. Sem frete de entrega.</p>';
      }
    }
    function syncCheckoutBlocks() {
      const physical = hasPhysical(), services = hasServices();
      if (!physical) state.mode = 'pickup';
      $('checkoutTitle').textContent = services && !physical ? 'Agendar atendimento' : 'Finalizar pedido';
      $('fulfillBox').hidden = !physical;
      $('pickupBox').hidden = !physical || state.mode === 'delivery';
      $('scheduleBox').hidden = !services;
      if (services) { renderModalityChoices(); renderPlace(); }
      const duration = lines().filter(l => isService(l.product)).reduce((total, line) => total + (Number(line.product.estimatedDurationMinutes) || 0) * line.quantity, 0);
      $('serviceDuration').textContent = duration > 0 ? `Duração estimada total: ${durationLabel(duration)}` : 'A empresa confirmará a duração do atendimento.';
      const address = needsAddress();
      $('deliveryBox').hidden = !address;
      const freightApplies = physical && state.mode === 'delivery';
      $('addressTitle').textContent = freightApplies ? 'Endereço de entrega' : 'Endereço do atendimento';
      $('freightLine').hidden = !freightApplies;
      $('zipLabel').textContent = freightApplies ? 'CEP *' : 'CEP (opcional)';
      syncPayment();
      renderTotals();
    }

    function setMode(mode) {
      state.mode = mode === 'delivery' && fulfillment().deliveryAvailable ? 'delivery' : 'pickup';
      $('order').querySelectorAll('input[name="fulfillment"]').forEach(r => { r.checked = r.value === state.mode; });
      haptic(8);
      syncCheckoutBlocks();
      if (hasPhysical() && state.mode === 'delivery') requestQuote();
    }

    function setFreightLine(text, kind) {
      const el = $('freightLine');
      el.textContent = text;
      el.className = `cat-freight ${kind || ''}`;
    }

    // Freight comes from the company's own rule on the server (same engine the WhatsApp assistant uses).
    async function requestQuote() {
      const zip = digits($('zip').value);
      if (zip.length !== 8) { state.quote = null; setFreightLine('Informe o CEP para calcular o frete.', ''); renderTotals(); return; }
      const seq = ++quoteSeq;
      setFreightLine('Calculando frete...', 'loading');
      try {
        const response = await fetch('/api/public/catalog/freight', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ tenantId: state.catalog.tenantId, zip })
        });
        if (seq !== quoteSeq) return; // a newer ZIP is already being quoted
        const body = await response.json().catch(() => ({}));
        if (!response.ok) { state.quote = null; setFreightLine(body.message || 'Não foi possível calcular o frete.', 'bad'); renderTotals(); return; }
        state.quote = { ...body, zip };
        if (body.address) {
          // A new ZIP means a new street: replace what the previous ZIP filled in.
          if (body.address.street) $('street').value = body.address.street;
          if (body.address.district) $('district').value = body.address.district;
          if (body.address.city) $('city').value = body.address.state ? `${body.address.city}/${body.address.state}` : body.address.city;
        }
        if (body.available) {
          const km = body.distanceKm ? ` · ${Number(body.distanceKm).toLocaleString('pt-BR', { maximumFractionDigits: 1 })} km` : '';
          setFreightLine(`Frete: ${money(body.amount, currencyOf())}${km}`, 'ok');
        } else {
          setFreightLine(body.message || 'Entrega indisponível para este CEP.', 'bad');
        }
        renderTotals();
      } catch (_) {
        if (seq !== quoteSeq) return;
        state.quote = null;
        setFreightLine('Não foi possível consultar o frete agora. Tente de novo ou escolha retirada.', 'bad');
        renderTotals();
      }
    }

    // Saved data lives only in this browser. Personal links (/d/) and the universal link (/c/) use separate keys.
    function prefsKey() { return 'm2k-cat:' + (state.personalCode || 'c-' + ((state.catalog && state.catalog.slug) || identifier)); }
    function readPrefs() {
      try {
        const data = JSON.parse(localStorage.getItem(prefsKey()) || 'null');
        return data && data.consent === true ? data : null;
      } catch (_) { return null; }
    }
    function rememberGuest(data) {
      if (!$('remember').checked) {
        try { localStorage.removeItem(prefsKey()); } catch (_) {}
        return;
      }
      try {
        localStorage.setItem(prefsKey(), JSON.stringify({
          consent: true,
          name: String(data.get('name') || '').slice(0, 120),
          phone: digits(data.get('phone')).slice(0, 13),
          email: String(data.get('email') || '').slice(0, 200),
          zip: digits(data.get('zip')).slice(0, 8),
          street: String(data.get('street') || '').slice(0, 160),
          number: String(data.get('number') || '').slice(0, 20),
          district: String(data.get('district') || '').slice(0, 80),
          city: String(data.get('city') || '').slice(0, 80),
          complement: String(data.get('complement') || '').slice(0, 80)
        }));
      } catch (_) {}
    }
    function applyGuest() {
      const guest = state.guest;
      if (!guest) return;
      const form = $('order');
      if (!form.name.value && guest.displayName && guest.displayName !== 'Cliente') form.name.value = guest.displayName;
      if (state.identityLocked && guest.phone) {
        // The personal link is the customer's identity: the number cannot be edited in the checkout.
        form.phone.value = maskBrPhone(guest.phone);
        form.phone.readOnly = true;
        form.phone.classList.add('is-locked');
        form.phone.setAttribute('aria-readonly', 'true');
        $('phoneVerified').hidden = false;
        $('extraPhoneToggleBox').hidden = false;
      } else if (!digits(form.phone.value) && guest.phone) form.phone.value = maskBrPhone(guest.phone);
      if (!form.email.value && guest.email) form.email.value = guest.email;
      const address = guest.address || {};
      const zip = String(address.zipCode || '').replace(/\D/g, '');
      if (zip.length === 8 && fulfillment().deliveryAvailable) {
        if (!digits($('zip').value)) $('zip').value = maskZip(zip);
        if (!$('street').value) $('street').value = address.street || '';
        if (!$('number').value) $('number').value = address.number || '';
        if (!$('district').value) $('district').value = address.district || '';
        if (!$('city').value) $('city').value = address.city || '';
        if (!form.complement.value) form.complement.value = address.complement || '';
        if (hasPhysical()) state.mode = 'delivery';
      }
    }

    function prepareCheckout() {
      const f = fulfillment();
      const serviceFlow = state.catalogMode === 'services';
      $('backToCart').querySelector('span').textContent = isDesktop()
        ? `Voltar para ${serviceFlow ? 'serviços' : 'produtos'}`
        : `Voltar ${serviceFlow ? 'ao agendamento' : 'à sacola'}`;
      applyGuest();
      $('pickupAddress').textContent = f.pickupAddress || 'Combine o ponto de retirada pelo WhatsApp da empresa.';
      $('pickupHint').textContent = f.pickupMinutes ? `Sem taxa · pronto em ~${f.pickupMinutes} min` : 'Sem taxa de entrega';
      const deliveryOk = !!f.deliveryAvailable;
      $('deliveryChoice').classList.toggle('disabled', !deliveryOk);
      $('deliveryChoice').querySelector('input').disabled = !deliveryOk;
      $('deliveryHint').textContent = deliveryOk
        ? (f.deliveryMinutes ? `Frete por CEP · ~${f.deliveryMinutes} min` : 'Frete calculado pelo CEP')
        : 'Indisponível nesta empresa';
      if (!deliveryOk) state.mode = 'pickup';
      setMode(state.mode);
      $('orderErr').hidden = true;
      renderCheckout();
      syncCheckoutBlocks();
    }

    $('extraPhoneToggle').addEventListener('change', e => {
      $('extraPhoneBox').hidden = !e.target.checked;
      if (e.target.checked) $('deliveryContactPhone').focus(); else $('deliveryContactPhone').value = '';
    });
    $('deliveryContactPhone').addEventListener('input', e => { e.target.value = maskBrPhone(e.target.value); });
    $('phone').addEventListener('input', e => {
      e.target.value = maskBrPhone(e.target.value);
      e.target.classList.toggle('invalid', digits(e.target.value).length < 10);
    });
    $('zip').addEventListener('input', e => {
      e.target.value = maskZip(e.target.value);
      state.quote = null;
      clearTimeout($('zip')._t);
      if (digits(e.target.value).length === 8) $('zip')._t = setTimeout(requestQuote, 300);
      else { setFreightLine('Informe o CEP para calcular o frete.', ''); renderTotals(); }
    });
    $('order').querySelectorAll('input[name="fulfillment"]').forEach(r => r.addEventListener('change', () => setMode(r.value)));
    $('order').querySelectorAll('input[name="payment"]').forEach(r => r.addEventListener('change', syncPayment));
    $('backToCart').addEventListener('click', () => go(isDesktop() ? 'menu' : 'cart'));

    let searchTimer = null;
    $('q').addEventListener('input', e => {
      state.query = e.target.value;
      clearTimeout(searchTimer);
      searchTimer = setTimeout(() => { if (state.catalog) { renderTabs(); renderList(); } }, 120);
    });

    // Bottom bar: Cardápio / Carrinho / Finalizar
    host.querySelectorAll('.cat-step').forEach(btn => btn.addEventListener('click', () => go(btn.dataset.step)));

    const localToday = () => { const d = new Date(); return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`; };
    $('scheduledDate').min = localToday();
    $('detailSheet').addEventListener('click', e => { if (e.target === $('detailSheet')) closeItemDetails(); });
    document.addEventListener('keydown', e => {
      if ($('detailSheet') && !$('detailSheet').hidden) {
        trapTab(e, $('detailBody'));
        if (e.key === 'Escape') closeItemDetails();
      }
    });

    function stepIndex(status, count) {
      const s = String(status || '').toLowerCase();
      if (s.includes('encerr')) return -1;
      if (s.includes('entreg') || s.includes('conclu')) return count - 1;
      if (s.includes('saiu')) return Math.min(2, count - 1);
      if (s.includes('prepar') || s.includes('confirm') || s.includes('agenda')) return 1;
      return 0;
    }

    function showTracking(snap, waHref) {
      document.body.classList.remove('cat-lock');
      const steps = snap.service
        ? ['Solicitado', 'Confirmado na Agenda', 'Concluído']
        : ['Recebido', 'Em Preparo', 'Saiu para Entrega', 'Entregue'];
      const logo = safeHttpUrl(state.catalog && state.catalog.logoUrl)
        ? `<img class="status-logo" alt="" src="${esc(state.catalog.logoUrl)}">`
        : `<div class="status-logo">${initial((state.catalog && state.catalog.name) || 'Pedido')}</div>`;
      const cur = snap.currency || 'BRL';
      host.innerHTML = `
        <main class="status-page">
          <header class="status-head">
            ${logo}
            <div>
              <p class="cat-kicker">${esc((state.catalog && state.catalog.name) || 'Pedido')}</p>
              <h1>#${esc(snap.number)}</h1>
              <p>Registrado às ${esc(snap.registeredAt || '')}</p>
            </div>
          </header>
          <ol class="status-steps" id="statusSteps">${steps.map(label => `<li>${esc(label)}</li>`).join('')}</ol>
          <p class="status-now" id="statusNow">Recebido</p>
          <section class="cat-ok-list" aria-label="Resumo do pedido">
            ${(snap.lines || []).map(l => `<div class="status-line"><span>${esc(l.qty)}x ${esc(l.name)}</span><b>${money(l.total, cur)}</b></div>`).join('')}
            ${snap.freight != null ? `<div class="status-line"><span>${snap.delivery ? 'Entrega' : 'Retirada'}</span><b>${snap.delivery ? money(snap.freight, cur) : 'Grátis'}</b></div>` : ''}
            <div class="status-line"><span>Pagamento</span><b>${esc(snap.payText || '')}</b></div>
            <div class="status-line"><span>${snap.service ? 'Agendamento' : 'Local'}</span><b>${esc(snap.place || '')}</b></div>
            <div class="status-line cat-ok-total"><span>Total</span><b>${money(snap.total, cur)}</b></div>
          </section>
          <section class="loyalty" id="loyaltyCard">
            <h2>Pedido confirmado com sucesso!</h2>
            <p><strong>Deseja salvar seus dados para facilitar seus próximos pedidos?</strong></p>
            <p>Guardamos seu endereço e histórico para você não precisar preencher tudo de novo e nossa IA no WhatsApp reconhecer seu cadastro 24h.</p>
            <button type="button" class="btn-ink" id="saveConsentBtn">Sim, salvar meus dados e gerar meu link exclusivo</button>
            <button type="button" class="btn-text" id="skipConsentBtn">Agora não, apenas concluir</button>
          </section>
          ${waHref ? `<a class="btn-ink" id="companyWa" href="${esc(waHref)}" target="_blank" rel="noopener">Continuar no WhatsApp da Empresa</a>` : ''}
          <a class="cat-ok-back" href="/c/${encodeURIComponent(snap.slug || identifier)}">Voltar ao cardápio</a>
          <div class="cat-toast" id="toast" hidden></div>
        </main>`;

      const paint = status => {
        const at = stepIndex(status, steps.length);
        host.querySelectorAll('#statusSteps li').forEach((li, i) => {
          li.classList.toggle('is-done', at >= 0 && i <= at);
          li.classList.toggle('is-current', i === at);
        });
        $('statusNow').textContent = at < 0 ? 'Encerrado' : (status || steps[0]);
      };
      paint(snap.service ? 'Solicitado' : 'Recebido');
      const pull = async () => {
        try {
          const res = await fetch('/api/public/orders/' + encodeURIComponent(snap.orderId) + '/status', { cache: 'no-store' });
          if (!res.ok) return;
          const body = await res.json();
          paint(body.status);
        } catch (_) {}
      };
      pull();
      const timer = setInterval(pull, 20000);
      window.addEventListener('pagehide', () => clearInterval(timer), { once: true });

      $('skipConsentBtn').addEventListener('click', () => { $('loyaltyCard').hidden = true; });
      $('saveConsentBtn').addEventListener('click', async () => {
        const btn = $('saveConsentBtn');
        btn.disabled = true;
        try {
          const res = await fetch('/api/public/catalog/' + encodeURIComponent(snap.slug) + '/consent-personal-link', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ orderId: snap.orderId, consent: true })
          });
          const body = await res.json().catch(() => ({}));
          if (!res.ok) { btn.disabled = false; toast(body.message || 'Não foi possível criar o link agora.'); return; }
          const path = body.shortPath || ('/d/' + body.code);
          const url = location.origin + path;
          const share = companyWa(`Meu link para pedir de novo: ${url}`);
          $('loyaltyCard').classList.add('is-in');
          $('loyaltyCard').innerHTML = `
            <h2>Seu link pessoal foi criado!</h2>
            <p class="loyalty-url">${esc(url.replace(/^https?:\/\//, ''))}</p>
            <div class="loyalty-actions">
              <button type="button" class="btn-ink" id="copyLinkBtn">Copiar link</button>
              ${share ? `<a class="btn-ink" href="${esc(share)}" target="_blank" rel="noopener">Abrir no WhatsApp</a>` : ''}
            </div>
            <p>Dica: salve nos seus favoritos para pedir com 1 clique da próxima vez.</p>`;
          $('copyLinkBtn').addEventListener('click', async () => {
            try { await navigator.clipboard.writeText(url); toast('Link copiado.'); }
            catch (_) { toast(url); }
          });
        } catch (_) {
          btn.disabled = false;
          toast('Erro de comunicação. Tente de novo.');
        }
      });
    }

    function showOrderError(message) {
      const err = $('orderErr');
      err.hidden = false;
      err.textContent = message;
      err.scrollIntoView({ block: 'nearest', behavior: 'smooth' });
    }

    $('order').addEventListener('submit', async e => {
      e.preventDefault();
      const submitBtn = $('submitOrderBtn');
      const data = new FormData(e.target);
      const phone = digits(data.get('phone'));
      $('orderErr').hidden = true;

      if (!String(data.get('name') || '').trim()) { showOrderError('Informe seu nome completo.'); return; }
      if (phone.length < 10) {
        $('phone').classList.add('invalid');
        $('phone').focus();
        showOrderError('Informe um WhatsApp válido com DDD.');
        return;
      }

      const physical = hasPhysical(), services = hasServices();
      if (physical && services) {
        showOrderError('Não é possível misturar agendamento de serviços com produtos físicos. Conclua cada fluxo separadamente.');
        return;
      }
      const delivery = physical && state.mode === 'delivery'; // freight only ever applies to physical products
      const modality = services ? chosenModality() : '';
      const homeService = services && modality === 'domicilio';
      if (services && !modality) { showOrderError('Os serviços escolhidos não têm uma modalidade de atendimento em comum. Peça-os em pedidos separados.'); return; }
      if (delivery) {
        if (digits(data.get('zip')).length !== 8) { showOrderError('Informe o CEP de entrega.'); $('zip').focus(); return; }
        if (!state.quote || !state.quote.available || state.quote.zip !== digits(data.get('zip'))) {
          showOrderError('Aguarde o cálculo do frete para este CEP, ou escolha retirada.');
          return;
        }
      }
      if (delivery || homeService) {
        for (const [field, label] of [['street', 'a rua'], ['number', 'o número'], ['district', 'o bairro'], ['city', 'a cidade']]) {
          if (!String(data.get(field) || '').trim()) { showOrderError(`Informe ${label} ${delivery ? 'da entrega' : 'do atendimento'}.`); $(field).focus(); return; }
        }
      }
      if (services) {
        const day = data.get('scheduledDate');
        if (!day) { showOrderError('Escolha a data em que você prefere ser atendido.'); $('scheduledDate').focus(); return; }
        if (day < localToday()) { showOrderError('Escolha uma data de hoje em diante.'); $('scheduledDate').focus(); return; }
      }

      const payment = paymentValue() || (delivery ? 'pix' : 'pay_on_pickup');
      let changeFor = null;
      if (payment === 'cash' && String(data.get('change') || '').trim()) {
        changeFor = parseMoney(data.get('change'));
        if (!(changeFor > 0)) { showOrderError('Informe um valor de troco válido.'); $('change').focus(); return; }
        if (changeFor < grandTotal()) { showOrderError(`O troco deve ser para um valor igual ou maior que o total (${money(grandTotal(), currencyOf())}).`); $('change').focus(); return; }
      }

      // Only a service checkout can create an appointment on the company's calendar.
      const preferredDate = services ? (data.get('scheduledDate') || null) : null;
      const preferredSlot = preferredDate ? (data.get('scheduledTime') || data.get('scheduledSlot') || null) : null;
      if (preferredDate && preferredDate < localToday()) { showOrderError('Escolha uma data de hoje em diante.'); return; }
      // A home visit has no delivery fields on the server: the address travels in the notes the company reads.
      const homeAddress = homeService && !delivery
        ? `Endereço do atendimento: ${String(data.get('street')).trim()}, ${String(data.get('number')).trim()}${data.get('complement') ? ', ' + String(data.get('complement')).trim() : ''} - ${String(data.get('district')).trim()}, ${String(data.get('city')).trim()}${digits(data.get('zip')) ? ' - CEP ' + maskZip(data.get('zip')) : ''}`
        : '';
      const orderNotes = [data.get('notes') ? String(data.get('notes')).trim() : '', homeAddress].filter(Boolean).join('\n') || null;

      const wantsExtraPhone = $('extraPhoneToggle').checked;
      const extraPhone = wantsExtraPhone ? $('deliveryContactPhone').value.trim() : '';
      if (wantsExtraPhone && digits(extraPhone).length < 10) { showOrderError('Informe o telefone para o entregador com DDD, ou desmarque a opção.'); $('deliveryContactPhone').focus(); return; }
      submitBtn.disabled = true;
      const idleLabel = submitBtn.textContent;
      submitBtn.textContent = 'Enviando pedido...';
      const soldLines = lines();
      const items = soldLines.map(l => ({ productId: l.product.id, quantity: l.quantity, notes: l.note || null }));
      try {
        const response = await fetch('/api/public/catalog/order', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({
            tenantId: state.catalog.tenantId,
            customerName: String(data.get('name')).trim(),
            customerPhone: data.get('phone'),
            personalCode: state.identityLocked ? state.personalCode : null,
            deliveryContactPhone: extraPhone || null,
            customerEmail: data.get('email') || null,
            notes: orderNotes,
            preferredDate,
            preferredTimeSlot: preferredSlot,
            scheduledDate: services ? preferredDate : null,
            scheduledTimeSlot: services ? preferredSlot : null,
            serviceModality: services ? modality : null,
            fulfillment: delivery ? 'delivery' : 'pickup',
            deliveryZip: delivery ? digits(data.get('zip')) : null,
            deliveryStreet: delivery ? String(data.get('street')).trim() : null,
            deliveryNumber: delivery ? String(data.get('number')).trim() : null,
            deliveryComplement: delivery ? (String(data.get('complement') || '').trim() || null) : null,
            deliveryDistrict: delivery ? String(data.get('district')).trim() : null,
            deliveryCity: delivery ? String(data.get('city')).trim() : null,
            paymentMethod: payment,
            changeFor,
            items
          })
        });

        if (!response.ok) {
          const body = await response.json().catch(() => ({}));
          const detail = body.errors ? Object.values(body.errors).flat()[0] : null;
          showOrderError(detail || body.message || 'Não foi possível registrar o pedido.');
          submitBtn.disabled = false;
          submitBtn.textContent = idleLabel;
          return;
        }

        const saved = await response.json();
        rememberGuest(data);
        const cur = currencyOf();
        const freight = Number(saved.freightAmount) || 0;
        const total = Number(saved.total) || (soldLines.reduce((n, l) => n + l.total, 0) + freight);
        const payKey = String(saved.paymentMethod || '').toLowerCase();
        const payBase = (payKey === 'pay_on_pickup' || payKey === 'counter' || (!payKey && payment === 'pay_on_pickup')) && !physical ? 'Pagar no atendimento' : (paymentLabels[payKey] || paymentLabels[payment]);
        const payText = payBase + (payment === 'cash' && changeFor ? ` (troco para ${money(changeFor, cur)})` : '');
        const itemLines = soldLines.map(l => `• ${l.quantity}x ${l.product.name} — ${money(l.total, cur)}${l.note ? `\n   ↳ ${l.note}` : ''}`).join('\n');
        const slotText = preferredSlot ? ` · ${preferredSlot}` : '';
        const apptLine = services
          ? `Atendimento: ${preferredDate.split('-').reverse().join('/')}${slotText} (${MODALITY_SHORT[modality]})${modality === 'presencial' && fulfillment().pickupAddress ? '\nLocal: ' + fulfillment().pickupAddress : ''}${homeAddress ? '\n' + homeAddress : ''}`
          : '';
        const placeProducts = !physical ? '' : delivery
          ? `Entrega: ${String(data.get('street')).trim()}, ${String(data.get('number')).trim()}${data.get('complement') ? ', ' + String(data.get('complement')).trim() : ''} - ${String(data.get('district')).trim()}, ${String(data.get('city')).trim()} - CEP ${maskZip(data.get('zip'))}\nFrete: ${money(freight, cur)}`
          : `Retirada${fulfillment().pickupAddress ? ': ' + fulfillment().pickupAddress : ' na unidade'} (sem taxa de entrega)`;
        const place = [placeProducts, apptLine].filter(Boolean).join('\n');
        const when = !services && preferredDate ? `\nData pretendida: ${preferredDate.split('-').reverse().join('/')}${preferredSlot ? ' (' + preferredSlot + ')' : ''}` : '';
        const obs = data.get('notes') ? `\nObs: ${String(data.get('notes')).trim()}` : '';
        const orderId = saved.opportunityId || saved.leadId;
        const snap = {
          orderId,
          number: String(orderId).slice(0, 8),
          registeredAt: new Date().toLocaleString('pt-BR', { hour: '2-digit', minute: '2-digit', day: '2-digit', month: '2-digit' }),
          service: !!services,
          lines: soldLines.map(l => ({ qty: l.quantity, name: l.product.name, total: l.total })),
          freight: physical ? freight : null,
          delivery,
          payText,
          total,
          currency: cur,
          place: delivery
            ? `${String(data.get('street')).trim()}, ${String(data.get('number')).trim()} - ${String(data.get('district')).trim()}`
            : (services
              ? `${preferredDate.split('-').reverse().join('/')}${slotText} · ${MODALITY_SHORT[modality] || ''}`
              : (fulfillment().pickupAddress || 'Retirada na unidade')),
          slug: state.catalog.slug || identifier
        };
        try { sessionStorage.setItem('m2k-order-' + orderId, JSON.stringify(snap)); } catch (_) {}
        const track = `${location.origin}/catalog.html?status=${encodeURIComponent(orderId)}&c=${encodeURIComponent(snap.slug)}`;
        history.replaceState(null, '', track);
        const text = `Olá, ${state.catalog.name}! Acabei de fazer um pedido pelo catálogo.\n\n*Pedido #${snap.number}*\nCliente: ${String(data.get('name')).trim()} (${data.get('phone')})\n\nItens:\n${itemLines}\n\n${place}\nPagamento: ${payText}\n*Total: ${money(total, cur)}*${when}${obs}\n\nAcompanhe seu pedido em tempo real: ${track}`;
        showTracking(snap, companyWa(text));
      } catch (errReq) {
        submitBtn.disabled = false;
        submitBtn.textContent = idleLabel;
        showOrderError('Erro de comunicação ao enviar o pedido. Verifique sua conexão e tente de novo.');
      }
    });

    // ---- load: appearance, fulfillment and freight rules are read live from the company on every visit ---------
    function renderHero() {
      const c = state.catalog;
      const f = fulfillment();
      const logo = safeHttpUrl(state.catalog.logoUrl)
        ? `<img class="pcc-thumb" alt="" src="${esc(state.catalog.logoUrl)}">`
        : `<div class="pcc-thumb-placeholder">${initial(c.name)}</div>`;
      const sellsProducts = catalogHas(isPhysical), sellsServices = catalogHas(isService);
      const subtitle = sellsProducts && sellsServices
        ? (state.catalogMode === 'services' ? 'Catálogo de Serviços' : 'Catálogo de Produtos')
        : sellsProducts
          ? 'Catálogo de Produtos'
          : (sellsServices ? 'Catálogo de Serviços' : 'Catálogo');
      $('brand').classList.remove('cat-skeleton-line');
      $('brand').innerHTML = `
        ${logo}
        <div class="cat-brand-info">
          <h1>${esc(state.catalog.name)}</h1>
          <p class="cat-kicker">${subtitle}</p>
        </div>`;
      const badge = $('badge');
      if (f.isOpenNow === true) { badge.hidden = false; badge.className = 'cat-badge open'; badge.innerHTML = '<i></i>Aberto agora'; }
      else if (f.isOpenNow === false) { badge.hidden = false; badge.className = 'cat-badge closed'; badge.innerHTML = '<i></i>Fechado'; }
      const chips = [];
      if (state.catalogMode === 'services') {
        const serviceModalities = [...new Set((c.products || []).filter(isService).flatMap(modalitiesOf))];
        const modalitySummary = serviceModalities.map(key => MODALITY_SHORT[key]).filter(Boolean).join(' e ');
        chips.push('<span class="cat-chip">Agendamento com data e horário</span>');
        if (modalitySummary) chips.push(`<span class="cat-chip">Atendimento ${esc(modalitySummary)}</span>`);
        chips.push('<span class="cat-chip">Duração informada antes de agendar</span>');
      } else {
        chips.push(`<span class="cat-chip">Retirada${f.pickupMinutes ? ` · ~${esc(f.pickupMinutes)} min` : ''}</span>`);
        if (f.deliveryAvailable) chips.push(`<span class="cat-chip">Entrega${f.deliveryMinutes ? ` · ~${esc(f.deliveryMinutes)} min` : ' por CEP'}</span>`);
      }
      $('chips').innerHTML = chips.join('');
      renderProfile();
    }

    // Returning customer (personal link or data saved on this device): profile chip with a way to forget the data.
    function renderProfile() {
      const box = $('welcome');
      const name = String(state.guest?.displayName || '').trim();
      if (!state.guest || !name || name === 'Cliente') { box.hidden = true; box.innerHTML = ''; return; }
      const phone = state.guest.phoneMasked ? ` · ${esc(state.guest.phoneMasked)}` : '';
      const source = state.personalCode ? 'Pedidos anteriores reconhecidos' : 'Dados salvos neste aparelho';
      box.hidden = false;
      box.innerHTML = `
        <span class="cat-profile-avatar">${initial(name)}</span>
        <span class="cat-profile-text"><strong>Olá, ${esc(name)}!</strong><small>${source}${phone}</small></span>
        ${state.guest.fromDevice ? '<button type="button" class="cat-profile-forget" id="forgetMe">Esquecer meus dados</button>' : ''}`;
      $('forgetMe')?.addEventListener('click', () => {
        try { localStorage.removeItem(prefsKey()); } catch (_) {}
        if (state.personalCode) { state.guest.fromDevice = false; state.guest.email = ''; }
        else state.guest = null;
        $('remember').checked = false;
        renderProfile();
        toast('Dados apagados deste aparelho.');
      });
    }

    (async () => {
      const err = $('err');
      const fail = message => { $('list').innerHTML = ''; err.hidden = false; err.textContent = message; };
      let catalogId = identifier;
      if (state.personalCode) {
        try {
          const personal = await fetch('/api/public/delivery-links/' + encodeURIComponent(state.personalCode) + (identifier ? '?slug=' + encodeURIComponent(identifier) : ''), { cache: 'no-store' });
          if (!personal.ok) { fail('Link pessoal não encontrado ou expirado. Peça um novo link no WhatsApp.'); return; }
          if (personal.ok) {
            const body = await personal.json();
            state.guest = {
              displayName: String(body.displayName || '').slice(0, 120),
              phone: String(body.phone || '').replace(/\D/g, '').slice(0, 13),
              phoneMasked: String(body.phoneMasked || '').slice(0, 24),
              address: body.lastAddress || {}
            };
            state.identityLocked = state.guest.phone.length >= 10;
            if (!catalogId && body.catalogUrl) {
              catalogId = new URL(body.catalogUrl, location.origin).searchParams.get('c') || '';
            }
          }
        } catch (_) { /* the generic catalog still opens */ }
      }
      if (!catalogId) { fail('Link do catálogo incompleto.'); return; }
      try {
        const response = await fetch('/api/public/catalog/' + encodeURIComponent(catalogId), { cache: 'no-store' });
        if (!response.ok) { fail('Catálogo não encontrado ou inativo.'); return; }
        state.catalog = await response.json();
        // The company color is only an accent here: the page itself is always the warm light layout.
        if (/^#[0-9a-f]{6}$/i.test(state.catalog.primaryColorHex || '')) {
          document.documentElement.style.setProperty('--brand-primary', state.catalog.primaryColorHex);
          document.documentElement.style.setProperty('--on-brand-primary', getContrastColor(state.catalog.primaryColorHex));
          // Very light company colors keep their border/accent but the active tab text is darkened so it stays readable on the beige page.
          document.documentElement.style.setProperty('--tab-brand-mix', relativeLuminance(state.catalog.primaryColorHex) > 0.45 ? '40%' : '100%');
        }
        document.documentElement.dataset.theme = 'light';
        document.title = state.catalog.name + ' · Catálogo';
        const local = readPrefs();
        if (local) {
          const g = state.guest || (state.guest = { displayName: '', phone: '', address: {} });
          g.fromDevice = true;
          g.email = local.email || g.email || '';
          if (!g.displayName) g.displayName = local.name || '';
          if (!g.phone) g.phone = local.phone || '';
          g.address = {
            zipCode: g.address.zipCode || local.zip || '',
            street: g.address.street || local.street || '',
            number: g.address.number || local.number || '',
            district: g.address.district || local.district || '',
            city: g.address.city || local.city || '',
            complement: g.address.complement || local.complement || ''
          };
          $('remember').checked = true;
        }
        const hasServiceCatalog = catalogHas(isService);
        const hasProductCatalog = catalogHas(isPhysical);
        const requestedType = (new URLSearchParams(location.search).get('tipo') || '').trim().toLowerCase();
        const requestedMode = requestedType === 'servico' ? 'services' : requestedType === 'produto' ? 'products' : null;
        const requestedModeExists = requestedMode === 'services' ? hasServiceCatalog : requestedMode === 'products' ? hasProductCatalog : false;
        const shouldShowGate = hasServiceCatalog && hasProductCatalog && !requestedModeExists;
        state.catalogMode = requestedModeExists ? requestedMode : (hasServiceCatalog ? 'services' : 'products');
        state.category = categoryOrder()[0] || '';
        const statusId = new URLSearchParams(location.search).get('status');
        if (statusId && /^[0-9a-f-]{36}$/i.test(statusId)) {
          let snap = null;
          try { snap = JSON.parse(sessionStorage.getItem('m2k-order-' + statusId) || 'null'); } catch (_) {}
          showTracking(snap && snap.orderId === statusId ? snap : { orderId: statusId, number: statusId.slice(0, 8), slug: state.catalog.slug || identifier, lines: [], service: false }, '');
          return;
        }
        renderHero();
        renderFlowSwitch();
        renderTabs();
        renderList();
        renderCart();
        if (shouldShowGate) openCatalogGate();
      } catch (e) {
        fail('Falha ao carregar o cardápio. Verifique sua conexão e recarregue a página.');
      }
    })();
  }
};
