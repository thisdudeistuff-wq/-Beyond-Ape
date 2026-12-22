import { Hub, newProfile, type Conn, type Store } from '../../../shared/sim/hub.ts';
import type { LevelSim } from '../../../shared/sim/nav.ts';
import { PROTOCOL, TICK_HZ, type C2S, type PlaceId, type Profile, type S2C } from '../../../shared/net/protocol.ts';
import { settings } from '../core/settings.ts';

type Of<T extends S2C['t']> = Extract<S2C, { t: T }>;
/** Connection to a game server, or to the very same rules running in this browser when there is none. */
export class Session {
  online = false; ready = false; private ws: WebSocket | null = null; private local: ReturnType<Hub['connect']> | null = null; private hub: Hub | null = null; private timer = 0; private pingTimer = 0; private tries = 0; private closed = false; private was = false; private heard = 0;
  private readonly subs = new Map<string, ((m: S2C) => void)[]>(); onBinary: (b: ArrayBuffer) => void = () => {}; onStatus: (s: 'online' | 'offline' | 'lost') => void = () => {};
  /** Server clock minus local clock, smoothed over the best round trips. */
  offset = 0; rtt = 0; /** Test runs only: let the private hub accept any position. */ trust = false; private best = 1e9; private readonly level: (n: PlaceId) => Promise<LevelSim>;
  constructor(level: (n: PlaceId) => Promise<LevelSim>) { this.level = level; }
  on<T extends S2C['t']>(t: T, f: (m: Of<T>) => void): void { const l = this.subs.get(t) ?? []; l.push(f as (m: S2C) => void); this.subs.set(t, l); }
  now(): number { return Date.now() + this.offset; }
  private emit(m: S2C): void {
    if (m.t === 'pong') { const rtt = Date.now() - m.at; this.rtt = this.rtt ? this.rtt * 0.8 + rtt * 0.2 : rtt; if (rtt < this.best * 1.25) { this.best = Math.min(this.best + 1, rtt); const o = m.now + rtt / 2 - Date.now(); this.offset = this.offset ? this.offset + (o - this.offset) * 0.3 : o; } return; }
    if (m.t === 'welcome') { this.ready = true; this.was = this.ws !== null; this.offset = m.now - Date.now(); } for (const f of this.subs.get(m.t) ?? []) f(m);
  }
  static url(): string { const s = settings.server.trim(); if (s) return s.replace(/^http/, 'ws').replace(/\/$/, '') + (s.endsWith('/ws') ? '' : '/ws'); return location.origin.replace(/^http/, 'ws') + location.pathname.replace(/[^/]*$/, '') + 'ws'; }

  /** Try the server, fall back to offline play after a short wait. */
  async connect(force?: 'offline'): Promise<'online' | 'offline'> {
    if (force !== 'offline' && (await this.dial(Session.url(), 4500))) return 'online'; this.goLocal(); return 'offline';
  }
  private dial(url: string, wait: number): Promise<boolean> {
    return new Promise((done) => {
      let ws: WebSocket; try { ws = new WebSocket(url); } catch { done(false); return; } ws.binaryType = 'arraybuffer'; let open = false; const t = setTimeout(() => { if (!open) { ws.close(); done(false); } }, wait);
      ws.onopen = () => { open = true; clearTimeout(t); this.ws = ws; this.online = true; this.tries = 0; this.best = 1e9; ws.send(JSON.stringify(this.hello())); this.ping(); clearInterval(this.pingTimer); this.heard = performance.now(); let beat = this.heard;
        // A dead radio link can take minutes to surface as a close event, so give up on silence. The beat check ignores time spent asleep.
        this.pingTimer = window.setInterval(() => { const t = performance.now(), slept = t - beat > 6000; beat = t; if (slept) this.heard = t; if (t - this.heard > 9000) { ws.close(4000); lost(); return; } this.ping(); }, 2000); this.onStatus('online'); done(true); };
      const lost = (): void => { if (this.ws !== ws) return; this.ws = null; this.ready = false; clearInterval(this.pingTimer); if (this.closed) return; this.onStatus('lost'); this.retry(url); };
      ws.onmessage = (e) => { this.heard = performance.now(); if (typeof e.data === 'string') this.emit(JSON.parse(e.data) as S2C); else this.onBinary(e.data as ArrayBuffer); };
      ws.onclose = () => { clearTimeout(t); if (!open) { done(false); return; } lost(); }; ws.onerror = () => {};
    });
  }
  private retry(url: string): void { const d = Math.min(8000, 600 * 2 ** this.tries++); setTimeout(() => { if (this.closed) return; void this.dial(url, 5000).then((ok) => { if (ok) return; if (this.tries >= 6) { this.goLocal(); } else this.retry(url); }); }, d); }
  private hello(): C2S { return { t: 'hello', v: PROTOCOL, token: settings.token, name: settings.name || 'Ape', ...(this.was ? { again: true } : {}) }; }
  private ping(): void { this.send({ t: 'ping', at: Date.now(), rtt: Math.round(this.rtt) }); }
  private goLocal(): void {
    this.online = false; this.offset = 0; this.hub ??= new Hub({ level: this.level, store: localStore(), now: () => Date.now(), trust: this.trust }); const queue: (() => void)[] = []; let on = true;
    const conn: Conn = { send: (m) => { const c = JSON.parse(JSON.stringify(m)) as S2C; queueMicrotask(() => on && this.emit(c)); }, bin: (b) => queueMicrotask(() => on && this.onBinary(b)), close: () => { on = false; } }; void queue;
    this.local = this.hub.connect(conn); let last = performance.now(); clearInterval(this.timer); this.timer = window.setInterval(() => { const t = performance.now(), dt = Math.min(0.12, (t - last) / 1000); last = t; this.hub!.tick(dt); }, 1000 / TICK_HZ); this.onStatus('offline'); this.local.message(this.hello());
  }
  send(m: C2S): void { if (this.ws) { if (this.ws.readyState === WebSocket.OPEN) this.ws.send(JSON.stringify(m)); } else this.local?.message(m); }
  sendBinary(b: ArrayBuffer): void { if (this.ws) { if (this.ws.readyState === WebSocket.OPEN && this.ws.bufferedAmount < 65536) this.ws.send(b); } else this.local?.binary(b); }
  close(): void { this.closed = true; clearInterval(this.timer); clearInterval(this.pingTimer); this.ws?.close(); this.local?.closed(); }
}
function localStore(): Store {
  const K = 'beyond-ape:profile';
  return { load: (_t, name) => { try { const p = JSON.parse(localStorage.getItem(K) ?? '') as Profile; if (p?.id) return { ...newProfile(p.id, name), ...p, name }; } catch { /* first run */ } return newProfile('local', name); }, save: (p) => { try { localStorage.setItem(K, JSON.stringify(p)); } catch { /* private browsing */ } }, report: () => {} };
}
