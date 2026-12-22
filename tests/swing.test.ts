import assert from 'node:assert/strict';
import { test } from 'node:test';
import { Vector3 } from 'three';
import { Swing } from '../shared/physics/swing.ts';

const run = (rate: number, late: number): Vector3 => { const s = new Swing(), p = new Vector3(); let t = 0; for (; t < 0.5; t += 1 / rate) { if (t > 0.2) p.x += 6 / rate; s.add(p, t); } for (const e = t + late; t < e; t += 1 / rate) s.add(p, t); return s.release(t, new Vector3()); };
test('a throw keeps its speed at any frame rate, even when the fingers open late', () => { for (const rate of [36, 72, 90, 120]) for (const late of [0, 0.03, 0.08]) assert.ok(Math.abs(run(rate, late).x - 6) < 0.4, `${rate} Hz, ${late} s late: ${run(rate, late).x}`); });
test('a hand that has come to rest lets go without a throw', () => assert.ok(run(72, 0.3).length() < 0.01));
