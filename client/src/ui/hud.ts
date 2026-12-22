import * as THREE from 'three';
import { settings } from '../core/settings.ts';
import { C, Panel, type Ui } from './panel.ts';

interface Note { text: string; kind: 'good' | 'bad' | 'info'; until: number }
const COL = { good: C.good, bad: C.bad, info: C.accent } as const;
/** Short messages. In a headset they drift along in front of you; on a flat screen they are ordinary page elements. */
export class Hud {
  private readonly notes: Note[] = []; private caps: { text: string; until: number }[] = []; private big = ''; private sub = ''; private bigUntil = 0; readonly panel: Panel; private readonly pos = new THREE.Vector3(); private first = true; private readonly el = (id: string): HTMLElement => document.getElementById(id)!; readonly hintPanel: Panel; private hintText = ''; private hintFor = ''; private hintAt = 0; private flatKey = ''; now = 0; clicks: () => void = () => {};
  constructor() {
    this.panel = new Panel('hud', 1.0, 0.84, 1100, (u) => this.draw(u), true); this.panel.enabled = false;
    this.hintPanel = new Panel('hint', 0.56, 0.075, 720, (u) => { u.regions = []; u.c.clearRect(0, 0, u.w, u.h); u.c.font = u.font(50); const w = Math.min(u.w - 8, u.c.measureText(this.hintText).width + 56); u.box(u.w / 2 - w / 2, 8, w, u.h - 16, 'rgba(14,15,11,.82)', 40, C.line); u.text(this.hintText, u.w / 2, u.h / 2 + 2, 50, { align: 'center', max: u.w - 50 }); }, true); this.hintPanel.enabled = false; this.hintPanel.mesh.visible = false;
  }
  /** No mission titles while the results are up. */ quiet = false;
  toast(text: string, kind: 'good' | 'bad' | 'info' = 'info'): void { const l = this.notes.find((n) => n.text === text); if (l) l.until = this.now + 3.6; else { this.notes.push({ text, kind, until: this.now + 3.2 + text.length * 0.035 }); if (this.notes.length > 4) this.notes.shift(); } this.panel.redraw(); this.flatKey = ''; }
  caption(text: string): void { if (!settings.captions) return; const l = this.caps.find((c) => c.text === text); if (l) l.until = this.now + 2; else { this.caps.push({ text, until: this.now + 2.2 }); if (this.caps.length > 3) this.caps.shift(); } this.panel.redraw(); this.flatKey = ''; }
  title(big: string, sub = '', secs = 4): void { if (this.quiet && big) return; this.big = big; this.sub = sub; this.bigUntil = this.now + secs; this.panel.redraw(); this.flatKey = ''; }
  hint(text: string, at: THREE.Vector3): void { this.hintFor = text; this.hintAt = this.now; this.hintPanel.mesh.position.copy(at); }
  private draw(u: Ui): void {
    u.regions = []; const c = u.c; c.clearRect(0, 0, u.w, u.h); if (this.big) { c.shadowColor = 'rgba(0,0,0,.9)'; c.shadowBlur = 18; u.text(this.big, u.w / 2, 110, this.big.length < 4 ? 190 : 82, { kind: 'head', align: 'center', color: C.accent, max: u.w - 40 }); if (this.sub) u.wrap(this.sub, u.w / 2, this.big.length < 4 ? 250 : 185, u.w * 0.8, 34, { align: 'center', color: C.text, lines: 3 }); c.shadowBlur = 0; }
    let y = u.h - 40; for (const k of this.caps) { const cw = u.width(k.text, 32) + 44; u.box(u.w / 2 - cw / 2, y - 21, cw, 42, 'rgba(14,15,11,.72)', 21); u.text(k.text, u.w / 2, y + 1, 32, { align: 'center', color: C.text }); y -= 44; } for (const n of [...this.notes].reverse()) { c.font = u.font(38); const w = Math.min(u.w - 40, c.measureText(n.text).width + 90); u.box(u.w / 2 - w / 2, y - 30, w, 60, 'rgba(14,15,11,.86)', 30); u.icon('dot', u.w / 2 - w / 2 + 32, y, 36, COL[n.kind]); u.text(n.text, u.w / 2 + 16, y + 1, 38, { align: 'center', max: w - 80 }); y -= 70; }
  }
  update(dt: number, t: number, xr: boolean, head: THREE.Vector3, q: THREE.Quaternion, black: boolean): void {
    this.now = t; let ch = false; for (let i = this.notes.length - 1; i >= 0; i--) if (this.notes[i]!.until < t) { this.notes.splice(i, 1); ch = true; } const n = this.caps.length; this.caps = this.caps.filter((c) => c.until > t); if (n !== this.caps.length) ch = true; if (this.big && t > this.bigUntil) { this.big = ''; ch = true; } if (ch) { this.panel.redraw(); this.flatKey = ''; }
    const m = this.panel.mesh; m.visible = xr && (this.big !== '' || this.notes.length > 0 || this.caps.length > 0); const want = _v.set(0, black ? 0 : -0.04, -1.05).applyQuaternion(q).add(head); if (this.first || this.pos.distanceTo(want) > 1.6) { this.pos.copy(want); this.first = false; } else this.pos.lerp(want, 1 - Math.exp(-dt * (black ? 20 : 5))); m.position.copy(this.pos); m.lookAt(head); this.panel.update(t, dt);
    const h = this.hintPanel, on = this.hintFor !== '' && t - this.hintAt < 0.25; if (on && this.hintText !== this.hintFor) { this.hintText = this.hintFor; h.redraw(); } h.mesh.visible = on; if (on) { h.mesh.lookAt(head); h.mesh.scale.setScalar(Math.max(0.55, Math.min(1.5, h.mesh.position.distanceTo(head) * 0.9))); h.update(t, dt); }
    if (!xr) { const key = this.notes.map((x) => x.kind + x.text).join('|') + '#' + this.caps.map((x) => x.text).join('|') + '#' + this.big + this.sub; if (key !== this.flatKey) { this.flatKey = key; const box = this.el('toasts'); box.replaceChildren(...this.notes.map((x) => { const d = document.createElement('div'); d.className = 'toast ' + x.kind; d.textContent = x.text; return d; })); this.el('caps').textContent = this.caps.map((x) => x.text).join('  \u00b7  '); this.el('big').textContent = this.big; this.el('bigsub').textContent = this.big ? this.sub : ''; } }
  }
}
const _v = new THREE.Vector3();
