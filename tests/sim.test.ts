import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { Vector3 } from 'three';
import { LevelData } from '../shared/level/format.ts';
import { Bin, Flag, MAX_PLAYERS, POSE_BYTES, PROTOCOL, newPose, readMon, readPose, writeMon, writePose, type C2S, type MapId, type PlaceId, type Profile, type S2C, type V3 } from '../shared/net/protocol.ts';
import { FURS, furColor, furDigits, nearestDigits, typedFur } from '../shared/sim/catalog.ts';
import { cleanName, Hub, newProfile, type Player, type ReportRecord } from '../shared/sim/hub.ts';
import { Bather, Hark, Lank, MS, type MonWorld, type Prey } from '../shared/sim/monsters.ts';
import { LevelSim, rng } from '../shared/sim/nav.ts';

const cache = new Map<string, LevelSim>();
function level(n: PlaceId): LevelSim { let l = cache.get(n); if (!l) { const b = readFileSync(new URL(`../client/public/assets/levels/${n}.lvl`, import.meta.url)); l = new LevelSim(new LevelData(b.buffer.slice(b.byteOffset, b.byteOffset + b.length) as ArrayBuffer)); cache.set(n, l); } return l; }

class World {
  now = 1000; reports: ReportRecord[] = []; profiles = new Map<string, Profile>();
  hub = new Hub({ level: (n) => Promise.resolve(level(n)), now: () => this.now, store: { load: (t, name) => { let p = this.profiles.get(t); if (!p) this.profiles.set(t, (p = newProfile('id' + this.profiles.size, name))); return p; }, save: () => {}, report: (r) => void this.reports.push(r) } });
  async run(s: number, each?: () => void): Promise<void> { let k = 0; for (let t = 0; t < s; t += 1 / 24) { this.now += 1000 / 24; each?.(); this.hub.tick(1 / 24); if (++k % 8 === 0) await new Promise((r) => setImmediate(r)); } await new Promise((r) => setImmediate(r)); }
  bot(name: string): Bot { return new Bot(this, name); }
}
class Bot {
  got: S2C[] = []; bins: ArrayBuffer[] = []; h: ReturnType<Hub['connect']>; w: World; at = new Vector3(); look = new Vector3(0, 0, -1);
  constructor(w: World, name: string) { this.w = w; this.h = w.hub.connect({ send: (m) => { this.got.push(JSON.parse(JSON.stringify(m)) as S2C); if (m.t === 'goto' || m.t === 'joined') this.say({ t: 'loaded', place: m.place }); }, bin: (b) => { this.bins.push(b); if (this.bins.length > 40) this.bins.shift(); }, close: () => {} }); this.say({ t: 'hello', v: PROTOCOL, token: `token-${name}-0123456789`, name }); this.name = this.last('welcome').profile.name; }
  say(m: C2S): void { this.h.message(m); }
  last<T extends S2C['t']>(t: T): Extract<S2C, { t: T }> { const m = this.got.findLast((q) => q.t === t); assert.ok(m, `no ${t} received`); return m as Extract<S2C, { t: T }>; }
  all<T extends S2C['t']>(t: T): Extract<S2C, { t: T }>[] { return this.got.filter((q) => q.t === t) as Extract<S2C, { t: T }>[]; }
  get p(): Player { return [...this.w.hub.players].find((q) => q.profile.name === this.name)!; }
  name = '';
  get pid(): number { return this.last('joined').pid; }
  /** Appear somewhere, skipping the speed check. */
  warp(x: number, y: number, z: number): void { this.p.resetMotion(); this.at.set(x, y, z); this.pose(); }
  pose(o: { voice?: number; flags?: number } = {}): void { const n = newPose(); n.head = [this.at.x, this.at.y, this.at.z]; n.lp = [this.at.x - 0.1, this.at.y, this.at.z]; n.rp = [this.at.x + 0.1, this.at.y, this.at.z]; const y = Math.atan2(-this.look.x, -this.look.z); n.hq = [0, Math.sin(y / 2), 0, Math.cos(y / 2)]; n.voice = o.voice ?? 0; n.flags = o.flags ?? 0; const d = new DataView(new ArrayBuffer(1 + POSE_BYTES)); d.setUint8(0, Bin.Pose); writePose(d, 1, n); this.h.binary(d.buffer); }
}
async function lobby(n: number): Promise<{ w: World; b: Bot[] }> { const w = new World(), b = [w.bot('Ada')]; b[0]!.say({ t: 'create', public: true }); const code = b[0]!.last('joined').room.code; for (let i = 1; i < n; i++) { const q = w.bot('Bot' + i); q.say({ t: 'join', code }); b.push(q); } await w.run(0.1); return { w, b }; }
async function game(map: MapId, n: number, difficulty = 0): Promise<{ w: World; b: Bot[] }> { const { w, b } = await lobby(n); b[0]!.say({ t: 'map', map, difficulty }); for (const q of b) q.say({ t: 'ready', on: true }); b[0]!.say({ t: 'start' }); await w.run(5.5); assert.equal(b[0]!.last('goto').place, map); assert.ok(b[0]!.last('game')); return { w, b }; }

test('poses and monsters survive the wire', () => {
  const p = newPose(); p.head = [12.344, -1.2, 60.02]; p.hq = [0.1825742, -0.3651484, 0.5477226, 0.7302967]; p.lp = [12.1, -1.5, 59.6]; p.lq = [0, 0.7071068, 0, -0.7071068]; p.curl = [0, 0.5, 1, 0.25]; p.voice = 0.6; p.vel = [-6.5, 2, 0.1]; p.flags = Flag.Torch | Flag.TouchL; p.t = 65535;
  const d = new DataView(new ArrayBuffer(64)); writePose(d, 3, p); const q = readPose(d, 3, newPose());
  for (let i = 0; i < 3; i++) { assert.ok(Math.abs(p.head[i]! - q.head[i]!) < 0.0011); assert.ok(Math.abs(p.lp[i]! - q.lp[i]!) < 0.0015); assert.ok(Math.abs(p.vel[i]! - q.vel[i]!) < 0.001); }
  const dot = (a: number[], b: number[]): number => Math.abs(a.reduce((s, x, i) => s + x * b[i]!, 0)); assert.ok(dot(p.hq, q.hq) > 0.99999); assert.ok(dot(p.lq, q.lq) > 0.99999); assert.equal(q.flags, p.flags); assert.equal(q.t, p.t);
  writeMon(d, 0, { id: 2, kind: 1, state: 6, target: 12, pose: 3, pos: [1, 2, 3], yaw: -3.1, speed: 6.25, look: [4, 5, 6] }); const m = readMon(d, 0); assert.deepEqual([m.id, m.kind, m.state, m.target, m.pose, m.pos, m.look, m.speed], [2, 1, 6, 12, 3, [1, 2, 3], [4, 5, 6], 6.25]); assert.ok(Math.abs(m.yaw + 3.1) < 1e-3);
});

test('a lobby holds twelve, turns away the thirteenth and shows everyone on the board', async () => {
  const { w, b } = await lobby(MAX_PLAYERS); assert.equal(b[0]!.last('players').players.length, 12); assert.equal(new Set(b[0]!.last('players').players.map((p) => p.pid)).size, 12); const x = w.bot('Late'); x.say({ t: 'join', code: b[0]!.last('joined').room.code }); assert.match(x.last('error').msg, /full/);
  x.say({ t: 'quick' }); assert.notEqual(x.last('joined').room.code, b[0]!.last('joined').room.code); b[3]!.h.closed(); await w.run(0.1); assert.equal(b[0]!.last('players').players.length, 11);
});

test('snapshots carry every other player at tick rate', async () => {
  const { w, b } = await lobby(12); b.forEach((q, i) => q.warp(18 + i, 0.6, 33)); await w.run(1, () => b.forEach((q) => q.pose())); const d = new DataView(b[0]!.bins.at(-1)!); assert.equal(d.getUint8(0), Bin.Snapshot); assert.equal(d.getUint8(5), 12); assert.ok(d.byteLength < 620, `${d.byteLength} bytes`);
});

test('leader controls: only the host starts, kicks and picks the map', async () => {
  const { w, b } = await lobby(3); b[1]!.say({ t: 'start' }); await w.run(0.2); assert.equal(b[0]!.last('room').room.phase, 'lobby'); b[1]!.say({ t: 'map', map: 'baths', difficulty: 2 }); await w.run(0.1); assert.equal(b[0]!.last('room').room.map, 'yellow');
  b[0]!.say({ t: 'kick', pid: b[2]!.pid }); await w.run(0.1); assert.match(b[2]!.last('left').why, /removed/); assert.equal(b[0]!.last('players').players.length, 2); const code = b[0]!.last('joined').room.code; b[2]!.say({ t: 'join', code }); assert.match(b[2]!.last('error').msg, /removed/); b[0]!.h.closed(); await w.run(0.1); assert.equal(b[1]!.last('room').room.hostPid, b[1]!.pid);
});

test('parties travel together and invitations work', async () => {
  const { w, b } = await lobby(3); b[0]!.say({ t: 'party.invite', pid: b[1]!.pid }); const inv = b[1]!.last('invited'); b[1]!.say({ t: 'party.join', code: inv.code }); assert.equal(b[0]!.last('party').members.length, 2); b[0]!.say({ t: 'create', public: false }); await w.run(0.1); assert.equal(b[1]!.last('joined').room.code, b[0]!.last('joined').room.code); assert.equal(b[2]!.last('players').players.length, 1);
});

test('reports are stored once per target, mute the player, and are rate limited', async () => {
  const { w, b } = await lobby(4); b[1]!.say({ t: 'report', pid: b[2]!.pid, reason: 'voice' }); b[1]!.say({ t: 'report', pid: b[2]!.pid, reason: 'voice' }); b[1]!.say({ t: 'report', pid: b[1]!.pid, reason: 'other' }); b[1]!.say({ t: 'report', pid: b[2]!.pid, reason: 'nonsense' as 'other' }); assert.equal(w.reports.length, 1); assert.equal(w.reports[0]!.reason, 'voice'); assert.ok(b[1]!.last('reported')); assert.ok(b[1]!.p.mutes.has(b[2]!.p.profile.id));
  assert.ok(!b[2]!.p.silenced); b[0]!.say({ t: 'report', pid: b[2]!.pid, reason: 'voice' }); b[3]!.say({ t: 'report', pid: b[2]!.pid, reason: 'voice' }); assert.ok(b[2]!.p.silenced);
});

test('voice reaches only people within earshot who have not muted the speaker', async () => {
  const { w, b } = await lobby(4); b[0]!.warp(20, 0.6, 33); b[1]!.warp(22, 0.6, 33); b[2]!.warp(23, 0.6, 3); b[3]!.warp(21, 0.6, 33); b[3]!.say({ t: 'mute', pid: b[0]!.pid, on: true }); await w.run(0.05); const v = new Uint8Array(60); v[0] = Bin.VoiceUp; for (const q of b) q.bins.length = 0; b[0]!.h.binary(v.buffer); const heard = (q: Bot): boolean => q.bins.some((x) => new Uint8Array(x)[0] === Bin.VoiceDown); assert.deepEqual(b.map(heard), [false, true, false, false]);
});

test('the shop charges, gates by level and only equips what is owned', async () => {
  const { b } = await lobby(1), q = b[0]!; q.say({ t: 'buy', id: 'cap' }); assert.equal(q.last('profile').profile.coins, 40); assert.equal(q.last('profile').profile.look.hat, 'cap'); q.say({ t: 'buy', id: 'crown' }); assert.match(q.last('toast').msg, /level/); q.say({ t: 'buy', id: 'specs' }); assert.match(q.last('toast').msg, /amber/); q.say({ t: 'equip', slot: 'hat', id: 'crown' }); assert.equal(q.last('profile').profile.look.hat, ''); q.say({ t: 'equip', slot: 'hat', id: 'cap' }); assert.equal(q.last('profile').profile.look.hat, 'cap');
});

test('teleporting and speeding are refused', async () => {
  const { w, b } = await lobby(1), q = b[0]!; q.warp(20, 0.6, 33); await w.run(0.5, () => q.pose()); q.at.set(40, 0.6, 14); await w.run(1, () => q.pose()); assert.ok(q.p.pose.head[0] < 21, 'the jump was not accepted'); assert.equal(q.last('tp').why, 'sync'); q.at.set(20, 0.6, 33); await w.run(1.0, () => { q.at.x += 5 / 24; q.pose(); }); assert.ok(q.p.pose.head[0] > 24, 'normal movement is fine');
});

test('falling out of the world puts you back on your last solid footing', async () => {
  const { w, b } = await lobby(1), q = b[0]!; q.warp(20, 0.6, 33); await w.run(0.5, () => q.pose()); await w.run(3, () => { q.at.y -= 0.3; q.pose(); }); const tp = q.last('tp'); assert.equal(tp.why, 'sync'); assert.ok(Math.hypot(tp.pos[0] - 20, tp.pos[1] - 0.6, tp.pos[2] - 33) < 0.4, `put back at ${tp.pos}`);
  q.at.set(...(tp.pos as [number, number, number])); await w.run(0.5, () => q.pose()); assert.ok(q.p.pose.head[1] > 0.3, 'and play goes on from there');
});

test('names are cleaned', () => { assert.equal(cleanName('  Koko  <b> '), 'Koko b'); assert.match(cleanName(''), /^Ape\d+/); assert.match(cleanName('F u c k'), /^Ape\d+/); assert.equal(cleanName('x'.repeat(50)).length, 16); });

test('a typed code joins the lobby using it, or opens a private one with that code', async () => {
  const w = new World(), a = w.bot('Ada'), c = w.bot('Bo'); a.say({ t: 'join', code: ' monke-7 ', open: true }); assert.equal(a.last('joined').room.code, 'MONKE7'); assert.equal(a.last('joined').room.public, false); c.say({ t: 'join', code: 'MONKE7', open: true }); assert.equal(c.last('joined').room.code, 'MONKE7'); await w.run(0.1); assert.equal(a.last('players').players.length, 2);
  for (const code of ['AB', 'FUCK', '!!']) { c.say({ t: 'join', code, open: true }); assert.equal(c.last('error').code, 'join'); assert.equal(c.p.room!.code, 'MONKE7', 'still in the lobby'); } c.say({ t: 'join', code: 'NOPE' }); assert.equal(c.last('error').code, 'join'); assert.equal(c.p.room!.code, 'MONKE7');
});

test('typed colours are kept, shown to everyone and never out of range', async () => {
  const { w, b } = await lobby(2); b[0]!.say({ t: 'equip', slot: 'fur', id: typedFur(9, 0, 4) }); await w.run(0.1); assert.equal(b[1]!.last('players').players.find((p) => p.pid === b[0]!.pid)!.look.fur, 1904); for (const id of [999, 2000, -4, 1e9, NaN]) { b[0]!.say({ t: 'equip', slot: 'fur', id }); assert.equal(b[0]!.last('profile').profile.look.fur, 0); }
  for (let i = 0; i < 1000; i++) { const d = furDigits(1000 + i)!; assert.equal(typedFur(...d), 1000 + i); assert.deepEqual(nearestDigits(1000 + i), d); assert.ok(furColor(1000 + i).every((v) => v > 0 && v < 1)); } assert.equal(furDigits(3), null); assert.deepEqual(furColor(3), FURS[3]!.color);
});

// ---- full playthroughs -----------------------------------------------------------------------------------------
const need = { yellow: 'fuse', pipes: 'canister', baths: 'idol' } as const;
for (const map of ['yellow', 'pipes', 'baths'] as const) test(`${map}: a group can finish every objective and come home richer`, async () => {
  const { w, b } = await game(map, 3); const G = b[0]!.p.room!.game!; b.forEach((q) => { q.p.room!.game!.monsters.length = 0; }); G.monsters.splice(0); Object.defineProperty(G, 'spawnMonsters', { value: () => {} }); const a = b[0]!, c = b[1]!; const go = (q: Bot, e: { pos: V3 }): void => q.warp(e.pos[0], e.pos[1] + 0.15, e.pos[2]); const ent = (id: string) => G.ents.get(id)!;
  go(a, ent('shard:0')); a.say({ t: 'use', id: 'shard:0' }); assert.equal(ent('shard:0').state, 1); const tape = [...G.ents.keys()].find((k) => k.startsWith('tape:'))!; go(c, ent(tape)); c.say({ t: 'use', id: tape });
  const carry = async (): Promise<void> => { let s = 0; for (const i of G.items.filter((x) => x.kind === need[map])) { go(a, i); a.say({ t: 'grab', id: i.id, hand: 1 }); assert.equal(i.state, 'held'); const t = map === 'yellow' ? ent('breaker') : ent('socket:' + s++); go(a, t); a.say({ t: 'drop', id: i.id, pos: t.pos, vel: [0, 0, 0] }); assert.equal(i.state, 'used'); await w.run(0.5); } };
  if (map === 'yellow') { await carry(); a.say({ t: 'use', id: 'breaker' }); for (let i = 0; i < 4; i++) { const d = ent('digit:' + i), f = new Vector3(-Math.sin(d.yaw), 0, -Math.cos(d.yaw)); void f; let ok = false; for (const s of [1, -1]) for (const [dx, dz] of [[1, 0], [0, 1]] as const) if (!ok) { a.warp(d.pos[0] + dx * s, d.pos[1], d.pos[2] + dz * s); await w.run(0.1); ok = d.state === 1; } assert.ok(ok, `digit ${i} can be read`); } go(a, ent('keypad')); for (const k of [0, 0, 0, 0]) a.say({ t: 'use', id: 'keypad', v: k }); await w.run(1.5); assert.equal(ent('keypad').state, 0, 'a wrong code resets'); for (let i = 0; i < 4; i++) a.say({ t: 'use', id: 'keypad', v: Number(ent('digit:' + i).data!['v']) }); assert.equal(ent('keypad').state, 2); }
  if (map === 'pipes') { const order = ent('board').data!['order'] as number[], valves = [0, 1, 2, 3].map((i) => ent('valve:' + i)); const spin = async (col: number): Promise<void> => { const v = valves.find((x) => x.data!['color'] === col)!; go(a, v); for (let i = 0; i < 10; i++) { a.say({ t: 'use', id: v.id, v: 0.12 }); await w.run(0.1); } }; await spin(order[1]!); assert.ok(valves.every((v) => v.state === 0), 'wrong valve resets'); for (const o of order) await spin(o); assert.ok(valves.every((v) => v.state === 1)); assert.equal(ent('steam:0').state, 0); await carry(); go(a, ent('lever:0')); a.say({ t: 'use', id: 'lever:0' }); await w.run(4); assert.equal(ent('lever:0').state, 0, 'one lever slips back'); a.say({ t: 'use', id: 'lever:0' }); go(c, ent('lever:1')); c.say({ t: 'use', id: 'lever:1' }); }
  if (map === 'baths') { await carry(); for (let r = 0; r < 3; r++) { a.got.length = 0; await w.run(8); const tones = a.all('fx').filter((x) => x.k === 'tone').map((x) => x.n!); assert.ok(tones.length >= 3, 'the floor plays a phrase'); if (r === 0) { go(a, ent('pad:' + ((tones[0]! + 1) % 4))); a.say({ t: 'use', id: 'pad:' + ((tones[0]! + 1) % 4) }); a.got.length = 0; await w.run(8); tones.splice(0, 99, ...a.all('fx').filter((x) => x.k === 'tone').map((x) => x.n!)); } for (const k of tones) { go(a, ent('pad:' + k)); a.say({ t: 'use', id: 'pad:' + k }); } } }
  await w.run(66); assert.equal(ent('exit').state, 1, 'the lift came'); const e = ent('exit'); b.forEach((q, i) => q.warp(e.pos[0] + i * 0.3, e.pos[1] + 0.6, e.pos[2])); await w.run(4); const r = a.last('results'); assert.ok(r.win); assert.equal(r.rows.filter((x) => x.escaped).length, 3); assert.equal(a.last('profile').profile.stats.escapes, 1); assert.ok(a.last('profile').profile.coins > 120); assert.equal(a.last('profile').profile.tapes.length, 1); await w.run(15); assert.equal(a.last('goto').place, 'lobby'); assert.equal(a.last('room').room.phase, 'lobby');
});

test('caught players wait in the cage until a friend opens it, and a slap frees someone being held', async () => {
  const { w, b } = await game('yellow', 3), G = b[0]!.p.room!.game!; await w.run(16, () => b.forEach((q) => q.pose())); const m = G.monsters[0]!; assert.ok(m); const [x, , z] = [m.pos.x, 0, m.pos.z]; b[0]!.warp(x + 0.3, m.pos.y + 0.6, z); await w.run(0.2); m.victim = 0; m.state = MS.Roam; (m as unknown as { seize(p: Prey): void }).seize(G.players.get(b[0]!.pid)!.prey); assert.equal(G.players.get(b[0]!.pid)!.status, 'held'); b[1]!.warp(m.pos.x + 0.5, m.pos.y + 0.8, m.pos.z); b[1]!.say({ t: 'hit', mon: 0, speed: 4 }); assert.equal(G.players.get(b[0]!.pid)!.status, 'alive'); assert.equal(m.state, MS.Stunned);
  (m as unknown as { seize(p: Prey): void }).seize(G.players.get(b[0]!.pid)!.prey); await w.run(3); assert.equal(G.players.get(b[0]!.pid)!.status, 'caught'); assert.equal(b[0]!.last('tp').why, 'caged'); const c = G.ents.get('cage')!; b[2]!.warp(c.pos[0], 0.7, c.pos[2]); b[2]!.say({ t: 'use', id: 'cage' }); assert.equal(G.players.get(b[0]!.pid)!.status, 'alive'); assert.equal(b[0]!.last('freed').by, b[2]!.pid);
});

// ---- monster behaviour -----------------------------------------------------------------------------------------
function arena(map: MapId, prey: Prey[], lit = 1): MonWorld & { log: string[]; caught: number[] } { const r = rng(7); return { sim: level(map), time: 0, rand: r, prey, difficulty: 1, lit: () => lit, log: [], caught: [], fx(k) { this.log.push(k); }, grab(_m, pid) { this.caught.push(pid); prey.find((p) => p.pid === pid)!.free = false; }, steamNear: () => false }; }
const prey = (pid: number, p: Vector3): Prey => ({ pid, head: p.clone().setY(p.y + 0.6), fwd: new Vector3(0, 0, -1), vel: new Vector3(), free: true, voice: 0, torch: true, seenBy: 0, zone: 1, lastMoved: 0 });
const sim = (w: MonWorld, m: { tick(dt: number): void }, s: number, until?: () => boolean): number => { let t = 0; while (t < s && !until?.()) { w.time += 1 / 24; t += 1 / 24; m.tick(1 / 24); } return t; };

test('the Lank finds, stalks and eventually catches a careless player, on walkable ground all the way', () => {
  const l = level('yellow'), r = rng(3), at = l.spot(r, null, 0, 0)!, from = l.spot(r, at, 14, 22)!, p = prey(1, at), w = arena('yellow', [p]), m = new Lank(0, w, from); m.hear({ pos: at.clone(), loud: 1.2, at: 0, pid: 1, kind: 'machine' }); let off = 0, far = 0; const last = m.pos.clone(); sim(w, m, 150, () => { if (l.nearest(m.pos.x, m.pos.z, 0.8) < 0) off++; far = Math.max(far, last.distanceTo(m.pos)); last.copy(m.pos); return w.caught.length > 0; }); assert.deepEqual(w.caught, [1]); assert.equal(off, 0); assert.ok(far < 0.4, `largest step ${far.toFixed(2)} m`);
});
test('the Lank backs off when stared at instead of charging the first time', () => {
  const l = level('yellow'); let withdrew = 0, charged = 0; for (let s = 1; s <= 8; s++) { const r = rng(s), at = l.spot(r, null, 0, 0)!, from = l.spot(r, at, 9, 16, (q) => l.los(new Vector3(q.x, q.y + 2, q.z), new Vector3(at.x, at.y + 0.6, at.z)), 400); if (!from) continue; const p = prey(1, at), w = arena('yellow', [p]), m = new Lank(0, w, from); w.difficulty = 0; m.yaw = Math.atan2(-(at.x - from.x), -(at.z - from.z)); sim(w, m, 12, () => { p.fwd.set(m.pos.x - p.head.x, m.pos.y + 1.6 - p.head.y, m.pos.z - p.head.z).normalize(); return w.log.includes('withdraw') || w.log.includes('charge'); }); if (w.log.includes('withdraw')) withdrew++; else if (w.log.includes('charge')) charged++; } assert.ok(withdrew > charged, `withdrew ${withdrew}, charged ${charged}`);
});
test('the Hark ignores silence, investigates noise, and gets bored of the same decoy', () => {
  const l = level('pipes'), r = rng(5); let from = new Vector3(), quiet: Vector3 | null = null, noisy: Vector3 | null = null; for (let i = 0; i < 40 && !(quiet && noisy); i++) { from = l.spot(r, null, 0, 0)!; quiet = l.spot(r, from, 4, 9); noisy = l.spot(r, from, 6, 11); } assert.ok(quiet && noisy); const p = prey(1, quiet), w = arena('pipes', [p]), m = new Hark(0, w, from); sim(w, m, 1); assert.ok(m.state !== MS.Chase); m.hear({ pos: noisy.clone(), loud: 0.9, at: 0, pid: 2, kind: 'slap' }); assert.equal(m.state, MS.Chase); const d0 = m.pos.distanceTo(noisy); sim(w, m, 6, () => m.pos.distanceTo(noisy) < 1); assert.ok(m.pos.distanceTo(noisy) < d0 - 3, 'it went to the sound');
  const bored = new Hark(1, w, noisy); let reacted = 0; for (let i = 0; i < 6; i++) { bored.state = MS.Roam; bored.hear({ pos: quiet.clone(), loud: 0.9, at: w.time, pid: 0, kind: 'item' }); if (bored.state !== MS.Roam) reacted++; } assert.ok(reacted >= 1 && reacted <= 3, `reacted ${reacted} of 6`);
});
test('the Bather stands still while watched, including by a second player, and closes in when nobody looks', () => {
  const l = level('baths'), r = rng(9); let from: Vector3 | null = null, at = new Vector3(); for (let i = 0; i < 50 && !from; i++) { at = l.spot(r, null, 0, 0)!; from = l.spot(r, at, 6, 11, (q) => l.los(new Vector3(q.x, q.y + 1.5, q.z), new Vector3(at.x, at.y + 0.6, at.z)), 80); } assert.ok(from); const a = prey(1, at), c = prey(2, at), w = arena('baths', [a, c]), m = new Bather(0, w, from); const stare = (p: Prey): void => void p.fwd.set(m.pos.x - p.head.x, m.pos.y + 1.2 - p.head.y, m.pos.z - p.head.z).normalize(); const away = (p: Prey): void => { stare(p); p.fwd.negate(); };
  stare(a); away(c); sim(w, m, 5); assert.ok(m.pos.distanceTo(from) < 1e-6, 'one watcher is enough'); away(a); const t = sim(w, m, 12, () => { away(a); away(c); return w.caught.length > 0; }); assert.equal(w.caught.length, 1); assert.ok(t > 0.8, `caught after ${t.toFixed(1)} s`);
});

test('a latecomer can follow a running expedition, and stepping out does not wipe strikes', async () => {
  const { w, b } = await game('yellow', 2); const late = w.bot('Late'); late.name = 'Late'; late.say({ t: 'join', code: b[0]!.last('joined').room.code }); await w.run(0.5); assert.equal(late.last('room').room.phase, 'game'); assert.equal(late.all('goto').length, 0);
  late.say({ t: 'follow' }); await w.run(0.5); assert.equal(late.last('goto').place, 'yellow'); assert.equal(late.last('game').game.map, 'yellow'); const room = late.p.room!, g = room.game!; assert.equal(g.players.get(late.p.pid)?.status, 'alive'); assert.equal(late.last('players').players.find((q) => q.pid === late.p.pid)?.status, 'alive');
  g.players.get(late.p.pid)!.strikes = 2; late.say({ t: 'back' }); await w.run(0.3); assert.equal(late.p.place, 'lobby'); assert.equal(g.players.has(late.p.pid), false); late.say({ t: 'follow' }); await w.run(0.3); assert.equal(g.players.get(late.p.pid)?.strikes, 2);
  assert.equal(late.p.profile.stats.games, 1);
});

test('a dropped player keeps their seat, place and party, and nothing hunts them meanwhile', async () => {
  const { w, b } = await game('yellow', 2); const [ada, bo] = [b[0]!, b[1]!], room = ada.p.room!, g = room.game!, pid = bo.p.pid, id = bo.p.profile.id, token = [...w.profiles].find(([, q]) => q.id === id)![0];
  ada.say({ t: 'party.invite', pid }); bo.say({ t: 'party.join', code: bo.last('invited').code }); const sp = level('yellow').data.head.markers['spawn']![0]!.pos; bo.warp(sp[0], sp[1] + 0.5, sp[2]); bo.look.set(1, 0, 0); bo.pose(); const at = bo.p.pose.head.slice(); g.players.get(pid)!.strikes = 1;
  bo.h.closed(false); await w.run(5); assert.equal(room.players.size, 2); assert.equal(ada.last('players').players.find((q) => q.pid === pid)?.status, 'away'); assert.equal(g.players.get(pid)?.prey.free, false);
  const got: S2C[] = []; const h = w.hub.connect({ send: (m) => got.push(m), bin: () => {}, close: () => {} }); h.message({ t: 'hello', v: PROTOCOL, token, name: 'Bot1', again: true }); const wel = got.find((m) => m.t === 'welcome'), joined = got.find((m) => m.t === 'joined'); assert.ok(wel?.t === 'welcome' && wel.resumed); assert.ok(joined?.t === 'joined' && joined.pid === pid && joined.place === 'yellow');
  h.message({ t: 'loaded', place: 'yellow' }); const tp = got.find((m) => m.t === 'tp'); assert.ok(tp?.t === 'tp'); for (let i = 0; i < 3; i++) assert.ok(Math.abs(tp.pos[i]! - at[i]!) < 0.05); assert.ok(Math.abs(tp.yaw + Math.PI / 2) < 0.02); assert.ok(got.some((m) => m.t === 'game')); await w.run(0.5); assert.equal(got.filter((m) => m.t === 'tp').length, 1); assert.equal(g.players.get(pid)?.strikes, 1); assert.equal(ada.last('players').players.find((q) => q.pid === pid)?.status, 'alive'); assert.equal(ada.last('party').members.length, 2);
  bo.h.closed(false); await w.run(1); assert.equal(room.players.size, 2, 'the old socket closing late changes nothing');
  h.closed(false); await w.run(62); assert.equal(room.players.has(pid), false); assert.equal(ada.last('party').members.length, 1);
});

test('losing the connection alone does not end a solo expedition', async () => {
  const { w, b } = await game('yellow', 1); const room = b[0]!.p.room!; b[0]!.h.closed(false); await w.run(20); assert.equal(room.phase, 'game'); await w.run(45); assert.equal(room.players.size, 0);
});
