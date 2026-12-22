import * as THREE from 'three';
import type { MonState } from '../../../shared/net/protocol.ts';
import { KIND, MS } from '../../../shared/sim/monsters.ts';
import type { LevelView } from '../render/level.ts';
import { setWorldPosition, setWorldRotation, solveLimb, Rig, type MeshAsset } from '../render/mesh.ts';
import { angleDelta } from './avatar.ts';

const V = (x = 0, y = 0, z = 0): THREE.Vector3 => new THREE.Vector3(x, y, z), at = (a: readonly number[]): THREE.Vector3 => V(a[0], a[1], a[2]);
const a1 = V(), a2 = V(), a3 = V(), a4 = V(), q1 = new THREE.Quaternion(), q2 = new THREE.Quaternion(), q3 = new THREE.Quaternion(), e1 = new THREE.Euler(), UP = V(0, 1, 0), AX = V(1, 0, 0), AZ = V(0, 0, 1);
interface Rest { shoulder: THREE.Vector3; elbow: THREE.Vector3; wrist: THREE.Vector3; pole: THREE.Vector3 }
interface Foot { pos: THREE.Vector3; from: THREE.Vector3; to: THREE.Vector3; t: number; rest: THREE.Vector3; group: number }
export interface MonCtx { level: LevelView; camera: THREE.Vector3; victim(pid: number): THREE.Vector3 | null; step(kind: number, p: THREE.Vector3, heavy: number): void; vent(p: THREE.Vector3, hard: number): void }

/** Shared machinery: interpolated root, planted feet that step when the body leaves them behind, look-at and lighting. */
abstract class MonsterView {
  readonly rig: Rig; readonly pos = V(); yaw = 0; speed = 0; state: number = MS.Roam; pose = 0; target = 0; readonly look = V(); since = 0; protected clock = Math.random() * 20; readonly at: Record<string, THREE.Vector3> = {}; protected readonly feet: Foot[] = []; protected readonly vel = V(); private probe = 0; private readonly last = V(); fresh = true; readonly eyes: THREE.ShaderMaterial | null = null; readonly kind: number; phantom = 0;
  constructor(kind: number, asset: MeshAsset, rim: number, glow?: THREE.ColorRepresentation) { this.kind = kind; this.rig = new Rig(asset, { rim, ...(kind === KIND.bather ? { tint: [0.74, 0.73, 0.71] as [number, number, number] } : {}) }); for (const b of asset.head.bones) this.at[b.n] = at(b.at); const e = this.rig.meshes['eyes']; if (e && glow !== undefined) { this.eyes = asset.material({ emissive: glow, emissiveMap: asset.tex.map }, this.rig.amb); e.material = this.eyes; } }
  protected limb(up: string, lo: string, end: string, pole: THREE.Vector3): Rest { return { shoulder: this.at[up]!, elbow: this.at[lo]!, wrist: this.at[end]!, pole }; }
  protected foot(bone: string, group: number): void { const r = this.at[bone]!; this.feet.push({ pos: V(), from: V(), to: V(), t: 1, rest: r.clone(), group }); }
  set(m: MonState, pos: THREE.Vector3, yaw: number, look: THREE.Vector3): void { if (m.state !== this.state) { this.state = m.state; this.since = 0; } this.pos.copy(pos); this.yaw = yaw; this.speed = m.speed; this.pose = m.pose; this.target = m.target; this.look.copy(look); }
  protected q(out: THREE.Quaternion): THREE.Quaternion { return out.setFromAxisAngle(UP, this.yaw); }
  protected world(local: THREE.Vector3, out: THREE.Vector3): THREE.Vector3 { return out.copy(local).applyQuaternion(this.q(q3)).add(this.pos); }
  protected ground(p: THREE.Vector3, lv: LevelView): number { const y = lv.data.navHeight(p.x, p.z); return Number.isNaN(y) || Math.abs(y - this.pos.y) > 0.7 ? this.pos.y : y; }
  /** Gait: a foot lifts when it trails its home by a stride and no foot of another group is in the air. */
  protected walk(dt: number, c: MonCtx, stride: number, lift: number, time: number, heavy: number): void {
    for (const f of this.feet) {
      const home = this.world(a1.copy(f.rest).setY(0), a2); home.addScaledVector(this.vel, time * 0.9 + 0.04); home.y = this.ground(home, c.level); if (this.fresh) { f.pos.copy(home); f.t = 1; continue; }
      if (f.t < 1) { f.t = Math.min(1, f.t + dt / time); f.to.lerp(home, Math.min(1, dt * 14)); const u = f.t * f.t * (3 - 2 * f.t); f.pos.lerpVectors(f.from, f.to, u); f.pos.y += Math.sin(u * Math.PI) * lift; if (f.t >= 1) c.step(this.kind, f.pos, heavy); continue; }
      const off = Math.hypot(home.x - f.pos.x, home.z - f.pos.z); if (off > stride && !this.feet.some((o) => o.t < 0.72 && o.group !== f.group) || off > stride * 2.6) { f.from.copy(f.pos); f.to.copy(home); f.t = off > 3 ? 1 : 0; if (off > 3) f.pos.copy(home); }
    }
  }
  update(dt: number, c: MonCtx): void {
    this.clock += dt; this.since += dt; if (this.fresh) this.last.copy(this.pos); if (dt > 0) this.vel.lerp(a1.subVectors(this.pos, this.last).divideScalar(dt).setY(0).clampLength(0, 9), Math.min(1, dt * 12)); this.last.copy(this.pos); this.animate(dt, c); this.fresh = false; this.rig.update(); const d = c.camera.distanceTo(this.pos); this.rig.setLod(d < 9 ? 0 : d < 18 ? 1 : 2);
    this.probe -= dt; if (this.probe <= 0) { this.probe = 0.08; c.level.sampleProbes(a1.copy(this.pos).setY(this.pos.y + 1.3), this.rig.amb); }
  }
  protected abstract animate(dt: number, c: MonCtx): void;
  protected place(n: string, p: THREE.Vector3, q: THREE.Quaternion): void { const b = this.rig.bone[n]!; b.position.copy(p); b.quaternion.copy(q); b.updateMatrix(); this.rig.root.updateMatrix(); this.rig.root.matrixWorld.copy(this.rig.root.matrix); b.matrixWorld.multiplyMatrices(b.parent!.matrixWorld, b.matrix); }
  /** Bend a chain of bones so the last one faces a point, sharing the turn out and respecting a limit. */
  protected aim(names: string[], target: THREE.Vector3, base: THREE.Quaternion, limit: number, roll = 0): void {
    const last = this.rig.bone[names.at(-1)!]!; last.updateWorldMatrix(true, false); a1.setFromMatrixPosition(last.matrixWorld); a2.subVectors(target, a1); const inv = q1.copy(base).invert(); a2.applyQuaternion(inv).normalize(); const y = Math.max(-limit, Math.min(limit, Math.atan2(-a2.x, -a2.z))), p = Math.max(-1.1, Math.min(1.1, Math.asin(Math.max(-1, Math.min(1, a2.y))))); names.forEach((n, i) => { const k = (i + 1) / names.length; q2.setFromEuler(e1.set(p * k, y * k, roll * k, 'YXZ')); setWorldRotation(this.rig.bone[n]!, q3.copy(base).multiply(q2)); });
  }
  protected fingers(side: 'L' | 'R', curl: number, spread: number, axis: THREE.Vector3): void { let j = 0; for (const f of ['index', 'middle', 'ring', 'pinky']) { const b1 = this.rig.bone[f + '1' + side], b2 = this.rig.bone[f + '2' + side]; const c = curl + Math.sin(this.clock * 3 + j * 1.3) * 0.05; b1?.quaternion.setFromAxisAngle(axis, c + (j - 1.5) * spread * 0); b2?.quaternion.setFromAxisAngle(axis, c * 1.1); j++; } }
  dispose(): void { this.rig.dispose(); this.eyes?.dispose(); }
}

// ------------------------------------------------------------------------------------------------------------
class LankView extends MonsterView {
  private readonly legs = (['L', 'R'] as const).map((n) => this.limb('thigh' + n, 'shin' + n, 'foot' + n, V(0, 0, -1))); private readonly arms: Rest[] = (['L', 'R'] as const).map((n) => this.limb('up' + n, 'fore' + n, 'hand' + n, V(n === 'L' ? -0.6 : 0.6, 0.5, 0.6).normalize()));
  private readonly hand = [V(), V()]; private lean = 0; private crouch = 0; private twitch = 0; private twitchAt = 4; private jaw = 0; private sway = 0; private readonly axis = [V(0.7, 0, 0), V(0.7, 0, 0)];
  constructor(a: MeshAsset) { super(KIND.lank, a, 0.35, 0xffe9b0); this.foot('footL', 0); this.foot('footR', 1); for (let i = 0; i < 2; i++) { const n = i ? 'R' : 'L', f = V().subVectors(this.at['middle1' + n]!, this.at['hand' + n]!).normalize(); this.axis[i]!.crossVectors(f, V(i ? -1 : 1, -0.4, 0).normalize()).normalize(); } }
  protected override animate(dt: number, c: MonCtx): void {
    const S = this.state, k = (r: number): number => 1 - Math.exp(-dt * r), R = this.rig, chase = S === MS.Chase, stun = S === MS.Stunned, grab = S === MS.Grab, reach = S === MS.Reach; const run = Math.min(1, this.vel.length() / 5);
    this.walk(dt, c, 0.24 + run * 0.42, 0.10 + run * 0.16, 0.44 - run * 0.24, 0.35 + run * 0.65);
    const wantLean = chase ? 0.5 : grab ? 0.62 : S === MS.Stalk ? 0.0 : S === MS.Search ? 0.42 : S === MS.Retreat ? 0.1 : reach ? -0.12 : 0.16; this.lean += ((stun ? 0.75 + Math.sin(this.clock * 9) * 0.1 : wantLean) - this.lean) * k(5); this.crouch += ((chase ? 0.17 : S === MS.Search ? 0.26 : stun ? 0.45 : grab ? 0.30 : reach ? -0.02 : S === MS.Stalk ? 0 : 0.08) - this.crouch) * k(5); this.sway += ((S === MS.Stalk ? Math.sin(this.clock * 0.5) * 0.10 : 0) - this.sway) * k(1.5);
    const Q = this.q(new THREE.Quaternion()), f0 = this.feet[0]!, f1 = this.feet[1]!; const bob = (Math.sin(f0.t * Math.PI) + Math.sin(f1.t * Math.PI)) * 0.035 * (0.4 + run); a3.copy(this.pos).setY((f0.pos.y + f1.pos.y) / 2).add(a1.set(this.sway, 1.36 - this.crouch - 0.04 + bob, 0.02).applyQuaternion(Q)); a3.x += ((f0.pos.x + f1.pos.x) / 2 - this.pos.x) * 0.25; a3.z += ((f0.pos.z + f1.pos.z) / 2 - this.pos.z) * 0.25;
    const roll = ((f0.t < 1 ? 1 : 0) - (f1.t < 1 ? 1 : 0)) * 0.05; this.place('hips', a3, q2.copy(Q).multiply(q1.setFromEuler(e1.set(-this.lean * 0.35, 0, roll)))); const tw = Math.sin(this.clock * (1 + run * 7)) * (0.05 + run * 0.12); R.bone['spine']!.quaternion.setFromEuler(e1.set(-this.lean * 0.35, tw, -roll)); R.bone['chest']!.quaternion.setFromEuler(e1.set(-this.lean * 0.3 + Math.sin(this.clock * 1.1) * 0.02, tw * 0.8, this.sway * 1.2)); R.bone['hips']!.updateMatrixWorld(true);
    // A dead-still stalker with one wrong movement every few seconds.
    this.twitchAt -= dt; if (this.twitchAt < 0) { this.twitch = (Math.random() < 0.5 ? -1 : 1) * (0.5 + Math.random() * 0.5); this.twitchAt = 1.6 + Math.random() * (chase ? 1 : 5); } this.twitch *= Math.exp(-dt * 7); const base = new THREE.Quaternion().setFromRotationMatrix(R.bone['chest']!.matrixWorld).slerp(Q, 0.65); if (stun) this.aim(['neck1', 'neck2', 'head'], a4.copy(this.pos).add(a1.set(Math.sin(this.clock * 13) * 2, 0.4, -1).applyQuaternion(Q)), base, 1.3, Math.sin(this.clock * 17) * 0.5); else this.aim(['neck1', 'neck2', 'head'], this.look, base, 1.45, (S === MS.Stalk ? 0.42 : 0.08) * Math.sin(this.clock * 0.37) + this.twitch * 0.8);
    this.jaw += ((chase || grab ? 0.75 + Math.sin(this.clock * 21) * 0.08 : reach ? 0.5 : stun ? 0.6 : S === MS.Stalk ? 0.0 : 0.08) - this.jaw) * k(grab ? 16 : 5); R.bone['jaw']!.quaternion.setFromAxisAngle(AX, -this.jaw);
    for (let i = 0; i < 2; i++) {
      const n = i ? 'R' : 'L', s = i ? 1 : -1, F = this.feet[i]!; solveLimb(R.bone['thigh' + n]!, R.bone['shin' + n]!, R.bone['foot' + n]!, a4.copy(F.pos).add(a1.set(0, 0.075 + (F.t < 1 ? 0.03 : 0), 0)), a2.set(s * 0.18, 0.1, -1).applyQuaternion(Q), this.legs[i]!); setWorldRotation(R.bone['foot' + n]!, q2.copy(Q).multiply(q1.setFromAxisAngle(AX, F.t < 1 ? -Math.sin(F.t * Math.PI) * 0.5 : 0)));
      const v = grab ? c.victim(this.target) : null, T = a4; const swing = Math.sin((this.feet[1 - i]!.t < 1 ? this.feet[1 - i]!.t : 0) * Math.PI) * (0.3 + run * 0.3);
      if (v) T.copy(v).add(a1.set(s * 0.17, -0.10 + Math.sin(this.clock * 30 + i) * 0.008, 0.04).applyQuaternion(Q));
      else if (reach) T.copy(this.look).add(a1.set(s * 0.24, Math.sin(this.clock * 6 + i * 2) * 0.22 - (this.pose ? 0 : 0.25), 0).applyQuaternion(Q));
      else if (chase) { const d = this.look.distanceTo(this.pos); T.copy(this.pos).add(a1.set(s * (0.36 - 0.1 * Math.sin(this.clock * 8)), 1.42 + Math.sin(this.clock * 8.5 + i * Math.PI) * 0.26, d < 4 ? -1.15 : -0.62 - swing * 0.4).applyQuaternion(Q)); }
      else if (stun) T.copy(this.pos).add(a1.set(s * 0.32, 1.9 + Math.sin(this.clock * 19 + i) * 0.12, -0.28).applyQuaternion(Q));
      else if (S === MS.Search) T.copy(this.pos).add(a1.set(s * 0.52, 0.32 + Math.max(0, Math.sin(this.clock * 2.6 + i * Math.PI)) * 0.35, -0.5 + Math.sin(this.clock * 2.6 + i * Math.PI) * 0.25).applyQuaternion(Q));
      else if (S === MS.Stalk) T.copy(this.pos).add(a1.set(s * (0.30), 0.74 + (i ? 0.62 : 0) * Math.max(0, Math.sin(this.clock * 0.6)), i ? -0.36 : -0.02).applyQuaternion(Q));
      else T.copy(this.pos).add(a1.set(s * 0.34, 0.70, 0.05 - swing + Math.sin(this.clock * 0.9 + i) * 0.03).applyQuaternion(Q));
      const H = this.hand[i]!; if (this.fresh) H.copy(T); else { H.addScaledVector(this.vel, dt); H.lerp(T, k(grab ? 22 : chase || reach ? 12 : 6)); } solveLimb(R.bone['up' + n]!, R.bone['fore' + n]!, R.bone['hand' + n]!, H, a2.set(s * 0.8, chase || reach ? 0.7 : 0.05, 0.75).applyQuaternion(Q), this.arms[i]!); this.fingers(n, grab ? 0.75 : chase || reach ? 0.22 + Math.sin(this.clock * 9 + i) * 0.18 : 0.42, 0.1, this.axis[i]!);
    }
    if (this.eyes) { const g = chase || grab ? 5 : S === MS.Stalk ? 2.6 : 1.2; (this.eyes.uniforms['emissive']!.value as THREE.Color).setRGB(g, g * 0.86, g * 0.55); }
  }
}

// ------------------------------------------------------------------------------------------------------------
class HarkView extends MonsterView {
  private readonly limbs: { up: string; lo: string; end: string; rest: Rest; front: boolean; s: number }[] = []; private petals = 0.2; private lean = 0; private crouch = 0; private readonly petalAxis: THREE.Vector3[] = []; private readonly vents: THREE.Vector3[]; private ventAt = 1; private shake = 0;
  constructor(a: MeshAsset) {
    super(KIND.hark, a, 0.3); for (const [n, s] of [['L', -1], ['R', 1]] as const) { this.limbs.push({ up: 'up' + n, lo: 'fore' + n, end: 'hand' + n, rest: this.limb('up' + n, 'fore' + n, 'hand' + n, V(s * 0.5, 0, 1).normalize()), front: true, s }, { up: 'thigh' + n, lo: 'shin' + n, end: 'foot' + n, rest: this.limb('thigh' + n, 'shin' + n, 'foot' + n, V(0, 0, -1)), front: false, s }); this.foot('hand' + n, n === 'L' ? 0 : 1); this.foot('foot' + n, n === 'L' ? 1 : 0); }
    for (let i = 0; i < 6; i++) { const p = this.at['petal' + i]!, r = V(p.x, p.y - 1.04, 0).normalize(); this.petalAxis.push(V().crossVectors(r, V(0, 0, -1)).normalize()); } this.vents = (a.head['vents'] as number[][]).map(at);
  }
  protected override animate(dt: number, c: MonCtx): void {
    const S = this.state, k = (r: number): number => 1 - Math.exp(-dt * r), R = this.rig, Q = this.q(new THREE.Quaternion()), chase = S === MS.Chase, grab = S === MS.Grab, stun = S === MS.Stunned, listen = S === MS.Listen, run = Math.min(1, this.vel.length() / 6), wind = chase && this.speed < 0.3;
    this.walk(dt, c, 0.20 + run * 0.42, 0.09 + run * 0.17, 0.34 - run * 0.19, 0.4 + run * 0.6); this.crouch += ((wind ? 0.30 : stun ? 0.42 : listen ? -0.04 : S === MS.Search ? 0.16 : 0.05 + run * 0.08) - this.crouch) * k(wind ? 14 : 5); this.lean += ((wind ? 0.24 : grab ? -0.35 : listen ? -0.12 : 0) - this.lean) * k(8); this.shake = stun || wind ? 1 : 0;
    const gallop = Math.sin(this.clock * 11) * run * 0.07; a3.copy(this.pos).add(a1.set(0, 0.86 - this.crouch + gallop, 0.62).applyQuaternion(Q)); this.place('hips', a3, q2.copy(Q).multiply(q1.setFromEuler(e1.set(this.lean + gallop * 1.6, 0, Math.sin(this.clock * 1.3) * 0.02 + this.shake * Math.sin(this.clock * 41) * 0.03)))); const w = Math.sin(this.clock * (1.1 + run * 6)) * (0.05 + run * 0.10); R.bone['spine']!.quaternion.setFromEuler(e1.set(-gallop * 1.5 + Math.sin(this.clock * 1.5) * 0.02, w, 0)); R.bone['chest']!.quaternion.setFromEuler(e1.set(-gallop, w, 0)); R.bone['hips']!.updateMatrixWorld(true);
    const base = new THREE.Quaternion().setFromRotationMatrix(R.bone['chest']!.matrixWorld).slerp(Q, 0.5); if (stun) this.aim(['neck1', 'neck2', 'head'], a4.copy(this.pos).add(a1.set(Math.sin(this.clock * 11) * 2, Math.cos(this.clock * 9), -2).applyQuaternion(Q)), base, 1.4, Math.sin(this.clock * 15) * 0.4); else this.aim(['neck1', 'neck2', 'head'], a4.copy(this.look), base, 1.5, listen ? Math.sin(this.clock * 1.9) * 0.55 : Math.sin(this.clock * 0.7) * 0.12);
    // The ear: furled while it walks, opening like a flower to listen, blown wide when it strikes.
    const open = grab ? 1.15 : wind ? 1.2 : chase ? 0.85 : listen ? 0.72 + Math.sin(this.clock * 2.2) * 0.12 : S === MS.Investigate ? 0.55 : S === MS.Search ? 0.45 + Math.sin(this.clock * 7) * 0.12 : stun ? 0.25 : 0.18; this.petals += (open - this.petals) * k(wind || grab ? 18 : 4); for (let i = 0; i < 6; i++) R.bone['petal' + i]!.quaternion.setFromAxisAngle(this.petalAxis[i]!, (0.85 - this.petals) * 0.95 + Math.sin(this.clock * (wind ? 46 : 3.1) + i * 1.7) * (wind || grab ? 0.07 : 0.035));
    this.limbs.forEach((l, i) => { const f = this.feet[i]!, up = R.bone[l.up]!; const T = a4.copy(f.pos); const v = grab && l.front ? c.victim(this.target) : null; if (v) T.copy(v).add(a1.set(l.s * 0.2, -0.12, 0).applyQuaternion(Q)); else T.y += l.front ? 0.115 : 0.15; solveLimb(up, R.bone[l.lo]!, R.bone[l.end]!, T, (l.front ? a2.set(l.s * 0.7, 0.2, 1) : a2.set(l.s * 0.5, 0.15, -1)).applyQuaternion(Q), l.rest); setWorldRotation(R.bone[l.end]!, q2.copy(Q).multiply(q1.setFromAxisAngle(AX, f.t < 1 && !v ? Math.sin(f.t * Math.PI) * (l.front ? -0.7 : 0.5) : v ? -0.9 : 0))); });
    this.ventAt -= dt; if (this.ventAt < 0) { this.ventAt = chase ? 0.05 : listen ? 1.4 : 0.35 + Math.random() * 0.6; const i = (Math.random() * this.vents.length) | 0, b = i < 2 ? 'chest' : 'spine', p = a1.copy(this.vents[i]!).sub(this.at[b]!); R.bone[b]!.updateWorldMatrix(true, false); c.vent(p.applyMatrix4(R.bone[b]!.matrixWorld), chase ? 1 : 0.35); }
  }
}

// ------------------------------------------------------------------------------------------------------------
/** Five attitudes; she is only ever seen holding one of them. */
const BATHER: { arms: [[number, number, number], [number, number, number]]; bow: number; tilt: number; curl: number; split: number }[] = [
  { arms: [[-0.10, 1.12, -0.17], [0.07, 1.10, -0.19]], bow: 0.10, tilt: 0.10, curl: 0.35, split: 0 }, { arms: [[-0.42, 1.10, -0.10], [0.12, 1.58, -0.26]], bow: 0.02, tilt: 0.34, curl: 0.15, split: 0 },
  { arms: [[-0.22, 1.40, -0.44], [0.24, 1.32, -0.48]], bow: 0.16, tilt: -0.22, curl: 0.1, split: 0.12 }, { arms: [[-0.26, 1.66, -0.46], [0.22, 1.50, -0.52]], bow: 0.38, tilt: 0.18, curl: 0.45, split: 0.55 }, { arms: [[-0.17, 1.0, -0.5], [0.17, 1.0, -0.5]], bow: 0.6, tilt: 0, curl: 0.8, split: 1 },
];
class BatherView extends MonsterView {
  private readonly arms: Rest[] = (['L', 'R'] as const).map((n) => this.limb('up' + n, 'fore' + n, 'hand' + n, V(n === 'L' ? -0.6 : 0.6, 0.4, 0.7).normalize())); private readonly cur = { bow: 0.1, tilt: 0.1, curl: 0.3, split: 0, lunge: 0, a: [V(-0.1, 1.12, -0.17), V(0.07, 1.1, -0.19)] as [THREE.Vector3, THREE.Vector3] }; private readonly axis = [V(), V()]; private readonly held = V(); private jitter = 0; private readonly step = V();
  constructor(a: MeshAsset) { super(KIND.bather, a, 0.4, 0xbfe8ff); for (let i = 0; i < 2; i++) { const n = i ? 'R' : 'L', f = V().subVectors(this.at['middle1' + n]!, this.at['hand' + n]!).normalize(); this.axis[i]!.crossVectors(f, V(i ? -1 : 1, -0.4, 0).normalize()).normalize(); } }
  protected override animate(dt: number, c: MonCtx): void {
    const S = this.state, grab = S === MS.Grab, still = S === MS.Frozen && !this.fresh, P = BATHER[grab ? 4 : Math.min(4, this.pose)]!, K = this.cur, R = this.rig, Q = this.q(new THREE.Quaternion()); if (still) return; // porcelain
    const k = this.fresh ? 1 : 1 - Math.exp(-dt * (grab ? 14 : 20)); K.bow += (P.bow - K.bow) * k; K.tilt += (P.tilt - K.tilt) * k; K.curl += (P.curl - K.curl) * k; K.split += (P.split - K.split) * (this.fresh ? 1 : 1 - Math.exp(-dt * 9)); this.held.copy(this.look); this.jitter = S === MS.Stunned ? 1 : 0;
    // Taking someone, she glides the last step, sinks into her gown and bows over them, so her arms reach without stretching.
    const prey = grab ? c.victim(this.target) : null; K.lunge += ((prey ? 1 : 0) - K.lunge) * (1 - Math.exp(-dt * 11)); if (prey) { a1.subVectors(prey, this.pos).setY(0); const d = a1.length(); this.step.copy(a1.multiplyScalar(d > 1e-3 ? Math.min(0.6, Math.max(0, d - 0.62)) / d : 0)); }
    a3.copy(this.pos).addScaledVector(this.step, K.lunge).add(a1.set(Math.sin(this.clock * 37) * 0.012 * this.jitter, 1.05 - 0.42 * K.lunge, 0).applyQuaternion(Q)); this.place('hips', a3, q2.copy(Q).multiply(q1.setFromEuler(e1.set(-K.bow * 0.25 + this.jitter * 0.3, 0, 0)))); R.bone['spine']!.quaternion.setFromEuler(e1.set(-K.bow * 0.4, 0, 0)); R.bone['chest']!.quaternion.setFromEuler(e1.set(-K.bow * 0.35, 0, 0)); R.bone['hips']!.updateMatrixWorld(true);
    const base = new THREE.Quaternion().setFromRotationMatrix(R.bone['chest']!.matrixWorld).slerp(Q, 0.6); this.aim(['neck', 'head'], this.held, base, 1.3, K.tilt); R.bone['faceL']!.quaternion.setFromAxisAngle(UP, K.split * 1.25).multiply(q1.setFromAxisAngle(AZ, K.split * 0.14)); R.bone['faceR']!.quaternion.setFromAxisAngle(UP, -K.split * 1.25).multiply(q1.setFromAxisAngle(AZ, -K.split * 0.14));
    for (let i = 0; i < 2; i++) { const n = i ? 'R' : 'L', s = i ? 1 : -1; K.a[i]!.lerp(a1.fromArray(P.arms[i]!), k); const T = prey ? a4.copy(prey).add(a1.set(s * 0.13, -0.05, 0.2).applyQuaternion(Q)) : a4.copy(K.a[i]!).applyQuaternion(Q).add(this.pos); solveLimb(R.bone['up' + n]!, R.bone['fore' + n]!, R.bone['hand' + n]!, T, a2.set(s * 0.9, -0.25, 0.45).applyQuaternion(Q), this.arms[i]!); this.fingersStill(n, K.curl, this.axis[i]!); }
    if (this.eyes) { const g = 0.25 + K.split * 7; (this.eyes.uniforms['emissive']!.value as THREE.Color).setRGB(g * 0.7, g * 0.92, g); }
  }
  private fingersStill(n: string, c: number, axis: THREE.Vector3): void { let j = 0; for (const f of ['index', 'middle', 'ring', 'pinky']) { this.rig.bone[f + '1' + n]!.quaternion.setFromAxisAngle(axis, c * (0.6 + j * 0.25)); this.rig.bone[f + '2' + n]!.quaternion.setFromAxisAngle(axis, c * (0.7 + j * 0.2)); j++; } }
}
export type AnyMonster = LankView | HarkView | BatherView;
export function makeMonster(kind: number, assets: Record<number, MeshAsset>): AnyMonster { const a = assets[kind]!; return kind === KIND.lank ? new LankView(a) : kind === KIND.hark ? new HarkView(a) : new BatherView(a); }
export { angleDelta, setWorldPosition };
