// Renders the shop pictures (one transparent tile per cosmetic) from the game's own models.
// usage: node tools/icons.mjs [url of a running game] ; writes wear.png to the current folder; save it as client/public/assets/ui/wear.webp
import { writeFileSync } from 'node:fs';
import { chromium } from 'playwright-core';
const N = 256, url = process.argv[2] ?? 'http://localhost:8080/';
const b = await chromium.launch({ executablePath: '/opt/pw-browsers/chromium', args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--autoplay-policy=no-user-gesture-required'] });
const p = await b.newPage({ viewport: { width: 640, height: 480 } }); p.on('pageerror', (e) => console.log('PAGEERROR', e.message));
await p.goto(url + '?debug'); await p.waitForFunction(() => document.body.dataset.ready === '1' && globalThis.app?.lobby, null, { timeout: 90000 });
const data = await p.evaluate(async (N) => {
  app.skip = true; app.r.setAnimationLoop(null); const r = app.r, items = app.lobby.plinths[0].items, Scene = app.scene.constructor, Cam = app.camera.constructor, S = N * 3; r.setPixelRatio(1); r.setSize(S, S, false); r.toneMappingExposure = 1.35;
  const sheet = document.createElement('canvas'), cols = 5, rows = Math.ceil(items.length / cols); sheet.width = cols * N; sheet.height = rows * N; const out = sheet.getContext('2d'), grab = document.createElement('canvas'); grab.width = grab.height = S; const g = grab.getContext('2d', { willReadFrequently: true });
  const amb = app.lobby.plinths[0].amb, v = [[1.0, 0.92, 0.8], [0.35, 0.4, 0.5], [1.7, 1.6, 1.45], [0.25, 0.23, 0.2], [1.1, 1.05, 0.95], [1.1, 1.05, 0.95]]; amb.forEach((a, i) => a.set(...v[i]));
  for (let i = 0; i < items.length; i++) {
    const s = new Scene(), m = items[i].clone(); m.visible = true; s.add(m); const c = new Cam(21, 1, 0.05, 10); c.layers.enableAll(); c.position.set(i === items.length - 1 || i === items.length - 2 ? 0.5 : -0.5, 0.36, i >= items.length - 2 ? 1 : -1).setLength(1.32); c.lookAt(0, 0, 0); s.add(c); s.updateMatrixWorld(true);
    const px = []; for (const bg of [0x000000, 0xffffff]) { r.setRenderTarget(null); r.setClearColor(bg, 1); r.clear(); r.render(s, c); g.drawImage(r.domElement, 0, 0); px.push(g.getImageData(0, 0, S, S)); }
    const [k, w] = px; for (let q = 0; q < k.data.length; q += 4) { const a = Math.max(0, 255 - Math.max(w.data[q] - k.data[q], w.data[q + 1] - k.data[q + 1], w.data[q + 2] - k.data[q + 2])); for (let e = 0; e < 3; e++) k.data[q + e] = a ? Math.min(255, (k.data[q + e] * 255) / a) : 0; k.data[q + 3] = a; }
    let x0 = S, x1 = 0, y0 = S, y1 = 0; for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) if (k.data[(y * S + x) * 4 + 3] > 8) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
    g.putImageData(k, 0, 0); out.imageSmoothingQuality = 'high'; const z = (N * 0.92) / Math.max(x1 - x0, (y1 - y0) * 1.06), w2 = (x1 - x0) * z, h2 = (y1 - y0) * z; out.drawImage(grab, x0, y0, x1 - x0, y1 - y0, ((i % cols) + 0.5) * N - w2 / 2, (Math.floor(i / cols) + 0.5) * N - h2 / 2, w2, h2); g.clearRect(0, 0, S, S);
  }
  return sheet.toDataURL('image/png');
}, N);
writeFileSync('wear.png', Buffer.from(data.split(',')[1], 'base64')); await b.close(); console.log('ok');
