"""The south of the lobby: the Night Market, where things are bought and chess is played, and the mine under it, cut out of the rock as one surface."""
import math
import numpy as np
import scipy.ndimage as ndi
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from dress import *
from outdoor import fbm
from lobby_extra import curve, candles, chain, line, PR_box, TUNG, EMBER, CANDLE, COLD
MKT, MIN, SLV, HRT, GRT = 11, 12, 13, 14, 15
NEON = dict(green=(.25, 1.0, .55), pink=(1.0, .25, .62), blue=(.30, .62, 1.0), gold=(1.0, .72, .22)); VIOLET = (.46, .26, 1.0); HEART = (1.0, .34, .08)
MATS.update(setts=dict(tex='cobble', tint=(.62, .58, .56), rough=-.30), awning_red=dict(tex='velour', tint=(1.1, .9, .9)), awning_pale=dict(tex='plaster', tint=(.92, .84, .70)), awning_blue=dict(tex='plaster', tint=(.10, .23, .42)), ebony=dict(tex='woodslat', tint=(.20, .15, .13), rough=-.35), ivory=dict(tex='plaster', tint=(.95, .88, .72), rough=-.45)); MATS.update(mushcap=dict(tex='plaster', tint=(.16, .30, .36), rough=-.42), mushstem=dict(tex='plaster', tint=(.62, .58, .48))); UVS.update(mushcap=1.0, mushstem=.8, setts=2.2, awning_red=1.0, awning_pale=1.2, awning_blue=1.2, ebony=1.0, ivory=1.2)
ZONES = {MKT: dict(name='The Night Market', h=8.0, wall='brick_warm', wsurf='concrete', dado=(3.95, 'oldstone', 'brass'), floor='setts', fsurf='concrete', ceil='concrete_dark', trim='brass', base=(.16, 'concrete_dark'), casing=False, fog=.009, fogColor=(.13, .085, .06), ambience='lobby', reverb='hall'),
    MIN: dict(name='The Upper Gallery', h=4.2, wall='oldstone', wsurf='concrete', floor=None, ceil=None, base=None, casing=False, fog=.020, fogColor=(.075, .055, .040), ambience='mine', reverb='tunnel'),
    SLV: dict(name='The Silver Drift', h=4.2, wall='oldstone', wsurf='concrete', floor=None, ceil=None, base=None, casing=False, fog=.026, fogColor=(.045, .055, .070), ambience='mine', reverb='tunnel'),
    HRT: dict(name='The Heart', h=4.2, wall='oldstone', wsurf='concrete', floor=None, ceil=None, base=None, casing=False, fog=.022, fogColor=(.085, .035, .060), ambience='mine', reverb='shaft'),
    GRT: dict(name='The Great Cavern', h=4.2, wall='oldstone', wsurf='concrete', floor=None, ceil=None, base=None, casing=False, fog=.013, fogColor=(.030, .070, .085), ambience='mine', reverb='shaft')}

def plan(P, Z):
    """Rooms and cave squares. Call before the walls are built; `hollow` afterwards."""
    Z.update(ZONES); P.room(4, 19, 19, 29, MKT); P.z[29:43, 2:8] = SLV; P.z[29:43, 8:15] = MIN; P.z[29:43, 15:23] = HRT; P.z[29:31, 14:23] = GRT; P.z[20:33, 23:37] = GRT; P.z[34:43, 23:37] = HRT; edges = P.edges
    for x in (10, 11, 12): P.wall(x, 19, x + 1, 19, None); P.wall(x, 29, x + 1, 29, None)
    P.edges = lambda: [e for e in edges() if not (e[1] >= 23 and e[2] >= 20) and not (e[0] == 'V' and e[2] >= 29) and not (e[0] == 'H' and (e[2] > 29 or e[2] == 29 and not 4 <= e[1] < 19))]
def hollow(Z):
    for z, h in ((MIN, 6.8), (SLV, 5.6), (HRT, 8.6), (GRT, 12.4)): Z[z]['h'] = h; Z[z]['ground'] = floor

# ================================================================================================ the rock
smin = lambda a, b, k: (lambda h: b * (1 - h) + a * h - k * h * (1 - h))(np.clip(.5 + .5 * (b - a) / k, 0, 1)); smax = lambda a, b, k: -smin(-a, -b, k)
S01 = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(x, 'f8') - a) / (b - a), 0, 1))
POOL = (38.6, 78.2, 3.9, -1.78)          # where the water is: x, z, radius, height
LAKE = (62.2, 49.2, 5.0, -1.84); PAD = (56.6, 61.2, 2.7)      # the lake of the Great Cavern, and level ground for the second machine
SHELF = ((53.6, 46.9, 1.9, 3.5), (69.3, 50.2, 2.1, 4.1), (66.3, 60.4, 2.3, 1.8), (55.9, 50.4, 1.0, 1.5), (51.0, 52.6, 1.3, 1.1), (69.7, 55.2, 1.2, 2.2), (60.6, 56.4, 1.1, .8), (55.0, 73.6, 1.5, 1.2), (64.2, 78.4, 1.8, 2.0), (59.0, 81.6, 1.3, .9))      # rock to stand on: x, z, radius, how high
def floor(x, z):
    """How high the ground of the mine is."""
    x, z = np.asarray(x, 'f8'), np.asarray(z, 'f8'); calm = 1 - S01(61.5, 64.5, z); way = np.minimum(np.abs(x - 16), np.abs(x - 30)); calm = np.maximum(calm, 1 - S01(1.2, 2.8, way)); h = fbm(x, z, 5, 7.5) * .16 * (1 - calm); rail = 1 - S01(.7, 1.6, np.abs(x - 23)); h = h * (1 - rail * (z < 72))
    h = h + .75 * S01(13.4, 8.5, x); h = h - 1.62 * S01(32.0, 35.6, x); far = S01(45.5, 49, x); h = h + far * (fbm(x, z, 6, 9.0) * .46 * S01(0, 2.2, np.hypot(x - PAD[0], z - PAD[1]) - PAD[2]) * S01(1.2, 3.0, np.abs(z - 60.55) + 9 * S01(49, 52, x)))
    for sx, sz, sr, sh in SHELF: h = np.maximum(h, h * 0 - 1.62 + (sh + .10 * np.sin(x * 2.1 + z)) * (1 - S01(sr, sr + .75, np.hypot(x - sx, z - sz) + .22 * np.sin(np.arctan2(z - sz, x - sx) * 3 + sx))) - 9 * (np.hypot(x - sx, z - sz) > sr + .8))
    h = h - 1.30 * S01(LAKE[2] + .5, LAKE[2] - 1.6, np.hypot(x - LAKE[0], z - LAKE[1])) * (h < -1.0); d = np.hypot(x - POOL[0], z - POOL[1]); h = h - 1.15 * S01(4.3, 2.5, d) + .10 * np.exp(-((d - 4.6) / .8) ** 2) * (x > 31); r = float(h) if h.ndim == 0 else h; return r
def ell(X, c, r): q = np.sqrt(sum(((X[i] - c[i]) / r[i]) ** 2 for i in range(3))); return (q - 1) * min(r)
def cap(X, a, b, r): a, b = A(*a), A(*b); d = b - a; t = np.clip(sum((X[i] - a[i]) * d[i] for i in range(3)) / (d @ d), 0, 1); return np.sqrt(sum((X[i] - a[i] - d[i] * t) ** 2 for i in range(3))) - r
class Rock:
    """The air in the mine as a field of distances: below nought is air, above it is stone."""
    st = .5; lo = A(2.5, -4.0, 40.1); n = (145, 35, 94); cut = 58.1; tile = 6.5
    def __init__(s):
        g = [s.lo[i] + np.arange(s.n[i]) * s.st for i in range(3)]; X = s.X = np.meshgrid(*g, indexing='ij')
        d = cap(X, (23, 1.55, 55), (23, 1.7, 65.5), 2.45); parts = [ell(X, (23, 1.6, 71.6), (6.9, 5.2, 7.6)), ell(X, (19.6, 1.2, 76.4), (3.7, 4.0, 4.6)), ell(X, (26.8, 1.4, 67.4), (3.4, 3.4, 4.0)), cap(X, (18.5, 1.25, 71), (13.0, 1.35, 71), 1.75), ell(X, (9.6, 1.9, 71.0), (5.0, 3.9, 6.2)), ell(X, (8.2, 2.0, 78.2), (3.7, 3.2, 4.0)), ell(X, (11.0, 1.8, 65.2), (2.7, 2.7, 3.0)), cap(X, (27.5, 1.25, 71.5), (33.6, .9, 71.5), 1.8), ell(X, (37.2, .9, 74.6), (7.0, 7.4, 8.0)), ell(X, (36.4, -.4, 67.7), (3.6, 3.2, 3.4)), ell(X, (41.0, -.2, 81.0), (3.2, 3.4, 3.4)), cap(X, (43.0, -.5, 75.2), (51.0, -.5, 76.2), 1.9), ell(X, (58.2, .3, 76.6), (9.4, 6.0, 7.2)), ell(X, (52.6, -.1, 73.0), (3.6, 3.4, 3.6)),
            cap(X, (23.5, 1.35, 60.55), (30.5, 1.30, 60.55), 1.70), cap(X, (30.5, 1.30, 60.55), (36.5, -.34, 60.55), 1.70), cap(X, (36.5, -.34, 60.55), (50.0, -.20, 60.3), 1.75), ell(X, (60.0, 1.5, 54.0), (12.2, 9.4, 10.8)), ell(X, (52.0, .8, 48.0), (4.6, 4.4, 4.8)), ell(X, (67.6, 1.0, 60.0), (4.8, 4.6, 4.8)), cap(X, (60.2, 8.0, 54.6), (60.2, 14.0, 54.6), 1.55)]
        for p in parts: d = smin(d, p, .9)
        r = np.random.default_rng(12); w = lambda a: (lambda v: (v - v.mean()) / v.std())(ndi.gaussian_filter(r.random(s.n), a)); calm = np.maximum(S01(58.4, 61.8, X[2]), S01(45, 48, X[0])); gate = np.minimum(np.hypot(X[0] - 16, (X[2] - 71)), np.hypot(X[0] - 30, X[2] - 71.5)); calm = calm * (.25 + .75 * S01(1.6, 3.6, gate)); ledge = np.sin((X[1] + .35 * w(4)) * 3.4) * .13
        d = d + calm * (w(3.2) * .34 + w(1.25) * .13 + ledge)
        for x, z, a, b in ((20.0, 69.2, .95, .55), (26.2, 74.8, 1.1, .6), (34.0, 78.6, .9, .5), (7.0, 73.6, .8, .5), (64.9, 56.0, 1.0, .6), (54.0, 55.4, .9, .5), (56.0, 78.6, .9, .5)): q = np.hypot(X[0] - x, X[2] - z) - (b + (a - b) * np.abs((X[1] - 2.2) / 3.6) ** 1.6 * 1.4 + .12 * w(1.6)); d = smax(d, -q, .5)      # pillars the miners left standing
        d = np.where((X[0] < 45.5) & (np.abs(X[0] - 23) > 3), np.maximum(d, 58.62 - X[2]), d)
        for i, hi in ((0, 1), (0, 0), (1, 1), (2, 1), (2, 0)):
            if (i, hi) == (2, 0): d = np.where(X[0] > 45.5, smax(d, X[2].min() + .8 - X[2], .6), d); continue
            e = X[i].max() - .8 if hi else X[i].min() + .8; d = smax(d, X[i] - e if hi else e - X[i], .6)      # the rock is closed on every side but the mouth
        s.f = smax(d, floor(X[0], X[2]) - X[1], .30); s.g = np.gradient(s.f, s.st)
    def at(s, p, a=None): q = ((np.atleast_2d(p) - s.lo) / s.st).T; f = lambda v: ndi.map_coordinates(v, q, order=1, mode='nearest'); return f(s.f) if a is None else np.stack([f(v) for v in s.g], 1)
    def hit(s, o, d, far=14.0):
        """From a point in the air to the rock: where, and which way the rock faces."""
        o, d = A(*o), norm(A(*d)); t = np.arange(0, far, .06); v = s.at(o + d * t[:, None]); k = np.argmax(v > 0)
        if v[0] > 0 or not (v > 0).any(): return None
        p = o + d * t[max(k - 1, 0)]; n = -s.at(p, 1)[0]; return p, norm(n)
    def surface(s, L):
        from skimage.measure import marching_cubes
        P, I, _, _ = marching_cubes(s.f, 0.0, spacing=(s.st,) * 3); P = P + s.lo; N = -s.at(P, 1); N /= np.maximum(np.linalg.norm(N, axis=1), 1e-9)[:, None]; T = P[I]; fn = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); ar = np.linalg.norm(fn, axis=1); ok = (ar > 1e-7) & ~((T[:, :, 2].mean(1) < s.cut) & (T[:, :, 0].mean(1) < 45.5)); I, T, fn, ar = I[ok], T[ok], fn[ok], ar[ok]; flip = (fn * N[I].sum(1)).sum(1) < 0; I[flip] = I[flip][:, ::-1]; fn[flip] *= -1; fn /= ar[:, None]
        # one connected surface: drop bubbles nobody can reach
        n = len(P); e = np.r_[I[:, [0, 1]], I[:, [1, 2]]]; _, c = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (n, n)), directed=False); big = np.bincount(c[I[:, 0]]).argmax(); k = c[I[:, 0]] == big; I, fn = I[k], fn[k]; C = P[I].mean(1)
        # which way each piece is unwrapped: up, down or along one of the walls, evened out so there are few small pieces
        m = N[I].mean(1); m[:, 1] *= 1.12; V = np.concatenate([np.maximum(m, 0), np.maximum(-m, 0)], 1); E = np.sort(np.r_[I[:, [0, 1]], I[:, [1, 2]], I[:, [2, 0]]], 1); f = np.tile(np.arange(len(I)), 3); o = np.lexsort((E[:, 1], E[:, 0])); E, f = E[o], f[o]; j = np.flatnonzero((E[1:] == E[:-1]).all(1)); a, b = f[j], f[j + 1]
        for _ in range(7): W = V.copy(); np.add.at(W, a, V[b]); np.add.at(W, b, V[a]); V = W / 4 + .0
        V = np.where(np.concatenate([fn, -fn], 1) > .12, V, -1); d = V.argmax(1); cell = np.floor(C / s.tile + 1e-6).astype(int); key = d * 1000003 + cell[:, 0] * 10007 + cell[:, 2] * 101 + np.where(np.isin(d, (1, 4)), 0, cell[:, 1]); same = key[a] == key[b]; k, lab = connected_components(coo_matrix((np.ones(same.sum()), (a[same], b[same])), (len(I),) * 2), directed=False)
        order = np.argsort(lab, kind='stable'); cut = np.r_[0, np.flatnonzero(np.diff(lab[order])) + 1, len(order)]; got = 0
        for x0, x1 in zip(cut, cut[1:]):
            t = order[x0:x1]; v, i = np.unique(I[t], return_inverse=True); ax = d[t[0]]; p = P[v]; mat = 'cavefloor' if ax == 1 else 'cavestone'; u = {0: p[:, [2, 1]], 1: p[:, [0, 2]] * [1, -1], 2: p[:, [0, 1]]}[ax % 3]; lo, hi = u.min(0), u.max(0); w = np.maximum(hi - lo, .05); c = C[t].mean(0); z = L.zone_at(c[0], c[2]) or MIN
            L.patch(mat, p, N[v], u / UVS[mat], (u - lo) / w, i.ravel(), (w[0] * .62, w[1] * .62), z, None); got += 1
        fl = fn[:, 1] > .7; L.collide(P, I[fl], 'concrete'); L.collide(P, I[~fl], 'concrete'); print(f'mine: {len(I)} triangles in {got} pieces'); return s

# ================================================================================================ things
def glow(L, P, zone, strength, color): P = [A(*p) for p in P]; L.emissive.append(dict(P=P, N=norm(np.cross(P[1] - P[0], P[3] - P[0])), tex='plain', zone=zone, strength=strength, color=color))
def crystal(L, base, way, l, r, zone, col, seed, power=1.0):
    """A six-sided crystal, every face as bright as it happens to stand."""
    b, w = A(*base), norm(way); u = norm(np.cross(w, (0, 0, 1) if abs(w[2]) < .9 else (1, 0, 0))); v = np.cross(w, u); g = np.random.default_rng(seed); ring = lambda k, h: [b + (u * math.cos(q) + v * math.sin(q)) * r * k + w * h for q in np.arange(6) * math.pi / 3 + g.random()]
    a0 = g.random(); at = lambda k, h: [b + (u * math.cos(q + a0) + v * math.sin(q + a0)) * r * k + w * h for q in np.arange(6) * math.pi / 3]; lo, mid = at(.72, -r * .5), at(1.0, l * .70); tip = b + w * l + (u * g.normal() + v * g.normal()) * r * .16
    deep, col = A(*[max(0., c - .42 * (max(col) - c) - .06) for c in col]), A(*col); cut = lambda a, b, t: a + (b - a) * t
    for i in range(6):
        j = (i + 1) % 6; q = g.random(); k = power * (.10 + .40 * q ** 1.5); m = .08 + .34 * q; hue = lambda t: tuple(map(float, deep + (col - deep) * min(1, t)))
        for a, e, f, t in ((0, .30, 1.5, 1.2), (.30, .64, .95, .8), (.64, 1, .62, .5)): glow(L, [cut(lo[i], mid[i], a), cut(lo[j], mid[j], a), cut(lo[j], mid[j], e), cut(lo[i], mid[i], e)], zone, k * f, hue(m * t))
        z = g.uniform(.7, 1.3); glow(L, [mid[i], mid[j], cut(mid[j], tip, .55), cut(mid[i], tip, .55)], zone, k * .75 * z, hue(m * .9)); glow(L, [cut(mid[i], tip, .55), cut(mid[j], tip, .55), tip, tip], zone, k * 1.25 * z, hue(m * 1.5))
    P = np.array(lo + mid + [tip]); I = [q for i in range(6) for j in [(i + 1) % 6] for q in (i, j, 6 + j, i, 6 + j, 6 + i, 6 + i, 6 + j, 12)]; L.collide(P, I, 'glass', opaque=False)
def cluster(L, R, o, d, n, size, zone, col, seed, power=1.0, light=20):
    h = R.hit(o, d)
    if not h: return
    p, m = h; g = np.random.default_rng(seed)
    for i in range(n): k = g.uniform(.45, 1) if i else 1.25; t = norm(np.cross(m, g.normal(size=3))); crystal(L, p + t * size * .34 * (i > 0) * g.uniform(.5, 1.1), m + t * (.55 if i else .1) * g.uniform(.4, 1.2), size * k, size * k * .15, zone, col, seed * 31 + i, power)
    L.light(p + m * size * .9, (.12,), light * 3.2, col, zone, 'point')
def cart(L, x, y, z, yaw, load=None, seed=0):
    """A mine cart on its wheels."""
    M = roty(yaw); at = lambda q: A(x, y, z) + M @ A(*q); r = lambda c, s, m, b=.012: (lambda h: L.box(at(c) - h, at(c) + h, m, 'metal', bevel=b, R=M, at=at(c), density=.7))(A(*s) / 2)
    r((0, .34, 0), (.74, .07, 1.24), 'steel_dark'); r((0, .42, 0), (.70, .05, 1.16), 'rust_paint')
    for s in (-1, 1): R_ = M @ rotz(-s * .16); c = at((s * .41, .70, 0)); h = A(.025, .29, .62); L.box(c - h, c + h, 'rust_paint', 'metal', bevel=.01, R=R_, at=c, density=.7); R_ = M @ rotx(s * .12); c = at((0, .70, s * .62)); h = A(.40, .29, .025); L.box(c - h, c + h, 'rust_paint', 'metal', bevel=.01, R=R_, at=c, density=.7)
    L.tube([at((-.47, .985, -.67)), at((.47, .985, -.67)), at((.47, .985, .67)), at((-.47, .985, .67)), at((-.47, .985, -.67))], .022, 'steel_dark', None, seg=7, density=.6)
    for a in (-.38, .38):
        L.tube([at((-.36, .17, a)), at((.36, .17, a))], .022, 'steel_dark', None, seg=6)
        for s in (-1, 1): L.tube([at((s * .27, .17, a)), at((s * .285, .17, a)), at((s * .286, .17, a)), at((s * .34, .17, a))], .16, 'steel_dark', None, seg=16, radii=[.185, .185, .155, .15], caps=True, density=.6)
    if load:
        g = np.random.default_rng(seed)
        for _ in range(13): q = at((g.uniform(-.25, .25), .72 + g.uniform(0, .12), g.uniform(-.42, .42))); L.lathe(q, [(0, -.13), (g.uniform(.12, .17), -.03), (g.uniform(.09, .14), .07), (0, .13)], load[g.integers(len(load))], seg=6, density=.5)
def rails(L, pts, zone, gauge=.29, y=None):
    """Two rails on sleepers along a bend."""
    P = curve(pts, 8); D = [0]
    for a, b in zip(P, P[1:]): D.append(D[-1] + np.linalg.norm(b - a))
    P, D = np.array(P), np.array(D); n = int(D[-1] / .62); T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]; S = np.cross(T, A(0, 1, 0))
    for s in (-1, 1): L.tube([p + S[i] * s * gauge + A(0, .085, 0) for i, p in enumerate(P)], .026, 'steel', None, seg=6, density=.5, zone=zone)
    for i in range(n): d = (i + .5) * D[-1] / n; c = np.array([np.interp(d, D, P[:, k]) for k in range(3)]) + A(0, .03, 0); t = np.array([np.interp(d, D, T[:, k]) for k in range(3)]); h = A(.44, .035, .075); L.box(c - h, c + h, 'plank', None, bevel=.01, R=roty(math.atan2(t[0], t[2])), at=c, density=.5, zone=zone)
def props_timber(L, x, z, w, h, along, zone, y=0.0):
    """Two posts and a beam that hold the roof up."""
    d = A(1, 0, 0) if along == 'z' else A(0, 0, 1); e = A(1, 1, 1) * .11
    for s in (-1, 1): c = A(x, y, z) + d * s * w / 2; L.box(c - e * [1, 0, 1] - A(0, .2, 0), c + e * [1, 0, 1] + A(0, h, 0), 'plank', 'climb', bevel=.025, zone=zone, density=.7); q = c - d * s * .30 + A(0, h - .30, 0); L.tube([c + A(0, h - .72, 0), c - d * s * .62 + A(0, h, 0)], .06, 'plank', None, seg=6, zone=zone, density=.5)
    c = A(x, y + h, z); L.box(c - d * (w / 2 + .32) - e * (1 - np.abs(d)), c + d * (w / 2 + .32) + e * (1 - np.abs(d)) + A(0, .12, 0), 'plank', 'climb', bevel=.025, zone=zone, density=.7)
def lantern(L, p, zone, power=26, col=(1.0, .62, .22), drop=.5):
    x, y, z = p; L.prop('lantern_far', (x, y, z), x, 1.4); L.props[-1]['fixed'] = True; L.tube([(x, y + .42, z), (x, y + .42 + drop, z)], .006, 'steel_dark', None, seg=4, zone=zone); L.light((x, y + .15, z), (.06,), power * 5.2, col, zone, 'point')
    for s in (-1, 1): L.emit((x - .028 * s, y + .08, z), (.056 * s, 0, 0), (0, .11, 0), 'plain', zone, 4, col); L.emit((x, y + .08, z - .028 * s), (0, 0, .056 * s), (0, .11, 0), 'plain', zone, 4, col)

def shine(L, t, r, zone, col):
    """The skin of a cap, with the light inside it: brightest at the rim."""
    K = ((1.005, .0), (1.025, .07), (.905, .247), (.625, .378), (.283, .438), (0, .449)); n = 20; e = lambda a, k: t + A(math.cos(a) * r * k[0], r * k[1] + .004, math.sin(a) * r * k[0])
    for j, (u, v) in enumerate(zip(K, K[1:])):
        for i in range(n): a, b = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n; glow(L, [e(b, u), e(a, u), e(a, v), e(b, v)], zone, (.95, .62, .44, .34, .30)[j] * (1.10 if i % 2 else .92), col)
def mushroom(L, x, y, z, h, r, zone, col, seed, power=24):
    """A mushroom that glows from below, and throws back whoever lands on it."""
    g = np.random.default_rng(seed); q = g.random() * 6.28; lean = A(math.cos(q), 0, math.sin(q)) * h * .10; b = A(x, y - .12, z); t = b + A(0, h + .04, 0) + lean; L.tube(curve([b, b + A(0, h * .5, 0) + lean * .1, t], 4), r * .16, 'mushstem', 'concrete', seg=10, radii=list(np.linspace(r * .24, r * .13, 9)), cseg=6)
    L.lathe(t, [(r, -.02), (r * 1.02, r * .07), (r * .90, r * .24), (r * .62, r * .37), (r * .28, r * .43), (0, r * .44)], 'mushcap', seg=22, surf='bouncy', density=.8); shine(L, t, r, zone, col); L.lathe(t, [(r * 1.0, -.02), (r * .97, -r * .07), (r * .55, r * .02), (r * .14, r * .05)], 'mushstem', seg=22, density=.4); L.mark('bouncy', tuple(t + A(0, r * .44, 0))); n = 18
    for i in range(n): a0, a1 = 2 * math.pi * i / n, 2 * math.pi * (i + .62) / n; d = lambda a, k, v: t + A(math.cos(a) * r * k, v, math.sin(a) * r * k); glow(L, [d(a0, .22, -.008), d(a1, .22, -.008), d(a1, .93, -r * .078), d(a0, .93, -r * .078)], zone, 1.15, col)
    for i in range(7): a = g.random() * 6.28; k = g.uniform(.25, .80); hh = r * (.44 - .30 * k * k) + .012; v = r * g.uniform(.05, .10); c = t + A(math.cos(a) * r * k, hh, math.sin(a) * r * k); glow(L, [c + A(v, -v * k * .5, v), c + A(v, -v * k * .5, -v), c + A(-v, v * .3 * k, -v), c + A(-v, v * .3 * k, v)], zone, .9, col)
    L.light(t - A(0, r * .16, 0), (r * .8, r * .8), power, col, zone)
def cavern(L, R, g):
    """The Great Cavern and the Deep Heart: big enough to get lost in, with something to climb wherever you look."""
    import hub as HB; y = lambda x, z: floor(x, z); AQ, PK, LM = (.10, .90, .78), (1.0, .22, .55), (.45, 1.0, .30); lx, lz, lr, ly = LAKE
    for s, k, back in ((-1.42, 'wy_gcav', 'wy_out'),): HB.board(L, k, (23, 2.60, 62.70), (0, 0, -1), 2.9, MIN, HB.TEAL, 1.1, 12, back, .46); [L.tube([(23 + e * 1.1, 2.80, 62.70), (23 + e * 1.1, 3.05, 62.78)], .012, 'steel_dark', None, seg=5) for e in (-1, 1)]
    for x in (26.6, 31.4, 36.4, 41.2, 45.8): h = y(x, 60.55); props_timber(L, x, 60.55, 2.7, 2.55, 'x', GRT, h); lantern(L, (x + .1, h + 2.10, 60.55 + (.70 if x % 2 > 1 else -.70)), GRT, 30, drop=.34)
    rails(L, [(u, y(u, w), w) for u, _, w in ((23.6, 0, 60.55), (30, 0, 60.55), (32.2, 0, 60.55), (34, 0, 60.55), (35.6, 0, 60.55), (40, 0, 60.55), (47, 0, 60.55), (50.4, 0, 60.2), (52.6, 0, 59.0), (54.4, 0, 58.6))], None); cart(L, 52.4, y(52.4, 59.2), 59.15, 2.1, ('rock', 'brass', 'concrete_dark'), 6)
    # ---- the lake, what falls into it, and a hole in the roof with the night above it
    L.water.append(dict(x0=lx - lr - 1.0, z0=lz - lr - 1.0, x1=lx + lr + 1.0, z1=lz + lr + 1.0, y=ly, kind='pond', zone=GRT)); t = R.hit((lx, 4.6, lz), (0, 0, -1), 16)
    if t: w = t[0]; top = 5.4; L.mark('falls', (lx, top, float(w[2]) + .55), 0, h=round(top - ly, 3), w=2.1); L.light((lx, 3.2, float(w[2]) + 1.6), (1.6, .6), 130, (.45, .85, 1.0), GRT, dir=(0, -1, .4)); L.lathe((lx, top - .10, float(w[2]) + .1), [(1.5, -.35), (1.6, 0), (1.2, .22), (0, .26)], 'cavestone', seg=14, surf='concrete')
    L.emit((58.7, 12.62, 53.1), (3, 0, 0), (0, 0, 3), 'sky', GRT, .9, (.55, .78, 1.0)); L.light((60.2, 12.2, 54.6), (2.4, 2.4), 1700, (.50, .74, 1.0), GRT); L.light((60, 9.0, 54), (9, 7), 460, (.40, .62, .78), GRT); L.light((66, 6.5, 57), (4, 4), 130, (.80, .50, .70), GRT); L.light((52.5, 5.0, 50), (4, 4), 130, (.40, .80, .78), GRT); L.light((58.2, 5.6, 76.6), (8, 6), 330, (.62, .48, .92), HRT); L.mark('shaft', (60.2, 9.6, 54.6), 0, w=2.4, d=2.4, drop=10.6, spread=1.5, color=[.42, .68, 1.0], power=.9, zone=GRT)
    # ---- over the water: a bridge between the two high rocks
    a, b = (55.2, y(53.6, 46.9), 47.25), (67.5, y(69.3, 50.2), 49.85); HB.bridge(L, a, b, GRT, 1.15, .42)
    for x, z, rr, p in ((53.0, 46.2, .9, 46), (69.9, 49.6, .9, 46), (66.6, 61.2, .9, 42), (51.2, 52.6, .8, 30), (57.4, 57.6, .8, 46), (63.0, 58.4, .8, 42), (52.0, 74.4, .8, 40), (64.2, 78.4, .8, 40), (59.4, 72.6, .8, 36)):      # lamps on posts
        h = y(x, z); q = HRT if z > 67 else GRT; L.tube([(x, h - .1, z), (x, h + 1.95, z)], .05, 'plank', 'climb', seg=7, cseg=5, caps=True, density=.5); L.tube([(x, h + 1.86, z), (x + .42, h + 1.90, z)], .025, 'plank', None, seg=6, density=.4); lantern(L, (x + .38, h + 1.50, z), q, p, drop=.38)
    # ---- mushrooms, as steps up to the high rocks and along the shore
    for i, (x, z, h, r, c, p) in enumerate(((57.6, 47.6, .9, .85, AQ, 40), (56.9, 45.4, 1.9, .70, AQ, 34), (67.9, 47.2, 1.3, .80, PK, 38), (70.4, 52.9, 1.1, .75, PK, 34), (66.9, 53.6, .6, .95, AQ, 42), (62.6, 60.6, .8, .90, LM, 38), (64.0, 62.2, 1.7, .70, LM, 32), (52.3, 55.2, .6, .80, AQ, 36), (50.4, 49.6, 1.5, .75, PK, 34), (58.4, 44.9, 2.8, .62, AQ, 28), (71.0, 57.9, .7, .6, PK, 24))): mushroom(L, x, y(x, z), z, h, r, GRT, c, 300 + i, p)
    for i in range(150):      # little ones, in rings
        cx, cz, c = ((57.6, 47.6, AQ), (67.9, 47.2, PK), (62.6, 60.6, LM), (52.3, 55.2, AQ), (50.4, 49.6, PK), (66.9, 53.6, AQ))[i % 6]; q = g.random() * 6.28; rr = g.uniform(.9, 1.9); x, z = cx + math.cos(q) * rr, cz + math.sin(q) * rr; h = y(x, z); k = g.uniform(.05, .13)
        if h < ly + .12 or float(R.at(A(x, h + .5, z))[0]) > -.15: continue
        L.tube([(x, h - .03, z), (x + k * .2, h + k * 1.5, z)], k * .20, 'mushstem', None, seg=5, density=.3); L.lathe((x + k * .2, h + k * 1.45, z), [(k, 0), (k * .8, k * .34), (k * .3, k * .56), (0, k * .58)], 'mushcap', seg=8, density=.3); glow(L, [(x + k * .2 + math.cos(v) * k * .9, h + k * 1.44, z + math.sin(v) * k * .9) for v in (0, 1.57, 3.14, 4.71)], GRT, 1.2, c)
    for i, (o, d, n, s, zn, c, e) in enumerate((((51, .8, 46), (-.7, .1, -.6), 7, 1.1, GRT, (.20, .90, 1.0), 44), ((70, 2.6, 52), (1, .1, .1), 7, 1.2, GRT, (.20, .90, 1.0), 46), ((68, .6, 61), (.6, .2, .8), 7, 1.1, GRT, (.95, .30, .80), 40), ((60, 3, 60), (.1, .25, 1), 7, 1.1, GRT, (.20, .90, 1.0), 44), ((50, 1.5, 56), (-1, .2, .1), 6, 1.0, GRT, (.95, .30, .80), 34), ((65, 4, 46), (.5, .5, -1), 7, 1.3, GRT, (.45, .55, 1.0), 48), ((57, 5, 50), (-.5, 1, -.3), 8, 1.4, GRT, (.45, .55, 1.0), 52), ((66, 5, 57), (.5, 1, .4), 8, 1.3, GRT, (.95, .30, .80), 46),
        ((60, .5, 80), (.1, .1, 1), 7, 1.2, HRT, VIOLET, 46), ((65, 1, 75), (1, .1, -.1), 7, 1.1, HRT, VIOLET, 44), ((58, 2.5, 76), (.1, 1, .1), 9, 1.4, HRT, VIOLET, 60), ((57, .5, 72), (.1, .1, -1), 6, 1.0, HRT, HEART, 36), ((52, .5, 79), (-.6, .1, .8), 6, 1.0, HRT, HEART, 38), ((62, 1, 72), (.5, .2, -1), 6, 1.0, HRT, VIOLET, 36))): cluster(L, R, o, d, n, s, zn, c, 120 + i, 1.0, e * 1.9)
    for x, z, p in ((58.2, 76.6, 150), (53.0, 73.2, 60), (48.0, 75.9, 34)): L.light((x, y(x, z) + 3.1, z), (.3,), p, (1.0, .52, .36), HRT, 'point')
    L.mark('refinery', (PAD[0], y(PAD[0], PAD[1]), PAD[1] + .9), math.pi); L.light((PAD[0], y(*PAD[:2]) + 3.9, PAD[1] - .9), (1.2, .4), 150, TUNG, GRT, dir=(0, -1, .35)); L.box((PAD[0] - 2.0, y(*PAD[:2]) - .2, PAD[1] - 1.3), (PAD[0] + 2.0, y(*PAD[:2]) + .012, PAD[1] + 1.75), 'steel_dark', 'metal', bevel=.01, skip='y-')
    for n_, x, z, a, k in (('wooden_crate_01', 53.9, 60.9, .5, 1), ('barrel_03', 54.2, 61.9, 0, 1), ('wooden_crate_02', 59.6, 61.8, 1.2, 1), ('portable_generator', 59.9, 60.5, -2.0, 1), ('ladder_sectioned_01', 51.9, 47.9, .8, 1), ('metal_jerrycan', 59.3, 60.3, .4, 1), ('wooden_crate_01', 65.4, 61.3, .9, 1), ('hand_truck', 50.2, 58.4, 1.1, 1), ('vintage_suitcase', 69.9, 51.0, 2, 1), ('Barrel_01', 54.0, 79.0, 0, 1), ('wooden_crate_02', 62.9, 79.0, .2, 1)): L.prop(n_, (x, y(x, z) + .01, z), a, k)
def large(L, R, pool, want=(5, 4, 3, 5, 3)):
    """Every third place has a large clump, on the ground in front of its wall. Runs last, so that it sees all that stands in the mine."""
    V = L.markers['vein']; y = lambda x, z: float(floor(x, z)); g = np.random.default_rng(51); pts = np.concatenate([p.P for p in L.patches if p.mat not in ('cavefloor', 'cavestone')]); pts = pts[(pts[:, 2] > 57.5) | (pts[:, 0] > 45)]; stand = np.array([p['pos'] for p in L.props], 'f8'); done = [0] * 5; ring = [(math.cos(q), math.sin(q)) for q in np.linspace(0, 6.283, 12, endpoint=False)]
    who = lambda v: 0 if v['area'] == 0 and v['pos'][0] < 46 else 1 if v['area'] == 1 else 2 if v['area'] == 2 and v['pos'][0] < 46 else 3 if v['area'] == 0 else 4; spot = []
    def try_(v, k):
        p = A(*v['pos']); m = A(math.sin(v['yaw']), 0, math.cos(v['yaw'])); side = A(-m[2], 0, m[0])
        for s in g.uniform(1.12, 1.48) * np.array((1, .93, .87, .80)):      # as big as there is room for
            for _ in range(60):
                r = .62 * s; q = p + m * (r + g.uniform(-.05, .5)) + side * g.uniform(-.9, .9); x, z = q[0], q[2]; h = y(x, z); edge = [y(x + c * r * .8, z + e * r * .8) for c, e in ring]
                if L.zone_at(x, z) != L.zone_at(p[0] + m[0] * .3, p[2] + m[2] * .3) or max(edge) - min(edge) > .30 * s or any(float(R.at(A(x, h + u * s, z))[0]) > -w * s for u, w in ((.62, .40), (.95, .46), (1.35, .20))): continue
                if abs(x - 23) < 1.5 + r and z < 78.5 or abs(z - 60.55) < 1.5 + r and 23 < x < 55.5 or min(math.hypot(x - 16, z - 71), math.hypot(x - 30, z - 71.5)) < 2.9 + r or math.hypot(x - PAD[0], z - PAD[1]) < 3.0 + r or math.hypot(x - pool[0], z - pool[1]) < 4.5 + r or x > 45 and h < LAKE[3] + .25: continue
                if any(float(np.hypot(c - x, e - z)) < 1.0 + r for c, _, e in spot) or any(u is not v and math.hypot(u['pos'][0] - x, u['pos'][2] - z) < r + .75 for u in V) or (np.hypot(stand[:, 0] - x, stand[:, 2] - z) < r + .55).any(): continue
                d = pts[(np.abs(pts[:, 0] - x) < r + .12) & (np.abs(pts[:, 2] - z) < r + .12) & (pts[:, 1] > h - .1) & (pts[:, 1] < h + 1.5 * s)]
                if len(d): continue
                t = R.hit((x, h + .9, z), m)
                if not t or np.linalg.norm(t[0] - A(x, h + .9, z)) < r + 1.5: continue      # there has to be a way past it
                f = norm(A(y(x - .5, z) - y(x + .5, z), 1, y(x, z - .5) - y(x, z + .5))); w = norm(f * .7 + A(0, .3, 0) + m * .10); v.update(pos=[round(float(c), 3) for c in (x, min(edge + [h]) + .02, z)], yaw=round(math.atan2(w[0], w[2]), 4), tilt=round(float(-math.asin(w[1])), 4), large=round(float(s), 3)); spot.append((x, h, z)); return True
    for k in range(5):
        own = [v for v in V if who(v) == k]; own = [own[i] for i in g.permutation(len(own))]
        for far in (4.5, 2.5, 0):
            for v in own:
                if done[k] < want[k] and not v['large'] and not any(math.hypot(v['pos'][0] - c, v['pos'][2] - e) < far for c, _, e in spot): done[k] += bool(try_(v, k))
    print('large clumps', done, sorted(v['large'] for v in V if v['large'])); assert done == list(want), 'no room for a large clump'
def mine(L):
    R = Rock().surface(L); g = np.random.default_rng(7); y = lambda x, z: floor(x, z); air = lambda *p: float(R.at(A(*p))[0])
    # ---- the mouth: dressed stone round the opening, timber behind it
    for a, b in (((20.0, 0, 57.72), (20.72, 4.2, 58.9)), ((25.28, 0, 57.72), (26.0, 4.2, 58.9)), ((20.0, 3.55, 57.72), (26.0, 4.2, 58.9))): L.box(a, b, 'oldstone', 'concrete', bevel=.05)
    L.box((19.9, -.40, 57.85), (26.1, .018, 59.05), 'oldstone', 'concrete', bevel=.012, zone=MIN)      # the sill
    for z in (59.0, 62.9, 65.4): props_timber(L, 23, z, 4.0, 3.15 if z < 60 else 3.25, 'z', MIN); lantern(L, (23 + (.95 if z != 62.9 else -1.25), 2.45, z), MIN, 30, drop=.30)
    cavern(L, R, g)
    rails(L, [(23, .0, 77.0), (23, 0, 70), (23, 0, 64), (23, 0, 58.5), (23.2, 0, 56.4), (24.4, 0, 54.9), (26.6, 0, 54.5), (28.4, 0, 54.5)], None); L.box((22.55, 0, 77.1), (23.45, .55, 77.3), 'plank', 'wood', bevel=.03); cart(L, 23, 0, 75.4, 0, ('rock', 'brass', 'concrete_dark'), 3); cart(L, 27.6, 0, 54.5, math.pi / 2, ('rock', 'rust', 'brass'), 4)
    # ---- the two ways on: walls of stone with a gate in them
    for x, z, a, k in ((16.0, 71.0, 1, -1), (30.0, 71.5, 2, 1)):
        for p, q in (((x - .22, -.4, z - 3.4), (x + .22, 4.4, z - 1.12)), ((x - .22, -.4, z + 1.12), (x + .22, 4.4, z + 3.4)), ((x - .22, 2.62, z - 1.12), (x + .22, 4.6, z + 1.12))): L.box(p, q, 'oldstone', 'concrete', bevel=.02, zone=MIN)
        for s in (-1, 1): L.box((x - .30, 0, z + s * 1.20 - .13), (x + .30, 2.72, z + s * 1.20 + .13), 'plank', 'climb', bevel=.03, zone=MIN)
        L.box((x - .32, 2.60, z - 1.50), (x + .32, 2.86, z + 1.50), 'plank', 'climb', bevel=.03, zone=MIN); L.mark('gallery', (x, 0, z), math.pi / 2 * -k, area=a, w=2.14, h=2.60); c = (.70, .84, 1.0) if a == 1 else HEART; s = 'sign_drift' if a == 1 else 'sign_heart'
        o = A(x - k * .335, 2.95, z); L.box(np.minimum(o - [0, .05, 1.35], o + [k * .1, .50, 1.35]), np.maximum(o - [0, .05, 1.35], o + [k * .1, .50, 1.35]), 'steel_dark', None, bevel=.01, zone=MIN); L.emit(o + A(-k * .012, 0, -k * 1.28), (0, 0, k * 2.56), (0, .43, 0), s, MIN, 1.9); L.light(o + A(-k * .5, .1, 0), (.2, 2.2), 14, c, MIN, dir=(-k * .6, -1, 0))
        lantern(L, (x - k * 1.0, 1.95, z + 1.35), MIN, 16, drop=.5)
    # ---- light: lamps where people work, and what glows by itself
    for x, z, h, e, zn in ((19.6, 66.8, 2.7, 60, MIN), (26.4, 70.0, 3.0, 80, MIN), (20.0, 74.0, 3.1, 80, MIN), (24.6, 77.2, 2.7, 50, MIN), (9.6, 70.0, 3.2, 70, SLV), (8.4, 77.4, 2.9, 54, SLV), (11.2, 65.6, 2.8, 44, SLV), (34.6, 68.0, 1.7, 40, HRT)):
        t = R.hit((x, h, z), (0, 1, 0)); lantern(L, (x, h, z), zn, e, (1.0, .66, .30) if zn != SLV else (1.0, .80, .56), drop=max(.2, t[0][1] - h - .30) if t else .5)
    for i, (o, d, n, s, zn, c, e) in enumerate((((9.0, 1.6, 72), (-1, .1, .35), 6, .85, SLV, COLD, 26), ((8.0, 1.4, 79), (-.6, .2, 1), 5, .7, SLV, COLD, 20), ((10.6, 2.6, 71), (.1, 1, -.4), 7, .8, SLV, COLD, 24), ((37, 1.2, 70), (1, .10, -.6), 7, 1.05, HRT, VIOLET, 42), ((36, 1.0, 76), (-1, .2, .5), 7, 1.0, HRT, VIOLET, 36), ((38.5, 1.5, 80), (.25, .1, 1), 6, 1.1, HRT, VIOLET, 40), ((40, 2.4, 74), (1, .35, .1), 6, .95, HRT, VIOLET, 32), ((36.0, 0.2, 66.6), (0, .1, -1), 5, .8, HRT, VIOLET, 24), ((37, 3, 72), (-.2, 1, .1), 8, 1.2, HRT, VIOLET, 46), ((21, 2.4, 76), (-.8, .35, 1), 5, .55, MIN, (.35, 1, .75), 16), ((25, 2.4, 67), (1, .5, -.6), 5, .5, MIN, (.35, 1, .75), 14))): cluster(L, R, o, d, n, s, zn, c, 60 + i, .9, e)
    # ---- the heart itself: amber as tall as three apes, on a rock in the water
    px, pz, pr_, py = POOL; L.lathe((px, py - 1.3, pz), [(1.75, 0), (1.45, .7), (1.22, 1.22), (.95, 1.50), (.35, 1.62), (0, 1.64)], 'cavestone', seg=13, surf='concrete'); b = A(px, py + .25, pz)
    for i, (w, l, r) in enumerate((((.02, 1, .03), 3.3, .46), ((.45, 1, .25), 2.0, .27), ((-.5, 1, .2), 1.8, .25), ((.1, 1, -.55), 1.9, .24), ((-.25, 1, -.45), 1.3, .19), ((.75, 1, -.2), 1.1, .16), ((-.2, 1, .75), 1.2, .17))): crystal(L, b + A(w[0], 0, w[2]) * .55, w, l, r, HRT, HEART, 200 + i, 1.5)
    L.light((px, py + 2.2, pz), (.45,), 330, HEART, HRT, 'point'); L.light((px + .9, py + .5, pz - .9), (.2,), 60, HEART, HRT, 'point'); L.mark('heart', (px, py + 1.7, pz)); L.water.append(dict(x0=px - 4.5, z0=pz - 4.5, x1=px + 4.5, z1=pz + 4.5, y=py, kind='pond', zone=HRT))
    # ---- stone that has been dripping for a long time
    for _ in range(1500):
        z0 = L.zone_at(x := g.uniform(5, 73), z := g.uniform(43, 84))
        if len(L.markers['drip']) >= 62 or not z0 or z < 63 and x < 47 or air(x, y(x, z) + 1.6, z) > -.5 or min(abs(x - 16), abs(x - 30)) < 2.4 or abs(x - 60.2) + abs(z - 54.6) < 3.4 or any(math.hypot(x - m['pos'][0], z - m['pos'][2]) < 1.5 for m in L.markers['drip']): continue
        t = R.hit((x, y(x, z) + 1.6, z), (0, 1, 0))
        if not t or t[1][1] > -.6: continue
        l = g.uniform(.35, 1.25) * min(1, (t[0][1] - y(x, z) - 2.2) / 1.6)
        if l < .25: continue
        w = l * g.uniform(.13, .20); L.lathe(t[0] + A(0, .12, 0), [(0, -l), (w * .22, -l * .78), (w * .5, -l * .4), (w, -.10), (w * 1.7, .14)], 'cavestone', seg=8, density=.5); L.mark('drip', t[0] - A(0, l, 0))
        if g.random() < .4 and abs(x - 23) > 1.6: k = l * .55; L.lathe((x, y(x, z) - .08, z), [(w * 1.9, 0), (w * 1.1, k * .3), (w * .5, k * .75), (0, k)], 'cavestone', seg=8, surf='concrete', density=.5)
    # ---- where the ore is
    n = [0] * 5; GR = ((0, MIN, 15, ((23, 71.5), (20, 76), (26.5, 67.5))), (1, SLV, 12, ((9.6, 71), (8.2, 78), (11, 65.4))), (2, HRT, 9, ((37, 73), (36.4, 67.7), (40.4, 80), (35.0, 77))), (0, GRT, 15, ((52, 48), (56, 52), (68, 59), (68, 51), (58, 61), (51, 57), (62, 60), (66, 62))), (2, HRT, 9, ((53, 73), (58, 80), (64, 76), (60, 72), (52.5, 78))))
    for k, (a, zn, want, cen) in enumerate(GR):
        for _ in range(2400):
            if n[k] >= want: break
            x, z = cen[g.integers(len(cen))]; w = 1.2 if k < 3 else 1.9; x, z = x + g.normal() * w, z + g.normal() * w; o = A(x, y(x, z) + g.uniform(.75, 1.75), z); q = g.random() * 6.283
            if x < 46 and k > 2 or x > 45 and k < 3 or air(*o) > -.4: continue
            t = R.hit(o, (math.cos(q), g.uniform(-.12, .12), math.sin(q)))
            if not t or abs(t[1][1]) > .50: continue
            p, m = t; f = p + m * .9
            if L.zone_at(p[0], p[2]) != zn or k < 3 and p[2] < 64.2 or min(math.hypot(p[0] - 16, p[2] - 71), math.hypot(p[0] - 30, p[2] - 71.5)) < 3.1 or air(f[0], y(f[0], f[2]) + .9, f[2]) > -.30 or not .45 < p[1] - y(f[0], f[2]) < 2.0: continue
            if k == 2 and math.hypot(f[0] - px, f[2] - pz) < 3.6 or k == 3 and (y(f[0], f[2]) < LAKE[3] + .1 or math.hypot(f[0] - PAD[0], f[2] - PAD[1]) < 2.6) or any(np.linalg.norm(p - A(*v['pos'])) < 1.9 for v in L.markers['vein']): continue
            m = norm(m * [1, .6, 1]); L.mark('vein', p - m * .05, math.atan2(m[0], m[2]), area=a, tilt=round(float(-math.asin(m[1])), 4), large=0); n[k] += 1
    print('veins', n)
    # ---- what the miners left
    pr = L.prop
    for q in (('wooden_crate_01', (20.4, 0, 65.6), .4), ('wooden_crate_02', (20.6, 0, 66.8), 1.2), ('barrel_03', (25.4, 0, 66.0), 0), ('ladder_sectioned_01', (18.6, 0, 78.6), .8), ('portable_generator', (25.9, 0, 77.6), -2.2), ('metal_jerrycan', (25.2, 0, 78.2), .4), ('hand_truck', (18.2, 0, 73.4), 1.8), ('Barrel_01', (12.6, .3, 67.0), 0), ('wooden_crate_02', (7.4, .75, 69.2), .7), ('drill_press_01', (11.8, .4, 74.6), 2.6), ('vintage_suitcase', (33.6, -.6, 70.2), .7), ('wooden_crate_01', (35.0, -1.2, 67.4), .3)): pr(q[0], (q[1][0], y(q[1][0], q[1][2]) + .01, q[1][2]), q[2])
    g2 = np.random.default_rng(3)
    for _ in range(900):
        if len([1 for p in L.props if p['name'] in ('rock_07', 'rock_09')]) >= 52: break
        x, z = g2.uniform(5, 73), g2.uniform(43, 84)
        if not L.zone_at(x, z) or x < 47 and z < 64 or math.hypot(x - PAD[0], z - PAD[1]) < 2.8 or not -1.0 < air(x, y(x, z) + .5, z) < -.15 or abs(x - 23) < 1.3 or min(abs(x - 16), abs(x - 30)) < 2: continue
        pr(('rock_07', 'rock_09')[g2.integers(2)], (x, y(x, z) - .03, z), g2.uniform(0, 6), g2.uniform(.6, 1.5)); L.props[-1]['fixed'] = True
    large(L, R, (px, pz))
    return R

# ================================================================================================ the market
def piece(L, base, kind, k, mat, surf='wood'):
    """A chess piece, k metres tall."""
    prof = dict(king=[(.30, 0), (.31, .05), (.25, .09), (.26, .12), (.17, .18), (.12, .34), (.11, .55), (.19, .60), (.13, .63), (.15, .70), (.19, .84), (.10, .90), (0, .92)], pawn=[(.30, 0), (.31, .06), (.24, .12), (.24, .16), (.13, .26), (.10, .50), (.20, .56), (.11, .60), (.17, .68), (.21, .79), (.17, .92), (.08, .99), (0, 1.0)], rook=[(.30, 0), (.31, .06), (.25, .11), (.26, .15), (.17, .24), (.15, .62), (.22, .70), (.23, .72), (.23, .98), (.17, .98), (.17, .88), (0, .88)])[kind]; L.lathe(base, [(r * k, h * k) for r, h in prof], mat, seg=26, surf=surf, density=.8)
    if kind == 'king': c = A(*base) + A(0, .92 * k, 0); L.box(c - A(.016, .02, .016) * k, c + A(.016, .10, .016) * k, mat, None, bevel=.006); L.box(c + A(-.045, .035, -.016) * k, c + A(.045, .065, .016) * k, mat, None, bevel=.006)
def neon(L, key, p, n, w, zone, col, glowp=26, back=True):
    """A name in tube light on its board."""
    p, u, n = on_wall(L, p, n); h = w / 6
    if back: a, b = p - u * (w / 2 + .07) - A(0, h / 2 + .06, 0), p + u * (w / 2 + .07) + A(0, h / 2 + .06, 0) + n * .09; L.box(np.minimum(a, b), np.maximum(a, b), 'steel_dark', None, bevel=.015, zone=zone)
    L.emit(p - u * w / 2 - A(0, h / 2, 0) + n * .097, u * w, A(0, h, 0), 'sign_' + key, zone, 2.1); L.light(p + n * .55 - A(0, h * .3, 0), (w * .8, .25), glowp, col, zone, dir=tuple(n * .7 + A(0, -1, 0)))
def awning(L, p, n, w, deep, mats, zone, drop=.42):
    """Cloth over a stall, in stripes."""
    p, u, n = on_wall(L, p, n); k = max(5, int(w / .42)) | 1; f = n * deep - A(0, drop, 0)
    for i in range(k):
        a = p + u * (-w / 2 + w * i / k); e = u * w / k; m = mats[i % 2]; L.quad(a + f, e, -f, m, None, zone=zone, density=.6, split=False); L.quad(a + f + e - A(0, .012, 0), -e, -f, m, None, zone=zone, density=.5, split=False); L.quad(a + f - A(0, .20, 0), e, A(0, .20, 0), m, None, zone=zone, density=.6, split=False)
    for s in (-1, 1): q = p + u * s * w / 2; L.tube([q - A(0, .62, 0), q + f + A(0, -.02, 0)], .017, 'steel_dark', None, seg=6)
    L.tube([p + f - u * w / 2, p + f + u * w / 2], .022, 'steel_dark', None, seg=7)
def board(L, x, y, z, n, w, h, kind, zone, **kw):
    """A dark frame on a wall, for a screen the game puts there. Returns the marker."""
    p, u, n = on_wall(L, (x, y, z), n); a, b = p - u * (w / 2 + .11) - A(0, h / 2 + .11, 0), p + u * (w / 2 + .11) + A(0, h / 2 + .11, 0) + n * .12; L.box(np.minimum(a, b), np.maximum(a, b), 'steel_dark', 'metal', bevel=.03, zone=zone); L.mark(kind, p + n * .13, math.atan2(n[0], n[2]), w=w, h=h, **kw)
def market(L):
    pr = L.prop; q = lambda x0, z0, x1, z1, m, y=.004: L.quad((x0, y, z1), (x1 - x0, 0, 0), (0, 0, z0 - z1), m, None, density=.7); W0, W1, N_, S_ = 8.15, 37.85, 38.15, 57.85
    # ---- the way in from Arrivals
    for x in (19.85, 26.15): L.box((x - .17, 0, 37.62), (x + .17, 3.9, 38.36), 'woodslat', 'climb', bevel=.02); [L.box((x - .19, y, 37.60), (x + .19, y + .05, 38.38), 'brass', None, bevel=.008, density=.5) for y in (.25, 1.10, 3.70)]
    L.box((19.7, 3.62, 37.62), (26.3, 3.95, 38.36), 'paint_brown', 'wood', bevel=.02); L.light((23, 3.0, 37.2), (2.8, .2), 26, NEON['gold'], 7, dir=(0, -1, -.6)); neon(L, 'way', (23, 4.55, 38.15), (0, 0, 1), 3.4, MKT, TUNG, 16)
    # ---- piers, galleries to climb along, a railing
    for x in (19.2, 26.8):
        for z in (43.0, 48.0, 53.0): L.box((x - .36, 0, z - .36), (x + .36, 8, z + .36), 'brick_dark', 'climb', bevel=.04); [L.box((x - .39, y, z - .39), (x + .39, y + d, z + .39), m, None, bevel=.02, density=.6) for y, d, m in ((0, .34, 'concrete_dark'), (4.05, .10, 'brass'), (7.55, .45, 'concrete_dark'))]
    for s, x0, x1, xe in ((1, W0, 10.7, 10.7), (-1, 35.3, W1, 35.3)):
        L.box((x0, 4.08, 40.0), (x1, 4.36, 56.0), 'plank', 'wood', bevel=.02); [L.box((x0, 3.86, z - .09), (x1, 4.08, z + .09), 'steel_dark', 'metal', bevel=.01, density=.6) for z in np.arange(40.4, 56, 3.05)]; L.box((xe - .06, 3.98, 40.0), (xe + .06, 4.42, 56.0), 'paint_brown', 'climb', bevel=.015)
        for z in np.arange(40.0, 56.1, 1.6): L.box((xe - .035, 4.36, z - .035), (xe + .035, 5.32, z + .035), 'steel_dark', None, bevel=.01, density=.5)
        for y in (4.72, 5.02): L.tube([(xe, y, 40.0), (xe, y, 56.0)], .014, 'steel_dark', None, seg=5, density=.4)
        L.box((xe - .05, 5.28, 39.95), (xe + .05, 5.36, 56.05), 'woodslat', 'climb', bevel=.015)
        for z in (40.0, 56.0): L.box((min(x0, x1), 5.28, z - .05), (max(x0, x1), 5.36, z + .05), 'woodslat', 'climb', bevel=.015); L.box((min(x0, x1), 4.36, z - .02), (max(x0, x1), 5.28, z + .02), 'steel_dark', 'metal', bevel=.008, density=.5)
        shaft_ladder(L, (x1 + .02 if s > 0 else x0 - .02, 0, 56.0 - .5), 4.9, (s, 0, 0), mat='metal_red')
        for i, z in enumerate((42.2, 45.6, 49.0, 52.4)):      # windows of people who live above their shops
            xw = W0 if s > 0 else W1; n = A(s, 0, 0); p, u, n = on_wall(L, (xw, 6.1, z), n); lit = (i + (s > 0)) % 3 != 1; a, b = p - u * .62 - A(0, .80, 0), p + u * .62 + A(0, .80, 0) + n * .07; L.box(np.minimum(a, b), np.maximum(a, b), 'paint_brown', None, bevel=.02)
            for du in (-1, 1): c = p + u * du * .285 - A(0, .69, 0) + n * .073; L.emit(c - u * .255, u * .51, A(0, 1.38, 0), 'plain', MKT, 1.5 if lit else .05, (1.0, .66, .30) if i % 2 else (1.0, .80, .52)); c = p + u * du * .92 + n * .05; h = np.abs(u) * .26 + A(0, .80, 0) + np.abs(n) * .02; L.box(c - h, c + h, ('metal_green', 'metal_blue')[i % 2], None, bevel=.01, density=.6)
            for k in (-.23, .23): a, b = p - u * .52 + A(0, k - .015, 0) + n * .07, p + u * .52 + A(0, k + .015, 0) + n * .085; L.box(np.minimum(a, b), np.maximum(a, b), 'paint_brown', None, density=.4)
            if lit: L.light(p + n * .3, (.9, 1.2), 26, (1.0, .70, .36), MKT, dir=tuple(n))
        b = PR_box('planter_box_01')
        for z in (41.6, 47.3, 53.6): pr('planter_box_01', (xe + (-.32 if s > 0 else .32), 4.36 - b[0][1], z), math.pi / 2); L.props[-1]['fixed'] = True; pr('fern_far', (xe + (-.32 if s > 0 else .32), 4.36 + (b[1] - b[0])[1] * .82, z), z, 1.2)
    # ---- roof: beams, and strings of lamps from side to side
    for z in (40.2, 43.0, 48.0, 53.0, 57.6): L.box((W0, 7.45, z - .16), (W1, 8.0, z + .16), 'concrete_dark', 'concrete', skip='y+', bevel=.03, density=.6)
    for j, (z, y0) in enumerate(((41.6, 5.9), (45.4, 5.7), (50.4, 5.9), (55.0, 5.7))):
        P = [A(10.9 + 24.2 * t, y0 - 4 * .75 * t * (1 - t) + .0, z + .5 * math.sin(t * 6 + j)) for t in np.linspace(0, 1, 23)]; L.tube(P, .010, 'rubber', None, seg=4, density=.3)
        for i, p in enumerate(P[1:-1]): c = ((1.0, .50, .10), (1.0, .50, .10), (1.0, .18, .12), (.16, .70, 1.0))[(i + j) % 4]; L.lathe(p - A(0, .115, 0), [(0, 0), (.034, .02), (.040, .055), (.018, .10)], 'brass', seg=6, density=.3); [glow(L, [p + (u * .052 * e - A(0, .075, 0)), p - A(0, .135, 0), p - (u * .052 * e + A(0, .075, 0)), p - A(0, .02, 0)], MKT, 1.7, c) for u in (A(1, 0, 0), A(0, 0, 1)) for e in (1, -1)]
        for x in (14.5, 23.0, 31.5): L.light((x, y0 - .75, z), (2.6, .5), 150, (1.0, .72, .42), MKT)
    for x, z in ((15, 43.8), (23, 48.0), (31, 43.8), (15, 52.4), (31, 52.4), (23, 41.5), (23, 55.4)): L.light((x, 7.3, z), (2.2, 2.2), 250, (1.0, .80, .58), MKT)
    # ---- the aisle: a strip of dark stone between brass, straight on to the mine
    q(21.0, 38.2, 25.0, 57.7, 'terrazzo_dark', .0035); [q(x - .02, 38.2, x + .02, 57.7, 'brass', .0045) for x in (21.0, 25.0)]; line(L, [(23, 39.4), (23, 53.6)], 'line_orange', .14, .006)
    for z in (44.2, 50.6):      # trees in tubs, with seats round them
        L.lathe((23, 0, z), [(1.42, 0), (1.44, .10), (1.36, .44), (1.30, .50), (1.02, .50), (.98, .40)], 'concrete', seg=32, surf='concrete'); L.disc((23, .42, z), (0, 1, 0), 1.0, 'moss', 24, 'foliage'); L.lathe((23, .50, z), [(1.44, 0), (1.44, .055), (1.04, .055), (1.04, 0)], 'woodslat', seg=32, surf='wood')
        t = [A(23, .3, z), A(23.12, 1.6, z + .08), A(22.9, 2.9, z - .06), A(23.05, 4.1, z)]; L.tube(curve(t, 5), .2, 'bark', 'climb', seg=12, radii=list(np.linspace(.21, .10, 16)), cseg=8)
        for i in range(7): a = i * .9 + z; y = 2.3 + i * .30; e = A(23 + math.cos(a) * 1.25, y + .75, z + math.sin(a) * 1.25); L.tube(curve([A(23, y, z), A(23 + math.cos(a) * .6, y + .45, z + math.sin(a) * .6), e], 4), .05, 'bark', 'climb', seg=7, radii=list(np.linspace(.060, .022, 9)), cseg=5); pr('fern_far', e - A(0, .12, 0), a, 1.7)
        for a in np.arange(0, 6.2, math.pi / 4): L.light((23 + math.cos(a) * 1.55, .09, z + math.sin(a) * 1.55), (.25, .08), 2.4, TUNG, MKT)
    # ---- the Gambit: a wooden floor, two tables, and the two who are always waiting
    L.box((8.6, 0, 42.6), (17.6, .12, 54.6), 'parquet', 'wood', bevel=.03, skip='y-'); [L.box(a, b, 'brass', None, density=.5) for a, b in (((17.58, .02, 42.6), (17.62, .10, 54.6)), ((8.6, .02, 42.58), (17.6, .10, 42.62)), ((8.6, .02, 54.58), (17.6, .10, 54.62)))]
    for i, z in enumerate((45.8, 51.4)):
        L.box((10.9, .12, z - 1.9), (15.3, .134, z + 1.9), 'velour', 'carpet', skip='y-', bevel=.005); L.mark('chess', (13.1, .12, z), math.pi / 2, slot=i); L.tube([(13.1, 7.45, z), (13.1, 3.15, z)], .012, 'steel_dark', None, seg=5); L.lathe((13.1, 2.86, z), [(.46, 0), (.44, .05), (.20, .24), (.06, .34)], 'metal_green', seg=26, surf='metal'); L.emit((12.98, 2.90, z - .12), (.24, 0, 0), (0, 0, .24), 'plain', MKT, 5, TUNG); L.light((13.1, 2.84, z), (.5, .5), 95, (1.0, .82, .58), MKT)
    piece(L, (9.6, .12, 48.6), 'king', 2.3, 'ebony'); piece(L, (16.6, .12, 48.6), 'king', 2.3, 'ivory'); piece(L, (16.7, .12, 43.4), 'pawn', 1.15, 'ivory'); piece(L, (9.4, .12, 53.8), 'rook', 1.2, 'ebony'); neon(L, 'gambit', (W0, 3.25, 48.6), (1, 0, 0), 3.2, MKT, NEON['green'], 34)
    pr('wooden_bookshelf_worn', (8.42, .12, 44.6), math.pi / 2, .9); pr('ArmChair_01', (9.6, .12, 46.6), 1.3); pr('ArmChair_01', (9.6, .12, 50.6), 1.8); pr('standing_chalkboard_01', (9.3, .12, 52.0), 1.2); hang(L, 'art_guest', (W0 + .01, 2.2, 47.0), math.pi / 2, 1.4); hang(L, 'art_founder', (W0 + .01, 2.2, 50.4), math.pi / 2, 1.5); pr('potted_plant_04', (16.9, .12, 54.0), 1, 1.2)
    # ---- the Back Door: three machines that change the rules, and the Vault, with Coins
    for x, k, key, col, m in ((13.2, 'mods', 'mods', NEON['pink'], 'awning_blue'), (32.6, 'coins', 'vault', NEON['gold'], 'awning_red')):
        w = 3.0 if k == 'mods' else 2.8; board(L, x, 1.98, N_, (0, 0, 1), w, 1.80, k, MKT); neon(L, key, (x, 3.42, N_), (0, 0, 1), 2.9, MKT, col, 40); [L.box((x + s * (w / 2 + .42) - .16, 0, N_), (x + s * (w / 2 + .42) + .16, 3.95, N_ + .26), 'steel_dark' if k == 'mods' else 'brass', 'metal', bevel=.025) for s in (-1, 1)]
        L.box((x - w / 2, 0, N_), (x + w / 2, .84, N_ + .42), 'steel_dark' if k == 'mods' else 'metal_green', 'metal', bevel=.03); L.box((x - w / 2 - .04, .84, N_), (x + w / 2 + .04, .90, N_ + .48), 'brass', 'metal', bevel=.012); L.light((x, 3.0, 39.6), (2.2, .3), 90, TUNG, MKT, dir=(0, -1, -.35))
    for i in range(3): L.lathe((12.1 + i * 1.1, .90, 38.50), [(.15, 0), (.15, .02), (.12, .045), (.10, .045)], ('metal_green', 'metal_blue', 'metal_red')[i], seg=18)
    c = A(36.0, 1.75, 38.17); L.tube([c, c + A(0, 0, .10), c + A(0, 0, .101), c + A(0, 0, .22)], 1.0, 'steel', 'metal', seg=36, radii=[1.18, 1.18, .98, .94], caps=True)      # the vault's door
    for a in np.arange(0, 6.2, math.pi / 5): L.tube([c + A(math.cos(a) * .80, math.sin(a) * .80, .20), c + A(math.cos(a) * .80, math.sin(a) * .80, .27)], .055, 'brass', None, seg=10, caps=True); 
    for a in np.arange(0, 6.2, math.pi / 3): L.tube([c + A(0, 0, .30), c + A(math.cos(a) * .42, math.sin(a) * .42, .30)], .022, 'brass', 'climb', seg=7)
    L.tube([c + A(math.cos(a) * .40, math.sin(a) * .40, .30) for a in np.linspace(0, 2 * math.pi, 25)], .024, 'brass', 'climb', seg=7)
    # ---- a café under the east gallery
    L.box((34.9, 0, 41.2), (35.6, 1.02, 45.4), 'woodslat', 'wood', bevel=.03); L.box((34.78, 1.02, 41.1), (35.72, 1.08, 45.5), 'terrazzo', 'tile', bevel=.015); L.box((37.35, 1.35, 41.4), (37.85, 1.40, 45.2), 'woodslat', 'wood', bevel=.01); L.box((37.35, 2.0, 41.4), (37.85, 2.05, 45.2), 'woodslat', 'wood', bevel=.01); neon(L, 'cafe', (W1, 3.05, 43.3), (-1, 0, 0), 2.6, MKT, NEON['pink'], 26); awning(L, (36.0, 3.62, 43.3), (-1, 0, 0), 4.4, 1.3, ('awning_red', 'awning_pale'), MKT)
    for z in (41.8, 42.9, 44.0, 45.1): pr('bar_chair_round_01', (34.3, 0, z), z, .82)
    rg = np.random.default_rng(9)
    for y in (1.40, 2.05):
        for z in np.arange(41.6, 45.1, .34): n = ('brass_vase_01', 'brass_vase_01', 'metal_jerrycan')[rg.integers(3)]; b = PR_box(n); k = .26 / (b[1] - b[0])[1]; k = min(k, .28 / max((b[1] - b[0])[0], (b[1] - b[0])[2])); pr(n, (37.6, y - b[0][1] * k, z), rg.uniform(0, 6), k); L.props[-1]['fixed'] = True
    pr('CashRegister_01', (35.25, 1.08, 42.0), -math.pi / 2, .9); pr('bananas', (35.2, 1.08, 44.2), .8, 1.0); pr('outdoor_table_chair_set_01', (30.4, 0, 42.6), .5); pr('outdoor_table_chair_set_01', (30.2, 0, 46.2), 2.2); L.light((35.2, 2.9, 43.3), (.4, 3.4), 110, TUNG, MKT); pr('CoffeeCart_01', (36.9, 0, 40.9), -math.pi / 2)
    # ---- the outfitter: picks on the wall, sacks of ore, and the counter
    board(L, W1, 2.02, 50.6, (-1, 0, 0), 3.2, 1.92, 'outfit', MKT); neon(L, 'outfit', (W1, 3.38, 50.6), (-1, 0, 0), 3.3, MKT, NEON['gold'], 34); L.light((36.2, 3.7, 50.6), (.4, 5.6), 170, TUNG, MKT, dir=(.35, -1, 0))
    for s in (-1, 1):
        z = 50.6 + s * 2.72; L.box((37.74, .9, z - .92), (37.85, 3.1, z + .92), 'woodslat', 'wood', bevel=.02); [L.box((37.66, y, z - .92), (37.85, y + .05, z + .92), 'brass', None, bevel=.008, density=.5) for y in (.88, 3.07)]
        for i in range(3): L.mark('pickrack', (37.70, 2.05, z + (i - 1) * .56 * -1), -math.pi / 2, slot=(0 if s < 0 else 3) + (2 - i if s < 0 else 2 - i))
    for i, (z, k) in enumerate(((47.0, 1.0), (54.2, 1.0))): L.box((37.1, 0, z - .55), (37.85, .62, z + .55), 'plank', 'wood', bevel=.02); [L.lathe((37.45 + rg.uniform(-.12, .12), .62 + rg.uniform(0, .1), z + rg.uniform(-.36, .36)), [(0, -.09), (.12, -.02), (.09, .06), (0, .11)], ('rock', 'rust', 'brass', 'concrete_dark')[rg.integers(4)], seg=6, density=.4) for _ in range(14)]
    pr('Shelf_01', (36.9, 0, 56.6), math.pi, .9); pr('wooden_crate_01', (34.6, 0, 56.9), .3); pr('Barrel_01', (35.6, 0, 57.1), .8)
    # ---- the south wall: the mouth of the mine, the machine beside it, and a map of what is down there
    neon(L, 'mine', (23, 5.0, S_), (0, 0, -1), 4.2, MKT, NEON['gold'], 60); L.mark('refinery', (31.0, 0, 57.0), math.pi); L.box((28.9, .001, 54.95), (33.1, .012, 57.85), 'steel_dark', 'metal', skip='y-', bevel=.005); L.decal((28.9, .016, 54.9), (4.2, 0, 0), (0, 0, -.5), 'stripes', alpha=.85); L.light((31.0, 5.6, 55.2), (1.6, .4), 240, TUNG, MKT, dir=(0, -1, .35)); neon(L, 'crusher', (31.0, 4.62, S_), (0, 0, -1), 2.7, MKT, TUNG, 20)
    for i, x in enumerate((17.4, 14.9)): lightbox(L, (x, 2.35, S_), (0, 0, -1), 1.7, 2.55, ('poster_mine', 'poster_map')[i], MKT, 24, (1, .86, .62))
    bench(L, 13.9, 57.1, 18.4, 57.6); pr('hand_truck', (19.3, 0, 57.3), 2.6); pr('wooden_crate_02', (12.4, 0, 57.0), .4); pr('barrel_03', (11.5, 0, 57.2), .1); pr('potted_plant_04', (26.9, 0, 57.3), 0, 1.15); [candles(L, x, 0, z, MKT, 5, 80 + i, .16, 5) for i, (x, z) in enumerate(((20.35, 57.35), (25.65, 57.35)))]
    for x, z in ((20.6, 40.0), (25.4, 40.0)): L.lathe((x, 0, z), [(.42, 0), (.48, .06), (.42, .5), (.5, .62), (.44, .62), (.4, .5)], 'concrete', seg=22, surf='concrete'); L.disc((x, .52, z), (0, 1, 0), .42, 'moss', 16); pr('pachira_aquatica_01', (x, .5, z), x, 1.05)
    import hub as HB; HB.bazaar(L, MKT); L.box((19.72, 3.95, 37.90), (26.28, 7.95, 38.10), 'woodslat', 'wood', bevel=.02); HB.board(L, 'wy_market', (23, 5.2, 37.86), (0, 0, -1), 4.6, 7, HB.CORAL, 1.5, 50, None, .76)
    V = Walls(L, ('oldstone', 'brick_dark'), 17)
    for c, w, y in (('ape', .8, 2.4), ('poster0', .62, 1.8), ('poster2', .62, 1.7), ('poster3', .62, 1.9), ('arrow', .5, 1.6), ('t_banana', 1.5, 2.6), ('ape', .6, 5.6)): V.decal(c, w, w if not c.startswith('t_') else w / 4, y, (MKT,))
    rg = np.random.default_rng(77)
    for _ in range(26): floor_decal(L, rg.uniform(9, 37), rg.uniform(39, 57), rg.uniform(.7, 1.5), str(rg.choice(['stain0', 'stain2', 'ring', 'puddle'])), 0, .002, rg.uniform(.15, .45))
