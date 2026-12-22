import * as THREE from 'three';
import { LevelData, type MeshRec, type ZoneDef } from '../../../shared/level/format.ts';
import type { CollisionWorld } from '../../../shared/physics/collision.ts';
import type { Assets } from './assets.ts';
import { emissiveMaterial, G, MAX_ZONES, uber, type Ambient } from './uber.ts';
import { signTexture } from './signs.ts';
import { waterMaterial } from './water.ts';

export interface Part { start: number; count: number; chunk: number; box: THREE.Box3; on: boolean }
const _pv = new THREE.Matrix4(), _fr = new THREE.Frustum(), _cp = new THREE.Vector3();
/**
 * All the chunks of one material. three.js submits anything flagged as a batched mesh through WEBGL_multi_draw (or a loop
 * where that is missing); the vertices are already in place, so only the list of index ranges has to change per view.
 */
export class ChunkMesh extends THREE.Mesh {
  readonly isBatchedMesh = true; readonly _colorsTexture = null; readonly _matricesTexture = null; readonly _indirectTexture = null; _multiDrawCount = 0; readonly _multiDrawInstances = null; readonly _multiDrawStarts: Int32Array; readonly _multiDrawCounts: Int32Array; readonly parts: Part[]; private readonly order: Part[] = []; private readonly far = new Map<Part, number>();
  constructor(g: THREE.BufferGeometry, m: THREE.Material, parts: Part[]) { super(g, m); this.parts = parts; this._multiDrawStarts = new Int32Array(parts.length); this._multiDrawCounts = new Int32Array(parts.length); this.frustumCulled = false; }
  /** Cull and sort front to back for whichever camera is about to draw: either eye, the lamp, or the environment probe. */
  /** Replaces the camera's own frustum, for views through a mirror. Writes the eye position it used. */
  view: ((cam: THREE.Camera, out: THREE.Frustum, eye: THREE.Vector3) => void) | null = null;
  override onBeforeRender = (_r: THREE.WebGLRenderer, _s: THREE.Scene, cam: THREE.Camera): void => {
    if (this.view) this.view(cam, _fr, _cp); else { _fr.setFromProjectionMatrix(_pv.multiplyMatrices(cam.projectionMatrix, cam.matrixWorldInverse)); _cp.setFromMatrixPosition(cam.matrixWorld); } const L = this.order; L.length = 0; for (const q of this.parts) if (q.on && _fr.intersectsBox(q.box)) { this.far.set(q, q.box.distanceToPoint(_cp)); L.push(q); }
    L.sort((a, b) => this.far.get(a)! - this.far.get(b)!); for (let i = 0; i < L.length; i++) { this._multiDrawStarts[i] = L[i]!.start; this._multiDrawCounts[i] = L[i]!.count; } this._multiDrawCount = L.length;
  };
}

/** A loaded, renderable level with visibility culling and light probes. */
export class LevelView {
  readonly data: LevelData;
  readonly group = new THREE.Group();
  readonly world: CollisionWorld;
  /** Chunk meshes that cast into the torch shadow map. */
  readonly casters: THREE.Mesh[] = [];
  readonly batches: ChunkMesh[] = [];
  private readonly disposables: { dispose(): void }[] = [];
  private lastCell = -2;
  visibleChunks = 0;
  readonly zonePower = new Float32Array(MAX_ZONES).fill(1);

  private constructor(data: LevelData) {
    this.data = data;
    this.world = data.world();
    this.group.name = 'level:' + data.head.name;
  }

  static async load(name: string, assets: Assets): Promise<LevelView> {
    const data = new LevelData(await assets.binary(`levels/${name}.lvl`));
    const v = new LevelView(data);
    await v.build(assets);
    return v;
  }

  private async build(assets: Assets): Promise<void> {
    const h = this.data.head, base = this.data.base, buf = this.data.buf;
    const [lm, dir, macro] = await Promise.all([assets.texture(`levels/${h.name}_lm`, { srgb: true, repeat: false }), assets.texture(`levels/${h.name}_dir`, { repeat: false }), assets.texture('tex/macro_c')]);
    lm.anisotropy = dir.anisotropy = 1;
    G.macroMap.value = macro;
    this.lm = lm; this.dir = dir;

    const mats = new Map<string, Promise<THREE.Material>>();
    const matFor = (m: MeshRec): Promise<THREE.Material> => {
      const key = m.k + ':' + m.m;
      let p = mats.get(key);
      if (!p) { p = this.material(m, assets); mats.set(key, p); }
      return p;
    };
    const S = new THREE.Matrix4().makeScale(0.001, 0.001, 0.001).setPosition(...h.center);
    // Every chunk of one material goes into one set of buffers and is drawn with a single multi-draw call.
    const bins = new Map<string, MeshRec[]>();
    for (const m of h.meshes) { const k = m.k + ':' + m.m, l = bins.get(k); if (l) l.push(m); else bins.set(k, [m]); }
    await Promise.all([...bins.values()].map(async (list) => {
      const mat = await matFor(list[0]!), g = new THREE.BufferGeometry(), nv = list.reduce((a, m) => a + m.n, 0), ni = list.reduce((a, m) => a + m.i, 0), has = (k: 'lm' | 'cl'): boolean => list[0]![k] !== undefined;
      const pos = new Int16Array(nv * 4), nor = new Int8Array(nv * 4), uv = new Uint16Array(nv * 2), lmUv = has('lm') ? new Uint16Array(nv * 2) : null, col = has('cl') ? new Uint8Array(nv * 4) : null, idx = nv > 65535 ? new Uint32Array(ni) : new Uint16Array(ni), parts: Part[] = []; let v = 0, i = 0;
      for (const m of list) {
        pos.set(new Int16Array(buf, base + m.p, m.n * 4), v * 4); nor.set(new Int8Array(buf, base + m.nr, m.n * 4), v * 4); uv.set(new Uint16Array(buf, base + m.uv, m.n * 2), v * 2); if (lmUv) lmUv.set(new Uint16Array(buf, base + m.lm!, m.n * 2), v * 2); if (col) col.set(new Uint8Array(buf, base + m.cl!, m.n * 4), v * 4);
        const src = m.w ? new Uint32Array(buf, base + m.idx, m.i) : new Uint16Array(buf, base + m.idx, m.i); for (let k = 0; k < m.i; k++) idx[i + k] = src[k]! + v; const q = m.box as number[]; parts.push({ start: i * idx.BYTES_PER_ELEMENT, count: m.i, chunk: m.c, box: new THREE.Box3(new THREE.Vector3(q[0], q[1], q[2]), new THREE.Vector3(q[3], q[4], q[5])), on: true }); v += m.n; i += m.i;
      }
      g.setAttribute('position', new THREE.BufferAttribute(pos, 4)); const nr = new THREE.InterleavedBuffer(nor, 4); g.setAttribute('normal', new THREE.InterleavedBufferAttribute(nr, 3, 0, true)); g.setAttribute('zone', new THREE.InterleavedBufferAttribute(nr, 1, 3, false)); g.setAttribute('uv', new THREE.BufferAttribute(uv, 2, true)); if (lmUv) g.setAttribute('lm', new THREE.BufferAttribute(lmUv, 2, true)); if (col) g.setAttribute('cl', new THREE.BufferAttribute(col, 4, true)); g.setIndex(new THREE.BufferAttribute(idx, 1));
      const mesh = new ChunkMesh(g, mat, parts), kind = list[0]!.k; mesh.matrixAutoUpdate = false; mesh.matrix.copy(S); mesh.matrixWorld.copy(S); mesh.renderOrder = kind === 'dc' ? 2 : 0; this.batches.push(mesh); this.group.add(mesh); this.disposables.push(g); if (kind !== 'dc' && kind !== 'em') this.casters.push(mesh);
    }));
    for (const m of mats.values()) this.disposables.push(await m);

    for (const w of h.water) {
      const g = new THREE.PlaneGeometry(w.x1 - w.x0, w.z1 - w.z0, w.kind === 'puddle' ? 1 : 24, w.kind === 'puddle' ? 1 : 24).rotateX(-Math.PI / 2);
      const m = waterMaterial(w.kind, this.data);
      const mesh = new THREE.Mesh(g, m);
      mesh.position.set((w.x0 + w.x1) / 2, w.y, (w.z0 + w.z1) / 2); mesh.updateMatrixWorld(); mesh.renderOrder = 3; mesh.name = 'water';
      this.group.add(mesh); this.waters.push(mesh); this.disposables.push(g, m);
    }
  }
  readonly waters: THREE.Mesh[] = [];
  private lm!: THREE.Texture; private dir!: THREE.Texture;

  private async material(m: MeshRec, assets: Assets): Promise<THREE.Material> {
    const h = this.data.head;
    if (m.k === 'em') {
      if (m.m === 'fluoro' || m.m === 'fluoro_off') return emissiveMaterial(null, 'panel');
      if (m.m === 'sky') return emissiveMaterial(null, 'plain');
      if (m.m === 'crt') return emissiveMaterial(null, 'crt');
      if (m.m.startsWith('sign_')) return emissiveMaterial(signTexture(m.m.slice(5)), 'plain');
      return emissiveMaterial(null, 'plain');
    }
    if (m.m === 'props' || m.m === 'propsA') return uber({ mode: 'vc', ...(await assets.pbr(`levels/${h.name}_props`)), alphaTest: m.m === 'propsA', doubleSided: m.m === 'propsA', grime: 0.35 });
    if (m.k === 'dc') {
      const flat = await assets.pbr('tex/plaster');
      return uber({ mode: 'lm', ...flat, map: await assets.texture('tex/decals', { srgb: true }), decal: true, normal: 0.15, macro: false });
    }
    const d = h.materials[m.m]!;
    const UV = (65535 / 1024) * (d.tex === 'carpet' ? 1.7 : 1);
    return uber({ mode: m.k, ...(await assets.pbr('tex/' + d.tex)), tint: d.tint, rough: d.rough, metal: d.metal, uvScale: [UV, UV] });
  }

  /** Point the shared lighting uniforms at this level. */
  activate(): void {
    G.lmMap.value = this.lm; G.dirMap.value = this.dir; G.lmScale.value = this.data.head.lmScale;
    G.zonePow.value.set(this.zonePower);
  }

  /** Hide every chunk that cannot be seen from the camera's cell. */
  cull(x: number, z: number): void {
    const p = this.data.head.pvs;
    const i = Math.min(p.nx - 1, Math.max(0, Math.floor(x / p.cell))), j = Math.min(p.nz - 1, Math.max(0, Math.floor(z / p.cell)));
    const cell = j * p.nx + i;
    if (cell === this.lastCell) return;
    this.lastCell = cell;
    const o = cell * p.stride, V = this.data.pvs;
    let any = 0;
    for (let k = 0; k < p.stride; k++) any |= V[o + k]!;
    this.visibleChunks = 0;
    const see = (c: number): boolean => !any || (V[o + (c >> 3)]! & (1 << (c & 7))) !== 0;
    for (let c = 0; c < p.cx * p.cz; c++) if (see(c)) this.visibleChunks++;
    for (const b of this.batches) { let n = 0; for (const q of b.parts) if ((q.on = see(q.chunk))) n++; b.visible = n > 0; }
  }

  zone(x: number, z: number): (ZoneDef & { id: number }) | null {
    const id = this.data.zoneAt(x, z), d = this.data.head.zones[id];
    return d ? { ...d, id } : null;
  }

  /** Trilinear ambient-cube lookup, scaled by the zone's current power. */
  sampleProbes(p: THREE.Vector3, out: Ambient): void {
    const g = this.data.head.probes, D = this.data.probes, S = this.data.head.lmScale;
    const fx = Math.min(g.nx - 1.001, Math.max(0, p.x / g.step - 0.5)), fz = Math.min(g.nz - 1.001, Math.max(0, p.z / g.step - 0.5));
    let a = 0; while (a < g.ys.length - 2 && p.y > g.ys[a + 1]!) a++;
    const b = Math.min(a + 1, g.ys.length - 1);
    const ty = a === b ? 0 : Math.min(1, Math.max(0, (p.y - g.ys[a]!) / (g.ys[b]! - g.ys[a]!)));
    const i = Math.floor(fx), j = Math.floor(fz), tx = fx - i, tz = fz - j;
    const z = this.data.zoneAt(p.x, p.z), pw = G.zonePow.value[z] ?? 1, zt = G.zoneTint.value[z];
    for (let k = 0; k < 6; k++) out[k]!.set(0, 0, 0);
    for (let c = 0; c < 8; c++) {
      const w = (c & 1 ? tx : 1 - tx) * (c & 2 ? tz : 1 - tz) * (c & 4 ? ty : 1 - ty);
      if (w < 1e-4) continue;
      const o = (((c & 4 ? b : a) * g.nz + j + (c & 2 ? 1 : 0)) * g.nx + i + (c & 1 ? 1 : 0)) * 18;
      for (let k = 0; k < 6; k++) {
        const r = D[o + k * 3]! / 255, q = D[o + k * 3 + 1]! / 255, u = D[o + k * 3 + 2]! / 255, s = w * S * pw;
        out[k]!.x += r * r * s * (zt?.r ?? 1); out[k]!.y += q * q * s * (zt?.g ?? 1); out[k]!.z += u * u * s * (zt?.b ?? 1);
      }
    }
  }

  dispose(): void { for (const d of this.disposables) d.dispose(); this.group.removeFromParent(); }
}
