// SaigonBite UI behaviour. Everything here is progressive: without JS the forms still post normally.
(function () {
  'use strict';

  var root = document.documentElement;
  try {
    if (window.Capacitor) root.classList.add('sb-capacitor', 'sb-touch-app');
    else if (/android|iphone|ipad|ipod/i.test(navigator.userAgent || '')) root.classList.add('sb-touch-app');
  } catch (e) { }

  var reduced = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  // ---------- Toasts ----------
  function toast(message, type, timeout) {
    var region = document.getElementById('sb-toasts');
    if (!region || !message) return;
    var el = document.createElement('div');
    el.className = 'sb-toast' + (type === 'error' ? ' is-error' : '');
    el.setAttribute('role', type === 'error' ? 'alert' : 'status');
    var p = document.createElement('p');
    p.textContent = message;
    var close = document.createElement('button');
    close.type = 'button';
    close.setAttribute('aria-label', region.dataset.closeLabel || 'Close');
    close.textContent = '\u00d7';
    el.appendChild(p);
    el.appendChild(close);
    region.appendChild(el);
    function dismiss() {
      el.classList.add('is-leaving');
      setTimeout(function () { el.remove(); }, reduced ? 0 : 200);
    }
    close.addEventListener('click', dismiss);
    setTimeout(dismiss, timeout || 4500);
  }
  window.sbToast = toast;

  document.querySelectorAll('[data-toast-message]').forEach(function (el) {
    toast(el.dataset.toastMessage, el.dataset.toastType || 'success');
  });

  // ---------- Confirm before destructive actions, plus busy state on submit ----------
  var confirmModalEl = document.getElementById('sb-confirm');
  var confirmModal = null;
  var pendingConfirm = null;

  function askConfirm(message, onYes) {
    if (!confirmModalEl || !window.bootstrap) {
      if (window.confirm(message)) onYes();
      return;
    }
    confirmModal = confirmModal || new window.bootstrap.Modal(confirmModalEl);
    confirmModalEl.querySelector('[data-confirm-text]').textContent = message;
    pendingConfirm = onYes;
    confirmModal.show();
  }
  if (confirmModalEl) {
    confirmModalEl.querySelector('[data-confirm-yes]').addEventListener('click', function () {
      var run = pendingConfirm;
      pendingConfirm = null;
      confirmModal.hide();
      if (run) run();
    });
  }

  document.addEventListener('submit', function (e) {
    var form = e.target;
    if (!(form instanceof HTMLFormElement)) return;

    if (form.dataset.confirm && form.dataset.confirmed !== '1') {
      e.preventDefault();
      var submitter = e.submitter;
      askConfirm(form.dataset.confirm, function () {
        form.dataset.confirmed = '1';
        if (form.requestSubmit) form.requestSubmit(submitter || undefined); else form.submit();
      });
      return;
    }

    if (form.dataset.submitting === '1') { e.preventDefault(); return; }
    form.dataset.submitting = '1';
    var btn = e.submitter || form.querySelector('[type="submit"]');
    // Added on the next tick so the clicked button's name/formaction are already read.
    setTimeout(function () { if (btn) btn.classList.add('is-busy'); }, 0);
  });

  window.addEventListener('pageshow', function (e) {
    if (e.persisted) {
      document.querySelectorAll('form').forEach(function (f) { delete f.dataset.submitting; delete f.dataset.confirmed; });
      document.querySelectorAll('.is-busy').forEach(function (b) { b.classList.remove('is-busy'); });
      initDataImages(checkout || document);
    }
  });

  // ---------- Quantity steppers and the menu summary bar ----------
  var fmt = new Intl.NumberFormat(document.documentElement.lang || 'en');

  function menuCartKey(hubId) {
    return 'sb-menu-cart-v3-' + hubId;
  }

  function parseToppingCsv(csv) {
    if (!csv) return [];
    return csv.split(',').map(function (x) { return parseInt(x, 10); })
      .filter(function (id) { return !isNaN(id) && id > 0; });
  }

  function toppingCsv(ids) {
    return (ids || []).filter(function (id) { return id > 0; }).sort(function (a, b) { return a - b; }).join(',');
  }

  function toppingKey(ids) {
    return toppingCsv(ids);
  }

  function readUnitToppings(row) {
    var el = row.querySelector('[data-unit-toppings]');
    if (!el || !el.value) return [];
    try {
      var parsed = JSON.parse(el.value);
      if (!Array.isArray(parsed)) return [];
      return parsed.map(function (part) {
        return (part || []).map(function (x) { return parseInt(x, 10); })
          .filter(function (id) { return !isNaN(id) && id > 0; });
      });
    } catch (e) { return []; }
  }

  function writeUnitToppings(row, units) {
    var el = row.querySelector('[data-unit-toppings]');
    if (!el) return;
    el.value = JSON.stringify(units || []);
  }

  function ensureUnitToppings(row, qty) {
    var units = readUnitToppings(row);
    while (units.length < qty) units.push([]);
    if (units.length > qty) units.length = qty;
    writeUnitToppings(row, units);
    return units;
  }

  function menuCatalogMap() {
    var el = document.getElementById('sb-menu-catalog');
    if (!el) return {};
    try {
      var list = JSON.parse(el.textContent || '[]');
      var map = {};
      list.forEach(function (it) { map[String(it.id)] = it; });
      return map;
    } catch (e) { return {}; }
  }

  function toppingExtraForIds(ids, item) {
    if (!item || !item.toppings || !ids || !ids.length) return 0;
    var sum = 0;
    ids.forEach(function (tid) {
      var t = item.toppings.find(function (x) { return x.id === tid; });
      if (t) sum += parseFloat(t.extra) || 0;
    });
    return sum;
  }

  function rowSubtotal(row, catalog) {
    var input = row.querySelector('input[name="quantities"]');
    if (!input) return { count: 0, total: 0, mixed: false, unit: 0 };
    var qty = parseInt(input.value, 10) || 0;
    var itemId = row.getAttribute('data-item-id');
    var item = catalog[itemId];
    var base = parseFloat(input.dataset.price) || 0;
    if (qty <= 0) return { count: 0, total: 0, mixed: false, unit: base };

    var units = ensureUnitToppings(row, qty);
    var total = 0;
    var firstUnit = -1;
    var mixed = false;
    for (var i = 0; i < qty; i++) {
      var unitPrice = base + toppingExtraForIds(units[i], item);
      total += unitPrice;
      var u = Math.round(unitPrice);
      if (firstUnit < 0) firstUnit = u;
      else if (firstUnit !== u) mixed = true;
    }
    return { count: qty, total: total, mixed: mixed, unit: qty ? total / qty : base };
  }

  function mergeRowToCartLines(menuItemId, qty, units) {
    var groups = {};
    for (var i = 0; i < qty; i++) {
      var ids = (units[i] || []).slice();
      var key = toppingKey(ids);
      if (!groups[key]) groups[key] = { toppingIds: ids, quantity: 0 };
      groups[key].quantity++;
    }
    return Object.keys(groups).map(function (key) {
      return { menuItemId: menuItemId, quantity: groups[key].quantity, toppingIds: groups[key].toppingIds };
    });
  }

  function buildMenuCartLinesJson() {
    var form = document.getElementById('sb-menu-form');
    if (!form) return '[]';
    var lines = [];
    form.querySelectorAll('[data-item-row]').forEach(function (row) {
      var idIn = row.querySelector('input[name="itemIds"]');
      var qIn = row.querySelector('input[name="quantities"]');
      if (!idIn || !qIn) return;
      var qty = parseInt(qIn.value, 10) || 0;
      if (qty <= 0) return;
      var menuItemId = parseInt(idIn.value, 10);
      if (!menuItemId) return;
      var units = ensureUnitToppings(row, qty);
      mergeRowToCartLines(menuItemId, qty, units).forEach(function (line) { lines.push(line); });
    });
    return JSON.stringify(lines);
  }

  function saveMenuCart() {
    var form = document.getElementById('sb-menu-form');
    if (!form) return;
    var hub = form.querySelector('input[name="hubId"]');
    if (!hub) return;
    var cart = {};
    form.querySelectorAll('[data-item-row]').forEach(function (row) {
      var idIn = row.querySelector('input[name="itemIds"]');
      var qIn = row.querySelector('input[name="quantities"]');
      if (!idIn || !qIn) return;
      var q = parseInt(qIn.value, 10) || 0;
      if (q > 0) {
        cart[idIn.value] = { q: q, u: ensureUnitToppings(row, q) };
      }
    });
    try {
      sessionStorage.setItem(menuCartKey(hub.value), JSON.stringify(cart));
    } catch (e) { }
  }

  function loadMenuCart() {
    var form = document.getElementById('sb-menu-form');
    if (!form) return;
    var hub = form.querySelector('input[name="hubId"]');
    if (!hub) return;
    try {
      var raw = sessionStorage.getItem(menuCartKey(hub.value));
      var restoredEl = document.getElementById('sb-menu-restored-cart');
      if (restoredEl) {
        var restored = JSON.parse(restoredEl.textContent || '[]');
        if (Array.isArray(restored)) {
          var serverCart = {};
          restored.forEach(function (line) {
            var itemId = String(line.MenuItemId != null ? line.MenuItemId : line.menuItemId);
            var qty = parseInt(line.Quantity != null ? line.Quantity : line.quantity, 10) || 0;
            var toppings = line.ToppingIds || line.toppingIds || [];
            if (!itemId || itemId === '0' || qty <= 0) return;
            if (!serverCart[itemId]) serverCart[itemId] = { q: 0, u: [] };
            serverCart[itemId].q += qty;
            for (var i = 0; i < qty; i++)
              serverCart[itemId].u.push((toppings || []).slice());
          });
          sessionStorage.setItem(menuCartKey(hub.value), JSON.stringify(serverCart));
          raw = JSON.stringify(serverCart);
        }
      }
      if (!raw) return;
      var cart = JSON.parse(raw);
      form.querySelectorAll('[data-item-row]').forEach(function (row) {
        var idIn = row.querySelector('input[name="itemIds"]');
        var qIn = row.querySelector('input[name="quantities"]');
        if (!idIn || !qIn || cart[idIn.value] == null) return;
        var saved = cart[idIn.value];
        var qVal = typeof saved === 'object' ? saved.q : saved;
        var max = parseInt(qIn.max, 10); if (isNaN(max)) max = 20;
        var q = Math.max(0, Math.min(max, parseInt(qVal, 10) || 0));
        qIn.value = q;
        if (q > 0) {
          if (typeof saved === 'object' && saved.u && Array.isArray(saved.u)) {
            writeUnitToppings(row, saved.u.slice(0, q));
            while (readUnitToppings(row).length < q) ensureUnitToppings(row, q);
          } else if (typeof saved === 'object' && saved.t && saved.t.length) {
            var units = [];
            for (var i = 0; i < q; i++) units.push(i === 0 ? saved.t.slice() : []);
            writeUnitToppings(row, units);
          } else ensureUnitToppings(row, q);
        }
      });
    } catch (e) { }
  }

  function bump(el) {
    if (reduced || !el) return;
    el.classList.remove('bump');
    void el.offsetWidth;
    el.classList.add('bump');
  }

  function updateSummary() {
    var bar = document.getElementById('sb-summary');
    if (!bar) return;
    if (document.body) document.body.classList.add('sb-cart-active');
    var catalog = menuCatalogMap();
    var count = 0, total = 0;
    document.querySelectorAll('[data-item-row]').forEach(function (row) {
      var input = row.querySelector('input[name="quantities"]');
      var qty = parseInt(input.value, 10) || 0;
      if (qty > 0) ensureUnitToppings(row, qty);
      else writeUnitToppings(row, []);
      var sub = rowSubtotal(row, catalog);
      var priceCell = row.querySelector('[data-row-price]');
      if (priceCell) {
        if (sub.mixed && qty > 1) {
          var modalEl = document.getElementById('sb-menu-modal');
          var mixedLabel = (modalEl && modalEl.dataset.mixedLabel) || 'Varies';
          priceCell.textContent = mixedLabel;
        } else {
          priceCell.textContent = fmt.format(Math.round(sub.unit)) + '\u00a0\u20ab';
        }
      }
      row.classList.toggle('is-picked', qty > 0);
      var hasTop = readUnitToppings(row).some(function (u) { return u && u.length > 0; });
      row.classList.toggle('has-toppings', hasTop);
      count += sub.count;
      total += sub.total;
    });
    var countEl = bar.querySelector('[data-sum-count]');
    var totalEl = bar.querySelector('[data-sum-total]');
    var changed = countEl.textContent !== String(count);
    if (window.sbCountTo) {
      window.sbCountTo(countEl, count, function (v) { return String(Math.round(v)); });
      window.sbCountTo(totalEl, total, function (v) { return fmt.format(Math.round(v)) + '\u00a0\u20ab'; });
    } else {
      countEl.textContent = count;
      totalEl.textContent = fmt.format(total) + '\u00a0\u20ab';
    }
    if (changed) { bump(countEl); bump(totalEl); }
    var go = bar.querySelector('[data-sum-go]');
    go.classList.toggle('is-disabled', count === 0);
    go.setAttribute('aria-disabled', count === 0 ? 'true' : 'false');
    saveMenuCart();
  }

  function flyPlusOne(btn) {
    if (reduced) return;
    var bar = document.getElementById('sb-summary');
    if (!bar) return;
    var a = btn.getBoundingClientRect(), b = bar.getBoundingClientRect();
    var dot = document.createElement('span');
    dot.className = 'sb-fly';
    dot.textContent = '+1';
    dot.style.left = (a.left + a.width / 2) + 'px';
    dot.style.top = (a.top + a.height / 2) + 'px';
    dot.style.setProperty('--dx', (b.left + 40 - a.left - a.width / 2) + 'px');
    dot.style.setProperty('--dy', (b.top + b.height / 2 - a.top - a.height / 2) + 'px');
    document.body.appendChild(dot);
    setTimeout(function () { dot.remove(); }, 650);
  }

  document.addEventListener('click', function (e) {
    var btn = e.target.closest('[data-step]');
    if (!btn) return;
    var stepper = btn.closest('.sb-stepper');
    // Only the number box; the row also holds a hidden itemIds input that must never be touched.
    var input = stepper && stepper.querySelector('input[type="number"]');
    if (!input) return;
    var min = parseInt(input.min, 10); if (isNaN(min)) min = 0;
    var max = parseInt(input.max, 10); if (isNaN(max)) max = 99;
    var delta = parseInt(btn.dataset.step, 10);
    var before = parseInt(input.value, 10) || 0;
    var next = Math.max(min, Math.min(max, before + delta));
    input.value = next;
    if (next > before) flyPlusOne(btn);
    input.dispatchEvent(new Event('input', { bubbles: true }));
  });
  document.addEventListener('input', function (e) {
    if (e.target.matches('input[name="quantities"]')) updateSummary();
  });
  document.addEventListener('click', function (e) {
    var go = e.target.closest('[data-sum-go]');
    if (go && go.classList.contains('is-disabled')) e.preventDefault();
  });
  function dockCartBar() {
    var bar = document.getElementById('sb-summary');
    var form = document.getElementById('sb-menu-form');
    if (!bar || !form || bar.classList.contains('is-docked')) return;
    var touch = document.documentElement.classList.contains('sb-touch-app')
      || document.documentElement.classList.contains('sb-capacitor')
      || (window.matchMedia && window.matchMedia('(max-width: 767.98px)').matches);
    if (!touch) return;
    var ph = document.createElement('div');
    ph.className = 'sb-summarybar-placeholder';
    ph.setAttribute('aria-hidden', 'true');
    bar.parentNode.insertBefore(ph, bar);
    document.body.appendChild(bar);
    bar.classList.add('is-docked');
    var submit = bar.querySelector('[data-sum-go]');
    if (submit) submit.setAttribute('form', form.id);
    if (document.body) document.body.classList.add('sb-cart-active');
    function syncH() { ph.style.height = bar.offsetHeight + 'px'; }
    syncH();
    if (window.ResizeObserver) (new ResizeObserver(syncH)).observe(bar);
    window.addEventListener('resize', syncH, { passive: true });
  }

  if (document.getElementById('sb-summary') && document.body) document.body.classList.add('sb-cart-active');
  if (document.querySelector('.sb-placebar') && document.body) document.body.classList.add('sb-checkout-active');
  loadMenuCart();
  dockCartBar();
  updateSummary();

  var menuForm = document.getElementById('sb-menu-form');
  if (menuForm) {
    menuForm.addEventListener('submit', function () {
      var out = document.getElementById('sb-cart-lines-json');
      if (out) out.value = buildMenuCartLinesJson();
    });
  }

  if (window.Capacitor) {
    var installCard = document.getElementById('sb-pwa-install-card');
    if (installCard) { installCard.hidden = true; installCard.classList.add('d-none'); }
  }

  // ---------- Photos and logos: look for a file by convention, else keep the drawn placeholder ----------
  function slug(t) {
    return (t || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/\u0111/g, 'd')
      .replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '');
  }
  function initDataImages(root) {
    var boxes = [];
    if (!root || root === document) boxes = Array.prototype.slice.call(document.querySelectorAll('[data-img-base]'));
    else {
      if (root.matches && root.matches('[data-img-base]')) boxes.push(root);
      if (root.querySelectorAll) boxes = boxes.concat(Array.prototype.slice.call(root.querySelectorAll('[data-img-base]')));
    }
    boxes.forEach(function (box) {
      if (box.dataset.imgLoading === '1') return;
      if (box.classList.contains('has-img') && box.querySelector('img')) return;
      var kept = box.querySelector('img[src]');
      if (kept) {
        var src = kept.getAttribute('src') || '';
        if (src.indexOf('/uploads/') === 0) {
          box.classList.add('has-img');
          return;
        }
      }
      box.dataset.imgLoading = '1';
      box.querySelectorAll('img').forEach(function (n) { n.remove(); });
      box.classList.remove('has-img');
      var isLogo = box.classList.contains('sb-paylogo');
      var exts = isLogo ? ['svg', 'png', 'webp', 'jpg', 'jpeg'] : ['jpg', 'jpeg', 'png', 'webp'];
      var bases = [box.dataset.imgBase];
      if (box.dataset.imgName) {
        bases.push(box.dataset.imgBase.replace(/[^\/]+$/, '') + slug(box.dataset.imgName));
      }
      var candidates = [];
      bases.forEach(function (base) { exts.forEach(function (x) { candidates.push(base + '.' + x); }); });
      var i = 0;
      function done() { delete box.dataset.imgLoading; }
      function tryNext() {
        if (i >= candidates.length) { done(); return; }
        var img = new Image();
        img.alt = '';
        img.onload = function () {
          box.querySelectorAll('svg').forEach(function (n) { n.remove(); });
          box.appendChild(img);
          box.classList.add('has-img');
          var host = box.closest('.sb-banner, .sb-cover');
          if (host) host.classList.add('has-photo');
          done();
        };
        img.onerror = tryNext;
        img.src = candidates[i++];
      }
      tryNext();
    });
  }
  initDataImages();

  // ---------- Menu: category chips, search and sort ----------
  var menuRows = Array.prototype.slice.call(document.querySelectorAll('[data-item-row]'));
  if (menuRows.length) {
    var chips = document.querySelectorAll('.sb-chip[data-filter]');
    var searchBox = document.getElementById('sb-search');
    var sortBox = document.getElementById('sb-sort');
    var noMatch = document.getElementById('sb-nomatch');
    var activeCat = 'all';
    menuRows.forEach(function (r, i) { r.dataset.order = i; });

    function plain(t) {
      return (t || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/\u0111/g, 'd');
    }
    function flip(fn) { if (window.sbFlip) window.sbFlip(fn); else fn(); }
    function applyFilters() {
      var q = plain(searchBox ? searchBox.value.trim() : '');
      var shown = 0;
      menuRows.forEach(function (row) {
        var ok = (activeCat === 'all' || row.dataset.cat === activeCat) && (!q || plain(row.dataset.name).indexOf(q) !== -1);
        row.hidden = !ok;
        if (ok) shown++;
      });
      document.querySelectorAll('[data-brand-block]').forEach(function (block) {
        block.hidden = !block.querySelector('[data-item-row]:not([hidden])');
      });
      if (noMatch) noMatch.hidden = shown !== 0;
    }
    function applySort() {
      var mode = sortBox ? sortBox.value : 'default';
      document.querySelectorAll('[data-brand-block]').forEach(function (block) {
        var list = Array.prototype.slice.call(block.querySelectorAll('[data-item-row]'));
        list.sort(function (a, b) {
          if (mode === 'default') return a.dataset.order - b.dataset.order;
          var d = (parseFloat(a.dataset.price) || 0) - (parseFloat(b.dataset.price) || 0);
          return mode === 'asc' ? d : -d;
        });
        // Rows (with their hidden itemIds) move together, so form order stays consistent.
        list.forEach(function (r) { block.appendChild(r); });
      });
    }
    chips.forEach(function (chip) {
      chip.addEventListener('click', function () {
        activeCat = chip.dataset.filter;
        chips.forEach(function (c) {
          var on = c === chip;
          c.classList.toggle('is-on', on);
          c.setAttribute('aria-pressed', on ? 'true' : 'false');
        });
        flip(applyFilters);
      });
    });
    if (searchBox) {
      searchBox.addEventListener('input', function () { flip(applyFilters); });
      // Enter in the search box must not submit the order form.
      searchBox.addEventListener('keydown', function (e) { if (e.key === 'Enter') e.preventDefault(); });
    }
    if (sortBox) sortBox.addEventListener('change', function () { flip(applySort); });

    var menuModalEl = document.getElementById('sb-menu-modal');
    var menuModalActiveRow = null;
    var menuModal = null;
    var toppingFree = (menuModalEl && menuModalEl.dataset.freeLabel) || 'Free';

    if (menuModalEl && menuModalEl.parentElement !== document.body)
      document.body.appendChild(menuModalEl);

    function menuItemFromCatalog(row) {
      var catalog = menuCatalogMap();
      var id = row.getAttribute('data-item-id');
      if (!id) return null;
      return catalog[id] || catalog[String(id)] || null;
    }

    function openMenuDetail(row) {
      if (!menuModalEl) return false;
      var Bs = window.bootstrap;
      if (!Bs || !Bs.Modal) return false;
      var item = menuItemFromCatalog(row);
      if (!item) return false;
      menuModalActiveRow = row;
      var titleEl = document.getElementById('sb-menu-modal-title');
      if (titleEl) titleEl.textContent = item.name || '';
      var catEl = menuModalEl.querySelector('[data-modal-cat]');
      var descEl = menuModalEl.querySelector('[data-modal-desc]');
      if (catEl) catEl.textContent = item.cat || '';
      if (descEl) descEl.textContent = item.desc || '';
      var photo = menuModalEl.querySelector('[data-modal-photo]');
      if (photo) {
        photo.innerHTML = '';
        if (item.img) {
          var im = document.createElement('img');
          im.src = item.img;
          im.alt = '';
          im.loading = 'lazy';
          photo.appendChild(im);
          photo.hidden = false;
        } else {
          photo.hidden = true;
        }
      }
      var qIn = row.querySelector('input[name="quantities"]');
      var qty = parseInt(qIn && qIn.value, 10) || 0;
      var portionTpl = (menuModalEl.dataset.portionLabel || 'Item {0} of {1}');
      var noTop = menuModalEl.dataset.noTopping || 'No toppings';
      var qtyFirst = menuModalEl.dataset.qtyFirst || '';
      var portionsWrap = menuModalEl.querySelector('[data-modal-portions-wrap]');
      var portionsHost = menuModalEl.querySelector('[data-modal-portions]');
      var qtyNote = menuModalEl.querySelector('[data-modal-qty-note]');
      if (portionsHost) portionsHost.innerHTML = '';

      var units = qty > 0 ? ensureUnitToppings(row, qty) : [];

      function syncModalPrice() {
        if (!portionsHost) return;
        var base = parseFloat(item.price) || 0;
        var sum = 0;
        portionsHost.querySelectorAll('[data-portion-block]').forEach(function (block, idx) {
          var ids = [];
          block.querySelectorAll('input[data-modal-top]:checked').forEach(function (cb) {
            ids.push(parseInt(cb.value, 10));
          });
          sum += base + toppingExtraForIds(ids, item);
        });
        var priceEl = menuModalEl.querySelector('[data-modal-price]');
        if (priceEl) priceEl.textContent = fmt.format(Math.round(sum)) + '\u00a0\u20ab';
      }

      function bindPortionChange() {
        if (!portionsHost) return;
        portionsHost.querySelectorAll('input[data-modal-top]').forEach(function (cb) {
          cb.onchange = syncModalPrice;
        });
      }

      if (qty <= 0) {
        if (portionsWrap) portionsWrap.hidden = false;
        if (qtyNote) qtyNote.textContent = qtyFirst;
        if (portionsHost) portionsHost.innerHTML = '';
      } else if (item.toppings && item.toppings.length && portionsWrap && portionsHost) {
        portionsWrap.hidden = false;
        if (qtyNote) qtyNote.textContent = '';
        for (var p = 0; p < qty; p++) {
          var block = document.createElement('div');
          block.className = 'sb-menu-portion border rounded p-2 mb-2';
          block.setAttribute('data-portion-block', String(p));
          var head = document.createElement('div');
          head.className = 'fw-semibold small mb-1';
          head.textContent = portionTpl.replace('{0}', String(p + 1)).replace('{1}', String(qty));
          block.appendChild(head);
          var hint = document.createElement('p');
          hint.className = 'small text-muted mb-2';
          hint.textContent = noTop;
          block.appendChild(hint);
          var ul = document.createElement('ul');
          ul.className = 'list-unstyled sb-menu-toppings mb-0';
          var picked = units[p] || [];
          item.toppings.forEach(function (t) {
            var li = document.createElement('li');
            li.className = 'mb-2';
            var label = document.createElement('label');
            label.className = 'd-flex align-items-center gap-2';
            var cb = document.createElement('input');
            cb.type = 'checkbox';
            cb.className = 'form-check-input mt-0';
            cb.value = String(t.id);
            cb.checked = picked.indexOf(t.id) !== -1;
            cb.dataset.modalTop = '1';
            label.appendChild(cb);
            var span = document.createElement('span');
            span.className = 'flex-grow-1';
            span.textContent = t.name;
            label.appendChild(span);
            var price = document.createElement('span');
            price.className = 'small text-muted tabular';
            price.textContent = t.extra > 0 ? ('+' + fmt.format(t.extra) + '\u00a0\u20ab') : toppingFree;
            label.appendChild(price);
            li.appendChild(label);
            ul.appendChild(li);
          });
          block.appendChild(ul);
          portionsHost.appendChild(block);
        }
        bindPortionChange();
        syncModalPrice();
      } else if (portionsWrap) {
        portionsWrap.hidden = qty <= 1;
        if (qtyNote) qtyNote.textContent = qty > 0 ? '' : qtyFirst;
      }
      menuModal = menuModal || Bs.Modal.getOrCreateInstance(menuModalEl);
      menuModal.show();
      return true;
    }

    document.addEventListener('click', function (e) {
      if (e.target.closest('.modal')) return;
      if (e.target.closest('.sb-stepper') || e.target.closest('[data-step]')) return;
      if (e.target.closest('input[name="quantities"]')) return;
      var row = e.target.closest('[data-menu-detail]');
      if (!row || !menuModalEl) return;
      var onDetail = e.target.closest('[data-menu-detail-btn], .sb-photo, .sb-item-info');
      if (!onDetail) return;
      if (openMenuDetail(row)) e.preventDefault();
    });

    if (menuModalEl) {
      menuModalEl.addEventListener('click', function (e) { e.stopPropagation(); });
      var done = menuModalEl.querySelector('[data-modal-done]');
      if (done) done.addEventListener('click', function () {
        if (!menuModalActiveRow) return;
        var qIn = menuModalActiveRow.querySelector('input[name="quantities"]');
        var qty = parseInt(qIn && qIn.value, 10) || 0;
        if (qty <= 0) {
          menuModalActiveRow = null;
          return;
        }
        var portionsHost = menuModalEl.querySelector('[data-modal-portions]');
        var units = [];
        if (portionsHost) {
          portionsHost.querySelectorAll('[data-portion-block]').forEach(function (block) {
            var ids = [];
            block.querySelectorAll('input[data-modal-top]:checked').forEach(function (cb) {
              ids.push(parseInt(cb.value, 10));
            });
            units.push(ids);
          });
        }
        while (units.length < qty) units.push([]);
        writeUnitToppings(menuModalActiveRow, units);
        updateSummary();
        menuModalActiveRow = null;
      });
      menuModalEl.addEventListener('hidden.bs.modal', function () {
        menuModalActiveRow = null;
        document.body.classList.remove('sb-menu-modal-open');
      });
      menuModalEl.addEventListener('shown.bs.modal', function () {
        document.body.classList.add('sb-menu-modal-open');
      });
    }

    var clear = document.querySelector('[data-sum-clear]');
    if (clear) clear.addEventListener('click', function () {
      menuRows.forEach(function (row) {
        row.querySelector('input[name="quantities"]').value = 0;
        writeUnitToppings(row, []);
      });
      var form = document.getElementById('sb-menu-form');
      var hub = form && form.querySelector('input[name="hubId"]');
      if (hub) {
        try { sessionStorage.removeItem(menuCartKey(hub.value)); } catch (e) { }
      }
      updateSummary();
    });
  }

  // ---------- Back to top ----------
  var topBtn = document.getElementById('sb-top');
  if (topBtn) {
    window.addEventListener('scroll', function () { topBtn.hidden = window.scrollY < 400; }, { passive: true });
    topBtn.addEventListener('click', function () { window.scrollTo({ top: 0, behavior: reduced ? 'auto' : 'smooth' }); });
  }

  // ---------- Checkout: line totals, draft persistence, re-price on quantity/district ----------
  var stale = document.getElementById('sb-stale');
  var checkout = document.getElementById('checkout-form');
  var previewTimer = null;
  var checkoutPreviewInFlight = false;

  function checkoutHubId() {
    if (!checkout) return null;
    var hub = checkout.querySelector('input[name="HubId"]');
    return hub ? hub.value : null;
  }

  function checkoutDraftKey() {
    var hub = checkoutHubId();
    return hub ? 'sb-checkout-draft-v1-' + hub : null;
  }

  function readCheckoutDraft() {
    var key = checkoutDraftKey();
    if (!key) return null;
    try {
      var raw = sessionStorage.getItem(key);
      return raw ? JSON.parse(raw) : null;
    } catch (e) { return null; }
  }

  function syncMenuCartFromCheckout() {
    var hub = checkoutHubId();
    if (!hub) return;
    var cart = {};
    checkout.querySelectorAll('[data-checkout-line]').forEach(function (row) {
      var idIn = row.querySelector('input[name$=".MenuItemId"]');
      var qIn = row.querySelector('input[name$=".Quantity"]');
      if (!idIn || !qIn) return;
      var q = parseInt(qIn.value, 10) || 0;
      if (q > 0) cart[idIn.value] = q;
    });
    try { sessionStorage.setItem(menuCartKey(hub), JSON.stringify(cart)); } catch (e) { }
  }

  function saveCheckoutDraft() {
    if (!checkout) return;
    var key = checkoutDraftKey();
    if (!key) return;
    var pay = checkout.querySelector('input[name="PaymentMethod"]:checked');
    var draft = {
      deliveryAddress: (checkout.querySelector('#DeliveryAddress') || {}).value || '',
      district: (checkout.querySelector('#District') || {}).value || '',
      hotelName: (checkout.querySelector('#HotelName') || {}).value || '',
      roomNumber: (checkout.querySelector('#RoomNumber') || {}).value || '',
      voucherCode: (checkout.querySelector('#VoucherCode') || {}).value || '',
      paymentMethod: pay ? pay.value : ''
    };
    try { sessionStorage.setItem(key, JSON.stringify(draft)); } catch (e) { }
  }

  function applyCheckoutDraft() {
    if (!checkout) return;
    var draft = readCheckoutDraft();
    if (!draft) return;
    var addr = checkout.querySelector('#DeliveryAddress');
    if (addr && draft.deliveryAddress) addr.value = draft.deliveryAddress;
    var dist = checkout.querySelector('#District');
    if (dist && draft.district) {
      var has = Array.prototype.some.call(dist.options, function (o) { return o.value === draft.district; });
      if (has) dist.value = draft.district;
    }
    var hotel = checkout.querySelector('#HotelName');
    if (hotel && draft.hotelName) hotel.value = draft.hotelName;
    var room = checkout.querySelector('#RoomNumber');
    if (room && draft.roomNumber) room.value = draft.roomNumber;
    var voucher = checkout.querySelector('#VoucherCode');
    if (voucher && draft.voucherCode) voucher.value = draft.voucherCode;
    // Quantities come from the server cart only (TempData). Restoring client-side qty here
    // re-applied invalid baskets after lobby → checkout when preview had failed (BR1).
    if (draft.paymentMethod) {
      var pay = checkout.querySelector('input[name="PaymentMethod"][value="' + draft.paymentMethod + '"]');
      if (pay) pay.checked = true;
    }
  }

  function updateCheckoutLineTotal(row) {
    if (!row) return;
    var qIn = row.querySelector('input[name$=".Quantity"]');
    var totalCell = row.querySelector('[data-line-total]');
    if (!qIn || !totalCell) return;
    var price = parseFloat(row.dataset.unitPrice || row.querySelector('input[name$=".UnitPrice"]')?.value) || 0;
    var qty = parseInt(qIn.value, 10) || 0;
    totalCell.textContent = fmt.format(Math.round(price * qty)) + '\u00a0\u20ab';
  }

  function checkoutPreviewUrl() {
    if (!checkout) return null;
    var btn = checkout.querySelector('button[formaction*="Preview"]')
      || checkout.querySelector('button[formaction*="preview"]');
  return btn ? btn.getAttribute('formaction') : null;
  }

  var lastCheckoutAlertHtml = '';

  function syncCheckoutNotices(announce) {
    var curAlerts = document.getElementById('sb-checkout-alerts');
    var notices = document.getElementById('sb-checkout-notices');
    if (!notices) return;
    var html = curAlerts ? curAlerts.innerHTML.trim() : '';
    notices.innerHTML = html;
    var first = notices.querySelector('.alert-danger, .alert-warning');
    notices.hidden = !html;
    if (!html) {
      lastCheckoutAlertHtml = '';
      return;
    }
    var changed = html !== lastCheckoutAlertHtml;
    lastCheckoutAlertHtml = html;
    if (!announce || !changed) return;
    try { notices.scrollIntoView({ behavior: reduced ? 'auto' : 'smooth', block: 'nearest' }); } catch (e) { }
    if (first && window.sbToast) {
      var kind = first.classList.contains('alert-danger') ? 'error' : 'warning';
      window.sbToast(first.textContent.replace(/\s+/g, ' ').trim(), kind, 7000);
    }
  }

  function refreshCheckoutPriceFromHtml(html) {
    var doc = new DOMParser().parseFromString(html, 'text/html');
    var newForm = doc.getElementById('checkout-form');
    if (!newForm) return false;

    var newAlerts = doc.getElementById('sb-checkout-alerts');
    var curAlerts = document.getElementById('sb-checkout-alerts');
    if (newAlerts && curAlerts) curAlerts.innerHTML = newAlerts.innerHTML;
    syncCheckoutNotices(true);

    var newTicket = newForm.querySelector('input[name="DistanceTicket"]');
    var ticket = checkout.querySelector('input[name="DistanceTicket"]');
    if (newTicket && ticket) ticket.value = newTicket.value;

    var newPrice = doc.querySelector('.sb-co-price');
    var curPrice = checkout.querySelector('.sb-co-price');
    if (newPrice && curPrice) curPrice.innerHTML = newPrice.innerHTML;

    var newPay = doc.querySelector('.sb-co-pay');
    var curPay = checkout.querySelector('.sb-co-pay');
    if (newPay && curPay) {
      curPay.innerHTML = newPay.innerHTML;
      initDataImages(curPay);
      applyCheckoutDraft();
    }

    var newPlaceTotal = doc.querySelector('.sb-placebar .sb-placetotal strong');
    var curPlaceTotal = document.querySelector('.sb-placebar .sb-placetotal strong');
    if (newPlaceTotal && curPlaceTotal) curPlaceTotal.textContent = newPlaceTotal.textContent;

    var newItems = doc.querySelector('.sb-co-items');
    var curItems = checkout.querySelector('.sb-co-items');
    if (newItems && curItems) {
      curItems.innerHTML = newItems.innerHTML;
      initDataImages(curItems);
      curItems.querySelectorAll('[data-checkout-line]').forEach(updateCheckoutLineTotal);
      syncMenuCartFromCheckout();
    }

    var newPlaceBtn = doc.querySelector('.sb-placebar button[type="submit"]');
    var curPlaceBtn = document.querySelector('.sb-placebar button[type="submit"]');
    if (newPlaceBtn && curPlaceBtn) {
      curPlaceBtn.disabled = newPlaceBtn.hasAttribute('disabled');
    }

    var priced = !doc.querySelector('.sb-co-price .alert-info');
    if (priced) syncMenuCartFromCheckout();

    stale = document.getElementById('sb-stale');
    if (stale) stale.classList.remove('show');
    saveCheckoutDraft();
    return true;
  }

  function runCheckoutPreview() {
    if (!checkout || checkoutPreviewInFlight) return;
    var url = checkoutPreviewUrl();
    if (!url) return;
    checkoutPreviewInFlight = true;
    saveCheckoutDraft();
    if (stale) stale.classList.add('show');

    var formData = new FormData(checkout);
    fetch(url, {
      method: 'POST',
      body: formData,
      credentials: 'same-origin',
      headers: { Accept: 'text/html' }
    }).then(function (r) {
      if (!r.ok) throw new Error('preview');
      return r.text();
    }).then(function (html) {
      if (!refreshCheckoutPriceFromHtml(html)) throw new Error('preview');
    }).catch(function () {
      stale = document.getElementById('sb-stale');
      if (stale) stale.classList.add('show');
      if (window.sbToast) window.sbToast(checkout.dataset.previewFail || 'Could not refresh the price. Try Apply voucher.', 'error');
    }).finally(function () {
      checkoutPreviewInFlight = false;
    });
  }

  function scheduleCheckoutPreview() {
    if (!checkout) return;
    clearTimeout(previewTimer);
    previewTimer = setTimeout(runCheckoutPreview, 350);
  }

  if (checkout) {
    checkout.querySelectorAll('[data-checkout-line]').forEach(updateCheckoutLineTotal);
    applyCheckoutDraft();
    if (checkout.querySelector('[data-checkout-line]')) saveCheckoutDraft();
    var alertBox = document.getElementById('sb-checkout-alerts');
    lastCheckoutAlertHtml = alertBox ? (alertBox.innerHTML || '').trim() : '';
    syncCheckoutNotices(false);

    checkout.addEventListener('input', function (e) {
      var t = e.target;
      if (!t || !t.name) return;
      if (t.name.indexOf('.Quantity') !== -1) {
        updateCheckoutLineTotal(t.closest('[data-checkout-line]'));
        scheduleCheckoutPreview();
        return;
      }
      if (t.name !== 'PaymentMethod') {
        stale && stale.classList.add('show');
        saveCheckoutDraft();
      }
    });
    checkout.addEventListener('change', function (e) {
      var t = e.target;
      if (!t || !t.name) return;
      if (t.name.indexOf('.Quantity') !== -1) {
        updateCheckoutLineTotal(t.closest('[data-checkout-line]'));
        scheduleCheckoutPreview();
        return;
      }
      if (t.name === 'PaymentMethod') {
        saveCheckoutDraft();
        return;
      }
      stale && stale.classList.add('show');
      saveCheckoutDraft();
    });
    checkout.addEventListener('submit', saveCheckoutDraft);
    checkout.addEventListener('click', function (e) {
      var btn = e.target.closest('button[formaction*="Preview"], button[formaction*="preview"]');
      if (!btn || !checkout.contains(btn)) return;
      e.preventDefault();
      clearTimeout(previewTimer);
      runCheckoutPreview();
    });
  }

  // Distance is server-sealed (hidden DistanceTicket). Changing district must POST Preview.
  var districtSelect = document.getElementById('District');
  if (checkout && districtSelect) {
    districtSelect.addEventListener('change', function () {
      saveCheckoutDraft();
      scheduleCheckoutPreview();
    });
  }

  // ---------- Show a field group only for one value of a select ----------
  document.querySelectorAll('[data-show-when]').forEach(function (group) {
    var parts = group.dataset.showWhen.split('=');
    var select = document.querySelector(parts[0]);
    if (!select) return;
    function apply() {
      var on = select.value === parts[1];
      group.hidden = !on;
      // Hidden fields still post (as empty strings), exactly like before; just clear stale input.
      if (!on) group.querySelectorAll('input').forEach(function (f) { f.value = ''; });
    }
    select.addEventListener('change', apply);
    apply();
  });

  // Bottom tab bar: slide the indicator from the previous tab (remembered for this tab session only).
  (function () {
    var bar = document.querySelector('.sb-tabbar');
    if (!bar) return;
    try {
      var cur = parseInt(getComputedStyle(bar).getPropertyValue('--i'), 10);
      var prev = sessionStorage.getItem('sb.tab');
      if (prev !== null && !isNaN(parseInt(prev, 10))) bar.style.setProperty('--prev', parseInt(prev, 10));
      if (!isNaN(cur)) sessionStorage.setItem('sb.tab', String(cur));
    } catch (e) { /* storage unavailable: indicator simply appears in place */ }
  })();

  // ---------- Layout helpers (app-style pages) ----------
  // Sticky elements sit under the header, so publish its real height as a CSS variable.
  (function () {
    var header = document.querySelector('.sb-header');
    if (!header) return;
    function setH() { document.documentElement.style.setProperty('--sb-header-h', header.offsetHeight + 'px'); }
    setH();
    window.addEventListener('resize', setH);
  })();

  // The district chosen at checkout is remembered in this browser only, so Home can show it.
  // Nothing is shown until a real choice exists.
  (function () {
    var KEY = 'sb.district';
    var select = document.querySelector('[data-remember-district]');
    if (select) {
      var save = function () {
        try {
          var opt = select.options[select.selectedIndex];
          if (opt) localStorage.setItem(KEY, opt.textContent.trim());
        } catch (e) { /* storage unavailable: ignore */ }
      };
      select.addEventListener('change', save);
      var form = select.closest('form');
      if (form) form.addEventListener('submit', save);
    }
    var chip = document.querySelector('[data-deliver-to]');
    if (chip) {
      var textEl = chip.querySelector('[data-deliver-to-text]');
      var account = (chip.dataset.accountDistrict || '').trim();
      try {
        var saved = localStorage.getItem(KEY);
        var label = (saved && saved.length ? saved : account);
        if (label && textEl) {
          textEl.textContent = label;
          chip.hidden = false;
        }
      } catch (e) {
        if (account && textEl) {
          textEl.textContent = account;
          chip.hidden = false;
        }
      }
    }
  })();

  // Menu header: show the kitchen load from the same JSON endpoint the hub list uses.
  (function () {
    var box = document.querySelector('[data-menu-load]');
    if (!box || !window.fetch) return;
    var id = parseInt(box.dataset.menuLoad, 10);
    var timer = null;
    function paint(list) {
      var h = list.filter(function (x) { return x.id === id; })[0];
      if (!h) return;
      var meter = box.querySelector('[data-meter]');
      if (meter) {
        meter.style.setProperty('--s', Math.max(0, Math.min(1, h.load)));
        meter.classList.toggle('is-busy', !!h.isBusy);
        meter.classList.toggle('is-quiet', !h.isBusy && !!h.isQuiet);
      }
      var cnt = box.querySelector('[data-hub-count]');
      if (cnt) cnt.textContent = h.busy + ' / ' + h.capacity;
      box.classList.toggle('is-busy', !!h.isBusy);
      box.hidden = false;
    }
    function poll() {
      if (document.hidden) return;
      fetch(box.dataset.loadsUrl, { credentials: 'same-origin', cache: 'no-store', headers: { 'Accept': 'application/json' } })
        .then(function (r) {
          var type = r.headers.get('content-type') || '';
          if (r.redirected || !r.ok || type.indexOf('json') === -1) { clearInterval(timer); return null; }
          return r.json();
        })
        .then(function (list) { if (list) paint(list); })
        .catch(function () { /* try again on the next tick */ });
    }
    poll();
    timer = setInterval(poll, 10000);
  })();

  // My orders: the whole card opens the order (the "View" link stays for keyboard and no-JS use).
  document.addEventListener('click', function (e) {
    var row = e.target.closest('tr[data-href]');
    if (!row || e.target.closest('a, button, input, select, label')) return;
    window.location.href = row.dataset.href;
  });

  // ---------- Client-side search and paging for tables that already hold all rows ----------
  document.querySelectorAll('table[data-paginate]').forEach(function (table) {
    var size = parseInt(table.dataset.paginate, 10) || 10;
    var rows = Array.prototype.slice.call(table.tBodies[0].rows).filter(function (r) { return !r.hasAttribute('data-empty'); });
    var filterInput = table.dataset.filter ? document.querySelector(table.dataset.filter) : null;
    var page = 0;
    var wrap = table.closest('.sb-table-wrap') || table.parentElement;
    var pager = document.createElement('div');
    pager.className = 'sb-pager';
    var info = document.createElement('span');
    var nav = document.createElement('span');
    var prev = document.createElement('button');
    var next = document.createElement('button');
    [prev, next].forEach(function (b) { b.type = 'button'; b.className = 'btn btn-outline-secondary btn-sm'; });
    prev.textContent = '\u2039'; next.textContent = '\u203a';
    prev.setAttribute('aria-label', table.dataset.prevLabel || 'Previous');
    next.setAttribute('aria-label', table.dataset.nextLabel || 'Next');
    nav.className = 'd-flex gap-1';
    nav.appendChild(prev); nav.appendChild(next);
    pager.appendChild(info); pager.appendChild(nav);
    wrap.appendChild(pager);

    function render() {
      var q = filterInput ? filterInput.value.trim().toLowerCase() : '';
      var visible = rows.filter(function (r) { return !q || r.textContent.toLowerCase().indexOf(q) !== -1; });
      var pages = Math.max(1, Math.ceil(visible.length / size));
      page = Math.min(page, pages - 1);
      rows.forEach(function (r) { r.hidden = true; });
      visible.slice(page * size, page * size + size).forEach(function (r) { r.hidden = false; });
      var from = visible.length ? page * size + 1 : 0;
      var to = Math.min(visible.length, page * size + size);
      info.textContent = from + '\u2013' + to + ' / ' + visible.length;
      prev.disabled = page === 0;
      next.disabled = page >= pages - 1;
      pager.hidden = rows.length <= size && !q;
    }
    prev.addEventListener('click', function () { page--; render(); });
    next.addEventListener('click', function () { page++; render(); });
    if (filterInput) filterInput.addEventListener('input', function () { page = 0; render(); });
    render();
  });
})();

// =====================================================================
// MOTION LAYER (Part A). Enhancement only: if anything here is missing the pages still work.
// Pure JS, no libraries. Respects prefers-reduced-motion and pauses when the tab is hidden.
// =====================================================================
(function () {
  'use strict';
  var root = document.documentElement;
  var reduced = !!(window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches);
  var lang = root.lang || 'en';
  var nf = new Intl.NumberFormat(lang);
  var raf = window.requestAnimationFrame ? window.requestAnimationFrame.bind(window) : function (f) { return setTimeout(f, 16); };

  function each(list, fn) { Array.prototype.forEach.call(list, fn); }
  function ease(t) { return 1 - Math.pow(1 - t, 3); }
  function safe(fn) { try { fn(); } catch (e) { /* motion must never break a page */ } }

  // ----- tween a number into an element's text (used for counters, totals, summary bar) -----
  window.sbCountTo = function (el, to, format) {
    if (!el) return;
    format = format || function (v) { return String(Math.round(v)); };
    if (reduced) { el.textContent = format(to); el.dataset.val = to; return; }
    var from = parseFloat(el.dataset.val);
    if (isNaN(from)) from = parseFloat((el.textContent || '').replace(/[^\d.-]/g, '')) || 0;
    el.dataset.val = to;
    var id = el.__twId = (el.__twId || 0) + 1;
    var t0 = performance.now(), ms = 380;
    (function step(now) {
      if (el.__twId !== id) return; // a newer tween took over
      var p = Math.min(1, (now - t0) / ms);
      el.textContent = format(from + (to - from) * ease(p));
      if (p < 1) raf(step);
    })(t0);
  };

  // ----- [data-count]: count up when scrolled into view (checkout rows, distance, ...) -----
  function countFormat(el) {
    var dec = parseInt(el.dataset.decimals, 10) || 0;
    var pre = el.dataset.prefix || '', suf = el.dataset.suffix || '';
    return function (v) { return pre + (dec ? v.toFixed(dec) : nf.format(Math.round(v))) + suf; };
  }
  var countIdx = 0;
  function initCount(el) {
    if (el.__counted) return; el.__counted = true;
    var to = parseFloat(el.dataset.count);
    if (isNaN(to)) return;
    var key = 'sb.count:' + location.pathname + ':' + (countIdx++), from = 0;
    safe(function () { var p = parseFloat(sessionStorage.getItem(key)); if (!isNaN(p)) from = p; });
    safe(function () { sessionStorage.setItem(key, String(to)); });
    if (reduced || (from === to && from !== 0)) return;
    var fmt = countFormat(el);
    el.textContent = fmt(from);
    el.dataset.val = from;
    var run = function () { window.sbCountTo(el, to, fmt); };
    if (!('IntersectionObserver' in window)) { run(); return; }
    var io = new IntersectionObserver(function (es) {
      if (es.some(function (e) { return e.isIntersecting; })) { io.disconnect(); setTimeout(run, 150); }
    }, { threshold: .3 });
    io.observe(el);
  }

  // ----- first number inside a text (home rule cards, dashboard stats): "10 km" counts 0 -> 10 -----
  function countInText(el) {
    if (reduced || el.__textCounted) return; el.__textCounted = true;
    var text = el.textContent, m = /(\d{1,3}(?:[.,\u00a0 ]\d{3})+|\d+)/.exec(text);
    if (!m) return;
    var sepMatch = /[.,\u00a0 ]/.exec(m[1]), sep = sepMatch ? sepMatch[0] : '';
    var n = parseInt(m[1].replace(/[.,\u00a0 ]/g, ''), 10);
    if (isNaN(n) || n === 0) return;
    var before = text.slice(0, m.index), after = text.slice(m.index + m[1].length);
    function fmt(v) { var s = String(Math.round(v)); return sep ? s.replace(/\B(?=(\d{3})+(?!\d))/g, sep) : s; }
    var t0 = performance.now(), ms = 900;
    el.textContent = before + fmt(0) + after;
    function go() {
      t0 = performance.now();
      (function step(now) {
        var p = Math.min(1, (now - t0) / ms);
        el.textContent = before + fmt(n * ease(p)) + after;
        if (p < 1) raf(step);
      })(t0);
    }
    if (!('IntersectionObserver' in window)) { el.textContent = text; return; }
    var io = new IntersectionObserver(function (es) {
      if (es.some(function (e) { return e.isIntersecting; })) { io.disconnect(); go(); }
    }, { threshold: .4 });
    io.observe(el);
  }

  // ----- scroll reveal with stagger -----
  var REVEAL_SEL = '.sb-page-head, .card, .sb-stat, .sb-rule:not(.sb-rise), .sb-brandblock:not(.sb-rise), .sb-item, ' +
    '.sb-empty, .sb-hubrow, .alert:not([hidden]), .table > tbody > tr:not([data-empty]), .sb-steps, .sb-status-art';
  var revealIO = null;
  function armReveal() {
    if (reduced || !('IntersectionObserver' in window)) return;
    revealIO = new IntersectionObserver(function (entries) {
      var order = 0;
      entries.forEach(function (en) {
        if (!en.isIntersecting) return;
        var el = en.target; revealIO.unobserve(el);
        el.style.setProperty('--rv', Math.min(order++, 10));
        raf(function () { el.classList.add('is-in'); });
        var done = function () { el.removeAttribute('data-reveal'); el.classList.remove('is-in'); el.style.removeProperty('--rv'); };
        el.addEventListener('transitionend', function te(e) { if (e.propertyName === 'opacity') { el.removeEventListener('transitionend', te); done(); } });
        setTimeout(done, 1600); // safety net if transitionend never fires
      });
    }, { threshold: .08, rootMargin: '0px 0px -4% 0px' });
    each(document.querySelectorAll(REVEAL_SEL), function (el) {
      if (el.closest('.modal, .sb-toast, .dropdown-menu, .sb-summarybar, [data-no-reveal]')) return;
      var rowLike = el.matches('tr, .sb-item, .sb-hubrow');
      if (!rowLike && el.parentElement && el.parentElement.closest('[data-reveal]')) return; // no nested reveals
      if (el.hidden) return;
      el.setAttribute('data-reveal', '');
      revealIO.observe(el);
    });
  }

  // ----- meters: run from 0 to the real value -----
  function armMeter(m) {
    if (m.classList.contains('is-armed')) return;
    if (!m.style.getPropertyValue('--s')) {
      var w = parseFloat(m.getAttribute('data-w') || getComputedStyle(m).getPropertyValue('--w')) || 0;
      m.style.setProperty('--s', Math.max(0, Math.min(1, w / 100)));
    }
    raf(function () { raf(function () { m.classList.add('is-armed'); }); });
  }

  // ----- FLIP: filter/sort re-arrangement without jumping -----
  window.sbFlip = function (change) {
    var rows = document.querySelectorAll('[data-item-row]');
    if (reduced || !rows.length || !rows[0].animate) { change(); return; }
    var first = new Map();
    each(rows, function (r) { if (!r.hidden) first.set(r, r.getBoundingClientRect()); });
    change();
    each(rows, function (r) {
      if (r.hidden) return;
      var a = first.get(r), b = r.getBoundingClientRect();
      if (!a) { r.animate([{ opacity: 0, transform: 'scale(.96)' }, { opacity: 1, transform: 'none' }], { duration: 260, easing: 'ease-out' }); return; }
      var dx = a.left - b.left, dy = a.top - b.top;
      if (dx || dy) r.animate([{ transform: 'translate(' + dx + 'px,' + dy + 'px)' }, { transform: 'none' }], { duration: 340, easing: 'cubic-bezier(.22,.8,.3,1)' });
    });
  };

  // ----- hub chooser: live load (polled every 10 s) -----
  function initHubs() {
    var box = document.getElementById('sb-hubs');
    if (!box || !box.dataset.loadsUrl || !window.fetch) return;
    var timer = null, stopped = false;
    function paint(h) {
      var card = box.querySelector('[data-hub-id="' + h.id + '"]');
      if (!card) return;
      var pct = Math.round(h.load * 100);
      var meter = card.querySelector('[data-meter]');
      if (meter) {
        meter.style.setProperty('--s', Math.max(0, Math.min(1, h.load)));
        meter.setAttribute('aria-valuenow', pct);
        meter.classList.toggle('is-busy', !!h.isBusy);
        meter.classList.toggle('is-quiet', !h.isBusy && !!h.isQuiet);
      }
      card.classList.toggle('is-busy', !!h.isBusy);
      var busyPill = card.querySelector('[data-hub-pill="busy"]'), quietPill = card.querySelector('[data-hub-pill="quiet"]');
      if (busyPill) busyPill.hidden = !h.isBusy;
      if (quietPill) quietPill.hidden = !(h.isQuiet && !h.isBusy);
      var open = card.querySelector('[data-hub-open]'), note = card.querySelector('[data-hub-busy-note]');
      if (open) open.hidden = !!h.isBusy;
      var closedBtn = card.querySelector('[data-hub-closed]');
      if (closedBtn) closedBtn.hidden = !h.isBusy;
      if (note) note.hidden = !h.isBusy;
      var pctEl = card.querySelector('[data-hub-pct]'), cntEl = card.querySelector('[data-hub-count]');
      var newPct = pct + '%', newCnt = h.busy + ' / ' + h.capacity;
      if (pctEl && pctEl.textContent.replace(/\s/g, '') !== newPct) { pctEl.textContent = newPct; if (!reduced) { pctEl.classList.remove('bump'); void pctEl.offsetWidth; pctEl.classList.add('bump'); } }
      if (cntEl && cntEl.textContent !== newCnt) { cntEl.textContent = newCnt; if (!reduced) { cntEl.classList.remove('bump'); void cntEl.offsetWidth; cntEl.classList.add('bump'); } }
    }
    function poll() {
      if (stopped || document.hidden) return;
      fetch(box.dataset.loadsUrl, { credentials: 'same-origin', cache: 'no-store', headers: { 'Accept': 'application/json' } })
        .then(function (r) {
          var type = r.headers.get('content-type') || '';
          if (r.redirected || r.status === 401 || r.status === 403 || type.indexOf('json') === -1) { stopped = true; clearInterval(timer); return null; }
          return r.ok ? r.json() : null;
        })
        .then(function (list) { if (list) list.forEach(paint); })
        .catch(function () { /* offline or transient: try again on the next tick */ });
    }
    timer = setInterval(poll, parseInt(box.dataset.pollMs, 10) || 10000);
    document.addEventListener('visibilitychange', function () { if (!document.hidden) poll(); });
  }

  // ----- confetti (plain canvas, ~2 s) -----
  function confetti(canvas) {
    if (reduced || !canvas.getContext) { canvas.remove(); return; }
    var ctx = canvas.getContext('2d'), dpr = Math.min(window.devicePixelRatio || 1, 2);
    var W = canvas.width = window.innerWidth * dpr, H = canvas.height = window.innerHeight * dpr;
    var colors = ['#D43B10', '#F6C65B', '#7BB661', '#1F8A4D', '#F29A3C'];
    var parts = [];
    for (var i = 0; i < 90; i++) {
      parts.push({ x: W / 2 + (Math.random() - .5) * W * .2, y: H * .18, vx: (Math.random() - .5) * 12 * dpr, vy: (Math.random() * -9 - 2) * dpr,
        s: (Math.random() * 6 + 4) * dpr, r: Math.random() * 6.28, vr: (Math.random() - .5) * .4, c: colors[i % colors.length] });
    }
    var t0 = performance.now();
    (function frame(now) {
      var t = now - t0;
      if (t > 2400 || document.hidden && t > 600) { canvas.remove(); return; }
      ctx.clearRect(0, 0, W, H);
      ctx.globalAlpha = Math.max(0, 1 - t / 2400);
      parts.forEach(function (p) {
        p.vy += .32 * dpr; p.x += p.vx; p.y += p.vy; p.r += p.vr; p.vx *= .99;
        ctx.save(); ctx.translate(p.x, p.y); ctx.rotate(p.r); ctx.fillStyle = p.c; ctx.fillRect(-p.s / 2, -p.s / 4, p.s, p.s / 2); ctx.restore();
      });
      raf(frame);
    })(t0);
  }

  // ----- skeletons for the dashboard until its data arrives -----
  function initSkeleton() {
    var stats = document.querySelectorAll('.sb-stat strong[id]');
    if (!stats.length) return;
    var charts = document.querySelectorAll('.sb-chart');
    function loaded(el) { return (el.textContent || '').trim() !== '\u2013' && (el.textContent || '').trim() !== ''; }
    function clear() {
      each(stats, function (s) { s.classList.remove('sb-skeleton'); });
      each(charts, function (c) { c.classList.remove('sb-skeleton'); });
    }
    each(stats, function (s) { if (!loaded(s)) s.classList.add('sb-skeleton'); });
    each(charts, function (c) { c.classList.add('sb-skeleton'); });
    each(stats, function (s) {
      new MutationObserver(function (_, obs) {
        if (loaded(s)) { obs.disconnect(); s.classList.remove('sb-skeleton'); countInText(s); if (Array.prototype.every.call(stats, loaded)) each(charts, function (c) { c.classList.remove('sb-skeleton'); }); }
      }).observe(s, { childList: true, characterData: true, subtree: true });
    });
    setTimeout(clear, 9000); // never leave a skeleton forever (offline / error)
  }

  // ----- header, progress bar, page transitions, ripple -----
  var progress = document.getElementById('sb-progress');
  function progStart() { if (!progress) return; progress.classList.remove('is-done'); void progress.offsetWidth; progress.classList.add('is-active'); }
  function progDone() { if (!progress) return; progress.classList.remove('is-active'); progress.classList.add('is-done'); }

  function headerScrollOffset() {
    var hdr = document.querySelector('.sb-header');
    var off = hdr ? hdr.getBoundingClientRect().height : 56;
    var tab = document.querySelector('.sb-tabbar');
    if (tab && window.matchMedia && window.matchMedia('(max-width: 575.98px)').matches) {
      off += tab.getBoundingClientRect().height;
    }
    return off + 12;
  }

  function scrollToFragmentTarget(align) {
    var hash = location.hash;
    if (!hash || hash.length < 2) return;
    var id = decodeURIComponent(hash.slice(1));
    var el = document.getElementById(id);
    if (!el) return;
    el.removeAttribute('data-reveal');
    el.classList.remove('is-in');
    el.style.opacity = '1';
    el.style.transform = 'none';
    var top = el.getBoundingClientRect().top + window.pageYOffset - headerScrollOffset();
    window.scrollTo({ top: Math.max(0, top), behavior: align || (reduced ? 'auto' : 'instant') });
  }

  function initFragmentScroll() {
    if (!location.hash) return;
    try { history.scrollRestoration = 'manual'; } catch (e) { /* ignore */ }
    requestAnimationFrame(function () {
      requestAnimationFrame(function () { scrollToFragmentTarget('auto'); });
    });
    window.addEventListener('hashchange', function () {
      scrollToFragmentTarget(reduced ? 'auto' : 'smooth');
    });
  }

  function initFilePick() {
    document.querySelectorAll('.sb-file-pick-input').forEach(function (input) {
      var wrap = input.closest('.sb-file-pick');
      if (!wrap) return;
      var nameEl = wrap.querySelector('.sb-file-pick-name');
      if (!nameEl) return;
      var empty = nameEl.getAttribute('data-empty') || '';
      function sync() {
        var f = input.files && input.files[0];
        nameEl.textContent = f ? f.name : empty;
      }
      input.addEventListener('change', sync);
      sync();
    });
  }

  function boot() {
    initFragmentScroll();
    initFilePick();

    var header = document.querySelector('.sb-header');
    if (header) {
      var onScroll = function () { header.classList.toggle('is-scrolled', window.scrollY > 8); };
      window.addEventListener('scroll', onScroll, { passive: true }); onScroll();
    }

    // Pause the ambient animations when the tab is hidden (saves battery).
    document.addEventListener('visibilitychange', function () { root.classList.toggle('sb-paused', document.hidden); });

    if (!reduced) {
      progStart();
      if (document.readyState === 'complete') progDone(); else window.addEventListener('load', progDone);

      document.addEventListener('submit', function (e) {
        if (e.defaultPrevented) return;
        progStart();
      });

      document.addEventListener('click', function (e) {
        if (e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return;
        var a = e.target.closest && e.target.closest('a[href]');
        if (!a || a.target && a.target !== '_self' || a.hasAttribute('download') || a.hasAttribute('data-bs-toggle') || a.hasAttribute('data-no-transition')) return;
        var href = a.getAttribute('href') || '';
        if (!href || href.charAt(0) === '#' || /^(mailto:|tel:|javascript:)/i.test(href)) return;
        var url; try { url = new URL(a.href, location.href); } catch (err) { return; }
        if (url.origin !== location.origin || (url.pathname === location.pathname && url.search === location.search && url.hash)) return;
        e.preventDefault();
        root.classList.add('sb-leaving');
        progStart();
        setTimeout(function () { location.assign(url.href); }, 150);
      });

      document.addEventListener('pointerdown', function (e) {
        var b = e.target.closest && e.target.closest('.btn, .sb-chip');
        if (!b || b.disabled || b.classList.contains('disabled') || b.classList.contains('is-busy')) return;
        var r = b.getBoundingClientRect(), size = Math.max(r.width, r.height) * 2;
        var dot = document.createElement('span');
        dot.className = 'sb-ripple';
        dot.style.width = dot.style.height = size + 'px';
        dot.style.left = (e.clientX - r.left - size / 2) + 'px';
        dot.style.top = (e.clientY - r.top - size / 2) + 'px';
        b.appendChild(dot);
        dot.addEventListener('animationend', function () { dot.remove(); });
      }, { passive: true });
    }

    // Restore the page after the back button (bfcache) so it is never stuck half-faded.
    window.addEventListener('pageshow', function (e) {
      if (e.persisted) { root.classList.remove('sb-leaving'); progDone(); }
    });

    safe(armReveal);
    each(document.querySelectorAll('.sb-meter'), armMeter);
    each(document.querySelectorAll('[data-count]'), initCount);
    each(document.querySelectorAll('.sb-rule p'), countInText);
    safe(initHubs);
    safe(initSkeleton);

    var cel = document.querySelector('[data-celebrate]');
    if (cel) { var cv = cel.querySelector('[data-confetti]'); if (cv) setTimeout(function () { confetti(cv); }, 350); }

    // Meters / counters added later by other scripts (dashboard hub rows, etc.).
    if (window.MutationObserver) {
      new MutationObserver(function (list) {
        list.forEach(function (m) {
          each(m.addedNodes, function (n) {
            if (n.nodeType !== 1) return;
            if (n.matches && n.matches('.sb-meter')) armMeter(n);
            if (n.querySelectorAll) each(n.querySelectorAll('.sb-meter'), armMeter);
          });
        });
      }).observe(document.body, { childList: true, subtree: true });
    }
    window.__sbMotionReady = true;
    safe(initPwa);
  }

  // ---------- PWA: service worker + install prompt (phones / tablets) ----------
  function initPwa() {
    var standalone = window.matchMedia && (
      window.matchMedia('(display-mode: standalone)').matches ||
      window.matchMedia('(display-mode: minimal-ui)').matches
    );
    if (standalone) {
      document.documentElement.classList.add('sb-standalone');
      var inApp = document.getElementById('sb-in-app');
      if (inApp) {
        inApp.hidden = false;
        inApp.classList.remove('d-none');
      }
    }

    var body = document.body;
    var installCard = document.getElementById('sb-pwa-install-card');
    var installStatus = document.getElementById('sb-pwa-install-status');
    var installBtn = document.getElementById('sb-pwa-install-btn');
    var deferredPrompt = null;
    var apkUrl = body && body.dataset.pwaApkUrl ? body.dataset.pwaApkUrl.trim() : '';

    function isAndroid() {
      return /android/i.test(navigator.userAgent || '');
    }

    function isApkInstallMode() {
      return !!apkUrl && isAndroid();
    }

    function isApkDownloadControl() {
      return installBtn && installBtn.dataset && installBtn.dataset.sbApkDownload === '1';
    }

    function isMobileInstallUi() {
      if (isAndroid() || /iphone|ipad|ipod/i.test(navigator.userAgent || '')) return true;
      return window.matchMedia && window.matchMedia('(max-width: 767.98px)').matches;
    }

    function isPhoneLayout() {
      return isMobileInstallUi();
    }

    function isHttpsInstallContext() {
      var host = location.hostname || '';
      if (/^localhost$|^127\.0\.0\.1$/i.test(host)) return false;
      if (/trycloudflare\.com$/i.test(host) || /\.cfargotunnel\.com$/i.test(host)) return true;
      return window.isSecureContext && location.protocol === 'https:';
    }

    function setInstallBtn(ready) {
      if (!installBtn || !body) return;
      if (ready) {
        installBtn.disabled = false;
        installBtn.textContent = body.dataset.pwaInstallReady || 'Install app';
        if (installStatus) {
          installStatus.textContent = body.dataset.pwaHttpsHint || '';
          installStatus.classList.remove('d-none');
        }
      } else {
        installBtn.disabled = true;
        installBtn.textContent = body.dataset.pwaInstallWait || 'Preparing…';
      }
    }

    function showInstallCard() {
      if (!installCard || standalone) return;
      if (!isMobileInstallUi() && !installCard.dataset.sbApkCard) return;
      if (isApkDownloadControl() && !isAndroid()) return;
      installCard.hidden = false;
      installCard.classList.remove('d-none');
    }

    if (isApkDownloadControl() && isHttpsInstallContext() && isAndroid() && !standalone) {
      showInstallCard();
    }

    var reg = ('serviceWorker' in navigator)
      ? navigator.serviceWorker.register('/sb-sw.js').catch(function () { return null; })
      : Promise.resolve(null);
    reg.then(function () { return ('serviceWorker' in navigator) ? navigator.serviceWorker.ready : Promise.resolve(); })
      .then(function () {
        if (!isHttpsInstallContext() || !isPhoneLayout() || standalone) return;
        showInstallCard();
        if (isApkInstallMode()) setInstallBtn(true);
        else setInstallBtn(false);
      });

    window.addEventListener('beforeinstallprompt', function (e) {
      if (isApkInstallMode()) return;
      e.preventDefault();
      deferredPrompt = e;
      showInstallCard();
      setInstallBtn(true);
    });

    function showFindAppHelp() {
      try { localStorage.setItem('sb-pwa-installed', '1'); } catch (e) { }
      var isIos = /iphone|ipad|ipod/i.test(navigator.userAgent || '');
      var modalEl = document.getElementById('sb-pwa-find');
      var textEl = document.getElementById('sb-pwa-find-text');
      if (!modalEl || !textEl || !body) return;
      if (isIos) {
        textEl.textContent = body.dataset.pwaFindIos || '';
      } else if (body.dataset.pwaFindAndroidApk && apkUrl) {
        textEl.textContent = body.dataset.pwaFindAndroidApk;
      } else {
        textEl.textContent = body.dataset.pwaFindAndroid || '';
      }
      if (window.bootstrap) {
        window.bootstrap.Modal.getOrCreateInstance(modalEl).show();
      } else if (body.dataset.pwaInstalled) {
        toast(body.dataset.pwaInstalled, 'success', 8000);
      }
    }

    if (installBtn && !isApkDownloadControl()) {
      installBtn.addEventListener('click', function () {
        if (isApkInstallMode()) {
          window.setTimeout(showFindAppHelp, 400);
          return;
        }
        if (!deferredPrompt) {
          if (isHttpsInstallContext() && body && body.dataset.pwaInstallMenu) {
            toast(body.dataset.pwaInstallMenu, 'success', 8000);
          }
          return;
        }
        deferredPrompt.prompt();
        deferredPrompt.userChoice.then(function (choice) {
          if (choice.outcome === 'accepted') showFindAppHelp();
          deferredPrompt = null;
          if (installCard) { installCard.hidden = true; installCard.classList.add('d-none'); }
        });
      });
    }

    if (isApkDownloadControl() && installBtn) {
      installBtn.addEventListener('click', function () {
        window.setTimeout(showFindAppHelp, 600);
      });
    }

    window.addEventListener('appinstalled', function () {
      deferredPrompt = null;
      if (installCard) { installCard.hidden = true; installCard.classList.add('d-none'); }
      showFindAppHelp();
    });

    window.setTimeout(function () {
      if (deferredPrompt || standalone || isApkInstallMode()) return;
      if (isHttpsInstallContext() && isPhoneLayout() && installBtn && installBtn.disabled) {
        setInstallBtn(false);
        installBtn.disabled = false;
        installBtn.textContent = body && body.dataset.pwaInstallMenu ? body.dataset.pwaInstallMenu : 'Chrome menu → Install app';
        if (body && body.dataset.pwaHttpsHint) toast(body.dataset.pwaHttpsHint, 'success', 7000);
      }
    }, 12000);
  }

  function initThemeToggle() {
    var key = 'sb-theme';
    var html = document.documentElement;
    var saved = localStorage.getItem(key);
    if (saved === 'dark' || saved === 'light') html.setAttribute('data-sb-theme', saved);
    var btns = document.querySelectorAll('.sb-theme-toggle');
    if (!btns.length) return;
    function sync() {
      var dark = html.getAttribute('data-sb-theme') === 'dark';
      btns.forEach(function (btn) {
        btn.setAttribute('aria-pressed', dark ? 'true' : 'false');
        var sun = btn.querySelector('.sb-theme-sun');
        var moon = btn.querySelector('.sb-theme-moon');
        if (sun) sun.hidden = !!dark;
        if (moon) moon.hidden = !dark;
      });
    }
    sync();
    btns.forEach(function (btn) {
      btn.addEventListener('click', function () {
        var next = html.getAttribute('data-sb-theme') === 'dark' ? 'light' : 'dark';
        html.setAttribute('data-sb-theme', next);
        localStorage.setItem(key, next);
        sync();
      });
    });
  }

  window.__sbMotionReady = true; // mark early so the head failsafe does not fire while we start
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', function () { safe(boot); safe(initThemeToggle); });
  else { safe(boot); safe(initThemeToggle); }
})();
