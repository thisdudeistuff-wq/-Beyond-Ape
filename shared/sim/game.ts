import { Vector3 } from 'three';
import type { Marker } from '../level/format.ts';
import { Hit } from '../physics/collision.ts';
import type { Entity, GameInfo, ItemState, MapId, Objective, ResultRow, S2C, V3 } from '../net/protocol.ts';
import { MAPS } from '../net/protocol.ts';
import { TAPES } from './catalog.ts';
import { Bather, Hark, KIND, Lank, Monster, MS, type MonWorld, type Noise, type Prey } from './monsters.ts';
import { rng, type LevelSim } from './nav.ts';

export interface GamePlayer { pid: number; /** Connection dropped; not to be hunted. */ gone: boolean; name: string; prey: Prey; hands: [Vector3, Vector3]; status: 'alive' | 'caught' | 'held' | 'escaped' | 'lost'; strikes: number; heldBy: Monster | null; heldAt: number; cagedAt: number; shards: number; rescues: number; tapes: string[]; scald: number }
export interface GameHost {
  /** pid 0 sends to everyone in the game. */
  send(m: S2C, pid?: number): void;
  finished(win: boolean, rows: ResultRow[], tapes: Map<number, string[]>): void;
  /** A player is out of the expedition and goes back to the lobby early. */
  retire(pid: number): void;
}
const v3 = (v: Vector3): V3 => [Math.round(v.x * 1000) / 1000, Math.round(v.y * 1000) / 1000, Math.round(v.z * 1000) / 1000];
const near = (a: Vector3, p: readonly number[], r: number): boolean => (a.x - p[0]!) ** 2 + (a.y - p[1]!) ** 2 + (a.z - p[2]!) ** 2 < r * r;
const NEED: Record<MapId, ItemState['kind']> = { yellow: 'fuse', pipes: 'canister', baths: 'idol' };

/** One expedition: objectives, items, monsters, scares and scoring. Runs at the room's tick rate on the server (or locally when offline). */
export class Game implements MonWorld {
  readonly map: MapId; readonly difficulty: number; readonly sim: LevelSim; readonly rand: () => number;
  readonly players = new Map<number, GamePlayer>(); readonly ents = new Map<string, Entity>(); readonly items: ItemState[] = []; readonly monsters: Monster[] = [];
  time = 0; over = false; prey: Prey[] = []; readonly limit: number; objective: Objective = { title: '', hint: '', done: 0, total: 0, stage: 0 };
  private readonly power = new Float32Array(24).fill(1); private readonly host: GameHost; private readonly noises: Noise[] = []; private readonly later: { at: number; f: () => void }[] = [];
  private stage = 0; private code = ''; private typed = ''; private order: number[] = []; private turned = 0; private levers = new Map<string, number>(); private seq: number[] = []; private seqAt = 0; private round = 0; private playing = 0; private liftAt = 0; private leaveAt = 0; private doorOpen = false; private nextScare = 18; private tension = 0; private lastCaught = -99; private scares = 0;
  private readonly start: number;

  constructor(map: MapId, difficulty: number, sim: LevelSim, host: GameHost, seed: number, roster: { pid: number; name: string }[]) {
    this.map = map; this.difficulty = difficulty; this.sim = sim; this.host = host; this.rand = rng(seed); this.limit = MAPS[map].minutes * 60; this.start = roster.length;
    for (const p of roster) this.join(p.pid, p.name);
    const M = sim.data.head.markers, all = (k: string): Marker[] => M[k] ?? [];
    for (const [id, z] of Object.entries(sim.data.head.zones)) if (z.dark) this.power[+id] = map === 'yellow' ? 0.03 : 0.06;
    const put = (id: string, kind: string, m: Marker, state = 0, data?: Record<string, unknown>): Entity => { const e: Entity = { id, kind, pos: m.pos, yaw: m.yaw, state, ...(data ? { data } : {}) }; this.ents.set(id, e); return e; };
    put('cage', 'cage', all('cage')[0]!); put('exit', 'exit', all('exit')[0]!);
    all('shard').forEach((m, i) => put('shard:' + i, 'shard', m));
    const ids = Object.keys(TAPES).filter((k) => k[0] === map[0]); this.pick(all('tape'), ids.length).forEach((m, i) => put('tape:' + ids[i], 'tape', m, 0, { tape: ids[i] }));
    const need = NEED[map], want = 3, spots = map === 'baths' ? [all('item')[0]!, ...this.pick(all('item').slice(1), want - 1)] : this.spread(all('item'), want);
    for (const m of spots) this.items.push({ id: this.items.length, kind: need, state: 'rest', pos: [...m.pos] as V3, yaw: m.yaw, by: 0, hand: 0 });
    for (let i = 0; i < 6; i++) { const p = sim.spot(this.rand, null, 0, 0); if (p) this.items.push({ id: this.items.length, kind: 'bottle', state: 'rest', pos: v3(p), yaw: this.rand() * 6, by: 0, hand: 0 }); }
    if (map === 'yellow') {
      put('breaker', 'breaker', all('breaker')[0]!, 0, { filled: 0 }); put('keypad', 'keypad', all('keypad')[0]!, 0, { n: 0 });
      this.code = Array.from({ length: 4 }, () => String(1 + ((this.rand() * 9) | 0))).join(''); this.spread(all('digit'), 4).forEach((m, i) => put('digit:' + i, 'digit', m, 0, { v: this.code[i], i }));
    } else if (map === 'pipes') {
      this.order = this.shuffle([0, 1, 2, 3]); put('board', 'board', all('board')[0]!, 0, { order: this.order });
      all('valve').forEach((m, i) => put('valve:' + i, 'valve', m, 0, { color: m['color'], turn: 0 })); all('lever').forEach((m, i) => put('lever:' + i, 'lever', m)); all('socket').forEach((m, i) => put('socket:' + i, 'socket', m)); all('steam').forEach((m, i) => put('steam:' + i, 'steam', m, 1));
    } else { all('socket').forEach((m, i) => put('socket:' + i, 'socket', m)); all('pad').forEach((m, i) => put('pad:' + i, 'pad', m)); }
    this.goal();
  }
  private shuffle<T>(a: T[]): T[] { const b = [...a]; for (let i = b.length - 1; i > 0; i--) { const j = (this.rand() * (i + 1)) | 0; [b[i], b[j]] = [b[j]!, b[i]!]; } return b; }
  private pick<T>(a: T[], n: number): T[] { return this.shuffle(a).slice(0, n); }
  /** Pick markers far from each other so the group has a reason to split up. */
  private spread(a: Marker[], n: number): Marker[] { const s = this.shuffle(a), out = [s.pop()!]; while (out.length < n && s.length) { let b = 0, bd = -1; s.forEach((m, i) => { const d = Math.min(...out.map((o) => Math.hypot(o.pos[0] - m.pos[0], o.pos[2] - m.pos[2]))) * (0.7 + this.rand() * 0.6); if (d > bd) { bd = d; b = i; } }); out.push(s.splice(b, 1)[0]!); } return out; }

  join(pid: number, name: string, strikes = 0): void {
    const prey: Prey = { pid, head: new Vector3(0, -50, 0), fwd: new Vector3(0, 0, -1), vel: new Vector3(), free: false, voice: 0, torch: false, seenBy: 0, zone: 0, lastMoved: 0 };
    this.players.set(pid, { pid, name, gone: false, prey, hands: [new Vector3(), new Vector3()], status: 'alive', strikes, heldBy: null, heldAt: 0, cagedAt: 0, shards: 0, rescues: 0, tapes: [], scald: 0 }); this.prey = [...this.players.values()].map((p) => p.prey);
  }
  /** Their connection dropped or just came back: nothing hunts them until they send a pose again. */
  away(pid: number): void { for (const i of this.items) if (i.state === 'held' && i.by === pid) this.drop(pid, i.id, null, null); const p = this.players.get(pid); if (p) { p.gone = true; p.prey.free = false; p.prey.voice = 0; } }
  leave(pid: number): void { for (const i of this.items) if (i.state === 'held' && i.by === pid) this.drop(pid, i.id, null, null); for (const m of this.monsters) if (m.victim === pid) m.victim = 0; this.players.delete(pid); this.prey = [...this.players.values()].map((p) => p.prey); this.verdict(); }
  info(): GameInfo { return { map: this.map, difficulty: this.difficulty, elapsed: this.time, limit: this.limit, entities: [...this.ents.values()], items: this.items, objective: this.objective, power: [...this.power] }; }
  pose(pid: number, head: Vector3, fwd: Vector3, vel: Vector3, l: Vector3, r: Vector3, voice: number, torch: boolean): void { const p = this.players.get(pid); if (!p) return; p.gone = false; const q = p.prey; q.head.copy(head); q.fwd.copy(fwd); q.vel.copy(vel); q.voice = voice; q.torch = torch; q.zone = this.sim.data.zoneAt(head.x, head.z); q.free = p.status === 'alive'; p.hands[0].copy(l); p.hands[1].copy(r); if (voice > 0.12 && q.free) this.noise(head, 0.18 + voice * 0.55, pid, 'voice'); }

  // ---- MonWorld -------------------------------------------------------------------------------------------
  lit(z: number): number { return this.power[z] ?? 1; }
  fx(k: string, pos: Vector3, extra?: { n?: number; pid?: number }): void { this.host.send({ t: 'fx', k, pos: v3(pos), ...extra }); }
  steamNear(p: Vector3): boolean { for (const e of this.ents.values()) if (e.kind === 'steam' && e.state === 1 && near(p, e.pos, 6)) return true; return false; }
  grab(m: Monster, pid: number): void { const p = this.players.get(pid); if (!p || p.status !== 'alive') return; p.status = 'held'; p.prey.free = false; p.heldBy = m; p.heldAt = this.time; for (const i of this.items) if (i.state === 'held' && i.by === pid) this.drop(pid, i.id, null, null); this.host.send({ t: 'fx', k: 'grab', pid, n: m.id, pos: v3(m.pos) }); this.lastCaught = this.time; }

  noise(pos: Vector3, loud: number, pid: number, kind: Noise['kind']): void { const last = this.noises.at(-1); if (last && last.pid === pid && last.kind === kind && this.time - last.at < 0.12 && last.loud >= loud) return; this.noises.push({ pos: pos.clone(), loud: Math.min(loud, 1.4), at: this.time, pid, kind }); }
  private set(id: string, state: number, data?: Record<string, unknown>): void { const e = this.ents.get(id); if (!e) return; e.state = state; if (data) e.data = { ...e.data, ...data }; this.host.send({ t: 'ent', e }); }
  private zonePower(z: number, v: number): void { this.power[z] = v; this.host.send({ t: 'power', zone: z, v }); }
  private after(s: number, f: () => void): void { this.later.push({ at: this.time + s, f }); }
  private item(i: ItemState): void { this.host.send({ t: 'item', i }); }

  // ---- player actions -------------------------------------------------------------------------------------
  take(pid: number, id: number, hand: 0 | 1): void { const p = this.players.get(pid), i = this.items[id]; if (!p || p.status !== 'alive' || !i || i.state === 'held' || i.state === 'used') return; const at = i.state === 'air' && this.time < (i.at ?? 0) ? p.hands[hand] : new Vector3(...i.pos); if (p.hands[hand].distanceTo(at) > 0.8) return; if (this.items.some((q) => q.state === 'held' && q.by === pid && q.hand === hand)) return; i.state = 'held'; i.by = pid; i.hand = hand; this.item(i); }
  drop(pid: number, id: number, pos: V3 | null, vel: V3 | null): void {
    const p = this.players.get(pid), i = this.items[id]; if (!i || i.state !== 'held' || i.by !== pid) return; const at = p ? p.hands[i.hand as 0 | 1].clone() : new Vector3(...i.pos); if (pos && at.distanceTo(new Vector3(...pos)) < 1.2) at.set(...pos); const v = new Vector3(...(vel ?? [0, 0, 0])); if (v.length() > 14) v.setLength(14);
    for (const e of this.ents.values()) if ((e.kind === 'socket' || e.kind === 'breaker') && i.kind === NEED[this.map] && near(at, e.pos, 0.55) && this.insert(e, i, p ?? null)) return;
    const { land, t, speed } = throwPath(this.sim, at, v); i.state = 'air'; i.by = 0; i.pos = v3(land); i.land = v3(at); i.vel = v3(v); i.at = this.time + t; i.yaw = this.rand() * 6; this.item(i);
    this.after(t, () => { if (i.state !== 'air') return; i.state = 'rest'; const loud = Math.min(1.1, speed * 0.11 * (i.kind === 'bottle' ? 1.7 : 1)); if (loud > 0.12) this.noise(land, loud, 0, 'item'); if (i.kind === 'bottle' && speed > 4.5) { i.state = 'used'; this.host.send({ t: 'fx', k: 'shatter', pos: v3(land) }); this.item(i); this.after(70, () => { const q = this.sim.spot(this.rand, null, 0, 0); if (q) { i.state = 'rest'; i.pos = v3(q); this.item(i); } }); } else this.host.send({ t: 'fx', k: 'clunk', pos: v3(land), n: Math.round(speed * 10) }); });
  }
  private insert(e: Entity, i: ItemState, p: GamePlayer | null): boolean {
    if (e.kind === 'breaker') { const n = Number(e.data?.['filled'] ?? 0); if (n >= 3 || this.stage !== 0) return false; this.set(e.id, 0, { filled: n + 1 }); } else { if (e.state !== 0 || this.stage !== (this.map === 'pipes' ? 1 : 0)) return false; this.set(e.id, 1); }
    i.state = 'used'; i.by = 0; this.item(i); this.host.send({ t: 'fx', k: 'insert', pos: e.pos }); void p; const done = this.items.filter((q) => q.kind === NEED[this.map] && q.state === 'used').length; this.anger(0.08);
    if (done >= 3) { if (this.map === 'baths') { this.advance(1); this.after(2.5, () => this.newRound()); } else if (this.map === 'pipes') this.advance(2); else this.host.send({ t: 'fx', k: 'ready', pos: e.pos }); } this.goal(); return true;
  }
  use(pid: number, id: string, v = 0): void {
    const p = this.players.get(pid), e = this.ents.get(id); if (!p || !e || p.status !== 'alive') return; const close = (r: number): boolean => near(p.hands[0], e.pos, r) || near(p.hands[1], e.pos, r) || near(p.prey.head, e.pos, r);
    switch (e.kind) {
      case 'shard': if (e.state === 0 && close(0.8)) { p.shards++; this.set(id, 1, { by: pid }); } break;
      case 'tape': if (e.state === 0 && close(1.0)) { const k = String(e.data?.['tape']); for (const q of this.players.values()) q.tapes.push(k); this.set(id, 1, { by: pid }); } break;
      case 'cage': { if (!close(1.9)) break; const inside = [...this.players.values()].filter((q) => q.status === 'caught'); if (!inside.length) break; for (const q of inside) this.release(q, pid); p.rescues += inside.length; this.set('cage', 1); this.after(6, () => this.set('cage', 0)); this.noise(new Vector3(...e.pos), 0.8, pid, 'machine'); break; }
      case 'breaker': if (this.stage === 0 && Number(e.data?.['filled']) >= 3 && close(1.0)) { this.set(id, 1); this.noise(new Vector3(...e.pos), 1.2, 0, 'machine'); this.advance(1); this.host.send({ t: 'fx', k: 'powerup' }); let k = 0; for (const [z, d] of Object.entries(this.sim.data.head.zones)) if (d.dark) this.after(0.8 + k++ * 0.4, () => this.zonePower(+z, 1)); } break;
      case 'keypad': { if (this.stage !== 1 || !close(1.1) || !(v >= 0 && v <= 9)) break; this.typed += String(v | 0); this.set(id, 0, { n: this.typed.length }); this.host.send({ t: 'fx', k: 'key', pos: e.pos, n: v | 0 }); if (this.typed.length < 4) break;
        if (this.typed === this.code) { this.set(id, 2, { n: 4 }); this.advance(2); this.callLift(38 + this.difficulty * 8); } else { this.set(id, 1, { n: 0 }); this.host.send({ t: 'fx', k: 'denied', pos: e.pos }); this.noise(new Vector3(...e.pos), 1.2, 0, 'machine'); this.anger(0.1); this.after(1.2, () => this.set(id, 0, { n: 0 })); } this.typed = ''; break; }
      case 'valve': { if (this.stage !== 0 || e.state !== 0 || !close(1.1)) break; const turn = Math.min(1, Number(e.data?.['turn'] ?? 0) + Math.min(0.12, Math.max(0, v))); e.data = { ...e.data, turn }; if (this.time - this.turned > 0.1 || turn >= 1) { this.turned = this.time; this.host.send({ t: 'ent', e }); this.noise(new Vector3(...e.pos), 0.3, pid, 'machine'); } if (turn < 1) break;
        const n = [...this.ents.values()].filter((q) => q.kind === 'valve' && q.state === 1).length; if (this.order[n] === e.data['color']) { this.set(id, 1); this.host.send({ t: 'fx', k: 'valve', pos: e.pos, n: n + 1 }); if (n === 3) { for (const s of this.ents.values()) if (s.kind === 'steam') this.set(s.id, 0); this.advance(1); } this.goal(); }
        else { this.host.send({ t: 'fx', k: 'burst', pos: e.pos }); this.noise(new Vector3(...e.pos), 1.4, 0, 'machine'); this.anger(0.12); for (const q of this.ents.values()) if (q.kind === 'valve') this.set(q.id, 0, { turn: 0 }); this.goal(); } break; }
      case 'lever': { if (this.stage !== 2 || !close(1.1) || e.state === 1) break; this.set(id, 1); this.levers.set(id, this.time); this.host.send({ t: 'fx', k: 'lever', pos: e.pos }); this.noise(new Vector3(...e.pos), 0.6, pid, 'machine'); const hold = this.active().length > 1 ? 3 : 16;
        if (this.levers.size >= 2) { this.levers.clear(); this.advance(3); this.host.send({ t: 'fx', k: 'powerup' }); for (const [z, d] of Object.entries(this.sim.data.head.zones)) if (d.dark) this.zonePower(+z, 1); this.callLift(32 + this.difficulty * 8); } else this.after(hold, () => { if (this.stage === 2 && this.levers.delete(id)) { this.set(id, 0); this.host.send({ t: 'fx', k: 'release', pos: e.pos }); } }); break; }
      case 'pad': { if (this.stage !== 1 || this.playing > this.time || !this.seq.length) break; const k = Number(id.split(':')[1]); if (!close(1.3)) break; this.host.send({ t: 'fx', k: 'tone', pos: e.pos, n: k }); this.noise(new Vector3(...e.pos), 0.2, pid, 'machine');
        if (this.seq[this.seqAt] !== k) { this.host.send({ t: 'fx', k: 'denied', pos: e.pos }); this.anger(0.1); this.seq = []; this.after(1.6, () => this.play(this.round)); break; }
        if (++this.seqAt >= this.seq.length) { this.seq = []; this.host.send({ t: 'fx', k: 'chime', pos: e.pos, n: this.round + 1 }); this.round++; this.goal(); if (this.round >= 3) { this.advance(2); this.callLift(24 + this.difficulty * 6); this.host.send({ t: 'fx', k: 'drain', pos: [32, 0, 54] }); } else this.after(1.8, () => this.newRound()); } break; }
      default:
    }
  }
  /** A slap landed on a monster. Knocks it off whoever it is holding. */
  hit(pid: number, mon: number, speed: number): void { const p = this.players.get(pid), m = this.monsters[mon]; if (!p || !m || p.status !== 'alive' || speed < 2.2) return; const c = new Vector3(m.pos.x, m.pos.y + m.height * 0.5, m.pos.z); if (Math.min(p.hands[0].distanceTo(c), p.hands[1].distanceTo(c)) > m.height * 0.5 + 0.7) return; this.fx('smack', c); if (!m.victim) return; const v = this.players.get(m.victim); m.stun(); if (v && v.status === 'held') { v.status = 'alive'; v.heldBy = null; p.rescues++; this.host.send({ t: 'freed', pid: v.pid, by: pid }); } }
  private release(q: GamePlayer, by: number): void { q.status = 'alive'; q.prey.free = true; this.host.send({ t: 'freed', pid: q.pid, by }); }

  // ---- objectives -----------------------------------------------------------------------------------------
  private active(): GamePlayer[] { return [...this.players.values()].filter((p) => p.status === 'alive' || p.status === 'held' || p.status === 'caught'); }
  private anger(d: number): void { for (const m of this.monsters) m.anger = Math.min(1, m.anger + d); }
  private advance(s: number): void { this.stage = s; this.anger(0.15); this.goal(); }
  private goal(): void {
    const used = this.items.filter((q) => q.kind === NEED[this.map] && q.state === 'used').length, st = this.stage, o = (title: string, hint: string, done: number, total: number): Objective => ({ title, hint, done, total, stage: st }); const lift = this.doorOpen ? o('Get in the lift', 'It will not wait for long.', 0, 0) : o('Survive until the lift arrives', 'Everything heard that.', 0, 0);
    if (this.map === 'yellow') this.objective = st === 0 ? (used < 3 ? o('Find the missing fuses', 'The breaker is by the service lobby. The Dim Wing has no power.', used, 3) : o('Throw the breaker', 'All three fuses are in.', 3, 3)) : st === 1 ? o('Find the four numbers', 'Someone wrote the lift code on the walls. Tally marks give the order.', [...this.ents.values()].filter((e) => e.kind === 'digit' && e.state === 1).length, 4) : lift;
    else if (this.map === 'pipes') this.objective = st === 0 ? o('Bleed the four valves in order', 'The control room board shows the order. Wrong order, loud steam.', [...this.ents.values()].filter((e) => e.kind === 'valve' && e.state === 1).length, 4) : st === 1 ? o('Fuel the generators', 'Carry a canister to each socket in the Generator Hall.', used, 3) : st === 2 ? o('Pull both levers together', 'They slip back if nobody pulls the other one.', this.levers.size, 2) : lift;
    else this.objective = st === 0 ? o('Return the idols to their altars', 'The Rotunda has three empty altars. One idol sank.', used, 3) : st === 1 ? o('Sing back the floor', 'Listen, then press the same tiles.', this.round, 3) : lift;
    this.host.send({ t: 'objective', o: this.objective });
  }
  private newRound(): void { const n = 3 + this.round + (this.difficulty > 1 ? 1 : 0); this.seq = Array.from({ length: n }, () => (this.rand() * 4) | 0); this.play(this.round); }
  private play(r: number): void { if (!this.seq.length) { this.newRound(); return; } void r; this.seqAt = 0; const gap = 0.72 - this.difficulty * 0.08; this.playing = this.time + this.seq.length * gap + 0.3; this.seq.forEach((k, i) => this.after(0.3 + i * gap, () => this.host.send({ t: 'fx', k: 'tone', pos: this.ents.get('pad:' + k)!.pos, n: k }))); this.after(this.seq.length * gap + 0.4, () => this.host.send({ t: 'fx', k: 'yourturn' })); }
  private callLift(s: number): void { this.liftAt = this.time + s; this.anger(0.6); const e = this.ents.get('exit')!; this.host.send({ t: 'fx', k: 'lift', pos: e.pos, n: Math.round(s) }); this.noise(new Vector3(...e.pos), 1.4, 0, 'machine'); }

  // ---- simulation -----------------------------------------------------------------------------------------
  tick(dt: number): void {
    if (this.over) return; this.time += dt;
    if (!this.monsters.length && this.time > 14 - this.difficulty * 3) this.spawnMonsters();
    for (let i = this.later.length - 1; i >= 0; i--) if (this.later[i]!.at <= this.time) { const [l] = this.later.splice(i, 1); l!.f(); }
    for (const n of this.noises) for (const m of this.monsters) m.hear(n); this.noises.length = 0;
    for (const p of this.players.values()) p.prey.free = p.status === 'alive' && !p.gone && p.prey.head.y > -40;
    for (const m of this.monsters) m.tick(dt);
    const cage = this.ents.get('cage')!, exit = this.ents.get('exit')!, solo = this.active().length <= 1;
    for (const p of this.players.values()) {
      if (p.status === 'held' && this.time - p.heldAt > 2.8) { const m = p.heldBy; p.heldBy = null; p.strikes++; if (m) { m.victim = 0; m.stun(); } const out = p.strikes >= 3 || (this.start > 1 && this.active().every((q) => q === p || q.status !== 'alive')); p.status = 'caught'; p.cagedAt = this.time; this.host.send({ t: 'caught', pid: p.pid, mon: m?.id ?? 0 }); if (p.strikes >= 3) { p.status = 'lost'; this.host.retire(p.pid); } else if (!out || this.start === 1) { const a = p.pid * 1.7; this.host.send({ t: 'tp', pos: [cage.pos[0] + Math.cos(a) * 0.35, cage.pos[1] + 0.7, cage.pos[2] + Math.sin(a) * 0.35], yaw: cage.yaw, why: 'caged' }, p.pid); } this.verdict(); }
      if (p.status === 'caught' && this.time - p.cagedAt > (solo ? 9 : 50)) { this.release(p, 0); this.set('cage', 1); this.after(6, () => this.set('cage', 0)); }
      if (p.status === 'alive') for (const e of this.ents.values()) {
        if (e.kind === 'digit' && e.state === 0 && near(p.prey.head, e.pos, 3.2) && this.sim.los(p.prey.head, _a.set(e.pos[0], e.pos[1], e.pos[2]).lerp(p.prey.head, 0.12))) { this.set(e.id, 1); this.goal(); }
        else if (e.kind === 'steam' && e.state === 1 && near(p.prey.head, e.pos, 1.15) && this.time - p.scald > 1.4) { p.scald = this.time; this.host.send({ t: 'fx', k: 'scald', pos: e.pos, pid: p.pid }); this.noise(p.prey.head, 0.8, p.pid, 'machine'); }
      }
    }
    if (this.liftAt && !this.doorOpen && this.time >= this.liftAt) { this.doorOpen = true; this.set('exit', 1); this.host.send({ t: 'fx', k: 'doors', pos: exit.pos }); this.goal(); }
    if (this.doorOpen) { const s = this.sim.data.head.markers['exit']![0]!['size'] as number[]; const inside = (p: GamePlayer): boolean => Math.abs(p.prey.head.x - exit.pos[0]) < s[0]! + 0.1 && Math.abs(p.prey.head.z - exit.pos[2]) < s[2]! + 0.1; const up = [...this.players.values()].filter((p) => p.status === 'alive'), inn = up.filter(inside), all = inn.length > 0 && inn.length === this.active().length;
      if (!inn.length) this.leaveAt = 0; else { const due = this.time + (all ? 3 : 25); if (!this.leaveAt || due < this.leaveAt) { this.leaveAt = due; this.host.send({ t: 'fx', k: 'departing', n: all ? 3 : 25 }); } if (this.time >= this.leaveAt) { for (const p of inn) { p.status = 'escaped'; this.host.send({ t: 'escaped', pid: p.pid }); } this.finish(true); return; } } }
    if (this.time > this.limit) { this.finish(false); return; } this.direct(dt);
  }
  private spawnMonsters(): void {
    const n = this.players.size, count = 1 + (this.difficulty > 0 && n >= 5 ? 1 : 0) + (this.difficulty > 1 && n >= 9 ? 1 : 0); const at = [...(this.sim.data.head.markers['monster'] ?? [])].sort((a, b) => this.nearestPrey(b) - this.nearestPrey(a));
    for (let i = 0; i < count; i++) { const m = at[i % at.length]!, p = new Vector3(...m.pos); this.monsters.push(this.map === 'yellow' ? new Lank(i, this, p) : this.map === 'pipes' ? new Hark(i, this, p) : new Bather(i, this, p)); } this.host.send({ t: 'fx', k: 'arrive', pos: v3(this.monsters[0]!.pos) });
  }
  private nearestPrey(m: Marker): number { let d = 1e9; for (const p of this.prey) d = Math.min(d, Math.hypot(p.head.x - m.pos[0], p.head.z - m.pos[2])); return d; }
  /** Paces the scares: quiet after a hunt, busier when the group has had it easy. Never piles onto a live chase. */
  private direct(dt: number): void {
    const hot = this.monsters.some((m) => m.state === MS.Chase || m.state === MS.Grab); this.tension += ((hot ? 1 : 0) - this.tension) * dt * (hot ? 0.8 : 0.05); if (hot || this.time < this.nextScare || this.time - this.lastCaught < 12) return; const free = this.prey.filter((p) => p.free); if (!free.length) return;
    this.nextScare = this.time + (16 + this.rand() * 26) * (1 + this.tension) * (1.15 - this.difficulty * 0.15); this.scares++; const p = free[(this.rand() * free.length) | 0]!, z = p.zone, r = this.rand(); let alone = true; for (const q of free) if (q !== p && q.head.distanceTo(p.head) < 7) alone = false;
    const behind = _a.copy(p.fwd).setY(0).normalize().multiplyScalar(-2.2).add(p.head).clone(), far = this.sim.spot(this.rand, p.head, 9, 18, (q) => this.sim.los(p.head, _b.set(q.x, q.y + 1.8, q.z)) && _b.sub(p.head).normalize().dot(p.fwd) > 0.75, 60), side = this.sim.spot(this.rand, p.head, 6, 16) ?? behind;
    if (r < 0.2 && z && this.power[z]! > 0.5) this.host.send({ t: 'fx', k: 'flicker', zone: z, n: 2 + ((this.rand() * 3) | 0) });
    else if (r < 0.34 && z && this.power[z]! > 0.5) { this.zonePower(z, 0.02); this.host.send({ t: 'fx', k: 'blackout', zone: z }); this.after(6 + this.rand() * 5, () => { this.zonePower(z, 1); this.host.send({ t: 'fx', k: 'relight', zone: z }); }); }
    else if (r < 0.48 && alone) this.host.send({ t: 'fx', k: 'whisper', pos: v3(behind) }, p.pid);
    else if (r < 0.62 && far && alone) this.host.send({ t: 'fx', k: 'phantom', pos: v3(far), n: this.map === 'yellow' ? KIND.lank : this.map === 'pipes' ? KIND.hark : KIND.bather }, p.pid);
    else if (r < 0.78) this.host.send({ t: 'fx', k: ['knock', 'drag', 'footsteps'][(this.rand() * 3) | 0]!, pos: v3(side) });
    else if (r < 0.9) this.host.send({ t: 'fx', k: this.map === 'yellow' ? 'phone' : this.map === 'pipes' ? 'groan' : 'splash', pos: v3(side) }); else this.host.send({ t: 'fx', k: 'tannoy', pos: v3(side), n: (this.rand() * 4) | 0 });
  }
  private verdict(): void { if (this.over) return; const a = this.active(); if (!a.length) { this.finish(false); return; } if (this.start > 1 && a.length && a.every((p) => p.status === 'caught')) this.after(1.5, () => { if (this.active().every((p) => p.status === 'caught')) this.finish(false); }); }
  private finish(win: boolean): void {
    if (this.over) return; this.over = true; const total = [...this.players.values()].reduce((s, p) => s + p.shards, 0), k = 1 + this.difficulty * 0.35;
    const rows = [...this.players.values()].map((p) => { const esc = p.status === 'escaped'; return { pid: p.pid, name: p.name, escaped: esc, shards: p.shards, rescues: p.rescues, coins: Math.round((total * 2 + p.shards * 2 + (esc ? 60 : 0) + p.rescues * 15) * k), xp: Math.round((40 + this.stage * 35 + (esc ? 150 : 0) + p.rescues * 30 + Math.min(this.time / 6, 60)) * k) }; }); this.host.finished(win, rows, new Map([...this.players.values()].map((p) => [p.pid, p.tapes])));
  }
}
const _a = new Vector3(), _b = new Vector3(), _hit = new Hit();
/** Ballistic toss with a few dull bounces. Client and server run the same steps, so what you see is where it lands. */
export function throwPath(sim: { world: LevelSim['world'] }, from: Vector3, vel: Vector3, each?: (t: number, p: Vector3) => void): { land: Vector3; t: number; speed: number } {
  const p = from.clone(), v = vel.clone(), m = new Vector3(), dt = 1 / 60; let t = 0, first = 0, still = 0;
  for (let i = 0; i < 480; i++) { v.y -= 9.81 * dt; m.copy(v).multiplyScalar(dt); t += dt; if (sim.world.sphereCast(p, 0.05, m, 0.002, _hit)) { const l = m.length(); p.addScaledVector(m, Math.max(0, _hit.distance - 0.002) / l); const n = _hit.normal, into = v.dot(n); if (!first) first = v.length(); v.addScaledVector(n, -into * 1.32); v.multiplyScalar(0.62); if (n.y > 0.6 && v.length() < 0.55) { still++; if (still > 2) break; } } else p.add(m); each?.(t, p); if (p.y < -30) break; }
  return { land: p, t, speed: first };
}
