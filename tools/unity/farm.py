"""What stands about on the Hollow Harvest and is not part of the map: scarecrows that really are only straw, the ropes that ring its two bells, and the sails of the mill."""
import numpy as np
from ub import *
from levels import shader, tex3
import characters as CH, machines as MC, textures as X
V3 = lambda *v: np.array(v, 'f8')
def unit(v): return v / max(np.linalg.norm(v), 1e-9)
def about(w, a): w = unit(w); K = np.array([[0, -w[2], w[1]], [w[2], 0, -w[0]], [-w[1], w[0], 0]]); return np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * K @ K
def onto(a, b): a, b = unit(a), unit(b); c = np.cross(a, b); return about(c, np.arctan2(np.linalg.norm(c), a @ b)) if np.linalg.norm(c) > 1e-6 else np.eye(3)
def reach(a, b, c, t, pole):
    """Two bones that end at t and bend towards pole. Returns where the joint goes."""
    l1, l2 = np.linalg.norm(b - a), np.linalg.norm(c - b); d = t - a; n = min(np.linalg.norm(d), (l1 + l2) * .999); w = unit(d); x = (l1 * l1 - l2 * l2 + n * n) / (2 * n); p = unit(pole - w * (pole @ w)); return a + w * x + p * np.sqrt(max(l1 * l1 - x * x, 0)), a + w * n
def hung(s, side):
    """The Husk, hanging the way HuskBody hangs it: arms along the bar, feet off the ground, head on one shoulder. Returns points and normals."""
    n = [b[0] for b in s.bones]; at = {b[0]: b[2] for b in s.bones}; par = [b[1] for b in s.bones]; R = {}; P = {}; up = V3(0, 1.50 - at['hips'][1], 0); still = np.eye(3)
    R['hips'] = still; P['hips'] = at['hips'] + up
    def follow(k, r=None): q = n[par[n.index(k)]]; R[k] = R[q] if r is None else r; P[k] = P[q] + R[q] @ (at[k] - at[q])
    follow('spine', about(V3(1, 0, 0), .04)); follow('chest', about(V3(1, 0, 0), .07)); bow = V3(.25 * side, .5, 1.3); see = unit(bow - V3(0, 2.44, .1)); turn = onto(V3(0, 0, 1), see)
    w = V3(turn[2, 1] - turn[1, 2], turn[0, 2] - turn[2, 0], turn[1, 0] - turn[0, 1]); a = np.arccos(np.clip((np.trace(turn) - 1) / 2, -1, 1))
    for k, f in (('neck1', .28), ('neck2', .6), ('head', 1)): follow(k, about(w, a * f) @ about(V3(0, 0, 1), -.52 * side * f))
    follow('jaw', R['head'] @ about(V3(1, 0, 0), .10))
    for m, q in (('L', -1), ('R', 1)):
        for A_, B_, C_, t, pole in (('up', 'fore', 'hand', V3(q * 1.22, 2.08, .05), V3(q * .6, -.9, -.75)), ('thigh', 'shin', 'foot', V3(q * .11, .30, -.03), V3(q * .25, .1, 1))):
            a_, b_, c_ = at[A_ + m], at[B_ + m], at[C_ + m]; p = n[par[n.index(A_ + m)]]; P[A_ + m] = P[p] + R[p] @ (a_ - at[p]); j, e = reach(P[A_ + m], P[A_ + m] + b_ - a_, P[A_ + m] + c_ - a_, t, pole); R[A_ + m] = onto(b_ - a_, j - P[A_ + m]); P[B_ + m] = j; R[B_ + m] = onto(c_ - b_, e - j); P[C_ + m] = e; R[C_ + m] = R[B_ + m] if A_ == 'up' else about(V3(1, 0, 0), .9) @ about(V3(0, 1, 0), -q * .3)
        for k in ('index', 'middle', 'ring', 'pinky', 'thumb'):
            ax = unit(np.cross(at['hand' + m] - at['fore' + m], V3(0, 0, 1))); ax = ax if (np.cross(ax, at['index1' + m] - at['hand' + m]) @ V3(0, 0, 1)) > 0 else -ax
            for g in '12': follow(k + g + m, R[n[par[n.index(k + g + m)]]] @ about(ax, .28))
    M = np.array([R.get(k, still) for k in n]); T = np.array([P.get(k, at[k] + up) for k in n]); B = np.array([at[k] for k in n]); w = s.sw / s.sw.sum(1, keepdims=True); O, N = np.zeros_like(s.P), np.zeros_like(s.N)
    for k in range(4): i = s.si[:, k].astype(int); O += w[:, k:k + 1] * (np.einsum('nij,nj->ni', M[i], s.P - B[i]) + T[i]); N += w[:, k:k + 1] * np.einsum('nij,nj->ni', M[i], s.N)
    return O, N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-6)
def build(s):
    """Returns (meshes, materials). s: the sculpt of the Husk."""
    F = MeshFile(f'{BASE}/Art/Meshes/Farm.asset'); r = {}; T = X.T
    for v, side in enumerate((-1, 1)):
        P, N = hung(s, side)
        for l in (1, 2):
            for g, (o, c) in s.h['lods'][l].items(): I = s.I[o:o + c].reshape(-1, 3)[:, ::-1]; use, inv = np.unique(I, return_inverse=True); r['straw', v, g, l] = F.add(f'Scarecrow {v + 1} {CH.nice(g)} LOD{l}', {POS: (F32, P[use], 0), NRM: (F32, N[use], 0), COL: (UN8, np.zeros((len(use), 4), 'u1'), 0), UV0: (F32, s.uv[use], 0)}, inv.reshape(-1))
    def add(f, name): return f.ref2(F, name) if hasattr(f, 'ref2') else MC.PC.flat(F, name, f.P, f.N, f.U, f.I)
    f = MC.Form(.20); rope = lambda y0, y1, q=.016: [f.turn((np.cos(a) * .011, y0, np.sin(a) * .011), (0, 1, 0), [(q * .82, 0), (q * .82, y1 - y0)], 7) for a in np.arange(3) * 2.094]; rope(-.62, 3.02); r['rope'] = add(f, 'Bell Rope')
    f = MC.Form(.16).turn((0, -.30, 0), (0, 1, 0), [(.014, 0), (.030, .02), (.038, .07), (.040, .22), (.039, .40), (.032, .52), (.014, .56)], 14); r['sally'] = add(f, 'Bell Grip'); f = MC.Form(.2).turn((0, -.68, 0), (0, 1, 0), [(0, -.02), (.030, .0), (.042, .035), (.030, .07), (.015, .09)], 10); r['knot'] = add(f, 'Bell Knot')
    f = MC.Form(1.1).turn((0, 0, -.10), (0, 0, 1), [(0, .36), (.16, .34), (.24, .26), (.24, .02), (.18, 0), (0, 0)], 16)
    for k in range(4):
        R = about(V3(0, 0, 1), k * np.pi / 2 + .22); put = lambda c, z, b=.012: f.box(R @ V3(*c), z, b, R); put((0, 2.45, .10), (.13, 4.7, .10)); tw = lambda y: .10 + .0 * y
        for e, x in enumerate((-.08, .34, .74)): put((x, 2.75, .14), (.045, 3.9, .035), .006) if x > 0 else None
        for y in np.arange(.9, 4.72, .29):
            if (k * 7 + int(y * 10)) % 9 != 4: put((.36, y, .14), (.80, .045, .03), .006)
    r['sails'] = add(f, 'Mill Sails'); f = MC.Form(1.)      # what is left of the cloth
    for k, (y0, y1, x1) in enumerate(((1.4, 4.3, .70), (2.3, 4.6, .74), (.95, 2.6, .66), (3.1, 4.5, .58))):
        R = about(V3(0, 0, 1), k * np.pi / 2 + .22); n, m = 6, 9; q = [[R @ V3(.02 + (x1 - .02) * i / n, y0 + (y1 - y0) * (j / m) + .10 * np.sin(i * 2.3 + k) * (j == 0), .175 + .05 * np.sin(i * 1.3 + j * .8 + k)) for i in range(n + 1)] for j in range(m + 1)]
        for z in (1, -1): f.tri([p + R @ V3(0, 0, .004 * z) for l in q for p in l], [R @ V3(0, 0, z)] * ((n + 1) * (m + 1)), [[i / n * .8, j / m * 2.2] for j in range(m + 1) for i in range(n + 1)], [t for j in range(m) for i in range(n) for a in (j * (n + 1) + i,) for t in ((a, a + 1, a + n + 1), (a + 1, a + n + 2, a + n + 1))])
    r['canvas'] = add(f, 'Mill Canvas'); F.save(); c = lambda n, t, tint, rough=0, metal=0: material(f'{BASE}/Art/Materials/Farm/{n}.mat', shader('Character'), t, dict(_RoughnessOffset=rough, _MetallicOffset=metal, _Rim=.1), dict(_BaseColor=(*tint, 1), _EmissionColor=(0, 0, 0, 1)))
    return r, dict(rope=c('Rope', tex3(T + '/Surfaces/Hay'), (.92, .80, .62), .1), sally=c('Bell Grip', tex3(T + '/Surfaces/Cloth'), (1.15, .16, .12), .1), wood=c('Mill Wood', tex3(T + '/Surfaces/Woodslat'), (.82, .80, .78), .1), canvas=c('Mill Canvas', tex3(T + '/Surfaces/Cloth'), (1.2, 1.12, .96), .1))
