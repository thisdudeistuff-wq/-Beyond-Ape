"""Sculpted characters and prop kits (.msh) -> Unity meshes with level-of-detail variants, plus their materials."""
import json, struct, sys
import numpy as np
from uy import *
import textures as X
from levels import shader, tex3
SRC = os.path.join(ROOT, 'client', 'public', 'assets', 'chars'); OWN = os.path.join(ROOT, 'tools', 'unity', 'chars')      # OWN: only in the Unity game
def z(p): return (float(p[0]), float(p[1]), -float(p[2]))
class Msh:
    def __init__(s, name):
        b = open(f'{OWN if os.path.exists(f"{OWN}/{name}.msh") else SRC}/{name}.msh', 'rb').read(); assert b[:4] == b'BAM1'; n = struct.unpack('<I', b[4:8])[0]; s.h = h = json.loads(b[8:8 + n]); a = lambda o, t, c, w: np.frombuffer(b, t, c * w, 8 + n + o).reshape(c, w); N = h['n']; s.name = name
        s.P = a(h['p'], '<f4', N, 3).astype('f8') * [1, 1, -1]; s.N = a(h['nr'], 'i1', N, 4)[:, :3] / 127.0 * [1, 1, -1]; s.N /= np.maximum(np.linalg.norm(s.N, axis=1), 1e-6)[:, None]; u = a(h['uv'], '<u2', N, 2) / 65535.0; s.uv = np.c_[u[:, 0], 1 - u[:, 1]]
        s.skin = len(h['bones']) > 1; s.I = np.frombuffer(b, '<u4' if h['wide'] else '<u2', h['i'], 8 + n + h['idx']); s.bones = [(q['n'], q['p'], np.array(z(q['at']))) for q in h['bones']]
        if s.skin: s.si = a(h['si'], 'u1', N, 4); w = a(h['sw'], 'u1', N, 4).astype('f8'); s.sw = w / w.sum(1, keepdims=True)
    def path(s, i): n, p, _ = s.bones[i]; return n if p < 0 else s.path(p) + '/' + n
    def mesh(s, F, label, start, count):
        I = s.I[start:start + count].reshape(-1, 3)[:, ::-1]; use, inv = np.unique(I, return_inverse=True); ch = {POS: (F32, s.P[use], 0), NRM: (F32, s.N[use], 0), UV0: (F32, s.uv[use], 1 if s.skin else 0)}; bones = None
        if s.skin:
            o = np.argsort(-s.sw[use], 1, 'stable'); ch[WGT] = (F32, np.take_along_axis(s.sw[use], o, 1), 2); ch[BIX] = (UI32, np.take_along_axis(s.si[use], o, 1), 2); M = []
            for _, _, at in s.bones: m = np.eye(4); m[:3, 3] = -at; M.append(m)
            bones = (M, [s.path(i) for i in range(len(s.bones))], s.path(0))
        return F.add(label, ch, inv.reshape(-1), bones=bones)
def nice(g): return ''.join(w[:1].upper() + w[1:] for w in g.split('_'))
def build(name):
    """Returns (Msh, {(group, lod): mesh reference})."""
    s = Msh(name); F = MeshFile(f'{BASE}/Art/Meshes/Characters/{nice(name)}.asset'); r = {}
    for l, d in enumerate(s.h['lods']):
        for g, (o, c) in d.items(): r[g, l] = s.mesh(F, nice(g) + (f' LOD{l}' if len(s.h['lods']) > 1 else ''), o, c)
    F.save(); return s, r
def character_material(name, path=None, **f):
    """tint: only the masked part (fur, a valve wheel) takes the colour. glow: a texture that shapes the emission. ambient: a fixed light instead of the room's."""
    n = X.pascal(name); fl = {k: v for k, v in f.items() if k.startswith('_')}; t = tex3(f'{X.T}/Characters/{n}'); c = dict(_BaseColor=[*f.get('color', (1, 1, 1))][:3] + [1], _EmissionColor=f.get('emission', (0, 0, 0, 1)))
    if f.get('glow'): t['_EmissionMap'] = f['glow']
    if f.get('ambient'): c.update({'_Ambient' + k: (*f['ambient'], 1) for k in ('XP', 'XN', 'YP', 'YN', 'ZP', 'ZN')})
    return material(f'{BASE}/Art/Materials/Characters/{path or n}.mat', shader('Character'), t, fl, c, keywords=['_TINTMASK'] if f.get('tint') else [])
ALL = ['ape', 'beast', 'remains', 'bather', 'hark', 'lank', 'computer', 'gear', 'idol', 'shard', 'wear']
if __name__ == '__main__':
    for n in ALL: s, r = build(n); print(n, len(r), 'meshes')
