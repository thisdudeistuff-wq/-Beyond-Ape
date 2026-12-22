import { Euler, Matrix4, Quaternion, Vector3, type WebGLRenderer } from 'three';
import type { HandInput } from '../../../shared/physics/locomotion.ts';
import { padStyle, readPad, type PadState, type PadStyle } from './device.ts';

/** One hand as the game sees it, wherever it came from. Positions are in tracking space. */
export class Hand implements HandInput, PadState {
  readonly pos = new Vector3(); readonly quat = new Quaternion(); tracked = false; grip = 0; trigger = 0; squeeze = 0; zone: PadState['zone'] = ''; style: PadStyle | 'bare' = 'face';
  /** Pointing ray, also in tracking space. */
  readonly rayPos = new Vector3(); readonly rayDir = new Vector3(0, 0, -1);
  /** Menu or talk, and lamp: the lower and upper face buttons, or whatever stands in for them. `hit*` are true for the frame the button went down. */
  a = false; b = false; hitA = false; hitB = false; hitTrigger = false; upTrigger = false; hitGrip = false; upGrip = false;
  stickX = 0; stickY = 0; curlIndex = 0; curlRest = 0; bare = false; thumb = 0;
  private wasA = false; private wasB = false; private wasT = false; private wasG = false; pad: Gamepad | null = null;
  edges(): void {
    this.hitA = this.a && !this.wasA; this.hitB = this.b && !this.wasB; const t = this.trigger > (this.wasT ? 0.35 : 0.6), g = this.grip > (this.wasG ? 0.35 : 0.6);
    this.hitTrigger = t && !this.wasT; this.upTrigger = !t && this.wasT; this.hitGrip = g && !this.wasG; this.upGrip = !g && this.wasG; this.wasA = this.a; this.wasB = this.b; this.wasT = t; this.wasG = g;
  }
  get held(): boolean { return this.wasG; }
  pulse(strength: number, ms: number): void { const h = (this.pad as unknown as { hapticActuators?: { pulse(v: number, d: number): Promise<boolean> }[] } | null)?.hapticActuators?.[0]; if (h && strength > 0.01) void h.pulse(Math.min(1, strength), ms).catch(() => {}); }
}

const m = new Matrix4(), q = new Quaternion(), e = new Euler(), v = new Vector3(), X = new Vector3(), Y = new Vector3(), Z = new Vector3(), F = new Vector3(), e2 = new Quaternion();
/**
 * Hand frame used everywhere in the game: -Z runs along the fingers, +Y points to the thumb side, and the palm faces +X
 * on the left hand and -X on the right (palms towards each other when the arms hang relaxed).
 */
function handFrame(fingers: Vector3, across: Vector3, out: Quaternion): void { Z.copy(fingers).negate().normalize(); X.copy(across).addScaledVector(Z, -across.dot(Z)).normalize(); Y.crossVectors(Z, X); out.setFromRotationMatrix(m.makeBasis(X, Y, Z)); }
/** Roll that lays each palm flat on the ground. */
const FLAT = [new Quaternion().setFromAxisAngle(new Vector3(0, 0, 1), -Math.PI / 2), new Quaternion().setFromAxisAngle(new Vector3(0, 0, 1), Math.PI / 2)] as const;
export class Input {
  readonly head = new Vector3(0, 0.6, 0); readonly headQuat = new Quaternion(); readonly hands: [Hand, Hand] = [new Hand(), new Hand()]; xr = false; lost = 0;

  readXR(r: WebGLRenderer): boolean {
    const f = r.xr.getFrame(), s = r.xr.getSession(), ref = r.xr.getReferenceSpace(); if (!f || !s || !ref) return false; const vp = f.getViewerPose(ref); if (!vp) { this.lost++; return false; } this.lost = 0;
    const t = vp.transform; this.head.set(t.position.x, t.position.y, t.position.z); this.headQuat.set(t.orientation.x, t.orientation.y, t.orientation.z, t.orientation.w); const seen = [false, false];
    for (const src of s.inputSources) {
      if (src.handedness === 'none') continue; const i = src.handedness === 'left' ? 0 : 1, h = this.hands[i];
      if (src.hand) { seen[i] = this.bare(f, src.hand, ref, h); continue; }
      const space = src.gripSpace ?? src.targetRaySpace, p = f.getPose(space, ref); if (!p) continue; seen[i] = true; h.bare = false; const o = p.transform.orientation, c = p.transform.position;
      const ray = f.getPose(src.targetRaySpace, ref); q.set(o.x, o.y, o.z, o.w); if (ray) { const a = ray.transform.orientation, b = ray.transform.position; h.rayPos.set(b.x, b.y, b.z); h.rayDir.set(0, 0, -1).applyQuaternion(e2.set(a.x, a.y, a.z, a.w)); } else { h.rayPos.set(c.x, c.y, c.z); h.rayDir.set(0, 0, -1).applyQuaternion(q); }
      // Fingers follow the aiming direction, tipped down a little so a natural hold lays the palm flat when the wrist turns over.
      X.set(1, 0, 0).applyQuaternion(q); F.copy(h.rayDir).applyAxisAngle(X, -0.32); handFrame(F, v.copy(X), h.quat); h.pos.set(c.x, c.y, c.z).addScaledVector(F.set(0, 0, -1).applyQuaternion(h.quat), 0.03);
      const g = src.gamepad; h.pad = g ?? null; if (g) { const B = g.buttons; h.style = padStyle(src.profiles, B.length); readPad(h.style, g, h); h.curlIndex += ((B[0]?.touched ? 0.35 + h.trigger * 0.65 : 0.02) - h.curlIndex) * 0.35; h.curlRest += (0.12 + Math.max(h.grip, h.squeeze) * 0.88 - h.curlRest) * 0.35; }
    }
    for (let i = 0; i < 2; i++) { const h = this.hands[i]!; h.tracked = seen[i]!; if (!h.tracked) { h.grip = h.trigger = 0; h.stickX = h.stickY = 0; h.a = h.b = false; h.zone = ''; } h.edges(); } return true;
  }
  /** Camera-tracked bare hands: a fist latches, a pinch clicks. */
  private bare(f: XRFrame, hand: XRHand, ref: XRReferenceSpace, h: Hand): boolean {
    const J = (n: XRHandJoint): Vector3 | null => { const j = hand.get(n), p = j && f.getJointPose ? f.getJointPose(j, ref) : null; return p ? new Vector3(p.transform.position.x, p.transform.position.y, p.transform.position.z) : null; };
    const wr = J('wrist'), kn = J('middle-finger-phalanx-proximal'), im = J('index-finger-phalanx-proximal'), pm = J('pinky-finger-phalanx-proximal'), it = J('index-finger-tip'), mt = J('middle-finger-tip'), rt = J('ring-finger-tip'), tt = J('thumb-tip'); if (!wr || !kn || !im || !pm || !it || !mt || !rt || !tt) return false;
    F.subVectors(kn, wr); Y.subVectors(im, pm); Z.copy(F).negate().normalize(); handFrame(F, v.crossVectors(Y, Z), h.quat); h.pos.lerpVectors(wr, kn, 0.72);
    const len = wr.distanceTo(kn), curl = (t: Vector3): number => Math.min(1, Math.max(0, 1.12 - (t.distanceTo(wr) - len * 0.75) / (len * 0.95))); h.curlIndex = curl(it); h.curlRest = (curl(mt) + curl(rt)) / 2; const pinch = it.distanceTo(tt); h.trigger = Math.min(1, Math.max(0, (0.045 - pinch) / 0.03)); h.grip = h.curlRest > 0.72 ? 1 : 0; h.thumb = 1; h.a = h.b = false; h.stickX = h.stickY = 0; h.bare = true; h.style = 'bare'; h.pad = null;
    h.rayPos.copy(im); h.rayDir.copy(kn).sub(this.head).add(v.set(0, 0.12, 0)).normalize(); return true;
  }
}

/**
 * Keyboard, mouse and touch. There is still no walking: keys drive a pair of simulated arms through the same
 * locomotion a headset uses, so every wall push and jump obeys the real rules.
 */
export class FlatInput {
  yaw = 0; pitch = 0; readonly keys = new Set<string>(); readonly move = { x: 0, y: 0 }; jump = 0; private phase = 0; private jumpT = -1; private readonly pose: [Vector3, Vector3] = [new Vector3(-0.22, -0.3, -0.2), new Vector3(0.22, -0.3, -0.2)]; reach = [0, 0]; private reachK = [0, 0]; locked = false; touch = false; pointer = { x: 0, y: 0 }; private readonly down = new Set<string>(); wheel = 0; private readonly out = new Vector3();
  /** One-frame click along a camera-space direction, set by tapping the screen. */
  tap: Vector3 | null = null; private tapping = false;
  attach(el: HTMLElement): void {
    addEventListener('keydown', (ev) => { if ((ev.target as HTMLElement).tagName === 'INPUT') return; if (!this.keys.has(ev.code)) this.down.add(ev.code); this.keys.add(ev.code); if (['Space', 'ArrowUp', 'ArrowDown', 'Tab'].includes(ev.code)) ev.preventDefault(); });
    addEventListener('keyup', (ev) => this.keys.delete(ev.code)); addEventListener('blur', () => this.keys.clear());
    el.addEventListener('mousedown', (ev) => { if (!this.locked && !this.touch) void Promise.resolve(el.requestPointerLock?.()).catch(() => {}); if (ev.button === 0) this.reach[1] = 1; if (ev.button === 2) this.reach[0] = 1; }); addEventListener('mouseup', (ev) => { if (ev.button === 0) this.reach[1] = 0; if (ev.button === 2) this.reach[0] = 0; }); el.addEventListener('contextmenu', (ev) => ev.preventDefault());
    document.addEventListener('pointerlockchange', () => { this.locked = document.pointerLockElement === el; }); addEventListener('mousemove', (ev) => { if (this.locked) this.lookBy(ev.movementX, ev.movementY, 0.0022); }); addEventListener('wheel', (ev) => { this.wheel += Math.sign(ev.deltaY); }, { passive: true });
  }
  lookBy(dx: number, dy: number, k: number): void { this.yaw -= dx * k; this.pitch = Math.max(-1.45, Math.min(1.45, this.pitch - dy * k)); }
  hit(code: string): boolean { return this.down.delete(code); }
  /** Build fake tracking data. `floor` is the clearance under the head, `ahead` the free distance along the gaze. */
  update(dt: number, inp: Input, floor: number, ahead: number, grounded: boolean): void {
    inp.xr = false; const K = (c: string): number => (this.keys.has(c) ? 1 : 0); let x = K('KeyD') - K('KeyA') + K('ArrowRight') - K('ArrowLeft') + this.move.x, z = K('KeyS') - K('KeyW') + K('ArrowDown') - K('ArrowUp') + this.move.y; const l = Math.hypot(x, z); if (l > 1) { x /= l; z /= l; } const go = Math.min(1, l), run = K('ShiftLeft') ? 1 : 0.62;
    inp.head.set(0, 0.6, 0); inp.headQuat.setFromEuler(e.set(this.pitch, this.yaw, 0, 'YXZ')); if ((this.keys.has('Space') || this.jump) && this.jumpT < 0 && grounded) this.jumpT = 0; if (this.jumpT >= 0) { this.jumpT += dt; if (this.jumpT > 0.36) { this.jumpT = -1; this.jump = 0; } } else if (!grounded) this.jump = 0;
    if (go > 0.05) this.phase = (this.phase + dt * (1.5 + run * 1.35)) % 1; else this.phase += (Math.round(this.phase * 2) / 2 - this.phase) * Math.min(1, dt * 8);
    const cy = Math.cos(this.yaw), sy = Math.sin(this.yaw), low = -0.56;
    for (let i = 0; i < 2; i++) {
      const s = i ? 1 : -1, p = (this.phase + (i ? 0.5 : 0)) % 1, h = inp.hands[i]!, T = this.out; let fx = 0, fz = 0, y = low;
      if (go > 0.05) { const st = p < 0.55, u = st ? p / 0.55 : (p - 0.55) / 0.45, a = st ? 0.5 - u : -0.5 + u, amp = 0.52 * run; fx = x * a * amp * 1.6; fz = z * a * amp * 1.6; y = st ? low : low + Math.sin(u * Math.PI) * 0.2; }
      T.set(s * 0.21 + fx, y, -0.12 + fz);
      if (this.jumpT >= 0) { const u = this.jumpT; const lift = u < 0.12 ? 0.22 * (u / 0.12) : 0.22 - 0.62 * Math.min(1, (u - 0.12) / 0.11); T.set(s * 0.2 - x * (u < 0.12 ? -0.1 : 0.36) * go, Math.max(low + lift, -0.78), -0.1 - z * (u < 0.12 ? -0.1 : 0.36) * go); }
      else if (!grounded && go < 0.05 && floor > 1.05) T.set(s * 0.26, -0.3, -0.24);
      this.reachK[i]! += ((this.reach[i] ? 1 : 0) - this.reachK[i]!) * Math.min(1, dt * 14); const P = this.pose[i]!; P.lerp(T, Math.min(1, dt * 30));
      // Body frame is yaw only; the reaching hand goes out along the gaze.
      h.pos.set(P.x * cy + P.z * sy, 0.6 + P.y, -P.x * sy + P.z * cy); if (this.reachK[i]! > 0.01) { T.set(s * 0.09, -0.07, -Math.min(0.74, Math.max(0.2, ahead - 0.02))).applyQuaternion(inp.headQuat); T.y += 0.6; h.pos.lerp(T, this.reachK[i]!); }
      const k = this.reachK[i]!; h.quat.setFromEuler(e.set(k * (this.pitch + 0.1) - 0.08, this.yaw, 0, 'YXZ')).multiply(e2.identity().slerp(FLAT[i]!, 1 - k * 0.75)); h.tracked = true; h.trigger = this.reach[i] ? 1 : 0; h.grip = this.reach[i] ? 1 : 0; h.curlIndex = 0.1 + k * 0.15; h.curlRest = 0.15 + (this.reach[i] ? 0.55 * k : 0); h.thumb = 0; h.rayPos.set(0, 0.6, 0); h.rayDir.set(0, 0, -1).applyQuaternion(inp.headQuat); if (i === 1 && this.tapping) { this.tapping = false; this.tap = null; h.trigger = 0; } else if (i === 1 && this.tap) { h.rayDir.copy(this.tap).normalize().applyQuaternion(inp.headQuat); h.trigger = 1; this.tapping = true; } h.stickX = h.stickY = 0; h.a = h.b = false; h.pad = null; h.edges();
    }
  }
}
