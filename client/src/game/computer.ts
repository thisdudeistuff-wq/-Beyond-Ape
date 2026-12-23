import * as THREE from 'three';
import { boxTriangles, mergeTriangles, Surface, type TriMesh } from '../../../shared/physics/collision.ts';
import { furColor, typedFur } from '../../../shared/sim/catalog.ts';
import type { LevelView } from '../render/level.ts';
import type { MeshAsset } from '../render/mesh.ts';
import { newAmbient, uber } from '../render/uber.ts';
import { Panel, type Ui } from '../ui/panel.ts';
import type { AppApi } from './state.ts';
import { PAGES, Typing, type KeyId, type Page } from './typing.ts';

const V = (x = 0, y = 0, z = 0): THREE.Vector3 => new THREE.Vector3(x, y, z), v1 = V();
/** Everything on the key deck is measured in metres on its sloped surface: x to the right, z towards the player. */
const PITCH = 0.066, CAP = 0.058, DECK = { w: 0.916, d: 0.29 }, LIFT = 0.0235, TRAVEL = 0.013, PX = 2048;
interface Key { id: KeyId; label: string; x: number; z: number; w: number; d: number; look: 'plain' | 'dark' | 'gold' }
const KEYS: Key[] = [];
['1234567890', 'QWERTYUIOP', 'ASDFGHJKL-', 'ZXCVBNM'].forEach((row, r) => [...row].forEach((k, i) => KEYS.push({ id: k, label: k, x: (i - 4.5) * PITCH, z: (r - 1.5) * PITCH, w: CAP, d: CAP, look: 'plain' })));
KEYS.push({ id: 'SPACE', label: 'SPACE', x: 3.5 * PITCH, z: 1.5 * PITCH, w: PITCH * 2 + CAP, d: CAP, look: 'plain' });
(['NAME', 'COLOR', 'CODE', 'PUBLIC'] as const).forEach((k, i) => KEYS.push({ id: k, label: k, x: -5.92 * PITCH, z: (i - 1.5) * PITCH, w: 0.104, d: CAP, look: 'dark' }));
(['DELETE', 'CLEAR'] as const).forEach((k, i) => KEYS.push({ id: k, label: k, x: 5.92 * PITCH, z: (i - 1.5) * PITCH, w: 0.104, d: CAP, look: 'dark' })); KEYS.push({ id: 'ENTER', label: 'ENTER', x: 5.92 * PITCH, z: PITCH, w: 0.104, d: PITCH + CAP, look: 'gold' });

/** Moulded keycaps: a tapered skirt, a soft shoulder and a shallow dish, all in one buffer so the whole board is one draw. */
const CORNER = 4, RIM = 4 * (CORNER + 1), RINGS: [number, number][] = [[0, 0], [0.0045, 0.016], [0.0062, 0.0195], [0.0088, 0.0212], [0.016, 0.0204]], PER = RIM * RINGS.length + 1;
function keycaps(): THREE.BufferGeometry {
  const pos: number[] = [], uv: number[] = [], idx: number[] = []; for (const k of KEYS) { const o = pos.length / 3, add = (x: number, y: number, z: number): void => { pos.push(k.x + x, y, k.z + z); uv.push((k.x + x) / DECK.w + 0.5, 0.5 - (k.z + z) / DECK.d); };
    for (const [inset, y] of RINGS) { const hw = k.w / 2 - inset, hd = k.d / 2 - inset, r = Math.max(0.003, 0.0085 - inset * 0.3); for (let c = 0; c < 4; c++) for (let i = 0; i <= CORNER; i++) { const a = (c + i / CORNER) * (Math.PI / 2), sx = c === 0 || c === 3 ? 1 : -1, sz = c < 2 ? 1 : -1; add(sx * (hw - r) + Math.cos(a) * r, y, sz * (hd - r) + Math.sin(a) * r); } } add(0, 0.0198, 0);
    for (let q = 0; q < RINGS.length - 1; q++) for (let i = 0; i < RIM; i++) { const j = (i + 1) % RIM, a = o + q * RIM + i, b = o + q * RIM + j, c = a + RIM, d = b + RIM; idx.push(a, c, b, b, c, d); } const top = o + (RINGS.length - 1) * RIM, mid = o + PER - 1; for (let i = 0; i < RIM; i++) idx.push(top + i, mid, top + ((i + 1) % RIM)); }
  const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(pos), 3).setUsage(THREE.DynamicDrawUsage)); g.setAttribute('uv', new THREE.BufferAttribute(new Float32Array(uv), 2)); g.setIndex(idx); g.computeVertexNormals(); return g;
}
/** Printed legends and moulded colour, laid flat over the whole board. */
function legends(): THREE.CanvasTexture {
  const c = document.createElement('canvas'); c.width = PX; c.height = Math.round((PX * DECK.d) / DECK.w); const g = c.getContext('2d')!, S = PX / DECK.w; g.fillStyle = '#2a1e14'; g.fillRect(0, 0, c.width, c.height); g.textAlign = 'center'; g.textBaseline = 'middle';
  let seed = 7; const rnd = (): number => (seed = (seed * 16807) % 2147483647) / 2147483647; for (const k of KEYS) { const x = (k.x + DECK.w / 2) * S, y = (k.z + DECK.d / 2) * S, w = k.w * S, h = k.d * S, [a, b, ink] = k.look === 'gold' ? ['#e5b02a', '#c08a12', '#231703'] : k.look === 'dark' ? ['#54402f', '#3d2c1f', '#f4e6c6'] : ['#e9dcbd', '#cfbf99', '#2a2018'], q = g.createLinearGradient(0, y - h / 2, 0, y + h / 2); q.addColorStop(0, a); q.addColorStop(1, b); g.fillStyle = q; g.fillRect(x - w / 2 - 3, y - h / 2 - 3, w + 6, h + 6);
    // Fingers have been here before: a soft grey sheen in the middle and a few scuffs.
    const s = g.createRadialGradient(x, y, 2, x, y, Math.min(w, h) * 0.42); s.addColorStop(0, `rgba(70,50,25,${0.05 + rnd() * 0.13})`); s.addColorStop(1, 'rgba(70,50,25,0)'); g.fillStyle = s; g.fillRect(x - w / 2, y - h / 2, w, h); for (let i = 0; i < 4; i++) { g.fillStyle = `rgba(255,248,225,${rnd() * 0.10})`; g.fillRect(x + (rnd() - 0.5) * w * 0.7, y + (rnd() - 0.5) * h * 0.7, 2 + rnd() * 12, 1 + rnd() * 2); }
    g.fillStyle = ink; const one = k.label.length === 1; let px = one ? 78 : 50; g.font = `700 ${px}px ${one ? 'Oswald' : '"Barlow Condensed"'}, sans-serif`; const room = w - 46; while (!one && px > 20 && g.measureText(k.label).width > room) { px -= 2; g.font = `700 ${px}px "Barlow Condensed", sans-serif`; } g.fillText(k.label, x, y + (one ? 5 : 2)); }
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; return t;
}
const flat = (r: number, g: number, b: number): THREE.DataTexture => { const t = new THREE.DataTexture(new Uint8Array([r, g, b, 255]), 1, 1); t.needsUpdate = true; return t; };

const TUBE = { bg: '#0d0803', text: '#ffc247', dim: '#d59a3a', faint: '#5a3c14', good: '#a8e06a', bad: '#ff7a4d' } as const;
const TITLE: Record<Page, string> = { name: 'NAME', color: 'COLOR', code: 'CODE' };

/** The computer in Arrivals. Its keys are pressed with fingertips, a pointer, or a real keyboard on the desk of anyone playing through a PC. */
export class Computer {
  readonly group = new THREE.Group(); readonly typing: Typing; readonly screen: Panel; readonly keys: Panel; private readonly caps: THREE.Mesh; private readonly deck = new THREE.Group(); private readonly rest: Float32Array; private readonly down = new Float32Array(KEYS.length); private readonly hit = new Float32Array(KEYS.length).fill(-9); private readonly pos: THREE.Vector3; private readonly api: AppApi; private blink = false; private far = true;
  constructor(level: LevelView, asset: MeshAsset, api: AppApi, at: readonly [number, number, number], yaw: number) {
    this.api = api; const s = api.s, h = asset.head as unknown as { deck: number[]; face: number[] }, G = this.group; this.pos = V(...at); G.position.copy(this.pos); G.rotation.y = yaw; const amb = newAmbient(); level.sampleProbes(v1.set(at[0] + Math.sin(yaw) * 0.3, at[1] + 0.7, at[2] + Math.cos(yaw) * 0.3), amb); for (const a of amb) a.multiplyScalar(1.2);
    G.add(new THREE.Mesh(asset.lods[0]!['body']!, uber({ mode: 'probe', ...asset.tex }, amb)), new THREE.Mesh(asset.lods[0]!['lamp']!, uber({ mode: 'probe', ...asset.tex, emissive: 0xff5a14 }, amb)));
    // A soft shadow holds it to the floor.
    const sh = new THREE.Mesh(new THREE.PlaneGeometry(1.25, 0.95).rotateX(-Math.PI / 2), new THREE.ShaderMaterial({ transparent: true, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -2, polygonOffsetUnits: -6, vertexShader: 'varying vec2 u; void main(){ u = uv * 2.0 - 1.0; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); }', fragmentShader: 'varying vec2 u; void main(){ vec2 q = max(abs(u) - vec2(0.38, 0.40), 0.0); gl_FragColor = vec4(0.0, 0.0, 0.0, 0.62 * smoothstep(0.55, 0.0, length(q))); }' })); sh.position.set(0, 0.006, 0.02); G.add(sh);
    // ---- keys
    const D = this.deck, [dx, dy, dz, tilt] = h.deck as [number, number, number, number]; D.position.set(dx, dy, dz); D.rotation.x = (tilt * Math.PI) / 180; G.add(D); this.caps = new THREE.Mesh(keycaps(), uber({ mode: 'probe', map: legends(), normalMap: flat(128, 128, 255), ormMap: flat(255, 118, 0) }, amb)); this.caps.position.y = 0.004; this.caps.frustumCulled = false; D.add(this.caps); this.rest = new Float32Array(this.caps.geometry.getAttribute('position').array);
    this.typing = new Typing((m) => api.send(m), () => s.online);
    this.keys = new Panel('keys', DECK.w, DECK.d, 1024, (u) => { u.regions = []; const S = u.w / DECK.w; KEYS.forEach((k, i) => u.hit(k.id, (k.x - k.w / 2 + DECK.w / 2) * S, (k.z - k.d / 2 + DECK.d / 2) * S, k.w * S, k.d * S, () => { this.hit[i] = api.time(); this.press(k.id); }, 10)); }); this.keys.mesh.material.visible = false; this.keys.reach = 3; this.keys.touch = -0.002; this.keys.lift = 0.010; this.keys.mesh.rotation.x = -Math.PI / 2; this.keys.mesh.position.y = 0.004 + LIFT; D.add(this.keys.mesh);
    // ---- picture tube
    const [fx, fy, fz, ft] = h.face as [number, number, number, number]; this.screen = new Panel('computer', 0.546, 0.394, 1000, (u) => this.draw(u)); this.screen.reach = 3; this.screen.mesh.position.set(fx, fy, fz); this.screen.mesh.rotation.x = (ft * Math.PI) / 180; this.screen.mesh.material.uniforms['gain']!.value = 1.15; G.add(this.screen.mesh);
    level.world.statics.push(this.solid(at, yaw)); const again = (): void => this.screen.redraw(); s.on(['profile'], () => { if (s.profile) this.typing.profile(s.profile); again(); }); s.on(['room', 'players', 'online'], () => { if (s.room) this.typing.room(s.room); again(); }); if (s.profile) this.typing.profile(s.profile);
  }
  private solid(at: readonly number[], yaw: number): TriMesh { const parts = [boxTriangles(0, 0.03, -0.05, 0.6, 0.06, 0.47), boxTriangles(0, 0.16, -0.075, 0.4, 0.26, 0.26), boxTriangles(0, 0.64, -0.16, 0.74, 0.52, 0.36)].map((b) => ({ ...b, surface: Surface.Metal })), m = new THREE.Matrix4().makeRotationY(yaw).setPosition(at[0]!, at[1]!, at[2]!); for (const p of parts) for (let i = 0; i < p.positions.length; i += 3) { v1.fromArray(p.positions, i).applyMatrix4(m); p.positions[i] = v1.x; p.positions[i + 1] = v1.y; p.positions[i + 2] = v1.z; } return mergeTriangles(parts); }
  press(k: KeyId): void { this.typing.press(k); this.screen.redraw(); }
  refused(msg: string): void { this.typing.refused(msg); this.screen.redraw(); }
  /** A real keyboard types here too, for anyone in a headset on a PC. */
  real(e: KeyboardEvent): boolean { const k = e.key, id: KeyId | null = k === 'Enter' ? 'ENTER' : k === 'Backspace' ? 'DELETE' : k === 'Escape' ? 'CLEAR' : k === ' ' ? 'SPACE' : k === 'Tab' ? TITLE[PAGES[(PAGES.indexOf(this.typing.page) + 1) % 3]!] : /^[a-z0-9-]$/i.test(k) ? k.toUpperCase() : null; if (!id || e.ctrlKey || e.metaKey || e.altKey || this.far) return false; const i = KEYS.findIndex((q) => q.id === id); if (i >= 0) this.hit[i] = this.api.time(); this.press(id); return true; }

  update(t: number, dt: number, head: THREE.Vector3, tips: readonly THREE.Vector3[]): void {
    const d = head.distanceTo(this.pos), far = d > 3.2; if (far !== this.far) { this.far = far; this.screen.redraw(); } const on = Math.floor(t * 1.8) % 2 === 0; if (on !== this.blink && !far) { this.blink = on; this.screen.redraw(); } this.screen.update(t, dt, head); this.keys.update(t, dt); this.screen.enabled = this.keys.enabled = !far; this.caps.visible = d < 14; if (d > 6) return;
    // Caps follow a fingertip down and spring back.
    const want = new Float32Array(KEYS.length); KEYS.forEach((k, i) => { if (t - this.hit[i]! < 0.1) want[i] = -TRAVEL * 0.85; void k; }); for (const p of tips) { const o = this.keys.over(p); if (!o || o.z > 0 || o.z < -0.07) continue; const r = this.keys.region(o.x, o.y), i = r ? KEYS.findIndex((k) => k.id === r.id) : -1; if (i >= 0) want[i] = Math.min(want[i]!, Math.max(-TRAVEL, o.z)); }
    const a = this.caps.geometry.getAttribute('position') as THREE.BufferAttribute; let moved = false; for (let i = 0; i < KEYS.length; i++) { const v = this.down[i]!, n = v + (want[i]! - v) * Math.min(1, dt * (want[i]! < v ? 60 : 22)), q = Math.abs(n) < 1e-5 ? 0 : n; if (q === v) continue; this.down[i] = q; moved = true; for (let j = i * PER; j < (i + 1) * PER; j++) a.setY(j, this.rest[j * 3 + 1]! + q); } if (moved) a.needsUpdate = true;
  }

  private draw(u: Ui): void {
    const c = u.c, W = u.w, H = u.h, s = this.api.s, T = this.typing; u.regions = []; c.clearRect(0, 0, W, H); u.box(0, 0, W, H, TUBE.bg, 34); const g = c.createRadialGradient(W / 2, H * 0.46, 60, W / 2, H / 2, W * 0.66); g.addColorStop(0, 'rgba(255,150,30,.055)'); g.addColorStop(1, 'rgba(0,0,0,.55)'); u.box(0, 0, W, H, 'rgba(0,0,0,0)', 34); c.save(); u.round(0, 0, W, H, 34); c.clip(); c.fillStyle = g; c.fillRect(0, 0, W, H);
    if (this.far) { u.text('TYPE HERE', W / 2, H * 0.34, 168, { kind: 'head', align: 'center', color: TUBE.text }); u.text('Your name', W / 2, H * 0.58, 78, { align: 'center', color: TUBE.text }); u.text('Your color', W / 2, H * 0.71, 78, { align: 'center', color: TUBE.text }); u.text('Lobby code', W / 2, H * 0.84, 78, { align: 'center', color: TUBE.text }); }
    else {
      PAGES.forEach((p, i) => { const w = (W - 100) / 3, x = 40 + i * (w + 10), on = T.page === p; u.box(x, 34, w, 84, on ? TUBE.text : 'rgba(255,185,56,.07)', 10, on ? undefined : TUBE.faint); u.text(TITLE[p], x + w / 2, 78, 50, { kind: 'head', align: 'center', color: on ? '#1a1003' : TUBE.dim }); u.hit(p, x, 34, w, 84, () => { T.open(p); }, 10); });
      const cur = this.blink ? '_' : ''; if (T.page === 'name') { u.text('Your name', 48, 196, 46, { color: TUBE.dim }); this.typed(u, T.name, cur, 48, 312, W - 96, 132); u.text('This is what friends see above your head.', 48, 446, 40, { color: TUBE.dim, kind: 'body' }); }
      else if (T.page === 'color') { (['RED', 'GREEN', 'BLUE'] as const).forEach((l, i) => { const y = 190 + i * 118, on = T.row === i, v = T.rgb[i]!, hue = ['#ff5238', '#69d84a', '#4a8dff'][i]!; if (on) u.box(30, y - 50, W - 330, 100, 'rgba(255,185,56,.12)', 12, this.blink ? TUBE.text : TUBE.faint); u.text(l, 52, y + 2, 46, { kind: 'head', color: on ? TUBE.text : TUBE.dim }); for (let k = 1; k <= 9; k++) { const x = 212 + (k - 1) * 39; u.box(x, y - 26, 32, 52, k <= v ? hue : 'rgba(255,185,56,.10)', 5); u.hit(`${l}${k}`, x - 3, y - 44, 39, 88, () => T.channel(i, k === v ? k - 1 : k), 6); } u.text(String(v), 604, y + 3, 72, { kind: 'head', align: 'center', color: TUBE.text }); });
        const f = furColor(typedFur(...T.rgb)), css = `rgb(${f.map((v) => Math.round(255 * Math.min(1, v * 1.25) ** (1 / 2.2))).join()})`; u.box(W - 276, 152, 236, 296, css, 18, TUBE.dim); u.text('YOU', W - 158, 300, 74, { kind: 'head', align: 'center', color: f[0] * 0.3 + f[1] * 0.6 + f[2] * 0.1 > 0.22 ? '#17110a' : '#fff3d8' }); }
      else { u.text('Lobby code', 48, 196, 46, { color: TUBE.dim }); this.typed(u, T.code, cur, 48, 312, W - 96, 132, 14); const r = s.room; u.text(!s.online ? 'Playing offline' : r ? `You\u2019re in ${r.code}, ${r.public ? 'public' : 'private'}, ${s.players.length} of 12` : '', 48, 420, 44, { color: TUBE.text, max: W - 96, fit: true }); u.text('A new code opens a private lobby. PUBLIC finds an open one.', 48, 476, 34, { color: TUBE.dim, kind: 'body', max: W - 96, fit: true }); }
      c.fillStyle = TUBE.faint; c.fillRect(40, H - 168, W - 80, 3); u.wrap(T.note, 48, H - 116, W - 96, 44, { kind: 'label', color: T.tone === 'good' ? TUBE.good : T.tone === 'bad' ? TUBE.bad : TUBE.text, lines: 2, lead: 50 });
    }
    // Phosphor lines, and the darkness every old tube has in its corners.
    c.fillStyle = 'rgba(0,0,0,.16)'; for (let y = 0; y < H; y += 6) c.fillRect(0, y, W, 2); const e = c.createRadialGradient(W / 2, H / 2, W * 0.36, W / 2, H / 2, W * 0.68); e.addColorStop(0, 'rgba(0,0,0,0)'); e.addColorStop(1, 'rgba(0,0,0,.45)'); c.fillStyle = e; c.fillRect(0, 0, W, H); c.restore();
  }
  private typed(u: Ui, v: string, cur: string, x: number, y: number, w: number, size: number, space = 2): void { let k = size; while (k > 50 && u.width(v + '_', k, 'head') + v.length * space > w) k -= 6; u.text(v + cur, x, y, k, { kind: 'head', color: TUBE.text, space }); }
}
