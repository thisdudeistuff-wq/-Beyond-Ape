/**
 * Fill a lobby with simulated players that speak the real protocol. Useful for load tests and for trying the game alone.
 *   node tools/bots.ts [--code ABCD] [--n 11] [--url ws://localhost:8080/ws] [--secs 60] [--talk 1] [--start yellow] [--wait] [--hard 0..2] [--ready]
 * Bots walk the level's navigation grid at a believable pace, swing their arms, look around, chat and go where the group goes.
 */
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import WebSocket from 'ws';
import { Vector3 } from 'three';
import { LevelData } from '../shared/level/format.ts';
import { Bin, Flag, newPose, POSE_BYTES, POSE_HZ, PROTOCOL, writePose, type MapId, type PlaceId, type S2C } from '../shared/net/protocol.ts';
import { LevelSim } from '../shared/sim/nav.ts';

const arg = (k: string, d: string): string => { const i = process.argv.indexOf('--' + k); return i < 0 ? d : (process.argv[i + 1]?.startsWith('--') ?? true) ? '1' : process.argv[i + 1]!; };
const URL_ = arg('url', 'ws://localhost:8080/ws'), N = Number(arg('n', '11')), SECS = Number(arg('secs', '60')), TALK = Number(arg('talk', '1')), START = arg('start', '') as MapId | '', READY = arg('ready', '') !== '' || START !== '';
/** --wait: hold the start until somebody who is not a bot has joined. */
const WAIT = arg('wait', '') !== '';
const NAMES = ['Mango', 'Pip', 'Doctor Vine', 'Kestrel', 'Bongo', 'Sable', 'Tuck', 'Marrow', 'Ollie', 'Quill', 'Juniper', 'Fig'];
const sims = new Map<PlaceId, LevelSim>(), sim = (n: PlaceId): LevelSim => { let s = sims.get(n); if (!s) { const b = readFileSync(join(import.meta.dirname, `../client/public/assets/levels/${n}.lvl`)); sims.set(n, (s = new LevelSim(new LevelData(b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength) as ArrayBuffer)))); } return s; };
const stats = { bytes: 0, snaps: 0, voice: 0, tp: 0, errors: [] as string[], rtt: [] as number[], places: new Map<number, string>(), closed: 0 };
let code = arg('code', '');

class Bot {
  readonly ws: WebSocket; readonly i: number; pid = 0; place: PlaceId = 'lobby'; loaded = false; private readonly pos = new Vector3(); private path: Vector3[] = []; private yaw = 0; private phase = Math.random(); private wait = 0; private look = 0; private readonly p = newPose(); private readonly buf = new ArrayBuffer(1 + POSE_BYTES); private last = performance.now(); private seq = 0; private phaseV = 0; status = 'lobby'; private begun = false;
  constructor(i: number) {
    this.i = i; this.ws = new WebSocket(URL_); this.ws.binaryType = 'arraybuffer'; this.ws.on('open', () => this.send({ t: 'hello', v: PROTOCOL, token: `bot-token-number-${i}-aaaaaaaa`, name: NAMES[i % NAMES.length]! })); this.ws.on('close', () => stats.closed++); this.ws.on('error', (e) => stats.errors.push(String(e)));
    this.ws.on('message', (d: ArrayBuffer | Buffer, bin: boolean) => { if (bin) { const b = d as ArrayBuffer; stats.bytes += b.byteLength; const k = new Uint8Array(b)[0]; if (k === Bin.Snapshot) stats.snaps++; else if (k === Bin.VoiceDown) stats.voice++; } else { const s = d instanceof ArrayBuffer ? Buffer.from(d).toString() : String(d); stats.bytes += s.length; this.on(JSON.parse(s) as S2C); } });
  }
  send(m: object): void { if (this.ws.readyState === 1) this.ws.send(JSON.stringify(m)); }
  private on(m: S2C): void {
    switch (m.t) {
      case 'welcome': if (code) this.send({ t: 'join', code }); else this.send({ t: 'create', public: true }); break;
      case 'joined': this.pid = m.pid; if (!code) { code = m.room.code; console.log('lobby', code); for (let i = 1; i < N; i++) setTimeout(() => bots.push(new Bot(i)), i * 60); } this.enter('lobby', m.spawn); setInterval(() => this.send({ t: 'ping', at: Date.now(), rtt: 0 }), 2000); this.send({ t: 'equip', slot: 'fur', id: this.i % 8 }); if (READY) setTimeout(() => this.send({ t: 'ready', on: true }), 1500 + this.i * 50); if (START && this.i === 0) { setTimeout(() => this.send({ t: 'map', map: START, difficulty: Number(arg('hard', '1')) }), 1200); if (!WAIT) setTimeout(() => this.send({ t: 'start' }), 3500); } break;
      case 'goto': this.enter(m.place, m.spawn); break; case 'pong': stats.rtt.push(Date.now() - m.at); break; case 'tp': if (m.why === 'sync') stats.tp++; this.pos.set(m.pos[0], this.floor(m.pos[0], m.pos[2], m.pos[1]), m.pos[2]); this.path = []; break;
      case 'players': { if (WAIT && START && this.i === 0 && !this.begun && m.players.length > N) { this.begun = true; setTimeout(() => this.send({ t: 'start' }), 4000); } const me = m.players.find((q) => q.pid === this.pid); if (me) this.status = me.status; break; } case 'error': stats.errors.push(m.msg); break; default:
    }
  }
  private floor(x: number, z: number, y: number): number { const h = sim(this.place).data.navHeight(x, z); return Number.isFinite(h) ? h : y - 0.5; }
  private enter(place: PlaceId, k: number): void { this.loaded = false; this.place = place; const s = sim(place).data.head.markers['spawn']!, m = s[k % s.length]!; this.pos.set(m.pos[0], this.floor(m.pos[0], m.pos[2], 0.5), m.pos[2]); this.yaw = m.yaw; this.path = []; this.wait = 0.5 + Math.random(); setTimeout(() => { this.loaded = true; this.send({ t: 'loaded', place }); stats.places.set(this.pid, place); }, 700 + Math.random() * 600); }
  step(): void {
    const now = performance.now(), dt = Math.min(0.1, (now - this.last) / 1000); this.last = now; if (!this.loaded) return; const s = sim(this.place); this.phaseV += dt;
    if (this.wait > 0) this.wait -= dt; else if (!this.path.length) { for (let k = 0; k < 6 && !this.path.length; k++) { const a = Math.random() * 6.283, r = 2 + Math.random() * 8, x = this.pos.x + Math.cos(a) * r, z = this.pos.z + Math.sin(a) * r, h = s.data.navHeight(x, z); if (Number.isFinite(h) && Math.abs(h - this.pos.y) < 1.2) this.path = s.path(this.pos.x, this.pos.z, x, z) ?? []; } this.wait = this.path.length ? 0 : 1; if (this.path.length && Math.random() < 0.4) this.look = (Math.random() - 0.5) * 1.6; }
    let sp = 0; if (this.path.length && this.wait <= 0 && this.status !== 'caught') { const g = this.path[0]!, dx = g.x - this.pos.x, dz = g.z - this.pos.z, d = Math.hypot(dx, dz), v = 2.6; if (d < 0.15) { this.path.shift(); if (!this.path.length) this.wait = Math.random() * 3; } else { const k = Math.min(1, (v * dt) / d); this.pos.x += dx * k; this.pos.z += dz * k; this.pos.y += (this.floor(this.pos.x, this.pos.z, this.pos.y + 0.5) - this.pos.y) * Math.min(1, dt * 12); sp = v; const want = Math.atan2(-dx, -dz); this.yaw += Math.atan2(Math.sin(want - this.yaw), Math.cos(want - this.yaw)) * Math.min(1, dt * 6); } }
    this.phase = (this.phase + dt * (sp ? 1.7 : 0)) % 1; const p = this.p, c = Math.cos(this.yaw), n = Math.sin(this.yaw), bob = sp ? Math.sin(this.phase * 12.6) * 0.035 : Math.sin(now / 900 + this.i) * 0.008; p.head = [this.pos.x, this.pos.y + 0.55 + bob, this.pos.z]; const ly = this.yaw + this.look * (0.5 + 0.5 * Math.sin(now / 1400 + this.i)), pt = Math.sin(now / 1900 + this.i * 2) * 0.12; p.hq = [Math.sin(pt / 2) * Math.cos(ly / 2), Math.cos(pt / 2) * Math.sin(ly / 2), -Math.sin(pt / 2) * Math.sin(ly / 2), Math.cos(pt / 2) * Math.cos(ly / 2)];
    for (const i of [0, 1]) { const u = (this.phase + i * 0.5) % 1, st = u < 0.5, z = sp ? (st ? -0.32 + u * 0.8 : 0.08 - (u - 0.5) * 0.8) : -0.2, wave = !sp && i === 1 && this.i % 4 === 1, x = (i ? 1 : -1) * (wave ? 0.34 : 0.22), y = wave ? 0.72 + Math.sin(now / 130) * 0.06 : 0.03 + (sp && !st ? Math.sin((u - 0.5) * 6.28) * 0.16 : 0), h: [number, number, number] = [this.pos.x + x * c + z * n, this.pos.y + y, this.pos.z - x * n + z * c], a = wave ? 0.7 : 0, roll = (i ? 1 : -1) * (wave ? 0 : Math.PI / 4), q: [number, number, number, number] = [Math.sin(a) * Math.cos(this.yaw / 2), Math.sin(this.yaw / 2) * Math.cos(roll), 0, Math.cos(this.yaw / 2) * Math.cos(roll)]; if (!wave) { q[0] = Math.sin(this.yaw / 2) * Math.sin(roll); q[2] = Math.cos(this.yaw / 2) * Math.sin(roll); } const l = Math.hypot(...q); for (let k = 0; k < 4; k++) q[k]! /= l; if (i) { p.rp = h; p.rq = q; } else { p.lp = h; p.lq = q; } }
    const talking = this.i < TALK && Math.floor(this.phaseV / 2.4) % 2 === 0; p.vel = sp ? [-n * sp, 0, -c * sp] : [0, 0, 0]; p.voice = talking ? 0.4 + 0.3 * Math.sin(now / 60) : 0; p.flags = (this.place !== 'lobby' ? Flag.Torch : 0) | (talking ? Flag.Speaking : 0); p.t = now & 0xffff; const d = new DataView(this.buf); d.setUint8(0, Bin.Pose); writePose(d, 1, p); if (this.ws.readyState === 1) this.ws.send(this.buf.slice(0));
  }
  /** Something voice-shaped: a wobbling vowel, as ADPCM so no codec is needed here. */
  private readonly ad = { p: 0, i: 0 }; private tv = 0;
  talk(): void { if (!this.loaded || this.ws.readyState !== 1 || Math.floor(this.phaseV / 2.4) % 2) return; const x = new Float32Array(480); for (let k = 0; k < 480; k++) { this.tv += 1 / 24000; const f = 150 + 30 * Math.sin(this.tv * 5) + this.i * 14; let v = 0; for (let h = 1; h < 14; h++) v += (Math.sin(this.tv * 6.2832 * f * h) / h) * Math.exp(-(((f * h - 620) / 420) ** 2)); x[k] = v * 0.35 * (0.6 + 0.4 * Math.sin(this.tv * 22)); } const b = encode(x, this.ad), o = new Uint8Array(3 + b.length); o[0] = Bin.VoiceUp; o[1] = this.seq++ & 255; o[2] = 1; o.set(b, 3); this.ws.send(o); }
}
const { adpcmEncode: encode } = await import('../client/src/audio/adpcm.ts');
const bots: Bot[] = []; if (code) for (let i = 0; i < N; i++) setTimeout(() => bots.push(new Bot(i)), i * 60); else bots.push(new Bot(0));
setInterval(() => { for (const b of bots) b.step(); }, 1000 / POSE_HZ); setInterval(() => { for (let i = 0; i < Math.min(TALK, bots.length); i++) bots[i]!.talk(); }, 20);
setTimeout(() => { const r = stats.rtt.sort((a, b) => a - b); console.log(JSON.stringify({ bots: bots.length, connected: bots.filter((b) => b.ws.readyState === 1).length, kbpsDownPerBot: +((stats.bytes * 8) / 1000 / SECS / N).toFixed(1), snapshotsPerSecPerBot: +(stats.snaps / SECS / N).toFixed(1), voiceFrames: stats.voice, corrections: stats.tp, rttMedian: r[r.length >> 1], rttP95: r[Math.floor(r.length * 0.95)], errors: stats.errors.slice(0, 5), statuses: bots.map((b) => b.status).join() })); process.exit(0); }, SECS * 1000);
