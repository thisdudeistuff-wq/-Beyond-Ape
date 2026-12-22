/** Player preferences, kept on the device. */
export interface Settings {
  name: string; token: string; server: string;
  turn: 'snap' | 'smooth' | 'off'; turnAngle: number; turnSpeed: number; vignette: number;
  master: number; voice: number; effects: number; ambience: number; mic: boolean; pushToTalk: boolean;
  quality: 'auto' | 'low' | 'medium' | 'high'; haptics: number; names: boolean; captions: boolean; softScares: boolean; leftMenu: boolean; tutorial: boolean; brightness: number;
}
const KEY = 'beyond-ape:settings';
const token = (): string => { const b = crypto.getRandomValues(new Uint8Array(24)); return btoa(String.fromCharCode(...b)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=/g, ''); };
const DEFAULTS: Omit<Settings, 'token'> = { name: '', server: '', turn: 'snap', turnAngle: 45, turnSpeed: 110, vignette: 0.35, master: 0.9, voice: 1, effects: 1, ambience: 0.9, mic: true, pushToTalk: false, quality: 'auto', haptics: 0.8, names: true, captions: false, softScares: false, leftMenu: true, tutorial: true, brightness: 1 };

function load(): Settings {
  let s: Partial<Settings> = {}; try { s = JSON.parse(localStorage.getItem(KEY) ?? '{}') as Partial<Settings>; } catch { /* corrupted settings fall back to defaults */ }
  const r: Settings = { ...DEFAULTS, token: token(), ...s }; if (!/^[\w-]{16,64}$/.test(r.token)) r.token = token(); return r;
}
export const settings: Settings = load();
const subs = new Set<(k: keyof Settings) => void>();
export const onSetting = (f: (k: keyof Settings) => void): void => void subs.add(f);
export function set<K extends keyof Settings>(k: K, v: Settings[K]): void { if (settings[k] === v) return; settings[k] = v; save(); for (const f of subs) f(k); }
export function save(): void { try { localStorage.setItem(KEY, JSON.stringify(settings)); } catch { /* private browsing */ } }
save();
