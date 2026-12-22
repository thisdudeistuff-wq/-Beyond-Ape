import * as THREE from 'three';
import type { Look, Pose } from '../../../shared/net/protocol.ts';
import { Flag, newPose } from '../../../shared/net/protocol.ts';
import { cosmetic, FURS } from '../../../shared/sim/catalog.ts';
import type { LevelView } from '../render/level.ts';
import { frameRotation, MeshAsset, Rig, setWorldPosition, setWorldRotation, solveLimb } from '../render/mesh.ts';
import { uber } from '../render/uber.ts';

const V = (x = 0, y = 0, z = 0): THREE.Vector3 => new THREE.Vector3(x, y, z), at = (a: readonly number[]): THREE.Vector3 => V(a[0], a[1], a[2]);
const t1 = V(), t2 = V(), t3 = V(), t4 = V(), q1 = new THREE.Quaternion(), q2 = new THREE.Quaternion(), e1 = new THREE.Euler(), UP = V(0, 1, 0), AX = V(1, 0, 0);
export const angleDelta = (a: number, b: number): number => Math.atan2(Math.sin(b - a), Math.cos(b - a));
export interface Kits { ape: MeshAsset; wear: MeshAsset; gear: MeshAsset }

/** A dressed, animated ape driven by a head and two hands. Everything else is inferred. */
export class Avatar {
  readonly rig: Rig; readonly pose: Pose = newPose(); readonly head = V(); readonly headQ = new THREE.Quaternion(); readonly hands = [V(), V()] as const; readonly handQ = [new THREE.Quaternion(), new THREE.Quaternion()] as const; readonly vel = V();
  readonly gear: THREE.Mesh[] = []; readonly own: boolean; look: Look = { fur: 0, hat: '', face: '', neck: '', back: '' }; lamp: THREE.Mesh; lens: THREE.Mesh; readonly watch: THREE.Mesh; private readonly lensMat: THREE.ShaderMaterial; private readonly wearMat: THREE.ShaderMaterial; private readonly gearMat: THREE.ShaderMaterial; private readonly kits: Kits;
  private bodyYaw = 0; private lean = V(); private leanV = V(); private legs = 0; private legsV = 0; private readonly lastVel = V(); private blinkAt = 1 + Math.random() * 3; private blink = 0; private clock = Math.random() * 10; private jaw = 0; private readonly gaze = V(); private gazeAt = 0; private probe = 0; private first = true; readonly gazeTarget = V(); hasGaze = false;
  private readonly at: Record<string, THREE.Vector3> = {}; private readonly bind: { f: THREE.Vector3; t: THREE.Vector3; p: THREE.Vector3; curl: THREE.Vector3; thumb: THREE.Vector3 }[]; private readonly rest: { shoulder: THREE.Vector3; elbow: THREE.Vector3; wrist: THREE.Vector3; pole: THREE.Vector3 }[]; readonly chestPos = V(); readonly chestQ = new THREE.Quaternion(); onChange: () => void = () => {};

  constructor(kits: Kits, own = false) {
    this.kits = kits; this.own = own; this.rig = new Rig(kits.ape, { rim: 0.45, tintMask: true }); for (const b of kits.ape.head.bones) this.at[b.n] = at(b.at);
    const H = kits.ape.head['hands'] as Record<'L' | 'R', number[][]>;
    this.bind = (['L', 'R'] as const).map((n) => { const [f, t, p] = H[n].map(at) as [THREE.Vector3, THREE.Vector3, THREE.Vector3]; return { f, t, p, curl: V().crossVectors(f, p).normalize(), thumb: V().crossVectors(t, p).addScaledVector(f, n === 'L' ? 0.2 : 0.2).normalize() }; });
    this.rest = ['L', 'R'].map((n, i) => ({ shoulder: this.at['up' + n]!, elbow: this.at['fore' + n]!, wrist: this.at['hand' + n]!, pole: this.bind[i]!.p.clone().negate().addScaledVector(V(0, 0, 1), 0.6).normalize() }));
    this.wearMat = uber({ mode: 'probe', ...kits.wear.tex, rim: 0.25 }, this.rig.amb); this.gearMat = uber({ mode: 'probe', ...kits.gear.tex }, this.rig.amb); this.lensMat = uber({ mode: 'probe', ...kits.gear.tex, emissive: 0x000000 }, this.rig.amb);
    // A lamp clipped to the chest strap: hands stay free for climbing.
    const c = this.rig.bone['chest']!, p = V(0.07, -0.205, -0.092).sub(this.at['chest']!); this.lamp = new THREE.Mesh(kits.gear.lods[0]!['lamp']!, this.gearMat); this.lens = new THREE.Mesh(kits.gear.lods[0]!['lamp_lens']!, this.lensMat); for (const m of [this.lamp, this.lens]) { m.position.copy(p); m.rotation.set(-0.08, -0.12, 0); m.scale.setScalar(0.82); m.frustumCulled = false; c.add(m); }
    if (own) this.rig.meshes['head']!.visible = false; this.watch = new THREE.Mesh(kits.gear.lods[0]!['watch']!, this.gearMat); this.watch.visible = false; this.watch.frustumCulled = false; this.watch.matrixAutoUpdate = false; this.rig.root.add(this.watch);
  }
  /** Strap the mission watch to the left forearm, face on the back of the wrist, and lay its screen into the case. */
  placeWatch(screen: THREE.Object3D): void {
    const f = this.rig.bone['foreL']!, w = this.rig.bone['handL']!, e = V().setFromMatrixPosition(f.matrixWorld), c = V().setFromMatrixPosition(w.matrixWorld), x = V().subVectors(c, e).normalize(), z = V(-1, 0, 0).applyQuaternion(this.handQ[0]); z.addScaledVector(x, -z.dot(x)).normalize(); const y = V().crossVectors(z, x);
    c.addScaledVector(x, -0.072).addScaledVector(z, 0.0605); const m = this.watch.matrixWorld.makeBasis(x, y, z).setPosition(c); screen.quaternion.setFromRotationMatrix(m); screen.position.copy(c).addScaledVector(z, -0.0012); this.watch.matrix.copy(this.rig.root.matrixWorld).invert().multiply(m);
  }
  /** Fur colour and cosmetics. */
  dress(l: Look): void {
    this.look = { ...l }; const f = FURS[l.fur]?.color ?? FURS[0]!.color; (this.rig.material.uniforms['tint']!.value as THREE.Color).setRGB(f[0] * 1.35, f[1] * 1.35, f[2] * 1.35); for (const m of this.gear) m.removeFromParent(); this.gear.length = 0;
    for (const id of [l.hat, l.face, l.neck, l.back]) { const c = cosmetic(id); if (!c) continue; const g = this.kits.wear.lods[0]![id]; if (!g) continue; const bone = c.slot === 'hat' || c.slot === 'face' ? 'head' : 'chest', m = new THREE.Mesh(g, this.wearMat); m.position.copy(this.at[bone]!).negate(); m.name = id; m.userData['slot'] = c.slot; m.frustumCulled = false; if (this.own && bone === 'head') m.visible = false; this.rig.bone[bone]!.add(m); this.gear.push(m); } this.onChange();
  }
  get wearMaterial(): THREE.ShaderMaterial { return this.wearMat; }
  set torch(on: boolean) { (this.lensMat.uniforms['emissive']!.value as THREE.Color).setRGB(on ? 6 : 0, on ? 5.4 : 0, on ? 4.2 : 0); }
  set visible(v: boolean) { this.rig.visible = v; if (v && this.own) this.rig.meshes['head']!.visible = false; }
  setPose(p: Pose): void { this.head.fromArray(p.head); this.headQ.fromArray(p.hq); this.hands[0].fromArray(p.lp); this.hands[1].fromArray(p.rp); this.handQ[0].fromArray(p.lq); this.handQ[1].fromArray(p.rq); this.vel.fromArray(p.vel); }
  snap(): void { this.first = true; }

  update(dt: number, voice: number, curl: readonly number[], flags: number, level: LevelView | null, camera: THREE.Vector3, freeze = false): void {
    const R = this.rig, B = R.bone, A = this.at; this.clock += dt; const k = (r: number): number => 1 - Math.exp(-dt * r);
    // ---- torso follows the head, turning towards wherever the hands are working
    const fwd = t1.set(0, 0, -1).applyQuaternion(this.headQ), up = t2.set(0, 1, 0).applyQuaternion(this.headQ); let yaw = Math.abs(fwd.y) < 0.85 ? Math.atan2(-fwd.x, -fwd.z) : Math.atan2(-up.x * -Math.sign(fwd.y), -up.z * -Math.sign(fwd.y));
    t3.addVectors(this.hands[0], this.hands[1]).multiplyScalar(0.5).sub(this.head).setY(0); t4.subVectors(this.hands[1], this.hands[0]).setY(0); if (t4.lengthSq() > 0.02) { const h = Math.atan2(-t4.z, t4.x) , d = angleDelta(yaw, h); if (Math.abs(d) < 1.6) yaw += Math.max(-0.75, Math.min(0.75, d)) * 0.45; }
    if (this.first) { this.bodyYaw = yaw; this.lean.set(0, 0, 0); this.leanV.set(0, 0, 0); this.lastVel.copy(this.vel); this.first = false; } this.bodyYaw += angleDelta(this.bodyYaw, yaw) * k(9); const over = angleDelta(this.bodyYaw, yaw); if (Math.abs(over) > 1.1) this.bodyYaw += over - Math.sign(over) * 1.1;
    // Swinging mass: the body lags behind sudden changes of speed.
    if (dt > 0) { t1.subVectors(this.vel, this.lastVel).divideScalar(dt).clampLength(0, 40); this.lastVel.copy(this.vel); t1.multiplyScalar(-0.010).addScaledVector(this.vel, -0.045).setY(0).clampLength(0, 0.55); this.leanV.addScaledVector(t2.subVectors(t1, this.lean), 90 * dt).multiplyScalar(Math.exp(-9 * dt)); this.lean.addScaledVector(this.leanV, dt); this.lean.clampLength(0, 0.7); }
    // Seen through your own eyes the body may trail behind but never swing up in front of the view.
    if (this.own) { t2.set(-Math.sin(this.bodyYaw), 0, -Math.cos(this.bodyYaw)); const ahead = this.lean.dot(t2); if (ahead > 0.06) this.lean.addScaledVector(t2, 0.06 - ahead); }
    q1.setFromAxisAngle(UP, this.bodyYaw); t1.set(this.lean.z, 0, -this.lean.x); const la = t1.length(); q2.setFromAxisAngle(la > 1e-5 ? t1.divideScalar(la) : AX, -la * 1.0); const pitchDown = Math.asin(Math.max(-1, Math.min(1, t2.set(0, 0, -1).applyQuaternion(this.headQ).y)));
    this.chestQ.copy(q2).multiply(q1).multiply(q2.setFromAxisAngle(AX, -0.16 + Math.min(0, pitchDown) * 0.22 + Math.sin(this.clock * 1.7) * 0.012));
    // ---- hang the chest from the base of the skull
    t1.subVectors(A['neck']!, t2.set(0, 0, 0)).applyQuaternion(q1.copy(this.headQ).slerp(this.chestQ, 0.55)).add(this.head); const chest = B['chest']!; this.chestPos.copy(t1).add(t2.subVectors(A['chest']!, A['neck']!).applyQuaternion(this.chestQ)); chest.position.copy(this.chestPos); chest.quaternion.copy(this.chestQ); chest.updateMatrix(); R.root.updateMatrix(); R.root.matrixWorld.copy(R.root.matrix); chest.matrixWorld.copy(chest.matrix);
    const breath = 1 + Math.sin(this.clock * 1.7) * 0.012; chest.scale.set(breath, 1, breath);
    const neck = B['neck']!, head = B['head']!; neck.updateMatrix(); neck.matrixWorld.multiplyMatrices(chest.matrixWorld, neck.matrix); setWorldRotation(neck, q1.copy(this.chestQ).slerp(this.headQ, 0.5)); setWorldRotation(head, this.headQ); setWorldPosition(head, t1.copy(A['head']!).applyQuaternion(this.headQ).add(this.head));
    // ---- legs trail and tuck
    const run = Math.hypot(this.vel.x, this.vel.z), want = Math.max(-0.9, Math.min(1.1, -t2.copy(this.vel).applyQuaternion(q1.copy(this.chestQ).invert()).z * 0.16 + Math.max(0, -this.vel.y) * 0.08)); this.legsV += (want - this.legs) * 60 * dt; this.legsV *= Math.exp(-7 * dt); this.legs += this.legsV * dt; const belly = B['belly']!; belly.quaternion.setFromAxisAngle(AX, this.legs * 0.22); for (const [n, s] of [['L', 1], ['R', -1]] as const) { const w = Math.sin(this.clock * (4 + run * 1.8) + (s > 0 ? 0 : 2.4)) * Math.min(0.28, run * 0.06); B['thigh' + n]!.quaternion.setFromEuler(e1.set(-this.legs * 0.8 + w, 0, s * -0.06)); B['shin' + n]!.quaternion.setFromEuler(e1.set(Math.max(0, this.legs) * 0.9 + Math.abs(w), 0, 0)); }
    // ---- arms
    for (let i = 0; i < 2; i++) {
      const n = i ? 'R' : 'L', s = i ? 1 : -1, b = this.bind[i]!, H = this.hands[i]!, Q = this.handQ[i]!; const f = t1.set(0, 0, -1).applyQuaternion(Q), th = t2.set(0, 1, 0).applyQuaternion(Q); const wrist = t3.copy(H).addScaledVector(f, -0.050);
      t4.set(s * 0.75, -0.25, 0.65).applyQuaternion(this.chestQ).addScaledVector(th, -0.25).addScaledVector(f, -0.15); const w = wrist.clone(), pole = t4.clone(); solveLimb(B['up' + n]!, B['fore' + n]!, B['hand' + n]!, w, pole, this.rest[i]!); setWorldRotation(B['hand' + n]!, frameRotation(b.f, b.t, t1.set(0, 0, -1).applyQuaternion(Q), t2.set(0, 1, 0).applyQuaternion(Q), q2.clone()));
      const touch = (flags & (i ? Flag.TouchR : Flag.TouchL)) !== 0, latch = (flags & (i ? Flag.LatchR : Flag.LatchL)) !== 0; const ci = latch ? 0.75 : touch ? Math.min(0.06, curl[i * 2]!) : curl[i * 2]!, cr = latch ? 0.85 : touch ? Math.min(0.06, curl[i * 2 + 1]!) : curl[i * 2 + 1]!; let j = 0;
      for (const g of ['index', 'middle', 'ring', 'pinky']) { const c = (g === 'index' ? ci : cr) + (touch ? 0 : 0.10 + j * 0.03), spread = (1.5 - j) * (touch ? 0.12 : 0.04) * (1 - c); B[g + '1' + n]!.quaternion.setFromAxisAngle(b.curl, c * 1.25).multiply(q1.setFromAxisAngle(b.p, spread * (i ? -1 : 1) * -1)); B[g + '2' + n]!.quaternion.setFromAxisAngle(b.curl, c * 1.45); j++; } B['thumb1' + n]!.quaternion.setFromAxisAngle(b.thumb, cr * 0.6); B['thumb2' + n]!.quaternion.setFromAxisAngle(b.thumb, cr * 0.7);
    }
    // ---- face
    this.jaw += (Math.min(1, voice * 2.4) - this.jaw) * k(24); B['jaw']!.quaternion.setFromAxisAngle(AX, -this.jaw * 0.34); this.blinkAt -= dt; if (this.blinkAt < 0) { this.blink = 1; this.blinkAt = 1.6 + Math.random() * 4.5; } this.blink = Math.max(0, this.blink - dt * 6.5); const lid = Math.sin(Math.min(1, this.blink) * Math.PI) * 1.35 + 0.04; B['lidL']!.quaternion.setFromAxisAngle(AX, -lid); B['lidR']!.quaternion.setFromAxisAngle(AX, -lid);
    this.gazeAt -= dt; if (this.gazeAt < 0) { this.gazeAt = 0.4 + Math.random() * 1.8; if (this.hasGaze) { t1.copy(this.gazeTarget).sub(this.head).applyQuaternion(q1.copy(this.headQ).invert()).normalize(); this.gaze.set(t1.z < -0.4 ? Math.asin(Math.max(-0.4, Math.min(0.4, t1.y))) : 0, t1.z < -0.4 ? Math.max(-0.5, Math.min(0.5, Math.atan2(-t1.x, -t1.z))) : 0, 0); } else this.gaze.set((Math.random() - 0.5) * 0.25, (Math.random() - 0.5) * 0.6, 0); }
    for (const n of ['eyeL', 'eyeR']) { const E = B[n]!; E.quaternion.slerp(q1.setFromEuler(e1.set(this.gaze.x, this.gaze.y, 0)), k(26)); }
    R.update(); const d = camera.distanceTo(this.head); if (!this.own) R.setLod(d < 4.5 ? 0 : d < 11 ? 1 : 2); if (level && !freeze) { this.probe -= dt; if (this.probe <= 0) { this.probe = this.own ? 0.05 : d < 8 ? 0.08 : 0.25; level.sampleProbes(t1.copy(this.chestPos).setY(this.head.y - 0.1), R.amb); } }
  }
  /** World point the chest lamp shines from. */
  lampPos(out: THREE.Vector3): THREE.Vector3 { return out.setFromMatrixPosition(this.lamp.matrixWorld); }
  dispose(): void { for (const m of this.gear) m.removeFromParent(); this.lamp.removeFromParent(); this.lens.removeFromParent(); this.rig.dispose(); this.wearMat.dispose(); this.gearMat.dispose(); this.lensMat.dispose(); }
}
