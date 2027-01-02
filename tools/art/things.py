"""Moving pieces for the Unity game, modelled with the same tools as the maps: what hangs on the hook line of the Pipeworks, and the heart in the middle of it.
usage: things.py   writes tools/unity/things.npz: one list of points, directions, picture places and triangles for each piece and stuff"""
import os, sys
from works import *
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'unity', 'things.npz'); R = {}
def stage(): L = Level('thing', UVS); L.zone_at = lambda x, z, y=0: 1; L.zdefs = {1: dict(h=99, floor_y=-99)}; return L
def keep(name, L, scale=1.0):
    by = {}
    for p in L.patches: by.setdefault(p.mat, []).append(p)
    for m, ps in by.items():
        P, N, U, I, n = [], [], [], [], 0
        for p in ps: P.append(p.P); N.append(p.N); U.append(p.UV); I.append(p.I.reshape(-1, 3) + n); n += len(p.P)
        for k, v in dict(P=np.concatenate(P) * scale, N=np.concatenate(N), U=np.concatenate(U)).items(): R[f'{name}/{m}/{k}'] = v.astype('f4')
        R[f'{name}/{m}/I'] = np.concatenate(I).astype('i4'); print(name, m, len(R[f'{name}/{m}/I']), 'tris')
def hung():
    """Three different ones, each on a trolley, a chain and a hook. The rail is at height 0."""
    for v in range(3):
        L = stage(); r = np.random.default_rng(70 + v); chain(L, 0, 0, -.10, .62, False, .05); L.box((-.11, -.11, -.035), (.11, .05, .035), 'steel_dark', bevel=.012, density=.5); [L.tube([(x, .055, -.03), (x, .055, .03)], .045, 'steel_dark', None, seg=10, caps=True) for x in (-.06, .06)]
        c = A(0, -.80, 0); L.tube([(0, -.70, 0)] + [c + A(math.sin(a) * .09, math.cos(a) * .09, 0) for a in np.linspace(0, 4.1, 11)], .016, 'steel_dark', None, seg=7, radii=[.016] * 9 + [.012, .008, .002]); wrapped(L, 0, -.78, 0, .10, r, 1.0, stain=False, sway=.0); keep(f'hung{v}', L)
def heart():
    """A lump that burns inside, held together by what has grown round it. Its middle is at 0."""
    r = np.random.default_rng(9); L = stage(); S_ = lambda a, b: A(math.cos(b) * math.cos(a) * (.70 + .16 * math.sin(b)), math.sin(b) * 1.02 - .10 * math.cos(a) * math.cos(b), math.sin(a) * math.cos(b) * .62) * (1 + .09 * math.sin(3 * a + 2 * b) + .05 * math.sin(7 * b - 2 * a)) * (1.0 if b > -.4 else 1 - .18 * (-.4 - b))
    n, m = 30, 20; P = [S_(2 * math.pi * i / n, -math.pi / 2 + math.pi * j / m) for j in range(m + 1) for i in range(n + 1)]; I = [t for j in range(m) for i in range(n) for q in [j * (n + 1) + i] for t in (q, q + n + 1, q + 1, q + 1, q + n + 1, q + n + 2)]; P = np.array(P); N = np.zeros_like(P)
    for a, b, c in np.array(I).reshape(-1, 3): f = np.cross(P[b] - P[a], P[c] - P[a]); N[a] += f; N[b] += f; N[c] += f
    N = np.array([norm(q) for q in N]); N = np.where((N * P).sum(1, keepdims=True) < 0, -N, N); uv = np.array([(3 * i / n, 1.5 * j / m) for j in range(m + 1) for i in range(n + 1)]); L.patch('ember', P, N, uv, uv, I, (1, 1))
    def strand(a, b, da, db, k, q):
        pts = []; 
        for i in range(k): p = S_(a, max(-1.5, min(1.5, b))); pts.append(p * (1 + q * .35)); a += da + r.normal(0, .07); b += db + r.normal(0, .06)
        L.tube(pts, q, 'gut', None, seg=7, radii=[q * (1 + .3 * math.sin(i * 1.3 + a)) * (.3 if i in (0, k - 1) else 1) for i in range(k)])
    for i in range(13): strand(i * .483 + r.uniform(-.15, .15), 1.5, r.uniform(-.06, .06), -.215, 15, r.uniform(.045, .105))
    for i in range(11): strand(r.uniform(0, 6.3), r.uniform(-1.0, 1.0), r.choice((-1, 1)) * .20, r.uniform(-.05, .05), 18, r.uniform(.025, .060))
    for i in range(26): a, b = r.uniform(0, 6.3), r.uniform(-1.3, 1.3); p = S_(a, b); blob(L, p, p, r.uniform(.05, .13), 'gut', 8, 5)
    for a, x, z, h, q in ((0, .22, 0, .55, .19), (1, -.24, .05, .50, .17), (2, .02, -.20, .62, .14), (3, .45, .02, .35, .10)): L.tube([A(x * .9, .72, z), A(x * 1.05, .72 + h * .5, z), A(x * 1.5, .72 + h, z - .05)], q, 'gut', None, seg=12, radii=[q * 1.35, q, q * 1.12], caps=True)
    keep('heart', L, 1.05)
if __name__ == '__main__': MATS['ember'] = dict(tex='rust'); UVS['ember'] = 1.0; hung(); heart(); np.savez_compressed(OUT, **R); print(os.path.getsize(OUT) // 1000, 'kB')
