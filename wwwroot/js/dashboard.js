/* Riwaq Café – employee dashboard: AJAX polling for new orders and status changes. */
(function () {
    'use strict';

    const root = document.getElementById('dashboard');
    if (!root) { return; }

    const cfg = window.RIWAQ || { texts: {} };
    const HEADERS = { 'X-Requested-With': 'XMLHttpRequest' };
    const POLL_MS = 5000;

    let latestId = parseInt(root.dataset.latestId, 10) || 0;
    let signature = root.dataset.signature || '';
    let soundOn = false;
    let audioCtx = null;
    const originalTitle = document.title;

    // ---------- sound (browsers only allow audio after a click, hence the toggle button) ----------
    const soundBtn = document.getElementById('sound-toggle');
    try { soundOn = localStorage.getItem('riwaq-sound') === '1'; } catch (e) { soundOn = false; }

    function renderSoundButton() {
        if (!soundBtn) { return; }
        soundBtn.querySelector('i').className = 'bi ' + (soundOn ? 'bi-volume-up' : 'bi-volume-mute');
        soundBtn.querySelector('span').textContent = soundOn ? cfg.texts.soundOn : cfg.texts.soundOff;
        soundBtn.classList.toggle('active', soundOn);
    }

    function beep() {
        if (!soundOn) { return; }
        try {
            audioCtx = audioCtx || new (window.AudioContext || window.webkitAudioContext)();
            [0, 0.18, 0.36].forEach((offset, i) => {
                const osc = audioCtx.createOscillator();
                const gain = audioCtx.createGain();
                osc.type = 'sine';
                osc.frequency.value = [880, 1175, 1568][i];
                gain.gain.setValueAtTime(0.0001, audioCtx.currentTime + offset);
                gain.gain.exponentialRampToValueAtTime(0.25, audioCtx.currentTime + offset + 0.02);
                gain.gain.exponentialRampToValueAtTime(0.0001, audioCtx.currentTime + offset + 0.16);
                osc.connect(gain).connect(audioCtx.destination);
                osc.start(audioCtx.currentTime + offset);
                osc.stop(audioCtx.currentTime + offset + 0.17);
            });
        } catch (e) { /* audio not available */ }
    }

    if (soundBtn) {
        renderSoundButton();
        soundBtn.addEventListener('click', () => {
            soundOn = !soundOn;
            try { localStorage.setItem('riwaq-sound', soundOn ? '1' : '0'); } catch (e) { /* ignore */ }
            renderSoundButton();
            beep();
        });
    }

    // ---------- refresh helpers ----------
    async function refreshTable() {
        const res = await fetch(root.dataset.tableUrl, { headers: HEADERS, cache: 'no-store' });
        if (res.ok) {
            document.getElementById('orders-table').innerHTML = await res.text();
        }
    }

    function updateStats(data) {
        root.querySelectorAll('[data-stat]').forEach(el => {
            const key = el.dataset.stat;
            if (data[key] !== undefined) { el.textContent = data[key]; }
        });
        const newCard = document.getElementById('stat-new-card');
        if (newCard) { newCard.classList.toggle('has-new', data.new > 0); }
        document.title = data.new > 0 ? '(' + data.new + ') ' + originalTitle : originalTitle;
    }

    function announceNewOrder() {
        const alertBox = document.getElementById('new-order-alert');
        if (alertBox) {
            alertBox.classList.remove('d-none');
            clearTimeout(announceNewOrder.timer);
            announceNewOrder.timer = setTimeout(() => alertBox.classList.add('d-none'), 8000);
        }
        if (window.riwaqToast) { window.riwaqToast(cfg.texts.newOrder, 'success'); }
        beep();
    }

    async function poll() {
        try {
            const res = await fetch(root.dataset.summaryUrl, { headers: HEADERS, cache: 'no-store' });
            if (res.status === 401 || res.redirected) { window.location.reload(); return; }
            if (!res.ok) { return; }
            const data = await res.json();
            updateStats(data);
            if (data.latestOrderId > latestId) {
                latestId = data.latestOrderId;
                announceNewOrder();
            }
            if (data.signature !== signature) {
                signature = data.signature;
                await refreshTable();
            }
        } catch (e) { /* temporary network problem – next poll will retry */ }
    }

    setInterval(poll, POLL_MS);

    // ---------- status buttons (accept / preparing / ready / completed / cancel) ----------
    document.getElementById('orders-table').addEventListener('submit', async e => {
        const form = e.target.closest('.js-status-form');
        if (!form) { return; }
        e.preventDefault();
        const btn = form.querySelector('button');
        if (btn) { btn.disabled = true; }
        try {
            const res = await fetch(form.action, { method: 'POST', body: new FormData(form), headers: HEADERS });
            const data = await res.json();
            if (window.riwaqToast) { window.riwaqToast(data.message, data.success ? 'success' : 'error'); }
            await poll();
            await refreshTable();
        } catch (err) {
            form.submit();
        }
    });
})();
