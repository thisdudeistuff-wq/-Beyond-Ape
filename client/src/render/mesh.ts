import * as THREE from 'three';
import type { Assets } from './assets.ts';
import { newAmbient, uber, type Ambient, type UberOpts } from './uber.ts';

interface Head {
  name: string; n: number; bones: { n: string; p: number; at: [number, number, number] }[]; lods: Record<string, [number, number]>[]; tris: number[]; box: number[];
  p: number; nr: number; uv: number; si: number; sw: number; idx: number; wide: boolean; i: number; [k: string]: unknown;
}
/** Geometry, skeleton layout and textures of one character or relic. Level-of-detail variants share a vertex buffer. */
export class MeshAsset {
  readonly head: Head;
  readonly lods: Record<string, THREE.BufferGeometry>[] = [];
  readonly tex: { map: THREE.Texture; normalMap: THREE.Texture; ormMap: THREE.Texture };
  readonly inverses: THREE.Matrix4[];
  readonly skinned: boolean;

  private constructor(buf: ArrayBuffer, tex: MeshAsset['tex']) {
    const dv = new DataView(buf); if (dv.getUint32(0, true) !== 0x314d4142) throw new Error('not a mesh file');
    const n = dv.getUint32(4, true), b = 8 + n, h = (this.head = JSON.parse(new TextDecoder().decode(new Uint8Array(buf, 8, n))) as Head);
    this.tex = tex; this.skinned = h.bones.length > 1;
    const A = (a: THREE.TypedArray, s: number, norm = false) => new THREE.BufferAttribute(a, s, norm);
    const nr = new THREE.InterleavedBuffer(new Int8Array(buf, b + h.nr, h.n * 4), 4);
    const attrs: [string, THREE.BufferAttribute | THREE.InterleavedBufferAttribute][] = [['position', A(new Float32Array(buf, b + h.p, h.n * 3), 3)], ['normal', new THREE.InterleavedBufferAttribute(nr, 3, 0, true)], ['uv', A(new Uint16Array(buf, b + h.uv, h.n * 2), 2, true)]];
    if (this.skinned) attrs.push(['skinIndex', A(new Uint8Array(buf, b + h.si, h.n * 4), 4)], ['skinWeight', A(new Uint8Array(buf, b + h.sw, h.n * 4), 4, true)]);
    const idx = h.wide ? new Uint32Array(buf, b + h.idx, h.i) : new Uint16Array(buf, b + h.idx, h.i);
    const sph = new THREE.Sphere(new THREE.Vector3((h.box[0]! + h.box[3]!) / 2, (h.box[1]! + h.box[4]!) / 2, (h.box[2]! + h.box[5]!) / 2), Math.hypot(h.box[3]! - h.box[0]!, h.box[4]! - h.box[1]!, h.box[5]! - h.box[2]!) / 2);
    for (const l of h.lods) {
      const r: Record<string, THREE.BufferGeometry> = {};
      for (const [g, [o, c]] of Object.entries(l)) { const geo = new THREE.BufferGeometry(); for (const [k, a] of attrs) geo.setAttribute(k, a); geo.setIndex(A(idx.subarray(o, o + c), 1)); geo.boundingSphere = sph; r[g] = geo; }
      this.lods.push(r);
    }
    this.inverses = h.bones.map((q) => new THREE.Matrix4().makeTranslation(-q.at[0], -q.at[1], -q.at[2]));
  }
  static async load(name: string, assets: Assets): Promise<MeshAsset> {
    const [buf, tex] = await Promise.all([assets.binary(`chars/${name}.msh`), assets.pbr(`chars/${name}`)]);
    for (const t of Object.values(tex)) t.wrapS = t.wrapT = THREE.ClampToEdgeWrapping;
    return new MeshAsset(buf, tex);
  }
  material(o: Partial<UberOpts> = {}, amb?: Ambient): THREE.ShaderMaterial { return uber({ mode: 'probe', ...this.tex, ...o }, amb); }
}

/** A posable instance. Every bone's bind rotation is identity, so a world rotation can be written straight to it. */
export class Rig {
  readonly root = new THREE.Group();
  readonly bones: THREE.Bone[] = [];
  readonly bone: Record<string, THREE.Bone> = {};
  readonly meshes: Record<string, THREE.Mesh> = {};
  readonly amb: Ambient = newAmbient();
  readonly asset: MeshAsset;
  readonly material: THREE.ShaderMaterial;
  readonly skeleton: THREE.Skeleton | null = null;
  lod = 0;

  constructor(asset: MeshAsset, o: Partial<UberOpts> = {}) {
    this.asset = asset; this.material = asset.material(o, this.amb);
    const hb = asset.head.bones;
    hb.forEach((b) => { const q = new THREE.Bone(); q.name = b.n; const par = b.p < 0 ? null : hb[b.p]!; q.position.set(b.at[0] - (par?.at[0] ?? 0), b.at[1] - (par?.at[1] ?? 0), b.at[2] - (par?.at[2] ?? 0)); (par ? this.bones[b.p]! : this.root).add(q); this.bones.push(q); this.bone[b.n] = q; });
    if (asset.skinned) this.skeleton = new THREE.Skeleton(this.bones, asset.inverses);
    for (const g of Object.keys(asset.lods[0]!)) this.meshes[g] = this.make(g, this.material);
  }
  private make(g: string, m: THREE.Material): THREE.Mesh {
    const geo = this.asset.lods[this.lod]![g]!;
    if (!this.skeleton) { const mesh = new THREE.Mesh(geo, m); this.root.add(mesh); return mesh; }
    // Vertices are skinned directly into world space, so one skeleton can drive the body and its reflection.
    const mesh = new THREE.SkinnedMesh(geo, m); mesh.bindMode = THREE.DetachedBindMode; mesh.bind(this.skeleton, new THREE.Matrix4()); mesh.matrixAutoUpdate = false; mesh.frustumCulled = false; return mesh;
  }
  /** Skinned meshes live at the scene root; static ones hang from `root`. */
  addTo(scene: THREE.Object3D): this { scene.add(this.root); if (this.skeleton) for (const m of Object.values(this.meshes)) scene.add(m); return this; }
  /** Extra draw of the same pose under another transform (mirror reflections). */
  twin(material: THREE.Material, matrix: THREE.Matrix4): THREE.Mesh[] {
    return Object.keys(this.meshes).map((g) => { const m = this.make(g, material); m.matrixAutoUpdate = false; m.matrix.copy(matrix); m.matrixWorld.copy(matrix); m.userData['group'] = g; return m; });
  }
  setLod(l: number): void { l = Math.min(l, this.asset.lods.length - 1); if (l === this.lod) return; this.lod = l; for (const [g, m] of Object.entries(this.meshes)) m.geometry = this.asset.lods[l]![g]!; }
  set visible(v: boolean) { this.root.visible = v; for (const m of Object.values(this.meshes)) m.visible = v; }
  update(): void { this.root.updateMatrixWorld(true); }
  dispose(): void { this.root.removeFromParent(); for (const m of Object.values(this.meshes)) m.removeFromParent(); this.skeleton?.dispose(); this.material.dispose(); }
}

const q1 = new THREE.Quaternion(), q2 = new THREE.Quaternion(), a = new THREE.Vector3(), b = new THREE.Vector3(), c = new THREE.Vector3(), d = new THREE.Vector3(), e = new THREE.Vector3(), m1 = new THREE.Matrix4(), m2 = new THREE.Matrix4();
/** Rotation carrying one direction + up-hint frame onto another. */
export function frameRotation(from: THREE.Vector3, fromUp: THREE.Vector3, to: THREE.Vector3, toUp: THREE.Vector3, out: THREE.Quaternion): THREE.Quaternion {
  const f = (z: THREE.Vector3, up: THREE.Vector3, m: THREE.Matrix4) => { c.copy(z).normalize(); d.crossVectors(up, c); if (d.lengthSq() < 1e-8) d.crossVectors(e.set(0.31, 0.2, 0.93), c); d.normalize(); e.crossVectors(c, d); return m.makeBasis(d, e, c); };
  f(from, fromUp, m1); f(to, toUp, m2); return out.setFromRotationMatrix(m2.multiply(m1.transpose()));
}
/** Set a bone's world rotation given that its parent's world matrix is current; refreshes its own matrix. */
export function setWorldRotation(o: THREE.Object3D, w: THREE.Quaternion): void { o.parent!.matrixWorld.decompose(a, q1, b); o.quaternion.copy(q1.invert()).multiply(w); o.updateMatrix(); o.matrixWorld.multiplyMatrices(o.parent!.matrixWorld, o.matrix); }
export function setWorldPosition(o: THREE.Object3D, p: THREE.Vector3): void { a.copy(p).applyMatrix4(m1.copy(o.parent!.matrixWorld).invert()); o.position.copy(a); o.updateMatrix(); o.matrixWorld.multiplyMatrices(o.parent!.matrixWorld, o.matrix); }

const S = new THREE.Vector3(), T = new THREE.Vector3(), E = new THREE.Vector3(), dir = new THREE.Vector3(), pl = new THREE.Vector3(), u0 = new THREE.Vector3(), l0 = new THREE.Vector3(), up0 = new THREE.Vector3(), sc = new THREE.Vector3();
/** Two-bone IK in world space. `pole` is the direction the joint should bend towards. Limbs stretch past full reach instead of popping. */
export function solveLimb(upper: THREE.Bone, lower: THREE.Bone, end: THREE.Bone, target: THREE.Vector3, pole: THREE.Vector3, rest: { elbow: THREE.Vector3; wrist: THREE.Vector3; shoulder: THREE.Vector3; pole: THREE.Vector3 }): void {
  upper.updateMatrix(); upper.matrixWorld.multiplyMatrices(upper.parent!.matrixWorld, upper.matrix); S.setFromMatrixPosition(upper.matrixWorld);
  u0.subVectors(rest.elbow, rest.shoulder); l0.subVectors(rest.wrist, rest.elbow);
  let L1 = u0.length(), L2 = l0.length(); T.subVectors(target, S); const D = Math.max(T.length(), 0.02), full = (L1 + L2) * 0.995, k = D > full ? D / full : 1; L1 *= k; L2 *= k;
  dir.copy(T).divideScalar(D); pl.copy(pole).addScaledVector(dir, -pole.dot(dir)); if (pl.lengthSq() < 1e-6) pl.set(0, -1, 0).addScaledVector(dir, dir.y); pl.normalize();
  const x = Math.min(L1, Math.max(-L1, (L1 * L1 - L2 * L2 + D * D) / (2 * D))), y = Math.sqrt(Math.max(0, L1 * L1 - x * x)); E.copy(S).addScaledVector(dir, x).addScaledVector(pl, y);
  up0.copy(rest.pole); frameRotation(u0, up0, T.subVectors(E, S), pl, q2); setWorldRotation(upper, q2);
  sc.copy(u0).multiplyScalar(k); lower.position.copy(sc); // stretch by moving joints apart
  frameRotation(l0, up0, T.subVectors(target, E), pl, q2); setWorldRotation(lower, q2); end.position.copy(l0).multiplyScalar(k); end.updateMatrix(); end.matrixWorld.multiplyMatrices(lower.matrixWorld, end.matrix);
}
