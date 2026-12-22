import { test } from 'node:test';
import assert from 'node:assert/strict';
import { Quaternion, Vector3 } from 'three';
import { boxTriangles, CollisionWorld, Hit, mergeTriangles, Surface, TriMesh } from '../shared/physics/collision.ts';
import { ArmLocomotion, LOCO, type HandInput } from '../shared/physics/locomotion.ts';

const box = (cx: number, cy: number, cz: number, sx: number, sy: number, sz: number, surface = 0) => ({ ...boxTriangles(cx, cy, cz, sx, sy, sz), surface });
const room = () => {
  const w = new CollisionWorld();
  w.statics.push(mergeTriangles([box(0, -0.5, 0, 60, 1, 60, Surface.Carpet), box(0, 5, -10, 60, 10, 0.3, Surface.Wallpaper), box(-1, 5, 6, 0.3, 10, 8), box(1, 5, 6, 0.3, 10, 8), box(12, 2, 0, 0.1, 8, 0.1, Surface.Climb)]));
  return w;
};
class Player {
  head = new Vector3(0, 1.5, 0);
  hands: [HandInput, HandInput] = [0, 1].map((i) => ({ pos: new Vector3(i ? 0.25 : -0.25, 1.2, -0.25), quat: new Quaternion(), tracked: true, grip: 0 })) as [HandInput, HandInput];
  loco: ArmLocomotion; hz: number;
  constructor(w: CollisionWorld, hz = 90, at = new Vector3(0, 0.6, 0)) { this.loco = new ArmLocomotion(w); this.hz = hz; this.loco.teleport(at, 0, this.head); }
  run(seconds: number, f?: (t: number, i: number) => void) {
    const n = Math.round(seconds * this.hz), all = [];
    for (let i = 0; i < n; i++) { f?.((i + 1) / this.hz, i); all.push(...this.loco.step(1 / this.hz, this.head, this.hands).map((c) => ({ ...c }))); }
    return all;
  }
  /** Both palms go down and are thrown backwards: the basic push-off. */
  shove(speedBack: number, speedDown: number, dur = 0.12) {
    this.run(0.15, (t) => this.hands.forEach((h, k) => h.pos.set(k ? 0.25 : -0.25, 1.05 - 0.2 * (t / 0.15), -0.35)));
    this.run(dur, (t) => this.hands.forEach((h, k) => h.pos.set(k ? 0.25 : -0.25, 0.85 - speedDown * t, -0.35 + speedBack * t)));
    this.hands.forEach((h, k) => h.pos.set(k ? 0.25 : -0.25, 1.3, 0));
  }
}

test('swept sphere agrees with brute-force marching on random triangles', () => {
  let seed = 7; const rnd = () => ((seed = (seed * 16807) % 2147483647) / 2147483647) * 2 - 1;
  const hit = new Hit();
  let hits = 0;
  for (let k = 0; k < 600; k++) {
    const p = Array.from({ length: 9 }, rnd), m = new TriMesh(p, [0, 1, 2]);
    const o = new Vector3(rnd(), rnd(), rnd()).multiplyScalar(3), d = new Vector3(rnd(), rnd(), rnd()).multiplyScalar(0.5).sub(o).normalize(), r = 0.05 + Math.abs(rnd()) * 0.2;
    if (m.closest(o, r, new Hit()) < r) continue;
    const got = m.sweep(o, d, 6, r, hit);
    let want = -1;
    for (let t = 0; t < 6; t += 0.002) if (m.closest(o.clone().addScaledVector(d, t), r, new Hit()) < r) { want = t; break; }
    if (want < 0) { if (got) assert.ok(m.closest(o.clone().addScaledVector(d, hit.distance), r + 0.003, new Hit()) < r + 0.003); continue; }
    hits++;
    assert.ok(got, `missed hit at ${want}`);
    assert.ok(Math.abs(hit.distance - want) < 0.02, `${hit.distance} vs ${want}`);
    assert.ok(hit.normal.dot(d) < 0.001);
  }
  assert.ok(hits > 100);
});

test('BVH returns the same hit as testing every triangle', () => {
  const parts = Array.from({ length: 200 }, (_, i) => box((i % 14) * 1.7, Math.floor(i / 14) * 1.3, (i * 7 % 11), 1, 0.4, 0.8));
  const mesh = mergeTriangles(parts), singles = parts.map((p) => mergeTriangles([p]));
  const a = new Hit(), b = new Hit();
  for (let i = 0; i < 300; i++) {
    const o = new Vector3((i * 3.7) % 24, (i * 1.9) % 18, -3), d = new Vector3(Math.sin(i), Math.cos(i * 1.3) * 0.5, 1).normalize();
    const g = mesh.sweep(o, d, 30, 0.1, a);
    let best = Infinity; for (const s of singles) if (s.sweep(o, d, 30, 0.1, b)) best = Math.min(best, b.distance);
    assert.equal(g, best < Infinity); if (g) assert.ok(Math.abs(a.distance - best) < 1e-4);
  }
});

test('an idle player settles on the ground without drift or jitter', () => {
  const p = new Player(room(), 72, new Vector3(0, 1, 0));
  p.run(1.5);
  const at = p.loco.head.clone();
  let max = 0;
  p.run(3, () => { max = Math.max(max, p.loco.head.distanceTo(at)); });
  assert.ok(p.loco.grounded);
  assert.ok(max < 0.003, `drifted ${max}`);
  assert.ok(Math.abs(at.y - (LOCO.torsoDrop + LOCO.torsoRadius)) < 0.02, `rest height ${at.y}`);
});

test('pushing both hands back launches the player forward and up', () => {
  const p = new Player(room());
  p.run(0.5);
  p.shove(4, 2.6);
  assert.ok(p.loco.velocity.z < -2.5, `forward speed ${p.loco.velocity.z}`);
  assert.ok(p.loco.velocity.y > 1, `up speed ${p.loco.velocity.y}`);
  const z = p.loco.head.z; let peak = 0;
  p.run(0.9, () => { peak = Math.max(peak, p.loco.head.y); });
  assert.ok(p.loco.head.z < z - 1.2); assert.ok(peak > 0.75);
});

test('launch speed matches the hands and is independent of frame rate', () => {
  const speeds = [60, 72, 90, 120].map((hz) => { const p = new Player(room(), hz); p.run(0.5); p.shove(4, 2.2); return p.loco.velocity.length(); });
  const lo = Math.min(...speeds), hi = Math.max(...speeds);
  assert.ok((hi - lo) / hi < 0.12, speeds.map((s) => s.toFixed(2)).join(' '));
});

test('launch speed is capped', () => {
  const p = new Player(room()); p.run(0.4); p.shove(16, 9, 0.08);
  assert.ok(p.loco.velocity.length() <= LOCO.maxLaunchSpeed + 0.2, `${p.loco.velocity.length()}`);
});

test('swinging hands through empty air does nothing', () => {
  const p = new Player(room(), 90, new Vector3(0, 0.6, 0)); p.run(1);
  const at = p.loco.head.clone();
  p.run(1, (t) => p.hands.forEach((h, k) => h.pos.set(k ? 0.3 : -0.3, 1.5 + 0.3 * Math.sin(t * 20), -0.3 + 0.3 * Math.cos(t * 20))));
  assert.ok(p.loco.head.distanceTo(at) < 0.01);
});

test('hands and head never pass through a wall, even at full speed', () => {
  const p = new Player(room(), 72, new Vector3(0, 0.6, -8.8));
  for (let k = 0; k < 12; k++) {
    p.shove(6, 1.5, 0.1);
    p.run(0.3, (t) => { p.hands.forEach((h, i) => h.pos.set(i ? 0.25 : -0.25, 1.4, -0.2 - 0.9 * Math.sin(t * 9))); assert.ok(p.loco.head.z > -9.85 + 0.1, `head ${p.loco.head.z}`); for (const h of p.loco.hands) assert.ok(h.pos.z > -9.85 + 0.03, `hand ${h.pos.z}`); });
  }
});

test('a wall push sends the player away from the wall', () => {
  const p = new Player(room(), 90, new Vector3(0, 0.6, -9.3)); p.run(0.4, () => p.hands.forEach((h, i) => h.pos.set(i ? 0.2 : -0.2, 1.45, -0.2)));
  p.run(0.16, (t) => p.hands.forEach((h, i) => h.pos.set(i ? 0.2 : -0.2, 1.45, -0.2 - 4.5 * t)));
  assert.ok(p.loco.velocity.z > 2, `${p.loco.velocity.z}`);
});

test('alternating pushes climb a pair of facing walls', () => {
  const p = new Player(room(), 90, new Vector3(0, 0.6, 6)); p.run(0.3);
  let top = 0;
  for (let k = 0; k < 9; k++) p.run(0.26, (t) => {
    const u = t / 0.26;
    p.hands.forEach((h, i) => { const s = i ? 1 : -1; h.pos.set(s * (u < 0.12 || u > 0.85 ? 0.45 : 0.95), u < 0.15 ? 1.75 : 1.75 - 0.85 * ((u - 0.15) / 0.85), 0); });
    top = Math.max(top, p.loco.head.y);
  });
  assert.ok(top > 2.2, `only reached ${top.toFixed(2)}`);
});

test('gripping a climbable pole holds the player up and lets go cleanly', () => {
  const p = new Player(room(), 90, new Vector3(12, 1.2, 0.45));
  p.hands[1].pos.set(0, 1.6, -0.42); p.hands[1].grip = 1; p.hands[0].pos.set(-0.3, 1.2, 0);
  p.run(1); assert.ok(p.loco.hands[1].latched); assert.ok(p.loco.head.y > 1.1, `${p.loco.head.y}`);
  p.run(0.4, (t) => p.hands[1].pos.set(0, 1.6 - 0.5 * (t / 0.4), -0.42));
  assert.ok(p.loco.head.y > 1.55, `pulled up to ${p.loco.head.y}`);
  p.hands[1].grip = 0; p.run(1.2); assert.ok(p.loco.head.y < 0.6);
});

test('a tracking glitch does not fling the player', () => {
  const p = new Player(room()); p.run(0.6, () => p.hands.forEach((h) => { h.pos.y = 0.95; }));
  const at = p.loco.head.clone();
  p.hands[0].pos.set(3, -4, 5); p.run(0.02); p.hands[0].pos.set(-0.25, 1.2, -0.25);
  p.hands[1].tracked = false; p.run(0.1); p.hands[1].tracked = true; p.run(0.4);
  assert.ok(p.loco.head.distanceTo(at) < 0.25, `${p.loco.head.distanceTo(at)}`);
});

test('snap turning keeps the head in place and never launches', () => {
  const p = new Player(room()); p.head.set(0.4, 1.5, 0.3); p.loco.teleport(new Vector3(0, 0.6, 0), 0, p.head); p.run(0.8);
  const at = p.loco.head.clone();
  for (let i = 0; i < 8; i++) { p.loco.turn(Math.PI / 4, p.head); p.run(0.1); }
  assert.ok(p.loco.head.distanceTo(at) < 0.02);
});

test('swimming strokes move the player and water slows a fall', () => {
  const p = new Player(room(), 90, new Vector3(0, 3, 0)); p.loco.waterAt = () => 4; p.run(1.5);
  assert.ok(p.loco.velocity.length() < 1.2);
  const z = p.loco.head.z;
  for (let k = 0; k < 4; k++) { p.run(0.25, (t) => p.hands.forEach((h, i) => h.pos.set(i ? 0.3 : -0.3, 1.3, -0.6 + 3.4 * t))); p.run(0.6, (t) => p.hands.forEach((h, i) => h.pos.set(i ? 0.3 : -0.3, 1.3, 0.25 - 1.42 * t))); }
  assert.ok(p.loco.head.z < z - 0.6, `swam ${z - p.loco.head.z}`);
});

test('a frozen player cannot move', () => {
  const p = new Player(room()); p.run(0.5); p.loco.enabled = false; const at = p.loco.rig.clone(); p.shove(6, 3);
  assert.ok(p.loco.rig.distanceTo(at) < 1e-6);
});
