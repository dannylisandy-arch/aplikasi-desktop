/*! ShieldAll - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy. */
// ShieldAll - YouTube: cadangan bila iklan tetap muncul -> lewati otomatis & tutup iklan overlay.
(() => {
  if (window.__tanpaIklanSkip) return;
  window.__tanpaIklanSkip = true;
  let mutedByUs = false, rateByUs = false;
  setInterval(() => {
    const p = document.querySelector('.html5-video-player');
    if (!p) return;
    const v = p.querySelector('video');
    const ad = p.classList.contains('ad-showing') || p.classList.contains('ad-interrupting');
    if (ad && v) {
      if (!v.muted) { v.muted = true; mutedByUs = true; }
      if (isFinite(v.duration) && v.duration > 0 && v.currentTime < v.duration - 0.2) v.currentTime = v.duration - 0.1;
      if (v.playbackRate < 16) { try { v.playbackRate = 16; rateByUs = true; } catch (_) {} }
      document.querySelectorAll('.ytp-ad-skip-button, .ytp-ad-skip-button-modern, .ytp-skip-ad-button, .ytp-ad-skip-button-container button')
        .forEach(b => { try { b.click(); } catch (_) {} });
    } else if (v) {
      if (mutedByUs) { v.muted = false; mutedByUs = false; }
      if (rateByUs) { v.playbackRate = 1; rateByUs = false; }
    }
    document.querySelectorAll('.ytp-ad-overlay-close-button').forEach(b => { try { b.click(); } catch (_) {} });
  }, 300);
})();
