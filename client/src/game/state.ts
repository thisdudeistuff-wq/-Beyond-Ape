import type { C2S, Entity, GameInfo, ItemState, MapId, Objective, PlaceId, PlayerInfo, Profile, ReportReason, ResultRow, RoomInfo } from '../../../shared/net/protocol.ts';
import type { Controls } from '../core/device.ts';

export interface PartyInfo { code: string; leader: string; members: { id: string; name: string; here: boolean }[] }
type Key = 'profile' | 'room' | 'players' | 'party' | 'rooms' | 'game' | 'objective' | 'countdown' | 'results' | 'place' | 'online' | 'mute' | 'invite' | 'digits' | 'talk' | 'input';
/** Everything the interface shows, in one place, with coarse change events. */
export class State {
  profile: Profile | null = null; room: RoomInfo | null = null; players: PlayerInfo[] = []; party: PartyInfo = { code: '', leader: '', members: [] }; rooms: RoomInfo[] = []; pid = 0; place: PlaceId = 'lobby'; online = false; countdown = -1;
  game: GameInfo | null = null; objective: Objective | null = null; readonly entities = new Map<string, Entity>(); items: ItemState[] = []; startedAt = 0; results: { win: boolean; rows: ResultRow[]; until: number; map: MapId; difficulty: number; time: number } | null = null; readonly muted = new Set<number>(); readonly reported = new Set<number>(); readonly talking = new Set<number>(); invite: { code: string; from: string } | null = null; readonly digits: (string | null)[] = [null, null, null, null]; micLive = false; previewLook: { slot: string; id: string | number } | null = null; pickedDisplay = 0;
  private readonly subs = new Map<Key, (() => void)[]>();
  on(keys: Key[], f: () => void): void { for (const k of keys) { const l = this.subs.get(k) ?? []; l.push(f); this.subs.set(k, l); } }
  touch(...keys: Key[]): void { const seen = new Set<() => void>(); for (const k of keys) for (const f of this.subs.get(k) ?? []) if (!seen.has(f)) { seen.add(f); f(); } }
  get me(): PlayerInfo | undefined { return this.players.find((p) => p.pid === this.pid); }
  get host(): boolean { return this.room !== null && this.room.hostPid === this.pid; }
  name(pid: number): string { return this.players.find((p) => p.pid === pid)?.name ?? 'Someone'; }
  /** Best explorers first: level, then escapes, then name. */
  ranked(): PlayerInfo[] { return [...this.players].sort((a, b) => b.level - a.level || b.escapes - a.escapes || a.name.localeCompare(b.name)); }
}
export interface AppApi {
  readonly s: State; send(m: C2S): void; sound(k: string): void; toast(msg: string, kind?: 'good' | 'bad' | 'info'): void; recenter(): void; exitVr(): void; time(): number; setMuted(pid: number, on: boolean): void; report(pid: number, r: ReportReason): void; micState(): 'on' | 'off' | 'blocked' | 'none'; toggleMic(): void; closeMenu(): void; fps(): number; controls(): Controls;
}
