import { Vector3 } from 'three';
import type { LevelData } from '../level/format.ts';
import { CollisionWorld, Hit } from '../physics/collision.ts';

export function rng(seed: number): () => number {
  let a = seed >>> 0;
  return () => { a = (a + 0x6d2b79f5) | 0; let t = Math.imul(a ^ (a >>> 15), 1 | a); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
}
const DX = [1, -1, 0, 0, 1, 1, -1, -1], DZ = [0, 0, 1, -1, 1, -1, 1, -1];

/** Everything the simulation needs from a level: a walk grid with A*, line of sight and solid collision. Immutable, shared by all rooms. */
export class LevelSim {
  readonly data: LevelData; readonly world: CollisionWorld; readonly sight: CollisionWorld;
  readonly nx: number; readonly nz: number; readonly step: number;
  /** Extra step cost close to walls, so monsters take corridors down the middle. */
  private readonly wall: Uint8Array;
  readonly cells: number[] = [];
  private readonly g: Float32Array; private readonly from: Int32Array; private readonly mark: Uint32Array; private readonly shut: Uint32Array; private run = 0;
  private heap: number[] = []; private readonly f: Float32Array;

  constructor(data: LevelData) {
    this.data = data; this.world = data.world(); this.sight = new CollisionWorld(); this.sight.statics.push(data.collision(true));
    const n = data.head.nav; this.nx = n.nx; this.nz = n.nz; this.step = n.step; const N = n.nx * n.nz;
    this.g = new Float32Array(N); this.f = new Float32Array(N); this.from = new Int32Array(N); this.mark = new Uint32Array(N); this.shut = new Uint32Array(N); this.wall = new Uint8Array(N);
    for (let c = 0; c < N; c++) { if (!data.nav[c]) continue; this.cells.push(c); const x = c % n.nx, z = (c / n.nx) | 0; let w = 0; for (let k = 0; k < 8; k++) if (!this.open(x + DX[k]!, z + DZ[k]!)) w++; this.wall[c] = Math.min(w, 3); }
  }
  private open(x: number, z: number): boolean { return x >= 0 && z >= 0 && x < this.nx && z < this.nz && this.data.nav[z * this.nx + x] !== 0; }
  cellPos(c: number, out: Vector3): Vector3 { return out.set(((c % this.nx) + 0.5) * this.step, (this.data.nav[c]! - 100) / 20, (((c / this.nx) | 0) + 0.5) * this.step); }
  /** Closest walkable cell, or -1 when none lies within `r` metres. */
  nearest(x: number, z: number, r = 3): number {
    const cx = Math.floor(x / this.step), cz = Math.floor(z / this.step); if (this.open(cx, cz)) return cz * this.nx + cx;
    let best = -1, bd = Infinity; const R = Math.ceil(r / this.step);
    for (let j = -R; j <= R; j++) for (let i = -R; i <= R; i++) { const d = i * i + j * j; if (d < bd && d <= R * R && this.open(cx + i, cz + j)) { bd = d; best = (cz + j) * this.nx + cx + i; } }
    return best;
  }
  los(a: Vector3, b: Vector3): boolean { return this.sight.lineOfSight(a, b); }
  floorBelow(p: Vector3, max = 30): number { return this.world.raycast(p, this.down.set(0, -max, 0), 0, this.hit) ? this.hit.point.y : p.y - max; }
  private readonly down = new Vector3(); private readonly hit = new Hit();

  /** A* over the grid. `cost` adds a per-cell penalty (used to sneak around players' sight lines). Returns smoothed waypoints. */
  path(sx: number, sz: number, tx: number, tz: number, cost?: (cell: number) => number, budget = 14000): Vector3[] | null {
    const s = this.nearest(sx, sz, 2), t = this.nearest(tx, tz, 4); if (s < 0 || t < 0) return null;
    const run = ++this.run, nx = this.nx, H = this.heap; H.length = 0; const ex = t % nx, ez = (t / nx) | 0, F = this.f;
    const h = (c: number): number => { const a = Math.abs((c % nx) - ex), b = Math.abs(((c / nx) | 0) - ez); return Math.max(a, b) + 0.414 * Math.min(a, b); };
    const push = (c: number): void => { let i = H.length; H.push(c); while (i > 0) { const p = (i - 1) >> 1; if (F[H[p]!]! <= F[c]!) break; H[i] = H[p]!; i = p; } H[i] = c; };
    const pop = (): number => { const top = H[0]!, last = H.pop()!; const n = H.length; if (n) { let i = 0; for (;;) { let k = 2 * i + 1; if (k >= n) break; if (k + 1 < n && F[H[k + 1]!]! < F[H[k]!]!) k++; if (F[H[k]!]! >= F[last]!) break; H[i] = H[k]!; i = k; } H[i] = last; } return top; };
    this.g[s] = 0; F[s] = h(s); this.mark[s] = run; this.from[s] = -1; push(s); let best = s, bh = h(s), left = budget;
    while (H.length && left-- > 0) {
      const c = pop(); if (this.shut[c] === run) continue; this.shut[c] = run; if (c === t) { best = c; bh = 0; break; } const hc = h(c); if (hc < bh) { bh = hc; best = c; }
      const x = c % nx, z = (c / nx) | 0;
      for (let k = 0; k < 8; k++) {
        const X = x + DX[k]!, Z = z + DZ[k]!; if (!this.open(X, Z) || (k > 3 && (!this.open(X, z) || !this.open(x, Z)))) continue; const n = Z * nx + X; if (this.shut[n] === run || Math.abs(this.data.nav[n]! - this.data.nav[c]!) > 11) continue;
        const g = this.g[c]! + (k > 3 ? 1.414 : 1) + this.wall[n]! * 0.35 + (cost ? cost(n) : 0); if (this.mark[n] === run && g >= this.g[n]!) continue; this.g[n] = g; F[n] = g + h(n); this.mark[n] = run; this.from[n] = c; push(n);
      }
    }
    if (best === s && s !== t) return null; const raw: number[] = []; for (let c = best; c >= 0; c = this.from[c]!) raw.push(c); raw.reverse();
    const out: Vector3[] = []; let i = 0; while (i < raw.length - 1) { let j = Math.min(raw.length - 1, i + 24); while (j > i + 1 && (cost ? j > i + 4 : false || !this.clearLine(raw[i]!, raw[j]!))) j--; out.push(this.cellPos(raw[j]!, new Vector3())); i = j; } if (!out.length) out.push(this.cellPos(t, new Vector3())); return out;
  }
  pathLength(a: Vector3, b: Vector3, budget = 3000): number { const p = this.path(a.x, a.z, b.x, b.z, undefined, budget); if (!p) return Infinity; let l = 0, x = a.x, z = a.z; for (const q of p) { l += Math.hypot(q.x - x, q.z - z); x = q.x; z = q.z; } return l + Math.hypot(b.x - x, b.z - z); }
  private clearLine(a: number, b: number): boolean {
    const nx = this.nx, x0 = a % nx, z0 = (a / nx) | 0, x1 = b % nx, z1 = (b / nx) | 0, n = Math.max(Math.abs(x1 - x0), Math.abs(z1 - z0)) * 2;
    for (let i = 1; i < n; i++) { const X = x0 + ((x1 - x0) * i) / n, Z = z0 + ((z1 - z0) * i) / n; const c = Math.round(Z) * nx + Math.round(X); if (!this.data.nav[c] || this.wall[c]! > 2) return false; } return true;
  }
  /** Random walkable point whose distance from `near` lies in a band. */
  spot(r: () => number, near: { x: number; z: number } | null, lo: number, hi: number, ok?: (p: Vector3) => boolean, tries = 40): Vector3 | null {
    const p = new Vector3(); for (let i = 0; i < tries; i++) { const c = this.cells[(r() * this.cells.length) | 0]!; if (this.wall[c]! > 1) continue; this.cellPos(c, p); if (near) { const d = Math.hypot(p.x - near.x, p.z - near.z); if (d < lo || d > hi) continue; } if (!ok || ok(p)) return p; } return null;
  }
}
