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
        s.skin = len(h['bones']) > 1 and name != 'mother'; # she is wood: nothing of her bends
        s.I = np.frombuffer(b, '<u4' if h['wide'] else '<u2', h['i'], 8 + n + h['idx']); s.bones = [(q['n'], q['p'], np.array(z(q['at']))) for q in h['bones']]
        if s.skin: s.si = a(h['si'], 'u1', N, 4); w = a(h['sw'], 'u1', N, 4).astype('f8'); s.sw = w / w.sum(1, keepdims=True)
    def path(s, i): n, p, _ = s.bones[i]; return n if p < 0 else s.path(p) + '/' + n
    def mesh(s, F, label, start, count):
        I = s.I[start:start + count].reshape(-1, 3)[:, ::-1]; use, inv = np.unique(I, return_inverse=True); ch = {POS: (F32, s.P[use], 0), NRM: (F32, s.N[use], 0), UV0: (F32, s.uv[use], 1 if s.skin else 0)}; bones = None
        if s.skin:
            ch[COL] = (UN8, s.marks()[use], 1); o = np.argsort(-s.sw[use], 1, 'stable'); ch[WGT] = (F32, np.take_along_axis(s.sw[use], o, 1), 2); ch[BIX] = (UI32, np.take_along_axis(s.si[use], o, 1), 2); M = []
            for _, _, at in s.bones: m = np.eye(4); m[:3, 3] = -at; M.append(m)
            bones = (M, [s.path(i) for i in range(len(s.bones))], s.path(0))
        return F.add(label, ch, inv.reshape(-1), bones=bones)
    def marks(s):
        """Where blood gets on somebody: hands and forearms, around the mouth, the front of the chest, anywhere."""
        if hasattr(s, 'mk'): return s.mk
        n = [b[0] for b in s.bones]; at = {b[0]: b[2] for b in s.bones}; w = np.zeros((len(s.P), len(n))); [np.add.at(w, (np.arange(len(s.P)), s.si[:, k]), s.sw[:, k]) for k in range(4)]; got = lambda *q: sum((w[:, i] for i, b in enumerate(n) if b.startswith(q)), np.zeros(len(s.P)))
        big = np.ptp(s.P[:, 1]) / .94 if s.name in ('ape', 'beast', 'skulk') else 1.4; m = at.get('jaw', at['head']) + np.array([0, -.005, .085]) * big; mouth = np.clip(1.25 - np.linalg.norm(s.P - m, axis=1) / (.115 * big), 0, 1); front = np.clip(s.N[:, 2] * 1.4 + .1, 0, 1)
        s.mk = np.round(np.c_[np.clip(got('hand', 'index', 'middle', 'ring', 'pinky', 'thumb') + .55 * got('fore'), 0, 1), mouth, np.clip(got('chest', 'neck', 'spine') * front, 0, 1), np.ones(len(s.P))] * 255).astype('u1'); return s.mk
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
    if f.get('gore'): t['_GoreMap'] = f['gore']; fl['_Gore'] = 1
    if f.get('bleeds'): t['_FlowMap'] = f['bleeds']; fl['_Bleeds'] = 1
    if f.get('ambient'): c.update({'_Ambient' + k: (*f['ambient'], 1) for k in ('XP', 'XN', 'YP', 'YN', 'ZP', 'ZN')})
    return material(f'{BASE}/Art/Materials/Characters/{path or n}.mat', shader('Character'), t, fl, c, keywords=['_TINTMASK'] * bool(f.get('tint')) + ['_GORE'] * bool(f.get('gore')) + ['_BLEED'] * bool(f.get('bleeds')))
def torn():
    """The ape in parts. Returns (Msh of the inside, {(part, lod): mesh}); parts named c_... are cut faces and wear the inside's material."""
    import torn as TN
    s = Msh('innards'); F = MeshFile(f'{BASE}/Art/Meshes/Characters/Torn.asset'); r = {}; M = []
    for _, _, at in s.bones: m = np.eye(4); m[:3, 3] = -at; M.append(m)
    bones = (M, [s.path(i) for i in range(len(s.bones))], s.path(0))
    for l in range(3):
        z = lambda k: TN.Z[f'{k}{l}']; w = z('bw').astype('f8'); w /= w.sum(1, keepdims=True)
        for g in ('head', 'arml', 'armr', 'torso', 'upper', 'lower', 'left', 'right', 'gaped'):
            I = TN.Z[f'i{l}_{g}'].reshape(-1, 3)[:, ::-1]; use, inv = np.unique(I, return_inverse=True); uv = z('u')[use]; o = np.argsort(-w[use], 1, 'stable')
            r[g, l] = F.add(f'{nice(g)} LOD{l}', {POS: (F32, z('p')[use] * [1, 1, -1], 0), NRM: (F32, z('n')[use] * [1, 1, -1], 0), COL: (UN8, z('c')[use], 1), UV0: (F32, np.c_[uv[:, 0], 1 - uv[:, 1]], 1), WGT: (F32, np.take_along_axis(w[use], o, 1), 2), BIX: (UI32, np.take_along_axis(z('bi')[use].astype('i8'), o, 1), 2)}, inv.reshape(-1), bones=bones)
        for g in ('flapl', 'flapr'):                                        # the halves of an opened chest do not bend: they turn about a hinge
            I = TN.Z[f'i{l}_{g}'].reshape(-1, 3)[:, ::-1]; use, inv = np.unique(I, return_inverse=True); uv = z('u')[use]; r[g, l] = F.add(f'{nice(g)} LOD{l}', {POS: (F32, z('p')[use] * [1, 1, -1] - TN.HINGE[g], 0), NRM: (F32, z('n')[use] * [1, 1, -1], 0), COL: (UN8, z('c')[use], 0), UV0: (F32, np.c_[uv[:, 0], 1 - uv[:, 1]], 0)}, inv.reshape(-1))
    s.mk = np.zeros((len(s.P), 4), 'u1')
    for l, d in enumerate(s.h['lods']):
        for k, at in TN.HINGE.items():
            o, c = d[f'c_{k}+']; I = s.I[o:o + c].reshape(-1, 3)[:, ::-1]; use, inv = np.unique(I, return_inverse=True); r[f'c_{k}+', l] = F.add('Cut ' + nice(k) + f' LOD{l}', {POS: (F32, s.P[use] - at, 0), NRM: (F32, s.N[use], 0), COL: (UN8, np.zeros((len(use), 4), 'u1'), 0), UV0: (F32, s.uv[use], 0)}, inv.reshape(-1))
        for g, (o, c) in ((g, v) for g, v in d.items() if g[2:-1] not in TN.HINGE): r[g, l] = s.mesh(F, 'Cut ' + g[2:].replace('+', ' Loose').replace('-', ' Left') + f' LOD{l}', o, c)
    F.save(); return s, r
ALL = ['ape', 'beast', 'skulk', 'bather', 'hark', 'lank', 'husk', 'mother', 'chunks', 'computer', 'gear', 'idol', 'shard', 'wear']
if __name__ == '__main__':
    for n in ALL: s, r = build(n); print(n, len(r), 'meshes')
    print('torn', len(torn()[1]), 'meshes')
