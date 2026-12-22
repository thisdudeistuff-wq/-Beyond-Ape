import { createHash, timingSafeEqual } from 'node:crypto';
import { createReadStream, existsSync, mkdirSync, readFileSync, statSync } from 'node:fs';
import { createServer, type IncomingMessage, type ServerResponse } from 'node:http';
import { extname, join, normalize, resolve } from 'node:path';
import { DatabaseSync } from 'node:sqlite';
import { constants, createGzip } from 'node:zlib';
import { WebSocketServer, type WebSocket } from 'ws';
import { LevelData } from '../shared/level/format.ts';
import { TICK_HZ, type C2S, type PlaceId, type Profile } from '../shared/net/protocol.ts';
import { Hub, newProfile, type ReportRecord, type Store } from '../shared/sim/hub.ts';
import { LevelSim } from '../shared/sim/nav.ts';

const ROOT = resolve(import.meta.dirname, '..'), PORT = Number(process.env['PORT'] ?? 8080), DATA = process.env['DATA_DIR'] ?? join(ROOT, 'data'), ADMIN = process.env['ADMIN_TOKEN'] ?? '';
const BUILD = resolve(ROOT, process.env['DIST_DIR'] ?? 'dist'), DIST = existsSync(join(BUILD, 'index.html')) ? BUILD : join(ROOT, 'client/public');
const log = (s: string): void => console.log(new Date().toISOString(), s);

class SqlStore implements Store {
  private readonly db: DatabaseSync; private readonly dirty = new Map<string, Profile>();
  constructor(path: string) { this.db = new DatabaseSync(path); this.db.exec(`PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL; CREATE TABLE IF NOT EXISTS players(id TEXT PRIMARY KEY, body TEXT NOT NULL, seen INTEGER NOT NULL); CREATE TABLE IF NOT EXISTS reports(n INTEGER PRIMARY KEY AUTOINCREMENT, at INTEGER, reason TEXT, room TEXT, place TEXT, reporter TEXT, reporter_name TEXT, target TEXT, target_name TEXT, handled INTEGER DEFAULT 0); CREATE INDEX IF NOT EXISTS by_target ON reports(target);`); setInterval(() => this.flush(), 2000).unref(); }
  /** Players are identified by the hash of a secret kept on their device; the secret itself is never stored. */
  load(token: string, name: string): Profile { const id = createHash('sha256').update('beyond-ape:' + token).digest('hex').slice(0, 20), live = this.dirty.get(id); if (live) return live; const r = this.db.prepare('SELECT body FROM players WHERE id=?').get(id) as { body: string } | undefined; if (r) return { ...newProfile(id, name), ...(JSON.parse(r.body) as Profile) }; const p = newProfile(id, name); this.save(p); return p; }
  save(p: Profile): void { this.dirty.set(p.id, p); }
  flush(): void { if (!this.dirty.size) return; const q = this.db.prepare('INSERT INTO players(id,body,seen) VALUES(?,?,?) ON CONFLICT(id) DO UPDATE SET body=excluded.body, seen=excluded.seen'); this.db.exec('BEGIN'); for (const p of this.dirty.values()) q.run(p.id, JSON.stringify(p), Date.now()); this.db.exec('COMMIT'); this.dirty.clear(); }
  report(r: ReportRecord): void { this.db.prepare('INSERT INTO reports(at,reason,room,place,reporter,reporter_name,target,target_name) VALUES(?,?,?,?,?,?,?,?)').run(r.at, r.reason, r.room, r.place, r.from, r.fromName, r.target, r.targetName); }
  reports(): unknown[] { return this.db.prepare('SELECT * FROM reports ORDER BY n DESC LIMIT 200').all(); }
}
mkdirSync(DATA, { recursive: true });
const store = new SqlStore(join(DATA, 'beyond-ape.db'));

const levels = new Map<PlaceId, Promise<LevelSim>>();
const level = (n: PlaceId): Promise<LevelSim> => { let p = levels.get(n); if (!p) { p = Promise.resolve().then(() => { const b = readFileSync(join(DIST, 'assets/levels', n + '.lvl')); return new LevelSim(new LevelData(b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength) as ArrayBuffer)); }); levels.set(n, p); } return p; };
const hub = new Hub({ level, store, now: () => Date.now(), log });

const TYPES: Record<string, string> = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript', '.css': 'text/css', '.json': 'application/json', '.webmanifest': 'application/manifest+json', '.wasm': 'application/wasm', '.png': 'image/png', '.jpg': 'image/jpeg', '.svg': 'image/svg+xml', '.woff2': 'font/woff2', '.ktx2': 'image/ktx2', '.m4a': 'audio/mp4', '.ogg': 'audio/ogg', '.webm': 'audio/webm', '.mp3': 'audio/mpeg' };
const same = (a: string, b: string): boolean => { const x = Buffer.from(a), y = Buffer.from(b); return x.length === y.length && timingSafeEqual(x, y); };
function serve(req: IncomingMessage, res: ServerResponse): void {
  const url = new URL(req.url ?? '/', 'http://x'); const json = (code: number, v: unknown): void => { res.writeHead(code, { 'content-type': 'application/json', 'cache-control': 'no-store' }); res.end(JSON.stringify(v)); };
  if (url.pathname === '/api/health') return json(200, { ok: true, players: hub.players.size, lobbies: hub.rooms.size });
  if (url.pathname === '/api/reports') return ADMIN && same(req.headers.authorization ?? '', 'Bearer ' + ADMIN) ? json(200, store.reports()) : json(403, { error: 'forbidden' });
  if (req.method !== 'GET' && req.method !== 'HEAD') { res.writeHead(405).end(); return; }
  let path: string; try { path = normalize(decodeURIComponent(url.pathname)); } catch { res.writeHead(400).end(); return; } if (path.endsWith('/')) path += 'index.html'; const file = join(DIST, path); if (!file.startsWith(DIST + '/') || !existsSync(file) || !statSync(file).isFile()) { res.writeHead(404, { 'content-type': 'text/plain' }).end('Not found'); return; }
  const st = statSync(file), tag = `"${st.size.toString(36)}-${Math.round(st.mtimeMs).toString(36)}"`, ext = extname(file), hashed = /\/assets\/[^/]+-[\w-]{8}\.\w+$/.test(path);
  const h: Record<string, string> = { 'content-type': TYPES[ext] ?? 'application/octet-stream', etag: tag, 'cache-control': hashed ? 'public, max-age=31536000, immutable' : 'no-cache', 'x-content-type-options': 'nosniff', 'permissions-policy': 'xr-spatial-tracking=(self), microphone=(self)', 'referrer-policy': 'no-referrer' };
  if (req.headers['if-none-match'] === tag) { res.writeHead(304, h).end(); return; } const zip = ['.js', '.css', '.html', '.json', '.wasm', '.lvl', '.msh', '.webmanifest'].includes(ext) && /\bgzip\b/.test(String(req.headers['accept-encoding'] ?? '')); if (zip) { h['content-encoding'] = 'gzip'; h['vary'] = 'accept-encoding'; } else h['content-length'] = String(st.size); res.writeHead(200, h); if (req.method === 'HEAD') { res.end(); return; }
  const s = createReadStream(file); s.on('error', () => res.destroy()); if (zip) s.pipe(createGzip({ level: constants.Z_BEST_SPEED })).pipe(res); else s.pipe(res);
}
const http = createServer(serve), wss = new WebSocketServer({ server: http, path: '/ws', maxPayload: 16384, perMessageDeflate: false }), byIp = new Map<string, number>();
wss.on('connection', (ws: WebSocket, req) => {
  const ip = String(req.headers['x-forwarded-for'] ?? req.socket.remoteAddress ?? '').split(',')[0]!.trim(), n = (byIp.get(ip) ?? 0) + 1; if (n > Number(process.env['MAX_PER_IP'] ?? 32)) { ws.close(1008, 'too many connections'); return; } byIp.set(ip, n); ws.binaryType = 'arraybuffer'; let alive = true;
  const h = hub.connect({ send: (m) => { if (ws.readyState === ws.OPEN) ws.send(JSON.stringify(m)); }, bin: (b) => { if (ws.readyState === ws.OPEN && ws.bufferedAmount < 262144) ws.send(b); }, close: () => ws.close() });
  ws.on('message', (d, bin) => { try { if (bin) h.binary(d as ArrayBuffer); else h.message(JSON.parse(Buffer.from(d as ArrayBuffer).toString()) as C2S); } catch { ws.close(1007, 'bad message'); } });
  const beat = setInterval(() => { if (!alive) { ws.terminate(); return; } alive = false; ws.ping(); }, 15000); ws.on('pong', () => { alive = true; }); ws.on('error', () => ws.terminate()); ws.on('close', (code) => { clearInterval(beat); h.closed(code === 1000 || code === 1001); const k = (byIp.get(ip) ?? 1) - 1; if (k > 0) byIp.set(ip, k); else byIp.delete(ip); });
});
let last = performance.now(); setInterval(() => { const t = performance.now(), dt = Math.min(0.12, (t - last) / 1000); last = t; hub.tick(dt); }, 1000 / TICK_HZ);
const stop = (): void => { store.flush(); process.exit(0); }; process.on('SIGTERM', stop); process.on('SIGINT', stop);
http.listen(PORT, () => log(`Beyond Ape is listening on http://localhost:${PORT} (serving ${DIST})`)); void level('lobby');
