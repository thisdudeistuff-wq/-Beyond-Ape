import { Quaternion, Vector3 } from 'three';
import { Bin, MON_BYTES, newPose, POSE_BYTES, readMon, readPose, type MonState, type Pose } from '../../../shared/net/protocol.ts';

const N = 12;
const h = (a: number, b: number, c: number, d: number, u: number, t0: number, t1: number, t2: number, t3: number): number => { // Catmull-Rom with real time steps
  const m1 = ((c - a) / Math.max(t2 - t0, 1)) * (t2 - t1), m2 = ((d - b) / Math.max(t3 - t1, 1)) * (t2 - t1), u2 = u * u, u3 = u2 * u; return (2 * u3 - 3 * u2 + 1) * b + (u3 - 2 * u2 + u) * m1 + (-2 * u3 + 3 * u2) * c + (u3 - u2) * m2;
};
const qa = new Quaternion(), qb = new Quaternion();
const slerp = (a: readonly number[], b: readonly number[], u: number, out: number[]): void => { qa.fromArray(a as number[]).slerp(qb.fromArray(b as number[]), u).toArray(out); };

/** One remote player's recent poses, replayed slightly in the past on the sender's own clock so network jitter never shows. */
export class PoseTrack {
  private readonly buf: { t: number; p: Pose }[] = Array.from({ length: N }, () => ({ t: -1, p: newPose() })); private head = 0; private count = 0; private wrap = 0; private lastT = -1; private offset = NaN; private jitter = 12; delay = 100; heardAt = 0;
  push(src: Pose, now: number): boolean {
    if (src.t === (this.lastT & 0xffff) && this.lastT >= 0) return false; let t = src.t + this.wrap; if (this.lastT >= 0) { if (t < this.lastT - 32768) { this.wrap += 65536; t += 65536; } if (t <= this.lastT) return false; if (t - this.lastT > 2000) this.reset(); } this.lastT = t; this.heardAt = now;
    const o = now - t; if (Number.isNaN(this.offset)) this.offset = o; else { const d = o - this.offset; this.jitter += (Math.abs(d) - this.jitter) * 0.05; this.offset += d * (d < 0 ? 0.25 : 0.02); } this.delay = Math.min(220, Math.max(75, 66 + this.jitter * 2.2));
    const last = this.count ? this.buf[(this.head + N - 1) % N]! : null; if (last && Math.hypot(src.head[0] - last.p.head[0], src.head[1] - last.p.head[1], src.head[2] - last.p.head[2]) > 3.5) this.count = 0; // teleported: don't glide across the map
    const s = this.buf[this.head]!; s.t = t; copyPose(src, s.p); this.head = (this.head + 1) % N; this.count = Math.min(N, this.count + 1); return true;
  }
  reset(): void { this.count = 0; this.offset = NaN; this.lastT = -1; this.wrap = 0; }
  private at(i: number): { t: number; p: Pose } { return this.buf[(this.head + N - this.count + i) % N]!; }
  sample(now: number, out: Pose): boolean {
    if (!this.count) return false; const t = now - this.offset - this.delay; const n = this.count; let i = n - 1; while (i > 0 && this.at(i).t > t) i--; const b = this.at(i), c = i + 1 < n ? this.at(i + 1) : null;
    if (!c) { copyPose(b.p, out); const ex = Math.min(120, Math.max(0, t - b.t)) / 1000; for (let k = 0; k < 3; k++) { const d = b.p.vel[k]! * ex * (1 - ex * 3); out.head[k]! += d; out.lp[k]! += d; out.rp[k]! += d; } return true; }
    const a = i > 0 ? this.at(i - 1) : b, d = i + 2 < n ? this.at(i + 2) : c, u = Math.max(0, Math.min(1, (t - b.t) / Math.max(1, c.t - b.t)));
    for (const k of ['head', 'lp', 'rp'] as const) for (let j = 0; j < 3; j++) out[k][j] = h(a.p[k][j]!, b.p[k][j]!, c.p[k][j]!, d.p[k][j]!, u, a.t, b.t, c.t, d.t);
    slerp(b.p.hq, c.p.hq, u, out.hq); slerp(b.p.lq, c.p.lq, u, out.lq); slerp(b.p.rq, c.p.rq, u, out.rq); for (let j = 0; j < 3; j++) out.vel[j] = b.p.vel[j]! + (c.p.vel[j]! - b.p.vel[j]!) * u; for (let j = 0; j < 4; j++) out.curl[j] = b.p.curl[j]! + (c.p.curl[j]! - b.p.curl[j]!) * u; out.voice = b.p.voice + (c.p.voice - b.p.voice) * u; out.flags = u < 0.5 ? b.p.flags : c.p.flags; out.t = b.p.t; return true;
  }
}
export function copyPose(a: Pose, b: Pose): void { b.t = a.t; b.flags = a.flags; b.voice = a.voice; for (let i = 0; i < 3; i++) { b.head[i] = a.head[i]!; b.lp[i] = a.lp[i]!; b.rp[i] = a.rp[i]!; b.vel[i] = a.vel[i]!; } for (let i = 0; i < 4; i++) { b.hq[i] = a.hq[i]!; b.lq[i] = a.lq[i]!; b.rq[i] = a.rq[i]!; b.curl[i] = a.curl[i]!; } }

export interface MonSample { m: MonState; pos: Vector3; yaw: number; look: Vector3 }
/** Decodes world snapshots and hands out smooth poses. */
export class WorldSync {
  readonly players = new Map<number, PoseTrack>(); private readonly mons = new Map<number, { t: number; m: MonState }[]>(); private readonly tmp = newPose(); private off = NaN; snapshots = 0; bytes = 0; private readonly outs = new Map<number, MonSample>();
  read(b: ArrayBuffer, me: number): void {
    const d = new DataView(b); if (d.getUint8(0) !== Bin.Snapshot) return; const now = performance.now(), st = d.getUint32(1, true); this.snapshots++; this.bytes += b.byteLength; const o0 = now - st; this.off = Number.isNaN(this.off) || Math.abs(o0 - this.off) > 1500 ? o0 : this.off + (o0 - this.off) * (o0 < this.off ? 0.25 : 0.02);
    let o = 6; const n = d.getUint8(5), seen = new Set<number>(); for (let i = 0; i < n; i++) { const pid = d.getUint8(o); readPose(d, o + 1, this.tmp); o += 1 + POSE_BYTES; seen.add(pid); if (pid === me) continue; let t = this.players.get(pid); if (!t) this.players.set(pid, (t = new PoseTrack())); t.push(this.tmp, now); } for (const k of this.players.keys()) if (!seen.has(k)) this.players.delete(k);
    const m = d.getUint8(o++), live = new Set<number>(); for (let i = 0; i < m; i++) { const s = readMon(d, o); o += MON_BYTES; live.add(s.id); let l = this.mons.get(s.id); if (!l) this.mons.set(s.id, (l = [])); l.push({ t: st, m: s }); if (l.length > 8) l.shift(); } for (const k of this.mons.keys()) if (!live.has(k)) { this.mons.delete(k); this.outs.delete(k); }
  }
  clear(): void { this.players.clear(); this.mons.clear(); this.outs.clear(); }
  monsters(): MonSample[] {
    const t = performance.now() - this.off - 105, out: MonSample[] = []; for (const [id, l] of this.mons) { let i = l.length - 1; while (i > 0 && l[i]!.t > t) i--; const a = l[i]!, b = l[Math.min(i + 1, l.length - 1)]!, far = Math.hypot(b.m.pos[0] - a.m.pos[0], b.m.pos[2] - a.m.pos[2]) > 4, u = a === b || far ? 0 : Math.max(0, Math.min(1, (t - a.t) / Math.max(1, b.t - a.t))); let s = this.outs.get(id); if (!s) this.outs.set(id, (s = { m: a.m, pos: new Vector3(), yaw: 0, look: new Vector3() })); s.m = a.m; s.pos.set(a.m.pos[0] + (b.m.pos[0] - a.m.pos[0]) * u, a.m.pos[1] + (b.m.pos[1] - a.m.pos[1]) * u, a.m.pos[2] + (b.m.pos[2] - a.m.pos[2]) * u); s.look.set(a.m.look[0] + (b.m.look[0] - a.m.look[0]) * u, a.m.look[1] + (b.m.look[1] - a.m.look[1]) * u, a.m.look[2] + (b.m.look[2] - a.m.look[2]) * u); s.yaw = a.m.yaw + Math.atan2(Math.sin(b.m.yaw - a.m.yaw), Math.cos(b.m.yaw - a.m.yaw)) * u; out.push(s); } return out;
  }
}
