import * as THREE from 'three';
import type { MapId } from '../../../shared/net/protocol.ts';
import { settings } from '../core/settings.ts';
import { C, Ui } from '../ui/panel.ts';

/** One captured corner of a horror map: a picture of everything around one spot, how far away each part of it is, and who else is there. */
interface Pack { mesh: THREE.Mesh; mat: THREE.ShaderMaterial; who: THREE.Mesh; whoMat: THREE.ShaderMaterial; foot: THREE.Mesh; spots: [number, number][]; floor: number; bed: string }
interface Head { n: number; sides: [number, number][]; near: number; eye: number; k: number; who: [number, number]; spots: [number, number][]; bed: string }
const BASE = 'assets/load/', LAST = 'beyond-ape:last-loading', MAPS: readonly MapId[] = ['yellow', 'pipes', 'baths'], V = (x = 0, y = 0, z = 0): THREE.Vector3 => new THREE.Vector3(x, y, z), v1 = V(), v2 = V(), q1 = new THREE.Quaternion(), UP = V(0, 1, 0);
/** Any of the three buildings, but never the same one twice in a row. */
export function randomMap(): MapId { let last = ''; try { last = localStorage.getItem(LAST) ?? ''; } catch { /* private browsing */ } const pick = MAPS.filter((m) => m !== last), m = pick[(Math.random() * pick.length) | 0]!; try { localStorage.setItem(LAST, m); } catch { /* private browsing */ } return m; }

async function picture(url: string, srgb = true): Promise<THREE.Texture> {
  const r = await fetch(BASE + url); if (!r.ok) throw new Error(`${url}: HTTP ${r.status}`); const b = await createImageBitmap(await r.blob(), { imageOrientation: 'flipY', premultiplyAlpha: 'none', colorSpaceConversion: 'none' }), t = new THREE.Texture(b); t.flipY = false; t.generateMipmaps = false; t.minFilter = t.magFilter = THREE.LinearFilter; t.colorSpace = srgb ? THREE.SRGBColorSpace : THREE.NoColorSpace; t.needsUpdate = true; t.onUpdate = () => b.close(); return t;
}
/** Six sides of a cube, each pushed out to the distance that was measured there, so leaning really looks around things. */
const SIDES: [THREE.Vector3, THREE.Vector3, THREE.Vector3][] = [[V(0, 0, -1), V(1, 0, 0), V(0, 1, 0)], [V(1, 0, 0), V(0, 0, 1), V(0, 1, 0)], [V(0, 0, 1), V(-1, 0, 0), V(0, 1, 0)], [V(-1, 0, 0), V(0, 0, -1), V(0, 1, 0)], [V(0, 1, 0), V(1, 0, 0), V(0, 0, 1)], [V(0, -1, 0), V(1, 0, 0), V(0, 0, -1)]];
function shell(h: Head, buf: ArrayBuffer, at: number): THREE.BufferGeometry {
  const nv = h.sides.reduce((a, q) => a + q[0], 0), ni = h.sides.reduce((a, q) => a + q[1], 0), src = new Uint16Array(buf, at, nv * 3), tri = new Uint16Array(buf, at + nv * 6, ni), pos = new Float32Array(nv * 3), ray = new Float32Array(nv * 3), cell = new Float32Array(nv * 2), idx = new Uint32Array(ni); let v = 0, q = 0; SIDES.forEach(([f, r, u], s) => { const o = v, [count, len] = h.sides[s]!;
    for (let k = 0; k < count; k++, v++) { const a = (src[v * 3]! / h.n) * 2 - 1, b = (src[v * 3 + 1]! / h.n) * 2 - 1, d = h.near / Math.max(1e-4, src[v * 3 + 2]! / 65535); v1.copy(f).addScaledVector(r, a).addScaledVector(u, b).setLength(d).toArray(pos, v * 3); const w = v1.dot(f); ray[v * 3] = (0.5 * a * w) / h.k; ray[v * 3 + 1] = (0.5 * b * w) / h.k; ray[v * 3 + 2] = w; cell[v * 2] = (s % 3) + 0.5; cell[v * 2 + 1] = 1.5 - Math.floor(s / 3); } for (let k = 0; k < len; k++, q++) idx[q] = o + tri[q]!; });
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(pos, 3)); g.setAttribute('ray', new THREE.BufferAttribute(ray, 3)); g.setAttribute('cell', new THREE.BufferAttribute(cell, 2)); g.setIndex(new THREE.BufferAttribute(idx, 1)); return g;
}
const VERT = 'varying vec2 u; void main(){ u = uv; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); }';
/** The picture is thrown back along the lines it was seen by, so it stays straight however large a triangle is. */
const CAST = 'attribute vec3 ray; attribute vec2 cell; varying vec3 h; varying vec2 o; void main(){ h = ray; o = cell; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); }';
const NOISE = 'float h12(vec2 p){ vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }';

/**
 * What everyone sees while the game loads: standing inside one of the horror maps, lights failing, something further down the hall.
 * It is one picture and one small depth file, so it is on screen seconds before the real places are.
 */
export class LoadingRoom {
  readonly scene = new THREE.Scene(); readonly rig = new THREE.Group(); readonly camera = new THREE.PerspectiveCamera(80, 1, 0.05, 120); on = false; /** The soundscape that belongs to the place on show. */ bed = 'hum';
  private readonly packs = new Map<MapId, Promise<Pack>>(); private pack: Pack | null = null; private token = 0; private shown = 0; private entered = 0; private glow = 0; private glowTo = 1; private last = performance.now(); private placed = false; private readonly anchor = V(); private readonly dust: THREE.Points; private readonly card = new THREE.Group(); private readonly ui: Ui; private readonly tex: THREE.CanvasTexture; private readonly fill: THREE.Mesh; private readonly veil: THREE.MeshBasicMaterial[] = []; private k = 0; private kShown = 0; private title = 'Beyond Ape'; private tip = '';
  private act = 0; private actAt = 0;

  constructor() {
    const S = this.scene; S.background = new THREE.Color(0); this.rig.add(this.camera); S.add(this.rig);
    // ---- drifting dust
    const n = 260, p = new Float32Array(n * 3), r = new Float32Array(n); for (let i = 0; i < n; i++) { p[i * 3] = Math.random(); p[i * 3 + 1] = Math.random(); p[i * 3 + 2] = Math.random(); r[i] = Math.random(); } const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(p, 3)); g.setAttribute('r', new THREE.BufferAttribute(r, 1)); this.dust = new THREE.Points(g, new THREE.ShaderMaterial({ transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, uniforms: { time: { value: 0 }, h: { value: 900 }, a: { value: 0 } }, vertexShader: 'attribute float r; uniform float time, h; varying float f; void main(){ vec3 q = fract(position + time * vec3(0.012 * sin(r * 40.0), -0.008 - 0.01 * r, 0.012 * cos(r * 31.0))) * vec3(6.0, 3.2, 6.0) - vec3(3.0, 1.2, 3.0); vec4 m = modelViewMatrix * vec4(q, 1.0); float d = max(0.05, -m.z); f = smoothstep(0.35, 0.9, d) * smoothstep(3.2, 2.0, d) * (0.4 + 0.6 * sin(time * (0.5 + r) + r * 60.0)); gl_PointSize = clamp((0.006 + 0.007 * r) * h * projectionMatrix[1][1] / d, 1.5, 26.0); gl_Position = projectionMatrix * m; }', fragmentShader: 'uniform float a; varying float f; void main(){ float d = length(gl_PointCoord - 0.5); gl_FragColor = vec4(vec3(0.75, 0.70, 0.58) * smoothstep(0.5, 0.05, d) * max(f, 0.0) * a * 0.32, 1.0); }' })); this.dust.frustumCulled = false; this.dust.renderOrder = 3; S.add(this.dust);
    // ---- floating title card, for the headset; on a page the page itself says this
    const c = document.createElement('canvas'); c.width = 1200; c.height = 420; this.ui = new Ui(c.getContext('2d')!, c.width, c.height); this.tex = new THREE.CanvasTexture(c); this.tex.colorSpace = THREE.SRGBColorSpace; this.tex.anisotropy = 4; const basic = (o: THREE.MeshBasicMaterialParameters): THREE.MeshBasicMaterial => { const m = new THREE.MeshBasicMaterial({ transparent: true, depthTest: false, depthWrite: false, toneMapped: false, ...o }); this.veil.push(m); return m; };
    const face = new THREE.Mesh(new THREE.PlaneGeometry(1.2, 0.42), basic({ map: this.tex })), rail = new THREE.Mesh(new THREE.PlaneGeometry(0.96, 0.012), basic({ color: 0x4a4838 })); this.fill = new THREE.Mesh(new THREE.PlaneGeometry(1, 0.012).translate(0.5, 0, 0), basic({ color: 0xf0c430 })); rail.position.set(0, -0.176, 0.002); this.fill.position.set(-0.48, -0.176, 0.004); face.renderOrder = 10; rail.renderOrder = 11; this.fill.renderOrder = 12; this.card.add(face, rail, this.fill); this.card.position.set(0, -0.34, -1.75); this.card.rotation.x = -0.16; this.card.visible = false; S.add(this.card);
  }

  /** Fetch a place ahead of time. */
  preload(m: MapId): void { void this.get(m).catch(() => {}); }
  private get(m: MapId): Promise<Pack> { let p = this.packs.get(m); if (!p) { p = this.fetch(m); this.packs.set(m, p); p.catch(() => this.packs.delete(m)); } return p; }
  private async fetch(m: MapId): Promise<Pack> {
    const bin = fetch(`${BASE}${m}.bin`).then((r) => { if (!r.ok) throw new Error(`${m}.bin: HTTP ${r.status}`); return r.arrayBuffer(); }), [b, map, who] = await Promise.all([bin, picture(`${m}.webp`), picture(`${m}_who.webp`)]), len = new DataView(b).getUint32(0, true), h = JSON.parse(new TextDecoder().decode(new Uint8Array(b, 4, len))) as Head, geo = shell(h, b, 4 + len);
    const mat = new THREE.ShaderMaterial({ side: THREE.DoubleSide, uniforms: { map: { value: map }, p: { value: 1 }, a: { value: 0 }, s: { value: 0 } }, vertexShader: CAST, fragmentShader: `uniform sampler2D map; uniform float p, a, s; varying vec3 h; varying vec2 o; ${NOISE} void main(){ vec3 c = texture2D(map, (o + h.xy / h.z) / vec2(3.0, 2.0)).rgb; float l = max(c.r, max(c.g, c.b)); c *= mix(0.018 + 0.982 * p, p, smoothstep(0.62, 0.95, l)); c *= 0.96 + 0.08 * h12(gl_FragCoord.xy + s); gl_FragColor = vec4(c * a, 1.0);\n#include <colorspace_fragment>\n}` });
    const whoMat = new THREE.ShaderMaterial({ transparent: true, side: THREE.DoubleSide, depthWrite: false, uniforms: { map: { value: who }, p: { value: 1 }, a: { value: 0 } }, vertexShader: VERT, fragmentShader: 'uniform sampler2D map; uniform float p, a; varying vec2 u; void main(){ vec4 c = texture2D(map, u); if (c.a < 0.01) discard; gl_FragColor = vec4(c.rgb * a * (0.018 + 0.982 * p), c.a * a);\n#include <colorspace_fragment>\n}' }), w = new THREE.Mesh(new THREE.PlaneGeometry(h.who[0], h.who[1]).translate(0, h.who[1] / 2, 0), whoMat); w.renderOrder = 2; w.visible = false; const foot = new THREE.Mesh(new THREE.PlaneGeometry(h.who[0] * 0.62, 0.95).rotateX(-Math.PI / 2), new THREE.ShaderMaterial({ transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -4, polygonOffsetUnits: -40, uniforms: { a: { value: 0 } }, vertexShader: VERT, fragmentShader: 'uniform float a; varying vec2 u; void main(){ gl_FragColor = vec4(0.0, 0.0, 0.0, 0.72 * a * pow(max(0.0, 1.0 - length(u * 2.0 - 1.0)), 1.3)); }' })); foot.renderOrder = 1; foot.position.y = 0.02; w.add(foot); const mesh = new THREE.Mesh(geo, mat); mesh.frustumCulled = false; return { mesh, mat, who: w, whoMat, foot, spots: h.spots, floor: -h.eye, bed: h.bed };
  }
  /** Put a place on show. The dark comes first; the place fades in as soon as it has arrived. */
  open(m: MapId, title: string, tip: string): void { const id = ++this.token; this.drop(); this.on = true; this.shown = 0; this.glow = 0; this.glowTo = 1; this.k = this.kShown = 0; this.placed = false; this.title = title; this.tip = tip; this.paint(); this.get(m).then((p) => { if (id !== this.token) return; this.pack = p; this.bed = p.bed; this.scene.add(p.mesh, p.who); this.shown = performance.now(); this.act = 0; this.actAt = this.shown + 1500; }, (e: unknown) => { console.warn(e); if (id === this.token) this.shown = performance.now(); }); }
  progress(k: number): void { this.k = Math.max(this.k, Math.min(1, k)); }
  say(t: string): void { this.tip = t; this.paint(); }
  /** The headset has just gone on: give the player a moment to look around. */
  arrive(): void { this.entered = performance.now(); this.placed = false; }
  /** Wait until the place has been on show for a while, so it is never just a flash. */
  async settle(ms: number): Promise<void> { const until = performance.now() + 9000; while (performance.now() < until && (!this.shown || performance.now() - Math.max(this.shown, this.entered) < ms)) await new Promise((f) => setTimeout(f, 50)); }
  async close(): Promise<void> { if (!this.on) return; const id = this.token; this.glowTo = 0; await new Promise((f) => setTimeout(f, 420)); if (id !== this.token) return; this.on = false; this.drop(); this.card.visible = false; }
  private drop(): void { const p = this.pack; if (!p) return; this.pack = null; for (const [o, m] of [[p.mesh, p.mat], [p.who, p.whoMat], [p.foot, p.foot.material as THREE.ShaderMaterial]] as const) { o.removeFromParent(); o.geometry.dispose(); (m.uniforms['map']?.value as THREE.Texture | undefined)?.dispose(); m.dispose(); } for (const [k, v] of this.packs) void v.then((q) => { if (q === p) this.packs.delete(k); }); }
  paint(): void { const u = this.ui, c = u.c; c.clearRect(0, 0, u.w, u.h); u.box(0, 0, u.w, u.h, 'rgba(14,15,11,.80)', 34); u.text(this.title.toUpperCase(), u.w / 2, 104, 124, { kind: 'head', align: 'center', color: C.accent, max: u.w - 100, fit: true }); u.wrap(this.tip, u.w / 2, 222, u.w - 190, 46, { align: 'center', color: C.text, lines: 2, lead: 58 }); this.tex.needsUpdate = true; }

  /** The lights fail, and each time they come back it is somewhere else. Returns how bright the room is. */
  private play(t: number): number {
    const p = this.pack; if (!p) return 0; const spots = settings.softScares ? p.spots.slice(0, 1) : p.spots, n = spots.length, s = (t - this.actAt) / 1000; if (s < 0) { const e = (this.actAt - t) / 1000; return 0.96 + 0.04 * Math.sin(t * 0.011) - (this.act === 0 && e > 0.55 && e < 0.8 && Math.sin(t * 0.09) > 0 ? 0.6 : 0); }
    const dark = 0.42; if (s < 0.22) return Math.sin(t * 0.13) > -0.1 ? 0.75 : 0.08; if (s < 0.22 + dark) { const i = this.act; if (i < n) { const q = spots[i]!; p.who.position.set(q[0], p.floor, -q[1]); p.who.rotation.y = Math.atan2(-q[0], q[1]); p.who.visible = true; } else p.who.visible = false; return 0; }
    if (this.act >= n) { this.act = 0; this.actAt = t + 4200 + Math.random() * 3500; return 0.9; } if (s > 0.22 + dark + 1.9) { this.act++; this.actAt = t; } const b = 0.62 + 0.10 * Math.sin(t * 0.023) + (Math.sin(t * 0.071) > 0.93 ? -0.35 : 0); return b * Math.min(1, (s - 0.22 - dark) * 9);
  }

  draw(r: THREE.WebGLRenderer, view: THREE.PerspectiveCamera): void {
    const t = performance.now(), dt = Math.min(0.05, (t - this.last) / 1000); this.last = t; const xr = r.xr.isPresenting, cam = this.camera; this.glow += Math.sign(this.glowTo - this.glow) * Math.min(Math.abs(this.glowTo - this.glow), dt * (this.glowTo ? 1.5 : 2.8)); if (!this.pack && this.glowTo) this.glow = Math.min(this.glow, 0.35);
    if (xr) {
      // Stand the player at the spot the place was seen from, facing down the hall. Walking off it drags the place along, so it never comes apart.
      const f = r.xr.getFrame() as XRFrame | undefined, ref = r.xr.getReferenceSpace(), o = f && ref ? f.getViewerPose(ref)?.transform : null; if (o) { v1.set(o.position.x, o.position.y, o.position.z); if (!this.placed || v2.copy(v1).sub(this.anchor).length() > 1.2) { this.placed = true; this.anchor.copy(v1); q1.set(o.orientation.x, o.orientation.y, o.orientation.z, o.orientation.w); v2.set(0, 0, -1).applyQuaternion(q1); this.rig.rotation.y = -Math.atan2(-v2.x, -v2.z); } v2.copy(v1).sub(this.anchor); const l = v2.length(); if (l > 0.35) this.anchor.addScaledVector(v2, (l - 0.35) / l); this.rig.position.copy(this.anchor).negate().applyAxisAngle(UP, this.rig.rotation.y); }
    } else { this.rig.position.set(0, 0, 0); this.rig.rotation.y = 0; cam.position.set(Math.sin(t * 0.00021) * 0.13, Math.sin(t * 0.00034) * 0.035, Math.sin(t * 0.00016) * 0.12); cam.rotation.set(0.01 * Math.sin(t * 0.00027), (document.body.classList.contains('in') ? 0 : 0.2) + 0.1 * Math.sin(t * 0.00013), 0, 'YXZ'); cam.aspect = view.aspect; cam.fov = view.fov; cam.updateProjectionMatrix(); }
    const p = this.pack, light = this.play(t); if (p) { p.mat.uniforms['p']!.value = p.whoMat.uniforms['p']!.value = light; p.mat.uniforms['a']!.value = p.whoMat.uniforms['a']!.value = (p.foot.material as THREE.ShaderMaterial).uniforms['a']!.value = this.glow; p.mat.uniforms['s']!.value = (t * 0.06) % 61; }
    const d = (this.dust.material as THREE.ShaderMaterial).uniforms; d['time']!.value = t / 1000; d['a']!.value = p ? this.glow * (0.15 + 0.85 * light) : 0; d['h']!.value = (xr ? 1700 : r.domElement.height) / 2; this.kShown += (this.k - this.kShown) * Math.min(1, dt * 5); this.fill.scale.x = Math.max(0.001, 0.96 * this.kShown); this.card.visible = xr; const a = this.glowTo ? Math.min(1, this.glow * 3) : this.glow; for (const m of this.veil) m.opacity = a; r.info.reset(); r.render(this.scene, cam);
  }
}
