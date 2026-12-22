import type { Vector3 } from 'three';
import { Bin, VOICE_FRAME_MS, VOICE_RATE } from '../../../shared/net/protocol.ts';
import { settings } from '../core/settings.ts';
import type { Mixer } from './mixer.ts';

const FRAME = (VOICE_RATE * VOICE_FRAME_MS) / 1000;
const WORKLET = `
class Cap extends AudioWorkletProcessor { constructor(){ super(); this.k = sampleRate / ${VOICE_RATE}; this.t = 0; this.last = 0; this.buf = new Float32Array(${FRAME}); this.n = 0; }
  process(i){ const x = i[0] && i[0][0]; if (!x) return true; for (let j = 0; j < x.length; j++) { while (this.t <= 1) { this.buf[this.n++] = this.last + (x[j] - this.last) * this.t; this.t += this.k; if (this.n === ${FRAME}) { this.port.postMessage(this.buf.slice()); this.n = 0; } } this.t -= 1; this.last = x[j]; } return true; } }
registerProcessor('cap', Cap);
class Jit extends AudioWorkletProcessor { constructor(){ super(); this.q = new Float32Array(${VOICE_RATE}); this.w = 0; this.r = 0; this.on = false; this.target = 0.06; this.rate = ${VOICE_RATE}; this.g = 0; this.port.onmessage = (e) => { const d = e.data; if (d.stop) { this.dead = true; return; } if (d.rate !== this.rate) { this.rate = d.rate; this.r = this.w; } const p = d.pcm, N = this.q.length; if (this.w - this.r > N * 0.6) this.r = this.w - this.rate * this.target; for (let i = 0; i < p.length; i++) this.q[(this.w + i) % N] = p[i]; this.w += p.length; }; }
  process(_, o){ const y = o[0][0], N = this.q.length; let have = (this.w - this.r) / this.rate; if (!this.on && have >= this.target) this.on = true; if (this.on && have < 0.004) { this.on = false; this.target = Math.min(0.16, this.target + 0.012); } if (have > this.target) this.target = Math.max(0.05, this.target - 0.00002); const s = (this.rate / sampleRate) * (have > this.target + 0.08 ? 1.05 : have > this.target + 0.03 ? 1.01 : 1);
    for (let i = 0; i < y.length; i++) { const w = this.on && this.w - this.r > 1.01 ? 1 : 0; this.g += (w - this.g) * 0.02; if (w) { const a = Math.floor(this.r), f = this.r - a; y[i] = (this.q[a % N] * (1 - f) + this.q[(a + 1) % N] * f) * this.g; this.r += s; } else y[i] = 0; } return !this.dead; } }
registerProcessor('jit', Jit);`;

/** IMA ADPCM, the fallback when a browser has no Opus encoder. Four bits a sample, no library. */
const STEP = [7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767], IDX = [-1, -1, -1, -1, 2, 4, 6, 8];
const ima = (c: number, s: { p: number; i: number }): number => { const st = STEP[s.i]!; let d = st >> 3; if (c & 4) d += st; if (c & 2) d += st >> 1; if (c & 1) d += st >> 2; s.p = Math.max(-32768, Math.min(32767, s.p + (c & 8 ? -d : d))); s.i = Math.max(0, Math.min(88, s.i + IDX[c & 7]!)); return s.p; };
export function adpcmEncode(x: Float32Array, s: { p: number; i: number }): Uint8Array { const out = new Uint8Array(3 + (x.length >> 1)); new DataView(out.buffer).setInt16(0, s.p, true); out[2] = s.i; for (let n = 0; n < x.length; n++) { const st = STEP[s.i]!; let d = Math.max(-32768, Math.min(32767, Math.round(x[n]! * 32767))) - s.p, c = 0; if (d < 0) { c = 8; d = -d; } if (d >= st) { c |= 4; d -= st; } if (d >= st >> 1) { c |= 2; d -= st >> 1; } if (d >= st >> 2) c |= 1; ima(c, s); out[3 + (n >> 1)]! |= c << (n & 1 ? 4 : 0); } return out; }
export function adpcmDecode(b: Uint8Array): Float32Array { const s = { p: new DataView(b.buffer, b.byteOffset).getInt16(0, true), i: Math.min(88, b[2]!) }, x = new Float32Array((b.length - 3) * 2); for (let n = 0; n < x.length; n++) x[n] = ima((b[3 + (n >> 1)]! >> (n & 1 ? 4 : 0)) & 15, s) / 32768; return x; }

interface Peer { node: AudioWorkletNode; out: ReturnType<Mixer['voiceOut']>; dec: AudioDecoder | null; ts: number; seq: number; level: number; at: number; check: number; muffled: boolean; lost: number }
/** Proximity voice: microphone to Opus frames to the server, and every nearby speaker placed at their mouth. */
export class Voice {
  state: 'on' | 'off' | 'blocked' | 'none' = 'none'; level = 0; talking = false; pushed = false; private readonly mx: Mixer; private readonly send: (b: ArrayBuffer) => void; private mod: Promise<void> | null = null; private stream: MediaStream | null = null; private enc: AudioEncoder | null = null; private hang = 0; private floor = 0.004; private seq = 0; private ts = 0; private readonly peers = new Map<number, Peer>(); private readonly ad = { p: 0, i: 0 }; onState: () => void = () => {}; frames = 0; heard = 0; opus = false;
  constructor(mx: Mixer, send: (b: ArrayBuffer) => void) { this.mx = mx; this.send = send; }
  private worklet(): Promise<void> { return (this.mod ??= this.mx.ctx.audioWorklet.addModule(URL.createObjectURL(new Blob([WORKLET], { type: 'text/javascript' })))); }
  /** Ask for the microphone. Must follow a button press. */
  async enable(): Promise<void> {
    if (this.stream) { this.state = 'on'; this.onState(); return; } if (!navigator.mediaDevices?.getUserMedia) { this.state = 'blocked'; this.onState(); return; }
    try {
      this.stream = await navigator.mediaDevices.getUserMedia({ audio: { echoCancellation: true, noiseSuppression: true, autoGainControl: true, channelCount: 1 } }); await this.worklet(); const c = this.mx.ctx, s = c.createMediaStreamSource(this.stream), hp = c.createBiquadFilter(), l1 = c.createBiquadFilter(), l2 = c.createBiquadFilter(), cap = new AudioWorkletNode(c, 'cap', { numberOfOutputs: 0 }); hp.type = 'highpass'; hp.frequency.value = 90; l1.type = l2.type = 'lowpass'; l1.frequency.value = l2.frequency.value = 9500; s.connect(hp); hp.connect(l1); l1.connect(l2); l2.connect(cap); cap.port.onmessage = (e) => this.frame(e.data as Float32Array); await this.encoder(); this.state = 'on';
    } catch { this.state = 'blocked'; } this.onState();
  }
  mute(): void { this.state = 'off'; this.talking = false; this.level = 0; this.onState(); }
  private async encoder(): Promise<void> { if (typeof AudioEncoder === 'undefined') return; const cfg: AudioEncoderConfig = { codec: 'opus', sampleRate: VOICE_RATE, numberOfChannels: 1, bitrate: 26000, opus: { frameDuration: VOICE_FRAME_MS * 1000 } }; try { if (!(await AudioEncoder.isConfigSupported(cfg)).supported) return; this.enc = new AudioEncoder({ output: (ch) => { const b = new Uint8Array(ch.byteLength); ch.copyTo(b); this.ship(0, b); }, error: () => { this.enc = null; } }); this.enc.configure(cfg); this.opus = true; } catch { this.enc = null; } }
  private ship(codec: number, b: Uint8Array): void { const o = new Uint8Array(3 + b.length); o[0] = Bin.VoiceUp; o[1] = this.seq = (this.seq + 1) & 255; o[2] = codec; o.set(b, 3); this.frames++; this.send(o.buffer); }
  private frame(x: Float32Array): void {
    let s = 0; for (const v of x) s += v * v; const rms = Math.sqrt(s / x.length); if (this.state !== 'on') { this.level = 0; this.talking = false; return; }
    // The gate follows the room's noise floor, opens fast, and hangs on through short pauses.
    this.floor += (Math.min(rms, 0.03) - this.floor) * (rms < this.floor ? 0.08 : 0.0015); const open = settings.pushToTalk ? this.pushed : rms > Math.max(0.0055, this.floor * 2.6); if (open) this.hang = 14; else if (this.hang > 0) this.hang--; this.talking = this.hang > 0; this.level += ((this.talking ? Math.min(1, rms * 7) : 0) - this.level) * 0.5; if (!this.talking) return;
    if (this.enc) { this.enc.encode(new AudioData({ format: 'f32-planar', sampleRate: VOICE_RATE, numberOfFrames: x.length, numberOfChannels: 1, timestamp: this.ts, data: x as Float32Array<ArrayBuffer> })); this.ts += VOICE_FRAME_MS * 1000; } else this.ship(1, adpcmEncode(x, this.ad));
  }
  /** A frame from the server: [kind, pid, seq, codec, data]. */
  async receive(b: ArrayBuffer): Promise<void> {
    const v = new Uint8Array(b), pid = v[1]!, codec = v[3]!; await this.worklet(); let p = this.peers.get(pid);
    if (!p) { const node = new AudioWorkletNode(this.mx.ctx, 'jit', { numberOfInputs: 0, outputChannelCount: [1] }); const q: Peer = { node, out: this.mx.voiceOut(node), dec: null, ts: 0, seq: -1, level: 0, at: 0, check: 0, muffled: false, lost: 0 }; p = q; this.peers.set(pid, q); }
    if (p.seq >= 0) { const gap = (v[2]! - p.seq + 256) & 255; if (gap > 1 && gap < 50) p.lost += gap - 1; } p.seq = v[2]!; p.at = performance.now(); this.heard++; const data = v.slice(4), q = p;
    if (codec === 1) { this.push(q, adpcmDecode(data), VOICE_RATE); return; } if (typeof AudioDecoder === 'undefined') return;
    if (!q.dec || q.dec.state === 'closed') { q.dec = new AudioDecoder({ output: (a) => { const x = new Float32Array(a.numberOfFrames); a.copyTo(x, { planeIndex: 0, format: 'f32-planar' }); const r = a.sampleRate; a.close(); this.push(q, x, r); }, error: () => { q.dec = null; } }); q.dec.configure({ codec: 'opus', sampleRate: VOICE_RATE, numberOfChannels: 1 }); }
    q.dec.decode(new EncodedAudioChunk({ type: 'key', timestamp: q.ts, data })); q.ts += VOICE_FRAME_MS * 1000;
  }
  private push(p: Peer, x: Float32Array, rate: number): void { let s = 0; for (const v of x) s += v * v; p.level = Math.min(1, Math.sqrt(s / x.length) * 7); p.node.port.postMessage({ pcm: x, rate }, [x.buffer]); }
  /** Track each speaker's mouth. Returns loudness so jaws can move. */
  place(pid: number, mouth: Vector3, muted: boolean, dt: number): number { const p = this.peers.get(pid); if (!p) return 0; p.check -= dt; if (p.check < 0) { p.check = 0.2; p.muffled = this.mx.occluded(this.mx.ear, mouth); } const live = performance.now() - p.at < 260; p.out.set(mouth, p.muffled, muted ? 0 : 1); if (!live) p.level = 0; return muted ? 0 : p.level; }
  drop(pid: number): void { const p = this.peers.get(pid); if (!p) return; p.node.port.postMessage({ stop: true }); p.out.drop(); if (p.dec && p.dec.state !== 'closed') p.dec.close(); this.peers.delete(pid); }
  clear(): void { for (const k of [...this.peers.keys()]) this.drop(k); }
}
