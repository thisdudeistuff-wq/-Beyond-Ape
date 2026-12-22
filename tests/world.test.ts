import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { Quaternion, Vector3 } from 'three';
import { LevelData } from '../shared/level/format.ts';
import { ArmLocomotion, type HandInput } from '../shared/physics/locomotion.ts';

// Drops and throws bodies all over the real maps. Nobody may ever sink through a floor or leave through a wall.
const hand = (s: number): HandInput => ({ pos: new Vector3(s * 0.22, 0.19, -0.05), quat: new Quaternion(), grip: 0, tracked: true }) as unknown as HandInput;
for (const name of ['lobby', 'yellow', 'pipes', 'baths']) test(`nobody falls out of ${name}`, () => {
  const raw = readFileSync(new URL(`../client/public/assets/levels/${name}.lvl`, import.meta.url)), d = new LevelData(raw.buffer.slice(raw.byteOffset, raw.byteOffset + raw.length) as ArrayBuffer), w = d.world(), g = d.head.nav, cells: Vector3[] = [], local = new Vector3(0, 0.61, 0), h = new Vector3();
  let seed = 99; const rnd = (): number => (seed = (seed * 48271) % 2147483647) / 2147483647;
  for (let j = 0; j < g.nz; j++) for (let i = 0; i < g.nx; i++) { const x = (i + 0.5) * g.step, z = (j + 0.5) * g.step, y = d.navHeight(x, z); if (!Number.isNaN(y)) cells.push(new Vector3(x, y, z)); }
  for (const [hz, kick] of [[72, 0], [20, 0], [72, 12], [20, 12]] as const) for (let k = 0; k < 150; k++) {
    const c = cells[Math.floor(rnd() * cells.length)]!, L = new ArmLocomotion(w), hands: [HandInput, HandInput] = [hand(-1), hand(1)]; L.teleport(new Vector3(c.x, c.y + 0.7, c.z), 0, local);
    for (let t = 0; t < hz * 2; t++) { if (kick && t % hz === 1) L.velocity.set((rnd() - 0.5) * 2 * kick, rnd() * 5, (rnd() - 0.5) * 2 * kick); L.step(1 / hz, local, hands); }
    L.toWorld(local, h); assert.ok(h.y > d.bottom && (kick || h.y > c.y + 0.2), `${name} at ${hz} Hz: from ${c.toArray()} to ${h.toArray()}`);
  }
});
