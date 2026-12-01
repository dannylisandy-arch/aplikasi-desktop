/*! ShieldAll - Hak cipta (c) 2026 Danny Lisandy. Credit to Danny Lisandy. */
// Halaman izin (Firefox 115-126)
const $ = (id) => document.getElementById(id);
const m = chrome.runtime.getManifest();
document.title = `${m.short_name} v${m.version} - Izin akses`;
$('ver').textContent = 'v' + m.version;
$('cred').textContent = `${m.short_name} v${m.version}`;
async function refresh() {
  const ok = await PERM.granted();
  $('need').hidden = ok; $('done').hidden = !ok;
}
$('go').onclick = async () => {
  let ok = false;
  try { ok = await chrome.permissions.request({ origins: PERM.origins() }); } catch (e) { $('err').textContent = e.message || String(e); }
  if (ok) { $('need').hidden = true; $('done').hidden = false; setTimeout(() => chrome.runtime.reload(), 2500); }
  else if (!$('err').textContent) $('err').textContent = 'Izin belum diberikan. Klik tombolnya lagi lalu pilih "Izinkan" / "Allow".';
};
refresh();
