/** Wire format. High-rate traffic (poses, snapshots, voice) is binary; everything else is small JSON messages. */
export const PROTOCOL = 2;
export const MAX_PLAYERS = 12;
export const POSE_HZ = 24;
export const TICK_HZ = 24;
export const VOICE_RATE = 24000;
export const VOICE_FRAME_MS = 20;

export const Bin = { Pose: 1, Snapshot: 2, VoiceUp: 3, VoiceDown: 4 } as const;
export const POSE_BYTES = 44;
export const MON_BYTES = 20;

/** Per-hand state bits and body flags. */
export const Flag = { TouchL: 1, TouchR: 2, LatchL: 4, LatchR: 8, Torch: 16, Speaking: 32, Water: 64, Away: 128 } as const;

export interface Pose {
  /** Sender clock in ms, wrapping at 65536. */
  t: number; flags: number;
  head: [number, number, number]; hq: [number, number, number, number];
  lp: [number, number, number]; lq: [number, number, number, number]; rp: [number, number, number]; rq: [number, number, number, number];
  /** Finger curls 0..1: left index, left rest, right index, right rest. */
  curl: [number, number, number, number];
  voice: number; vel: [number, number, number];
}
export const newPose = (): Pose => ({ t: 0, flags: 0, head: [0, 0, 0], hq: [0, 0, 0, 1], lp: [0, 0, 0], lq: [0, 0, 0, 1], rp: [0, 0, 0], rq: [0, 0, 0, 1], curl: [0, 0, 0, 0], voice: 0, vel: [0, 0, 0] });

const P = 500, H = 16000;  // 2 mm world, 1/16 mm hand offsets (hands stay within 2 m of the head)
const clamp = (v: number, a: number, b: number): number => (v < a ? a : v > b ? b : v);
const i16 = (d: DataView, o: number, v: number): void => d.setInt16(o, clamp(Math.round(v), -32767, 32767), true);

/** Smallest-three quaternion in 32 bits (about 0.1 degree). */
export function packQuat(q: ArrayLike<number>): number {
  let m = 0; for (let i = 1; i < 4; i++) if (Math.abs(q[i]!) > Math.abs(q[m]!)) m = i;
  const s = q[m]! < 0 ? -1 : 1; let r = m;
  for (let i = 0; i < 4; i++) if (i !== m) r = r * 1024 + clamp(Math.round((q[i]! * s * 0.70710678 * 1.41421356 * 0.70710678 + 0.5) * 1023), 0, 1023);
  return r >>> 0;
}
export function unpackQuat(v: number, out: number[] | [number, number, number, number]): void {
  const m = Math.floor(v / 1073741824) & 3; let s = 0; let k = 2;
  for (let i = 0; i < 4; i++) if (i !== m) { const c = ((Math.floor(v / 1024 ** k) % 1024) / 1023 - 0.5) / 0.70710678; k--; out[i] = c; s += c * c; }
  out[m] = Math.sqrt(Math.max(0, 1 - s));
}
export function writePose(d: DataView, o: number, p: Pose): void {
  d.setUint16(o, p.t & 0xffff, true); d.setUint8(o + 2, p.flags); d.setUint8(o + 3, clamp(Math.round(p.voice * 255), 0, 255));
  for (let i = 0; i < 3; i++) { i16(d, o + 4 + i * 2, p.head[i]! * P); i16(d, o + 14 + i * 2, (p.lp[i]! - p.head[i]!) * H); i16(d, o + 24 + i * 2, (p.rp[i]! - p.head[i]!) * H); i16(d, o + 38 + i * 2, p.vel[i]! * 1000); }
  d.setUint32(o + 10, packQuat(p.hq), true); d.setUint32(o + 20, packQuat(p.lq), true); d.setUint32(o + 30, packQuat(p.rq), true);
  for (let i = 0; i < 4; i++) d.setUint8(o + 34 + i, clamp(Math.round(p.curl[i]! * 255), 0, 255));
}
export function readPose(d: DataView, o: number, p: Pose): Pose {
  p.t = d.getUint16(o, true); p.flags = d.getUint8(o + 2); p.voice = d.getUint8(o + 3) / 255;
  for (let i = 0; i < 3; i++) { p.head[i] = d.getInt16(o + 4 + i * 2, true) / P; p.lp[i] = p.head[i]! + d.getInt16(o + 14 + i * 2, true) / H; p.rp[i] = p.head[i]! + d.getInt16(o + 24 + i * 2, true) / H; p.vel[i] = d.getInt16(o + 38 + i * 2, true) / 1000; }
  unpackQuat(d.getUint32(o + 10, true), p.hq); unpackQuat(d.getUint32(o + 20, true), p.lq); unpackQuat(d.getUint32(o + 30, true), p.rq);
  for (let i = 0; i < 4; i++) p.curl[i] = d.getUint8(o + 34 + i) / 255;
  return p;
}

/** What a client needs to draw a monster. `look` is a world point its head tracks. */
export interface MonState { id: number; kind: number; state: number; target: number; pos: [number, number, number]; yaw: number; speed: number; look: [number, number, number]; pose: number }
export function writeMon(d: DataView, o: number, m: MonState): void {
  d.setUint8(o, m.id | (m.kind << 4)); d.setUint8(o + 1, m.state); d.setUint8(o + 2, m.target); d.setUint8(o + 3, m.pose);
  for (let i = 0; i < 3; i++) { i16(d, o + 4 + i * 2, m.pos[i]! * P); i16(d, o + 14 + i * 2, m.look[i]! * P); }
  i16(d, o + 10, (m.yaw / Math.PI) * 32767); i16(d, o + 12, m.speed * 1000);
}
export function readMon(d: DataView, o: number): MonState {
  const a = d.getUint8(o), g = (k: number): number => d.getInt16(o + k, true);
  return { id: a & 15, kind: a >> 4, state: d.getUint8(o + 1), target: d.getUint8(o + 2), pose: d.getUint8(o + 3), pos: [g(4) / P, g(6) / P, g(8) / P], yaw: (g(10) / 32767) * Math.PI, speed: g(12) / 1000, look: [g(14) / P, g(16) / P, g(18) / P] };
}

export type MapId = 'yellow' | 'pipes' | 'baths';
export type PlaceId = MapId | 'lobby';
export type Phase = 'lobby' | 'countdown' | 'game' | 'results';
export const MAPS: Record<MapId, { title: string; blurb: string; monster: string; minutes: number }> = {
  yellow: { title: 'The Yellow Halls', blurb: 'Restore the power. Read the walls. Do not let it learn the way you run.', monster: 'The Lank', minutes: 15 },
  pipes: { title: 'The Pipeworks', blurb: 'It has no eyes. Every slap of your hands tells it where you are.', monster: 'The Hark', minutes: 15 },
  baths: { title: 'The Drowned Baths', blurb: 'She only moves when nobody is looking. Count who is looking.', monster: 'The Bather', minutes: 15 },
};
export const DIFFICULTY = ['Uneasy', 'Dreadful', 'Nightmare'] as const;
export const REPORT_REASONS = { harassment: 'Harassment', cheating: 'Cheating or exploiting', behavior: 'Inappropriate behaviour', voice: 'Voice chat abuse', other: 'Something else' } as const;
export type ReportReason = keyof typeof REPORT_REASONS;

export type PlayerStatus = 'lobby' | 'ready' | 'alive' | 'caught' | 'escaped' | 'away';
export interface PlayerInfo { pid: number; name: string; level: number; escapes: number; status: PlayerStatus; ready: boolean; host: boolean; party: string; look: Look; ping: number; muted: boolean }
/** Appearance: fur colour plus one cosmetic id per slot. */
export interface Look { fur: number; hat: string; face: string; neck: string; back: string }
export const DEFAULT_LOOK: Look = { fur: 0, hat: '', face: '', neck: '', back: '' };
export interface Profile { id: string; name: string; xp: number; coins: number; owned: string[]; look: Look; tapes: string[]; eggs: string[]; stats: { games: number; escapes: number; rescues: number; caught: number } }
export interface RoomInfo { code: string; name: string; public: boolean; phase: Phase; map: MapId; difficulty: number; hostPid: number; count: number }

/** Lobby codes are 3 to 8 letters or digits. The lobby computer lets players make up their own. */
export const CODE_MAX = 8, NAME_MAX = 16;
export const cleanCode = (s: unknown): string => String(s ?? '').toUpperCase().replace(/[^A-Z0-9]/g, '').slice(0, CODE_MAX);

/** Client to server. */
export type C2S =
  /** `again`: the same page dialling back in after its connection dropped. */
  | { t: 'hello'; v: number; token: string; name: string; again?: boolean }
  | { t: 'quick' } | { t: 'create'; public: boolean } | { t: 'join'; code: string; open?: boolean } | { t: 'rooms' } | { t: 'leave' }
  | { t: 'name'; name: string } | { t: 'ready'; on: boolean } | { t: 'map'; map: MapId; difficulty: number } | { t: 'start' } | { t: 'cancel' } | { t: 'public'; on: boolean }
  | { t: 'kick'; pid: number } | { t: 'host'; pid: number } | { t: 'report'; pid: number; reason: ReportReason } | { t: 'mute'; pid: number; on: boolean }
  | { t: 'party.new' } | { t: 'party.invite'; pid: number } | { t: 'party.join'; code: string } | { t: 'party.leave' } | { t: 'party.kick'; id: string }
  | { t: 'buy'; id: string } | { t: 'equip'; slot: keyof Look; id: string | number }
  | { t: 'grab'; id: number; hand: 0 | 1 } | { t: 'drop'; id: number; pos: V3; vel: V3 } | { t: 'use'; id: string; v?: number }
  | { t: 'noise'; pos: V3; loud: number } | { t: 'hit'; mon: number; speed: number } | { t: 'free' } | { t: 'egg'; id: string } | { t: 'loaded'; place: PlaceId }
  | { t: 'emote'; k: string } | { t: 'ping'; at: number; rtt?: number } | { t: 'back' }
  /** Catch up with an expedition that left without you. */
  | { t: 'follow' };
export type V3 = [number, number, number];

export interface Entity { id: string; kind: string; pos: V3; yaw: number; state: number; data?: Record<string, unknown> }
export interface ItemState { id: number; kind: 'fuse' | 'canister' | 'idol' | 'bottle'; state: 'rest' | 'held' | 'air' | 'used'; pos: V3; yaw: number; by: number; hand: number; vel?: V3; land?: V3; at?: number }
export interface GameInfo { map: MapId; difficulty: number; elapsed: number; limit: number; entities: Entity[]; items: ItemState[]; objective: Objective; power: number[] }
export interface Objective { title: string; hint: string; done: number; total: number; stage: number }
export interface ResultRow { pid: number; name: string; escaped: boolean; coins: number; xp: number; rescues: number; shards: number }

/** Server to client. */
export type S2C =
  /** `resumed`: the seat was kept, a `joined` for the old lobby follows. */
  | { t: 'welcome'; profile: Profile; now: number; online: number; resumed?: boolean } | { t: 'error'; code: string; msg: string } | { t: 'toast'; msg: string; kind?: 'good' | 'bad' | 'info' }
  | { t: 'rooms'; rooms: RoomInfo[] } | { t: 'joined'; pid: number; room: RoomInfo; place: PlaceId; spawn: number } | { t: 'left'; why: string }
  | { t: 'room'; room: RoomInfo } | { t: 'players'; players: PlayerInfo[] } | { t: 'profile'; profile: Profile }
  | { t: 'party'; code: string; leader: string; members: { id: string; name: string; here: boolean }[] } | { t: 'invited'; code: string; from: string }
  | { t: 'countdown'; n: number } | { t: 'goto'; place: PlaceId; spawn: number } | { t: 'game'; game: GameInfo } | { t: 'ent'; e: Entity } | { t: 'item'; i: ItemState } | { t: 'objective'; o: Objective }
  | { t: 'fx'; k: string; pos?: V3; zone?: number; n?: number; pid?: number; s?: string } | { t: 'power'; zone: number; v: number } | { t: 'tp'; pos: V3; yaw: number; why: string }
  | { t: 'caught'; pid: number; mon: number } | { t: 'freed'; pid: number; by: number } | { t: 'escaped'; pid: number } | { t: 'results'; win: boolean; rows: ResultRow[]; seconds: number }
  | { t: 'pong'; at: number; now: number } | { t: 'reported'; pid: number } | { t: 'emote'; pid: number; k: string } | { t: 'gone'; pid: number };
