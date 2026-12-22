import * as THREE from 'three';
import { LevelData, type MeshRec, type ZoneDef } from '../../../shared/level/format.ts';
import type { CollisionWorld } from '../../../shared/physics/collision.ts';
import type { Assets } from './assets.ts';
import { emissiveMaterial, G, MAX_ZONES, uber, type Ambient } from './uber.ts';
import { signTexture } from './signs.ts';
import { waterMaterial } from './water.ts';

/** A loaded, renderable level with visibility culling and light probes. */
export class LevelView {
  readonly data: LevelData;
  readonly group = new THREE.Group();
  readonly world: CollisionWorld;
  /** Chunk meshes that cast into the torch shadow map. */
  readonly casters: THREE.Mesh[] = [];
  private readonly chunks: THREE.Mesh[][] = [];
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
    const nChunks = h.pvs.cx * h.pvs.cz;
    for (let i = 0; i < nChunks; i++) this.chunks.push([]);
    const S = new THREE.Matrix4().makeScale(0.001, 0.001, 0.001).setPosition(...h.center);

    await Promise.all(h.meshes.map(async (m) => {
      const g = new THREE.BufferGeometry();
      g.setAttribute('position', new THREE.BufferAttribute(new Int16Array(buf, base + m.p, m.n * 4), 4));
      const nr = new THREE.InterleavedBuffer(new Int8Array(buf, base + m.nr, m.n * 4), 4);
      g.setAttribute('normal', new THREE.InterleavedBufferAttribute(nr, 3, 0, true));
      g.setAttribute('zone', new THREE.InterleavedBufferAttribute(nr, 1, 3, false));
      g.setAttribute('uv', new THREE.BufferAttribute(new Uint16Array(buf, base + m.uv, m.n * 2), 2, true));
      if (m.lm !== undefined) g.setAttribute('lm', new THREE.BufferAttribute(new Uint16Array(buf, base + m.lm, m.n * 2), 2, true));
      if (m.cl !== undefined) g.setAttribute('cl', new THREE.BufferAttribute(new Uint8Array(buf, base + m.cl, m.n * 4), 4, true));
      g.setIndex(new THREE.BufferAttribute(m.w ? new Uint32Array(buf, base + m.idx, m.i) : new Uint16Array(buf, base + m.idx, m.i), 1));
      const b = m.box as [number, number, number, number, number, number];
      const c = h.center;
      g.boundingBox = new THREE.Box3(new THREE.Vector3((b[0] - c[0]) * 1000, b[1] * 1000, (b[2] - c[2]) * 1000), new THREE.Vector3((b[3] - c[0]) * 1000, b[4] * 1000, (b[5] - c[2]) * 1000));
      g.boundingSphere = g.boundingBox.getBoundingSphere(new THREE.Sphere());
      const mesh = new THREE.Mesh(g, await matFor(m));
      mesh.matrixAutoUpdate = false; mesh.matrix.copy(S); mesh.matrixWorld.copy(S);
      mesh.renderOrder = m.k === 'dc' ? 2 : 0;
      this.chunks[m.c]!.push(mesh);
      this.group.add(mesh);
      this.disposables.push(g);
      if (m.k !== 'dc' && m.k !== 'em') this.casters.push(mesh);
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
    const UV = 65535 / 1024;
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
    for (let c = 0; c < this.chunks.length; c++) {
      const on = !any || (V[o + (c >> 3)]! & (1 << (c & 7))) !== 0;
      if (on) this.visibleChunks++;
      for (const m of this.chunks[c]!) m.visible = on;
    }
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
