import { Vector3 } from 'three';
import type { App } from './game/app.ts';

/** Keyboard, mouse and touch play, for development, automated tests and the solo preview. The released game leaves this out. */
const $ = <T extends HTMLElement>(id: string): T => document.getElementById(id) as T;
export const TOUCH = matchMedia('(pointer: coarse)').matches && !matchMedia('(any-pointer: fine)').matches;

export function screenPlay(app: App): void {
  const F = app.player.flat, task = $('task'), resume = $('resume'); F.touch = TOUCH; const [tb, ts, tn] = [task.querySelector('b')!, task.querySelector('span')!, task.querySelector('i')!];
  if (TOUCH) $('keys').textContent = 'Left thumb runs on your knuckles, right thumb looks around. Hold Grab to reach out and hang on. Tap a screen in the game to press it.';
  app.s.on(['objective', 'place'], () => { const o = app.s.objective; tb.textContent = o ? o.title : ''; ts.textContent = o ? o.hint : ''; tn.textContent = o && o.total > 1 ? `${o.done} of ${o.total}` : ''; });
  const lock = (): void => { resume.hidden = TOUCH || F.locked || app.xr || !document.body.classList.contains('in'); }; document.addEventListener('pointerlockchange', () => setTimeout(lock, 0)); setInterval(lock, 1000);
  if (TOUCH) touchControls(app);
}
/** Must run inside the click that starts the game. */
export function takeScreen(canvas: HTMLCanvasElement): void { if (TOUCH) void document.documentElement.requestFullscreen?.().catch(() => {}); else void Promise.resolve(canvas.requestPointerLock?.()).catch(() => {}); $('touch').hidden = !TOUCH; }

/** Two thumbs: one steers the knuckles, the other looks and taps. */
function touchControls(app: App): void {
  const F = app.player.flat, stick = $('stick'), nub = stick.firstElementChild as HTMLElement, look = new Map<number, { x: number; y: number; sx: number; sy: number; t: number }>(); let mv: { id: number; x: number; y: number } | null = null;
  const v = $('view'); v.addEventListener('touchstart', (e) => { e.preventDefault(); for (const t of e.changedTouches) if (!mv && t.clientX < innerWidth * 0.42 && t.clientY > innerHeight * 0.3) { mv = { id: t.identifier, x: t.clientX, y: t.clientY }; stick.style.left = `${t.clientX - 58}px`; stick.style.top = `${t.clientY - 58}px`; stick.style.bottom = 'auto'; } else look.set(t.identifier, { x: t.clientX, y: t.clientY, sx: t.clientX, sy: t.clientY, t: e.timeStamp }); }, { passive: false });
  v.addEventListener('touchmove', (e) => { e.preventDefault(); for (const t of e.changedTouches) { if (mv && t.identifier === mv.id) { const dx = t.clientX - mv.x, dy = t.clientY - mv.y, l = Math.hypot(dx, dy), k = Math.min(1, 52 / Math.max(1, l)); nub.style.transform = `translate(${dx * k}px, ${dy * k}px)`; F.move.x = (dx * k) / 52; F.move.y = (dy * k) / 52; } const o = look.get(t.identifier); if (o) { F.lookBy(t.clientX - o.x, t.clientY - o.y, 0.0052); o.x = t.clientX; o.y = t.clientY; } } }, { passive: false });
  const end = (e: TouchEvent): void => { for (const t of e.changedTouches) { if (mv && t.identifier === mv.id) { mv = null; F.move.x = F.move.y = 0; nub.style.transform = ''; stick.removeAttribute('style'); } const o = look.get(t.identifier); if (o) { look.delete(t.identifier); if (e.type === 'touchend' && e.timeStamp - o.t < 280 && Math.hypot(t.clientX - o.sx, t.clientY - o.sy) < 12) { const h = Math.tan((app.camera.fov * Math.PI) / 360); F.tap = new Vector3(((t.clientX / innerWidth) * 2 - 1) * h * app.camera.aspect, (1 - (t.clientY / innerHeight) * 2) * h, -1); } } } }; v.addEventListener('touchend', end); v.addEventListener('touchcancel', end);
  for (const b of document.querySelectorAll<HTMLButtonElement>('#touch button')) { const k = b.dataset['k'], down = (on: boolean): void => { b.classList.toggle('on', on); if (k === 'jump') F.jump = on ? 1 : 0; else if (k === 'grab') F.reach[1] = on ? 1 : 0; else if (k === 'talk') { if (on) F.keys.add('KeyV'); else F.keys.delete('KeyV'); } else if (on) { if (k === 'menu') app.toggleMenu(); else { app.player.torch = !app.player.torch; app.sound('torch'); } } }; b.addEventListener('touchstart', (e) => { e.preventDefault(); down(true); }, { passive: false }); b.addEventListener('touchend', () => down(false)); b.addEventListener('touchcancel', () => down(false)); }
}
