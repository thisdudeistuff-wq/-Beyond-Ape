import assert from 'node:assert/strict';
import test from 'node:test';
import { Typing } from '../client/src/game/typing.ts';
import type { C2S, Profile, RoomInfo } from '../shared/net/protocol.ts';

const profile = (name: string, fur = 0): Profile => ({ id: 'a', name, xp: 0, coins: 0, owned: [], look: { fur, hat: '', face: '', neck: '', back: '' }, tapes: [], eggs: [], stats: { games: 0, escapes: 0, rescues: 0, caught: 0 } });
const room = (code: string, count = 1): RoomInfo => ({ code, name: '', public: false, phase: 'lobby', map: 'yellow', difficulty: 0, hostPid: 1, count });
function desk(online = true): { t: Typing; sent: C2S[]; type: (s: string) => void } { const sent: C2S[] = [], t = new Typing((m) => sent.push(m), () => online); t.profile(profile('Ape123')); return { t, sent, type: (s) => { for (const k of s) t.press(k === ' ' ? 'SPACE' : k); } }; }

test('a name is edited from the current one and only saved on ENTER', () => {
  const { t, sent, type } = desk(); assert.equal(t.name, 'Ape123'); t.press('CLEAR'); type('BIG  KOKO'); assert.equal(t.name, 'BIG KOKO', 'no double spaces'); assert.equal(sent.length, 0); t.profile(profile('Ape123')); assert.equal(t.name, 'BIG KOKO', 'half-typed names survive other news'); t.press('DELETE'); type('O'); t.press('ENTER'); assert.deepEqual(sent, [{ t: 'name', name: 'BIG KOKO' }]); t.profile(profile('BIG KOKO')); assert.equal(t.tone, 'good');
  type('XXXXXXXXXXXXXXXX'); assert.equal(String(t.name).length, 16); t.press('CLEAR'); t.press('ENTER'); assert.equal(t.tone, 'bad'); assert.equal(sent.length, 1, 'an empty name is not sent');
});
test('a refused name says so and shows the name you really have', () => { const { t, type } = desk(); t.press('CLEAR'); type('RUDE'); t.press('ENTER'); t.profile(profile('Ape777')); assert.equal(t.name, 'Ape777'); assert.equal(t.tone, 'bad'); });
test('three digits set a color, one channel after another, and apply at once', () => {
  const { t, sent, type } = desk(); t.press('COLOR'); t.press('CLEAR'); sent.length = 0; type('904'); assert.deepEqual(sent.map((m) => (m.t === 'equip' ? m.id : 0)), [1900, 1900, 1904]); assert.deepEqual(t.rgb, [9, 0, 4]); assert.equal(t.row, 0, 'back to red'); t.press('B'); type('7'); assert.deepEqual(t.rgb, [9, 0, 7]); type('Q'); assert.deepEqual(t.rgb, [9, 0, 7], 'letters do nothing');
});
test('codes join on ENTER, report what happened and need a server', () => {
  const { t, sent, type } = desk(); t.press('CODE'); type('AB'); t.press('ENTER'); assert.equal(sent.length, 0); assert.equal(t.tone, 'bad'); type('- C1'); assert.equal(t.code, 'ABC1', 'only letters and numbers'); t.press('ENTER'); assert.deepEqual(sent, [{ t: 'join', code: 'ABC1', open: true }]); t.room(room('ZZZZ')); assert.equal(t.code, 'ABC1', 'still waiting'); t.room(room('ABC1', 3)); assert.equal(t.tone, 'good'); assert.equal(t.code, ''); type('FULL'); t.press('ENTER'); t.refused('That lobby is full.'); assert.equal(t.note, 'That lobby is full.'); assert.equal(t.tone, 'bad');
  const off = desk(false); off.t.press('CODE'); off.type('MONKE'); off.t.press('ENTER'); assert.equal(off.sent.length, 0); assert.equal(off.t.tone, 'bad'); off.t.press('PUBLIC'); assert.equal(off.sent.length, 0); t.press('PUBLIC'); assert.deepEqual(sent.at(-1), { t: 'quick' }); t.room(room('PRIV')); assert.notEqual(t.tone, 'good', 'still in the private lobby'); t.room({ ...room('OPEN', 4), public: true }); assert.equal(t.tone, 'good'); assert.match(t.note, /OPEN/);
});
