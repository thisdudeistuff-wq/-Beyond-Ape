import { Vector3 } from 'three';
import { onSetting, settings } from '../core/settings.ts';

interface Entry { len: number; ch: number; rms: number; o: number; n: number }
interface Pack { head: Record<string, Entry>; base: number; buf: ArrayBuffer }
export interface PlayOpts { gain?: number; rate?: number; ref?: number; max?: number; wet?: number; at?: number; bus?: 'sfx' | 'ui'; vary?: number; near?: boolean }
/** A looping or long sound attached to something that moves. */
export interface Emitter { pos: Vector3; gain: number; rate: number; stop(fade?: number): void; readonly alive: boolean }
interface Live extends Emitter { src: AudioBufferSourceNode | null; g: GainNode; lp: BiquadFilterNode; pan: PannerNode; ref: number; max: number; check: number; muffle: number; name: string; dead: boolean }

const REVERB: Record<string, { t: number; hi: number; lo: number; pre: number; wet: number }> = {
  room: { t: 0.55, hi: 5200, lo: 160, pre: 0.004, wet: 0.20 }, hall: { t: 1.9, hi: 4800, lo: 110, pre: 0.016, wet: 0.30 }, shaft: { t: 3.4, hi: 3600, lo: 90, pre: 0.02, wet: 0.46 }, wet: { t: 1.5, hi: 6400, lo: 200, pre: 0.008, wet: 0.36 },
  tunnel: { t: 2.3, hi: 3000, lo: 140, pre: 0.010, wet: 0.38 }, metal: { t: 0.9, hi: 7000, lo: 260, pre: 0.002, wet: 0.36 }, baths: { t: 3.8, hi: 5600, lo: 150, pre: 0.018, wet: 0.46 }, open: { t: 0.3, hi: 4000, lo: 200, pre: 0.002, wet: 0.08 },
};
const MAX_LIVE = 30;

/** Everything audible. Sources are spatialised, muffled by walls, sent to the room's reverb, and capped to a fixed budget. */
export class Mixer {
  readonly ctx: AudioContext; private readonly master: GainNode; readonly voiceBus: GainNode; private readonly sfxBus: GainNode; private readonly ambBus: GainNode; private readonly uiBus: GainNode; readonly duck: GainNode;
  private packs: Pack[] = []; private readonly bufs = new Map<string, Promise<AudioBuffer | null>>(); private readonly ready = new Map<string, AudioBuffer>(); private readonly live: Live[] = []; private readonly send: GainNode; private readonly conv: [ConvolverNode, ConvolverNode]; private readonly convG: [GainNode, GainNode]; private slot = 0; private zone = ''; private readonly irs = new Map<string, AudioBuffer>();
  readonly ear = new Vector3(); private readonly beds = new Map<string, { g: GainNode; src: AudioBufferSourceNode; want: number; now: number }>(); private readonly wantBed = new Map<string, number>(); occluded: (a: Vector3, b: Vector3) => boolean = () => false; onCaption: (name: string, at: Vector3 | null, gain: number) => void = () => {}; private readonly analyser: AnalyserNode; private tones = 0;

  constructor() {
    const c = (this.ctx = new AudioContext({ latencyHint: 'interactive' })); const g = (v: number, to: AudioNode): GainNode => { const n = c.createGain(); n.gain.value = v; n.connect(to); return n; };
    const lim = c.createDynamicsCompressor(); lim.threshold.value = -9; lim.knee.value = 6; lim.ratio.value = 8; lim.attack.value = 0.002; lim.release.value = 0.18; this.analyser = c.createAnalyser(); this.analyser.fftSize = 1024; lim.connect(this.analyser); this.analyser.connect(c.destination); this.master = g(1, lim); this.duck = g(1, this.master); this.sfxBus = g(1, this.duck); this.ambBus = g(1, this.duck); this.uiBus = g(1, this.master); this.voiceBus = g(1, this.master);
    this.send = g(1, c.createGain()); this.send.disconnect(); this.convG = [g(0, this.sfxBus), g(0, this.sfxBus)]; this.conv = [c.createConvolver(), c.createConvolver()]; this.conv.forEach((n, i) => { n.normalize = false; this.send.connect(n); n.connect(this.convG[i]!); }); this.levels(); onSetting(() => this.levels()); this.room('room');
  }
  get running(): boolean { return this.ctx.state === 'running'; }
  /** Current loudness 0..1, for tests and meters. */
  level(): number { const d = new Float32Array(this.analyser.fftSize); this.analyser.getFloatTimeDomainData(d); let s = 0; for (const v of d) s += v * v; return Math.sqrt(s / d.length); }
  get sources(): number { return this.live.length; }
  async resume(): Promise<void> { if (this.ctx.state !== 'running') await this.ctx.resume().catch(() => {}); }
  private levels(): void { const t = this.ctx.currentTime, s = (n: GainNode, v: number): void => { n.gain.setTargetAtTime(v, t, 0.05); }; s(this.master, settings.master ** 1.5); s(this.sfxBus, settings.effects ** 1.5); s(this.uiBus, settings.effects ** 1.5 * 0.7); s(this.ambBus, settings.ambience ** 1.5); s(this.voiceBus, settings.voice ** 1.5 * 1.35); }
  async load(fetcher: (p: string) => Promise<ArrayBuffer>): Promise<void> {
    this.packs = await Promise.all(['audio/sfx.pack', 'audio/loops.pack'].map(async (p) => { const buf = await fetcher(p), d = new DataView(buf); if (d.getUint32(0, true) !== 0x31414142) throw new Error('not a sound pack'); const n = d.getUint32(4, true); return { head: JSON.parse(new TextDecoder().decode(new Uint8Array(buf, 8, n))) as Record<string, Entry>, base: 8 + n, buf }; }));
    // Short sounds are decoded in the background so the first slap is never late.
    void (async () => { for (const n of Object.keys(this.packs[0]!.head)) await this.buffer(n); })();
  }
  has(n: string): boolean { return this.packs.some((p) => n in p.head); }
  private buffer(n: string): Promise<AudioBuffer | null> { let b = this.bufs.get(n); if (!b) { const p = this.packs.find((q) => n in q.head); if (!p) return Promise.resolve(null); const e = p.head[n]!; b = this.ctx.decodeAudioData(p.buf.slice(p.base + e.o, p.base + e.o + e.n)).then((a) => { this.ready.set(n, a); return a; }, () => null); this.bufs.set(n, b); } return b; }
  private pick(n: string): string { if (this.has(n)) return n; let k = 0; while (this.has(n + k)) k++; return k ? n + ((this.tones++ * 7 + ((Math.random() * k) | 0)) % k) : n; }

  // ---- rooms
  private ir(kind: string): AudioBuffer { let b = this.irs.get(kind); if (!b) { const r = REVERB[kind] ?? REVERB['room']!, sr = this.ctx.sampleRate, n = Math.floor(sr * Math.min(3.2, r.t * 1.1)); b = this.ctx.createBuffer(2, n, sr); for (let ch = 0; ch < 2; ch++) { const d = b.getChannelData(ch); let l = 0, h = 0, e = 0; const a = Math.exp((-2 * Math.PI * r.hi) / sr), k = Math.exp((-2 * Math.PI * r.lo) / sr), pre = Math.floor(r.pre * sr); for (let i = pre; i < n; i++) { const u = (i - pre) / sr; let x = (Math.random() * 2 - 1) * Math.exp((-6.9 * u) / r.t); if (u < 0.06 && Math.random() < 0.004) x += (Math.random() - 0.5) * 9 * Math.exp(-u * 30); const damp = Math.min(0.995, a + (1 - a) * Math.min(0.85, u / r.t * 0.7)); l = l * damp + x * (1 - damp); h = h * k + l * (1 - k); d[i] = l - h; e += d[i]! ** 2; } const s = 0.75 / Math.sqrt(e); for (let i = 0; i < n; i++) d[i]! *= s; } this.irs.set(kind, b); } return b; }
  room(kind: string): void { if (kind === this.zone) return; this.zone = kind; const r = REVERB[kind] ?? REVERB['room']!, t = this.ctx.currentTime; this.slot ^= 1; const i = this.slot; this.conv[i]!.buffer = this.ir(kind); this.convG[i]!.gain.cancelScheduledValues(t); this.convG[i]!.gain.setTargetAtTime(r.wet * 2.2, t, 0.25); this.convG[i ^ 1]!.gain.setTargetAtTime(0, t, 0.3); }

  // ---- one-shots and emitters
  ui(n: string, gain = 1, rate = 1): void { this.play(n, null, { gain, rate, bus: 'ui' }); }
  play(name: string, pos: Vector3 | null, o: PlayOpts = {}): Live | null { return this.start(this.pick(name), pos, o, false); }
  loop(name: string, pos: Vector3, o: PlayOpts = {}): Emitter { const l = this.start(name, pos, o, true); return l!; }
  private start(name: string, pos: Vector3 | null, o: PlayOpts, loop: boolean): Live | null {
    const c = this.ctx, max = o.max ?? 30, d = pos ? pos.distanceTo(this.ear) : 0; if (!loop && (d > max || !this.running)) return null; const gain = o.gain ?? 1; if (!loop) { this.onCaption(name, pos, gain * (pos ? 1 / (1 + d * 0.2) : 1)); if (this.live.length >= MAX_LIVE) { let w = -1, q = gain / (1 + d); this.live.forEach((l, i) => { if (l.src?.loop) return; const v = l.gain / (1 + l.pos.distanceTo(this.ear)); if (v < q) { q = v; w = i; } }); if (w < 0) return null; this.live[w]!.stop(0.02); } }
    const g = c.createGain(), lp = c.createBiquadFilter(), pan = c.createPanner(); lp.type = 'lowpass'; lp.frequency.value = 20000; lp.Q.value = 0.3; g.gain.value = 0; if (pos) { lp.connect(g); g.connect(pan); pan.connect(this.sfxBus); pan.panningModel = o.near || d < 7 ? 'HRTF' : 'equalpower'; pan.distanceModel = 'inverse'; pan.refDistance = o.ref ?? 1.2; pan.rolloffFactor = 1.15; const w = c.createGain(); w.gain.value = (o.wet ?? 0.5) * Math.min(1, 0.35 + d * 0.08); g.connect(w); w.connect(this.send); } else { lp.connect(g); g.connect(o.bus === 'ui' ? this.uiBus : this.sfxBus); }
    const self = this, l: Live = { pos: pos ? pos.clone() : this.ear.clone(), gain, rate: (o.rate ?? 1) * (1 + (Math.random() - 0.5) * (o.vary ?? (pos && !loop ? 0.08 : 0))), src: null, g, lp, pan, ref: o.ref ?? 1.2, max, check: 0, muffle: 0, name, dead: false, get alive() { return !this.dead; }, stop(f = 0.15) { if (this.dead) return; this.dead = true; g.gain.cancelScheduledValues(c.currentTime); g.gain.setTargetAtTime(0, c.currentTime, f / 3); try { this.src?.stop(c.currentTime + f * 1.5); } catch { /* not started yet */ } if (!this.src) self.drop(this); } };
    const go = (b: AudioBuffer): void => { if (l.dead) { this.drop(l); return; } const s = c.createBufferSource(); s.buffer = b; s.playbackRate.value = l.rate; s.connect(lp); l.src = s; const e = this.packs.find((p) => name in p.head)!.head[name]!; if (loop) { s.loop = true; s.loopStart = 0.2; s.loopEnd = 0.2 + e.len; } s.onended = () => this.drop(l); if (pos) this.steer(l, true); const at = c.currentTime + (o.at ?? 0); g.gain.setValueAtTime(loop ? 0 : pos ? l.gain * this.taper(l) : l.gain, at); if (loop) g.gain.setTargetAtTime(l.gain * this.taper(l), at, 0.12); s.start(at, loop ? 0.2 + Math.random() * e.len * 0.9 : 0); };
    this.live.push(l); const b = this.ready.get(name); if (b) go(b); else void this.buffer(name).then((a) => (a ? go(a) : this.drop(l))); return l;
  }
  private drop(l: Live): void { l.dead = true; const i = this.live.indexOf(l); if (i >= 0) this.live.splice(i, 1); l.g.disconnect(); l.lp.disconnect(); l.pan.disconnect(); }
  private taper(l: Live): number { const d = l.pos.distanceTo(this.ear) / l.max; return d >= 1 ? 0 : 1 - Math.max(0, (d - 0.6) / 0.4) ** 2; }
  private steer(l: Live, now: boolean): void { const p = l.pan, t = this.ctx.currentTime; if (now) { p.positionX.value = l.pos.x; p.positionY.value = l.pos.y; p.positionZ.value = l.pos.z; l.muffle = this.occluded(this.ear, l.pos) ? 1 : 0; l.lp.frequency.value = l.muffle ? 900 : 20000; } else { p.positionX.setTargetAtTime(l.pos.x, t, 0.03); p.positionY.setTargetAtTime(l.pos.y, t, 0.03); p.positionZ.setTargetAtTime(l.pos.z, t, 0.03); } }

  // ---- stereo beds and music layers
  bed(name: string, gain: number): void { this.wantBed.set(name, gain); }
  beginBeds(): void { for (const k of this.wantBed.keys()) this.wantBed.set(k, 0); }
  private runBeds(dt: number): void {
    for (const [n, want] of this.wantBed) { let b = this.beds.get(n); if (!b) { if (want < 0.004) { this.wantBed.delete(n); continue; } const buf = this.ready.get(n); if (!buf) { void this.buffer(n); continue; } const src = this.ctx.createBufferSource(), g = this.ctx.createGain(), e = this.packs.find((p) => n in p.head)!.head[n]!; src.buffer = buf; src.loop = true; src.loopStart = 0.2; src.loopEnd = 0.2 + e.len; g.gain.value = 0; src.connect(g); g.connect(this.ambBus); src.start(0, 0.2 + (n.startsWith('m_') ? 0 : Math.random() * e.len * 0.9)); b = { g, src, want, now: 0 }; this.beds.set(n, b); }
      b.want = want; b.now += (want - b.now) * Math.min(1, dt * (n === 'm_chase' ? (want > b.now ? 3.2 : 0.7) : 1.1)); b.g.gain.setTargetAtTime(b.now, this.ctx.currentTime, 0.03); if (want < 0.004 && b.now < 0.004) { b.src.stop(); b.g.disconnect(); this.beds.delete(n); this.wantBed.delete(n); } }
  }
  listen(p: Vector3, f: Vector3, u: Vector3): void { this.ear.copy(p); const l = this.ctx.listener; if (l.positionX) { l.positionX.value = p.x; l.positionY.value = p.y; l.positionZ.value = p.z; l.forwardX.value = f.x; l.forwardY.value = f.y; l.forwardZ.value = f.z; l.upX.value = u.x; l.upY.value = u.y; l.upZ.value = u.z; } else { l.setPosition(p.x, p.y, p.z); l.setOrientation(f.x, f.y, f.z, u.x, u.y, u.z); } }
  update(dt: number): void {
    this.runBeds(dt); const t = this.ctx.currentTime; let budget = 3;
    for (const l of this.live) { if (!l.src || l.dead) continue; l.check -= dt; if (l.check < 0 && budget > 0 && (l.src.loop || l.src.buffer!.duration > 0.9)) { budget--; l.check = 0.18; const m = l.pos.distanceTo(this.ear) < l.max && this.occluded(this.ear, l.pos) ? 1 : 0; if (m !== l.muffle) { l.muffle = m; l.lp.frequency.setTargetAtTime(m ? 900 : 20000, t, 0.09); } } if (l.src.loop) { this.steer(l, false); l.g.gain.setTargetAtTime(l.gain * this.taper(l) * (l.muffle ? 0.62 : 1), t, 0.06); l.src.playbackRate.setTargetAtTime(l.rate, t, 0.08); } else if (l.src.buffer!.duration > 0.9) this.steer(l, false); }
  }
  /** Where voices plug in: dry through a panner, wet into the current room. */
  voiceOut(src: AudioNode): { set(p: Vector3, muffled: boolean, gain: number): void; drop(): void } {
    const c = this.ctx, lp = c.createBiquadFilter(), g = c.createGain(), pan = c.createPanner(), wet = c.createGain(); lp.type = 'lowpass'; lp.frequency.value = 12000; g.gain.value = 0; pan.panningModel = 'HRTF'; pan.distanceModel = 'inverse'; pan.refDistance = 1.5; pan.rolloffFactor = 1.25; src.connect(lp); lp.connect(g); g.connect(pan); pan.connect(this.voiceBus); g.connect(wet); wet.connect(this.send); wet.gain.value = 0;
    return { set: (p, m, gain) => { const t = c.currentTime, d = p.distanceTo(this.ear); pan.positionX.setTargetAtTime(p.x, t, 0.03); pan.positionY.setTargetAtTime(p.y, t, 0.03); pan.positionZ.setTargetAtTime(p.z, t, 0.03); lp.frequency.setTargetAtTime(m ? 750 : 12000 - Math.min(8000, d * 320), t, 0.08); g.gain.setTargetAtTime(gain * (d > 24 ? 0 : 1 - Math.max(0, (d - 14) / 10) ** 2) * (m ? 0.7 : 1), t, 0.05); wet.gain.setTargetAtTime(Math.min(0.5, d * 0.04) * settings.voice, t, 0.1); }, drop: () => { src.disconnect(); lp.disconnect(); g.disconnect(); pan.disconnect(); wet.disconnect(); } };
  }
}
