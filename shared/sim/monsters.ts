import { Vector3 } from 'three';
import type { MonState } from '../net/protocol.ts';
import type { LevelSim } from './nav.ts';

/** Animation and audio states shared with the client. */
export const MS = { Idle: 0, Roam: 1, Investigate: 2, Stalk: 3, Chase: 4, Search: 5, Grab: 6, Stunned: 7, Reach: 8, Listen: 9, Frozen: 10, Retreat: 11, Hidden: 12 } as const;
export const KIND = { lank: 0, hark: 1, bather: 2 } as const;

/** A player as the monsters perceive one. */
export interface Prey { pid: number; head: Vector3; fwd: Vector3; vel: Vector3; free: boolean; voice: number; torch: boolean; seenBy: number; zone: number; lastMoved: number }
export interface Noise { pos: Vector3; loud: number; at: number; pid: number; kind: 'slap' | 'voice' | 'item' | 'machine' }
export interface MonWorld {
  sim: LevelSim; time: number; rand: () => number; prey: Prey[]; difficulty: number; lit(zone: number): number;
  fx(k: string, pos: Vector3, extra?: { n?: number; pid?: number }): void; grab(m: Monster, pid: number): void; steamNear(p: Vector3): boolean;
}
const A = new Vector3(), B = new Vector3(), C = new Vector3();
const wrap = (a: number): number => Math.atan2(Math.sin(a), Math.cos(a));

export abstract class Monster {
  readonly id: number; abstract readonly kind: number; abstract readonly height: number;
  readonly pos = new Vector3(); yaw = 0; speed = 0; state: number = MS.Roam; target = 0; pose = 0; readonly look = new Vector3(); since = 0;
  protected path: Vector3[] = []; private goal = new Vector3(1e9, 0, 0); private replan = 0; protected readonly w: MonWorld;
  /** 0..1: how worked up it is. Raised by objectives and failed hunts. */
  anger = 0; victim = 0;
  constructor(id: number, w: MonWorld, at: Vector3) { this.id = id; this.w = w; this.pos.copy(at); this.look.copy(at).y += 1.5; }
  protected set(s: number): void { if (s !== this.state) { this.state = s; this.since = this.w.time; this.goal.set(1e9, 0, 0); } }
  protected get t(): number { return this.w.time - this.since; }
  protected prey(pid: number): Prey | undefined { return this.w.prey.find((p) => p.pid === pid && p.free); }
  protected eye(out: Vector3): Vector3 { return out.set(this.pos.x, this.pos.y + this.height * 0.92, this.pos.z); }
  /** Path-follow towards a point. Returns true on arrival. */
  protected go(dt: number, x: number, z: number, speed: number, turn = 5, cost?: (c: number) => number, near = 0.6): boolean {
    const moved = Math.hypot(this.goal.x - x, this.goal.z - z); this.replan -= dt;
    if (moved > 0.9 && this.replan <= 0) { this.goal.set(x, 0, z); this.replan = speed > 3 ? 0.22 : 0.6; this.path = this.w.sim.path(this.pos.x, this.pos.z, x, z, cost) ?? []; }
    while (this.path.length && Math.hypot(this.path[0]!.x - this.pos.x, this.path[0]!.z - this.pos.z) < 0.35) this.path.shift();
    const n = this.path[0]; const end = Math.hypot(x - this.pos.x, z - this.pos.z) < near;
    if (!n || end) { this.speed = Math.max(0, this.speed - 12 * dt); return end || (!n && moved <= 0.9); }
    const want = Math.atan2(-(n.x - this.pos.x), -(n.z - this.pos.z)), d = wrap(want - this.yaw); this.yaw = wrap(this.yaw + Math.sign(d) * Math.min(Math.abs(d), turn * dt));
    const face = Math.max(0.15, Math.cos(d)); this.speed += (speed * face - this.speed) * Math.min(1, dt * 5);
    const l = Math.hypot(n.x - this.pos.x, n.z - this.pos.z), s = Math.min(l, this.speed * dt); this.pos.x += ((n.x - this.pos.x) / l) * s; this.pos.z += ((n.z - this.pos.z) / l) * s;
    const y = this.w.sim.data.navHeight(this.pos.x, this.pos.z); if (!Number.isNaN(y)) this.pos.y += (y - this.pos.y) * Math.min(1, dt * 10); return false;
  }
  protected face(p: Vector3, dt: number, rate = 4): void { const d = wrap(Math.atan2(-(p.x - this.pos.x), -(p.z - this.pos.z)) - this.yaw); this.yaw = wrap(this.yaw + Math.sign(d) * Math.min(Math.abs(d), rate * dt)); }
  protected watch(p: Vector3, dt: number, k = 5): void { this.look.lerp(p, Math.min(1, dt * k)); }
  protected dist(p: Prey): number { return Math.hypot(p.head.x - this.pos.x, p.head.z - this.pos.z); }
  /** Is a player looking this way with a clear line? `cone` is the cosine of the half angle. */
  protected seenBy(p: Prey, cone: number): boolean {
    for (const h of [0.9, 0.5, 0.15]) { A.set(this.pos.x, this.pos.y + this.height * h, this.pos.z); B.subVectors(A, p.head); const d = B.length(); if (d > 30) return false; if (B.dot(p.fwd) / d < cone) continue; if (this.w.sim.los(p.head, A)) return true; } return false;
  }
  protected reach(p: Prey, r: number, up: number): boolean { return this.dist(p) < r && p.head.y - this.pos.y < up && p.head.y > this.pos.y - 1.2 && this.w.sim.los(this.eye(A), p.head); }
  abstract tick(dt: number): void; hear(_n: Noise): void {} hit(_speed: number, _by: number): void {}
  protected holding(dt: number, stun: number): boolean { // shared by all kinds while a player is in its hands
    if (this.state === MS.Stunned) { this.speed = 0; if (this.t > stun) { this.set(MS.Search); this.anger = Math.min(1, this.anger + 0.15); } return true; }
    if (this.state !== MS.Grab) return false; this.speed = 0; const v = this.w.prey.find((p) => p.pid === this.victim); if (v) { this.watch(v.head, dt, 12); this.face(v.head, dt, 10); } if (!v || this.t > 4) { this.victim = 0; this.set(MS.Roam); } return true;
  }
  protected seize(p: Prey): void { this.victim = p.pid; this.target = p.pid; this.set(MS.Grab); this.w.grab(this, p.pid); }
  /** Knocked off its victim by a rescuer. */
  stun(): void { this.victim = 0; this.set(MS.Stunned); this.w.fx('stun', this.pos); }
  net(): MonState { return { id: this.id, kind: this.kind, state: this.state, target: this.target, pose: this.pose, pos: [this.pos.x, this.pos.y, this.pos.z], yaw: this.yaw, speed: this.speed, look: [this.look.x, this.look.y, this.look.z] }; }
}

// ------------------------------------------------------------------------------------------------------------
/**
 * The Lank hunts by sight. It would rather watch than run: it peeks from corners, withdraws when stared at, and keeps count.
 * It prefers whoever has wandered off alone, cuts off escape routes, and waits under ledges it cannot reach.
 */
export class Lank extends Monster {
  readonly kind = KIND.lank; readonly height = 2.5;
  private readonly aware = new Map<number, number>(); private readonly seen = new Vector3(); private readonly lastVel = new Vector3(); private lost = 0; private peeks = 0; private stare = 0; private spot: Vector3 | null = null; private searches = 0; private flank = false; private cool = 0; private stuckLow = 0;
  private get chaseSpeed(): number { return [4.3, 5.0, 5.8][this.w.difficulty]! + this.anger * 0.9; }
  private canSee(p: Prey): boolean {
    const e = this.eye(A), d = e.distanceTo(p.head), lit = this.w.lit(p.zone), range = (p.torch ? 24 : 7 + 14 * lit) + this.anger * 3; if (d > range) return false; if (d < 1.6) return this.w.sim.los(e, p.head);
    C.subVectors(p.head, e).normalize(); const f = -Math.sin(this.yaw) * C.x - Math.cos(this.yaw) * C.z; return f > (this.state === MS.Chase ? -0.1 : 0.28) && this.w.sim.los(e, p.head);
  }
  /** Nearer, more isolated and already-noticed players are more attractive; one another monster has is left alone. */
  private choose(): Prey | null {
    let best: Prey | null = null, bs = -Infinity; const free = this.w.prey.filter((p) => p.free);
    for (const p of free) { const a = this.aware.get(p.pid) ?? 0; if (a < 1) continue; let mate = 20; for (const q of free) if (q !== p) mate = Math.min(mate, q.head.distanceTo(p.head)); const s = -this.dist(p) + Math.min(mate, 12) * 0.7 + (p.pid === this.target ? 3 : 0) - (p.head.y - this.pos.y > 2.6 ? 8 : 0); if (s > bs) { bs = s; best = p; } } return best;
  }
  override hear(n: Noise): void {
    const d = Math.hypot(n.pos.x - this.pos.x, n.pos.z - this.pos.z); if (d > n.loud * 16 || this.state === MS.Chase || this.state === MS.Grab || this.state === MS.Stunned) return;
    if (this.state === MS.Stalk && n.kind !== 'machine') return; this.seen.copy(n.pos); this.lastVel.set(0, 0, 0); this.searches = 0; this.set(MS.Investigate);
  }
  override tick(dt: number): void {
    const w = this.w; this.cool -= dt; if (this.holding(dt, 4.5)) return;
    for (const p of w.prey) { let a = this.aware.get(p.pid) ?? 0; if (p.free && this.canSee(p)) { const d = this.dist(p); a += dt * (d < 4 ? 4 : d < 10 ? 1.6 : 0.7) * (0.8 + w.difficulty * 0.3) * (p.vel.lengthSq() > 1 || p.torch ? 1.4 : 0.8); if (a >= 1 && p.pid === this.target) { this.seen.copy(p.head); this.lastVel.copy(p.vel); this.lost = 0; } } else a -= dt * 0.12; this.aware.set(p.pid, Math.max(0, Math.min(1.6, p.free ? a : 0))); }
    const pick = this.choose();
    if (pick && this.state !== MS.Chase && this.state !== MS.Stalk && this.state !== MS.Reach && this.state !== MS.Retreat) { this.target = pick.pid; this.seen.copy(pick.head); this.stare = 0; const bold = this.anger + this.peeks * 0.28 + w.difficulty * 0.12; if (this.dist(pick) < 5 || bold > 0.9 || this.cool > 0) this.charge(pick); else { this.set(MS.Stalk); this.spot = null; w.fx('notice', this.pos, { pid: pick.pid }); } }
    const T = this.prey(this.target);
    switch (this.state) {
      case MS.Roam: { this.target = 0; if (!this.spot || this.t > 26) { const near = w.prey.filter((p) => p.free); const c = near.length && w.rand() < 0.45 + this.anger * 0.4 ? near[(w.rand() * near.length) | 0]!.head : null; this.spot = w.sim.spot(w.rand, c ?? this.pos, 6, c ? 20 : 34) ?? null; this.since = w.time; }
        if (this.spot) { this.watch(A.set(this.spot.x, 1.6 + Math.sin(w.time * 0.7) * 0.4, this.spot.z), dt, 1.2); if (this.go(dt, this.spot.x, this.spot.z, 1.55 + this.anger * 0.8, 2.4)) { this.spot = null; if (w.rand() < 0.4) { this.set(MS.Idle); } } } break; }
      case MS.Idle: this.speed = 0; this.watch(A.set(this.pos.x + Math.sin(w.time * 0.9) * 4, 1.5, this.pos.z + Math.cos(w.time * 0.9) * 4), dt, 2); if (this.t > 2.6) this.set(MS.Roam); break;
      case MS.Investigate: this.watch(this.seen, dt, 3); if (this.go(dt, this.seen.x, this.seen.z, 2.7 + this.anger, 4)) this.set(MS.Search); else if (this.t > 18) this.set(MS.Roam); break;
      case MS.Stalk: { if (!T) { this.set(MS.Roam); this.spot = null; break; } this.watch(T.head, dt, 8); const d = this.dist(T);
        const watched = w.prey.some((p) => p.free && this.seenBy(p, 0.93)); this.stare = watched ? this.stare + dt : Math.max(0, this.stare - dt * 0.5);
        if (this.stare > 1.1) { this.peeks++; if (this.peeks >= 3 - Math.min(1, w.difficulty) || w.rand() < this.anger) this.charge(T); else { this.set(MS.Retreat); this.spot = w.sim.spot(w.rand, this.pos, 7, 20, (q) => !w.sim.los(A.set(q.x, q.y + 1.8, q.z), T.head), 60); w.fx('withdraw', this.pos, { pid: T.pid }); } break; }
        if (d < 4.2 || this.t > 22) { this.charge(T); break; }
        // Pick a cell that can just see the target from around a corner.
        if (!this.spot) this.spot = w.sim.spot(w.rand, T.head, 7, 15, (q) => w.sim.los(A.set(q.x, q.y + 2.2, q.z), T.head) && (!w.sim.los(A.set(q.x + 1.1, q.y + 1, q.z), T.head) || !w.sim.los(A.set(q.x - 1.1, q.y + 1, q.z), T.head) || !w.sim.los(A.set(q.x, q.y + 1, q.z + 1.1), T.head) || !w.sim.los(A.set(q.x, q.y + 1, q.z - 1.1), T.head)), 90);
        if (this.spot) { if (this.go(dt, this.spot.x, this.spot.z, 2.1, 4, this.sneak(T), 0.5)) { this.speed = 0; this.face(T.head, dt, 2.5); if (d > 17) this.spot = null; } } else if (this.go(dt, T.head.x, T.head.z, 1.6, 3, undefined, 7)) this.face(T.head, dt); break; }
      case MS.Retreat: if (T) this.watch(T.head, dt, 6); if (!this.spot || this.go(dt, this.spot.x, this.spot.z, 3.6, 6) || this.t > 7) { this.set(MS.Roam); this.cool = 0; this.spot = null; for (const k of this.aware.keys()) this.aware.set(k, 0.2); } break;
      case MS.Chase: { if (!T) { this.set(MS.Search); break; } this.lost += dt; const d = this.dist(T); if (this.reach(T, 1.05, 2.35)) { this.seize(T); break; } this.watch(this.lost < 0.5 ? T.head : this.seen, dt, 9);
        const n = w.sim.nearest(T.head.x, T.head.z, 1.2), high = T.head.y - this.pos.y > 2.35 || n < 0; if (high && d < 3) { this.set(MS.Reach); this.stuckLow = 0; break; }
        if (this.lost > 3.2 || this.t > 34) { this.lost = 0; this.searches = 0; this.set(MS.Search); w.fx('lost', this.pos); break; }
        // Lead a fleeing target, and with several players about, swing wide to arrive from the side.
        const lead = Math.min(1.1, d / 9), k = this.lost < 0.8 ? 1 : 0; A.set(this.seen.x + this.lastVel.x * (lead * k + this.lost * 0.5), 0, this.seen.z + this.lastVel.z * (lead * k + this.lost * 0.5)); this.go(dt, A.x, A.z, this.chaseSpeed * (d < 3 ? 1.08 : 1), 7, this.flank && d > 6 ? this.sneak(T) : undefined, 0.3); break; }
      case MS.Reach: { if (!T) { this.set(MS.Search); break; } this.watch(T.head, dt, 8); this.face(T.head, dt, 6); this.stuckLow += dt; const d = this.dist(T); if (this.reach(T, 1.3, 2.75)) { this.seize(T); break; } if (d > 3.4) { this.set(MS.Chase); break; } this.go(dt, T.head.x, T.head.z, 1.4, 5, undefined, 0.5); this.pose = this.stuckLow > 1.2 ? 1 : 0;
        if (this.stuckLow > 9 - w.difficulty * 1.5) { this.pose = 0; const other = w.prey.find((p) => p.free && p !== T && (this.aware.get(p.pid) ?? 0) > 0.4); if (other) { this.target = other.pid; this.seen.copy(other.head); this.aware.set(other.pid, 1.2); this.set(MS.Chase); } else { this.aware.set(T.pid, 0); this.set(MS.Retreat); this.spot = w.sim.spot(w.rand, this.pos, 8, 18, (q) => !w.sim.los(A.set(q.x, q.y + 1.8, q.z), T.head), 60); } } break; }
      case MS.Search: { if (this.searches === 0 && this.t < 0.1) { this.seen.x += this.lastVel.x * 1.4; this.seen.z += this.lastVel.z * 1.4; this.spot = null; } this.watch(A.set(this.pos.x + Math.sin(w.time * 1.7) * 3, 1.0 + Math.sin(w.time * 0.6) * 0.8, this.pos.z + Math.cos(w.time * 1.7) * 3), dt, 4);
        const g = this.spot ?? this.seen; if (this.go(dt, g.x, g.z, 2.9 + this.anger * 0.8, 5)) { this.searches++; this.spot = w.sim.spot(w.rand, this.seen, 2, 10); this.since = Math.max(this.since, w.time - 1); if (this.searches > 3 + w.difficulty) { this.spot = null; this.searches = 0; this.peeks = Math.max(0, this.peeks - 1); this.set(MS.Roam); } } break; }
    }
  }
  private charge(p: Prey): void { this.target = p.pid; this.seen.copy(p.head); this.lastVel.copy(p.vel); this.lost = 0; this.peeks = 0; this.cool = 9; this.flank = this.w.prey.filter((q) => q.free).length > 1 && this.w.rand() < 0.35 + this.w.difficulty * 0.15; this.aware.set(p.pid, 1.5); this.set(MS.Chase); this.w.fx('charge', this.pos, { pid: p.pid }); }
  /** Cells in front of a player cost more, so the route bends around their view. */
  private sneak(p: Prey): (c: number) => number { const nx = this.w.sim.nx, st = this.w.sim.step, x0 = p.head.x, z0 = p.head.z, fx = p.fwd.x, fz = p.fwd.z; return (c) => { const dx = ((c % nx) + 0.5) * st - x0, dz = (((c / nx) | 0) + 0.5) * st - z0, d = Math.hypot(dx, dz); if (d > 14 || d < 0.5) return 0; const k = (dx * fx + dz * fz) / d; return k > 0.3 ? (k - 0.3) * 5 * (1 - d / 14) : 0; }; }
}

// ------------------------------------------------------------------------------------------------------------
/** The Hark is blind. It builds a picture of the world from sound alone, grows bored of repeated decoys, and strikes at noise, not at people. */
export class Hark extends Monster {
  readonly kind = KIND.hark; readonly height = 1.25;
  private readonly src = new Vector3(); private loud = 0; private spot: Vector3 | null = null; private readonly habit: { pos: Vector3; n: number; at: number }[] = []; private sniff = 0; private startle = 0;
  override hear(n: Noise): void {
    if (this.state === MS.Grab || this.state === MS.Stunned) return; const w = this.w, d = Math.hypot(n.pos.x - this.pos.x, n.pos.z - this.pos.z); let r = n.loud * (22 + w.difficulty * 5); if (this.state === MS.Listen) r *= 1.5; if (w.steamNear(this.pos) || w.steamNear(n.pos)) r *= 0.35;
    A.set(n.pos.x, n.pos.y + 0.2, n.pos.z); if (!w.sim.los(this.eye(B), A)) r *= 0.62; if (d > r) return;
    // The same clatter from the same place stops being interesting.
    if (n.kind === 'item') { let h = this.habit.find((q) => q.pos.distanceTo(n.pos) < 4); if (!h) { h = { pos: n.pos.clone(), n: 0, at: 0 }; this.habit.push(h); if (this.habit.length > 8) this.habit.shift(); } if (w.time - h.at > 60) h.n = 0; h.n++; h.at = w.time; if (h.n > 3 - Math.min(1, w.difficulty)) return; }
    const s = (n.loud * 10) / (3 + d); if (s < this.loud * 0.8 && this.state === MS.Chase) return; this.loud = s; this.src.copy(n.pos); this.target = n.pid; const near = d < 7 || n.loud > 0.8;
    if (near) { if (this.state !== MS.Chase) { this.startle = 0.45 - w.difficulty * 0.1; w.fx('screech', this.pos); this.set(MS.Chase); } this.sniff = 0; } else if (this.state !== MS.Chase) this.set(MS.Investigate);
  }
  override tick(dt: number): void {
    const w = this.w; this.loud *= Math.exp(-dt * 0.35); if (this.holding(dt, 5)) return;
    for (const p of w.prey) if (p.free) { const d = this.dist(p), dy = Math.abs(p.head.y - this.pos.y); if (d < 0.62 && dy < 1.6) { this.seize(p); return; } if (this.state === MS.Chase && d < 1.35 && dy < 2 && (p.vel.lengthSq() > 0.5 || p.voice > 0.2 || this.t > 0.4) && w.sim.los(this.eye(A), p.head)) { this.seize(p); return; } }
    switch (this.state) {
      case MS.Roam: if (!this.spot) { const f = w.prey.filter((p) => p.free), c = f.length && w.rand() < 0.35 + this.anger * 0.4 ? f[(w.rand() * f.length) | 0]!.head : this.pos; this.spot = w.sim.spot(w.rand, c, 5, 24); } this.watch(A.set(this.pos.x - Math.sin(this.yaw + Math.sin(w.time)) * 4, 0.6, this.pos.z - Math.cos(this.yaw + Math.sin(w.time)) * 4), dt, 3); if (!this.spot || this.go(dt, this.spot.x, this.spot.z, 1.35 + this.anger * 0.9, 2.2) || this.t > 14) { this.spot = null; this.set(MS.Listen); w.fx('listen', this.pos); } break;
      case MS.Listen: this.speed = 0; this.watch(A.set(this.pos.x + Math.sin(w.time * 1.1) * 4, 1.4, this.pos.z + Math.cos(w.time * 1.1) * 4), dt, 2); if (this.t > 3.6 - w.difficulty * 0.5) this.set(MS.Roam); break;
      case MS.Investigate: this.watch(this.src, dt, 5); if (this.go(dt, this.src.x, this.src.z, 3.0 + this.anger * 1.2 + w.difficulty * 0.4, 4.5) || this.t > 16) { this.set(MS.Search); this.sniff = 0; this.spot = null; } break;
      case MS.Chase: this.watch(this.src, dt, 12); this.startle -= dt; if (this.startle > 0) { this.face(this.src, dt, 9); this.speed = 0; break; } if (this.go(dt, this.src.x, this.src.z, [5.6, 6.4, 7.4][w.difficulty]! + this.anger, 7, undefined, 0.5) || this.t > 9) { this.set(MS.Search); this.sniff = 0; this.spot = null; w.fx('slam', this.pos); } break;
      case MS.Search: this.watch(A.set(this.pos.x - Math.sin(this.yaw + Math.sin(w.time * 3) * 1.4) * 2, 0.4, this.pos.z - Math.cos(this.yaw + Math.sin(w.time * 3) * 1.4) * 2), dt, 6); if (!this.spot) this.spot = w.sim.spot(w.rand, this.src, 1, 6); if (!this.spot || this.go(dt, this.spot.x, this.spot.z, 1.9, 4)) { this.spot = null; if (++this.sniff > 3 + w.difficulty) { this.set(MS.Listen); this.target = 0; } } break;
      default: this.set(MS.Roam);
    }
  }
}

// ------------------------------------------------------------------------------------------------------------
/** The Bather is glazed porcelain while anyone is looking. Unobserved, she crosses a room in a breath. She picks whoever the group is not covering. */
export class Bather extends Monster {
  readonly kind = KIND.bather; readonly height = 1.9;
  private unseen = 0; private spot: Vector3 | null = null; private cover = 0;
  private observed(): boolean {
    let n = 0; for (const p of this.w.prey) { if (!p.free) continue; const d = this.dist(p); const dark = this.w.lit(this.w.sim.data.zoneAt(this.pos.x, this.pos.z)) < 0.12; if (dark && !p.torch && d > 3.5) continue; if (this.seenBy(p, 0.55)) n++; } this.cover = n; return n > 0;
  }
  override tick(dt: number): void {
    const w = this.w; if (this.state === MS.Grab || this.state === MS.Stunned) { this.holding(dt, 6); return; } const free = w.prey.filter((p) => p.free);
    if (this.observed()) { if (this.state !== MS.Frozen) { this.set(MS.Frozen); w.fx('freeze', this.pos); } this.speed = 0; this.unseen = 0; return; }
    this.unseen += dt; if (this.unseen < [0.42, 0.28, 0.16][w.difficulty]!) return; // a beat of grace for a blink
    let T: Prey | null = null, bs = -Infinity;
    for (const p of free) { const n = w.sim.nearest(p.head.x, p.head.z, 1.2); if (n < 0 || p.head.y - this.pos.y > 2.3) continue; const d = this.dist(p); let mate = 14; for (const q of free) if (q !== p) mate = Math.min(mate, q.head.distanceTo(p.head)); C.subVectors(this.pos, p.head).setY(0).normalize(); const back = -C.dot(p.fwd); const s = -d * 0.8 + mate * 0.6 + back * 4 + (p.pid === this.target ? 2 : 0); if (s > bs) { bs = s; T = p; } }
    const awake = T && (this.dist(T) < 22 + this.anger * 25 || this.anger > 0.5);
    if (T && awake) {
      this.target = T.pid; if (this.state !== MS.Chase) this.set(MS.Chase); const d = this.dist(T); this.look.copy(T.head); this.pose = d < 2.6 ? 3 : d < 6 ? 2 : d < 13 ? 1 : 0; if (this.reach(T, 0.95, 2.1)) { this.pose = 4; this.seize(T); return; }
      const v = [3.4, 4.4, 5.6][w.difficulty]! + this.anger * 1.2; this.go(dt, T.head.x, T.head.z, v, 14, d > 5 ? this.behind(T) : undefined, 0.4); if (d < 5) this.face(T.head, dt, 14);
    } else { this.target = 0; this.pose = 0; if (this.state !== MS.Roam) { this.set(MS.Roam); this.spot = null; } if (!this.spot) { const f = free[(w.rand() * free.length) | 0]; this.spot = w.sim.spot(w.rand, f ? f.head : this.pos, 8, 26); } if (!this.spot || this.go(dt, this.spot.x, this.spot.z, 1.8, 6) || this.t > 30) { this.spot = null; this.since = w.time; } }
  }
  /** How many players had eyes on her last tick; the client uses it for the crackle of stress in the glaze. */
  get watchers(): number { return this.cover; }
  private behind(p: Prey): (c: number) => number { const nx = this.w.sim.nx, st = this.w.sim.step, x0 = p.head.x, z0 = p.head.z, fx = p.fwd.x, fz = p.fwd.z; return (c) => { const dx = ((c % nx) + 0.5) * st - x0, dz = (((c / nx) | 0) + 0.5) * st - z0, d = Math.hypot(dx, dz); if (d > 12 || d < 1) return 0; return Math.max(0, (dx * fx + dz * fz) / d) * 4 * (1 - d / 12); }; }
}
