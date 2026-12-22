import { Quaternion, Vector3 } from 'three';
import { CollisionWorld, DynamicBody, Hit, Surface, SURFACE_SLIP } from './collision.ts';

/**
 * Arm-driven locomotion.
 *
 * The body is a ballistic rigid body. Each hand is a small sphere swept from where it was to where the
 * controller now is. When a sweep is blocked, the hand stays planted on the surface and the *player* moves by
 * the part of the reach the wall refused. The recent player velocity is averaged so letting go launches you
 * with the speed your arms really had. There is no thumbstick movement anywhere in here.
 */
export const LOCO = {
  handRadius: 0.05,
  headRadius: 0.13,
  torsoRadius: 0.17,
  torsoDrop: 0.34,
  maxArmLength: 1.5,
  unstickDistance: 1.0,
  launchThreshold: 0.35,
  maxLaunchSpeed: 6.8,
  launchMultiplier: 1.12,
  terminalSpeed: 22,
  velocityWindow: 0.095,
  slip: 0.03,
  precision: 0.995,
  gravity: 9.81,
  groundFriction: 0.62,
  gripReach: 0.11,
  maxHandSpeed: 28,
  swimDrag: 1.7,
  swimThrust: 3.4,
  buoyancy: 10.6,
} as const;

export interface HandInput {
  /** Controller palm position in tracking space. */
  readonly pos: Vector3;
  readonly quat: Quaternion;
  tracked: boolean;
  /** 0..1 squeeze. Above 0.6 latches onto climbable surfaces. */
  grip: number;
}

export interface Contact {
  hand: 0 | 1;
  speed: number;
  surface: number;
  point: Vector3;
  normal: Vector3;
}

export class HandState {
  /** Resolved world position: glued to geometry while touching. */
  readonly pos = new Vector3();
  readonly normal = new Vector3(0, 1, 0);
  readonly velocity = new Vector3();
  touching = false;
  latched = false;
  surface: number = 0;
  slideSpeed = 0;
  inWater = false;
  wasTouching = false;
  tracked = false;
  /** Set after a tracking jump; the hand exerts no force until the controller is somewhere reachable again. */
  suspended = false;
  readonly anchor = new Vector3();
  anchorBody: DynamicBody | null = null;
  readonly prevTarget = new Vector3();
}

const G2 = 2 * LOCO.gravity;
const v = () => new Vector3();

export class ArmLocomotion {
  readonly world: CollisionWorld;
  /** Origin of tracking space in the world. */
  readonly rig = v();
  yaw = 0;
  readonly velocity = v();
  readonly head = v();
  readonly hands: [HandState, HandState] = [new HandState(), new HandState()];
  grounded = false;
  submerged = 0;
  /** While false the player is frozen in place by the game (caught, loading) but can still look around. */
  enabled = true;
  /** Multiplies gravity; used by low-gravity toys in the lobby. */
  gravityScale = 1;
  /** Returns the water surface height at a position, or -Infinity where there is no water. */
  waterAt: (p: Vector3) => number = () => -Infinity;
  readonly contacts: Contact[] = [];
  private contactCount = 0;
  /** Speed the body hit something with this step. Zero when nothing was hit. */
  impact = 0;
  readonly impactNormal = v();
  impactSurface: number = 0;

  private readonly lastHead = v();
  private readonly lastRig = v();
  private ready = false;
  private readonly hist = new Float32Array(64 * 4);
  private histAt = 0;
  private readonly avg = v();

  private readonly target: [Vector3, Vector3] = [v(), v()];
  private readonly reach: [Vector3, Vector3] = [v(), v()];
  private readonly t1 = v(); private readonly t2 = v(); private readonly t3 = v(); private readonly t4 = v(); private readonly move = v();
  private readonly out = v(); private readonly hit = new Hit(); private readonly hit2 = new Hit();
  private readonly n = v(); private readonly torso = v();

  constructor(world: CollisionWorld) {
    this.world = world;
    for (let i = 0; i < 4; i++) this.contacts.push({ hand: 0, speed: 0, surface: 0, point: v(), normal: v() });
  }

  toWorld(local: Vector3, out: Vector3): Vector3 {
    const c = Math.cos(this.yaw), s = Math.sin(this.yaw);
    return out.set(this.rig.x + local.x * c + local.z * s, this.rig.y + local.y, this.rig.z - local.x * s + local.z * c);
  }

  /** Put the head at a world position facing a world yaw, clearing all motion. */
  teleport(headWorld: Vector3, yaw: number, headLocal: Vector3): void {
    this.yaw = yaw;
    this.rig.set(0, 0, 0);
    this.toWorld(headLocal, this.t1);
    this.rig.copy(headWorld).sub(this.t1);
    this.velocity.set(0, 0, 0);
    this.ready = false;
  }

  /** Rotate about the head so turning never moves the player. */
  turn(angle: number, headLocal: Vector3): void {
    this.toWorld(headLocal, this.t1);
    const before = this.t2.copy(this.t1);
    this.yaw += angle;
    this.toWorld(headLocal, this.t1);
    this.rig.add(before.sub(this.t1));
    // Hands swing with the rig: re-seat them instead of reading the turn as an arm swing.
    for (const h of this.hands) { h.touching = h.wasTouching = h.latched = false; h.tracked = false; }
    this.toWorld(headLocal, this.head);
    this.lastHead.copy(this.head);
    this.lastRig.copy(this.rig);
  }

  step(dtIn: number, headLocal: Vector3, input: readonly [HandInput, HandInput]): Contact[] {
    this.contactCount = 0;
    this.impact = 0;
    const dt = Math.min(Math.max(dtIn, 1 / 240), 1 / 30);
    if (!this.ready || dtIn > 0.4) this.reset(headLocal, input);

    this.integrateBody(dt, headLocal);
    this.toWorld(headLocal, this.head);

    // Where the controllers want the hands to be.
    for (let i = 0; i < 2; i++) {
      const h = this.hands[i]!, inp = input[i]!, tgt = this.target[i]!;
      if (inp.tracked) {
        this.toWorld(inp.pos, tgt);
        const arm = this.t1.subVectors(tgt, this.head);
        if (arm.length() > LOCO.maxArmLength) tgt.copy(this.head).add(arm.setLength(LOCO.maxArmLength));
        // A tracking glitch is not a swing: re-seat instead of launching the player across the room.
        const jump = this.t2.subVectors(tgt, h.prevTarget).sub(this.t3.subVectors(this.rig, this.lastRig)).length();
        if (!h.tracked || h.suspended || jump > LOCO.maxHandSpeed * dt + 0.12) { this.seatHand(h, tgt); }
        h.velocity.subVectors(tgt, h.prevTarget).divideScalar(dt);
      } else {
        this.toWorld(inp.pos, tgt);
        h.velocity.set(0, 0, 0);
        h.touching = h.wasTouching = h.latched = false;
      }
      h.tracked = inp.tracked;
      this.updateLatch(h, inp, tgt);
    }

    if (this.enabled) this.pushWithHands(dt, headLocal);
    else for (let i = 0; i < 2; i++) { const h = this.hands[i]!; h.pos.copy(this.target[i]!); h.touching = h.wasTouching = false; }

    for (let i = 0; i < 2; i++) { const h = this.hands[i]!; this.toWorld(input[i]!.pos, h.prevTarget); h.wasTouching = h.touching; }
    this.lastRig.copy(this.rig);
    this.contacts.length = 4;
    return this.contacts.slice(0, this.contactCount);
  }

  private reset(headLocal: Vector3, input: readonly [HandInput, HandInput]): void {
    this.toWorld(headLocal, this.head);
    this.lastHead.copy(this.head);
    this.lastRig.copy(this.rig);
    this.hist.fill(0);
    for (let i = 0; i < 2; i++) { this.toWorld(input[i]!.pos, this.target[i]!); this.seatHand(this.hands[i]!, this.target[i]!); this.hands[i]!.tracked = input[i]!.tracked; }
    this.ready = true;
  }

  /** Place a hand at its target, but never on the far side of a wall. */
  private seatHand(h: HandState, target: Vector3): void {
    h.touching = h.wasTouching = h.latched = false;
    const m = this.t4.subVectors(target, this.head);
    if (this.world.sphereCast(this.head, LOCO.handRadius * 0.9, m, 0, this.hit)) {
      const l = m.length();
      h.pos.copy(this.head).addScaledVector(m, Math.max(0, this.hit.distance - 0.002) / l);
    } else h.pos.copy(target);
    h.suspended = h.pos.distanceTo(target) > 0.18;
    h.prevTarget.copy(target);
  }

  private updateLatch(h: HandState, inp: HandInput, target: Vector3): void {
    const want = inp.tracked && !h.suspended && inp.grip > 0.6;
    if (!want) { h.latched = false; return; }
    if (h.latched) {
      if (h.anchorBody) h.pos.copy(h.anchor).applyMatrix4(h.anchorBody.matrix); else h.pos.copy(h.anchor);
      // Stretching far past the hold means the body is blocked; let go rather than rubber-band.
      if (h.pos.distanceTo(target) > 0.9) h.latched = false;
      return;
    }
    if (this.world.closest(target, LOCO.gripReach, this.hit, Surface.Climb)) {
      h.latched = true;
      h.pos.copy(this.hit.point).addScaledVector(this.hit.normal, LOCO.handRadius * 0.6);
      h.normal.copy(this.hit.normal);
      h.anchorBody = this.hit.body;
      h.anchor.copy(h.pos);
      if (h.anchorBody) h.anchor.applyMatrix4(h.anchorBody.inverse);
      h.surface = Surface.Climb;
      if (!h.touching) this.emit(h, Surface.Climb, Math.max(0.6, h.velocity.length()), this.hit.point, this.hit.normal);
    }
  }

  private pushWithHands(dt: number, headLocal: Vector3): void {
    const [L, R] = this.hands;
    const colliding: [boolean, boolean] = [false, false];

    for (let i = 0; i < 2; i++) {
      const h = this.hands[i]!, tgt = this.target[i]!, reach = this.reach[i]!;
      reach.set(0, 0, 0);
      if (!h.tracked || h.suspended) continue;
      if (h.latched) {
        reach.subVectors(h.pos, tgt); colliding[i] = true; continue;
      }
      // The small downward bias keeps a resting hand in contact while gravity works on the body.
      const travel = this.t1.subVectors(tgt, h.pos); travel.y -= G2 * dt * dt * this.gravityScale;
      if (this.sweepHand(h.pos, LOCO.handRadius, travel, LOCO.precision, this.out, true)) {
        reach.subVectors(h.wasTouching ? h.pos : this.out, tgt);
        colliding[i] = true;
      }
    }
    if (colliding[0] || colliding[1]) this.velocity.set(0, 0, 0);

    const bothPlanted = (colliding[0] || L.wasTouching) && (colliding[1] || R.wasTouching);
    const move = this.move.copy(this.reach[0]).add(this.reach[1]);
    if (bothPlanted) move.multiplyScalar(0.5);

    // The head must be able to make the trip, including the part the player physically walked.
    const want = this.t1.copy(this.head).add(move).sub(this.lastHead);
    if (this.sweepHand(this.lastHead, LOCO.headRadius, want, LOCO.precision, this.out, false)) {
      move.subVectors(this.out, this.lastHead).add(this.lastHead).sub(this.head);
      const path = this.t2.copy(this.head).add(move).sub(this.lastHead);
      if (this.world.raycast(this.lastHead, path, LOCO.headRadius * LOCO.precision * 0.999, this.hit)) move.subVectors(this.lastHead, this.head);
    }
    this.rig.add(move);
    this.toWorld(headLocal, this.head);
    this.lastHead.copy(this.head);

    // Final hand placement after the body has moved.
    for (let i = 0; i < 2; i++) {
      const h = this.hands[i]!, tgt = this.target[i]!;
      tgt.add(move);
      if (!h.tracked || h.suspended) { if (h.suspended) h.pos.add(move); else h.pos.copy(tgt); h.touching = false; h.slideSpeed = 0; continue; }
      if (h.latched) { h.touching = true; h.slideSpeed = 0; continue; }
      const travel = this.t1.subVectors(tgt, h.pos);
      const speed = travel.length() / dt;
      if (this.sweepHand(h.pos, LOCO.handRadius, travel, LOCO.precision, this.out, !bothPlanted)) {
        h.slideSpeed = this.out.distanceTo(h.pos) / dt;
        h.pos.copy(this.out);
        colliding[i] = true;
        h.normal.copy(this.hit2.normal); h.surface = this.hit2.surface;
        if (!h.wasTouching) this.emit(h, this.hit2.surface, Math.max(speed, h.velocity.length()), this.hit2.point, this.hit2.normal);
      } else {
        if (colliding[i] && !h.wasTouching) this.emit(h, this.hit2.surface, Math.max(speed, h.velocity.length()), this.hit2.point, this.hit2.normal);
        h.pos.copy(tgt); h.slideSpeed = 0;
      }
    }

    this.recordVelocity(dt);

    if (colliding[0] || colliding[1]) {
      const speed = this.avg.length();
      if (speed > LOCO.launchThreshold) this.velocity.copy(this.avg).multiplyScalar(Math.min(LOCO.launchMultiplier, LOCO.maxLaunchSpeed / speed));
    }

    // A hand left behind something (e.g. round a corner) snaps back once there is a clear line to it.
    for (let i = 0; i < 2; i++) {
      const h = this.hands[i]!, tgt = this.target[i]!;
      if (colliding[i] && !h.latched && tgt.distanceTo(h.pos) > LOCO.unstickDistance) {
        const m = this.t1.subVectors(tgt, this.head);
        if (!this.world.sphereCast(this.head, LOCO.handRadius * LOCO.precision, m, -LOCO.handRadius, this.hit)) { h.pos.copy(tgt); colliding[i] = false; }
      }
      h.touching = colliding[i]!;
    }
  }

  private emit(h: HandState, surface: number, speed: number, point: Vector3, normal: Vector3): void {
    if (this.contactCount >= 4) return;
    const c = this.contacts[this.contactCount++] ??= { hand: 0, speed: 0, surface: 0, point: v(), normal: v() };
    c.hand = h === this.hands[0] ? 0 : 1; c.surface = surface; c.speed = speed; c.point.copy(point); c.normal.copy(normal);
  }

  private recordVelocity(dt: number): void {
    const N = 64, H = this.hist;
    this.histAt = (this.histAt + 1) % N;
    const o = this.histAt * 4;
    H[o] = this.rig.x - this.lastRig.x; H[o + 1] = this.rig.y - this.lastRig.y; H[o + 2] = this.rig.z - this.lastRig.z; H[o + 3] = dt;
    let t = 0; this.avg.set(0, 0, 0);
    for (let k = 0; k < N; k++) {
      const i = ((this.histAt - k + N) % N) * 4, d = H[i + 3]!;
      if (d === 0) break;
      const w = Math.min(1, (LOCO.velocityWindow - t) / d);
      if (w <= 0) break;
      this.avg.x += H[i]! * w; this.avg.y += H[i + 1]! * w; this.avg.z += H[i + 2]! * w;
      t += d * w;
    }
    // Divide by the full window so a one-frame bump can't produce a full-speed launch.
    this.avg.divideScalar(LOCO.velocityWindow);
  }

  /** Move a sphere along a displacement with contact slip. True when anything was hit; `end` is where it stops. */
  private sweepHand(start: Vector3, radius: number, travel: Vector3, precision: number, end: Vector3, single: boolean): boolean {
    if (this.place(start, radius * precision, travel, precision, end, this.hit2, radius)) {
      const first = this.t3.copy(end);
      const slip = SURFACE_SLIP[this.hit2.surface] ?? (single ? 0.001 : LOCO.slip);
      const sx = this.hit2.surface, px = this.hit2.point.x, py = this.hit2.point.y, pz = this.hit2.point.z;
      const N = this.n.copy(this.hit2.normal);
      const slide = this.t4.copy(start).add(travel).sub(first).projectOnPlane(N).multiplyScalar(slip);
      if (slide.lengthSq() > 1e-12) {
        if (!this.place(first, radius, slide, precision * precision, end, this.hit, radius)) end.copy(first).add(slide);
      } else end.copy(first);
      this.hit2.surface = sx; this.hit2.point.set(px, py, pz); this.hit2.normal.copy(N);
      return true;
    }
    return false;
  }

  private place(start: Vector3, radius: number, travel: Vector3, precision: number, end: Vector3, hit: Hit, full: number): boolean {
    const w = this.world;
    if (w.sphereCast(start, radius * precision, travel, full - radius * precision, hit)) {
      end.copy(hit.point).addScaledVector(hit.normal, full);
      const m = this.move2.subVectors(end, start);
      if (w.sphereCast(start, radius * precision * precision, m, 0, this.hit3)) {
        const l = m.length();
        end.copy(start).addScaledVector(m, Math.max(0, this.hit3.distance - full * (1 - precision * precision)) / l);
      }
      return true;
    }
    if (w.raycast(start, travel, full * precision * 0.999, hit)) { end.copy(start); return true; }
    return false;
  }
  private readonly move2 = v();
  private readonly hit3 = new Hit();

  private integrateBody(dt: number, headLocal: Vector3): void {
    this.toWorld(headLocal, this.head);
    const vel = this.velocity;
    const water = this.waterAt(this.head);
    const torsoY = this.head.y - LOCO.torsoDrop;
    this.submerged = Math.min(1, Math.max(0, (water - (torsoY - LOCO.torsoRadius)) / (LOCO.torsoDrop + LOCO.torsoRadius + LOCO.headRadius * 0.6)));

    if (!this.enabled) { vel.set(0, 0, 0); return; }
    vel.y -= LOCO.gravity * this.gravityScale * dt;
    if (this.submerged > 0) {
      vel.y += LOCO.buoyancy * this.submerged * dt;
      vel.multiplyScalar(Math.exp(-LOCO.swimDrag * this.submerged * dt));
      for (const h of this.hands) {
        h.inWater = h.tracked && h.pos.y < water;
        if (!h.inWater || h.touching) continue;
        // Paddling: push water one way, go the other. Quadratic so lazy recovery strokes cost little.
        const s = h.velocity.length();
        if (s > 0.4) vel.addScaledVector(h.velocity, -Math.min(s, 5) * LOCO.swimThrust * 0.16 * dt);
      }
    } else for (const h of this.hands) h.inWater = h.tracked && h.pos.y < water;
    const sp = vel.length();
    if (sp > LOCO.terminalSpeed) vel.multiplyScalar(LOCO.terminalSpeed / sp);

    this.grounded = false;
    let remaining = dt;
    for (let iter = 0; iter < 4 && remaining > 1e-5; iter++) {
      const motion = this.t1.copy(vel).multiplyScalar(remaining);
      const len = motion.length();
      if (len < 1e-6) break;
      this.torso.set(this.head.x, this.head.y - LOCO.torsoDrop, this.head.z);
      const skin = 0.004;
      let d = Infinity;
      if (this.world.sphereCast(this.head, LOCO.headRadius, motion, skin, this.hit)) { d = this.hit.distance; this.n.copy(this.hit.normal); this.impactSurface = this.hit.surface; }
      if (this.world.sphereCast(this.torso, LOCO.torsoRadius, motion, skin, this.hit) && this.hit.distance < d) { d = this.hit.distance; this.n.copy(this.hit.normal); this.impactSurface = this.hit.surface; }
      if (d === Infinity) { this.rig.add(motion); this.head.add(motion); break; }
      const go = Math.max(0, Math.min(len, d - skin)) / len;
      this.rig.addScaledVector(motion, go); this.head.addScaledVector(motion, go);
      remaining *= 1 - go;
      const into = vel.dot(this.n);
      if (into < 0) {
        if (-into > this.impact) { this.impact = -into; this.impactNormal.copy(this.n); }
        const bounce = this.impactSurface === Surface.Bouncy ? 0.85 : 0;
        vel.addScaledVector(this.n, -into * (1 + bounce));
        if (this.n.y > 0.55) {
          this.grounded = true;
          if (bounce === 0) this.friction(vel, this.n, dt);
        }
      }
    }
    // Resolve residual overlap (moving doors, leaning into walls).
    this.torso.set(this.head.x, this.head.y - LOCO.torsoDrop, this.head.z);
    this.t2.copy(this.torso);
    if (this.world.depenetrate(this.torso, LOCO.torsoRadius - 0.002, this.n) > 0) {
      const push = this.torso.sub(this.t2);
      if (push.length() > 0.35) push.setLength(0.35);
      // Only accept the push if the head is allowed to follow it.
      if (!this.world.sphereCast(this.head, LOCO.headRadius * 0.9, push, 0, this.hit)) { this.rig.add(push); this.head.add(push); }
      if (this.n.y > 0.55) this.grounded = true;
    }
    if (this.grounded) this.friction(vel, this.t2.set(0, 1, 0), dt);
  }

  private friction(vel: Vector3, n: Vector3, dt: number): void {
    const vn = vel.dot(n);
    const tan = this.t3.copy(vel).addScaledVector(n, -vn);
    const s = tan.length();
    if (s < 1e-5) return;
    const drop = Math.min(s, (LOCO.groundFriction * LOCO.gravity + s * 1.5) * dt * (1 - 0.8 * this.submerged));
    vel.addScaledVector(tan, -drop / s);
  }
}
