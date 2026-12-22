// Headless screenshots of a level. usage: node tools/shoot.mjs level outPrefix "x,y,z,yaw,pitch[,torch]" ... [--pow=5:0.02] [--exp=1]
import { createServer } from 'vite';
import { chromium } from 'playwright-core';
const a = process.argv.slice(2), flags = Object.fromEntries(a.filter((s) => s.startsWith('--')).map((s) => s.slice(2).split('='))), [level, out, ...shots] = a.filter((s) => !s.startsWith('--'));
const srv = await createServer({ configFile: 'vite.config.ts', server: { port: 5300 + (process.pid % 500), host: '127.0.0.1', watch: null, hmr: false }, logLevel: 'error', optimizeDeps: { include: ['three'] } });
await srv.listen();
const b = await chromium.launch({ executablePath: '/opt/pw-browsers/chromium', args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const p = await b.newPage({ viewport: { width: Number(flags.w ?? 960), height: Number(flags.h ?? 600) } });
p.on('console', (m) => { if (m.type() === 'error' || m.type() === 'warning') console.log(m.type(), m.text().slice(0, 1500)); }); p.on('pageerror', (e) => console.log('PAGEERROR', e.message));
await p.goto(`http://127.0.0.1:${srv.config.server.port}/${flags.char !== undefined ? "chars.html?char=" : "view.html?level="}${level}&${new URLSearchParams(Object.entries(flags).filter(([k]) => k !== "char"))}`);
await p.waitForFunction(() => window.ready, null, { timeout: 70000 }); const r = await p.evaluate(() => window.ready); if (r !== true) console.log(r);
else for (let i = 0; i < shots.length; i++) { console.log(shots[i], JSON.stringify(await p.evaluate((s) => window.shot(s), shots[i]))); await p.screenshot({ path: `${out}${i}.png` }); }
await b.close(); await srv.close(); process.exit(0);
