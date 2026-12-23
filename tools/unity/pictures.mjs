// Draws everything the web game paints on canvases (signs, icons, key legends, wall scrawls) to PNG, and exports its built-in shapes.
// usage: node tools/unity/pictures.mjs <vite dev server url> <output folder>
import { mkdirSync, writeFileSync } from 'node:fs';
import { chromium } from 'playwright-core';
const [url, out] = process.argv.slice(2); mkdirSync(out + '/signs', { recursive: true }); mkdirSync(out + '/ui', { recursive: true });
const b = await chromium.launch({ executablePath: '/opt/pw-browsers/chromium' }), p = await b.newPage(); p.on('pageerror', (e) => console.log('PAGEERROR', e.message));
// Let this script reach the drawing functions that modules keep to themselves.
const open = { 'signs.ts': 'DEF', 'computer.ts': 'legends, keycaps, KEYS, PER, DECK', 'props.ts': 'scrawl, doorLeaf' };
await p.route(/\.ts(\?|$)/, async (r) => { const f = new URL(r.request().url()).pathname.split('/').pop(); if (!open[f]) return r.continue(); const a = await r.fetch(); await r.fulfill({ response: a, body: (await a.text()) + `\nexport { ${open[f]} };` }); });
await p.route(url + '/blank.html', (r) => r.fulfill({ contentType: 'text/html', body: '<!doctype html><link rel="stylesheet" href="/src/page.css"><body></body>' }));
await p.goto(url + '/blank.html');
const res = await p.evaluate(async () => {
  for (const f of ['500 40px Oswald', '700 40px Oswald', '500 40px "Barlow Condensed"', '600 40px "Barlow Condensed"', '700 40px "Barlow Condensed"', '400 40px Barlow', '600 40px Barlow']) { const l = await document.fonts.load(f); if (!l.length) throw new Error('no font ' + f); } await document.fonts.ready;
  const [S, C, P, U] = await Promise.all(['/src/render/signs.ts', '/src/game/computer.ts', '/src/game/props.ts', '/src/ui/panel.ts'].map((m) => import(m))), png = (c) => c.toDataURL('image/png').split(',')[1], mk = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return c; }, files = {};
  for (const [id, d] of Object.entries(S.DEF)) { const c = mk(d.w, d.h); d.draw(c.getContext('2d'), d.w, d.h); files['signs/' + id] = png(c); }
  const t = C.legends(); files['legends'] = png(t.image);
  { const a = mk(384 * 9, 448 * 4), g = a.getContext('2d'); for (let r = 0; r < 4; r++) for (let k = 0; k < 9; k++) { const c = mk(384, 448); P.scrawl(c, String(k + 1), r); g.drawImage(c, k * 384, r * 448); } files['scrawls'] = png(a); }
  for (const k of ['flag', 'mic', 'muted', 'crown', 'check', 'cross', 'amber', 'tape', 'lock', 'people', 'plus', 'door', 'back', 'gear', 'dot']) { const c = mk(128, 128), u = new U.Ui(c.getContext('2d'), 128, 128); u.icon(k, 64, 64, 120, '#ffffff'); files['ui/icon_' + k] = png(c); }
  { const c = mk(128, 128), g = c.getContext('2d'); g.translate(64, 64); g.scale(5, 5); g.fillStyle = '#fff'; g.beginPath(); g.arc(0, -2, 9, 0, 7); g.fill(); g.fillRect(-5, 4, 10, 6); g.globalCompositeOperation = 'destination-out'; g.beginPath(); g.arc(-3.5, -2, 2.4, 0, 7); g.arc(3.5, -2, 2.4, 0, 7); g.fill(); files['ui/icon_skull'] = png(c); }
  ['circle', 'square', 'triangle', 'hexagon'].forEach((n, k) => { const c = mk(128, 128), g = c.getContext('2d'); g.fillStyle = '#fff'; P.glyph(g, k, 64, k === 2 ? 72 : 64, 52); files['ui/shape_' + n] = png(c); });
  // Rounded boxes, stretched by Unity's 9-slicing: solid, and outlines for small and large corners.
  const round = (n, line) => { const c = mk(96, 96), g = c.getContext('2d'); g.beginPath(); const i = line / 2; g.roundRect(i, i, 96 - line, 96 - line, 32 - i); if (line) { g.lineWidth = line; g.strokeStyle = '#fff'; g.stroke(); } else { g.fillStyle = '#fff'; g.fill(); } files['ui/' + n] = png(c); }; round('box', 0); round('edge', 6.5); round('edge_thin', 3.6);
  { const c = mk(8, 8), g = c.getContext('2d'); g.fillStyle = '#fff'; g.fillRect(0, 0, 8, 8); files['ui/white'] = png(c); }
  const g = C.keycaps(), leaf = {}; for (const [k, w, h] of [['yellow', 0, 0]]) void k; const dump = (q) => ({ p: [...q.getAttribute('position').array], n: [...q.getAttribute('normal').array], u: [...q.getAttribute('uv').array], i: [...q.index.array] });
  return { files, caps: dump(g), keys: C.KEYS, per: C.PER, deck: C.DECK, leaf: { x: dump(P.doorLeaf(1, 1, 0.07)) } };
});
for (const [n, d] of Object.entries(res.files)) writeFileSync(`${out}/${n}.png`, Buffer.from(d, 'base64')); delete res.files;
// Lift doors at their real sizes.
const doors = JSON.parse(process.argv[4] ?? '{}'); res.leaf = await p.evaluate(async (doors) => { const P = await import('/src/game/props.ts'), o = {}; for (const [k, [w, h]] of Object.entries(doors)) { const q = P.doorLeaf(w, h, 0.07); o[k] = { p: [...q.getAttribute('position').array], n: [...q.getAttribute('normal').array], u: [...q.getAttribute('uv').array], i: [...q.index.array] }; } return o; }, doors);
writeFileSync(out + '/shapes.json', JSON.stringify(res)); await b.close(); console.log('ok');
