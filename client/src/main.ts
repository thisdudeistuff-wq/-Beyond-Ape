import { DEVICE, SCREEN, SOLO } from './core/build.ts';
import { pickRate } from './core/device.ts';
import { settings } from './core/settings.ts';
import { App } from './game/app.ts';
import { gate } from './gate.ts';
import { cleanCode } from '../../shared/net/protocol.ts';
import { screenPlay, takeScreen } from './screen.ts';

const $ = <T extends HTMLElement>(id: string): T => document.getElementById(id) as T, q = new URLSearchParams(location.search);
const canvas = $<HTMLCanvasElement>('view'), status = $('status'), form = $<HTMLFormElement>('start'), vr = $<HTMLButtonElement>('vr'), flat = $<HTMLButtonElement>('flat') as HTMLButtonElement | null, solo = $<HTMLButtonElement>('solo') as HTMLButtonElement | null, note = $('note');
const busy = (on: boolean): void => { for (const b of [vr, flat, solo]) if (b) b.disabled = on; };

/** Ask for the microphone while the page is still in view: a headset can't show the question once VR has started. */
async function askMic(): Promise<boolean> {
  if (!settings.mic || !navigator.mediaDevices?.getUserMedia) return false; const p = await navigator.permissions?.query({ name: 'microphone' as PermissionName }).catch(() => null); if (p?.state !== 'prompt') return false;
  note.textContent = 'Allow the microphone so players near you can hear you.'; await navigator.mediaDevices.getUserMedia({ audio: true }).then((s) => { for (const t of s.getTracks()) t.stop(); }, () => {}); note.textContent = ''; return true;
}

async function boot(): Promise<void> {
  const join = cleanCode(q.get('join')); if (!SCREEN) await gate(join);
  let app: App; try { app = new App(canvas); } catch (e) { console.error(e); $('lede').textContent = 'This browser can\u2019t run WebGL 2, which the game needs. Update the browser and your graphics driver, then reload.'; return; }
  // The loading room is already on show behind this page, so the game can be entered at once: whatever is still on its way arrives while the player stands in it.
  const bar = document.querySelector<HTMLElement>('#bar i')!; let best = 0; const ready = app.init((k) => { best = Math.max(best, Math.min(1, k)); bar.style.width = `${best * 100}%`; }).then(() => { if (SCREEN) screenPlay(app); document.body.classList.add('ready'); status.textContent = ''; document.body.dataset['ready'] = '1'; });
  ready.catch((e: unknown) => { console.error(e); const m = 'Some files didn\u2019t load. Check your connection and reload the page.'; status.textContent = m; app.loading.say(m); });
  form.hidden = false; $('how').hidden = false; const ok = !SCREEN || (!SOLO && !!navigator.xr && (await navigator.xr.isSessionSupported('immersive-vr').catch(() => false)));
  if (flat && !ok) { vr.hidden = true; flat.classList.add('primary'); }
  if (SOLO) { solo!.hidden = true; for (const e of document.querySelectorAll<HTMLElement>('#how h2:not(:last-of-type), #how p:not(#keys), #touch [data-k=talk]')) e.style.display = 'none'; flat!.textContent = 'Play'; $('lede').textContent = 'Your arms are your legs. This is the solo preview.'; note.textContent = 'The full game runs in a headset, with multiplayer and voice chat, on its own server.'; }
  let playing = false, mic = false;
  const left = (): void => {
    app.entered3d(false); if (SCREEN) return; app.idle = true;
    // Out of the headset there is nothing to play: silence both directions, keep the seat, and offer the way back.
    mic = app.micState() === 'on'; if (mic) app.voiceChat.mute(); void app.mx.ctx.suspend(); document.body.classList.remove('in'); form.classList.add('back'); vr.textContent = 'Go back in'; note.textContent = 'Your seat is held and your microphone is off. Close this page to leave the game.';
  };
  const startVr = async (): Promise<void> => {
    const s = await navigator.xr!.requestSession('immersive-vr', { optionalFeatures: ['local-floor', 'hand-tracking', 'layers'] }); if (s.supportedFrameRates && s.updateTargetFrameRate) { const want = pickRate(DEVICE, s.supportedFrameRates); if (want) await s.updateTargetFrameRate(want).catch(() => {}); }
    await app.r.xr.setSession(s); app.idle = false; app.entered3d(true); s.addEventListener('end', left); note.textContent = ''; if (mic) { mic = false; void app.voiceChat.enable(); }
  };
  form.addEventListener('submit', (ev) => {
    ev.preventDefault(); const b = (ev as SubmitEvent).submitter, how = SCREEN && (b ? b === flat || (b === solo && !ok) : !ok) ? 'flat' : 'vr', alone = SOLO || b === solo; app.mx.resume(); busy(true);
    void (async () => {
      if (how === 'vr') {
        const asked = !playing && !alone && (await askMic()); if (asked && !navigator.userActivation.isActive) { note.textContent = 'All set. Press Enter VR once more.'; busy(false); return; }
        try { await startVr(); } catch (e) { console.error(e); note.textContent = DEVICE === 'pc' ? 'The headset didn\u2019t start. Check that SteamVR is running and the headset is awake, then try again.' : 'The headset didn\u2019t start. Check that it\u2019s awake, then try again.'; busy(false); return; }
      } else if (SCREEN) takeScreen(canvas);
      if (how === 'vr') document.body.classList.add('in'); try { await ready; } catch { return; } if (how === 'vr' && !app.xr) { busy(false); return; } document.body.classList.add('in'); $('hud').hidden = false; canvas.focus(); if (!playing) { playing = true; await app.play(join || null, alone); } busy(false);
    })();
  });
  if (SCREEN) { if (q.has('debug')) (globalThis as unknown as { app: App }).app = app; }
  if (q.has('stats')) { const el = $('stats'); el.hidden = false; let n = 0; app.onFrame(() => { if (n++ % 20 === 0) el.textContent = `${app.fps().toFixed(0)} fps  ${app.stats.ms.toFixed(1)} ms\n${app.stats.calls} calls  ${(app.stats.tris / 1000).toFixed(0)}k tris\n${Math.round(app.net.rtt)} ms ping`; }); }
  addEventListener('pagehide', () => app.net.close()); document.addEventListener('visibilitychange', () => { if (!document.hidden && (SCREEN || app.xr)) app.mx.resume(); });
}
void boot();
