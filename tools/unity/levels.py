"""Baked .lvl maps -> Unity meshes, collision meshes per surface, visibility and light-probe data, and materials."""
import json, struct, sys
import numpy as np
from uy import *
import textures as X
SRC = os.path.join(ROOT, 'client', 'public', 'assets', 'levels')
LEVELS = dict(lobby='Lobby', yellow='YellowHalls', pipes='Pipeworks', baths='DrownedBaths')
SURFACES = ['Default', 'Carpet', 'Wallpaper', 'Concrete', 'Metal', 'Tile', 'Wood', 'Water', 'Wet', 'Climb', 'Bouncy', 'Fabric', 'Glass', 'Foliage']   # BeyondApe.Core.Surface
SHADER = BASE + '/Art/Shaders/'
def shader(n): return SHADER + n + '.shader'

class Lvl:
    """Reads one map and turns it into Unity's axes: z' = depth - z, triangles reversed."""
    def __init__(s, name):
        b = open(f'{SRC}/{name}.lvl', 'rb').read(); assert b[:4] == b'BAL1'; n = struct.unpack('<I', b[4:8])[0]; s.h = json.loads(b[8:8 + n]); s.b, s.o, s.name = b, 8 + n, name; s.W, s.D = s.h['size']
    def a(s, off, t, n): return np.frombuffer(s.b, t, n, s.o + off)
    def grid(s, k): g = s.h[k]; return s.a(g['o'], 'u1', g['nx'] * g['nz']).reshape(g['nz'], g['nx'])[::-1].copy()
    def flip(s, P): P = np.array(P, 'f8'); P[..., 2] = s.D - P[..., 2]; return P
    def pos(s, p): return V((float(p[0]), float(p[1]), s.D - float(p[2])))
    def col(s):
        c = s.h['col']; return s.flip(s.a(c['p'], '<f4', c['nv'] * 3).reshape(-1, 3)), s.a(c['i'], '<u4', c['nt'] * 3).reshape(-1, 3)[:, ::-1].copy(), s.a(c['s'], 'u1', c['nt']).copy(), s.a(c['q'], 'u1', c['nt']).copy()
    def chunk(s, c): p = s.h['pvs']; return (p['cz'] - 1 - c // p['cx']) * p['cx'] + c % p['cx']
    def data(s):
        """The .bytes file read by BeyondApe.Core.LevelFile: walkable grid, zones, visibility and light probes."""
        h = s.h; o = struct.pack('<I3f', 0x31564c42, s.W, s.D, s.col()[0][:, 1].min()); n = h['nav']; o += struct.pack('<iif', n['nx'], n['nz'], n['step']) + s.grid('nav').tobytes()
        z = h['zoneGrid']; o += struct.pack('<iif', z['nx'], z['nz'], z['cell']) + s.grid('zoneGrid').tobytes()
        p = h['pvs']; W = s.a(p['o'], 'u1', p['nx'] * p['nz'] * p['stride']).reshape(p['nz'], p['nx'], p['stride'])[::-1]; bits = np.unpackbits(W, axis=2, bitorder='little')[:, :, :p['cx'] * p['cz']].reshape(p['nz'], p['nx'], p['cz'], p['cx'])[:, :, ::-1].copy()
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
        if n.startswith('sign_'): return material(f'{BASE}/Art/Materials/Signs/{X.pascal(n[5:])}.mat', shader('Glow'), dict(_BaseMap=tex(f'{BASE}/Art/Textures/Signs/{X.pascal(n[5:])}.png')), dict(_Kind=0))
        kind = 1 if n.startswith('fluoro') else 2 if n == 'crt' else 0; return material(f'{BASE}/Art/Materials/Glow/{["Lamp", "Fluorescent", "Static"][kind]}.mat', shader('Glow'), {}, dict(_Kind=kind), keywords=[[], ['_KIND_PANEL'], ['_KIND_STATIC']][kind])
    if n in ('props', 'propsA'):
        a = n == 'propsA'; return material(f'{d}/Props{"Cutout" if a else ""}.mat', shader('World'), {**tex3(f'{T}/Levels/{N}Props'), **macro}, dict(**f, _Grime=.35, _Cull=0 if a else 2, _AlphaClip=int(a)), keywords=['_VERTEXLIT'] + (['_ALPHATEST_ON'] if a else []), queue=2450 if a else -1)
    if k == 'dc': return material(f'{d}/Decals.mat', shader('Decal'), dict(_BaseMap=tex(T + '/Surfaces/Decals.png'), **{q: w for q, w in tex3(T + '/Surfaces/Plaster').items() if q != '_BaseMap'}, **baked), dict(**f, _BumpScale=.15))
    q = h['materials'][n]; u = 65535 / 1024 * (1.7 if q['tex'] == 'carpet' else 1); t = q.get('tint') or [1, 1, 1]
    if isinstance(t, (int, str)): raise ValueError(t)
    return material(f'{d}/{X.pascal(n)}{"Baked" if k == "lm" else ""}.mat', shader('World'), {**tex3(f'{T}/Surfaces/{X.pascal(q["tex"])}'), **macro, **(baked if k == 'lm' else {})}, dict(**f, _RoughnessOffset=q.get('rough') or 0, _MetallicOffset=q.get('metal') or 0, _UVScale=u, _Grime=.8), dict(_BaseColor=screen(t)), keywords=[] if k == 'lm' else ['_VERTEXLIT'])

def build(name):
    """Writes the map's assets and returns what the scene needs: [(object name, mesh, material, chunk, kind)], [(surface, clear, mesh)]."""
    L = Lvl(name); h = L.h; U = LEVELS[name]; F = MeshFile(f'{BASE}/Art/Meshes/Levels/{U}.asset'); parts = []; mats = {}; seen = {}
    ce = np.array(h['center'])
    for m in h['meshes']:
        n = m['n']; P = L.flip(L.a(m['p'], '<i2', n * 4).reshape(n, 4)[:, :3] * .001 + ce); R = L.a(m['nr'], 'i1', n * 4).reshape(n, 4).copy(); R[:, 2] = -R[:, 2]
        uv = L.a(m['uv'], '<u2', n * 2).reshape(n, 2).astype('f8'); K = 1 if m['m'].startswith('props') or m['k'] in ('em', 'dc') else 1024
        if K == 1: uv = np.c_[uv[:, 0], 65535 - uv[:, 1]]                          # 0..1 across one picture
        else: w = 10240 if h['materials'][m['m']]['tex'] == 'carpet' else 1024; top = np.ceil(uv[:, 1].max() / w) * w; assert top - uv[:, 1].min() < 65537; uv = np.minimum(np.c_[uv[:, 0], top - uv[:, 1]], 65535)   # 1/1024 steps, shifted by whole tiles
        ch = {POS: (F32, P, 0), NRM: (SN8, R, 0), UV0: (UN16, uv, 0)}
        if 'lm' in m: q = L.a(m['lm'], '<u2', n * 2).reshape(n, 2).copy(); q[:, 1] = 65535 - q[:, 1]; ch[UV1] = (UN16, q, 0)
        if 'cl' in m: ch[COL] = (UN8, L.a(m['cl'], 'u1', n * 4).reshape(n, 4), 0)
        I = L.a(m['idx'], '<u4' if m['w'] else '<u2', m['i']).reshape(-1, 3)[:, ::-1]; c = L.chunk(m['c']); base = f'{c:02d} {X.pascal(m["m"])}'; seen[base] = seen.get(base, 0) + 1; nm = base + (f' {seen[base]}' if seen[base] > 1 else '')
        key = (m['k'], m['m'])
        if key not in mats: mats[key] = surface_material(L, m)
        parts.append((nm, F.add(nm, ch, I), mats[key], c, m['k']))
    F.save(); G = MeshFile(f'{BASE}/Art/Meshes/Levels/{U}Collision.asset'); P, I, s, q = L.col(); cols = []
    for su in np.unique(s):
        for clear in (0, 1):
            T = I[(s == su) & ((q == 0) == bool(clear))]
            if not len(T): continue
            w, inv = np.unique(np.round(P[T.reshape(-1)], 4), axis=0, return_inverse=True); T = inv.reshape(-1, 3); T = T[(T[:, 0] != T[:, 1]) & (T[:, 1] != T[:, 2]) & (T[:, 0] != T[:, 2])]; e = np.linalg.norm(np.cross(w[T[:, 1]] - w[T[:, 0]], w[T[:, 2]] - w[T[:, 0]]), axis=1); T = T[e > 1e-8]
            nm = SURFACES[su] + (' See-through' if clear else ''); cols.append((int(su), clear, G.add(nm, {POS: (F32, w, 0)}, T, readable=1)))
    G.save(); g = f'{BASE}/Levels/{U}.bytes'; write(g, L.data()); meta_text(g); return L, parts, cols, Ref(4900000, guid(g), 3)
if __name__ == '__main__':
    for n in sys.argv[1:] or LEVELS: L, p, c, _ = build(n); print(n, len(p), 'pieces', len(c), 'colliders')
