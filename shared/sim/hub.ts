import { Quaternion, Vector3 } from 'three';
import {
  Bin, Flag, MAPS, MAX_PLAYERS, MON_BYTES, POSE_BYTES, PROTOCOL, REPORT_REASONS, newPose, readPose, writeMon, writePose,
  type C2S, type Look, type MapId, type Phase, type PlaceId, type PlayerInfo, type PlayerStatus, type Pose, type Profile, type ResultRow, type RoomInfo, type S2C, type V3,
} from '../net/protocol.ts';
import { FURS, cosmetic, levelOf, sanitizeLook } from './catalog.ts';
import { Game } from './game.ts';
import type { LevelSim } from './nav.ts';

export interface Conn { send(m: S2C): void; bin(b: ArrayBuffer): void; close(): void }
export interface ReportRecord { at: number; reason: string; room: string; place: string; from: string; fromName: string; target: string; targetName: string }
/** Persistence. The server backs this with SQLite, the offline client with local storage. */
export interface Store { load(token: string, name: string): Profile; save(p: Profile): void; report(r: ReportRecord): void }
export interface HubOptions { level(name: PlaceId): Promise<LevelSim>; store: Store; now(): number; log?(s: string): void; seed?: number; /** Skip movement checks. Only for automated tests against a private hub. */ trust?: boolean }

const CODE = 'ABCDEFGHJKMNPQRSTUVWXYZ23456789';
const BAD = /(n[i1!]gg|f[a@]gg?[o0]t|k[i1]ke|sp[i1]c\b|ch[i1]nk|tr[a@]nny|r[e3]t[a@]rd|n[a@]z[i1]|h[i1]tl[e3]r|r[a@]p[e3]|c[u]nt|f[u]ck|sh[i1]t|b[i1]tch|wh[o0]re|p[e3]d[o0])/i;
export function cleanName(s: unknown): string { const n = String(s ?? '').normalize('NFKC').replace(/[^\p{L}\p{N} _.\-]/gu, '').replace(/\s+/g, ' ').trim().slice(0, 16); return !n || BAD.test(n.replace(/[ _.\-]/g, '')) ? 'Ape' + (100 + Math.floor(Math.random() * 900)) : n; }
const SPEED = 15, SLACK = 2.2;

const NOWHERE: Conn = { send: () => {}, bin: () => {}, close: () => {} };
/** How long a dropped player keeps their seat, in ms. */
const HOLD = { lobby: 15000, game: 60000 };

export class Player {
  conn: Conn; /** When the connection dropped, 0 while connected. The seat is kept for a while. */ away = 0; back: { pos: V3; yaw: number } | null = null; readonly profile: Profile; room: Room | null = null; party: Party | null = null; pid = 0; place: PlaceId = 'lobby'; ready = false; loaded = false; status: PlayerStatus = 'lobby';
  readonly pose: Pose = newPose(); hasPose = false; private readonly okPos = new Vector3(); private budget = SLACK; private lastAt = 0; private bad = 0; ping = 0; readonly mutes = new Set<string>(); readonly reported = new Set<string>(); reports: number[] = []; private bucket = 60; private bucketAt = 0; silenced = false; voiceBytes = 0;
  constructor(conn: Conn, profile: Profile) { this.conn = conn; this.profile = profile; }
  send(m: S2C): void { this.conn.send(m); }
  toast(msg: string, kind: 'good' | 'bad' | 'info' = 'info'): void { this.send({ t: 'toast', msg, kind }); }
  /** Token bucket for JSON messages. */
  allow(now: number): boolean { this.bucket = Math.min(60, this.bucket + (now - this.bucketAt) * 0.04); this.bucketAt = now; if (this.bucket < 1) return false; this.bucket--; return true; }
  /** The last place they stood on real ground: where to put them if they ever end up outside the world. */
  private readonly footing = new Vector3();
  resetMotion(): void { this.hasPose = false; this.bad = 0; this.budget = SLACK; }
  /** Accept a pose only if the body could have travelled there. */
  accept(p: Pose, now: number, sim: LevelSim | null): boolean {
    const x = p.head[0], y = p.head[1], z = p.head[2]; if (![x, y, z].every(Number.isFinite)) return false; const dt = Math.min(1, Math.max(0.001, (now - this.lastAt) / 1000)); this.lastAt = now;
    if (!this.hasPose) { this.okPos.set(x, y, z); this.footing.copy(this.okPos); this.hasPose = true; this.budget = SLACK; return true; }
    if (sim && y < sim.data.bottom - 1) { if (this.bad++ % 12 === 0) this.send({ t: 'tp', pos: [this.footing.x, this.footing.y, this.footing.z], yaw: 0, why: 'sync' }); this.okPos.copy(this.footing); this.budget = SLACK + 2; return false; }
    this.budget = Math.min(SPEED * 0.5 + SLACK, this.budget + SPEED * dt); const d = Math.hypot(x - this.okPos.x, y - this.okPos.y, z - this.okPos.z);
    let ok = d <= this.budget; if (ok && sim && d > 0.45 && !sim.los(this.okPos, _v.set(x, y, z))) ok = sim.pathLength(this.okPos, _v) < this.budget + 3.5;
    if (!ok) { if (++this.bad > 8) { this.bad = 0; this.send({ t: 'tp', pos: [this.okPos.x, this.okPos.y, this.okPos.z], yaw: 0, why: 'sync' }); } return false; } this.budget -= d; this.bad = 0; this.okPos.set(x, y, z); if (sim) { const g = sim.data.navHeight(x, z); if (y > g + 0.3 && y < g + 1.7) this.footing.set(x, y, z); } return true;
  }
  /** Connection lost: remember where to put them back. */
  park(now: number): void { this.away = Math.max(1, now); this.conn = NOWHERE; this.ready = false; if (this.hasPose) { _f.set(0, 0, -1).applyQuaternion(_q.set(...this.pose.hq)); this.back = { pos: [this.okPos.x, this.okPos.y, this.okPos.z], yaw: Math.atan2(-_f.x, -_f.z) }; } }
  moved(to: V3): void { if (this.away) this.back = { pos: to, yaw: this.back?.yaw ?? 0 }; this.okPos.set(...to); this.footing.set(...to); this.hasPose = true; this.bad = 0; this.budget = SLACK + 2; }
}
const _v = new Vector3(), _q = new Quaternion(), _f = new Vector3(), _l = new Vector3(), _r = new Vector3(), _h = new Vector3(), _w = new Vector3();

export class Party {
  readonly code: string; leader: Player; readonly members = new Set<Player>(); readonly invited = new Set<string>();
  constructor(code: string, leader: Player) { this.code = code; this.leader = leader; }
  sync(): void { for (const p of this.members) p.send({ t: 'party', code: this.code, leader: this.leader.profile.id, members: [...this.members].map((m) => ({ id: m.profile.id, name: m.profile.name, here: m.room !== null && m.room === p.room })) }); }
}

export class Room {
  readonly code: string; readonly hub: Hub; isPublic: boolean; phase: Phase = 'lobby'; map: MapId = 'yellow'; difficulty = 0; host: Player | null = null; readonly players = new Map<number, Player>(); game: Game | null = null; private levels: Partial<Record<PlaceId, LevelSim>> = {};
  private count = 0; private countAt = 0; private resultsUntil = 0; private dirty = true; private seq = 0; emptySince = 0; private readonly banned = new Set<string>(); /** Strikes of players who stepped out of the running expedition; 3 means they are out for good. */ private readonly strikes = new Map<string, number>(); private readonly buf = new ArrayBuffer(8 + MAX_PLAYERS * (POSE_BYTES + 1) + 4 * MON_BYTES);
  constructor(hub: Hub, code: string, pub: boolean) { this.hub = hub; this.code = code; this.isPublic = pub; void hub.o.level('lobby').then((l) => (this.levels.lobby = l)); }
  info(): RoomInfo { return { code: this.code, name: (this.host?.profile.name ?? 'Nobody') + '\u2019s troop', public: this.isPublic, phase: this.phase, map: this.map, difficulty: this.difficulty, hostPid: this.host?.pid ?? 0, count: this.players.size }; }
  cast(m: S2C, place?: PlaceId): void { for (const p of this.players.values()) if (!place || p.place === place) p.send(m); }
  touch(): void { this.dirty = true; }
  get full(): boolean { return this.players.size >= MAX_PLAYERS; }
  canJoin(p: Player): string { return this.banned.has(p.profile.id) ? 'You were removed from that lobby.' : this.full ? 'That lobby is full.' : ''; }

  add(p: Player): void {
    let pid = 1; while (this.players.has(pid)) pid++; p.pid = pid; p.room = this; p.place = 'lobby'; p.ready = false; p.status = 'lobby'; p.loaded = false; p.resetMotion(); this.players.set(pid, p); this.host ??= p; this.emptySince = 0;
    p.send({ t: 'joined', pid, room: this.info(), place: 'lobby', spawn: pid - 1 }); this.cast({ t: 'toast', msg: `${p.profile.name} joined`, kind: 'info' }); this.sync();
  }
  remove(p: Player, why = ''): void {
    if (!this.players.delete(p.pid)) return; this.game?.leave(p.pid); const pid = p.pid; p.room = null; p.pid = 0; if (why) p.send({ t: 'left', why }); if (this.host === p) this.host = [...this.players.values()][0] ?? null; this.cast({ t: 'gone', pid }); this.cast({ t: 'toast', msg: `${p.profile.name} left`, kind: 'info' }); if (!this.players.size) this.emptySince = this.hub.o.now(); if (this.phase === 'countdown') this.stopCountdown(); this.sync();
  }
  /** Somebody's connection dropped. Monsters lose interest, their hands open, and the seat waits. */
  park(p: Player): void { p.park(this.hub.o.now()); this.game?.away(p.pid); this.cast({ t: 'toast', msg: `${p.profile.name} lost connection`, kind: 'info' }); this.touch(); }
  resume(p: Player): void { p.away = 0; p.loaded = false; p.resetMotion(); if (this.game && p.place === this.map) this.game.away(p.pid); p.send({ t: 'joined', pid: p.pid, room: this.info(), place: p.place, spawn: (p.pid - 1) % MAX_PLAYERS }); p.party?.sync(); this.sync(); }
  sync(): void { this.dirty = false; this.cast({ t: 'room', room: this.info() }); this.cast({ t: 'players', players: [...this.players.values()].map((p) => this.row(p)) }); }
  private row(p: Player): PlayerInfo { const g = this.game?.players.get(p.pid), s = p.profile.stats; return { pid: p.pid, name: p.profile.name, level: levelOf(p.profile.xp), escapes: s.escapes, status: p.away ? 'away' : g && p.place !== 'lobby' ? (g.status === 'held' ? 'caught' : g.status === 'lost' ? 'lobby' : g.status) : p.ready ? 'ready' : 'lobby', ready: p.ready, host: this.host === p, party: p.party?.code ?? '', look: p.profile.look, ping: Math.round(p.ping), muted: p.silenced }; }

  // ---- match flow -----------------------------------------------------------------------------------------
  start(by: Player): void { if (this.host !== by) { by.toast('Only the lobby leader can start.', 'bad'); return; } if (this.phase !== 'lobby') return; const late = [...this.players.values()].filter((p) => !p.ready && p !== by); this.phase = 'countdown'; this.count = late.length ? 10 : 5; this.countAt = this.hub.o.now(); this.cast({ t: 'countdown', n: this.count }); void this.hub.o.level(this.map).then((l) => (this.levels[this.map] = l)); this.sync(); }
  stopCountdown(): void { if (this.phase !== 'countdown') return; this.phase = 'lobby'; this.cast({ t: 'countdown', n: -1 }); this.sync(); }
  private launch(): void {
    const sim = this.levels[this.map]; if (!sim) { this.count = 1; return; } this.phase = 'game'; this.strikes.clear(); const roster = [...this.players.values()]; for (const p of roster) { p.place = this.map; p.back = null; p.ready = false; p.loaded = false; p.resetMotion(); p.profile.stats.games++; }
    this.game = new Game(this.map, this.difficulty, sim, { send: (m, pid) => { if (m.t === 'tp' && pid) { this.players.get(pid)?.moved(m.pos); } if (pid) this.players.get(pid)?.send(m); else this.cast(m, this.map); if (m.t === 'caught' || m.t === 'freed' || m.t === 'escaped') this.touch(); if (m.t === 'caught') { const q = this.players.get(m.pid); if (q) q.profile.stats.caught++; } }, finished: (win, rows, tapes) => this.finish(win, rows, tapes), retire: (pid) => { const p = this.players.get(pid); if (p) { this.strikes.set(p.profile.id, 3); this.sendTo(p, 'lobby'); p.toast('Three times is enough. The lobby pulled you out.', 'bad'); } } }, (Math.random() * 2 ** 31) | 0, roster.map((p) => ({ pid: p.pid, name: p.profile.name })));
    for (const p of roster) p.send({ t: 'goto', place: this.map, spawn: (p.pid - 1) % 12 }); this.sync(); this.hub.log(`${this.code}: ${this.map} started with ${roster.length}`);
  }
  private finish(win: boolean, rows: ResultRow[], tapes: Map<number, string[]>): void {
    this.phase = 'results'; const secs = 14; this.resultsUntil = this.hub.o.now() + secs * 1000;
    for (const r of rows) { const p = this.players.get(r.pid); if (!p) continue; const f = p.profile, before = levelOf(f.xp); f.xp += r.xp; f.coins += r.coins; f.stats.rescues += r.rescues; if (r.escaped) f.stats.escapes++; for (const t of tapes.get(r.pid) ?? []) if (!f.tapes.includes(t)) f.tapes.push(t); this.hub.o.store.save(f); p.send({ t: 'profile', profile: f }); if (levelOf(f.xp) > before) p.toast(`Level ${levelOf(f.xp)}!`, 'good'); }
    this.cast({ t: 'results', win, rows, seconds: secs }); this.sync();
  }
  private home(): void { this.game = null; this.phase = 'lobby'; for (const p of this.players.values()) if (p.place !== 'lobby') this.sendTo(p, 'lobby'); this.sync(); }
  private sendTo(p: Player, place: PlaceId): void { p.place = place; p.back = null; p.ready = false; p.loaded = false; p.resetMotion(); p.send({ t: 'goto', place, spawn: (p.pid - 1) % 12 }); this.touch(); }

  handle(p: Player, m: C2S): void {
    const lead = this.host === p, g = p.place !== 'lobby' && p.loaded ? this.game : null;
    switch (m.t) {
      case 'loaded': if (m.place === p.place) { p.loaded = true; if (this.game && p.place === this.map) p.send({ t: 'game', game: this.game.info() }); if (p.back) { p.moved(p.back.pos); p.send({ t: 'tp', pos: p.back.pos, yaw: p.back.yaw, why: 'resume' }); p.back = null; } } break;
      case 'ready': p.ready = !!m.on; this.touch(); break;
      case 'map': if (lead && this.phase === 'lobby' && m.map in MAPS) { this.map = m.map; this.difficulty = Math.max(0, Math.min(2, m.difficulty | 0)); for (const q of this.players.values()) q.ready = false; this.touch(); } else if (!lead) p.toast('Only the lobby leader can pick the destination.', 'bad'); break;
      case 'start': this.start(p); break; case 'cancel': if (lead) this.stopCountdown(); break; case 'public': if (lead) { this.isPublic = !!m.on; this.touch(); } break;
      case 'kick': { const q = this.players.get(m.pid); if (lead && q && q !== p) { this.banned.add(q.profile.id); this.remove(q, 'The lobby leader removed you.'); this.hub.lonely(q); } break; }
      case 'host': { const q = this.players.get(m.pid); if (lead && q) { this.host = q; this.cast({ t: 'toast', msg: `${q.profile.name} is now the leader` }); this.touch(); } break; }
      case 'back': if (p.place !== 'lobby' && this.phase === 'game') { const q = this.game?.players.get(p.pid); if (q) this.strikes.set(p.profile.id, q.strikes); this.game?.leave(p.pid); this.sendTo(p, 'lobby'); } break;
      case 'follow': {
        if (p.place !== 'lobby' || this.phase !== 'game' || !this.game || this.game.over) break; const had = this.strikes.get(p.profile.id) ?? 0; if (had > 2) { p.toast('You have been caught three times. Wait here for the others.', 'bad'); break; }
        this.game.join(p.pid, p.profile.name, had); if (!this.strikes.has(p.profile.id)) p.profile.stats.games++; this.sendTo(p, this.map); this.cast({ t: 'toast', msg: `${p.profile.name} is on the way`, kind: 'info' }, this.map); break;
      }
      case 'grab': g?.take(p.pid, m.id | 0, m.hand ? 1 : 0); break; case 'drop': if (vec(m.pos) && vec(m.vel)) g?.drop(p.pid, m.id | 0, m.pos, m.vel); break; case 'use': g?.use(p.pid, String(m.id), Number(m.v) || 0); break; case 'hit': g?.hit(p.pid, m.mon | 0, Number(m.speed) || 0); break;
      case 'noise': if (g && vec(m.pos) && Math.hypot(m.pos[0] - p.pose.head[0], m.pos[1] - p.pose.head[1], m.pos[2] - p.pose.head[2]) < 2.5) g.noise(_v.set(...m.pos), Math.min(0.75, Math.max(0, Number(m.loud) || 0)), p.pid, 'slap'); break;
      case 'emote': if (/^[a-z]{1,12}$/.test(m.k)) this.cast({ t: 'emote', pid: p.pid, k: m.k }, p.place); break;
      default:
    }
  }
  pose(p: Player, dv: DataView): void {
    if (!p.loaded || dv.byteLength < 1 + POSE_BYTES) return; const n = readPose(dv, 1, _pose); if (!this.hub.o.trust && !p.accept(n, this.hub.o.now(), this.levels[p.place] ?? null)) return; readPose(dv, 1, p.pose);
    if (this.game && p.place === this.map) this.game.pose(p.pid, _h.set(...n.head), _f.set(0, 0, -1).applyQuaternion(_q.set(...n.hq)), _w.set(...n.vel), _l.set(...n.lp), _r.set(...n.rp), p.silenced ? 0 : n.voice, (n.flags & Flag.Torch) !== 0);
  }
  /** Relay a voice frame to people in earshot. Walls don't matter here; the listener's mixer muffles them. */
  voice(p: Player, b: ArrayBuffer): void {
    if (p.silenced || !p.hasPose || b.byteLength > 420) return; const out = new Uint8Array(b.byteLength + 1); out[0] = Bin.VoiceDown; out[1] = p.pid; out.set(new Uint8Array(b, 1), 2);
    for (const q of this.players.values()) if (q !== p && q.place === p.place && q.hasPose && !q.mutes.has(p.profile.id)) { const d = Math.hypot(q.pose.head[0] - p.pose.head[0], q.pose.head[1] - p.pose.head[1], q.pose.head[2] - p.pose.head[2]); if (d < 26) q.conn.bin(out.buffer); }
  }

  tick(dt: number): void {
    const now = this.hub.o.now(); if (this.phase === 'countdown' && now - this.countAt >= 1000) { this.countAt += 1000; this.count--; if (this.count <= 0) this.launch(); else this.cast({ t: 'countdown', n: this.count }); }
    if (this.game && this.phase === 'game') this.game.tick(dt); if (this.phase === 'results' && now >= this.resultsUntil) this.home(); if (this.dirty) this.sync(); this.snapshot(now);
  }
  private snapshot(now: number): void {
    this.seq++; const places = new Set([...this.players.values()].map((p) => p.place));
    for (const place of places) { const ps = [...this.players.values()].filter((p) => p.place === place && p.hasPose && p.loaded), d = new DataView(this.buf); d.setUint8(0, Bin.Snapshot); d.setUint32(1, now >>> 0, true); d.setUint8(5, ps.length); let o = 6; for (const p of ps) { d.setUint8(o, p.pid); writePose(d, o + 1, p.pose); o += 1 + POSE_BYTES; } const ms = this.game && place === this.map && this.phase === 'game' ? this.game.monsters : []; d.setUint8(o++, ms.length); for (const m of ms) { writeMon(d, o, m.net()); o += MON_BYTES; } const b = this.buf.slice(0, o); for (const p of this.players.values()) if (p.place === place) p.conn.bin(b); }
  }
}
const _pose = newPose();
const vec = (v: unknown): v is V3 => Array.isArray(v) && v.length === 3 && v.every((x) => typeof x === 'number' && Number.isFinite(x) && Math.abs(x) < 1e4);

/** Every connected player, lobby and party on this server. */
export class Hub {
  readonly o: HubOptions; readonly players = new Set<Player>(); readonly rooms = new Map<string, Room>(); private readonly parties = new Map<string, Party>();
  constructor(o: HubOptions) { this.o = o; }
  log(s: string): void { this.o.log?.(s); }
  private code(n: number, used: Map<string, unknown>): string { for (;;) { let c = ''; for (let i = 0; i < n; i++) c += CODE[(Math.random() * CODE.length) | 0]; if (!used.has(c) && !BAD.test(c)) return c; } }

  connect(conn: Conn): { message(m: C2S): void; binary(b: ArrayBuffer): void; /** `clean`: they meant to go, so the seat isn't kept. */ closed(clean?: boolean): void } {
    let p: Player | null = null;
    return {
      message: (m) => {
        if (!m || typeof m !== 'object' || typeof m.t !== 'string' || (p && p.conn !== conn)) return;
        if (!p) { if (m.t !== 'hello') return; if (m.v !== PROTOCOL) { conn.send({ t: 'error', code: 'version', msg: 'Please reload to get the latest version.' }); conn.close(); return; } const token = String(m.token ?? ''); if (!/^[a-zA-Z0-9_-]{16,64}$/.test(token)) { conn.send({ t: 'error', code: 'token', msg: 'Bad sign-in token.' }); conn.close(); return; }
          const id = this.o.store.load(token, cleanName(m.name)).id, old = [...this.players].find((q) => q.profile.id === id); if (old && old.room && (old.away || m.again)) { const was = old.conn; old.conn = conn; p = old; was.close(); p.send({ t: 'welcome', profile: p.profile, now: this.o.now(), online: this.players.size, resumed: true }); old.room.resume(p); return; }
          const f = this.o.store.load(token, cleanName(m.name)); f.look = sanitizeLook(f.look, f.owned); for (const q of this.players) if (q.profile.id === f.id) { q.send({ t: 'left', why: 'You signed in somewhere else.' }); this.drop(q); q.conn.close(); } p = new Player(conn, f); this.players.add(p); p.send({ t: 'welcome', profile: f, now: this.o.now(), online: this.players.size }); return; }
        if (!p.allow(this.o.now())) return; try { this.handle(p, m); } catch (e) { this.log(`error handling ${m.t}: ${(e as Error).stack}`); }
      },
      binary: (b) => { if (!p?.room || p.conn !== conn || b.byteLength < 2) return; const d = new DataView(b), k = d.getUint8(0); if (k === Bin.Pose) p.room.pose(p, d); else if (k === Bin.VoiceUp) p.room.voice(p, b); },
      closed: (clean = true) => { const q = p; p = null; if (!q || q.conn !== conn) return; if (clean || !q.room) this.drop(q); else q.room.park(q); },
    };
  }
  private drop(p: Player): void { this.players.delete(p); this.leaveParty(p); p.room?.remove(p); this.o.store.save(p.profile); }
  private create(pub: boolean): Room { const c = this.code(4, this.rooms), r = new Room(this, c, pub); this.rooms.set(c, r); this.log(`lobby ${c} opened`); return r; }
  /** Move a player and, when they lead a party, everyone in it. */
  private move(p: Player, r: Room): void {
    const why = r.canJoin(p); if (why) { p.send({ t: 'error', code: 'join', msg: why }); return; } if (p.room !== r) { p.room?.remove(p); r.add(p); }
    if (p.party?.leader === p) for (const q of p.party.members) if (q !== p && q.room !== r) { if (r.canJoin(q)) { q.toast('Your party moved to a lobby that is full.', 'bad'); continue; } q.room?.remove(q); r.add(q); } p.party?.sync();
  }
  lonely(p: Player): void { this.move(p, this.create(false)); }
  private quick(p: Player): void { const need = p.party?.leader === p ? p.party.members.size : 1; const open = [...this.rooms.values()].filter((r) => r.isPublic && r !== p.room && r.phase === 'lobby' && MAX_PLAYERS - r.players.size >= need && !r.canJoin(p) && r.players.size > 0).sort((a, b) => b.players.size - a.players.size); this.move(p, open[0] ?? this.create(true)); }

  private handle(p: Player, m: C2S): void {
    const f = p.profile;
    switch (m.t) {
      case 'quick': this.quick(p); break; case 'create': this.move(p, this.create(!!m.public)); break; case 'join': { const r = this.rooms.get(String(m.code).toUpperCase().trim()); if (r) this.move(p, r); else p.send({ t: 'error', code: 'join', msg: 'No lobby has that code.' }); break; }
      case 'rooms': p.send({ t: 'rooms', rooms: [...this.rooms.values()].filter((r) => r.isPublic && r.players.size).map((r) => r.info()).sort((a, b) => b.count - a.count).slice(0, 20) }); break;
      case 'leave': if (p.room) { p.room.remove(p, 'left'); this.lonely(p); } break;
      case 'name': f.name = cleanName(m.name); this.o.store.save(f); p.send({ t: 'profile', profile: f }); p.room?.touch(); break;
      case 'ping': p.ping = Math.max(0, Math.min(999, (p.ping * 3 + (Number(m.rtt) || 0)) / 4)); p.send({ t: 'pong', at: m.at, now: this.o.now() }); break;
      case 'mute': { const q = p.room?.players.get(m.pid); if (q) { if (m.on) p.mutes.add(q.profile.id); else p.mutes.delete(q.profile.id); } break; }
      case 'report': this.report(p, m.pid, m.reason); break;
      case 'buy': { const c = cosmetic(m.id), i = /^fur(\d+)$/.exec(m.id), fur = i ? FURS[+i[1]!] : undefined, price = c?.price ?? fur?.price; if (price === undefined || f.owned.includes(m.id)) break; if (c && levelOf(f.xp) < c.level) { p.toast(`Needs level ${c.level}.`, 'bad'); break; } if (f.coins < price) { p.toast('Not enough amber.', 'bad'); break; } f.coins -= price; f.owned.push(m.id); if (c) f.look = { ...f.look, [c.slot]: c.id }; else if (i) f.look = { ...f.look, fur: +i[1]! }; this.o.store.save(f); p.send({ t: 'profile', profile: f }); p.toast(`${c?.name ?? fur!.name} is yours`, 'good'); p.room?.touch(); break; }
      case 'equip': if (['fur', 'hat', 'face', 'neck', 'back'].includes(m.slot)) { f.look = sanitizeLook({ ...f.look, [m.slot]: m.id } as Partial<Look>, f.owned); this.o.store.save(f); p.send({ t: 'profile', profile: f }); p.room?.touch(); } break;
      case 'egg': if (['gnome', 'cat', 'bananas', 'tv', 'orb0', 'orb1', 'orb2', 'orb3'].includes(m.id) && !f.eggs.includes(m.id)) { f.eggs.push(m.id); f.coins += 25; if (f.eggs.length === 8) f.coins += 200; this.o.store.save(f); p.send({ t: 'profile', profile: f }); p.toast(f.eggs.length === 8 ? 'Every secret found. +225 amber' : `Secret ${f.eggs.length} of 8. +25 amber`, 'good'); } break;
      case 'party.new': if (!p.party) this.party(p); break;
      case 'party.invite': { const q = p.room?.players.get(m.pid); if (!q || q === p) break; const y = p.party ?? this.party(p); if (y.members.size >= MAX_PLAYERS) break; y.invited.add(q.profile.id); q.send({ t: 'invited', code: y.code, from: f.name }); p.toast(`Invited ${q.profile.name}`, 'good'); break; }
      case 'party.join': { const y = this.parties.get(String(m.code).toUpperCase().trim()); if (!y || y.members.size >= MAX_PLAYERS) { p.send({ t: 'error', code: 'party', msg: 'No party has that code.' }); break; } if (p.party === y) break; this.leaveParty(p); y.members.add(p); p.party = y; for (const q of y.members) if (q !== p) q.toast(`${f.name} joined your party`, 'good'); const r = y.leader.room; if (r && r !== p.room) { const why = r.canJoin(p); if (why) p.toast(why, 'bad'); else { p.room?.remove(p); r.add(p); } } y.sync(); p.room?.touch(); break; }
      case 'party.leave': this.leaveParty(p); p.send({ t: 'party', code: '', leader: '', members: [] }); p.room?.touch(); break;
      case 'party.kick': if (p.party?.leader === p) for (const q of p.party.members) if (q.profile.id === m.id && q !== p) { this.leaveParty(q); q.send({ t: 'party', code: '', leader: '', members: [] }); q.toast('You were removed from the party.', 'bad'); } break;
      default: p.room?.handle(p, m);
    }
  }
  private party(p: Player): Party { const c = this.code(5, this.parties), y = new Party(c, p); y.members.add(p); p.party = y; this.parties.set(c, y); y.sync(); p.room?.touch(); return y; }
  private leaveParty(p: Player): void { const y = p.party; if (!y) return; p.party = null; y.members.delete(p); if (!y.members.size) { this.parties.delete(y.code); return; } if (y.leader === p) y.leader = [...y.members][0]!; y.sync(); }
  private report(p: Player, pid: number, reason: string): void {
    const q = p.room?.players.get(pid); if (!q || q === p || !(reason in REPORT_REASONS)) return; const now = this.o.now(); p.reports = p.reports.filter((t) => now - t < 600000); if (p.reported.has(q.profile.id)) { p.toast('You already reported this player. Thank you.', 'info'); return; } if (p.reports.length >= 6) { p.toast('Too many reports in a short time.', 'bad'); return; }
    p.reports.push(now); p.reported.add(q.profile.id); this.o.store.report({ at: now, reason, room: p.room!.code, place: p.place, from: p.profile.id, fromName: p.profile.name, target: q.profile.id, targetName: q.profile.name }); p.mutes.add(q.profile.id); p.send({ t: 'reported', pid }); this.log(`report: ${reason} in ${p.room!.code}`);
    if (reason === 'voice') { const n = [...p.room!.players.values()].filter((o) => o.reported.has(q.profile.id)).length; if (n >= 3 && n * 2 >= p.room!.players.size - 1) { q.silenced = true; q.toast('Your microphone was switched off after several reports.', 'bad'); p.room!.touch(); } }
  }
  tick(dt: number): void { const now = this.o.now(); for (const p of this.players) if (p.away && now - p.away > (p.place === 'lobby' ? HOLD.lobby : HOLD.game)) this.drop(p); for (const r of this.rooms.values()) { if (r.players.size) r.tick(dt); else if (r.emptySince && now - r.emptySince > 20000) { this.rooms.delete(r.code); this.log(`lobby ${r.code} closed`); } } }
}
export const newProfile = (id: string, name: string): Profile => ({ id, name, xp: 0, coins: 120, owned: [], look: sanitizeLook({ fur: (Math.random() * 4) | 0 }, []), tapes: [], eggs: [], stats: { games: 0, escapes: 0, rescues: 0, caught: 0 } });
