import * as THREE from 'three';
import { ChunkMesh, type LevelView } from './level.ts';
import { G, LIGHT_PARS } from './uber.ts';

const N = 640;
/** Shapes in the particle atlas, left to right. */
const Shape = { Puff: 0, Spark: 1, Drop: 2, Chip: 3 } as const;
function atlas(): THREE.CanvasTexture {
  const c = document.createElement('canvas'); c.width = 512; c.height = 128; const g = c.getContext('2d')!;
  // Smoke: many soft lobes so a puff has structure when it is large.
  for (let i = 0; i < 46; i++) { const a = Math.random() * 6.28, r = Math.random() * 30, x = 64 + Math.cos(a) * r, y = 64 + Math.sin(a) * r, s = 10 + Math.random() * 22, q = g.createRadialGradient(x, y, 0, x, y, s); q.addColorStop(0, 'rgba(255,255,255,.13)'); q.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = q; g.fillRect(0, 0, 128, 128); }
  g.save(); g.translate(192, 64); g.scale(0.22, 1); let q = g.createRadialGradient(0, 0, 0, 0, 0, 58); q.addColorStop(0, '#fff'); q.addColorStop(0.35, 'rgba(255,255,255,.7)'); q.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = q; g.beginPath(); g.arc(0, 0, 58, 0, 7); g.fill(); g.restore();
  q = g.createRadialGradient(310, 52, 2, 320, 64, 40); q.addColorStop(0, '#fff'); q.addColorStop(0.5, 'rgba(255,255,255,.35)'); q.addColorStop(0.86, 'rgba(255,255,255,.55)'); q.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = q; g.beginPath(); g.arc(320, 64, 40, 0, 7); g.fill();
  g.fillStyle = '#fff'; g.beginPath(); g.moveTo(410, 28); g.lineTo(478, 50); g.lineTo(462, 96); g.lineTo(424, 84); g.closePath(); g.fill(); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.NoColorSpace; return t;
}

/** One pooled, instanced draw for every particle in the game. */
export class Particles {
  readonly mesh: THREE.Mesh; private readonly p = new Float32Array(N * 4); private readonly c = new Float32Array(N * 4); private readonly d = new Float32Array(N * 4); private readonly vel = new Float32Array(N * 3); private readonly life = new Float32Array(N); private readonly max = new Float32Array(N); private readonly grow = new Float32Array(N); private readonly grav = new Float32Array(N); private readonly drag = new Float32Array(N); private readonly a0 = new Float32Array(N); private readonly spin = new Float32Array(N); private next = 0; private live = 0; private readonly attrs: THREE.InstancedBufferAttribute[];
  constructor() {
    const g = new THREE.InstancedBufferGeometry(), q = new THREE.PlaneGeometry(1, 1); g.index = q.index; g.setAttribute('position', q.getAttribute('position')); g.setAttribute('uv', q.getAttribute('uv')); this.attrs = [this.p, this.c, this.d].map((a) => new THREE.InstancedBufferAttribute(a, 4).setUsage(THREE.DynamicDrawUsage)); (['iPos', 'iCol', 'iDat'] as const).forEach((n, i) => g.setAttribute(n, this.attrs[i]!)); g.instanceCount = N;
    this.mesh = new THREE.Mesh(g, new THREE.ShaderMaterial({ transparent: true, depthWrite: false, blending: THREE.CustomBlending, blendSrc: THREE.OneFactor, blendDst: THREE.OneMinusSrcAlphaFactor, uniforms: { ...G, map: { value: atlas() } },
      vertexShader: `attribute vec4 iPos, iCol, iDat; varying vec2 vUv; varying vec4 vCol; varying float vAdd; varying vec3 vW;
void main(){ vec4 c = viewMatrix * vec4(iPos.xyz, 1.0); float s = sin(iDat.x), k = cos(iDat.x); vec2 q = position.xy * vec2(1.0, iDat.w) * iPos.w; q = vec2(q.x * k - q.y * s, q.x * s + q.y * k); vec4 v = c + vec4(q, 0.0, 0.0); vW = iPos.xyz; vUv = vec2((uv.x + iDat.y) * 0.25, uv.y); vCol = iCol; vAdd = iDat.z; vCol.a *= smoothstep(0.12, 0.5, -c.z); gl_Position = iCol.a <= 0.0 ? vec4(2.0, 2.0, 2.0, 1.0) : projectionMatrix * v; }`,
      fragmentShader: `#include <common>
varying vec2 vUv; varying vec4 vCol; varying float vAdd; varying vec3 vW; uniform sampler2D map; ${LIGHT_PARS}
void main(){ float a = texture2D(map, vUv).a * vCol.a; vec3 c = applyFog(vCol.rgb, vW); gl_FragColor = vec4(c, 1.0);
#include <tonemapping_fragment>
#include <colorspace_fragment>
gl_FragColor = vec4(gl_FragColor.rgb * a, a * (1.0 - vAdd)); }` })); this.mesh.frustumCulled = false; this.mesh.renderOrder = 6;
  }
  emit(x: number, y: number, z: number, o: { shape?: number; vx?: number; vy?: number; vz?: number; size?: number; grow?: number; life?: number; grav?: number; drag?: number; r?: number; g?: number; b?: number; a?: number; add?: number; spin?: number; stretch?: number }): void {
    const i = this.next; this.next = (i + 1) % N; this.live = Math.max(this.live, this.max[i] ? this.live : this.live); this.p.set([x, y, z, o.size ?? 0.05], i * 4); this.c.set([o.r ?? 1, o.g ?? 1, o.b ?? 1, o.a ?? 0.5], i * 4); this.a0[i] = o.a ?? 0.5; this.d.set([Math.random() * 6.28 * (o.stretch ? 0 : 1), o.shape ?? 0, o.add ?? 0, o.stretch ?? 1], i * 4); this.vel.set([o.vx ?? 0, o.vy ?? 0, o.vz ?? 0], i * 3); this.life[i] = this.max[i] = o.life ?? 1; this.grow[i] = o.grow ?? 0; this.grav[i] = o.grav ?? 0; this.drag[i] = o.drag ?? 1; this.spin[i] = o.spin ?? 0;
  }
  update(dt: number): void {
    for (let i = 0; i < N; i++) { if (this.life[i]! <= 0) continue; this.life[i]! -= dt; const k = Math.max(0, this.life[i]! / this.max[i]!), j = i * 4, v = i * 3, dr = Math.exp(-this.drag[i]! * dt); this.vel[v + 1]! -= this.grav[i]! * dt; for (let a = 0; a < 3; a++) { this.vel[v + a]! *= dr; this.p[j + a]! += this.vel[v + a]! * dt; } this.p[j + 3]! += this.grow[i]! * dt; this.d[j]! += this.spin[i]! * dt; this.c[j + 3] = this.life[i]! <= 0 ? 0 : this.a0[i]! * Math.min(1, k * 1.6) * Math.min(1, (1 - k) * 8 + 0.15); }
    for (const a of this.attrs) a.needsUpdate = true;
  }
  // ---- recipes
  dust(p: THREE.Vector3, n: THREE.Vector3, s: number, col: THREE.Color): void { const c = Math.min(9, 2 + Math.round(s * 1.6)); for (let i = 0; i < c; i++) { const r = () => (Math.random() - 0.5) * (0.5 + s * 0.14); this.emit(p.x, p.y, p.z, { vx: n.x * 0.3 + r(), vy: n.y * 0.3 + r() * 0.6 + 0.08, vz: n.z * 0.3 + r(), size: 0.05 + Math.random() * 0.05, grow: 0.22, life: 0.5 + Math.random() * 0.5, drag: 3, r: col.r, g: col.g, b: col.b, a: 0.16 + s * 0.02, spin: r() }); } }
  sparks(p: THREE.Vector3, c: number, warm = true): void { for (let i = 0; i < c; i++) { const r = () => (Math.random() - 0.5) * 4; this.emit(p.x, p.y, p.z, { shape: Shape.Spark, vx: r(), vy: r() + 1.4, vz: r(), size: 0.035, life: 0.25 + Math.random() * 0.5, grav: 7, drag: 0.6, r: 5, g: warm ? 2.9 : 4.4, b: warm ? 0.9 : 5, a: 1, add: 1 }); } }
  steam(p: THREE.Vector3, d: THREE.Vector3, k: number, lit: number): void { const r = () => (Math.random() - 0.5) * 0.5 * k; this.emit(p.x, p.y, p.z, { vx: d.x * (0.4 + k) + r(), vy: d.y * (0.5 + k) + r() + 0.15, vz: d.z * (0.4 + k) + r(), size: 0.05 + 0.10 * k, grow: 0.55 + k * 0.5, life: 0.9 + Math.random() * 0.9, drag: 1.4, r: lit, g: lit, b: lit * 1.03, a: 0.15 + 0.14 * k, spin: r() }); }
  shatter(p: THREE.Vector3): void { for (let i = 0; i < 18; i++) { const r = () => (Math.random() - 0.5) * 3.4; this.emit(p.x, p.y + 0.05, p.z, { shape: Shape.Chip, vx: r(), vy: 1 + Math.random() * 2, vz: r(), size: 0.018 + Math.random() * 0.03, life: 0.7 + Math.random() * 0.4, grav: 9, drag: 0.4, r: 0.18, g: 0.5, b: 0.3, a: 0.9, spin: r() * 6 }); } }
  splash(p: THREE.Vector3, s: number): void { for (let i = 0; i < 6 + s * 5; i++) { const r = () => (Math.random() - 0.5) * (1 + s * 0.6); this.emit(p.x, p.y, p.z, { shape: Shape.Drop, vx: r(), vy: 0.8 + Math.random() * (1 + s * 0.6), vz: r(), size: 0.012 + Math.random() * 0.02, life: 0.6, grav: 9, drag: 0.3, r: 0.5, g: 0.72, b: 0.72, a: 0.6 }); } }
  sparkle(p: THREE.Vector3, col: THREE.Color, n = 14): void { for (let i = 0; i < n; i++) { const r = () => (Math.random() - 0.5) * 1.5; this.emit(p.x, p.y, p.z, { shape: Shape.Drop, vx: r(), vy: r() + 0.7, vz: r(), size: 0.012 + Math.random() * 0.02, life: 0.5 + Math.random() * 0.5, grav: 1.2, drag: 2, r: col.r * 4, g: col.g * 4, b: col.b * 4, a: 0.9, add: 1 }); } }
}

/** Soft contact shadows under everything that moves. */
export class Blobs {
  readonly mesh: THREE.InstancedMesh; private n = 0; private readonly m = new THREE.Matrix4(); private readonly q = new THREE.Quaternion(); private readonly s = new THREE.Vector3(); private readonly p = new THREE.Vector3(); private readonly a: THREE.InstancedBufferAttribute;
  constructor(max = 48) {
    const g = new THREE.PlaneGeometry(1, 1).rotateX(-Math.PI / 2); this.a = new THREE.InstancedBufferAttribute(new Float32Array(max), 1).setUsage(THREE.DynamicDrawUsage); g.setAttribute('k', this.a);
    this.mesh = new THREE.InstancedMesh(g, new THREE.ShaderMaterial({ transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -6, vertexShader: 'attribute float k; varying vec2 u; varying float a; void main(){ u = uv * 2.0 - 1.0; a = k; gl_Position = projectionMatrix * viewMatrix * instanceMatrix * vec4(position, 1.0); }', fragmentShader: 'varying vec2 u; varying float a; void main(){ float d = clamp(1.0 - dot(u, u), 0.0, 1.0); gl_FragColor = vec4(0.0, 0.0, 0.0, d * d * a); }' }), max); this.mesh.frustumCulled = false; this.mesh.renderOrder = 1;
  }
  begin(): void { this.n = 0; }
  add(x: number, y: number, z: number, r: number, k: number, rz = r): void { if (k < 0.02 || this.n >= this.mesh.instanceMatrix.count) return; this.m.compose(this.p.set(x, y + 0.006, z), this.q, this.s.set(r * 2, 1, rz * 2)); this.mesh.setMatrixAt(this.n, this.m); this.a.setX(this.n, k); this.n++; }
  end(): void { this.mesh.count = this.n; this.mesh.instanceMatrix.needsUpdate = true; this.a.needsUpdate = true; }
}

/** The player's own torch casts one real shadow map. */
export class TorchShadow {
  private readonly rt: THREE.WebGLRenderTarget; private readonly cam = new THREE.PerspectiveCamera(62, 1, 0.09, 16); private readonly mat: THREE.ShaderMaterial; private readonly bias = new THREE.Matrix4().set(0.5, 0, 0, 0.5, 0, 0.5, 0, 0.5, 0, 0, 0.5, 0.5, 0, 0, 0, 1);
  constructor(size: number) { const d = new THREE.DepthTexture(size, size, THREE.UnsignedIntType); d.compareFunction = THREE.LessEqualCompare; d.minFilter = d.magFilter = THREE.LinearFilter; this.rt = new THREE.WebGLRenderTarget(size, size, { depthTexture: d, generateMipmaps: false }); this.cam.layers.set(1); this.mat = new THREE.ShaderMaterial({ colorWrite: false, side: THREE.DoubleSide, vertexShader: '#include <common>\n#include <skinning_pars_vertex>\nvoid main(){ vec3 transformed = position; vec3 objectNormal = normal;\n#include <skinbase_vertex>\n#include <skinning_vertex>\n gl_Position = projectionMatrix * viewMatrix * modelMatrix * vec4(transformed, 1.0); }', fragmentShader: 'void main(){ gl_FragColor = vec4(1.0); }' }); }
  render(r: THREE.WebGLRenderer, scene: THREE.Scene, pos: THREE.Vector3, dir: THREE.Vector3): void {
    const c = this.cam; c.position.copy(pos); c.up.set(Math.abs(dir.y) > 0.95 ? 1 : 0, Math.abs(dir.y) > 0.95 ? 0 : 1, 0); c.lookAt(pos.x + dir.x, pos.y + dir.y, pos.z + dir.z); c.updateMatrixWorld(); const xr = r.xr.enabled, old = r.getRenderTarget(), bg = scene.background, au = r.shadowMap.autoUpdate; r.xr.enabled = false; scene.background = null; scene.overrideMaterial = this.mat; r.setRenderTarget(this.rt); r.clear(true, true, false); r.render(scene, c); r.setRenderTarget(old); scene.overrideMaterial = null; scene.background = bg; r.xr.enabled = xr; r.shadowMap.autoUpdate = au;
    G.shMat.value.multiplyMatrices(this.bias, c.projectionMatrix).multiply(c.matrixWorldInverse); G.shMap.value = this.rt.depthTexture; G.shOn.value = 1;
  }
  off(): void { G.shOn.value = 0; }
  /** Allocate the map and bind it, so shaders always see a real comparison texture even before the lamp is first lit. */
  prime(r: THREE.WebGLRenderer): void { const old = r.getRenderTarget(); r.setRenderTarget(this.rt); r.clear(true, true, false); r.setRenderTarget(old); r.initTexture(this.rt.depthTexture!); G.shMap.value = this.rt.depthTexture; G.shOn.value = 0; }
  dispose(): void { this.rt.dispose(); this.mat.dispose(); }
}

/** Doorway into another place: a slow whirlpool of its colours behind rippling glass. */
export function portalMaterial(color: THREE.Color, seed: number): THREE.ShaderMaterial {
  return new THREE.ShaderMaterial({ uniforms: { ...G, col: { value: color }, seed: { value: seed }, on: { value: 0.35 } }, vertexShader: 'varying vec2 u; varying vec3 vW; varying vec3 vN; void main(){ u = uv; vec4 w = modelMatrix * vec4(position, 1.0); vW = w.xyz; vN = normalize(mat3(modelMatrix) * normal); gl_Position = projectionMatrix * viewMatrix * w; }',
    fragmentShader: `#include <common>
varying vec2 u; varying vec3 vW; varying vec3 vN; uniform vec3 col; uniform float seed, on; ${LIGHT_PARS}
float n2(vec2 p){ vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash12(i), hash12(i + vec2(1,0)), f.x), mix(hash12(i + vec2(0,1)), hash12(i + vec2(1,1)), f.x), f.y); }
float fb(vec2 p){ return n2(p) * 0.55 + n2(p * 2.1 + 3.7) * 0.28 + n2(p * 4.3 + 9.1) * 0.17; }
void main(){ vec3 V = normalize(cameraPosition - vW); vec3 T = normalize(cross(vec3(0,1,0), vN)); vec2 par = vec2(dot(V, T), V.y) / max(dot(V, vN), 0.25); vec3 c = vec3(0.0); float t = time * 0.12;
  // Three receding layers give the frame real depth as you move past it.
  for (int i = 0; i < 3; i++) { float z = 0.10 + float(i) * 0.22; vec2 q = (u - 0.5) * vec2(0.82, 1.0) - par * z * 0.42; float r = length(q), a = atan(q.y, q.x) + (1.6 - r * 2.2) * (0.7 + float(i) * 0.4) + t * (1.0 + float(i)); vec2 s = vec2(cos(a), sin(a)) * r * (3.0 + float(i) * 2.0); float f = fb(s + seed + float(i) * 5.0); c += col * pow(f, 2.6) * (1.9 - float(i) * 0.45) * smoothstep(0.75, 0.12, r); c += col * 0.35 * smoothstep(0.985, 1.0, n2(s * 9.0 + t * 7.0)); }
  float e = min(min(u.x, 1.0 - u.x) * 0.82, min(u.y, 1.0 - u.y)); c *= 0.35 + on; c += col * (0.55 + on * 1.4) * exp(-e * 34.0) + col * 0.10; gl_FragColor = vec4(applyFog(c, vW), 1.0);
#include <tonemapping_fragment>
#include <colorspace_fragment>
}` });
}

/** Surface-dependent slap dust colours. */
export const DUST: Record<number, THREE.Color> = Object.fromEntries(([[0, 0x9a917c], [1, 0xb5a468], [2, 0xc9b264], [3, 0x9a958c], [4, 0x6b625a], [5, 0xb8c6c4], [6, 0x9c7a55], [7, 0x9fc6c6], [8, 0x9fc6c6], [9, 0x7a6e62], [10, 0xb07060], [11, 0x9c6a66], [12, 0xc0d0d0], [13, 0x6f8a4a]] as const).map(([k, c]) => [k, new THREE.Color(c)]));

/** Walk-up mirror: the room and everyone in it are drawn a second time, reflected, inside the glass. */
export class Mirror {
  readonly group = new THREE.Group(); readonly matrix = new THREE.Matrix4(); readonly center: THREE.Vector3; readonly normal: THREE.Vector3; active = false; private readonly mats = new Map<THREE.Material, THREE.ShaderMaterial>(); private readonly frustum = new THREE.Frustum(); private readonly pv = new THREE.Matrix4(); private readonly ball: THREE.Sphere;
  constructor(level: LevelView, pos: readonly number[], yaw: number, w: number, h: number) {
    this.center = new THREE.Vector3(pos[0], pos[1], pos[2]); this.normal = new THREE.Vector3(Math.sin(yaw), 0, Math.cos(yaw)); const n = this.normal, d = this.center.dot(n); this.matrix.set(1 - 2 * n.x * n.x, 0, -2 * n.x * n.z, 2 * d * n.x, 0, 1, 0, 0, -2 * n.x * n.z, 0, 1 - 2 * n.z * n.z, 2 * d * n.z, 0, 0, 0, 1); this.ball = new THREE.Sphere(this.center, Math.hypot(w, h) / 2);
    const g = new THREE.PlaneGeometry(w, h), place = (m: THREE.Material, order: number): THREE.Mesh => { const q = new THREE.Mesh(g, m); q.position.copy(this.center); q.rotation.y = yaw; q.renderOrder = order; q.updateMatrixWorld(); this.group.add(q); return q; };
    const mask = new THREE.MeshBasicMaterial({ colorWrite: false, depthWrite: false }); Object.assign(mask, { stencilWrite: true, stencilRef: 1, stencilFunc: THREE.AlwaysStencilFunc, stencilZPass: THREE.ReplaceStencilOp }); place(mask, 10);
    const hole = new THREE.ShaderMaterial({ depthFunc: THREE.AlwaysDepth, uniforms: G, vertexShader: 'void main(){ vec4 p = projectionMatrix * viewMatrix * modelMatrix * vec4(position, 1.0); gl_Position = vec4(p.xy, p.w * 0.999999, p.w); }', fragmentShader: 'uniform vec3 fogColor; void main(){ gl_FragColor = vec4(fogColor, 1.0);\n#include <tonemapping_fragment>\n#include <colorspace_fragment>\n}' }); this.inside(hole); place(hole, 11);
    // Whatever the reflected eye can see through the frame, and nothing else.
    const side = new THREE.Vector3(0, 1, 0).cross(n), corner = [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(([x, y]) => this.center.clone().addScaledVector(side, (x! * w) / 2).setY(this.center.y + (y! * h) / 2)), F = Array.from({ length: 6 }, () => new THREE.Plane()), inner = this.center.clone().add(n);
    const view = (cam: THREE.Camera, out: THREE.Frustum, eye: THREE.Vector3): void => { eye.setFromMatrixPosition(cam.matrixWorld).applyMatrix4(this.matrix); for (let i = 0; i < 4; i++) { const p = F[i]!; p.setFromCoplanarPoints(eye, corner[i]!, corner[(i + 1) % 4]!); if (p.distanceToPoint(inner) < 0) p.negate(); } F[4]!.setFromNormalAndCoplanarPoint(n, this.center); F[5]!.setFromNormalAndCoplanarPoint(eye.clone().sub(this.center).setY(0).normalize(), this.center); F[5]!.constant += 60; out.set(F[0], F[1], F[2], F[3], F[4], F[5]); };
    for (const m of level.batches) { const parts = m.parts.map((q) => ({ ...q, on: true })), q = new ChunkMesh(m.geometry, this.reflect(m.material as THREE.ShaderMaterial), parts); q.view = view; q.matrixAutoUpdate = false; q.matrixWorldAutoUpdate = false; q.matrix.multiplyMatrices(this.matrix, m.matrixWorld); q.matrixWorld.copy(q.matrix); q.renderOrder = m.renderOrder ? 13 : 12; this.group.add(q); }
    const glass = new THREE.ShaderMaterial({ transparent: true, uniforms: G, vertexShader: 'varying vec2 u; varying vec3 vW; void main(){ u = uv; vec4 w = modelMatrix * vec4(position, 1.0); vW = w.xyz; gl_Position = projectionMatrix * viewMatrix * w; }', fragmentShader: `varying vec2 u; varying vec3 vW; uniform sampler2D macroMap; void main(){ vec3 m = texture2D(macroMap, u * vec2(1.9, 0.9)).rgb; float e = min(min(u.x, 1.0 - u.x) * 2.1, min(u.y, 1.0 - u.y)); float a = 0.035 + 0.10 * m.r * m.r + 0.42 * exp(-e * 30.0) * (0.5 + m.g); gl_FragColor = vec4(vec3(0.16, 0.18, 0.17), a); }` }); place(glass, 14);
  }
  private inside(m: THREE.Material): void { Object.assign(m, { stencilWrite: true, stencilRef: 1, stencilFunc: THREE.EqualStencilFunc, stencilZPass: THREE.KeepStencilOp }); }
  /** Same shader and live uniforms, but only drawn inside the glass. */
  reflect(o: THREE.ShaderMaterial, amb?: THREE.Vector3[]): THREE.ShaderMaterial { let m = amb ? undefined : this.mats.get(o); if (!m) { m = new THREE.ShaderMaterial({ vertexShader: o.vertexShader, fragmentShader: o.fragmentShader, defines: { ...o.defines }, side: o.side, transparent: o.transparent, depthWrite: o.depthWrite, blending: o.blending, polygonOffset: o.polygonOffset, polygonOffsetFactor: o.polygonOffsetFactor, polygonOffsetUnits: o.polygonOffsetUnits, alphaToCoverage: o.alphaToCoverage }); m.uniforms = amb ? { ...o.uniforms, amb: { value: Math.abs(this.normal.x) > 0.5 ? [amb[1], amb[0], amb[2], amb[3], amb[4], amb[5]] : [amb[0], amb[1], amb[2], amb[3], amb[5], amb[4]] } } : o.uniforms; this.inside(m); if (!amb) this.mats.set(o, m); } return m; }
  /** Skip everything unless someone can actually see the glass. */
  update(cam: THREE.Vector3, view: THREE.Camera): void { const d = cam.distanceTo(this.center), front = cam.clone().sub(this.center).dot(this.normal) > 0.02; this.pv.multiplyMatrices(view.projectionMatrix, view.matrixWorldInverse); this.frustum.setFromProjectionMatrix(this.pv); this.active = front && d < 13 && this.frustum.intersectsSphere(this.ball); this.group.visible = this.active; }
}
