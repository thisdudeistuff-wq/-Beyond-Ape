import assert from 'node:assert/strict';
import { test } from 'node:test';
import { controls, identify, padStyle, pickRate, readPad, supported, type PadState } from '../client/src/core/device.ts';

const quest = (model: string): string => `Mozilla/5.0 (X11; Linux x86_64; ${model}) AppleWebKit/537.36 (KHTML, like Gecko) OculusBrowser/39.2.0.0.56.754450099 Chrome/136.0.7103.177 VR Safari/537.36`;
test('Quest 2, 3S, 3 and Windows PCs may play', () => {
  assert.equal(identify(quest('Quest 2')), 'quest2'); assert.equal(identify(quest('Quest 3')), 'quest3'); assert.equal(identify(quest('Quest 3S')), 'quest3');
  assert.equal(identify('Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) OculusBrowser/39.2.0.0 Chrome/136.0.7103.177 Safari/537.36'), 'quest3', 'a Quest showing desktop sites');
  assert.equal(identify('Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36'), 'pc'); assert.equal(identify('Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36 Edg/140.0.0.0', 10), 'pc', 'a PC with a touch screen');
  for (const d of ['quest2', 'quest3', 'pc'] as const) assert.ok(supported(d));
});
test('everything else is turned away', () => {
  const no: [string, string, number?][] = [
    ['headset', quest('Quest')], ['headset', quest('Quest Pro')], ['headset', quest('Quest 4')],
    ['headset', 'Mozilla/5.0 (X11; Linux x86_64; PICO 4 OS5.4.0 like Quest) AppleWebKit/537.36 (KHTML, like Gecko) PicoBrowser/3.3.38 Chrome/105.0.5195.68 VR Safari/537.36 OculusBrowser/7.0'],
    ['headset', 'Mozilla/5.0 (Linux; Android 10; VIVE Focus 3) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/107.0.0.0 Safari/537.36'],
    ['handheld', 'Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1', 5], ['handheld', 'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15', 5],
    ['handheld', 'Mozilla/5.0 (Linux; Android 15; Pixel 9) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Mobile Safari/537.36', 5], ['mac', 'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36'],
    ['other', 'Mozilla/5.0 (X11; CrOS x86_64 14541.0.0) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36'],
  ];
  for (const [d, ua, n] of no) { assert.equal(identify(ua, n), d, ua); assert.ok(!supported(identify(ua, n))); }
});
test('Quest 2 asks for a steady 72 frames, faster headsets for 90', () => { const r = new Float32Array([72, 80, 90, 120]); assert.equal(pickRate('quest2', r), 72); assert.equal(pickRate('quest3', r), 90); assert.equal(pickRate('quest3', [60]), 60); assert.equal(pickRate('pc', []), undefined); });

type Btn = [value: number, pressed?: boolean];
const state = (): PadState => ({ trigger: 0, grip: 0, squeeze: 0, a: false, b: false, stickX: 0, stickY: 0, thumb: 0, zone: '' });
const pad = (n: number, at: Record<number, Btn>, axes = [0, 0, 0, 0]): Parameters<typeof readPad>[1] => ({ axes, buttons: Array.from({ length: n }, (_, i) => ({ value: at[i]?.[0] ?? 0, pressed: at[i]?.[1] ?? (at[i]?.[0] ?? 0) > 0.5, touched: i in at })) });
test('each kind of controller is recognised', () => {
  for (const [p, n, s] of [['meta-quest-touch-plus', 7, 'face'], ['oculus-touch-v3', 7, 'face'], ['hp-mixed-reality', 6, 'face'], ['htc-vive-cosmos', 7, 'face'], ['valve-index', 5, 'single'], ['valve-index', 6, 'single'], ['htc-vive', 3, 'pad'], ['samsung-odyssey', 4, 'pad'], ['generic-trigger-squeeze-touchpad-thumbstick', 4, 'pad'], ['something-new', 6, 'face']] as const) assert.equal(padStyle([p, 'generic-trigger-squeeze'], n), s, p);
});
test('Touch controllers: grip stays analogue, two face buttons, and a stick click does nothing', () => {
  const o = state(); readPad('face', pad(7, { 0: [0.8], 1: [0.4], 3: [1], 5: [1] }, [0, 0, -0.9, 0.1]), o); assert.deepEqual([o.trigger, o.grip, o.a, o.b, o.stickX], [0.8, 0.4, false, true, -0.9]); readPad('face', pad(7, { 3: [1] }), o); assert.ok(!o.a && !o.b);
});
test('Index: resting fingers are not a grab, a squeeze is, and a stick click is the lamp', () => {
  const o = state(); readPad('single', pad(5, { 1: [0.9, false] }), o); assert.equal(o.grip, 0); readPad('single', pad(5, { 1: [0.1, true] }), o); assert.equal(o.grip, 0, 'touching without force');
  readPad('single', pad(5, { 1: [0.3, true] }), o); assert.equal(o.grip, 1); readPad('single', pad(5, { 1: [0.15, true] }), o); assert.equal(o.grip, 1, 'holds on while the squeeze eases'); readPad('single', pad(5, { 1: [0.05, false] }), o); assert.equal(o.grip, 0);
  readPad('single', pad(5, { 3: [1], 4: [1] }), o); assert.ok(o.a && o.b);
});
test('Vive wands: every control fits on the trackpad, and a press keeps its meaning if the thumb slides', () => {
  const o = state(), at = (x: number, y: number, down = true): PadState => { readPad('pad', pad(3, { 2: [down ? 1 : 0] }, [x, y]), o); return o; };
  at(0.9, 0, false); assert.equal(o.stickX, 0, 'a resting thumb does not turn you'); at(0.8, 0.2); assert.equal(o.stickX, 1); at(0, 0, false); at(-0.8, 0.2); assert.equal(o.stickX, -1); at(0, 0, false);
  at(0.1, -0.8); assert.ok(o.b && !o.a); at(0.1, 0.8); assert.ok(o.b && !o.a, 'still the lamp'); at(0, 0, false); assert.ok(!o.b); at(0.1, 0.8); assert.ok(o.a && !o.b); readPad('pad', pad(3, { 1: [1] }), o); assert.equal(o.grip, 1);
});
test('instructions name the right hand', () => { assert.match(controls('single', true).menu, /A on your left/); assert.match(controls('pad', true).talk, /right trackpad/); assert.match(controls('face', false).menu, /right hand/); assert.match(controls('bare', true).lamp, /right palm/); });
