import type { Look } from '../net/protocol.ts';

/** Everything the shop sells. Client visuals are keyed by the same ids. */
export interface Cosmetic { id: string; slot: 'hat' | 'face' | 'neck' | 'back'; name: string; price: number; level: number; blurb: string }
export const COSMETICS: Cosmetic[] = [
  { id: 'hardhat', slot: 'hat', name: 'Site Helmet', price: 120, level: 1, blurb: 'Someone else was sent down here first.' },
  { id: 'fisher', slot: 'hat', name: 'Fisherman\u2019s Hat', price: 90, level: 1, blurb: 'Smells of a lake that is not on any map.' },
  { id: 'beanie', slot: 'hat', name: 'Lost & Found Beanie', price: 60, level: 1, blurb: 'Hand-knitted. The label is just your name.' },
  { id: 'tophat', slot: 'hat', name: 'The Undertaker', price: 260, level: 3, blurb: 'Formal wear for informal endings.' },
  { id: 'crown', slot: 'hat', name: 'Paper-Thin Crown', price: 600, level: 6, blurb: 'King of a very long corridor.' },
  { id: 'cap', slot: 'hat', name: 'Night Shift Cap', price: 80, level: 1, blurb: 'Employee of the month, forty months running.' },
  { id: 'gasmask', slot: 'face', name: 'Filter Mask', price: 340, level: 4, blurb: 'The filter is still warm.' },
  { id: 'specs', slot: 'face', name: 'Reading Glasses', price: 110, level: 1, blurb: 'You can almost read the wallpaper.' },
  { id: 'phones', slot: 'face', name: 'Big Headphones', price: 180, level: 2, blurb: 'Not recommended in the Pipeworks.' },
  { id: 'bowtie', slot: 'neck', name: 'Velvet Bow Tie', price: 70, level: 1, blurb: 'Always dress for the exit you want.' },
  { id: 'scarf', slot: 'neck', name: 'Long Red Scarf', price: 140, level: 2, blurb: 'Easy to follow. Easy to be followed.' },
  { id: 'medal', slot: 'neck', name: 'Survivor\u2019s Medal', price: 400, level: 5, blurb: 'Awarded to whoever was left.' },
  { id: 'backpack', slot: 'back', name: 'Expedition Pack', price: 220, level: 2, blurb: 'Contains rope, crackers and somebody\u2019s diary.' },
  { id: 'lifebuoy', slot: 'back', name: 'Municipal Lifebuoy', price: 240, level: 3, blurb: 'Property of the Drowned Baths. Please return.' },
];
export const FURS: { name: string; color: [number, number, number] }[] = [
  { name: 'Umber', color: [0.42, 0.27, 0.17] }, { name: 'Charcoal', color: [0.13, 0.13, 0.14] }, { name: 'Rust', color: [0.62, 0.23, 0.08] }, { name: 'Ash', color: [0.55, 0.54, 0.52] },
  { name: 'Honey', color: [0.85, 0.55, 0.18] }, { name: 'Moss', color: [0.22, 0.36, 0.14] }, { name: 'Lagoon', color: [0.06, 0.38, 0.46] }, { name: 'Midnight', color: [0.08, 0.10, 0.34] },
  { name: 'Plum', color: [0.33, 0.08, 0.30] }, { name: 'Rose', color: [0.86, 0.33, 0.42] }, { name: 'Bone', color: [0.92, 0.87, 0.76] }, { name: 'Hazard', color: [0.95, 0.74, 0.03] },
];
/** A colour typed on the lobby computer: red, green and blue from 0 to 9, stored as one number above every ready-made fur. */
const TYPED = 1000;
export const typedFur = (r: number, g: number, b: number): number => TYPED + r * 100 + g * 10 + b;
export const furDigits = (fur: number): [number, number, number] | null => (fur >= TYPED && fur < TYPED * 2 ? [Math.floor(fur / 100) % 10, Math.floor(fur / 10) % 10, fur % 10] : null);
/** Linear colour of any fur. Even 000 keeps a little light, so a black ape still has a shape. */
export function furColor(fur: number): [number, number, number] { const d = furDigits(fur); if (!d) return (FURS[fur] ?? FURS[0]!).color; const k = (v: number): number => 0.02 + 0.9 * (v / 9) ** 2.2; return [k(d[0]), k(d[1]), k(d[2])]; }
/** The typed colour closest to any fur, so the computer can start from what the player is wearing. */
export function nearestDigits(fur: number): [number, number, number] { const d = furDigits(fur); if (d) return d; const k = (v: number): number => Math.max(0, Math.min(9, Math.round(9 * (Math.max(0, v - 0.02) / 0.9) ** (1 / 2.2)))), c = furColor(fur); return [k(c[0]), k(c[1]), k(c[2])]; }
export const cosmetic = (id: string): Cosmetic | undefined => COSMETICS.find((c) => c.id === id);
/** Total experience needed to reach a level. */
export const xpFor = (level: number): number => Math.round(120 * (level - 1) + 40 * (level - 1) ** 2);
export function levelOf(xp: number): number { let l = 1; while (l < 99 && xp >= xpFor(l + 1)) l++; return l; }

/** Drop anything from a requested look that the profile does not own. */
export function sanitizeLook(l: Partial<Look> | undefined, owned: readonly string[]): Look {
  const has = (id: unknown, slot: string): string => (typeof id === 'string' && owned.includes(id) && cosmetic(id)?.slot === slot ? id : '');
  const f = Number(l?.fur) | 0, fur = furDigits(f) || (f >= 0 && f < FURS.length) ? f : 0;
  return { fur, hat: has(l?.hat, 'hat'), face: has(l?.face, 'face'), neck: has(l?.neck, 'neck'), back: has(l?.back, 'back') };
}
export const TAPES: Record<string, { title: string; text: string }> = {
  y0: { title: 'Tape 1: The First Door', text: 'I counted the lights on the way in. Two hundred and six. On the way back there were two hundred and seven.' },
  y1: { title: 'Tape 2: Wallpaper', text: 'The pattern repeats every twenty centimetres except behind you. Do not check.' },
  y2: { title: 'Tape 3: It Peeks', text: 'It stands very straight when it thinks you have not noticed. If you look, it leaves. The third time, it does not leave.' },
  y3: { title: 'Tape 4: Climbing', text: 'It hates the shelves in the Well. It can reach most of them. Most.' },
  p0: { title: 'Tape 5: Quiet Hands', text: 'Put your palms down slowly. The Hark hears a slap from three rooms away and a whisper from one.' },
  p1: { title: 'Tape 6: Order of Operations', text: 'Red, or was it blue? The board knows. The board always knows. Read it before you touch the wheels.' },
  p2: { title: 'Tape 7: Bottles', text: 'Glass is the only thing down here on our side. Throw it far, then go the other way.' },
  p3: { title: 'Tape 8: Steam', text: 'It cannot hear in the steam. Neither can you.' },
  b0: { title: 'Tape 9: Opening Hours', text: 'The Baths have been closed since before they were built. The water is still warm.' },
  b1: { title: 'Tape 10: Blinking', text: 'We took turns. One watches, two walk. It worked until someone wanted to see what we were all looking at.' },
  b2: { title: 'Tape 11: Four Notes', text: 'The floor sings four notes. Sing them back. The drain listens better than we do.' },
  b3: { title: 'Tape 12: The Canopy', text: 'If you hear birds, follow them. There is a tree at the top of all this. I left you a banana.' },
};
