"""Baked .lvl maps -> Unity meshes, collision meshes per surface, visibility and light-probe data, and materials."""
import json, struct, sys
import numpy as np
from uy import *
import textures as X
SRC = os.path.join(ROOT, 'client', 'public', 'assets', 'levels')
OWN = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'levels')   # maps that differ from the browser version: the lobby has no mission desk, because you vote instead
LEVELS = dict(lobby='Lobby', yellow='YellowHalls', pipes='Pipeworks', baths='DrownedBaths', sandbox='Sandbox', sanctuary='Sanctuary', party='PartyRoom', simon='SimonSays', street='RedLight', lava='FloorIsLava', kitchen='HotPotato', lair='NightHouse', harvest='HollowHarvest')
SURFACES = ['Default', 'Carpet', 'Wallpaper', 'Concrete', 'Metal', 'Tile', 'Wood', 'Water', 'Wet', 'Climb', 'Bouncy', 'Fabric', 'Glass', 'Foliage']   # BeyondApe.Core.Surface
SHADER = BASE + '/Art/Shaders/'
def shader(n): return SHADER + n + '.shader'

class Lvl:
    """Reads one map and turns it into Unity's axes: z' = depth - z, triangles reversed."""
    def __init__(s, name):
        b = open(f'{OWN if os.path.exists(f"{OWN}/{name}.lvl") else SRC}/{name}.lvl', 'rb').read(); assert b[:4] == b'BAL1'; n = struct.unpack('<I', b[4:8])[0]; s.h = json.loads(b[8:8 + n]); s.b, s.o, s.name = b, 8 + n, name; s.W, s.D = s.h['size']; assert not (name == 'lobby' and s.h['markers'].get('console')), 'this lobby still has the desk for choosing a level: build it with NO_DESK=1'
    def a(s, off, t, n): return np.frombuffer(s.b, t, n, s.o + off)
    def grid(s, k): g = s.h[k]; return s.a(g['o'], 'u1', g['nx'] * g['nz']).reshape(g['nz'], g['nx'])[::-1].copy()
    def flip(s, P): P = np.array(P, 'f8'); P[..., 2] = s.D - P[..., 2]; return P
    def pos(s, p): return V((float(p[0]), float(p[1]), s.D - float(p[2])))
    def col(s):
        c = s.h['col']; return s.flip(s.a(c['p'], '<f4', c['nv'] * 3).reshape(-1, 3)), s.a(c['i'], '<u4', c['nt'] * 3).reshape(-1, 3)[:, ::-1].copy(), s.a(c['s'], 'u1', c['nt']).copy(), s.a(c['q'], 'u1', c['nt']).copy()
    def chunk(s, c): p = s.h['pvs']; n = p['cx'] * p['cz']; k, c = divmod(c, n); return k * n + (p['cz'] - 1 - c // p['cx']) * p['cx'] + c % p['cx']      # second layer: what stands out of doors
    def data(s):
        """The .bytes file read by BeyondApe.Core.LevelFile: walkable grid, zones, visibility and light probes."""
        h = s.h; o = struct.pack('<I3f', 0x31564c42, s.W, s.D, s.col()[0][:, 1].min()); n = h['nav']; o += struct.pack('<iif', n['nx'], n['nz'], n['step']) + s.grid('nav').tobytes()
        z = h['zoneGrid']; o += struct.pack('<iif', z['nx'], z['nz'], z['cell']) + s.grid('zoneGrid').tobytes()
        p = h['pvs']; W = s.a(p['o'], 'u1', p['nx'] * p['nz'] * p['stride']).reshape(p['nz'], p['nx'], p['stride'])[::-1]; la = p.get('layers', 1); bits = np.unpackbits(W, axis=2, bitorder='little')[:, :, :la * p['cx'] * p['cz']].reshape(p['nz'], p['nx'], la * p['cz'], p['cx']); bits = np.concatenate([bits[:, :, k * p['cz']:(k + 1) * p['cz']][:, :, ::-1] for k in range(la)], 2)
        bits[~bits.any((2, 3))] = 1   # nobody can stand there; show everything
        q = np.packbits(bits.reshape(p['nz'], p['nx'], -1), axis=2, bitorder='little'); o += struct.pack('<iifiii', p['nx'], p['nz'], p['cell'], p['cx'], p['cz'], q.shape[2]) + q.tobytes()
        g = h['probes']; ny = len(g['ys']); B = s.a(g['o'], 'u1', g['nx'] * g['nz'] * ny * 18).reshape(ny, g['nz'], g['nx'], 6, 3)[:, ::-1].copy()[:, :, :, [0, 1, 2, 3, 5, 4]]   # +z and -z swap
        return o + struct.pack('<iifi', g['nx'], g['nz'], g['step'], ny) + struct.pack(f'<{ny}f', *g['ys']) + B.tobytes()

def screen(t): return [12.92 * v if v <= .0031308 else 1.055 * v ** (1 / 2.4) - .055 for v in map(float, t)]   # linear light -> what Unity's colour picker shows
def tex3(stem): return dict(_BaseMap=tex(X.find(stem + 'Color')), _BumpMap=tex(X.find(stem + 'Normal')), _MaskMap=tex(X.find(stem + 'Mask')))
def surface_material(L, m):
    """Material asset for one mesh record; returns its reference."""
    h, N = L.h, X.pascal(L.name); d = f'{BASE}/Art/Materials/{LEVELS[L.name]}'; k, n = m['k'], m['m']; T = X.T
    baked = dict(_BakedMap=tex(X.find(f'{T}/Levels/{N}Light')), _BakedDirection=tex(X.find(f'{T}/Levels/{N}Direction'))); macro = dict(_MacroMap=tex(X.find(T + '/Surfaces/Macro'))); f = dict(_LightScale=h['lmScale'])
    if k == 'em':
        if n.startswith('sign_'): return material(f'{BASE}/Art/Materials/Signs/{X.pascal(n[5:])}.mat', shader('Glow'), dict(_BaseMap=tex(f'{BASE}/Art/Textures/Signs/{X.pascal(n[5:])}.png')), dict(_Kind=0), keywords=['_KIND_PLAIN'])
        kind = 1 if n.startswith('fluoro') else 2 if n == 'crt' else 0; return material(f'{BASE}/Art/Materials/Glow/{["Lamp", "Fluorescent", "Static"][kind]}.mat', shader('Glow'), {}, dict(_Kind=kind), keywords=[['_KIND_PLAIN', '_KIND_PANEL', '_KIND_STATIC'][kind]])
    if n in ('props', 'propsA'):
        a = n == 'propsA'; return material(f'{d}/Props{"Cutout" if a else ""}.mat', shader('World'), {**tex3(f'{T}/Levels/{N}Props'), **macro}, dict(**f, _VertexLit=1, _Grime=.35, _Cull=0 if a else 2, _AlphaClip=int(a)), keywords=['_VERTEXLIT'] + (['_ALPHATEST_ON'] if a else []), queue=2450 if a else -1)
    if k == 'dc': return material(f'{d}/Decals.mat', shader('Decal'), dict(_BaseMap=tex(T + '/Surfaces/Decals.png'), **{q: w for q, w in tex3(T + '/Surfaces/Plaster').items() if q != '_BaseMap'}, **baked), dict(**f, _BumpScale=.15))
    if k == 'bd': return material(f'{d}/Blood.mat', shader('Decal'), dict(**tex3(T + '/Surfaces/Blood'), **baked), dict(**f, _BumpScale=.9, _Tinted=1))
    q = h['materials'][n]; u = 65535 / 1024 * (1.7 if q['tex'] == 'carpet' else 1); t = q.get('tint') or [1, 1, 1]
    if isinstance(t, (int, str)): raise ValueError(t)
    if q.get('layers'):   # open ground: grass, and three more painted over it by the vertex colours
        l = [f'{T}/Surfaces/{X.pascal(a)}' for a in q['layers']]; g = tex3(f'{T}/Surfaces/{X.pascal(q["tex"])}'); return material(f'{d}/{X.pascal(n)}.mat', shader('Ground'), dict(_BaseMap=g['_BaseMap'], _BumpMap=g['_BumpMap'], **{f'_Layer{i + 1}Map': tex(X.find(a + 'Color')) for i, a in enumerate(l)}, **{f'_Layer{i + 1}Normal': tex(X.find(a + 'Normal')) for i, a in enumerate(l)}, **macro, **baked), dict(**f, _UVScale=65535 / 1024, _RockScale=.29, _Wet=q.get('wet') or .8), dict(_Tint=[*(np.array(q.get('tint') or (1, 1, 1)) * ((1.0, .98, .9) if q.get('tint') else 1)), 1]))
    return material(f'{d}/{X.pascal(n)}{"Baked" if k == "lm" else ""}.mat', shader('World'), {**tex3(f'{T}/Surfaces/{X.pascal(q["tex"])}'), **macro, **(baked if k == 'lm' else {})}, dict(**f, _RoughnessOffset=q.get('rough') or 0, _MetallicOffset=q.get('metal') or 0, _UVScale=u, _Grime=q.get('grime') or .8, _Wet=q.get('wet') or 0, _Decay=float(L.name == 'yellow' and n.startswith(('wallpaper', 'carpet', 'ceiltile'))), _VertexLit=int(k != 'lm')), dict(_BaseColor=screen(t)), keywords=[] if k == 'lm' else ['_VERTEXLIT'])

def corners(ms, light):
    """Rounded boxes come with bevelled edges but open corners. Closes each one with a triangle, lit like the edges around it. Returns how many."""
    from scipy.spatial import cKDTree; from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    groups = {}; made = 0
    for m in ms:
        if m['key'][0] not in ('em', 'dc', 'bd') and not m['key'][1].startswith('props'): groups.setdefault(m['key'][1], []).append(m)
    for g in groups.values():
        off = np.cumsum([0] + [len(m['ch'][POS][1]) for m in g]); P = np.concatenate([m['ch'][POS][1] for m in g]); T = np.concatenate([m['I'] + o for m, o in zip(g, off)]); tree = cKDTree(P); closed = []
        for near, least in ((.0025, 0), (.0062, .022)): made += _corners(g, off, P, T, tree.query_pairs(near, output_type='ndarray'), near, least, closed, light, coo_matrix, connected_components)
    for m in ms:
        for add in m.pop('more', []):
            n = len(m['ch'][POS][1]); m['ch'] = {c: (f, np.concatenate([a, np.asarray(add[c]).astype(a.dtype)]), s) for c, (f, a, s) in m['ch'].items()}; m['I'] = np.concatenate([m['I'], [[n, n + 1, n + 2]]])
    return made

def _corners(g, off, P, T, pr, near, least, closed, light, coo_matrix, connected_components):
    """One pass over one material: `near` is how far apart two edges may be and still meet, `least` the shortest edge to look at."""
    made = 0
    lab = connected_components(coo_matrix((np.ones(len(pr)), (pr[:, 0], pr[:, 1])), (len(P),) * 2), False)[1]; E = np.concatenate([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]); W = lab[E]; have = set(map(tuple, W.tolist()))
    open_ = {}
    for (a, b), (i, j) in zip(W.tolist(), E.tolist()):
        if a != b and (b, a) not in have and least < np.linalg.norm(P[i] - P[j]) < .09: open_.setdefault(a, []).append((b, i, j))
    done = set(); far = lambda e: np.linalg.norm(P[e[1]] - P[e[2]])
    def loops(path, start):
        if len(path) == 6: yield from ([path] if path[-1][0] == start else []); return
        for e in open_.get(path[-1][0], []):
            if e[0] not in [q[0] for q in path] and (e[0] != start or len(path) == 5): yield from loops(path + [e], start)
    for a, es in list(open_.items()):
        for e in es:
            for lp in loops([e], a):
                at = [P[q[1]] for q in lp]; k = frozenset(lab[q[1]] for q in lp)
                if k in done or max(np.linalg.norm(at[1] - (at[0] + at[2]) / 2), np.linalg.norm(at[3] - (at[2] + at[4]) / 2), np.linalg.norm(at[5] - (at[4] + at[0]) / 2)) > .002 + near: continue
                done.add(k); v = [lp[4][1], lp[2][1], lp[0][1]]; Q = P[v]; mid = Q.mean(0); own = lambda i: (g[np.searchsorted(off, i, 'right') - 1], i - off[np.searchsorted(off, i, 'right') - 1]); add = {}; has = lambda i: COL in own(i)[0]['ch']; both = [(lp[n][1], lp[n - 1][2]) for n in range(6)]; lit = [i for q in both for i in q if has(i)]; m = own(lit[0] if lit else v[0])[0]; ch = m['ch']
                if np.linalg.norm(np.cross(Q[1] - Q[0], Q[2] - Q[0])) < 1e-7 or least and any(np.linalg.norm(mid - c) < .008 for c in closed): continue
                closed.append(mid)
                get = lambda c, i: own(i)[0]['ch'][c][1][own(i)[1]]
                uva, uvb = get(UV0, lp[0][1]).astype('f8'), get(UV0, lp[0][2]).astype('f8'); per = np.linalg.norm(uvb - uva) / max(far(lp[0]), 1e-6); x = (Q[1] - Q[0]) / np.linalg.norm(Q[1] - Q[0]); y = Q[2] - Q[0]; y = y - x * (y @ x); y /= np.linalg.norm(y)
                u0 = np.clip(get(UV0, v[0]).astype('f8'), 0, 65535 - per * .15); add[UV0] = [u0 + per * np.array([(q - Q[0]) @ x, (q - Q[0]) @ y]) for q in Q]; low = np.min(add[UV0], 0); add[UV0] = np.clip(np.array(add[UV0]) - np.minimum(low, 0), 0, 65535)
                add[POS] = Q; add[NRM] = [get(NRM, i) for i in v]
                if UV1 in ch: c = sorted((float(light(get(UV1, q[1]))), n) for n, q in enumerate(lp)); add[UV1] = [get(UV1, lp[c[3][1]][1])] * 3
                if COL in ch: add[COL] = [next((get(COL, i) for i in both[n] if has(i)), np.mean([get(COL, i) for i in lit], 0)) for n in (4, 2, 0)]
                m.setdefault('more', []).append(add); made += 1
    return made

TUBE = np.array([[-3,-3,-2,-1,0,-1,-2,-2,-3],[-2,0,3,6,7,5,3,1,-2],[-1,4,11,15,14,12,9,3,-1],[0,6,12,18,20,18,13,6,1],[-1,3,9,13,16,14,11,4,-1],[-2,1,3,5,7,6,3,0,-2],[-3,-2,-2,-1,0,-1,-2,-3,-3]], 'f8') * .001 - .0165   # how far the glass of the old television lies behind its middle, bottom row first
def tube(ch, I):
    """A flat picture becomes a sheet that follows the glass, a hair in front of it."""
    P, R, uv, C = (ch[k][1] for k in (POS, NRM, UV0, COL)); ny, nx = TUBE.shape; x, y = (g.reshape(-1, 1) for g in np.meshgrid(np.linspace(0, 1, nx), np.linspace(0, 1, ny))); o = {k: [] for k in (POS, NRM, UV0, COL)}; T = []
    n = np.arange(nx * ny).reshape(ny, nx); quad = np.concatenate([np.stack([n[:-1, :-1], n[1:, 1:], n[:-1, 1:]], -1).reshape(-1, 3), np.stack([n[:-1, :-1], n[1:, :-1], n[1:, 1:]], -1).reshape(-1, 3)])
    for q in range(0, len(P), 4):
        a, u, v = P[q].astype('f8'), P[q + 1] - P[q].astype('f8'), P[q + 3] - P[q].astype('f8'); f = R[q, :3].astype('f8'); f /= np.linalg.norm(f); T.append(quad + len(o[POS]) * nx * ny)
        o[POS].append(a + x * u + y * v + TUBE.reshape(-1, 1) * f); o[NRM].append(np.repeat(R[q:q + 1], nx * ny, 0)); o[COL].append(np.repeat(C[q:q + 1], nx * ny, 0)); b = uv[q].astype('f8'); o[UV0].append(b + x * (uv[q + 1] - b) + y * (uv[q + 3] - b))
    T = np.concatenate(T); W = np.concatenate(o[POS]); g = np.cross(W[T[0, 1]] - W[T[0, 0]], W[T[0, 2]] - W[T[0, 0]]); w = P[I[0]].astype('f8'); T = T if g @ np.cross(w[1] - w[0], w[2] - w[0]) > 0 else T[:, ::-1]
    return {k: (ch[k][0], np.concatenate(o[k]).astype(ch[k][1].dtype), ch[k][2]) for k in o}, T

def shafts(L, F):
    """Cones of lit air under some of the lamps: one soft-edged mesh per square of the map."""
    got = {}
    for m in L.h['markers'].get('shaft', ()):
        x, y, z = L.pos(m['pos']); n = 22; a = np.linspace(0, 2 * np.pi, n + 1); c, s = np.cos(a), np.sin(a); e = .55; q = np.stack([np.sign(c) * np.abs(c) ** e, np.sign(s) * np.abs(s) ** e], 1); k = m['spread'] * .20; low = m['drop'] * .94; top = q * (m['w'] / 2, m['d'] / 2); r = np.stack([c, s], 1); bot = top * .8 + r * (low * k + min(m['w'], m['d']) * .1); N = np.c_[c, np.full(n + 1, k * .6), s]; N /= np.linalg.norm(N, axis=1, keepdims=True)
        P = np.r_[np.c_[x + top[:, 0], np.full(n + 1, y - .03), z + top[:, 1]], np.c_[x + bot[:, 0], np.full(n + 1, y - low), z + bot[:, 1]]]; U = np.r_[np.c_[a / 6.2832, np.zeros(n + 1)], np.c_[a / 6.2832, np.ones(n + 1)]]; R = np.c_[np.r_[N, N] * 127, np.full(2 * n + 2, m['zone'])]; C = np.tile(np.r_[np.clip(m['color'], 0, 1), min(1, m['power'] / 2)] * 255, (2 * n + 2, 1)); I = np.array([(j, n + 1 + j, j + 1, j + 1, n + 1 + j, n + 2 + j) for j in range(n)]).reshape(-1, 3)
        g = got.setdefault(L.chunk(int(m['pos'][2] // 8) * L.h['pvs']['cx'] + int(m['pos'][0] // 8)), [[], [], [], [], [], 0]); [g[i].append(v) for i, v in enumerate((P, R, U, C, I + g[5]))]; g[5] += 2 * n + 2
    mt = material(f'{BASE}/Art/Materials/Glow/Shaft.mat', shader('Shaft'), {}, dict(_Strength=1)); r = []
    for c, g in sorted(got.items()): P, R, U, C, I = (np.concatenate(v) for v in g[:5]); nm = f'{c:02d} Light Shafts'; r.append((nm, F.add(nm, {POS: (F32, P, 0), NRM: (SN8, np.round(R).astype('i1'), 0), UV0: (F32, U, 0), COL: (UN8, np.round(C).astype('u1'), 0)}, I), mt, c, 'sh'))
    return r

def join(L, ms):
    """Neighbouring squares share one piece where a material has little in each of them: a headset minds a thousand small things more than a few triangles it cannot see.
    A joined piece's square is its lowest corner, with the size of the block above bit 16; LevelFile.Visible reads it."""
    p = L.h['pvs']; n, cx = p['cx'] * p['cz'], p['cx']; out = list(ms)
    for size, most in ((4, 2500), (2, 5000)):
        G, left = {}, []
        for m in out:
            k, c = divmod(m['chunk'], n)
            if m['chunk'] >> 16: left.append(m)
            else: G.setdefault((m['key'], k, c // cx // size, c % cx // size), []).append(m)
        for (key, k, j, i), g in G.items():
            if len(g) == 1 or sum(len(m['I']) for m in g) > most: left += g; continue
            off = np.cumsum([0] + [len(m['ch'][POS][1]) for m in g]); corner = k * n + j * size * cx + i * size
            left.append(dict(name=f'{corner:02d} {X.pascal(key[1])} {key[0]} x{size}', key=key, chunk=corner | size << 16, ch={c: (f, np.concatenate([m['ch'][c][1] for m in g]), s) for c, (f, _, s) in g[0]['ch'].items()}, I=np.concatenate([m['I'] + o for m, o in zip(g, off)])))
        out = left
    print(f'{L.h["name"]}: {len(ms)} pieces joined into {len(out)}'); return out

def build(name):
    """Writes the map's assets and returns what the scene needs: [(object name, mesh, material, chunk, kind)], [(surface, clear, mesh)]."""
    L = Lvl(name); h = L.h; U = LEVELS[name]; F = MeshFile(f'{BASE}/Art/Meshes/Levels/{U}.asset'); parts = []; mats = {}; seen = {}; ms = []
    ce = np.array(h['center'])
    for m in h['meshes']:
        n = m['n']; P = L.flip(L.a(m['p'], '<i2', n * 4).reshape(n, 4)[:, :3] / m.get('st', 1000) + np.array(m.get('at', ce))); R = L.a(m['nr'], 'i1', n * 4).reshape(n, 4).copy(); R[:, 2] = -R[:, 2]
        uv = L.a(m['uv'], '<u2', n * 2).reshape(n, 2).astype('f8'); K = 1 if m['m'].startswith('props') or m['k'] in ('em', 'dc', 'bd') else 1024
        if K == 1: uv = np.c_[uv[:, 0], 65535 - uv[:, 1]]                          # 0..1 across one picture
        else: w = 10240 if h['materials'][m['m']]['tex'] == 'carpet' else 1024; top = np.ceil(uv[:, 1].max() / w) * w; assert top - uv[:, 1].min() < 65537; uv = np.minimum(np.c_[uv[:, 0], top - uv[:, 1]], 65535)   # 1/1024 steps, shifted by whole tiles
        ch = {POS: (F32, P, 0), NRM: (SN8, R, 0), UV0: (UN16, uv, 0)}
        if 'lm' in m: q = L.a(m['lm'], '<u2', n * 2).reshape(n, 2).copy(); q[:, 1] = 65535 - q[:, 1]; ch[UV1] = (UN16, q, 0)
        if 'cl' in m: ch[COL] = (UN8, L.a(m['cl'], 'u1', n * 4).reshape(n, 4), 0)
        I = L.a(m['idx'], '<u4' if m['w'] else '<u2', m['i']).reshape(-1, 3)[:, ::-1]; c = L.chunk(m['c']); base = f'{c:02d} {X.pascal(m["m"])}'; seen[base] = seen.get(base, 0) + 1; nm = base + (f' {seen[base]}' if seen[base] > 1 else '')
        key = (m['k'], m['m'])
        if key not in mats: mats[key] = surface_material(L, m)
        if m['m'] == 'crt': ch, I = tube(ch, I)
        ms.append(dict(name=nm, ch=ch, I=I, key=key, chunk=c))
    from PIL import Image; pic = np.asarray(Image.open(full(X.find(f'{X.T}/Levels/{X.pascal(name)}Light'))).convert('RGB')).astype('f8').sum(2); s = pic.shape
    n = corners(ms, lambda q: pic[min(int((1 - q[1] / 65535) * s[0]), s[0] - 1), min(int(q[0] / 65535 * s[1]), s[1] - 1)]); print(f'{name}: closed {n} box corners')
    for m in join(L, ms): parts.append((m['name'], F.add(m['name'], m['ch'], m['I']), mats[m['key']], m['chunk'], m['key'][0]))
    parts += shafts(L, F); F.save(); G = MeshFile(f'{BASE}/Art/Meshes/Levels/{U}Collision.asset'); P, I, s, q = L.col(); cols = []
    for su in np.unique(s):
        for clear in (0, 1):
            T = I[(s == su) & ((q == 0) == bool(clear))]
            if not len(T): continue
            w, inv = np.unique(np.round(P[T.reshape(-1)], 4), axis=0, return_inverse=True); T = inv.reshape(-1, 3); T = T[(T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2])]; e = np.linalg.norm(np.cross(w[T[:, 1]] - w[T[:, 0]], w[T[:, 2]] - w[T[:, 0]]), axis=1); T = T[e > 1e-8]
            nm = SURFACES[su] + (' See-through' if clear else ''); cols.append((int(su), clear, G.add(nm, {POS: (F32, w, 0)}, T, readable=1)))
    G.save(); g = f'{BASE}/Levels/{U}.bytes'; write(g, L.data()); meta_text(g); return L, parts, cols, Ref(4900000, guid(g), 3)
if __name__ == '__main__':
    for n in sys.argv[1:] or LEVELS: L, p, c, _ = build(n); print(n, len(p), 'pieces', len(c), 'colliders')
