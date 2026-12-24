"""Everything that stands under the open sky: rolling ground with blended layers, bare trees to climb, rocks, hedges, lamps, fences, roofs and the moon."""
import math
import numpy as np
from levelkit import *
from dread import cable
MOONLIGHT = (.62, .74, 1.0); SODIUM = (1.0, .60, .24)
step = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(x, 'f8') - a) / (b - a), 0, 1))

def fbm(x, z, seed, scale, oct=3):
    """Smooth noise in -1..1 for any points."""
    r = np.random.default_rng(seed); out = 0; amp = 1; tot = 0
    for _ in range(oct): p = r.uniform(0, 6.283, (4, 3)); out = out + amp * sum(np.sin(x / scale * math.cos(a) * 6.283 + z / scale * math.sin(a) * 6.283 + b) for a, b, _ in p) / 2.4; tot += amp; amp *= .5; scale *= .47
    return out / tot

class Ground:
    """Heights on a one-metre grid, with painted weights for up to three layers over the grass."""
    LAYERS = ('gravel', 'mud', 'rock')
    def __init__(s, w, d): s.w, s.d = w, d; s.X, s.Z = np.meshgrid(np.arange(w + 1.), np.arange(d + 1.)); s.H = np.zeros_like(s.X); s.W = np.zeros((*s.X.shape, 3))
    def rect(s, x0, z0, x1, z1): return np.hypot(np.maximum(0, np.maximum(x0 - s.X, s.X - x1)), np.maximum(0, np.maximum(z0 - s.Z, s.Z - z1)))      # distance outside a rectangle
    def flat(s, x0, z0, x1, z1, y=0.0, soft=4.0): k = step(soft, .6, s.rect(x0, z0, x1, z1)); s.H = s.H * (1 - k) + y * k
    def line(s, pts):
        """Distance to a bent line, and how high the ground is along it."""
        best = np.full(s.X.shape, 1e9); at = np.zeros(s.X.shape); P = np.asarray(pts, 'f8')
        for a, b in zip(P, P[1:]): e = b - a; t = np.clip(((s.X - a[0]) * e[0] + (s.Z - a[1]) * e[1]) / max(e @ e, 1e-9), 0, 1); d = np.hypot(s.X - a[0] - e[0] * t, s.Z - a[1] - e[1] * t); k = d < best; best = np.where(k, d, best); at = np.where(k, s.y(a[0] + e[0] * t, a[1] + e[1] * t), at)
        return best, at
    def path(s, pts, w, layer=0, level=.75, wear=.55):
        P = smooth_line(pts); d, h = s.line(P); k = step(w * .5 + 2.2, w * .5, d); s.H = s.H * (1 - k * level) + h * k * level; e = fbm(s.X, s.Z, 5, 5.0) * wear; s.paint(layer, step(w * .5 + .45, w * .5 - .55, d + e)); return P
    def paint(s, layer, k): s.W *= (1 - k)[..., None]; s.W[..., layer] += k
    def y(s, x, z):
        x, z = np.clip(np.asarray(x, 'f8'), 0, s.w - 1e-6), np.clip(np.asarray(z, 'f8'), 0, s.d - 1e-6); i, j = np.floor(x).astype(int), np.floor(z).astype(int); u, v = x - i, z - j; H = s.H; a, b, c, d = H[j, i], H[j, i + 1], H[j + 1, i + 1], H[j + 1, i]      # the same two triangles as the mesh
        r = np.where(u >= v, a + (b - a) * u + (c - b) * v, a + (c - d) * u + (d - a) * v); return float(r) if r.ndim == 0 else r
    def mesh(s, L, inside, mat='ground', density=.62, skip=None):
        """One patch for each 8 m square, cut along the edges of whatever `inside(x, z)` says is ground."""
        gy, gx = np.gradient(s.H); N = np.stack([-gx, np.ones_like(gx), -gy], -1); N /= np.linalg.norm(N, axis=-1, keepdims=True); st = int(CHUNK)
        for z0 in range(0, s.d, st):
            for x0 in range(0, s.w, st):
                cells = [(i, j) for j in range(z0, z0 + st) for i in range(x0, x0 + st) if i < s.w and j < s.d and inside(i + .5, j + .5) and not (skip and skip(i + .5, j + .5))]
                for zone in sorted({inside(i + .5, j + .5) for i, j in cells}):
                    q = [(i, j) for i, j in cells if inside(i + .5, j + .5) == zone]; ids = {}; I = []
                    for i, j in q:
                        a, b, c, d = (ids.setdefault(k, len(ids)) for k in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))); I += [a, c, b, a, d, c]
                    K = np.array(list(ids)); i, j = K[:, 0], K[:, 1]; P = np.stack([i, s.H[j, i], j], 1).astype('f8'); m = L.uvscale[mat]; lo, hi = K.min(0), K.max(0); w = np.maximum(hi - lo, 1)
                    L.patches.append(Patch(mat, P, N[j, i], np.stack([i / m, -j / m], 1), (K - lo) / w, I, (w[0] * density, w[1] * density), zone, np.c_[s.W[j, i], np.zeros(len(K))])); lay = s.W[j, i].mean(0).max(); surf = np.array(I).reshape(-1, 3); wt = s.W[j, i][surf].mean(1); k = np.where(wt.max(1) > .5, wt.argmax(1) + 1, 0)
                    for v, name in enumerate(('foliage', 'concrete', 'wet', 'concrete')):
                        if (k == v).any(): L.collide(P, surf[k == v], name)
    def steep(s): gy, gx = np.gradient(s.H); return np.hypot(gx, gy)

def smooth_line(pts, n=7):
    """A soft curve through the points (Catmull-Rom)."""
    P = [np.asarray(p, 'f8') for p in pts]; P = [2 * P[0] - P[1]] + P + [2 * P[-1] - P[-2]]; out = []
    for a, b, c, d in zip(P, P[1:], P[2:], P[3:]):
        for k in range(n): t = k / n; out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out + [P[-2]])

def tree(L, G, x, z, h, rng, r=None, fork=.45, spread=.62, limbs=6, twigs=True, y=None, lean=.10, climb=True):
    """A dead tree. The trunk and the thick limbs can be climbed; the ends dissolve into fans of twigs."""
    y = G.y(x, z) if y is None else y; r = r or h * .034 + .05; a0 = rng.uniform(0, 6.283); n = 9; path, rad = [], []; dx = dz = 0
    for k in range(n): t = k / (n - 1); dx += rng.normal(0, .045) * h / n * 3 + math.cos(a0) * lean * h / n * t; dz += rng.normal(0, .045) * h / n * 3 + math.sin(a0) * lean * h / n * t; path.append(A(x + dx, y - .25 + t * h, z + dz)); rad.append(r * (1 + 1.3 * math.exp(-t * h / .34)) * (1 - .80 * t ** 1.15))
    L.tube(path, r, 'bark', 'climb' if climb else 'wood', seg=11 if r > .2 else 8, radii=rad, cseg=7 if r > .2 else 5, density=.45)
    for k in range(5 if r > .16 else 0): q = a0 + k * 6.283 / 5 + rng.normal(0, .25); l = r * rng.uniform(2.6, 4.2); L.tube([(x + math.cos(q) * r * .6, y + .34 + r * .5, z + math.sin(q) * r * .6), (x + math.cos(q) * l * .55, y + .10, z + math.sin(q) * l * .55), (x + math.cos(q) * l, y - .14, z + math.sin(q) * l)], r * .5, 'bark', None, seg=6, radii=[r * .55, r * .34, r * .10], density=.4)
    ends = []
    def limb(p, d, l, r0, dep):
        n = max(3, int(l / .55)); pts, rd = [p], [r0]; q = p.copy(); d = norm(d)
        for k in range(n): d = norm(d + A(*rng.normal(0, .13, 3)) + A(0, .055, 0)); q = q + d * l / n; pts.append(q); rd.append(r0 * (1 - .78 * (k + 1) / n))
        L.tube(pts, r0, 'bark', 'climb' if climb and r0 > .045 else None, seg=7 if r0 > .07 else 5, radii=rd, cseg=5, density=.35)
        if dep > 0:
            for k in range(2 if dep > 1 else 1 + int(rng.random() < .6)): i = int(rng.integers(max(1, n // 3), n)); e = norm(pts[min(i + 1, n)] - pts[i]); s = norm(np.cross(e, rng.normal(0, 1, 3))); limb(pts[i], e * .62 + s * .8, l * rng.uniform(.42, .62), rd[i] * .62, dep - 1)
        ends.append((pts[-1], d, l)); ends.append((pts[-2], norm(d + A(*rng.normal(0, .5, 3))), l)) if dep > 0 else None
    for k in range(limbs):
        t = fork + (1 - fork) * (k + .4) / limbs * .94; i = min(int(t * (n - 1)), n - 2); f = t * (n - 1) - i; p = path[i] * (1 - f) + path[i + 1] * f; q = a0 + k * 2.4 + rng.normal(0, .3); limb(p, A(math.cos(q), rng.uniform(.25, .75), math.sin(q)), h * spread * (1 - .55 * (t - fork) / (1 - fork)) * rng.uniform(.62, .95), (rad[i] * (1 - f) + rad[i + 1] * f) * .55, 2 if h > 6.5 and k < 4 else 1 if h > 4 else 0)
    ends.append((path[-1], A(0, 1, 0), h * .3))
    if twigs:
        for p, d, l in ends: up = norm(d + A(0, .25, 0)); a = norm(np.cross(up, A(math.cos(a0), .2, math.sin(a0)))); R = np.stack([a, up, np.cross(a, up)], 1); L.prop('twig_fan', p - up * .06, 0, float(np.clip(l * .52, .8, 1.75)), R=R @ roty(rng.uniform(0, 6))); L.props[-1]['fixed'] = True
    return path, ends

def scatter(L, G, names, n, where, rng, scale=(.8, 1.3), sink=.03, gap=0.0, tilt=0.0, busy=()):
    """Drop props wherever `where(x, z)` allows it, standing on the ground."""
    got = list(busy); tries = 0; put = 0
    while put < n and tries < n * 60:
        tries += 1; x, z = rng.uniform(2, G.w - 2), rng.uniform(2, G.d - 2)
        if not where(x, z) or gap and any((x - a) ** 2 + (z - b) ** 2 < gap * gap for a, b in got): continue
        s = rng.uniform(*scale); L.prop(names[int(rng.integers(len(names)))], (x, G.y(x, z) - sink * s, z), 0, s, R=roty(rng.uniform(0, 6.283)) @ rotx(rng.normal(0, tilt)) if tilt else roty(rng.uniform(0, 6.283))); L.props[-1]['fixed'] = True; got.append((x, z)); put += 1
    return got

def hedge(L, G, x0, z0, x1, z1, h=2.3, w=.8, rng=None, zone=None, shoots=.75):
    """A thick, overgrown hedge from one point to another along x or z."""
    along = abs(x1 - x0) > abs(z1 - z0); a, b = (min(x0, x1), max(x0, x1)) if along else (min(z0, z1), max(z0, z1)); c = z0 if along else x0; y = min(G.y(x0, z0), G.y(x1, z1)) - .2
    lo, hi = (A(a - w / 2, y, c - w / 2), A(b + w / 2, y + h + .2, c + w / 2)) if along else (A(c - w / 2, y, a - w / 2), A(c + w / 2, y + h + .2, b + w / 2)); L.box(lo, hi, 'hedge', 'foliage', skip='y-', bevel=.16, zone=zone, density=.7)
    if rng is not None:
        for t in np.arange(a, b, .95 / max(shoots, .1)): u = t + rng.uniform(0, .5); p = (u, y + h + .20, c + rng.uniform(-.2, .2)) if along else (c + rng.uniform(-.2, .2), y + h + .20, u); L.prop('hedge_shoots', p, rng.uniform(-.2, .2) + (0 if along else math.pi / 2), rng.uniform(.7, 1.15)); L.props[-1]['fixed'] = True

def lamp(L, G, x, z, yaw, zone, power=120, on=True, col=SODIUM, y=None, flick=False):
    """An old street lamp. Its light falls in a pool on the ground."""
    y = G.y(x, z) if y is None else y; L.prop('street_lamp_01', (x, y, z), yaw); L.props[-1]['fixed'] = True; L.tube([(x, y, z), (x, y + 3.2, z)], .06, 'steel_dark', None, seg=5, density=.05) if False else None
    P = [[x + dx, yy, z + dz] for yy in (y, y + 3.1) for dx, dz in ((-.09, -.09), (.09, -.09), (.09, .09), (-.09, .09))]; L.collide(P, [0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7, 4, 5, 6, 4, 6, 7], 'climb', opaque=False)
    c = A(x, y + 3.27, z); s = .055
    for a in range(4): q = a * math.pi / 2; u = A(math.cos(q), 0, math.sin(q)); v = A(-u[2], 0, u[0]); L.emit(c + u * s + v * s - A(0, .08, 0), -v * 2 * s, A(0, .17, 0), 'plain', zone, 6 if on else .03, col)
    if on: L.light((x, y + 3.05, z), (.12,), power * 2.4, col, zone, 'spot', angle=2.5); L.light((x, y + 3.3, z), (.12,), power * .30, col, zone, 'point'); L.lights[-2].update(flick=1) if flick else None

def roof(L, plan, zones, ids, y, out, mat='asphalt', parapet=.32, cap='concrete', t=.3, surf='concrete'):
    """A flat roof over every cell of the rooms in `ids`, with a parapet that hides the tops of the walls."""
    c = plan.c; own = np.isin(plan.z, ids)
    for zid in ids:
        for i, j, i1, j1 in plan.rects(zid): L.quad(A(i * c, y, j1 * c), A((i1 - i) * c, 0, 0), A(0, 0, (j - j1) * c), mat, surf, out, density=.55)
    for ax in (0, 1):
        runs = {}
        for j in range(plan.nz + 1):
            for i in range(plan.nx + 1):
                a = own[j, i - 1] if ax == 0 and i > 0 and j < plan.nz else own[j - 1, i] if ax == 1 and j > 0 and i < plan.nx else False; b = own[j, i] if i < plan.nx and j < plan.nz else False
                if (ax == 0 and j < plan.nz or ax == 1 and i < plan.nx) and a != b: runs.setdefault((i if ax == 0 else j), []).append(j if ax == 0 else i)
        for k, l in runs.items():
            l = sorted(l); s = l[0]
            for p, q in zip(l, l[1:] + [None]):
                if q != p + 1:
                    e = p + 1; w = t / 2 + .06; lo, hi = (A(k * c - w, y - .12, s * c - w), A(k * c + w, y + parapet, e * c + w)) if ax == 0 else (A(s * c - w, y - .12, k * c - w), A(e * c + w, y + parapet, k * c + w)); L.box(lo, hi, cap, 'concrete', bevel=.03, zone=out, density=.6); s = q

def gable(L, x0, z0, x1, z1, y, rise, zone, over=.6, mat='rooftile', wall='plaster_worn', along='x', surf='concrete'):
    """A pitched roof: two slopes, boarded ends, a ridge."""
    if along == 'x': m = (z0 + z1) / 2; E = [((x0 - over, y - over * rise / (m - z0), z0 - over), (x1 + over, y - over * rise / (m - z0), z0 - over), (x1 + over, y + rise, m), (x0 - over, y + rise, m)), ((x1 + over, y - over * rise / (m - z0), z1 + over), (x0 - over, y - over * rise / (m - z0), z1 + over), (x0 - over, y + rise, m), (x1 + over, y + rise, m))]; ends = [((x0, y, z0), (x0, y, z1), (x0, y + rise, m)), ((x1, y, z1), (x1, y, z0), (x1, y + rise, m))]; ridge = ((x0 - over, y + rise + .02, m), (x1 + over, y + rise + .02, m))
    else: m = (x0 + x1) / 2; E = [((x0 - over, y - over * rise / (m - x0), z1 + over), (x0 - over, y - over * rise / (m - x0), z0 - over), (m, y + rise, z0 - over), (m, y + rise, z1 + over)), ((x1 + over, y - over * rise / (m - x0), z0 - over), (x1 + over, y - over * rise / (m - x0), z1 + over), (m, y + rise, z1 + over), (m, y + rise, z0 - over))]; ends = [((x1, y, z0), (x0, y, z0), (m, y + rise, z0)), ((x0, y, z1), (x1, y, z1), (m, y + rise, z1))]; ridge = ((m, y + rise + .02, z0 - over), (m, y + rise + .02, z1 + over))
    for P in E:
        P = [np.asarray(p, 'f8') for p in P]; n = norm(np.cross(P[1] - P[0], P[3] - P[0])); sg = 1 if n[1] > 0 else -1; o, u, v = (P[0], P[1] - P[0], P[3] - P[0]) if sg > 0 else (P[1], P[0] - P[1], P[2] - P[1]); L.quad(o, u, v, mat, surf, zone, density=.6, split=False, uv0=(0, 0)); n = norm(np.cross(u, v)); L.quad(o + u - n * .12, -u, v, 'woodslat', None, zone, density=.3, split=False)
        for a, b in ((o, o + u), (o, o + v), (o + u, o + u + v)): L.tube([a - n * .06, b - n * .06], .075, 'plank', None, seg=6, density=.4, zone=zone)
    for a, b, c in ends: P = [np.asarray(p, 'f8') for p in (a, b, c)]; n = norm(np.cross(P[1] - P[0], P[2] - P[0])); w = np.linalg.norm(P[1] - P[0]); k = L.uvscale[wall]; L.patches.append(Patch(wall, P, [n] * 3, [(0, 0), (w / k, 0), (w / 2 / k, rise / k)], [(0, 0), (1, 0), (.5, 1)], [0, 1, 2], (w * .7, rise * .7), zone)); L.collide(P, [0, 1, 2], 'concrete')
    L.tube(ridge, .13, mat, None, seg=8, density=.5, zone=zone)

def big_door(L, axis, at, lo, hi, top, h, wall, zin, zout, t=.3, frame='metal_grey', fac=None, fh=None):
    """The wall over a wide opening, and a frame round it. axis 'x': the wall stands at x = at and runs along z."""
    B = lambda a0, a1, y0, y1, d0, d1: (A(at + d0, y0, a0), A(at + d1, y1, a1)) if axis == 'x' else (A(a0, y0, at + d0), A(a1, y1, at + d1)); sg = 1 if zout[1] > 0 else -1
    a = B(lo, hi, top, h, -t / 2 if sg > 0 else 0, 0 if sg > 0 else t / 2); b = B(lo, hi, top, fh or h, 0 if sg > 0 else -t / 2, t / 2 if sg > 0 else 0); L.box(*a, wall, 'concrete', zone=zin); L.box(*b, fac or wall, 'concrete', zone=zout[0])
    for p in (lo, hi): L.box(*B(p - .11, p + .11, 0, top + .11, -t / 2 - .05, t / 2 + .05), frame, 'metal', bevel=.02, zone=zout[0], density=.7)
    L.box(*B(lo - .11, hi + .11, top - .11, top + .11, -t / 2 - .05, t / 2 + .05), frame, 'metal', bevel=.02, zone=zout[0], density=.7)

def bars(L, a, b, h, zone=None, gap=.16, r=.018, y=0.0, mat='metal_grey', rails=(.12, 1.25), every=1):
    """A wall of iron bars. Apes can climb it, and see through it."""
    a, b = A(a[0], y, a[1]), A(b[0], y, b[1]); l = np.linalg.norm(b - a); n = max(2, int(l / gap)); u = (b - a) / l
    for k in range(0, n + 1, every): p = a + u * l * k / n; L.tube([p, p + A(0, h, 0)], r, mat, None, seg=5, density=.35, zone=zone)
    for q in (*rails, h - .06): L.tube([a + A(0, q, 0), b + A(0, q, 0)], r * 1.7, mat, None, seg=6, density=.4, zone=zone)
    n0 = np.cross(u, A(0, 1, 0)) * .03; P = [a - n0, b - n0, b - n0 + A(0, h, 0), a - n0 + A(0, h, 0), a + n0, b + n0, b + n0 + A(0, h, 0), a + n0 + A(0, h, 0)]; L.collide(P, [0, 1, 2, 0, 2, 3, 5, 4, 7, 5, 7, 6, 4, 0, 3, 4, 3, 7, 1, 5, 6, 1, 6, 2, 3, 2, 6, 3, 6, 7, 0, 4, 5, 0, 5, 1], 'climb', opaque=False)

def fence(L, G, pts, h=1.1, zone=None, mat='plank', rng=None, missing=.08):
    """Posts and two rails that follow the ground."""
    P = [A(p[0], 0, p[1]) for p in pts]
    for a, b in zip(P, P[1:]):
        l = np.linalg.norm(b - a); n = max(1, round(l / 1.9)); q = [a + (b - a) * k / n for k in range(n + 1)]; q = [p + A(0, G.y(p[0], p[2]), 0) for p in q]
        for p in q: L.box(p - A(.055, .3, .055), p + A(.055, h + .06, .055), mat, 'wood', bevel=.012, zone=zone, density=.5)
        for p, r in zip(q, q[1:]):
            for y in (h * .48, h * .92):
                if rng is None or rng.random() > missing: L.tube([p + A(0, y, 0), r + A(0, y, 0)], .038, mat, 'wood', seg=5, density=.4, cseg=4, zone=zone)

def planks(L, a, b, w, y, zone=None, mat='plank', rng=None, posts=None, G=None, rail=False):
    """A plank walkway from one point to another, on posts that reach the ground."""
    a, b = A(a[0], y, a[1]), A(b[0], y, b[1]); l = np.linalg.norm(b - a); u = (b - a) / l; s = np.cross(A(0, 1, 0), u); n = max(1, int(l / .24)); R = np.stack([u, A(0, 1, 0), s], 1)
    for k in range(n):
        if rng is not None and rng.random() < .05: continue
        c = a + u * l * (k + .5) / n + A(0, (rng.normal(0, .006) if rng is not None else 0), 0); d = A(l / n / 2 - .008, .024, w / 2 + (rng.uniform(-.04, .04) if rng is not None else 0)); L.box(c - d, c + d, mat, None, R=R @ roty(rng.normal(0, .012) if rng is not None else 0), at=c, density=.6, zone=zone, bevel=.004)
    c = (a + b) / 2; d = A(l / 2, .03, w / 2); X = [c + R @ (d * A(i, j, k)) for k in (-1, 1) for j in (-1, 1) for i in (-1, 1)]; L.collide(X, [0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5], 'wood')
    for sd in (-1, 1): L.tube([a + s * sd * (w / 2 - .1) - A(0, .09, 0), b + s * sd * (w / 2 - .1) - A(0, .09, 0)], .055, mat, None, seg=6, density=.4, zone=zone)
    if G:
        for k in range(int(l / 2.2) + 1):
            for sd in (-1, 1): p = a + u * min(l, k * 2.2 + .15) + s * sd * (w / 2 - .06); L.tube([(p[0], G.y(p[0], p[2]) - .3, p[2]), (p[0], y + (.95 if rail else .10), p[2])], .07, mat, 'climb', seg=8, cseg=5, density=.4, zone=zone)
        if rail:
            for sd in (-1, 1): e = s * sd * (w / 2 - .06) + A(0, .88, 0); cable(L, a + e, b + e, .10, .022, 'bark')

def moon(L, d=(-.42, -.62, .66), power=.42, size=.02, color=MOONLIGHT): L.light((0, 40, 0), (size,), power, color, 0, 'sun', dir=d)
