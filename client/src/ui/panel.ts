import * as THREE from 'three';
import type { Hand } from '../core/input.ts';

export const C = { bg: '#12130f', card: '#1d1e18', line: '#3a3a2d', text: '#f3efdf', dim: '#a9a58f', accent: '#f0c430', ink: '#17160d', good: '#7fd08a', bad: '#f0674a', info: '#7fc4d8' } as const;
export interface Region { id: string; x: number; y: number; w: number; h: number; on?: () => void; drag?: (f: number) => void; r: number }
type Align = 'left' | 'center' | 'right';

/** Immediate-mode drawing surface: a screen redraws from state and registers what can be pressed while it does. */
/** Picture sheets used by the screens. They arrive with the rest of the lobby; a screen drawn before that simply has no picture yet. */
export const PICS: Partial<Record<'wear' | 'maps' | 'moves', ImageBitmap>> = {};
export async function loadPics(get: (path: string) => Promise<ArrayBuffer>): Promise<void> { await Promise.all((['wear', 'maps', 'moves'] as const).map(async (k) => { PICS[k] = await createImageBitmap(new Blob([await get(`ui/${k}.webp`)], { type: 'image/webp' })); })); }

export class Ui {
  readonly c: CanvasRenderingContext2D; readonly w: number; readonly h: number; regions: Region[] = [];
  constructor(c: CanvasRenderingContext2D, w: number, h: number) { this.c = c; this.w = w; this.h = h; }
  clear(bg: string = C.bg): void { this.regions = []; this.c.clearRect(0, 0, this.w, this.h); this.c.fillStyle = bg; this.round(0, 0, this.w, this.h, 26); this.c.fill(); this.c.lineWidth = 3; this.c.strokeStyle = C.line; this.round(3, 3, this.w - 6, this.h - 6, 24); this.c.stroke(); }
  round(x: number, y: number, w: number, h: number, r: number): void { this.c.beginPath(); this.c.roundRect(x, y, w, h, Math.min(r, w / 2, h / 2)); }
  box(x: number, y: number, w: number, h: number, fill: string, r = 12, stroke?: string): void { this.round(x, y, w, h, r); this.c.fillStyle = fill; this.c.fill(); if (stroke) { this.c.strokeStyle = stroke; this.c.lineWidth = 2.5; this.c.stroke(); } }
  font(size: number, kind: 'head' | 'label' | 'body' = 'label'): string { return kind === 'head' ? `700 ${size}px Oswald, sans-serif` : kind === 'label' ? `600 ${size}px "Barlow Condensed", sans-serif` : `400 ${size}px Barlow, sans-serif`; }
  text(s: string, x: number, y: number, size: number, o: { color?: string; align?: Align; kind?: 'head' | 'label' | 'body'; max?: number; space?: number; fit?: boolean } = {}): number {
    const c = this.c; c.font = this.font(size, o.kind); if (o.fit && o.max) { const w = c.measureText(s).width * 1.03 + s.length * 1.2; if (w > o.max) c.font = this.font(size * Math.max(0.6, o.max / w), o.kind); } c.textAlign = o.align ?? 'left'; c.textBaseline = 'middle'; c.fillStyle = o.color ?? C.text; (c as unknown as { letterSpacing: string }).letterSpacing = `${o.space ?? (o.kind === 'head' ? 1 : 0)}px`; let t = s; if (o.max) { if (c.measureText(t).width > o.max) { while (t.length > 1 && c.measureText(t + '\u2026').width > o.max) t = t.slice(0, -1); t += '\u2026'; } } c.fillText(t, x, y); const w = c.measureText(t).width; (c as unknown as { letterSpacing: string }).letterSpacing = '0px'; return w;
  }
  wrap(s: string, x: number, y: number, w: number, size: number, o: { color?: string; lead?: number; kind?: 'body' | 'label'; align?: Align; lines?: number } = {}): number { const c = this.c; c.font = this.font(size, o.kind ?? 'body'); const out: string[] = []; for (const para of s.split('\n')) { let l = ''; for (const word of para.split(' ')) { const t = l ? l + ' ' + word : word; if (c.measureText(t).width > w && l) { out.push(l); l = word; } else l = t; } out.push(l); } const lead = o.lead ?? size * 1.36; out.slice(0, o.lines ?? 99).forEach((l, i) => this.text(l, x, y + i * lead, size, { color: o.color ?? C.dim, kind: o.kind ?? 'body', align: o.align ?? 'left' })); return Math.min(out.length, o.lines ?? 99) * lead; }
  width(s: string, size: number, kind: 'head' | 'label' | 'body' = 'label'): number { this.c.font = this.font(size, kind); return this.c.measureText(s).width; }
  /** Cell `i` of a picture sheet with `cols` columns and `rows` rows, cropped to fill the box. */
  pic(k: keyof typeof PICS, i: number, cols: number, rows: number, x: number, y: number, w: number, h: number, r = 0, dim = 0, alpha = 1): void {
    const m = PICS[k]; if (!m) return; const c = this.c, cw = m.width / cols, ch = m.height / rows, z = Math.max(w / cw, h / ch), sw = w / z, sh = h / z; c.save(); if (r) { this.round(x, y, w, h, r); c.clip(); }
    c.globalAlpha = alpha; c.imageSmoothingQuality = 'high'; c.drawImage(m, (i % cols) * cw + (cw - sw) / 2, Math.floor(i / cols) * ch + (ch - sh) / 2, sw, sh, x, y, w, h); if (dim) { c.fillStyle = `rgba(14,15,11,${dim})`; c.fillRect(x, y, w, h); } c.restore();
  }
  hit(id: string, x: number, y: number, w: number, h: number, on: () => void, r = 12): void { this.regions.push({ id, x, y, w, h, on, r }); }
  button(id: string, label: string, x: number, y: number, w: number, h: number, on: (() => void) | null, o: { kind?: 'main' | 'plain' | 'danger' | 'ghost'; size?: number; icon?: string; active?: boolean; sub?: string } = {}): void {
    const k = o.kind ?? 'plain', off = !on, fill = off ? '#1a1b16' : o.active ? C.accent : k === 'main' ? C.accent : k === 'danger' ? '#54231a' : k === 'ghost' ? 'rgba(0,0,0,0)' : '#2b2c23', fg = off ? '#6c6a5b' : o.active || k === 'main' ? C.ink : k === 'danger' ? '#ffc9ba' : C.text; this.box(x, y, w, h, fill, 12, off ? '#2a2a22' : o.active || k === 'main' ? '#ffe07a' : k === 'danger' ? '#93402d' : '#4c4c3b');
    const size = o.size ?? Math.min(38, h * 0.46); this.c.font = this.font(size); const tw = label ? this.c.measureText(label).width : 0, iw = o.icon ? size * 1.05 : 0, gap = o.icon && label ? size * 0.35 : 0; let cx = x + w / 2 - (tw + iw + gap) / 2; const cy = y + h / 2 + (o.sub ? -size * 0.36 : 0); if (o.icon) { this.icon(o.icon, cx + iw / 2, cy, iw, fg); cx += iw + gap; } if (label) this.text(label, cx, cy + 1, size, { color: fg, max: w - 16 }); if (o.sub) this.text(o.sub, x + w / 2, y + h / 2 + size * 0.62, size * 0.62, { color: fg, align: 'center', max: w - 14 }); if (on) this.hit(id, x, y, w, h, on);
  }
  toggle(id: string, label: string, x: number, y: number, w: number, on: boolean, f: (v: boolean) => void, sub?: string): void { this.text(label, x, y + (sub ? -12 : 0), 34); if (sub) this.text(sub, x, y + 20, 23, { color: C.dim, kind: 'body' }); const X = x + w - 96; this.box(X, y - 25, 96, 50, on ? C.accent : '#2b2c23', 25, on ? '#ffe07a' : '#4c4c3b'); this.c.fillStyle = on ? C.ink : C.dim; this.c.beginPath(); this.c.arc(on ? X + 71 : X + 25, y, 17, 0, 7); this.c.fill(); this.hit(id, X - 10, y - 32, 116, 64, () => f(!on), 30); }
  slider(id: string, label: string, x: number, y: number, w: number, v: number, f: (v: number) => void, show?: (v: number) => string): void { this.text(label, x, y, 34); const X = x + w * 0.42, W = w * 0.46; this.box(X, y - 8, W, 16, '#2b2c23', 8, '#4c4c3b'); this.box(X, y - 8, Math.max(16, W * v), 16, C.accent, 8); this.c.fillStyle = C.text; this.c.beginPath(); this.c.arc(X + W * v, y, 19, 0, 7); this.c.fill(); this.text(show ? show(v) : `${Math.round(v * 100)}%`, x + w, y, 30, { color: C.dim, align: 'right' }); this.regions.push({ id, x: X - 24, y: y - 32, w: W + 48, h: 64, r: 30, drag: (px) => f(Math.max(0, Math.min(1, (px - X) / W))) }); }
  segments<T extends string>(id: string, label: string, x: number, y: number, w: number, v: T, opts: readonly (readonly [T, string])[], f: (v: T) => void): void { this.text(label, x, y, 34); const X = x + w * 0.42, W = (w * 0.58) / opts.length; opts.forEach(([k, l], i) => this.button(id + k, l, X + i * W, y - 27, W - 8, 54, () => f(k), { active: k === v, size: 28 })); }
  /** Drawn icons, so nothing depends on emoji fonts. */
  icon(k: string, x: number, y: number, s: number, col: string): void {
    const c = this.c; c.save(); c.translate(x, y); c.scale(s / 24, s / 24); c.strokeStyle = c.fillStyle = col; c.lineWidth = 2.3; c.lineCap = c.lineJoin = 'round'; const L = (...p: number[]): void => { c.beginPath(); c.moveTo(p[0]!, p[1]!); for (let i = 2; i < p.length; i += 2) c.lineTo(p[i]!, p[i + 1]!); c.stroke(); };
    switch (k) {
      case 'flag': L(-7, 10, -7, -10); c.beginPath(); c.moveTo(-7, -9); c.lineTo(8, -9); c.lineTo(4, -4); c.lineTo(8, 1); c.lineTo(-7, 1); c.closePath(); c.fill(); break;
      case 'mic': case 'muted': c.beginPath(); c.roundRect(-3.6, -10, 7.2, 13, 3.6); c.fill(); c.beginPath(); c.arc(0, -1, 7, 0.15, Math.PI - 0.15); c.stroke(); L(0, 6, 0, 10); L(-4, 10, 4, 10); if (k === 'muted') { c.strokeStyle = C.bad; c.lineWidth = 3; L(-9, -9, 9, 9); } break;
      case 'crown': c.beginPath(); c.moveTo(-9, 7); c.lineTo(-10, -6); c.lineTo(-4, 0); c.lineTo(0, -8); c.lineTo(4, 0); c.lineTo(10, -6); c.lineTo(9, 7); c.closePath(); c.fill(); break;
      case 'check': c.lineWidth = 3.4; L(-8, 0, -2, 6, 9, -7); break; case 'cross': c.lineWidth = 3; L(-7, -7, 7, 7); L(7, -7, -7, 7); break;
      case 'amber': c.beginPath(); c.moveTo(0, -10); c.lineTo(8, -3); c.lineTo(5, 8); c.lineTo(-5, 8); c.lineTo(-8, -3); c.closePath(); c.fill(); c.strokeStyle = 'rgba(0,0,0,.35)'; c.lineWidth = 1.6; L(-8, -3, 8, -3); L(0, -10, -3, -3, 0, 8, 3, -3, 0, -10); break;
      case 'tape': c.lineWidth = 1.7; c.beginPath(); c.roundRect(-11, -7, 22, 14, 2.2); c.stroke(); c.beginPath(); c.arc(-4.4, -1, 2, 0, 7); c.stroke(); c.beginPath(); c.arc(4.4, -1, 2, 0, 7); c.stroke(); L(-6, 7, -4.4, 3.6, 4.4, 3.6, 6, 7); L(-2.4, -1, 2.4, -1); break;
      case 'lock': c.beginPath(); c.roundRect(-7, -1, 14, 11, 2); c.fill(); c.beginPath(); c.arc(0, -2, 5, Math.PI, 0); c.stroke(); break;
      case 'people': c.beginPath(); c.arc(-4, -5, 4, 0, 7); c.arc(6, -4, 3, 0, 7); c.fill(); c.beginPath(); c.ellipse(-4, 7, 7, 6, 0, Math.PI, 0); c.fill(); c.beginPath(); c.ellipse(7, 7, 5, 5, 0, Math.PI, 0); c.fill(); break;
      case 'plus': c.lineWidth = 3; L(-8, 0, 8, 0); L(0, -8, 0, 8); break; case 'door': c.strokeRect(-6, -10, 12, 20); c.beginPath(); c.arc(2.5, 0, 1.4, 0, 7); c.fill(); break; case 'back': c.lineWidth = 3; L(4, -8, -5, 0, 4, 8); break;
      case 'gear': for (let i = 0; i < 8; i++) { c.save(); c.rotate((i * Math.PI) / 4); c.fillRect(-2, -11, 4, 6); c.restore(); } c.lineWidth = 4; c.beginPath(); c.arc(0, 0, 5.5, 0, 7); c.stroke(); break;
      case 'skull': c.beginPath(); c.arc(0, -2, 9, 0, 7); c.fill(); c.fillRect(-5, 4, 10, 6); c.fillStyle = C.bg; c.beginPath(); c.arc(-3.5, -2, 2.4, 0, 7); c.arc(3.5, -2, 2.4, 0, 7); c.fill(); break; case 'dot': c.beginPath(); c.arc(0, 0, 5, 0, 7); c.fill(); break; default:
    }
    c.restore();
  }
}

const FRAG = `uniform sampler2D map; uniform vec4 hov; uniform vec2 px; uniform float hr, press, gain; varying vec2 u; void main(){ vec4 t = texture2D(map, u); if (t.a < 0.02) discard; vec2 p = vec2(u.x, 1.0 - u.y) * px;
if (hov.z > 0.0) { vec2 q = abs(p - hov.xy - hov.zw * 0.5) - hov.zw * 0.5 + hr; float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - hr; float in_ = smoothstep(1.0, -1.0, d); t.rgb = mix(t.rgb, vec3(1.0, 0.93, 0.70), in_ * (0.10 + press * 0.30)); t.rgb = mix(t.rgb, vec3(1.0, 0.80, 0.22), smoothstep(4.5, 2.5, abs(d + 2.0))); }
gl_FragColor = vec4(t.rgb * gain, t.a);
#include <colorspace_fragment>
}`;
/** A physical screen in the world. Hover feedback happens in the shader, so pointing at things never re-uploads a texture. */
export class Panel {
  readonly mesh: THREE.Mesh<THREE.BufferGeometry, THREE.ShaderMaterial>; readonly ui: Ui; readonly w: number; readonly h: number; private readonly tex: THREE.CanvasTexture; private readonly draw: (u: Ui) => void; dirty = true; enabled = true; hover: Region | null = null; private readonly inv = new THREE.Matrix4(); private readonly o = new THREE.Vector3(); private readonly d = new THREE.Vector3(); private press = 0; private lastDraw = -9; readonly name: string; reach = 7;
  constructor(name: string, w: number, h: number, pxW: number, draw: (u: Ui) => void, over = false) {
    this.name = name; this.w = w; this.h = h; const c = document.createElement('canvas'); c.width = pxW; c.height = Math.round((pxW * h) / w); this.ui = new Ui(c.getContext('2d')!, c.width, c.height); this.draw = draw; this.tex = new THREE.CanvasTexture(c); this.tex.colorSpace = THREE.SRGBColorSpace; this.tex.anisotropy = 4; this.tex.generateMipmaps = true; this.tex.minFilter = THREE.LinearMipmapLinearFilter;
    this.mesh = new THREE.Mesh(new THREE.PlaneGeometry(w, h), new THREE.ShaderMaterial({ transparent: true, depthTest: !over, depthWrite: false, uniforms: { map: { value: this.tex }, hov: { value: new THREE.Vector4() }, px: { value: new THREE.Vector2(c.width, c.height) }, hr: { value: 12 }, press: { value: 0 }, gain: { value: 1 } }, vertexShader: 'varying vec2 u; void main(){ u = uv; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); }', fragmentShader: FRAG })); this.mesh.renderOrder = over ? 40 : 7; this.mesh.name = 'panel:' + name;
  }
  place(pos: readonly number[], yaw: number, tilt = 0): this { this.mesh.position.set(pos[0]!, pos[1]!, pos[2]!); this.mesh.rotation.set(tilt, yaw, 0, 'YXZ'); return this; }
  redraw(): void { this.dirty = true; }
  /** Repaint at most twelve times a second, and only while someone could be looking. */
  update(t: number, dt: number, cam?: THREE.Vector3): void { this.press = Math.max(0, this.press - dt * 5); this.mesh.material.uniforms['press']!.value = this.press; if (!this.dirty || !this.mesh.visible || t - this.lastDraw < 0.08 || (cam && cam.distanceTo(this.mesh.getWorldPosition(this.o)) > 26)) return; this.lastDraw = t; this.dirty = false; this.draw(this.ui); this.tex.needsUpdate = true; if (this.hover) this.setHover(this.ui.regions.find((r) => r.id === this.hover!.id) ?? null); }
  /** Intersect a world ray; gives the distance and pixel position. */
  cast(origin: THREE.Vector3, dir: THREE.Vector3): { t: number; x: number; y: number } | null { if (!this.mesh.visible || !this.enabled) return null; this.inv.copy(this.mesh.matrixWorld).invert(); this.o.copy(origin).applyMatrix4(this.inv); this.d.copy(dir).transformDirection(this.inv); const s = this.mesh.matrixWorld.getMaxScaleOnAxis(); if (this.o.z <= 0 || this.d.z >= -1e-4) return null; const t = -this.o.z / this.d.z, x = this.o.x + this.d.x * t, y = this.o.y + this.d.y * t; if (Math.abs(x) > this.w / 2 || Math.abs(y) > this.h / 2) return null; return { t: t * s, x: (x / this.w + 0.5) * this.ui.w, y: (0.5 - y / this.h) * this.ui.h }; }
  /** Signed height of a point above the screen, plus its pixel position. */
  over(p: THREE.Vector3): { z: number; x: number; y: number } | null { if (!this.mesh.visible || !this.enabled) return null; this.inv.copy(this.mesh.matrixWorld).invert(); this.o.copy(p).applyMatrix4(this.inv); if (Math.abs(this.o.x) > this.w / 2 || Math.abs(this.o.y) > this.h / 2) return null; return { z: this.o.z, x: (this.o.x / this.w + 0.5) * this.ui.w, y: (0.5 - this.o.y / this.h) * this.ui.h }; }
  region(x: number, y: number): Region | null { for (let i = this.ui.regions.length - 1; i >= 0; i--) { const r = this.ui.regions[i]!; if (x >= r.x && x <= r.x + r.w && y >= r.y && y <= r.y + r.h) return r; } return null; }
  setHover(r: Region | null): void { this.hover = r; (this.mesh.material.uniforms['hov']!.value as THREE.Vector4).set(r?.x ?? 0, r?.y ?? 0, r?.w ?? 0, r?.h ?? 0); this.mesh.material.uniforms['hr']!.value = r?.r ?? 0; }
  flash(): void { this.press = 1; }
}

/** Lasers and fingertips. Either hand can point; touching a screen works too. */
export class Pointers {
  readonly panels: Panel[] = []; readonly group = new THREE.Group(); private readonly beams: THREE.Mesh[] = []; private readonly dots: THREE.Mesh[] = []; private readonly poke: (Panel | null)[] = [null, null]; private readonly drags: ({ p: Panel; id: string } | null)[] = [null, null]; private readonly o = new THREE.Vector3(); private readonly d = new THREE.Vector3(); private readonly n = new THREE.Vector3(); onClick: (hand: 0 | 1, at: THREE.Vector3) => void = () => {}; onHover: (hand: 0 | 1) => void = () => {}; readonly busy = [false, false]; private readonly last: (string | null)[] = [null, null];
  constructor() { const bm = new THREE.ShaderMaterial({ transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, vertexShader: 'varying vec2 u; void main(){ u = uv; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); }', fragmentShader: 'varying vec2 u; void main(){ gl_FragColor = vec4(vec3(1.0, 0.82, 0.35) * (0.10 + 0.55 * u.y), 1.0); }' }), dm = new THREE.MeshBasicMaterial({ color: 0xffdf80, toneMapped: false, depthTest: false, transparent: true }); for (let i = 0; i < 2; i++) { const b = new THREE.Mesh(new THREE.CylinderGeometry(0.0012, 0.0026, 1, 6, 1, true).translate(0, 0.5, 0).rotateX(-Math.PI / 2), bm), dot = new THREE.Mesh(new THREE.CircleGeometry(0.009, 20), dm); b.renderOrder = 41; dot.renderOrder = 42; this.beams.push(b); this.dots.push(dot); this.group.add(b, dot); } }
  update(hands: readonly [Hand, Hand], toWorld: (p: THREE.Vector3, out: THREE.Vector3) => THREE.Vector3, yaw: number, tips: readonly THREE.Vector3[], flat: boolean): void {
    const hovered = new Map<Panel, Region>(); for (let i = 0; i < 2; i++) {
      const h = hands[i]!, beam = this.beams[i]!, dot = this.dots[i]!; beam.visible = dot.visible = false; this.busy[i] = false; if (!h.tracked || (flat && i === 0)) { this.poke[i] = null; continue; }
      // Fingertip contact wins over the laser.
      let touched = false; for (const p of this.panels) { const q = p.over(tips[i]!); if (!q || flat) continue; if (q.z < 0.09 && q.z > -0.12) { touched = true; this.busy[i] = true; const r = p.region(q.x, q.y); if (r) hovered.set(p, r); if (q.z < 0.012 && this.poke[i] !== p) { this.poke[i] = p; if (r) this.press(p, r, q.x, i as 0 | 1, tips[i]!); } else if (q.z < 0.02 && r?.drag) r.drag(q.x); if (q.z > 0.03 && this.poke[i] === p) this.poke[i] = null; break; } } if (touched) continue; this.poke[i] = null;
      toWorld(h.rayPos, this.o); this.d.copy(h.rayDir).applyAxisAngle(this.n.set(0, 1, 0), yaw).normalize(); let best: { t: number; x: number; y: number } | null = null, P: Panel | null = null; for (const p of this.panels) { const c = p.cast(this.o, this.d); if (c && c.t < p.reach && (!best || c.t < best.t)) { best = c; P = p; } } const dr = this.drags[i]; if (dr && !h.upTrigger && h.trigger > 0.3) { const c = dr.p.cast(this.o, this.d); if (c) dr.p.ui.regions.find((r) => r.id === dr.id)?.drag?.(c.x); } else this.drags[i] = null; if (!best || !P) { this.last[i] = null; continue; }
      const r = P.region(best.x, best.y); if (r) hovered.set(P, r); const key = r ? P.name + r.id : null; if (key && key !== this.last[i]) this.onHover(i as 0 | 1); this.last[i] = key; this.busy[i] = true; if (!flat) { beam.visible = true; beam.position.copy(this.o); beam.lookAt(this.n.copy(this.o).sub(this.d)); beam.scale.set(1, 1, best.t); } dot.visible = true; dot.position.copy(this.o).addScaledVector(this.d, best.t - 0.004); dot.quaternion.copy(P.mesh.getWorldQuaternion(new THREE.Quaternion())); dot.scale.setScalar(Math.max(0.6, best.t * 0.75)); if (h.hitTrigger && r) this.press(P, r, best.x, i as 0 | 1, dot.position);
    }
    for (const p of this.panels) { const r = hovered.get(p) ?? null; if (r?.id !== p.hover?.id) p.setHover(r); }
  }
  private press(p: Panel, r: Region, x: number, i: 0 | 1, at: THREE.Vector3): void { p.flash(); this.onClick(i, at); if (r.drag) { this.drags[i] = { p, id: r.id }; r.drag(x); } else r.on?.(); p.redraw(); }
}
