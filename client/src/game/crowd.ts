import * as THREE from 'three';
import { Flag, newPose, type PlayerInfo, type Pose } from '../../../shared/net/protocol.ts';
import { Hit, Surface } from '../../../shared/physics/collision.ts';
import { settings } from '../core/settings.ts';
import type { PoseTrack } from '../net/sync.ts';
import type { Mirror } from '../render/effects.ts';
import type { LevelView } from '../render/level.ts';
import { Ui, C } from '../ui/panel.ts';
import { Avatar, type Kits } from './avatar.ts';

const v1 = new THREE.Vector3(), v2 = new THREE.Vector3();
/** Second set of meshes for one ape, posed by the same skeleton and drawn inside the glass. */
export class Twin {
  private readonly meshes: { m: THREE.Mesh; src: THREE.Mesh | null }[] = []; readonly av: Avatar; private readonly mir: Mirror; private readonly mats: THREE.Material[] = [];
  constructor(av: Avatar, mir: Mirror) { this.av = av; this.mir = mir; av.onChange = () => this.build(); this.build(); }
  private build(): void {
    this.drop(); const M = this.mir, amb = this.av.rig.amb, body = M.reflect(this.av.rig.material, amb); this.mats.push(body); for (const m of this.av.rig.twin(body, M.matrix)) { m.renderOrder = 13; this.meshes.push({ m, src: null }); M.group.add(m); }
    const cache = new Map<THREE.Material, THREE.ShaderMaterial>(); for (const s of [...this.av.gear, this.av.lamp, this.av.lens]) { let mt = cache.get(s.material as THREE.Material); if (!mt) { mt = M.reflect(s.material as THREE.ShaderMaterial, amb); cache.set(s.material as THREE.Material, mt); this.mats.push(mt); } const m = new THREE.Mesh(s.geometry, mt); m.matrixAutoUpdate = m.matrixWorldAutoUpdate = false; m.frustumCulled = false; m.renderOrder = 13; this.meshes.push({ m, src: s }); M.group.add(m); }
  }
  update(on: boolean): void { for (const { m, src } of this.meshes) { m.visible = on; if (!on) continue; if (src) m.matrixWorld.multiplyMatrices(this.mir.matrix, src.matrixWorld); else { const g = m.userData['group'] as string, s = this.av.rig.meshes[g]; if (s) m.geometry = s.geometry; } } }
  private drop(): void { for (const { m } of this.meshes) m.removeFromParent(); this.meshes.length = 0; for (const m of this.mats) m.dispose(); this.mats.length = 0; }
  dispose(): void { this.av.onChange = () => {}; this.drop(); }
}

/** Floating name plate. Redrawn only when something on it changes. */
class Tag {
  readonly mesh: THREE.Mesh<THREE.PlaneGeometry, THREE.MeshBasicMaterial>; private readonly tex: THREE.CanvasTexture; private readonly ui: Ui; private key = '';
  constructor() { const c = document.createElement('canvas'); c.width = 512; c.height = 112; this.ui = new Ui(c.getContext('2d')!, 512, 112); this.tex = new THREE.CanvasTexture(c); this.tex.colorSpace = THREE.SRGBColorSpace; this.tex.anisotropy = 4; this.mesh = new THREE.Mesh(new THREE.PlaneGeometry(0.46, 0.1), new THREE.MeshBasicMaterial({ map: this.tex, transparent: true, depthWrite: false, toneMapped: false })); this.mesh.renderOrder = 8; }
  set(p: PlayerInfo, talk: boolean, muted: boolean, mate: boolean): void { const k = [p.name, p.level, p.host, talk, muted, mate, p.status].join(); if (k === this.key) return; this.key = k; const u = this.ui, c = u.c; c.clearRect(0, 0, 512, 112); c.font = u.font(54); const w = Math.min(330, c.measureText(p.name).width), W = w + 118 + (p.host ? 44 : 0) + (talk || muted ? 48 : 0), x = 256 - W / 2; u.box(x, 14, W, 84, 'rgba(14,15,11,.78)', 42, talk ? C.good : mate ? C.info : undefined); let X = x + 22; u.text(String(p.level), X + 26, 58, 40, { kind: 'head', align: 'center', color: C.accent }); X += 64; if (p.host) { u.icon('crown', X + 16, 56, 34, C.accent); X += 44; } u.text(p.name, X, 58, 54, { max: 330, color: p.status === 'caught' ? '#ffb09e' : C.text }); X += w + 16; if (muted) u.icon('muted', X + 18, 56, 38, C.dim); else if (talk) u.icon('mic', X + 18, 56, 38, C.good); this.tex.needsUpdate = true; }
  dispose(): void { this.mesh.removeFromParent(); this.mesh.geometry.dispose(); this.mesh.material.dispose(); this.tex.dispose(); }
}

export interface Friend { pid: number; av: Avatar; tag: Tag; pose: Pose; info: PlayerInfo; touch: [boolean, boolean]; last: [THREE.Vector3, THREE.Vector3]; speed: [number, number]; twin: Twin | null; talk: boolean; seen: boolean; wet: boolean; inside: boolean }
export interface CrowdHost { slap(surface: number, p: THREE.Vector3, n: THREE.Vector3, speed: number): void; splash(p: THREE.Vector3, s: number): void; voice(pid: number, mouth: THREE.Vector3, muted: boolean, dt: number): number; party(): string; muted(pid: number): boolean }
/** Everyone else in the room. */
export class Crowd {
  readonly friends = new Map<number, Friend>(); private readonly kits: Kits; private readonly scene: THREE.Scene; private readonly hit = new Hit(); mirror: Mirror | null = null;
  constructor(kits: Kits, scene: THREE.Scene) { this.kits = kits; this.scene = scene; }
  sync(list: PlayerInfo[], me: number): void {
    for (const k of [...this.friends.keys()]) if (!list.some((p) => p.pid === k)) this.remove(k);
    for (const p of list) { if (p.pid === me) continue; let f = this.friends.get(p.pid); if (!f) { const av = new Avatar(this.kits); av.rig.addTo(this.scene); av.visible = false; f = { pid: p.pid, av, tag: new Tag(), pose: newPose(), info: p, touch: [false, false], last: [new THREE.Vector3(), new THREE.Vector3()], speed: [0, 0], twin: null, talk: false, seen: false, wet: false, inside: false }; av.dress(p.look); this.scene.add(f.tag.mesh); this.friends.set(p.pid, f); if (this.mirror) f.twin = new Twin(av, this.mirror); } else if (JSON.stringify(p.look) !== JSON.stringify(f.av.look)) f.av.dress(p.look); f.info = p; }
  }
  setMirror(m: Mirror | null): void { this.mirror = m; for (const f of this.friends.values()) { f.twin?.dispose(); f.twin = m ? new Twin(f.av, m) : null; } }
  remove(pid: number): void { const f = this.friends.get(pid); if (!f) return; f.twin?.dispose(); f.tag.dispose(); f.av.dispose(); this.friends.delete(pid); }
  update(dt: number, tracks: Map<number, PoseTrack>, level: LevelView | null, cam: THREE.Vector3, camQ: THREE.Quaternion, h: CrowdHost): void {
    const now = performance.now(); for (const f of this.friends.values()) {
      const t = tracks.get(f.pid), ok = !!t && t.sample(now, f.pose) && f.pose.head[1] > -40; if (ok !== f.seen) { f.seen = ok; f.inside = false; f.av.visible = ok; f.av.snap(); f.last[0].fromArray(f.pose.lp); f.last[1].fromArray(f.pose.rp); } f.tag.mesh.visible = ok && settings.names; if (!ok) { f.twin?.update(false); continue; }
      const A = f.av, P = f.pose, muted = h.muted(f.pid); A.setPose(P); A.torch = (P.flags & Flag.Torch) !== 0; const vol = h.voice(f.pid, v1.fromArray(P.head).add(v2.set(0, -0.05, -0.12).applyQuaternion(A.headQ)), muted, dt); f.talk = vol > 0.04 || (!muted && P.voice > 0.05); let look = 9; A.hasGaze = false; for (const g of this.friends.values()) if (g !== f && g.seen) { const d = g.av.head.distanceTo(A.head); if (d < Math.min(5, look)) { look = d; A.gazeTarget.copy(g.av.head); A.hasGaze = true; } } if (cam.distanceTo(A.head) < Math.min(5, look)) { A.gazeTarget.copy(cam); A.hasGaze = true; }
      // two apes in one spot: hide the other body while our eyes are inside it
      const gap = Math.min(cam.distanceTo(A.head), v1.copy(A.head).add(v2.set(0, -0.24, 0)).distanceTo(cam)), inside = gap < (f.inside ? 0.33 : 0.27); if (inside !== f.inside) { f.inside = inside; A.visible = !inside; }
      A.update(dt, Math.max(vol, P.voice), P.curl, P.flags, level, cam); f.twin?.update(this.mirror!.active && A.head.distanceTo(this.mirror!.center) < 10);
      for (let i = 0; i < 2; i++) { const p = A.hands[i]!, s = dt > 0 ? p.distanceTo(f.last[i]!) / dt : 0; f.speed[i]! = Math.max(s, f.speed[i]! * Math.exp(-dt * 9)); f.last[i]!.copy(p); const now2 = (P.flags & (i ? Flag.TouchR : Flag.TouchL)) !== 0; if (now2 && !f.touch[i] && level) { if (level.world.closest(p, 0.16, this.hit)) h.slap(this.hit.surface, this.hit.point, this.hit.normal, Math.min(7, f.speed[i]!)); else h.slap(Surface.Default, p, v2.set(0, 1, 0), 1); } f.touch[i] = now2; }
      const wet = (P.flags & Flag.Water) !== 0; if (wet !== f.wet) { f.wet = wet; h.splash(A.head, wet ? 2 : 1); }
      const m = f.tag.mesh; if (m.visible) { const d = cam.distanceTo(A.head); f.tag.set(f.info, f.talk, muted, !!f.info.party && f.info.party === h.party()); m.position.copy(A.head).y += 0.27 + Math.max(0, d - 4) * 0.012; m.quaternion.copy(camQ); const k = Math.min(2.4, Math.max(0.75, d * 0.24)); m.scale.set(k, k, 1); m.material.opacity = Math.min(1, Math.max(0, (22 - d) / 6)) * Math.min(1, Math.max(0, (d - 0.35) / 0.4)); if (m.material.opacity <= 0.01) m.visible = false; }
    }
  }
  clear(): void { for (const k of [...this.friends.keys()]) this.remove(k); }
}
