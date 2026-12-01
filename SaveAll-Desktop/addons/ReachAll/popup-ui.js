/*! Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy. */
// v1.4.8: tombol tutup panel, tombol Esc, dan kunci gulir agar popup tidak pernah bergeser/tertutup.
(function () {
  'use strict';
  var main = document.querySelector('main');
  document.querySelectorAll('.pn-close').forEach(function (b) {
    b.addEventListener('click', function () { var t = document.getElementById(b.dataset.for); if (t) t.click(); });
  });
  document.addEventListener('keydown', function (e) {
    if (e.key !== 'Escape') return;
    ['settings', 'changelog'].forEach(function (id) {
      var p = document.getElementById(id);
      if (p && !p.classList.contains('hidden')) { e.preventDefault(); document.getElementById(id === 'settings' ? 'btnSet' : 'btnLog').click(); }
    });
  });
  function lock(el) { if (!el) return; el.addEventListener('scroll', function () { if (el.scrollTop) el.scrollTop = 0; }); }
  // kartu info Otomatis tampil hanya bila daftar negara dan 8 Terbaik sama-sama tersembunyi
  var auto = document.getElementById('autoBox'), tb = document.getElementById('topBox'), cb = document.getElementById('countryBox');
  function syncAuto() {
    var on = document.querySelector('#seg button.on');
    auto.classList.toggle('hidden', !(on && on.dataset.m === 'auto' && tb.classList.contains('hidden') && cb.classList.contains('hidden')));
  }
  if (auto && tb && cb) {
    var mo = new MutationObserver(syncAuto);
    [tb, cb].forEach(function (el) { mo.observe(el, { attributes: true, attributeFilter: ['class'] }); });
    document.querySelectorAll('#seg button').forEach(function (el) { mo.observe(el, { attributes: true, attributeFilter: ['class'] }); });
    syncAuto();
  }
  lock(main); lock(document.scrollingElement || document.documentElement); lock(document.body);
})();
