// Checks the baked visibility table of a level and fills in what the baker's random rays missed.
// For every cell and every chunk it cannot see yet, rays are aimed at the chunk's real surfaces.
// Usage: node tools/pvs.ts [yellow pipes baths lobby] [--rays 5000]   (LEVELS_DIR=folder for maps kept somewhere else)
import { readFileSync, writeFileSync } from 'node:fs';
import { availableParallelism } from 'node:os';
import { pathToFileURL } from 'node:url';
import { isMainThread, parentPort, Worker, workerData } from 'node:worker_threads';
import { Vector3 } from 'three';
import { LevelData } from '../shared/level/format.ts';
import { CollisionWorld } from '../shared/physics/collision.ts';

const file = (n: string): URL => process.env.LEVELS_DIR ? pathToFileURL(`${process.env.LEVELS_DIR}/${n}.lvl`) : new URL(`../client/public/assets/levels/${n}.lvl`, import.meta.url);
const open = (n: string): { raw: Buffer; d: LevelData } => { const raw = readFileSync(file(n)), ab = raw.buffer.slice(raw.byteOffset, raw.byteOffset + raw.length) as ArrayBuffer; return { raw, d: new LevelData(ab) }; };

/** Big maps with an outside cull rooms and grounds apart: two bits for each square instead of one. */
const layersOf = (p: object): number => (p as { layers?: number }).layers ?? 1;
interface Job { name: string; rays: number; from: number; step: number }
function scan(j: Job): [number, number][] {
  const { d } = open(j.name), P = d.head.pvs, w = new CollisionWorld(); w.statics.push(d.collision(true)); const lay = layersOf(P), nc = P.cx * P.cz * lay; let seed = 1234567 + j.from; const rnd = (): number => (seed = (seed * 48271) % 2147483647) / 2147483647;
  // surfaces of each chunk, area weighted
  const tris: number[][] = Array.from({ length: nc }, () => []), acc: number[][] = Array.from({ length: nc }, () => []), a = new Vector3(), b = new Vector3(), c = new Vector3(), n = new Vector3();
  for (const m of d.head.meshes) {
    if (m.k === 'dc' || m.c < 0 || m.c >= nc) continue; const q16 = new Int16Array(d.buf, d.base + m.p, m.n * 4), pos = new Float32Array(m.n * 3), idx = m.w ? new Uint32Array(d.buf, d.base + m.idx, m.i) : new Uint16Array(d.buf, d.base + m.idx, m.i), T = tris[m.c]!, A = acc[m.c]!; for (let i = 0; i < m.n; i++) for (let k = 0; k < 3; k++) pos[i * 3 + k] = q16[i * 4 + k]! / ((m as { st?: number }).st ?? 1000) + ((m as { at?: number[] }).at ?? d.head.center)[k]!;
    for (let i = 0; i < m.i; i += 3) { a.fromArray(pos, idx[i]! * 3); b.fromArray(pos, idx[i + 1]! * 3); c.fromArray(pos, idx[i + 2]! * 3); const ar = n.subVectors(b, a).cross(c.clone().sub(a)).length(); if (ar < 1e-4) continue; T.push(a.x, a.y, a.z, b.x, b.y, b.z, c.x, c.y, c.z); A.push((A.at(-1) ?? 0) + ar); }
  }
  const out: [number, number][] = [], o = new Vector3(), t = new Vector3(), e1 = new Vector3(), e2 = new Vector3();
  for (let cell = j.from; cell < P.nx * P.nz; cell += j.step) {
    const ci = cell % P.nx, cj = Math.floor(cell / P.nx), at: { x: number; z: number; f: number; h: number }[] = []; for (let u = 0; u < 5; u++) for (let v = 0; v < 5; v++) { const x = (ci + (u + 0.5) / 5) * P.cell, z = (cj + (v + 0.5) / 5) * P.cell, zn = d.head.zones[d.zoneAt(x, z)]; if (zn && d.zoneAt(x, z)) at.push({ x, z, f: zn.floor_y ?? 0, h: zn.h }); } if (!at.length) continue;
    for (let q = 0; q < nc; q++) {
      if (d.pvs[cell * P.stride + (q >> 3)]! & (1 << (q & 7)) || !tris[q]!.length) continue; const T = tris[q]!, A = acc[q]!, top = A.at(-1)!;
      for (let r = 0; r < j.rays; r++) {
        const s = at[(rnd() * at.length) | 0]!; o.set(s.x + (rnd() - 0.5) * 0.7, s.f + 0.15 + rnd() * Math.min(s.h > 8.4 && lay > 1 ? 8 : 2.6, s.h - 0.25), s.z + (rnd() - 0.5) * 0.7); const g = rnd() * top; let lo = 0, hi = A.length - 1; while (lo < hi) { const m = (lo + hi) >> 1; if (A[m]! < g) lo = m + 1; else hi = m; } const k = lo * 9;
        a.fromArray(T, k); e1.fromArray(T, k + 3).sub(a); e2.fromArray(T, k + 6).sub(a); let u = rnd(), v = rnd(); if (u + v > 1) { u = 1 - u; v = 1 - v; } t.copy(a).addScaledVector(e1, u).addScaledVector(e2, v); n.crossVectors(e1, e2).normalize(); const f = n.dot(e1.subVectors(o, t)); if (f <= 0) continue; t.addScaledVector(n, 0.03);
        if (w.lineOfSight(o, t)) { out.push([cell, q]); break; }
      }
    }
  }
  return out;
}

if (!isMainThread) parentPort!.postMessage(scan(workerData as Job));
else {
  const av = process.argv.slice(2), ri = av.indexOf('--rays'), rays = ri >= 0 ? Number(av[ri + 1]) : 5000, names = av.filter((x, i) => !x.startsWith('--') && (ri < 0 || i !== ri + 1)), N = availableParallelism();
  for (const name of names.length ? names : ['lobby', 'yellow', 'pipes', 'baths']) {
    const t0 = Date.now(), parts = await Promise.all(Array.from({ length: N }, (_, i) => new Promise<[number, number][]>((ok, no) => { const w = new Worker(new URL(import.meta.url), { workerData: { name, rays, from: i, step: N } satisfies Job }); w.once('message', ok); w.once('error', no); })));
    const { raw, d } = open(name), P = d.head.pvs, base = d.base + P.o, count = (): number => { let k = 0, m = 0; for (let c = 0; c < P.nx * P.nz; c++) { let s = 0; for (let q = 0; q < P.cx * P.cz * layersOf(P); q++) if (raw[base + c * P.stride + (q >> 3)]! & (1 << (q & 7))) s++; if (s) { k += s; m++; } } return k / m; }, before = count(), found = parts.flat();
    // A neighbour's view counts too, so nothing pops while crossing a cell border.
    for (const [c, q] of found) { const i = c % P.nx, z = Math.floor(c / P.nx); for (const [x, y] of [[i, z], [i - 1, z], [i + 1, z], [i, z - 1], [i, z + 1]] as const) { if (x < 0 || y < 0 || x >= P.nx || y >= P.nz) continue; const k = base + (y * P.nx + x) * P.stride; let any = 0; for (let b = 0; b < P.stride; b++) any |= raw[k + b]!; if (any) raw[k + (q >> 3)]! |= 1 << (q & 7); } }
    writeFileSync(file(name), raw); console.log(`${name}: ${found.length} missed views added, ${before.toFixed(1)} -> ${count().toFixed(1)} chunks per cell, ${((Date.now() - t0) / 1000).toFixed(0)} s`);
  }
}
