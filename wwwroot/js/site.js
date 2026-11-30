/* Riwaq Café – customer-side interactions.
   Every action also works without JavaScript (plain form posts); this file only makes it smoother. */
(function () {
    'use strict';

    const cfg = window.RIWAQ || { lang: 'ar', currency: 'ر.ي', texts: {} };

    // ---------- image backups: if a photo cannot load (e.g. offline), show the next one in data-fb ----------
    document.addEventListener('error', e => {
        const img = e.target;
        if (!img || img.tagName !== 'IMG' || !img.dataset.fb) { return; }
        const rest = img.dataset.fb.split('|').filter(Boolean);
        const next = rest.shift();
        img.dataset.fb = rest.join('|');
        if (next) { img.src = next; }
    }, true);
    const AJAX_HEADERS = { 'X-Requested-With': 'XMLHttpRequest' };

    // ---------- helpers ----------
    function formatPrice(n) {
        const num = Number(n).toLocaleString('en-US', { maximumFractionDigits: 2 });
        return cfg.lang === 'ar' ? num + ' ' + cfg.currency : num + ' ' + cfg.currency;
    }

    function escapeHtml(text) {
        const div = document.createElement('div');
        div.textContent = text == null ? '' : String(text);
        return div.innerHTML;
    }

    function toast(message, type) {
        const area = document.getElementById('toast-area');
        if (!area || !window.bootstrap) { return; }
        const el = document.createElement('div');
        el.className = 'toast riwaq-toast align-items-center ' + (type === 'error' ? 'toast-error' : 'toast-success');
        el.setAttribute('role', type === 'error' ? 'alert' : 'status');
        el.innerHTML = '<div class="d-flex"><div class="toast-body"><i class="bi ' +
            (type === 'error' ? 'bi-exclamation-triangle-fill' : 'bi-check-circle-fill') + '"></i> ' +
            escapeHtml(message) + '</div><button type="button" class="btn-close me-2 m-auto" data-bs-dismiss="toast"></button></div>';
        area.appendChild(el);
        const t = new bootstrap.Toast(el, { delay: 3000 });
        el.addEventListener('hidden.bs.toast', () => el.remove());
        t.show();
    }
    window.riwaqToast = toast;

    function setCartCount(count) {
        const badge = document.getElementById('cart-count');
        if (!badge) { return; }
        badge.textContent = count;
        badge.classList.toggle('d-none', Number(count) === 0);
        badge.classList.remove('bump');
        void badge.offsetWidth; // restart animation
        badge.classList.add('bump');
    }

    // Auto-hide toasts rendered by the server (TempData)
    document.querySelectorAll('.toast.show[data-autohide]').forEach(el => {
        if (window.bootstrap) {
            el.classList.remove('show');
            new bootstrap.Toast(el, { delay: 4000 }).show();
        }
    });

    // ---------- add to cart (product cards + modal) ----------
    const modalEl = document.getElementById('addToCartModal');
    const modal = modalEl && window.bootstrap ? new bootstrap.Modal(modalEl) : null;
    let currentProduct = null;

    function modalTotal() {
        if (!currentProduct) { return; }
        const qtyInput = document.getElementById('modal-qty');
        let qty = parseInt(qtyInput.value, 10);
        if (isNaN(qty) || qty < 1) { qty = 1; }
        if (qty > 50) { qty = 50; }
        let unit = Number(currentProduct.price);
        modalEl.querySelectorAll('input[name="addonIds"]:checked').forEach(cb => { unit += Number(cb.dataset.price); });
        document.getElementById('modal-total').textContent = formatPrice(unit * qty);
    }

    function openModal(product) {
        currentProduct = product;
        document.getElementById('modal-product-id').value = product.id;
        document.getElementById('modal-product-name').textContent = product.name;
        document.getElementById('modal-product-desc').textContent = product.description || '';
        document.getElementById('modal-product-price').textContent = product.priceText;
        const img = document.getElementById('modal-product-img');
        img.dataset.fb = product.fallback || '';
        img.src = product.image; img.alt = product.name;
        document.getElementById('modal-qty').value = 1;
        const list = document.getElementById('modal-addons');
        list.innerHTML = product.addons.map(a =>
            '<label class="addon-option"><input type="checkbox" class="form-check-input" name="addonIds" value="' + a.id +
            '" data-price="' + a.price + '" /><span class="addon-name">' + escapeHtml(a.name) +
            '</span><span class="addon-price">' + escapeHtml(a.priceText) + '</span></label>').join('');
        modalTotal();
        modal.show();
    }

    if (modalEl) {
        modalEl.addEventListener('change', modalTotal);
        modalEl.addEventListener('input', modalTotal);
        modalEl.querySelectorAll('.qty-btn[data-qty]').forEach(btn => btn.addEventListener('click', () => {
            const input = document.getElementById('modal-qty');
            const v = Math.min(50, Math.max(1, (parseInt(input.value, 10) || 1) + parseInt(btn.dataset.qty, 10)));
            input.value = v;
            modalTotal();
        }));
    }

    document.addEventListener('click', e => {
        const btn = e.target.closest('.js-add-btn');
        if (!btn || btn.dataset.hasAddons !== 'true' || !modal) { return; }
        e.preventDefault();
        try { openModal(JSON.parse(btn.dataset.product)); } catch (err) { btn.closest('form').submit(); }
    });

    document.addEventListener('submit', async e => {
        const form = e.target.closest('.js-add-form');
        if (!form || !window.fetch) { return; }
        e.preventDefault();
        const submitBtn = form.querySelector('[type="submit"]');
        if (submitBtn) { submitBtn.disabled = true; }
        try {
            const res = await fetch(form.action, { method: 'POST', body: new FormData(form), headers: AJAX_HEADERS });
            if (!res.ok) { throw new Error(res.status); }
            const data = await res.json();
            if (data.success) {
                setCartCount(data.count);
                toast(data.message, 'success');
                if (modal && form.closest('#addToCartModal')) { modal.hide(); }
            } else {
                toast(data.message, 'error');
            }
        } catch (err) {
            toast(cfg.texts.error || 'Error', 'error');
        } finally {
            if (submitBtn) { submitBtn.disabled = false; }
        }
    });

    // ---------- shopping cart page (quantity, remove, extras) ----------
    const cartContainer = document.getElementById('cart-container');
    if (cartContainer) {
        cartContainer.addEventListener('submit', async e => {
            const form = e.target.closest('.js-cart-form');
            if (!form || !window.fetch) { return; }
            e.preventDefault();
            cartContainer.classList.add('is-loading');
            try {
                const res = await fetch(form.action, { method: 'POST', body: new FormData(form), headers: AJAX_HEADERS });
                if (!res.ok) { throw new Error(res.status); }
                // The server recalculates every price and total and returns the updated cart.
                cartContainer.innerHTML = await res.text();
                const count = res.headers.get('X-Cart-Count');
                if (count !== null) { setCartCount(count); }
                const msg = res.headers.get('X-Cart-Message');
                if (msg) { toast(decodeURIComponent(msg), 'error'); }
            } catch (err) {
                form.submit();
            } finally {
                cartContainer.classList.remove('is-loading');
            }
        });
    }

    // ---------- menu: instant search while typing ----------
    const search = document.getElementById('menu-search');
    if (search) {
        const cols = Array.from(document.querySelectorAll('.product-col[data-search]'));
        const sections = Array.from(document.querySelectorAll('[data-section]'));
        const empty = document.getElementById('live-search-empty');
        search.addEventListener('input', () => {
            const q = search.value.trim().toLowerCase();
            let visible = 0;
            cols.forEach(c => {
                const show = !q || c.dataset.search.includes(q);
                c.classList.toggle('d-none', !show);
                if (show) { visible++; }
            });
            sections.forEach(s => s.classList.toggle('d-none', !s.querySelector('.product-col:not(.d-none)')));
            if (empty) { empty.classList.toggle('d-none', visible > 0 || cols.length === 0); }
        });
    }

    // ---------- admin: product image preview ----------
    const imageInput = document.getElementById('image-input');
    const preview = document.getElementById('image-preview');
    if (imageInput && preview) {
        imageInput.addEventListener('change', () => {
            const file = imageInput.files && imageInput.files[0];
            if (!file) { return; }
            preview.src = URL.createObjectURL(file);
            preview.classList.remove('d-none');
        });
    }
})();
