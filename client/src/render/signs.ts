import * as THREE from 'three';

const DEF: Record<string, { w: number; h: number; draw: (c: CanvasRenderingContext2D, w: number, h: number) => void }> = {};
const FONT = '"Oswald","Arial Narrow",Impact,sans-serif';
function label(bg: string, fg: string, text: string, opt: { w?: number; h?: number; size?: number; font?: string; glow?: string; spacing?: number } = {}) {
  return {
    w: opt.w ?? 768, h: opt.h ?? 128, draw: (c: CanvasRenderingContext2D, w: number, h: number) => {
      c.fillStyle = bg; c.fillRect(0, 0, w, h); c.fillStyle = fg; c.textAlign = 'center'; c.textBaseline = 'middle';
      c.font = `${opt.font ?? '700'} ${opt.size ?? h * 0.72}px ${FONT}`; if (opt.glow) { c.shadowColor = opt.glow; c.shadowBlur = h * 0.22; }
      (c as unknown as { letterSpacing: string }).letterSpacing = `${opt.spacing ?? 6}px`;
      const lines = text.split('\n'); lines.forEach((l, i) => c.fillText(l, w / 2, h * ((i + 0.5) / lines.length) + h * 0.03)); if (opt.glow) lines.forEach((l, i) => c.fillText(l, w / 2, h * ((i + 0.5) / lines.length) + h * 0.03));
    },
  };
}
DEF['exit'] = label('#0b2a14', '#b9ffd0', 'EXIT', { glow: '#4dff8a', spacing: 40 });
DEF['yellow'] = label('#1a1405', '#ffe9a0', 'THE YELLOW HALLS', { glow: '#ffbf2a', w: 1024 });
DEF['pipes'] = label('#160a05', '#ffc8a0', 'THE PIPEWORKS', { glow: '#ff6a1a', w: 1024 });
DEF['baths'] = label('#04161a', '#c8fbff', 'THE DROWNED BATHS', { glow: '#20d6e6', w: 1024 });
DEF['shop'] = label('#1c0812', '#ffd3e4', 'ODDITIES', { glow: '#ff3b86', w: 1024, h: 192, spacing: 26 });
DEF['mirror'] = label('#0d0d14', '#e6e4ff', 'LOOK AT YOU', { glow: '#8a7dff', w: 1024 });
DEF['settings'] = label('#0b1014', '#d5ecff', 'SETTINGS', { glow: '#58a9ff' });
DEF['title'] = label('#0a0c08', '#f6ecd2', 'BEYOND APE', { glow: '#e8a33a', w: 1536, h: 256, spacing: 34 });
DEF['danger'] = label('#2a0503', '#ffb8a8', 'HIGH PRESSURE', { glow: '#ff3a1c' });
DEF['control'] = label('#141005', '#ffe2a6', 'CONTROL', { glow: '#ffae2e' });
DEF['depth'] = label('#e9efe9', '#17424c', 'DEPTH 4 M', { spacing: 10 });
DEF['nodive'] = label('#e9efe9', '#8d1d14', 'NO LIFEGUARD ON DUTY', { size: 66, spacing: 4 });
DEF['lift'] = label('#140a03', '#ffb648', '\u25B2 0', { w: 256, h: 128, glow: '#ff8a1c', spacing: 10 });
DEF['capacity'] = label('#e6dfcb', '#2a2620', 'MAXIMUM 12 APES', { w: 512, h: 128, size: 58, spacing: 1 });

// ---- travel posters and the lobby directory: drawn once into a canvas, shown in back-lit frames
type C2 = CanvasRenderingContext2D;
const poly = (c: C2, pts: number[], fill: string | CanvasGradient): void => { c.fillStyle = fill; c.beginPath(); c.moveTo(pts[0]!, pts[1]!); for (let i = 2; i < pts.length; i += 2) c.lineTo(pts[i]!, pts[i + 1]!); c.closePath(); c.fill(); };
const ramp = (c: C2, y0: number, y1: number, ...cs: string[]): CanvasGradient => { const g = c.createLinearGradient(0, y0, 0, y1); cs.forEach((k, i) => g.addColorStop(i / (cs.length - 1), k)); return g; };
const say = (c: C2, t: string, x: number, y: number, size: number, col: string, o: { font?: string; space?: number; align?: CanvasTextAlign; weight?: number; fit?: number } = {}): void => { c.fillStyle = col; c.textAlign = o.align ?? 'center'; c.textBaseline = 'alphabetic'; c.font = `${o.weight ?? 700} ${size}px ${o.font ?? FONT}`; (c as unknown as { letterSpacing: string }).letterSpacing = `${o.space ?? 2}px`; if (o.fit) { const m = c.measureText(t).width; if (m > o.fit) c.font = `${o.weight ?? 700} ${Math.floor((size * o.fit) / m)}px ${o.font ?? FONT}`; } c.fillText(t, x, y); };
const BODY = '"Barlow Condensed","Arial Narrow",sans-serif';
/** Paper grain and soft edge wear, so the print does not look like a screen. */
const age = (c: C2, w: number, h: number, seed: number): void => { let s = seed; const r = (): number => (s = (s * 16807) % 2147483647) / 2147483647; for (let i = 0; i < 2600; i++) { c.fillStyle = r() > 0.5 ? 'rgba(255,245,220,.05)' : 'rgba(20,12,0,.06)'; c.fillRect(r() * w, r() * h, 1 + r() * 3, 1 + r() * 3); } const g = c.createRadialGradient(w / 2, h / 2, Math.min(w, h) * 0.42, w / 2, h / 2, Math.hypot(w, h) * 0.56); g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(1, 'rgba(24,12,0,.34)'); c.fillStyle = g; c.fillRect(0, 0, w, h); };
/** Warm backing behind the shop's items: bright where the item floats, falling off to the frame. */
DEF['niche'] = { w: 256, h: 324, draw: (c, w, h) => { const g = c.createRadialGradient(w / 2, h * 0.62, 6, w / 2, h * 0.58, h * 0.66); g.addColorStop(0, '#ffe2ad'); g.addColorStop(0.35, '#dba45c'); g.addColorStop(0.75, '#7a4a20'); g.addColorStop(1, '#3a2210'); c.fillStyle = g; c.fillRect(0, 0, w, h); } };
/** Chalk on slate: soft strokes with the board showing through. */
DEF['chalk'] = { w: 512, h: 754, draw: (c, w, h) => {
  c.fillStyle = '#1b201d'; c.fillRect(0, 0, w, h); for (let i = 0; i < 26; i++) { c.fillStyle = 'rgba(210,215,205,.022)'; c.beginPath(); c.ellipse(w * ((i * 0.377) % 1), h * ((i * 0.619) % 1), 130, 34, i, 0, 7); c.fill(); }
  const I = '#e8e6da', Y = '#f0cf6a'; say(c, 'TODAY', w / 2, 112, 84, Y, { space: 10 }); c.strokeStyle = I; c.lineWidth = 5; c.lineCap = 'round'; c.beginPath(); c.moveTo(70, 142); c.quadraticCurveTo(w / 2, 158, w - 70, 140); c.stroke();
  ['Hats, lightly haunted', 'Specs for seeing exits', 'Scarves, one owner'].forEach((t, i) => say(c, t, w / 2, 222 + i * 62, 46, I, { font: BODY, weight: 600, space: 1, fit: w - 60 }));
  c.save(); c.translate(w / 2, 478); c.strokeStyle = Y; c.lineWidth = 9; c.beginPath(); c.arc(0, -70, 92, 0.35, Math.PI - 0.35); c.stroke(); c.beginPath(); c.arc(0, -104, 92, 0.62, Math.PI - 0.62); c.stroke(); c.restore();
  say(c, 'NO REFUNDS', w / 2, 612, 66, I, { space: 3 }); say(c, 'NO EXITS', w / 2, 690, 66, I, { space: 3 });
  let s = 77; const r = (): number => (s = (s * 16807) % 2147483647) / 2147483647; for (let i = 0; i < 5200; i++) { c.fillStyle = 'rgba(27,32,29,.55)'; c.fillRect(r() * w, r() * h, 1 + r() * 2.4, 1 + r() * 2); }
} };
const poster = (paper: string, ink: string, head: [string, string], line: string, art: (c: C2, w: number, h: number) => void, seed: number): { w: number; h: number; draw: (c: C2, w: number, h: number) => void } => ({
  w: 640, h: 960, draw: (c, w, h) => {
    c.shadowBlur = 0; c.fillStyle = paper; c.fillRect(0, 0, w, h); const m = 34, b = h * 0.7; c.save(); c.beginPath(); c.rect(m, m, w - 2 * m, b - m); c.clip(); art(c, w, b); c.restore(); c.strokeStyle = ink; c.lineWidth = 5; c.strokeRect(m, m, w - 2 * m, b - m);
    say(c, head[0], w / 2, b + 74, 44, ink, { space: 10, fit: w - 2 * m }); say(c, head[1], w / 2, b + 168, 104, ink, { space: 1, fit: w - 2 * m }); say(c, line, w / 2, b + 228, 36, ink, { font: BODY, weight: 600, space: 1, fit: w - 2 * m }); age(c, w, h, seed);
  },
});
DEF['poster_yellow'] = poster('#f0dc9c', '#3d2a0c', ['VISIT THE', 'YELLOW HALLS'], 'Six hundred million square miles. No exit.', (c, w, h) => {
  const x = w / 2, y = h * 0.5; c.fillStyle = '#d9b64a'; c.fillRect(0, 0, w, h); const room = (k: number): [number, number, number, number] => { const s = 1 / (1 + k * 0.72); return [x - w * 0.62 * s, y - h * 0.56 * s, x + w * 0.62 * s, y + h * 0.60 * s]; };
  for (let k = 0; k < 9; k++) { const [a, b, d, e] = room(k), [a2, b2, d2, e2] = room(k + 1), f = Math.min(1, k / 8), mix = (p: number[], q: number[]): string => `rgb(${p.map((v, i) => Math.round(v + (q[i]! - v) * f)).join()})`; poly(c, [a, b, d, b, d2, b2, a2, b2], mix([226, 205, 140], [120, 92, 34])); poly(c, [a, e, d, e, d2, e2, a2, e2], mix([165, 122, 44], [74, 52, 18])); poly(c, [a, b, a2, b2, a2, e2, a, e], mix([233, 190, 78], [110, 80, 26])); poly(c, [d, b, d2, b2, d2, e2, d, e], mix([208, 163, 58], [94, 68, 20])); const u = (b2 - b) * 0.3, l = (d - a) * 0.16, l2 = (d2 - a2) * 0.16; if (k % 2 === 0) poly(c, [x - l, b + u, x + l, b + u, x + l2, b2 - u * 0.5, x - l2, b2 - u * 0.5], '#fffbe2'); }
  const [a, b, d, e] = room(9); c.fillStyle = '#241804'; c.fillRect(a, b, d - a, e - b); c.fillStyle = '#0a0702'; const q = (e - b) / 60; c.save(); c.translate(x + 4, b + q * 6); c.scale(q, q); c.beginPath(); c.ellipse(0, 6, 3, 5, 0, 0, 7); c.fill(); c.fillRect(-2.6, 9, 5.2, 24); c.lineWidth = 1.7; c.strokeStyle = '#0a0702'; for (const s of [-1, 1]) { c.beginPath(); c.moveTo(s * 2, 12); c.lineTo(s * 8, 28); c.lineTo(s * 6, 48); c.moveTo(s * 1.6, 32); c.lineTo(s * 3.6, 53); c.stroke(); } c.restore();
}, 31);
DEF['poster_pipes'] = poster('#e9cfa8', '#3a1408', ['WARM ALL YEAR AT', 'THE PIPEWORKS'], 'Quiet hours are strictly enforced.', (c, w, h) => {
  c.fillStyle = ramp(c, 0, h, '#5e2412', '#b04a1c', '#e28a34'); c.fillRect(0, 0, w, h); for (let i = 0; i < 16; i++) { const a = -Math.PI / 2 + (i - 7.5) * 0.2; c.fillStyle = i % 2 ? 'rgba(255,196,96,.16)' : 'rgba(255,196,96,0)'; c.beginPath(); c.moveTo(w / 2, h * 0.62); c.arc(w / 2, h * 0.62, h, a, a + 0.2); c.fill(); }
  const pipe = (pts: number[], r: number, dark: string, mid: string, hi: string): void => { for (const [lw, col, off] of [[r * 2, dark, 0], [r * 1.5, mid, 0], [r * 0.34, hi, -r * 0.42]] as const) { c.strokeStyle = col; c.lineWidth = lw; c.lineJoin = 'round'; c.beginPath(); c.moveTo(pts[0]! + off, pts[1]! + off); for (let i = 2; i < pts.length; i += 2) c.lineTo(pts[i]! + off, pts[i + 1]! + off); c.stroke(); } };
  pipe([-20, h * 0.16, w * 0.24, h * 0.16, w * 0.24, h * 0.7], 24, '#2a0f08', '#7a2d16', '#e08a50'); pipe([w + 20, h * 0.28, w * 0.8, h * 0.28, w * 0.8, h * 0.7], 30, '#2a0f08', '#4d6e52', '#b9d8a8'); pipe([w * 0.62, -20, w * 0.62, h * 0.4], 18, '#2a0f08', '#8a3a1a', '#f0a860'); pipe([w * 0.4, -20, w * 0.4, h * 0.4], 13, '#2a0f08', '#8a3a1a', '#f0a860');
  const x = w / 2, y = h * 0.64, R = w * 0.33; c.fillStyle = '#220b05'; c.beginPath(); c.arc(x, y, R, 0, 7); c.fill(); c.fillStyle = '#7d2c14'; c.beginPath(); c.arc(x, y, R * 0.93, 0, 7); c.fill(); c.fillStyle = '#a13f1c'; c.beginPath(); c.arc(x - R * 0.06, y - R * 0.08, R * 0.8, 0, 7); c.fill(); for (let i = 0; i < 20; i++) { const a = (i * Math.PI) / 10; c.fillStyle = '#f0b070'; c.beginPath(); c.arc(x + Math.cos(a) * R * 0.865, y + Math.sin(a) * R * 0.865, 6, 0, 7); c.fill(); }
  c.fillStyle = '#1a0703'; c.beginPath(); c.arc(x, y, R * 0.5, 0, 7); c.fill(); const g = c.createRadialGradient(x, y, 4, x, y, R * 0.46); g.addColorStop(0, '#fff3b0'); g.addColorStop(0.5, '#ff9a2a'); g.addColorStop(1, '#a82a08'); c.fillStyle = g; c.beginPath(); c.arc(x, y, R * 0.44, 0, 7); c.fill(); c.fillStyle = '#1a0703'; for (let i = -2; i < 3; i++) c.fillRect(x + i * R * 0.18 - 5, y - R * 0.5, 10, R); c.fillRect(0, h * 0.96, w, h * 0.04);
}, 47);
DEF['poster_baths'] = poster('#dfe9dc', '#0f3b44', ['TAKE THE WATERS AT', 'DROWNED BATHS'], 'Please do not stop watching the statues.', (c, w, h) => {
  c.fillStyle = ramp(c, 0, h, '#bfe6e0', '#e8f4ea'); c.fillRect(0, 0, w, h); const y = h * 0.60; for (let r = 0; r < 2; r++) for (let i = -1; i < 5; i++) { const s = r ? 1 : 0.62, W = 156 * s, x = w / 2 + (i - 1.5) * W * 1.16, top = y - 250 * s; c.fillStyle = r ? '#f6fbf4' : '#a9d6d2'; if (r && (i === 1 || i === 2)) continue; c.fillRect(x - W * 0.58, top - 60 * s, W * 1.16, 310 * s); c.fillStyle = r ? '#1f7f86' : '#5fb0ae'; c.beginPath(); c.moveTo(x - W * 0.36, y); c.lineTo(x - W * 0.36, top + W * 0.36); c.arc(x, top + W * 0.36, W * 0.36, Math.PI, 0); c.lineTo(x + W * 0.36, y); c.fill(); c.fillStyle = r ? '#0c4b55' : '#3c8f90'; c.beginPath(); c.moveTo(x - W * 0.28, y); c.lineTo(x - W * 0.28, top + W * 0.4); c.arc(x, top + W * 0.4, W * 0.28, Math.PI, 0); c.lineTo(x + W * 0.28, y); c.fill(); }
  c.fillStyle = ramp(c, y, h, '#2fa7a6', '#0d5a66', '#06323e'); c.fillRect(0, y, w, h - y); for (let i = 0; i < 26; i++) { const t = i / 26, yy = y + 8 + (h - y) * t * t, l = 30 + t * 150, x = w / 2 + Math.sin(i * 7.3) * w * 0.4; c.strokeStyle = `rgba(226,255,248,${0.55 - t * 0.35})`; c.lineWidth = 2 + t * 5; c.beginPath(); c.moveTo(x - l, yy); c.quadraticCurveTo(x, yy + 6 + t * 8, x + l, yy); c.stroke(); }
  const x = w / 2, k = h / 640; c.fillStyle = '#fbfdf6'; c.beginPath(); c.ellipse(x, y - 78 * k, 40 * k, 50 * k, 0, 0, 7); c.fill(); poly(c, [x - 20 * k, y - 40 * k, x + 20 * k, y - 40 * k, x + 84 * k, y + 6 * k, x - 84 * k, y + 6 * k], '#fbfdf6'); c.fillStyle = '#cfe3da'; c.beginPath(); c.ellipse(x + 14 * k, y - 78 * k, 24 * k, 46 * k, 0, 0, 7); c.fill(); c.fillStyle = '#0d3a44'; for (const s of [-1, 1]) { c.beginPath(); c.ellipse(x + s * 15 * k, y - 84 * k, 8 * k, 5 * k, 0, 0, 7); c.fill(); } c.strokeStyle = '#0d3a44'; c.lineWidth = 2.5 * k; c.beginPath(); c.moveTo(x + 6 * k, y - 126 * k); c.lineTo(x + 14 * k, y - 108 * k); c.lineTo(x + 4 * k, y - 98 * k); c.stroke();
}, 59);
DEF['poster_map'] = poster('#f2e6cc', '#2b2015', ['NEW HERE?', 'USE YOUR ARMS'], 'No legs were promised.', (c, w, h) => {
  c.fillStyle = ramp(c, 0, h, '#1e3a34', '#3c6a55'); c.fillRect(0, 0, w, h); c.fillStyle = '#e9b24a'; c.beginPath(); c.arc(w / 2, h * 0.42, w * 0.33, 0, 7); c.fill(); c.fillStyle = '#14251f'; c.fillRect(0, h * 0.83, w, h * 0.17); const x = w / 2, y = h * 0.44, k = h / 640; c.strokeStyle = '#1c130c'; c.lineCap = 'round'; c.lineJoin = 'round';
  for (const s of [-1, 1]) { c.lineWidth = 50 * k; c.beginPath(); c.moveTo(x + s * 60 * k, y + 60 * k); c.lineTo(x + s * 158 * k, y + 104 * k); c.lineTo(x + s * 176 * k, y + 232 * k); c.stroke(); c.lineWidth = 20 * k; for (const f of [-1, 0, 1]) { c.beginPath(); c.moveTo(x + s * 176 * k + f * 15 * k, y + 236 * k); c.lineTo(x + s * 186 * k + f * 24 * k, y + 252 * k); c.stroke(); } }
  c.fillStyle = '#1c130c'; c.beginPath(); c.ellipse(x, y + 78 * k, 92 * k, 88 * k, 0, 0, 7); c.fill(); c.beginPath(); c.ellipse(x, y - 40 * k, 74 * k, 72 * k, 0, 0, 7); c.fill(); for (const s of [-1, 1]) { c.beginPath(); c.arc(x + s * 76 * k, y - 40 * k, 22 * k, 0, 7); c.fill(); } c.fillStyle = '#b98a62'; c.beginPath(); c.ellipse(x - 24 * k, y - 48 * k, 34 * k, 32 * k, 0, 0, 7); c.ellipse(x + 24 * k, y - 48 * k, 34 * k, 32 * k, 0, 0, 7); c.fill(); c.beginPath(); c.ellipse(x, y - 8 * k, 46 * k, 32 * k, 0, 0, 7); c.fill(); c.fillStyle = '#1c130c'; for (const s of [-1, 1]) { c.beginPath(); c.arc(x + s * 24 * k, y - 46 * k, 9 * k, 0, 7); c.fill(); c.beginPath(); c.arc(x + s * 9 * k, y - 18 * k, 4 * k, 0, 7); c.fill(); } c.lineWidth = 5 * k; c.beginPath(); c.arc(x, y - 14 * k, 24 * k, 0.5, 2.64); c.stroke();
  c.strokeStyle = '#f6ecd2'; c.lineWidth = 7 * k; for (const s of [-1, 1]) { const ax = x + s * 236 * k; c.beginPath(); c.moveTo(ax, y + 236 * k); c.lineTo(ax, y + 120 * k); c.moveTo(ax - 20 * k, y + 146 * k); c.lineTo(ax, y + 116 * k); c.lineTo(ax + 20 * k, y + 146 * k); c.stroke(); }
}, 71);
DEF['directory'] = {
  w: 1024, h: 1024, draw: (c, w, h) => {
    c.shadowBlur = 0; c.fillStyle = '#efe5cd'; c.fillRect(0, 0, w, h); say(c, 'THE CANOPY', 60, 118, 84, '#2b2015', { align: 'left', space: 6 }); say(c, 'You are here. Try to keep it that way.', 62, 170, 40, '#6d5a3c', { align: 'left', font: BODY, weight: 600, space: 0 });
    // the real floor plan, in metres
    const k = 19.4, ox = 62, oz = 208, R: [string, string, number, number, number, number][] = [['Canopy', '#c9b98f', 12, 10, 34, 30], ['Oddities', '#b5525f', 34, 10, 46, 20], ['Mirror hall', '#a98bc4', 34, 20, 46, 30], ['Lounge', '#c79a3e', 2, 20, 12, 30], ['Gym', '#6f8f9f', 2, 6, 12, 20], ['Departures', '#4f9a8d', 12, 2, 34, 10], ['Arrivals', '#d8c08a', 16, 30, 30, 38]];
    c.lineJoin = 'round'; for (const [n, col, x0, z0, x1, z1] of R) { c.fillStyle = col; c.strokeStyle = '#2b2015'; c.lineWidth = 7; c.beginPath(); c.rect(ox + (x0 - 1) * k, oz + (z0 - 1) * k, (x1 - x0) * k, (z1 - z0) * k); c.fill(); c.stroke(); say(c, n, ox + ((x0 + x1) / 2 - 1) * k, oz + ((z0 + z1) / 2 - 1) * k + (n === 'Canopy' ? 118 : 14), 42, '#1f170d', { font: BODY, weight: 700, space: 0 }); }
    c.fillStyle = '#efe5cd'; for (const [x0, z0, x1, z1] of [[33.4, 12, 34.6, 18], [33.4, 22, 34.6, 28], [11.4, 22, 12.6, 28], [11.4, 12, 12.6, 18], [14, 9.4, 32, 10.6], [18, 29.4, 28, 30.6]]) c.fillRect(ox + (x0! - 1) * k, oz + (z0! - 1) * k, (x1! - x0!) * k, (z1! - z0!) * k);
    c.fillStyle = '#3f6b3a'; c.beginPath(); c.arc(ox + 22 * k, oz + 19 * k, 56, 0, 7); c.fill(); c.fillStyle = '#2b4b28'; for (let i = 0; i < 7; i++) { c.beginPath(); c.arc(ox + 22 * k + Math.cos(i * 0.9) * 40, oz + 19 * k + Math.sin(i * 0.9) * 40, 17, 0, 7); c.fill(); }
    c.fillStyle = '#c23a22'; c.beginPath(); c.arc(ox + 15.9 * k, oz + 31.7 * k, 15, 0, 7); c.fill(); c.strokeStyle = '#c23a22'; c.lineWidth = 6; c.beginPath(); c.arc(ox + 15.9 * k, oz + 31.7 * k, 27, 0, 7); c.stroke(); say(c, 'You', ox + 13.7 * k, oz + 32.4 * k, 44, '#c23a22', { align: 'right', font: BODY, weight: 700, space: 0 }); age(c, w, h, 83);
  },
};

const cache = new Map<string, THREE.Texture>();
export function signTexture(id: string): THREE.Texture {
  let t = cache.get(id);
  if (!t) {
    const d = DEF[id] ?? label('#111', '#fff', id.toUpperCase());
    const c = document.createElement('canvas'); c.width = d.w; c.height = d.h;
    const paint = () => { d.draw(c.getContext('2d')!, d.w, d.h); if (t) t.needsUpdate = true; };
    t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.flipY = false; t.anisotropy = 4; paint();
    void document.fonts?.ready.then(paint);
    cache.set(id, t);
  }
  return t;
}
