import { DEVICE } from './core/build.ts';
import type { Device } from './core/device.ts';

type Why = Exclude<Device, 'quest2' | 'quest3' | 'pc'> | 'insecure' | 'browser' | 'missing' | 'refused';
const $ = (id: string): HTMLElement => document.getElementById(id)!;

/** Why this page can't start VR, or null when it can. */
async function problem(): Promise<Why | null> {
  if (DEVICE !== 'quest2' && DEVICE !== 'quest3' && DEVICE !== 'pc') return DEVICE; if (!isSecureContext) return 'insecure'; if (!navigator.xr) return 'browser';
  return (await navigator.xr.isSessionSupported('immersive-vr').catch(() => false)) ? null : DEVICE === 'pc' ? 'missing' : 'refused';
}

const HOST = '%', ONLY = 'Beyond Ape is played with your real arms, so it only runs in VR.';
const QUEST = ['Put on your Quest and open its Browser.', `Go to ${HOST}`, 'Press Enter VR.'];
const TEXT: Record<Why, { head: string; body: string; steps?: string[]; again?: boolean; send?: boolean }> = {
  handheld: { head: 'Open this in your headset', body: ONLY, steps: QUEST, send: true },
  mac: { head: 'Open this in your headset', body: `${ONLY} SteamVR no longer runs on a Mac, so use a Quest or a Windows PC.`, steps: QUEST, send: true },
  other: { head: 'Open this in your headset', body: ONLY, steps: QUEST, send: true },
  headset: { head: 'This headset isn\u2019t supported', body: 'Beyond Ape is built and tuned for Quest 2, Quest 3S, Quest 3 and SteamVR. If this headset connects to a PC, you can play through SteamVR.', send: true },
  insecure: { head: 'This address can\u2019t start VR', body: 'Browsers only allow VR on addresses that start with https://. Ask whoever runs this server for its https link.' },
  browser: { head: 'Use Chrome or Edge', body: 'This browser can\u2019t open VR. Open the same address in Chrome or Edge on this PC.', steps: ['Connect your headset and start SteamVR.', `Open ${HOST} in Chrome or Edge.`, 'Press Enter VR.'], send: true },
  missing: { head: 'No headset found', body: 'Beyond Ape runs on SteamVR headsets. Connect yours, then check again.', steps: ['Connect your headset and start SteamVR.', 'In SteamVR\u2019s settings, open OpenXR and make SteamVR the active runtime.', 'Use Chrome or Edge. If the headset still isn\u2019t found, restart the browser.'], again: true, send: true },
  refused: { head: 'VR is turned off for this page', body: 'Your browser isn\u2019t letting this page use the headset. Open the site settings next to the address, allow virtual reality, then check again.', again: true },
};

/** Resolves once this device can start VR. Until then the page says what is missing and how to put it right. */
export async function gate(code: string): Promise<void> {
  let why = await problem(); if (!why) return; const box = $('gate'), note = $('gnote'), send = $('send') as HTMLButtonElement, again = $('again') as HTMLButtonElement, back = $('back') as HTMLImageElement;
  const link = location.origin + location.pathname + (code ? `?join=${code}` : ''), host = location.host + location.pathname.replace(/\/(index\.html)?$/, ''), phone = !!navigator.share && DEVICE === 'handheld';
  const show = (w: Why): void => {
    const t = TEXT[w]; box.querySelector('h2')!.textContent = t.head; box.querySelector('p')!.textContent = t.body; box.querySelector('ol')!.replaceChildren(...(t.steps ?? []).map((s) => { const li = document.createElement('li'), line = document.createElement('span'), [a, b] = s.split(HOST); line.append(a!); if (b !== undefined) { const x = document.createElement('b'); x.textContent = host; line.append(x, b); } li.append(line); return li; }));
    $('addr').textContent = code ? `Your friend\u2019s lobby code is ${code}` : ''; send.hidden = !t.send; send.textContent = phone ? 'Send the link' : 'Copy the link'; again.hidden = !t.again; again.classList.toggle('primary', !!t.again); send.classList.toggle('primary', !t.again);
  };
  show(why); back.src = new URL('assets/ui/gate.webp', document.baseURI).href; back.hidden = false; $('lede').hidden = true; box.hidden = $('fits').hidden = false; document.body.classList.add('gated');
  send.onclick = async () => { try { if (phone) await navigator.share({ title: 'Beyond Ape', url: link }); else { await navigator.clipboard.writeText(link); note.textContent = 'Link copied.'; } } catch (e) { if ((e as Error).name !== 'AbortError') note.textContent = link; } };
  await new Promise<void>((done) => {
    const check = async (asked: boolean): Promise<void> => { if (asked) { note.textContent = 'Checking\u2026'; await new Promise((r) => setTimeout(r, 350)); } why = await problem(); if (why) { show(why); if (asked) note.textContent = why === 'missing' ? 'Still no headset. Is SteamVR running and the headset awake?' : 'Still turned off.'; } else done(); };
    again.onclick = () => void check(true); navigator.xr?.addEventListener('devicechange', () => void check(false));
  });
  box.hidden = $('fits').hidden = back.hidden = true; $('lede').hidden = false; document.body.classList.remove('gated');
}
