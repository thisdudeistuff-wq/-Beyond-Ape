import * as THREE from 'three';
import { Flag, newPose, type Pose } from '../../../shared/net/protocol.ts';
import { ArmLocomotion, type Contact } from '../../../shared/physics/locomotion.ts';
import { CollisionWorld, Hit } from '../../../shared/physics/collision.ts';
import { FlatInput, Input } from '../core/input.ts';
import { settings } from '../core/settings.ts';
import type { LevelView } from '../render/level.ts';
import { Avatar, type Kits } from './avatar.ts';
import { Swing } from '../../../shared/physics/swing.ts';

const V = (x = 0, y = 0, z = 0): THREE.Vector3 => new THREE.Vector3(x, y, z), UP = V(0, 1, 0), v1 = V(), v2 = V(), v3 = V(), q1 = new THREE.Quaternion(), q2 = new THREE.Quaternion();
/** Palm direction in hand space: +X on the left hand, -X on the right. */
export const PALM = [V(1, 0, 0), V(-1, 0, 0)] as const;


/** The person playing: tracked input, arm physics, their own body, and everything attached to their view. */
export class LocalPlayer {
  readonly input = new Input(); readonly flat = new FlatInput(); loco = new ArmLocomotion(new CollisionWorld()); readonly avatar: Avatar; readonly pose: Pose = newPose(); readonly rig = new THREE.Group(); readonly camera: THREE.PerspectiveCamera; readonly veil: THREE.Mesh<THREE.BufferGeometry, THREE.ShaderMaterial>;
  readonly head = V(); readonly headQ = new THREE.Quaternion(); readonly fwd = V(0, 0, -1); readonly hands = [V(), V()] as const; readonly handQ = [new THREE.Quaternion(), new THREE.Quaternion()] as const; readonly handVel = [V(), V()] as const; readonly tips = [V(), V()] as const;
  torch = false; held = false; readonly aim = V(0, 0, -1); private turned = false; private vign = 0; fade = 1; fadeTo = 0; fadeRate = 3; hurt = 0; contacts: Contact[] = []; private readonly probe = new Hit(); ahead = 1; private readonly palmK = [0, 0]; travelled = 0; airTime = 0; private readonly spin = [V(), V()] as const; carrying = [false, false]; private readonly lastLocal = V();
  constructor(kits: Kits, camera: THREE.PerspectiveCamera) {
    this.camera = camera; this.avatar = new Avatar(kits, true); this.rig.add(camera); this.rig.matrixAutoUpdate = true;
    // Comfort vignette, fades and the red pulse share one inside-out sphere around the eyes.
    this.veil = new THREE.Mesh(new THREE.SphereGeometry(0.6, 32, 20), new THREE.ShaderMaterial({ side: THREE.BackSide, transparent: true, depthTest: false, depthWrite: false, uniforms: { v: { value: 0 }, f: { value: 1 }, r: { value: 0 }, d: { value: V(0, 0, -1) } }, vertexShader: 'varying vec3 p; void main(){ p = position; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); }', fragmentShader: 'varying vec3 p; uniform float v, f, r; uniform vec3 d; void main(){ float c = acos(clamp(dot(normalize(p), d), -1.0, 1.0)); float e = mix(1.25, 0.42, v); float a = v > 0.01 ? smoothstep(e, e + 0.30, c) : 0.0; float red = r * smoothstep(0.25, 1.0, c); vec3 col = vec3(0.32, 0.01, 0.0) * red; a = max(max(a, f), red * 0.85); gl_FragColor = vec4(col * (1.0 - f), a); }' })); this.veil.renderOrder = 30; this.veil.frustumCulled = false; this.rig.add(this.veil);
  }
  /** Swap to another level's collision. */
  enter(world: CollisionWorld, water: (p: THREE.Vector3) => number): void { this.loco = new ArmLocomotion(world); this.loco.waterAt = water; }
  /** How fast a hand was really moving when it let go. */
  readonly swing = [new Swing(), new Swing()] as const;
  spawn(pos: readonly number[], yaw: number, up = 0.75): void { this.swing[0].clear(); this.swing[1].clear(); v1.set(pos[0]!, pos[1]! + up, pos[2]!); if (this.input.xr) { const f = v2.set(0, 0, -1).applyQuaternion(this.input.headQuat); this.loco.teleport(v1, yaw - Math.atan2(-f.x, -f.z), this.input.head); } else { this.flat.yaw = yaw; this.flat.pitch = 0; this.loco.teleport(v1, 0, this.input.head); } this.avatar.snap(); }
  recenter(): void { if (this.input.xr) this.spawn([this.head.x, this.head.y - 0.02, this.head.z], this.yaw(), 0.02); }
  /** Start each headset session standing where the flat player was, whatever the tracking origin says. */
  vrChanged(): void { this.lastLocal.set(0, 0, 0); }
  yaw(): number { return Math.atan2(-this.fwd.x, -this.fwd.z); }

  update(dt: number, r: THREE.WebGLRenderer, xr: boolean, busy: readonly boolean[]): Contact[] {
    const I = this.input, L = this.loco;
    if (xr) { const was = I.xr; if (!I.readXR(r)) { I.xr = was; return (this.contacts = []); } if (!was) { I.xr = true; const y = this.flat.yaw; v3.copy(this.head); this.spawn([v3.x, v3.y, v3.z], y, 0.02); } else if (this.lastLocal.distanceTo(I.head) > 0.6) { v3.copy(this.head); this.spawn([v3.x, v3.y, v3.z], this.yaw(), 0); } this.lastLocal.copy(I.head); }
    else { if (I.xr) { I.xr = false; this.flat.yaw = this.yaw(); this.flat.pitch = 0; v3.copy(this.head); I.head.set(0, 0.6, 0); L.teleport(v3, 0, I.head); } const down = L.world.cast(this.head, v1.set(0, -1, 0), 2, 0.05, this.probe) ? this.probe.distance : 2; this.ahead = L.world.cast(this.head, this.fwd, 1.2, 0.05, this.probe) ? this.probe.distance : 1.2; if (busy[1]) this.flat.reach[1] = 0; this.flat.update(dt, I, down, this.ahead, L.grounded || L.hands[0].touching || L.hands[1].touching); }
    // ---- turning, always about the head
    if (xr && settings.turn !== 'off') { const x = I.hands[1].stickX; if (settings.turn === 'smooth') { if (Math.abs(x) > 0.25) L.turn(-Math.sign(x) * ((Math.abs(x) - 0.25) / 0.75) * settings.turnSpeed * (Math.PI / 180) * dt, I.head); } else if (Math.abs(x) > 0.7 && !this.turned) { this.turned = true; L.turn((-Math.sign(x) * settings.turnAngle * Math.PI) / 180, I.head); this.vign = Math.max(this.vign, settings.vignette * 0.6); } else if (Math.abs(x) < 0.4) this.turned = false; }
    L.enabled = !this.held && this.fade < 0.98; for (let i = 0; i < 2; i++) if (this.carrying[i]) (I.hands[i]!).grip = Math.min(I.hands[i]!.grip, 0.5); this.contacts = L.step(dt, I.head, I.hands);
    // ---- world-space poses
    this.rig.position.copy(L.rig); this.rig.rotation.y = L.yaw; q1.setFromAxisAngle(UP, L.yaw); if (!xr) { this.camera.position.copy(I.head); this.camera.quaternion.copy(I.headQuat); } this.rig.updateMatrixWorld(true); L.toWorld(I.head, this.head); this.headQ.multiplyQuaternions(q1, I.headQuat); this.fwd.set(0, 0, -1).applyQuaternion(this.headQ);
    const p = this.pose; let fl = 0; for (let i = 0; i < 2; i++) {
      const h = L.hands[i]!, src = I.hands[i]!, Q = this.handQ[i]!, P = this.hands[i]!; Q.multiplyQuaternions(q1, src.quat); this.palmK[i]! += ((h.touching && !h.latched ? 1 : 0) - this.palmK[i]!) * Math.min(1, dt * 26);
      // Lay the palm onto the surface it is pressing instead of clipping through it.
      if (this.palmK[i]! > 0.02) { const palm = v1.copy(PALM[i]!).applyQuaternion(Q), into = v2.copy(h.normal).negate(), c = palm.dot(into); if (c > 0.05) { q2.setFromUnitVectors(palm, into); Q.slerp(q2.multiply(Q), this.palmK[i]! * 0.85); } }
      P.copy(src.tracked ? h.pos : v1.copy(this.head).add(v2.set(i ? 0.22 : -0.22, -0.42, -0.05).applyAxisAngle(UP, this.yaw()))); if (this.palmK[i]! > 0.02) P.addScaledVector(h.normal, -0.026 * this.palmK[i]!); this.handVel[i]!.copy(h.velocity); this.swing[i]!.add(P, performance.now() / 1000); this.tips[i]!.set(0, 0, -0.092).applyQuaternion(Q).add(P); this.spin[i]!.copy(P);
      if (h.touching) fl |= i ? Flag.TouchR : Flag.TouchL; if (h.latched || this.carrying[i]) fl |= i ? Flag.LatchR : Flag.LatchL; p.curl[i * 2] = src.curlIndex; p.curl[i * 2 + 1] = src.curlRest;
    }
    if (this.torch) fl |= Flag.Torch; if (L.submerged > 0.2) fl |= Flag.Water; p.flags = fl; p.t = performance.now() & 0xffff; this.head.toArray(p.head); this.headQ.toArray(p.hq); this.hands[0].toArray(p.lp); this.hands[1].toArray(p.rp); this.handQ[0].toArray(p.lq); this.handQ[1].toArray(p.rq); L.velocity.toArray(p.vel);
    this.airTime = L.grounded || L.hands[0].touching || L.hands[1].touching ? 0 : this.airTime + dt; this.travelled += L.velocity.length() * dt;
    // ---- lamp aim: follows the gaze with a little weight
    this.aim.lerp(v1.copy(this.fwd).addScaledVector(UP, -0.06), 1 - Math.exp(-dt * 11)).normalize();
    // ---- veil
    const sp = L.velocity.length(), want = xr ? settings.vignette * Math.min(1, Math.max(0, (sp - 2.2) / 6)) : 0; this.vign += (want - this.vign) * Math.min(1, dt * 6); this.fade += Math.sign(this.fadeTo - this.fade) * Math.min(Math.abs(this.fadeTo - this.fade), dt * this.fadeRate); this.hurt = Math.max(0, this.hurt - dt * 0.7); const u = this.veil.material.uniforms; u['v']!.value = this.vign * 0.9; u['f']!.value = this.fade; u['r']!.value = Math.min(1, this.hurt); (u['d']!.value as THREE.Vector3).set(0, 0, -1).applyQuaternion(I.headQuat); this.veil.position.copy(I.head); this.veil.visible = this.vign > 0.01 || this.fade > 0.004 || this.hurt > 0.01;
    return this.contacts;
  }
  /** Body follows after physics; done separately so held players can be posed first. */
  body(dt: number, voice: number, level: LevelView | null): void { this.avatar.setPose(this.pose); this.avatar.torch = this.torch; this.avatar.update(dt, voice, this.pose.curl, this.pose.flags, level, this.head); }
  buzz(hand: 0 | 1, k: number, ms: number): void { this.input.hands[hand].pulse(k * settings.haptics, ms); }
}
