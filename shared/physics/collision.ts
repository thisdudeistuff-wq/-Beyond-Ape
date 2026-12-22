import { Matrix4, Vector3 } from 'three';

/** Physical surface kinds. Stored per triangle; drives footstep/slap audio, haptics, slip and grip. */
export const Surface = {
  Default: 0, Carpet: 1, Wallpaper: 2, Concrete: 3, Metal: 4, Tile: 5, Wood: 6, Water: 7, Wet: 8, Climb: 9, Bouncy: 10, Fabric: 11, Glass: 12, Foliage: 13,
} as const;
export type SurfaceId = (typeof Surface)[keyof typeof Surface];

/** Fraction of tangential hand motion that slips on each surface (0 = glued, 1 = frictionless). */
export const SURFACE_SLIP: Record<number, number> = { [Surface.Wet]: 0.35, [Surface.Glass]: 0.12, [Surface.Climb]: 0.0 };

export class Hit {
  distance = 0;
  readonly point = new Vector3();
  readonly normal = new Vector3();
  surface: number = 0;
  body: DynamicBody | null = null;
}

const LEAF_SIZE = 4;
const EPS = 1e-7;

/** Immutable triangle soup with a flat BVH. All queries are allocation free. */
export class TriMesh {
  readonly tri: Float32Array; // 9 floats per triangle, BVH order
  readonly nrm: Float32Array;
  readonly surf: Uint8Array;
  readonly count: number;
  private readonly bounds: Float32Array; // 6 per node
  private readonly nodes: Int32Array; // leaf: [first, count]; inner: [rightChild, -1]
  private readonly stack = new Int32Array(64);

  constructor(positions: ArrayLike<number>, indices: ArrayLike<number>, surfaces?: ArrayLike<number>) {
    const n0 = (indices.length / 3) | 0;
    const src = new Float32Array(n0 * 9);
    const cen = new Float32Array(n0 * 3);
    const ids: number[] = [];
    for (let t = 0; t < n0; t++) {
      for (let k = 0; k < 3; k++) {
        const v = indices[t * 3 + k]! * 3;
        for (let c = 0; c < 3; c++) src[t * 9 + k * 3 + c] = positions[v + c]!;
      }
      for (let c = 0; c < 3; c++) cen[t * 3 + c] = (src[t * 9 + c]! + src[t * 9 + 3 + c]! + src[t * 9 + 6 + c]!) / 3;
      const o = t * 9;
      const ux = src[o + 3]! - src[o]!, uy = src[o + 4]! - src[o + 1]!, uz = src[o + 5]! - src[o + 2]!;
      const vx = src[o + 6]! - src[o]!, vy = src[o + 7]! - src[o + 1]!, vz = src[o + 8]! - src[o + 2]!;
      if (Math.hypot(uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx) > 1e-9) ids.push(t);
    }
    const n = ids.length;
    this.count = n;
    const order = Int32Array.from(ids);
    const bounds: number[] = [];
    const nodes: number[] = [];
    const build = (first: number, cnt: number): number => {
      const id = nodes.length / 2;
      nodes.push(first, cnt);
      let x0 = Infinity, y0 = Infinity, z0 = Infinity, x1 = -Infinity, y1 = -Infinity, z1 = -Infinity;
      let cx0 = Infinity, cy0 = Infinity, cz0 = Infinity, cx1 = -Infinity, cy1 = -Infinity, cz1 = -Infinity;
      for (let i = first; i < first + cnt; i++) {
        const t = order[i]!;
        for (let k = 0; k < 9; k += 3) {
          const x = src[t * 9 + k]!, y = src[t * 9 + k + 1]!, z = src[t * 9 + k + 2]!;
          if (x < x0) x0 = x; if (y < y0) y0 = y; if (z < z0) z0 = z;
          if (x > x1) x1 = x; if (y > y1) y1 = y; if (z > z1) z1 = z;
        }
        const x = cen[t * 3]!, y = cen[t * 3 + 1]!, z = cen[t * 3 + 2]!;
        if (x < cx0) cx0 = x; if (y < cy0) cy0 = y; if (z < cz0) cz0 = z;
        if (x > cx1) cx1 = x; if (y > cy1) cy1 = y; if (z > cz1) cz1 = z;
      }
      bounds.push(x0, y0, z0, x1, y1, z1);
      if (cnt <= LEAF_SIZE) return id;
      const ex = cx1 - cx0, ey = cy1 - cy0, ez = cz1 - cz0;
      const axis = ex >= ey && ex >= ez ? 0 : ey >= ez ? 1 : 2;
      const lo = [cx0, cy0, cz0][axis]!, ext = [ex, ey, ez][axis]!;
      let mid = first;
      if (ext > 1e-6) {
        // Binned SAH: long thin wall runs make a plain median split perform badly.
        const BINS = 12;
        const bc = new Int32Array(BINS);
        const bb = new Float32Array(BINS * 6);
        for (let b = 0; b < BINS; b++) { bb.fill(Infinity, b * 6, b * 6 + 3); bb.fill(-Infinity, b * 6 + 3, b * 6 + 6); }
        const binOf = (t: number) => Math.min(BINS - 1, ((cen[t * 3 + axis]! - lo) / ext * BINS) | 0);
        for (let i = first; i < first + cnt; i++) {
          const t = order[i]!, b = binOf(t);
          bc[b]!++;
          for (let k = 0; k < 9; k++) {
            const c = k % 3, v = src[t * 9 + k]!;
            if (v < bb[b * 6 + c]!) bb[b * 6 + c] = v;
            if (v > bb[b * 6 + 3 + c]!) bb[b * 6 + 3 + c] = v;
          }
        }
        const area = (from: number, to: number) => {
          const m = [Infinity, Infinity, Infinity, -Infinity, -Infinity, -Infinity]; let c = 0;
          for (let b = from; b < to; b++) {
            if (!bc[b]) continue;
            c += bc[b]!;
            for (let k = 0; k < 3; k++) { m[k] = Math.min(m[k]!, bb[b * 6 + k]!); m[k + 3] = Math.max(m[k + 3]!, bb[b * 6 + 3 + k]!); }
          }
          if (!c) return 0;
          const a = m[3]! - m[0]!, b2 = m[4]! - m[1]!, d = m[5]! - m[2]!;
          return c * (a * b2 + b2 * d + d * a);
        };
        let best = Infinity, bs = -1;
        for (let s = 1; s < BINS; s++) {
          const cost = area(0, s) + area(s, BINS);
          if (cost < best) { best = cost; bs = s; }
        }
        let j = first + cnt - 1; mid = first;
        while (mid <= j) {
          if (binOf(order[mid]!) < bs) mid++;
          else { const t = order[mid]!; order[mid] = order[j]!; order[j] = t; j--; }
        }
      }
      if (mid === first || mid === first + cnt) mid = first + (cnt >> 1);
      build(first, mid - first);
      const right = build(mid, first + cnt - mid);
      nodes[id * 2] = right;
      nodes[id * 2 + 1] = -1;
      return id;
    };
    if (n > 0) build(0, n); else { nodes.push(0, 0); bounds.push(0, 0, 0, 0, 0, 0); }
    this.bounds = Float32Array.from(bounds);
    this.nodes = Int32Array.from(nodes);
    this.tri = new Float32Array(n * 9);
    this.nrm = new Float32Array(n * 3);
    this.surf = new Uint8Array(n);
    for (let i = 0; i < n; i++) {
      const t = order[i]!;
      this.tri.set(src.subarray(t * 9, t * 9 + 9), i * 9);
      this.surf[i] = surfaces ? surfaces[t]! : 0;
      const o = i * 9, T = this.tri;
      const ux = T[o + 3]! - T[o]!, uy = T[o + 4]! - T[o + 1]!, uz = T[o + 5]! - T[o + 2]!;
      const vx = T[o + 6]! - T[o]!, vy = T[o + 7]! - T[o + 1]!, vz = T[o + 8]! - T[o + 2]!;
      const nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
      const l = Math.hypot(nx, ny, nz);
      this.nrm[i * 3] = nx / l; this.nrm[i * 3 + 1] = ny / l; this.nrm[i * 3 + 2] = nz / l;
    }
  }

  /**
   * Sweep a sphere from `o` along unit `d` for `maxDist`. A radius of 0 degenerates to a raycast.
   * Surfaces already overlapped at the start only count when the sphere moves further into them.
   */
  sweep(o: Vector3, d: Vector3, maxDist: number, r: number, hit: Hit): boolean {
    const { bounds: B, nodes: N, stack } = this;
    if (this.count === 0) return false;
    const ox = o.x, oy = o.y, oz = o.z, dx = d.x, dy = d.y, dz = d.z;
    const ix = 1 / (Math.abs(dx) < 1e-9 ? 1e-9 : dx), iy = 1 / (Math.abs(dy) < 1e-9 ? 1e-9 : dy), iz = 1 / (Math.abs(dz) < 1e-9 ? 1e-9 : dz);
    let best = maxDist, found = false, sp = 0;
    stack[sp++] = 0;
    while (sp > 0) {
      const id = stack[--sp]!, b = id * 6;
      let t0 = (B[b]! - r - ox) * ix, t1 = (B[b + 3]! + r - ox) * ix;
      let lo = t0 < t1 ? t0 : t1, hi = t0 < t1 ? t1 : t0;
      t0 = (B[b + 1]! - r - oy) * iy; t1 = (B[b + 4]! + r - oy) * iy;
      lo = Math.max(lo, t0 < t1 ? t0 : t1); hi = Math.min(hi, t0 < t1 ? t1 : t0);
      t0 = (B[b + 2]! - r - oz) * iz; t1 = (B[b + 5]! + r - oz) * iz;
      lo = Math.max(lo, t0 < t1 ? t0 : t1); hi = Math.min(hi, t0 < t1 ? t1 : t0);
      if (hi < 0 || lo > hi || lo > best) continue;
      const cnt = N[id * 2 + 1]!;
      if (cnt < 0) { stack[sp++] = N[id * 2]!; stack[sp++] = id + 1; continue; }
      const first = N[id * 2]!;
      for (let i = first; i < first + cnt; i++) {
        if (this.sweepTri(i, ox, oy, oz, dx, dy, dz, r, best)) {
          best = _t; found = true;
          hit.distance = _t;
          hit.normal.set(_nx, _ny, _nz);
          hit.point.set(ox + dx * _t - _nx * _c, oy + dy * _t - _ny * _c, oz + dz * _t - _nz * _c);
          hit.surface = this.surf[i]!;
        }
      }
    }
    return found;
  }

  private sweepTri(i: number, ox: number, oy: number, oz: number, dx: number, dy: number, dz: number, r: number, best: number): boolean {
    const T = this.tri, o = i * 9;
    const ax = T[o]!, ay = T[o + 1]!, az = T[o + 2]!;
    let nx = this.nrm[i * 3]!, ny = this.nrm[i * 3 + 1]!, nz = this.nrm[i * 3 + 2]!;
    let dist = (ox - ax) * nx + (oy - ay) * ny + (oz - az) * nz;
    if (dist < 0) { nx = -nx; ny = -ny; nz = -nz; dist = -dist; }
    const vn = dx * nx + dy * ny + dz * nz;
    if (vn >= 0 && dist >= r) return false;
    if (vn < -EPS) {
      let t = (dist - r) / -vn;
      if (t > best) return false;
      let c = r;
      if (t < 0) { t = 0; c = dist; }
      const px = ox + dx * t - nx * c, py = oy + dy * t - ny * c, pz = oz + dz * t - nz * c;
      if (inTriangle(T, o, px, py, pz, nx, ny, nz)) { _t = t; _nx = nx; _ny = ny; _nz = nz; _c = c; return true; }
      if (r === 0) return false;
    } else if (r === 0) return false;
    // Edge and vertex contacts.
    let ok = false;
    for (let e = 0; e < 3; e++) {
      const p = o + e * 3, q = o + ((e + 1) % 3) * 3;
      if (sweepSegment(ox, oy, oz, dx, dy, dz, r, T[p]!, T[p + 1]!, T[p + 2]!, T[q]!, T[q + 1]!, T[q + 2]!, best)) { best = _t; ok = true; }
    }
    return ok;
  }

  /** Accumulate the push needed to move a sphere out of the mesh. Returns the deepest penetration found. */
  depenetrate(p: Vector3, r: number, push: Vector3, normalOut?: Vector3): number {
    const { bounds: B, nodes: N, stack } = this;
    if (this.count === 0) return 0;
    let sp = 0, deepest = 0;
    stack[sp++] = 0;
    while (sp > 0) {
      const id = stack[--sp]!, b = id * 6;
      const x = p.x, y = p.y, z = p.z;
      if (x + r < B[b]! || y + r < B[b + 1]! || z + r < B[b + 2]! || x - r > B[b + 3]! || y - r > B[b + 4]! || z - r > B[b + 5]!) continue;
      const cnt = N[id * 2 + 1]!;
      if (cnt < 0) { stack[sp++] = N[id * 2]!; stack[sp++] = id + 1; continue; }
      const first = N[id * 2]!;
      for (let i = first; i < first + cnt; i++) {
        closestOnTriangle(this.tri, i * 9, p.x, p.y, p.z);
        const ex = p.x - _cx, ey = p.y - _cy, ez = p.z - _cz;
        const d2 = ex * ex + ey * ey + ez * ez;
        if (d2 >= r * r) continue;
        const d = Math.sqrt(d2);
        let nx: number, ny: number, nz: number;
        if (d > 1e-6) { nx = ex / d; ny = ey / d; nz = ez / d; } else { nx = this.nrm[i * 3]!; ny = this.nrm[i * 3 + 1]!; nz = this.nrm[i * 3 + 2]!; }
        const depth = r - d;
        p.x += nx * depth; p.y += ny * depth; p.z += nz * depth;
        push.x += nx * depth; push.y += ny * depth; push.z += nz * depth;
        if (depth > deepest) { deepest = depth; normalOut?.set(nx, ny, nz); }
      }
    }
    return deepest;
  }

  /** Closest triangle within `r`; used for grab checks. Returns distance or Infinity. */
  closest(p: Vector3, r: number, out: Hit, surfaceFilter = -1): number {
    const { bounds: B, nodes: N, stack } = this;
    let sp = 0, best = r;
    let found = false;
    if (this.count === 0) return Infinity;
    stack[sp++] = 0;
    while (sp > 0) {
      const id = stack[--sp]!, b = id * 6;
      if (p.x + best < B[b]! || p.y + best < B[b + 1]! || p.z + best < B[b + 2]! || p.x - best > B[b + 3]! || p.y - best > B[b + 4]! || p.z - best > B[b + 5]!) continue;
      const cnt = N[id * 2 + 1]!;
      if (cnt < 0) { stack[sp++] = N[id * 2]!; stack[sp++] = id + 1; continue; }
      const first = N[id * 2]!;
      for (let i = first; i < first + cnt; i++) {
        if (surfaceFilter >= 0 && this.surf[i] !== surfaceFilter) continue;
        closestOnTriangle(this.tri, i * 9, p.x, p.y, p.z);
        const d = Math.hypot(p.x - _cx, p.y - _cy, p.z - _cz);
        if (d < best) {
          best = d; found = true;
          out.distance = d; out.point.set(_cx, _cy, _cz); out.surface = this.surf[i]!;
          out.normal.set(p.x - _cx, p.y - _cy, p.z - _cz).divideScalar(d || 1);
        }
      }
    }
    return found ? best : Infinity;
  }
}

let _t = 0, _nx = 0, _ny = 0, _nz = 0, _c = 0, _cx = 0, _cy = 0, _cz = 0;

function inTriangle(T: Float32Array, o: number, px: number, py: number, pz: number, nx: number, ny: number, nz: number): boolean {
  let sign = 0;
  for (let e = 0; e < 3; e++) {
    const p = o + e * 3, q = o + ((e + 1) % 3) * 3;
    const ex = T[q]! - T[p]!, ey = T[q + 1]! - T[p + 1]!, ez = T[q + 2]! - T[p + 2]!;
    const wx = px - T[p]!, wy = py - T[p + 1]!, wz = pz - T[p + 2]!;
    const s = (ey * wz - ez * wy) * nx + (ez * wx - ex * wz) * ny + (ex * wy - ey * wx) * nz;
    if (s > 1e-7) { if (sign < 0) return false; sign = 1; } else if (s < -1e-7) { if (sign > 0) return false; sign = -1; }
  }
  return true;
}

/** Swept sphere against a segment treated as a capsule (cylinder body plus end-cap spheres). */
function sweepSegment(ox: number, oy: number, oz: number, dx: number, dy: number, dz: number, r: number,
  ax: number, ay: number, az: number, bx: number, by: number, bz: number, best: number): boolean {
  const ex = bx - ax, ey = by - ay, ez = bz - az, mx = ox - ax, my = oy - ay, mz = oz - az;
  const ee = ex * ex + ey * ey + ez * ez, me = mx * ex + my * ey + mz * ez, de = dx * ex + dy * ey + dz * ez;
  // Start overlap.
  let s = me / ee; s = s < 0 ? 0 : s > 1 ? 1 : s;
  let qx = mx - ex * s, qy = my - ey * s, qz = mz - ez * s;
  let q2 = qx * qx + qy * qy + qz * qz;
  if (q2 < r * r) {
    if (qx * dx + qy * dy + qz * dz >= 0 || q2 < 1e-12) return false;
    const l = Math.sqrt(q2);
    _t = 0; _nx = qx / l; _ny = qy / l; _nz = qz / l; _c = l;
    return true;
  }
  const a = ee - de * de, k = ee * (mx * mx + my * my + mz * mz - r * r) - me * me;
  let t = Infinity;
  if (a > 1e-9) {
    const b = ee * (mx * dx + my * dy + mz * dz) - de * me, disc = b * b - a * k;
    if (disc < 0) return false;
    t = (-b - Math.sqrt(disc)) / a;
    s = (me + t * de) / ee;
    if (t < 0 || s < 0 || s > 1) t = Infinity;
  }
  if (t === Infinity) {
    for (let cap = 0; cap < 2; cap++) {
      const cx = cap ? ox - bx : mx, cy = cap ? oy - by : my, cz = cap ? oz - bz : mz;
      const b = cx * dx + cy * dy + cz * dz, disc = b * b - (cx * cx + cy * cy + cz * cz - r * r);
      if (b >= 0 || disc < 0) continue;
      const tc = -b - Math.sqrt(disc);
      if (tc >= 0 && tc < t) { t = tc; s = cap; }
    }
  }
  if (t > best) return false;
  qx = mx + dx * t - ex * s; qy = my + dy * t - ey * s; qz = mz + dz * t - ez * s;
  q2 = Math.sqrt(qx * qx + qy * qy + qz * qz);
  _t = t; _nx = qx / q2; _ny = qy / q2; _nz = qz / q2; _c = r;
  return true;
}

function closestOnTriangle(T: Float32Array, o: number, px: number, py: number, pz: number): void {
  const ax = T[o]!, ay = T[o + 1]!, az = T[o + 2]!, bx = T[o + 3]!, by = T[o + 4]!, bz = T[o + 5]!, cx = T[o + 6]!, cy = T[o + 7]!, cz = T[o + 8]!;
  const abx = bx - ax, aby = by - ay, abz = bz - az, acx = cx - ax, acy = cy - ay, acz = cz - az;
  const apx = px - ax, apy = py - ay, apz = pz - az;
  const d1 = abx * apx + aby * apy + abz * apz, d2 = acx * apx + acy * apy + acz * apz;
  if (d1 <= 0 && d2 <= 0) { _cx = ax; _cy = ay; _cz = az; return; }
  const bpx = px - bx, bpy = py - by, bpz = pz - bz;
  const d3 = abx * bpx + aby * bpy + abz * bpz, d4 = acx * bpx + acy * bpy + acz * bpz;
  if (d3 >= 0 && d4 <= d3) { _cx = bx; _cy = by; _cz = bz; return; }
  const vc = d1 * d4 - d3 * d2;
  if (vc <= 0 && d1 >= 0 && d3 <= 0) { const v = d1 / (d1 - d3); _cx = ax + abx * v; _cy = ay + aby * v; _cz = az + abz * v; return; }
  const cpx = px - cx, cpy = py - cy, cpz = pz - cz;
  const d5 = abx * cpx + aby * cpy + abz * cpz, d6 = acx * cpx + acy * cpy + acz * cpz;
  if (d6 >= 0 && d5 <= d6) { _cx = cx; _cy = cy; _cz = cz; return; }
  const vb = d5 * d2 - d1 * d6;
  if (vb <= 0 && d2 >= 0 && d6 <= 0) { const w = d2 / (d2 - d6); _cx = ax + acx * w; _cy = ay + acy * w; _cz = az + acz * w; return; }
  const va = d3 * d6 - d5 * d4;
  if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) {
    const w = (d4 - d3) / (d4 - d3 + (d5 - d6)); _cx = bx + (cx - bx) * w; _cy = by + (cy - by) * w; _cz = bz + (cz - bz) * w; return;
  }
  const k = 1 / (va + vb + vc), v = vb * k, w = vc * k;
  _cx = ax + abx * v + acx * w; _cy = ay + aby * v + acy * w; _cz = az + abz * v + acz * w;
}

/** A rigid mesh that moves at runtime (doors, lifts, swinging lamps). */
export class DynamicBody {
  readonly mesh: TriMesh;
  readonly matrix = new Matrix4();
  readonly inverse = new Matrix4();
  enabled = true;
  /** World velocity at the body origin, inherited by anything standing on or holding it. */
  readonly velocity = new Vector3();
  constructor(mesh: TriMesh) { this.mesh = mesh; }
  setMatrix(m: Matrix4): void { this.matrix.copy(m); this.inverse.copy(m).invert(); }
}

const _lo = new Vector3(), _ld = new Vector3(), _dir = new Vector3(), _push = new Vector3(), _n = new Vector3();
const _tmpHit = new Hit();

export class CollisionWorld {
  statics: TriMesh[] = [];
  bodies: DynamicBody[] = [];

  /** Unity-style SphereCast with a displacement vector plus extra reach. */
  sphereCast(start: Vector3, radius: number, motion: Vector3, extra: number, hit: Hit): boolean {
    const len = motion.length();
    if (len < 1e-8) return false;
    _dir.copy(motion).divideScalar(len);
    return this.cast(start, _dir, len + extra, radius, hit);
  }

  raycast(start: Vector3, motion: Vector3, extra: number, hit: Hit): boolean { return this.sphereCast(start, 0, motion, extra, hit); }

  cast(start: Vector3, dir: Vector3, dist: number, radius: number, hit: Hit): boolean {
    let found = false, best = dist;
    for (const m of this.statics) {
      if (m.sweep(start, dir, best, radius, hit)) { found = true; best = hit.distance; hit.body = null; }
    }
    for (const b of this.bodies) {
      if (!b.enabled) continue;
      _lo.copy(start).applyMatrix4(b.inverse);
      _ld.copy(dir).transformDirection(b.inverse);
      if (b.mesh.sweep(_lo, _ld, best, radius, _tmpHit)) {
        found = true; best = _tmpHit.distance;
        hit.distance = best; hit.surface = _tmpHit.surface; hit.body = b;
        hit.point.copy(_tmpHit.point).applyMatrix4(b.matrix);
        hit.normal.copy(_tmpHit.normal).transformDirection(b.matrix);
      }
    }
    return found;
  }

  /** Push a sphere out of all geometry in place. `normalOut` receives the normal of the deepest contact. */
  depenetrate(p: Vector3, radius: number, normalOut?: Vector3): number {
    let deepest = 0;
    for (const m of this.statics) deepest = Math.max(deepest, m.depenetrate(p, radius, _push, normalOut));
    for (const b of this.bodies) {
      if (!b.enabled) continue;
      _lo.copy(p).applyMatrix4(b.inverse);
      const d = b.mesh.depenetrate(_lo, radius, _push, _n);
      if (d > 0) { p.copy(_lo.applyMatrix4(b.matrix)); if (d > deepest) { deepest = d; normalOut?.copy(_n).transformDirection(b.matrix); } }
    }
    return deepest;
  }

  closest(p: Vector3, radius: number, out: Hit, surfaceFilter = -1): boolean {
    let best = Infinity;
    for (const m of this.statics) {
      const d = m.closest(p, Math.min(radius, best), _tmpHit, surfaceFilter);
      if (d < best) { best = d; out.distance = d; out.point.copy(_tmpHit.point); out.normal.copy(_tmpHit.normal); out.surface = _tmpHit.surface; out.body = null; }
    }
    for (const b of this.bodies) {
      if (!b.enabled) continue;
      _lo.copy(p).applyMatrix4(b.inverse);
      const d = b.mesh.closest(_lo, Math.min(radius, best), _tmpHit, surfaceFilter);
      if (d < best) { best = d; out.distance = d; out.point.copy(_tmpHit.point).applyMatrix4(b.matrix); out.normal.copy(_tmpHit.normal).transformDirection(b.matrix); out.surface = _tmpHit.surface; out.body = b; }
    }
    return best < Infinity;
  }

  lineOfSight(a: Vector3, b: Vector3): boolean {
    _ld.subVectors(b, a);
    const len = _ld.length();
    if (len < 1e-4) return true;
    _dir.copy(_ld).divideScalar(len);
    return !this.cast(a, _dir, len, 0, _losHit);
  }
}
const _losHit = new Hit();

/** Axis-aligned or rotated box as raw triangles, for tests and simple bodies. */
export function boxTriangles(cx: number, cy: number, cz: number, sx: number, sy: number, sz: number): { positions: number[]; indices: number[] } {
  const x = sx / 2, y = sy / 2, z = sz / 2;
  const positions: number[] = [];
  for (let i = 0; i < 8; i++) positions.push(cx + (i & 1 ? x : -x), cy + (i & 2 ? y : -y), cz + (i & 4 ? z : -z));
  const indices = [0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5];
  return { positions, indices };
}

export function mergeTriangles(parts: { positions: ArrayLike<number>; indices: ArrayLike<number>; surface?: number }[]): TriMesh {
  const p: number[] = [], idx: number[] = [], s: number[] = [];
  for (const m of parts) {
    const base = p.length / 3;
    for (let i = 0; i < m.positions.length; i++) p.push(m.positions[i]!);
    for (let i = 0; i < m.indices.length; i++) idx.push(m.indices[i]! + base);
    for (let i = 0; i < m.indices.length / 3; i++) s.push(m.surface ?? 0);
  }
  return new TriMesh(p, idx, s);
}
