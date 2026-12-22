import { Vector3 } from 'three';
import { set, settings } from './core/settings.ts';
import { App } from './game/app.ts';

const $ = <T extends HTMLElement>(id: string): T => document.getElementById(id) as T, q = new URLSearchParams(location.search);
const canvas = $<HTMLCanvasElement>('view'), status = $('status'), form = $<HTMLFormElement>('start'), vr = $<HTMLButtonElement>('vr'), flat = $<HTMLButtonElement>('flat'), solo = $<HTMLButtonElement>('solo'), note = $('note'), nameIn = $<HTMLInputElement>('name'), code = $<HTMLInputElement>('code');
const touch = matchMedia('(pointer: coarse)').matches && !matchMedia('(any-pointer: fine)').matches;

/** `npm run build:solo`: a build for plain static hosting, where there is no game server, microphone or headset access. */
const SOLO = import.meta.env.MODE === 'solo';

async function boot(): Promise<void> {
  let app: App; try { app = new App(canvas); } catch (e) { console.error(e); status.textContent = 'This browser can\u2019t run WebGL 2, which the game needs. Try an up-to-date Chrome, Safari or the Quest browser.'; return; }
  const bar = document.querySelector<HTMLElement>('#bar i')!; let best = 0; try { await app.init((k) => { best = Math.max(best, Math.min(1, k)); bar.style.width = `${best * 100}%`; }); } catch (e) { console.error(e); status.textContent = 'Some files didn\u2019t load. Check your connection and reload the page.'; return; }
  $('load').hidden = true; form.hidden = false; $('how').hidden = false; nameIn.value = settings.name; code.value = (q.get('join') ?? '').toUpperCase().slice(0, 4);
  const ok = navigator.xr ? await navigator.xr.isSessionSupported('immersive-vr').catch(() => false) : false; vr.hidden = !ok; (ok ? vr : flat).classList.add('primary'); if (!ok) note.textContent = !isSecureContext ? 'VR needs a secure (https) address.' : 'No headset found. For VR, open this same address in your headset\u2019s browser.';
  if (SOLO) { vr.hidden = solo.hidden = code.hidden = true; document.querySelector<HTMLElement>('label[for=code]')!.hidden = true; form.classList.add('solo'); for (const e of document.querySelectorAll<HTMLElement>('#how h2:first-of-type, #how p:first-of-type, #touch [data-k=talk]')) e.style.display = 'none'; flat.textContent = 'Play'; flat.classList.add('primary'); $('lede').textContent = 'Your arms are your legs. This is the solo preview.'; note.textContent = 'Multiplayer, voice chat and VR need the full game running on its own server.'; }
  if (touch) $('keys').textContent = 'Left thumb runs on your knuckles, right thumb looks around. Hold Grab to reach out and hang on. Tap a screen in the game to press it.';
  let playing = false;
  const enter = (): void => { document.body.classList.add('in'); $('hud').hidden = false; $('touch').hidden = !touch; canvas.focus(); };
  const startVr = async (): Promise<void> => {
    const s = await navigator.xr!.requestSession('immersive-vr', { optionalFeatures: ['local-floor', 'hand-tracking', 'layers'] }); const rates = s.supportedFrameRates; if (rates && s.updateTargetFrameRate) { const want = rates.includes(90) ? 90 : rates.includes(72) ? 72 : rates[0]; if (want) await s.updateTargetFrameRate(want).catch(() => {}); }
    await app.r.xr.setSession(s); app.entered3d(true); s.addEventListener('end', () => app.entered3d(false));
  };
  form.addEventListener('submit', (ev) => {
    ev.preventDefault(); const b = (ev as SubmitEvent).submitter as HTMLButtonElement | null, how = b?.id === 'solo' ? 'solo' : b?.id === 'vr' || (!b && ok) ? 'vr' : 'flat'; set('name', nameIn.value.trim().slice(0, 16) || settings.name || 'Ape'); app.mx.resume(); for (const x of [vr, flat, solo]) x.disabled = true;
    void (async () => {
      try { if (how === 'vr' && !SOLO) await startVr(); } catch (e) { console.error(e); note.textContent = 'The headset didn\u2019t start. Check that it\u2019s awake and connected, then try again.'; for (const x of [vr, flat, solo]) x.disabled = false; return; }
      if (how !== 'vr' && !touch) void Promise.resolve(canvas.requestPointerLock?.()).catch(() => {}); if (touch && how !== 'vr') void document.documentElement.requestFullscreen?.().catch(() => {}); enter(); if (!playing) { playing = true; await app.play(code.value.trim().toUpperCase() || null, how === 'solo' || SOLO); } for (const x of [vr, flat, solo]) x.disabled = false;
    })();
  });
  code.addEventListener('input', () => (code.value = code.value.toUpperCase().replace(/[^A-Z0-9]/g, '')));

  // ---- flat-screen extras
  const F = app.player.flat, task = $('task'), resume = $('resume'); F.touch = touch; const [tb, ts, tn] = [task.querySelector('b')!, task.querySelector('span')!, task.querySelector('i')!];
  app.s.on(['objective', 'place'], () => { const o = app.s.objective; tb.textContent = o ? o.title : ''; ts.textContent = o ? o.hint : ''; tn.textContent = o && o.total > 1 ? `${o.done} of ${o.total}` : ''; });
  const lock = (): void => { resume.hidden = touch || F.locked || app.xr || !document.body.classList.contains('in'); }; document.addEventListener('pointerlockchange', () => setTimeout(lock, 0)); setInterval(lock, 1000);
  if (touch) touchControls(app); if (q.has('stats')) { const el = $('stats'); el.hidden = false; let n = 0; app.onFrame(() => { if (n++ % 20 === 0) el.textContent = `${app.fps().toFixed(0)} fps  ${app.stats.ms.toFixed(1)} ms\n${app.stats.calls} calls  ${(app.stats.tris / 1000).toFixed(0)}k tris\n${Math.round(app.net.rtt)} ms ping`; }); }
  if (import.meta.env.DEV || q.has('debug')) (globalThis as unknown as { app: App }).app = app;
  addEventListener('pagehide', () => app.net.close()); document.addEventListener('visibilitychange', () => { if (!document.hidden) app.mx.resume(); }); document.body.dataset['ready'] = '1';
}

/** Two thumbs: one steers the knuckles, the other looks and taps. */
function touchControls(app: App): void {
  const F = app.player.flat, stick = $('stick'), nub = stick.firstElementChild as HTMLElement, look = new Map<number, { x: number; y: number; sx: number; sy: number; t: number }>(); let mv: { id: number; x: number; y: number } | null = null;
  const v = $('view'); v.addEventListener('touchstart', (e) => { e.preventDefault(); for (const t of e.changedTouches) if (!mv && t.clientX < innerWidth * 0.42 && t.clientY > innerHeight * 0.3) { mv = { id: t.identifier, x: t.clientX, y: t.clientY }; stick.style.left = `${t.clientX - 58}px`; stick.style.top = `${t.clientY - 58}px`; stick.style.bottom = 'auto'; } else look.set(t.identifier, { x: t.clientX, y: t.clientY, sx: t.clientX, sy: t.clientY, t: e.timeStamp }); }, { passive: false });
  v.addEventListener('touchmove', (e) => { e.preventDefault(); for (const t of e.changedTouches) { if (mv && t.identifier === mv.id) { const dx = t.clientX - mv.x, dy = t.clientY - mv.y, l = Math.hypot(dx, dy), k = Math.min(1, 52 / Math.max(1, l)); nub.style.transform = `translate(${dx * k}px, ${dy * k}px)`; F.move.x = (dx * k) / 52; F.move.y = (dy * k) / 52; } const o = look.get(t.identifier); if (o) { F.lookBy(t.clientX - o.x, t.clientY - o.y, 0.0052); o.x = t.clientX; o.y = t.clientY; } } }, { passive: false });
  const end = (e: TouchEvent): void => { for (const t of e.changedTouches) { if (mv && t.identifier === mv.id) { mv = null; F.move.x = F.move.y = 0; nub.style.transform = ''; stick.removeAttribute('style'); } const o = look.get(t.identifier); if (o) { look.delete(t.identifier); if (e.type === 'touchend' && e.timeStamp - o.t < 280 && Math.hypot(t.clientX - o.sx, t.clientY - o.sy) < 12) { const h = Math.tan((app.camera.fov * Math.PI) / 360); F.tap = new Vector3(((t.clientX / innerWidth) * 2 - 1) * h * app.camera.aspect, (1 - (t.clientY / innerHeight) * 2) * h, -1); } } } }; v.addEventListener('touchend', end); v.addEventListener('touchcancel', end);
  for (const b of document.querySelectorAll<HTMLButtonElement>('#touch button')) { const k = b.dataset['k'], down = (on: boolean): void => { b.classList.toggle('on', on); if (k === 'jump') F.jump = on ? 1 : 0; else if (k === 'grab') F.reach[1] = on ? 1 : 0; else if (k === 'talk') { if (on) F.keys.add('KeyV'); else F.keys.delete('KeyV'); } else if (on) { if (k === 'menu') app.toggleMenu(); else { app.player.torch = !app.player.torch; app.sound('torch'); } } }; b.addEventListener('touchstart', (e) => { e.preventDefault(); down(true); }, { passive: false }); b.addEventListener('touchend', () => down(false)); b.addEventListener('touchcancel', () => down(false)); }
}
void boot();
