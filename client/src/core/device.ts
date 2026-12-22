/**
 * What the page is running on, and how to read each kind of controller. No browser globals in here, so all of it can
 * be tested without a headset.
 */

/**
 * The released game runs on Quest 2, Quest 3S, Quest 3 and PC headsets through SteamVR.
 * `headset` is any other standalone headset; `handheld` is a phone or tablet.
 */
export type Device = 'quest2' | 'quest3' | 'pc' | 'headset' | 'handheld' | 'mac' | 'other';

export function identify(ua: string, touchPoints = 0): Device {
  // Pico's browser calls itself both "like Quest" and "OculusBrowser", so other makers go first.
  if (/\bPico|VIVE|\bHTC\b|Lynx|Magic ?Leap/i.test(ua)) return 'headset';
  if (/OculusBrowser|\bQuest\b/.test(ua)) {
    const m = /\bQuest(?: (\w+))?/.exec(ua); if (!m) return 'quest3'; // "Desktop site" mode leaves the model out.
    // Quest 3S reports itself as "Quest 3". A bare "Quest" is the 2019 model.
    return m[1] === '2' ? 'quest2' : m[1] === '3' || m[1] === '3S' ? 'quest3' : 'headset';
  }
  if (/Android|iPhone|iPad|iPod|Mobile/.test(ua)) return 'handheld';
  if (/Macintosh/.test(ua)) return touchPoints > 1 ? 'handheld' : 'mac'; // iPads say they are Macs.
  return /Windows NT|X11; (?!CrOS)|Linux/.test(ua) ? 'pc' : 'other';
}
export const supported = (d: Device): boolean => d === 'quest2' || d === 'quest3' || d === 'pc';

/** The refresh rate to ask for. Quest 2 has the least graphics power, so it gets the longest frame. */
export function pickRate(d: Device, rates: ArrayLike<number>): number | undefined {
  const r = Array.from(rates), want = d === 'quest2' ? [72, 80, 90] : [90, 80, 72]; return want.find((w) => r.includes(w)) ?? r[0];
}

/**
 * `face`: two face buttons (Touch, Reverb G2, Cosmos). `single`: one face button and a stick (Index, whose B button the
 * browser keeps for itself). `pad`: no face buttons, only a trackpad (Vive wands, first Windows Mixed Reality).
 */
export type PadStyle = 'face' | 'single' | 'pad';
const PADS = new Set(['htc-vive', 'windows-mixed-reality', 'microsoft-mixed-reality', 'samsung-odyssey', 'generic-trigger-squeeze-touchpad']);
export function padStyle(profiles: readonly string[], buttons: number): PadStyle {
  if (profiles[0] === 'valve-index') return 'single'; if (PADS.has(profiles[0] ?? '')) return 'pad';
  return buttons > 5 ? 'face' : buttons === 5 ? 'single' : 'pad';
}

export interface PadLike { readonly buttons: readonly ({ readonly value: number; readonly pressed: boolean; readonly touched: boolean } | null | undefined)[]; readonly axes: readonly number[] }
/** What the game wants from a controller, plus where a trackpad press began. */
export interface PadState { trigger: number; grip: number; squeeze: number; a: boolean; b: boolean; stickX: number; stickY: number; thumb: number; zone: '' | 'a' | 'b' | 'left' | 'right' }

/** Read any `xr-standard` gamepad: 0 trigger, 1 squeeze, 2 trackpad, 3 stick, 4 and 5 face buttons. */
export function readPad(style: PadStyle, g: PadLike, o: PadState): void {
  const B = g.buttons, val = (k: number): number => B[k]?.value ?? 0, on = (k: number): boolean => !!B[k]?.pressed;
  o.trigger = val(0); o.squeeze = val(1); o.stickX = g.axes[2] ?? 0; o.stickY = g.axes[3] ?? 0; o.a = on(4); o.b = on(5); o.thumb = B[2]?.touched || B[3]?.touched || B[4]?.touched || B[5]?.touched || on(4) ? 1 : 0;
  // An Index grip senses fingers resting on it, so it only counts as a grab once the browser calls it pressed.
  o.grip = style === 'single' ? (on(1) && o.squeeze > (o.grip > 0.5 ? 0.1 : 0.2) ? 1 : 0) : style === 'pad' && on(1) ? 1 : o.squeeze;
  if (style !== 'face') o.b ||= on(3);
  if (style !== 'pad') return;
  // A press belongs to the part of the pad where it began: sides turn, top is the lamp, bottom is menu or talk.
  if (!on(2)) o.zone = ''; else if (!o.zone) { const x = g.axes[0] ?? 0, y = g.axes[1] ?? 0; o.zone = Math.abs(x) > 0.4 && Math.abs(x) > Math.abs(y) ? (x < 0 ? 'left' : 'right') : y > 0 ? 'a' : 'b'; }
  if (o.zone === 'a') o.a = true; else if (o.zone === 'b') o.b = true; else if (o.zone) o.stickX = o.zone === 'left' ? -1 : 1;
}

/** How to say each control, for the controllers in the player's hands. */
export interface Controls { lamp: string; menu: string; turn: string; talk: string }
export function controls(style: PadStyle | 'bare', left: boolean): Controls {
  const m = left ? 'left' : 'right', o = left ? 'right' : 'left';
  if (style === 'bare') return { lamp: `Turn your ${o} palm up and pinch`, menu: `Turn your ${m} palm up and pinch`, turn: 'Turn around to turn', talk: 'Your microphone stays open' };
  if (style === 'single') return { lamp: 'Click either thumbstick', menu: `Press A on your ${m} controller`, turn: 'Turn with the right stick', talk: `Hold A on your ${o} controller to speak` };
  if (style === 'pad') return { lamp: 'Click the top of either trackpad', menu: `Click the bottom of your ${m} trackpad`, turn: 'Turn with the sides of the right trackpad', talk: `Hold the bottom of your ${o} trackpad to speak` };
  return { lamp: 'Press the upper face button', menu: `Press the lower face button on your ${m} hand`, turn: 'Turn with the right stick', talk: `Hold the lower face button on your ${o} hand to speak` };
}
