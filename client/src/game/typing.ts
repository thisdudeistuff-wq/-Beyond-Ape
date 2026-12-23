import { cleanCode, CODE_MAX, NAME_MAX, type C2S, type Profile, type RoomInfo } from '../../../shared/net/protocol.ts';
import { nearestDigits, typedFur } from '../../../shared/sim/catalog.ts';

export type Page = 'name' | 'color' | 'code';
export type Tone = 'dim' | 'good' | 'bad';
/** What the computer types for each key; everything else on the board is a single character. */
export type KeyId = string | 'NAME' | 'COLOR' | 'CODE' | 'PUBLIC' | 'DELETE' | 'CLEAR' | 'ENTER' | 'SPACE';
export const PAGES: readonly Page[] = ['name', 'color', 'code'];
const ASK: Record<Page, string> = { name: 'Type your name, then press ENTER.', color: 'Press a number from 0 to 9 for each color.', code: 'Type a code, then press ENTER.' };

/** Waiting for whichever public lobby has room. */
const ANY = '';

/** The lobby computer without its body: what has been typed, what it says back, and what it sends. */
export class Typing {
  page: Page = 'name'; name = ''; code = ''; rgb: [number, number, number] = [0, 0, 0]; row = 0; note = ASK.name; tone: Tone = 'dim'; edited = false;
  private wait: { page: 'name' | 'code'; want: string } | null = null; private readonly send: (m: C2S) => void; private readonly online: () => boolean;
  constructor(send: (m: C2S) => void, online: () => boolean) { this.send = send; this.online = online; }
  private say(t: string, k: Tone = 'dim'): void { this.note = t; this.tone = k; }
  open(p: Page): void { this.page = p; this.row = 0; this.say(ASK[p]); }
  /** Set one colour channel straight from the screen. */
  channel(i: number, v: number): void { this.rgb[i] = v; this.row = i; this.send({ t: 'equip', slot: 'fur', id: typedFur(...this.rgb) }); this.say('That\u2019s you now. Look at your hands.', 'good'); }

  press(k: KeyId): void {
    if (this.wait?.want === ANY) this.wait = null;
    if (k === 'NAME' || k === 'COLOR' || k === 'CODE') { this.open(k.toLowerCase() as Page); return; }
    if (k === 'PUBLIC') { this.open('code'); if (!this.online()) { this.say('There\u2019s no game server, so you\u2019re playing alone.', 'bad'); return; } this.wait = { page: 'code', want: ANY }; this.say('Looking for an open lobby.'); this.send({ t: 'quick' }); return; }
    if (this.page === 'color') { this.color(k); return; } const isName = this.page === 'name', max = isName ? NAME_MAX : CODE_MAX, was = isName ? this.name : this.code; let v = was;
    if (k === 'ENTER') { if (isName) this.saveName(); else this.join(); return; }
    if (k === 'DELETE') v = v.slice(0, -1); else if (k === 'CLEAR') v = ''; else { const c = k === 'SPACE' ? ' ' : k; if (!isName && !/^[A-Z0-9]$/.test(c)) { this.say('Codes use letters and numbers only.'); return; } if (c === ' ' && (!v || v.endsWith(' '))) return; if (v.length >= max) { this.say(`That\u2019s the most that fits: ${max} characters.`); return; } v += c; }
    if (isName) { this.name = v; this.edited = true; } else this.code = v; this.say(ASK[this.page]);
  }
  private color(k: KeyId): void {
    if (/^[0-9]$/.test(k)) { const i = this.row; this.channel(i, Number(k)); this.row = (i + 1) % 3; } else if (k === 'DELETE') this.row = (this.row + 2) % 3; else if (k === 'ENTER' || k === 'SPACE') this.row = (this.row + 1) % 3; else if (k === 'CLEAR') { this.rgb = [0, 0, 0]; this.channel(0, 0); }
    else { const i = 'RGB'.indexOf(k); if (i >= 0) this.row = i; else this.say(ASK.color); }
  }
  private saveName(): void { const v = this.name.trim(); if (!v) { this.say('Type a name first.', 'bad'); return; } this.wait = { page: 'name', want: v }; this.edited = false; this.say('Saving.'); this.send({ t: 'name', name: v }); }
  private join(): void {
    const c = cleanCode(this.code); if (c.length < 3) { this.say('Codes have at least 3 letters or numbers.', 'bad'); return; } if (!this.online()) { this.say('There\u2019s no game server, so codes won\u2019t work right now.', 'bad'); return; }
    this.wait = { page: 'code', want: c }; this.say(`Going to ${c}.`); this.send({ t: 'join', code: c, open: true });
  }

  /** The server confirmed or changed the profile. */
  profile(p: Profile): void {
    this.rgb = nearestDigits(p.look.fur); if (this.wait?.page === 'name') { const ok = p.name === this.wait.want; this.wait = null; this.name = p.name; this.say(ok ? `Saved. You\u2019re ${p.name} now.` : 'That name isn\u2019t allowed. Try another.', ok ? 'good' : 'bad'); } else if (!this.edited) this.name = p.name;
  }
  /** The player is in this lobby now. */
  room(r: RoomInfo): void { if (this.wait?.want === ANY && r.public && this.page === 'code') { this.say(`You\u2019re in ${r.code}, a public lobby.`, 'good'); return; } if (this.wait?.page !== 'code' || r.code !== this.wait.want) return; this.wait = null; this.code = ''; this.say(r.count > 1 ? `You\u2019re in ${r.code}.` : `You opened ${r.code}. Friends can type it too.`, 'good'); }
  /** The lobby could not be joined. */
  refused(msg: string): void { if (this.wait?.page !== 'code') return; this.wait = null; this.say(msg, 'bad'); }
}
