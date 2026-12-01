/*! ShieldAll - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy. */
// ShieldAll - pemilih elemen: arahkan kursor, klik bagian yang ingin disembunyikan.
(() => {
  if (window.__tanpaIklanPicker) { window.__tanpaIklanPicker.focus(); return; }
  const host = document.createElement('tanpaiklan-picker');
  host.style.cssText = 'all:initial;position:fixed;inset:0;z-index:2147483647;pointer-events:none;';
  const root = host.attachShadow({ mode: 'closed' });
  if (window.__i18n) __i18n.ready.then(() => __i18n.observe(root));      // tampilan Indonesia / Inggris
  root.innerHTML = `<style>
    .box { position: fixed; background: rgba(16,185,129,.25); outline: 2px solid #10b981; pointer-events: none; transition: all .05s; }
    .bar { position: fixed; left: 50%; bottom: 18px; transform: translateX(-50%); pointer-events: auto; display: flex; gap: 8px; align-items: center;
      background: #0f1a17; color: #e6f4ef; border: 1px solid #1f3a32; border-radius: 12px; padding: 10px 12px; max-width: min(720px, 94vw);
      font: 500 13px/1.3 system-ui, -apple-system, "Segoe UI", sans-serif; box-shadow: 0 10px 30px rgba(0,0,0,.5); }
    .sel { flex: 1; min-width: 120px; font: 12px ui-monospace, Consolas, monospace; color: #9fd8c4; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
    button { all: unset; cursor: pointer; padding: 7px 11px; border-radius: 8px; background: #1b2b26; font-weight: 600; white-space: nowrap; }
    button:hover { background: #24382f; }
    button.ok { background: #059669; color: #fff; }
    .hint { color: #8fb3a7; }
    .cr { color: #5f8478; font-size: 10.5px; white-space: nowrap; }
    /* layar sentuh (HP): bilah melebar, tombol lebih besar, boleh pindah baris */
    @media (pointer: coarse), (max-width: 600px) {
      .bar { flex-wrap: wrap; left: 8px; right: 8px; transform: none; max-width: none; bottom: 12px; font-size: 14px; }
      .sel { flex-basis: 100%; order: 2; }
      .hint { flex-basis: 100%; }
      button { padding: 10px 14px; font-size: 14px; }
      .cr { flex-basis: 100%; text-align: right; order: 9; }
    }
  </style>
  <div class="box"></div>
  <div class="bar"><span class="hint">Arahkan kursor lalu klik bagian yang mengganggu</span><span class="sel"></span>
    <button class="up" title="Pilih bagian yang lebih luas">⬆ Lebih luas</button>
    <button class="ok">Sembunyikan</button><button class="no">Batal (Esc)</button><span class="cr">ShieldAll \u00B7 Danny Lisandy</span></div>`;
  document.documentElement.appendChild(host);
  const TOUCH = matchMedia('(pointer: coarse)').matches || /Android|Mobile/i.test(navigator.userAgent);
  const box = root.querySelector('.box'), bar = root.querySelector('.bar'), selEl = root.querySelector('.sel'), hint = root.querySelector('.hint');
  let target = null, locked = false;

  function selectorFor(el) {
    const okId = (id) => /^[A-Za-z][\w-]{0,60}$/.test(id) && !/\d{4,}/.test(id);
    if (el.id && okId(el.id) && document.querySelectorAll('#' + CSS.escape(el.id)).length === 1) return '#' + CSS.escape(el.id);
    const parts = [];
    let e = el;
    while (e && e.nodeType === 1 && e !== document.body && e !== document.documentElement && parts.length < 6) {
      if (e.id && okId(e.id)) { parts.unshift('#' + CSS.escape(e.id)); break; }
      let p = e.tagName.toLowerCase();
      const cls = [...e.classList].filter(c => /^[A-Za-z][\w-]{1,40}$/.test(c) && !/\d{3,}/.test(c)).slice(0, 3);
      if (cls.length) p += '.' + cls.map(c => CSS.escape(c)).join('.');
      const par = e.parentElement;
      if (par && !cls.length) {
        const same = [...par.children].filter(x => x.tagName === e.tagName);
        if (same.length > 1) p += `:nth-of-type(${same.indexOf(e) + 1})`;
      }
      parts.unshift(p);
      const s = parts.join(' > ');
      try { if (document.querySelectorAll(s).length === 1) return s; } catch (_) {}
      e = par;
    }
    return parts.join(' > ');
  }
  function show(el) {
    target = el;
    const r = el.getBoundingClientRect();
    Object.assign(box.style, { left: r.left + 'px', top: r.top + 'px', width: r.width + 'px', height: r.height + 'px' });
    selEl.textContent = selectorFor(el);
  }
  const isOurs = (e) => e.composedPath().includes(host);
  function onMove(e) {
    if (locked || isOurs(e)) return;
    const el = document.elementFromPoint(e.clientX, e.clientY);
    if (el && el !== target && el !== host) show(el);
  }
  function onClick(e) {
    if (isOurs(e)) return;
    e.preventDefault(); e.stopPropagation(); e.stopImmediatePropagation();
    // Layar sentuh tidak punya kursor: elemen dipilih dari titik yang diketuk (ketuk lagi untuk ganti pilihan)
    const el = document.elementFromPoint(e.clientX, e.clientY);
    if (el && el !== host && (TOUCH || !target)) show(el);
    locked = true;
    hint.textContent = TOUCH ? 'Terpilih (ketuk bagian lain untuk ganti):' : 'Terpilih:';
  }
  function stop() {
    document.removeEventListener('mousemove', onMove, true);
    document.removeEventListener('click', onClick, true);
    document.removeEventListener('keydown', onKey, true);
    host.remove();
    delete window.__tanpaIklanPicker;
  }
  function onKey(e) { if (e.key === 'Escape') { e.preventDefault(); stop(); } }
  root.querySelector('.up').addEventListener('click', () => { if (target?.parentElement && target.parentElement !== document.body) show(target.parentElement); });
  root.querySelector('.no').addEventListener('click', stop);
  root.querySelector('.ok').addEventListener('click', () => {
    if (!target) return;
    const selector = selectorFor(target);
    target.style.setProperty('display', 'none', 'important');
    chrome.runtime.sendMessage({ type: 'addFilter', host: location.hostname, selector });
    stop();
  });
  if (TOUCH) { hint.textContent = 'Ketuk bagian yang mengganggu'; root.querySelector('.no').textContent = 'Batal'; }
  document.addEventListener('mousemove', onMove, true);
  document.addEventListener('click', onClick, true);
  document.addEventListener('keydown', onKey, true);
  window.__tanpaIklanPicker = { focus() {} };
})();
