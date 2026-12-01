/*! ShieldAll - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy. */
// Kompatibilitas Firefox: pakai API "browser" (berbasis Promise) bila tersedia.
if (typeof browser !== 'undefined' && browser.runtime) {
  try { globalThis.chrome = browser; }
  catch (_) { Object.defineProperty(globalThis, 'chrome', { value: browser, configurable: true }); }
}
