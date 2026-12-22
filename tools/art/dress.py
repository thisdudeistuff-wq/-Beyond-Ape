"""Reusable set dressing: light fittings, vents, sockets, signage, scatter helpers and shared material tables."""
import math
import numpy as np
from levelkit import *

UVS = dict(wallpaper=1.6, wallpaper_b=1.6, red_paper=1.6, carpet=2.1, ceiltile=1.0, ceiltile_d=1.0, paint_white=1.2, paint_brown=1.2, paint_yellow=1.2, plaster=2.5, plaster_warm=2.5, plaster_worn=2.4, linoleum=1.2, steel=1.0, steel_dark=1.0, metal_grey=1.6, metal_cream=1.6, metal_green=1.6, metal_red=1.6, metal_blue=1.6,
           rust=1.8, rust_paint=1.8, grate=1.2, concrete=3.0, concrete_dark=3.0, concrete_rough=2.6, concrete_floor=3.2, brick=2.0, brick_cream=2.0, pooltile=.8, pooltile_aqua=.8, poolfloor=1.2, terrazzo=2.0, parquet=1.8, woodslat=1.4, velour=1.0, bark=1.6, moss=2.0, rubber=1.6, brass=1.0)
MATS = dict(
    wallpaper=dict(tex='wallpaper'), wallpaper_b=dict(tex='wallpaper', tint=(.90, .93, .82)), red_paper=dict(tex='acoustic_red'), carpet=dict(tex='carpet'), ceiltile=dict(tex='ceiltile'), ceiltile_d=dict(tex='ceiltile', tint=(.82, .80, .72)),
    paint_white=dict(tex='plaster', tint=(.98, .97, .94), rough=-.25), paint_brown=dict(tex='plaster', tint=(.42, .30, .20), rough=-.3), paint_yellow=dict(tex='plaster', tint=(.95, .72, .22), rough=-.3), plaster=dict(tex='plaster'), plaster_warm=dict(tex='plaster', tint=(1.0, .90, .76)), plaster_worn=dict(tex='plaster_worn'),
    linoleum=dict(tex='linoleum'), steel=dict(tex='steel'), steel_dark=dict(tex='paint_metal', tint=(.50, .51, .53), rough=-.2, metal=.7), metal_grey=dict(tex='paint_metal'), metal_cream=dict(tex='paint_metal', tint=(1.25, 1.18, 1.0)), metal_green=dict(tex='paint_metal', tint=(.55, .82, .60)), metal_red=dict(tex='paint_metal', tint=(1.15, .30, .22)), metal_blue=dict(tex='paint_metal', tint=(.36, .62, .85)),
    rust=dict(tex='rust', metal=-.2), rust_paint=dict(tex='rust_paint'), grate=dict(tex='grate'), concrete=dict(tex='concrete'), concrete_dark=dict(tex='concrete', tint=(.70, .69, .66)), concrete_rough=dict(tex='concrete_rough'), concrete_floor=dict(tex='concrete_floor'), brick=dict(tex='brick'), brick_cream=dict(tex='brick', tint=(1.12, 1.05, .92)),
    pooltile=dict(tex='pooltile'), pooltile_aqua=dict(tex='pooltile_aqua'), poolfloor=dict(tex='poolfloor'), terrazzo=dict(tex='terrazzo'), parquet=dict(tex='parquet'), woodslat=dict(tex='woodslat'), velour=dict(tex='velour'), bark=dict(tex='bark'), moss=dict(tex='moss'), rubber=dict(tex='paint_metal', tint=(.16, .16, .17), rough=.25), brass=dict(tex='paint_metal', tint=(1.05, .78, .36), rough=-.35, metal=.85))
def mats_for(L): used = {p.mat for p in L.patches}; return {k: dict(MATS[k], uv=UVS[k]) for k in sorted(used)}

def troffer(L, x, z, h, rot=False, power=36, color=(1.0, .93, .74), on=True, zone=None, size=(1.2, .58)):
    """Recessed fluorescent fitting: pressed frame, prismatic lens, optional lamp."""
    w, d = size if not rot else size[::-1]; f = .035; y = h - .022
    for a, b in (((x - w / 2 - f, z - d / 2 - f), (x + w / 2 + f, z - d / 2)), ((x - w / 2 - f, z + d / 2), (x + w / 2 + f, z + d / 2 + f)), ((x - w / 2 - f, z - d / 2), (x - w / 2, z + d / 2)), ((x + w / 2, z - d / 2), (x + w / 2 + f, z + d / 2))): L.box((a[0], y, a[1]), (b[0], h + .01, b[1]), 'paint_white', skip='y+', bevel=.006, density=.6)
    L.emit((x - w / 2, h - .008, z - d / 2), (w, 0, 0), (0, 0, d), 'fluoro' if on else 'fluoro_off', zone, 1.0 if on else .05, color)
    if on:
        L.light((x, h - .03, z), (w * .95, d * .95), power, color, zone); L.light((x, h - .34, z), (w * 1.6, d * 1.6), power * .20, color, zone, dir=(0, 1, 0))   # lens spill onto the ceiling

def on_wall(L, p, n): n = norm(n); u = np.cross(A(0, 1, 0), n); return np.asarray(p, 'f8'), u, n
def plate(L, p, n, w, h, mat='paint_white', d=.012):
    p, u, n = on_wall(L, p, n); a = p - u * w / 2 - A(0, h / 2, 0); b = p + u * w / 2 + A(0, h / 2, 0) + n * d; L.box(np.minimum(a, b), np.maximum(a, b), mat, bevel=.004, density=.8)
def outlet(L, p, n):
    plate(L, p, n, .078, .12); p, u, n = on_wall(L, p, n)
    for dy in (.027, -.027): c = p + n * .0125 + A(0, dy, 0); L.box(np.minimum(c - u * .015 - A(0, .012, 0), c + u * .015 + A(0, .012, 0)), np.maximum(c - u * .015 - A(0, .012, 0), c + u * .015 + A(0, .012, 0)) + np.abs(n) * .002, 'rubber', density=.5)
def grille(L, p, n, w=.6, h=.35, mat='paint_white', dark='rubber', slats=9):
    p, u, n = on_wall(L, p, n); f = .035
    for a, b in (((-w / 2, -h / 2), (w / 2, -h / 2 + f)), ((-w / 2, h / 2 - f), (w / 2, h / 2)), ((-w / 2, -h / 2 + f), (-w / 2 + f, h / 2 - f)), ((w / 2 - f, -h / 2 + f), (w / 2, h / 2 - f))): q0 = p + u * a[0] + A(0, a[1], 0); q1 = p + u * b[0] + A(0, b[1], 0) + n * .02; L.box(np.minimum(q0, q1), np.maximum(q0, q1), mat, bevel=.004, density=.6)
    L.quad(p - u * (w / 2 - f) - A(0, h / 2 - f, 0) + n * .002, u * (w - 2 * f), A(0, h - 2 * f, 0), dark, density=.5)
    for i in range(slats): y = -h / 2 + f + (h - 2 * f) * (i + .5) / slats; q = p + A(0, y, 0); L.quad(q - u * (w / 2 - f) + n * .004 + A(0, .008, 0), u * (w - 2 * f), n * .013 - A(0, .014, 0) if False else A(0, .012, 0) + n * -.0 + n * .0001, mat, density=.4) if False else L.box(np.minimum(q - u * (w / 2 - f) - A(0, .004, 0), q + u * (w / 2 - f) + A(0, .004, 0) + n * .014), np.maximum(q - u * (w / 2 - f) - A(0, .004, 0), q + u * (w / 2 - f) + A(0, .004, 0) + n * .014), mat, skip='', density=.4)
def pipe_run(L, path, r, mat, surf='metal', bend=None, flange=2.6, clamp=None, seg=10, climb=False):
    L.tube(path, r, mat, 'climb' if climb else surf, seg=seg, bend=r * 2.6 if bend is None else bend)
    for a, b in zip(path, path[1:]):
        a, b = A(*a), A(*b); l = np.linalg.norm(b - a); d = (b - a) / max(l, 1e-6); n = int(l // flange)
        for i in range(n): c = a + d * (l * (i + .5) / n); L.tube([c - d * .025, c + d * .025], r * 1.28, mat, None, seg=seg, caps=True, density=.8)
def shaft_ladder(L, base, top, n, w=.42, mat='metal_grey'):
    """Climbable wall ladder. base/top on the wall, n points into the room."""
    p, u, n = on_wall(L, base, n); h = top - p[1]; o = n * .14
    for s in (-1, 1):
        L.tube([p + u * s * w / 2 + o, p + u * s * w / 2 + o + A(0, h, 0)], .024, mat, 'climb', seg=8, cseg=5)
        for y in np.arange(.4, h, 1.4): L.tube([p + u * s * w / 2 + A(0, y, 0), p + u * s * w / 2 + o + A(0, y, 0)], .014, mat, None, seg=6)
    for y in np.arange(.28, h, .30): L.tube([p - u * w / 2 + o + A(0, y, 0), p + u * w / 2 + o + A(0, y, 0)], .016, mat, 'climb', seg=8, cseg=5)
def bolt_row(L, a, b, n, k, r=.012, mat='steel_dark'):
    for t in np.linspace(0, 1, k): c = A(*a) * (1 - t) + A(*b) * t; L.lathe(c, [(r, 0), (r, r * .7), (r * .55, r * 1.1), (0, r * 1.15)], mat, seg=6, density=.4) if abs(n[1]) > .5 else L.disc(c + A(*n) * r, n, r, mat, 6, density=.4)

class Walls:
    """Random free positions on wall faces, for decals and small fixtures."""
    def __init__(s, L, mats, seed, minw=.8):
        s.rng = np.random.default_rng(seed); s.L = L; s.f = []; s.used = []
        for p in L.patches:
            if p.mat in mats and len(p.P) == 4 and abs(p.N[0][1]) < .1 and p.size[0] >= minw and p.size[1] > 1.2: s.f.append((p.P[0], p.P[1] - p.P[0], p.P[3] - p.P[0], p.N[0], p.zone))
        s.w = np.array([np.linalg.norm(f[1]) for f in s.f]); s.w = s.w / s.w.sum()
    def pick(s, w, h, y=None, zones=None, clear=.5, tries=60):
        for _ in range(tries):
            o, u, v, n, z = s.f[s.rng.choice(len(s.f), p=s.w)]; lu, lv = np.linalg.norm(u), np.linalg.norm(v)
            if zones and z not in zones or lu < w + .12: continue
            a = s.rng.uniform(w / 2 + .05, lu - w / 2 - .05); yy = s.rng.uniform(h / 2, lv - h / 2) if y is None else y - o[1]
            if yy - h / 2 < -.001 or yy + h / 2 > lv + .001: continue
            c = o + u / lu * a + A(0, yy, 0)
            if any(np.linalg.norm(c - q) < clear + r for q, r in s.used): continue
            s.used.append((c, w / 2)); return c, u / lu, n, z
        return None
    def decal(s, cell, w, h, y=None, zones=None, alpha=1.0, clear=.3, tint=(1, 1, 1)):
        r = s.pick(w, h, y, zones, clear)
        if r: c, u, n, z = r; s.L.decal(c - u * w / 2 - A(0, h / 2, 0), u * w, A(0, h, 0), cell, zone=z, alpha=alpha, tint=tint)
        return r
def floor_decal(L, x, z, w, cell, yaw=0, y=0.0, alpha=1.0, h=None):
    R = roty(yaw); u = R @ A(w, 0, 0); v = R @ A(0, 0, -(h or w)); L.decal(A(x, y, z) - u / 2 - v / 2, u, v, cell, alpha=alpha)
def ceil_decal(L, x, z, w, cell, y, alpha=1.0): L.decal(A(x - w / 2, y, z - w / 2), A(w, 0, 0), A(0, 0, w), cell, alpha=alpha)
def connected(plan, start, passable=('door', 'wide', 'arch', 'half_', None)):
    seen = {start}; q = [start]
    while q:
        i, j = q.pop()
        for di, dj, e in ((1, 0, plan.V.get((i + 1, j))), (-1, 0, plan.V.get((i, j))), (0, 1, plan.H.get((i, j + 1))), (0, -1, plan.H.get((i, j)))):
            n = (i + di, j + dj)
            if n in seen or e not in passable or not (0 <= n[0] < plan.nx and 0 <= n[1] < plan.nz) or not plan.z[n[1], n[0]]: continue
            seen.add(n); q.append(n)
    return seen

def arch_panel(L, o, u, h, r, spring, thick, mat, surf='tile', zone=None, trim=None, seg=12):
    """Wall bay with a round-headed opening. o = bottom-left of the front face, u = bay vector; faces both ways."""
    o, u = A(*o), A(*u); w = np.linalg.norm(u); d = u / w; n = np.cross(d, A(0, 1, 0)); c = w / 2; m = L.uvscale[mat]; ang = np.linspace(math.pi, 0, seg + 1); arc = [(c + math.cos(a) * r, spring + math.sin(a) * r) for a in ang]
    base = float(o @ d)
    for sg, off in ((1, 0.0), (-1, -thick)):
        P = lambda x, y: o + d * x + A(0, y, 0) + n * off; N = n * sg
        def poly(pts, tris): I = tris if sg > 0 else [t[::-1] for t in tris]; L.patch(mat, [P(*q) for q in pts], [N] * len(pts), [((base + q[0]) / m * sg, q[1] / m) for q in pts], [(q[0] / w, q[1] / h) for q in pts], [i for t in I for i in t], (w, h), zone, surf)
        pts = [(0, 0), (c - r, 0)] + arc + [(c + r, 0), (w, 0), (w, h), (0, h)]; k = len(arc); T = [(0, 1, 2), (0, 2, k + 5)]; mid = 2 + k // 2; T += [(k + 5, i, i + 1) for i in range(2, mid)] + [(k + 5, mid, k + 4)] + [(k + 4, i, i + 1) for i in range(mid, k + 1)] + [(k + 1, k + 2, k + 3), (k + 1, k + 3, k + 4)]; poly(pts, T)
    ring = [(c - r, 0)] + arc + [(c + r, 0)]; s = 0; P, NN, UV, LL, I = [], [], [], [], []; tot = 2 * spring + math.pi * r
    for i, (x, y) in enumerate(ring):
        if i: s += math.dist(ring[i], ring[i - 1])
        nr = A(0, 0, 0) + (d * (1 if i <= 1 else -1 if i >= len(ring) - 2 else 0) if (i <= 1 or i >= len(ring) - 2) else norm(d * (c - x) + A(0, spring - y, 0)))
        for e in (0, 1): P.append(o + d * x + A(0, y, 0) - n * thick * e); NN.append(nr); UV.append((e * thick / m, s / m)); LL.append((e, s / tot))
    for i in range(len(ring) - 1): a = i * 2; I += [a, a + 1, a + 2, a + 1, a + 3, a + 2]
    f = np.cross(P[1] - P[0], P[2] - P[0]); I = I if f @ NN[0] > 0 else [x for t in np.array(I).reshape(-1, 3) for x in t[::-1]]
    L.patch(trim or mat, P, NN, UV, LL, I, (thick, tot), zone, surf)
def channel(L, path, r, mat, surf, arc=(-.15, math.pi + .15), seg=12, wall=.05, zone=None):
    """Open half-pipe swept along a path (water slides, gutters); inside and outside skins."""
    path = [A(*p) for p in path]; n = len(path); m = L.uvscale[mat]; dist = 0; rows = []
    for i in range(n):
        t = norm(path[min(i + 1, n - 1)] - path[max(i - 1, 0)]); side = norm(np.cross(t, A(0, 1, 0))); up = np.cross(side, t); dist += np.linalg.norm(path[i] - path[i - 1]) if i else 0; rows.append((path[i], side, up, dist))
    for start in range(0, n - 1, 6):
        end = min(start + 6, n - 1)
        for rr, sg in ((r, -1), (r + wall, 1)):
            P, N, UV, LL, I = [], [], [], [], []
            for i in range(start, end + 1):
                p, s, u, D = rows[i]
                for j in range(seg + 1): a = math.pi + arc[0] + (arc[1] - arc[0]) * j / seg; q = s * math.cos(a) + u * math.sin(a); P.append(p + q * rr); N.append(q * sg); UV.append((a * rr / m, D / m)); LL.append((j / seg, (D - rows[start][3]) / max(rows[end][3] - rows[start][3], 1e-6)))
            for i in range(end - start):
                for j in range(seg): a = i * (seg + 1) + j; b = a + seg + 1; I += [a, a + 1, b, a + 1, b + 1, b]
            f = np.cross(P[I[1]] - P[I[0]], P[I[2]] - P[I[0]]); I = I if f @ N[0] > 0 else [x for t in np.array(I).reshape(-1, 3) for x in t[::-1]]
            L.patch(mat, P, N, UV, LL, I, (math.pi * rr, rows[end][3] - rows[start][3]), zone, surf)
    for e in (0, seg):
        a = math.pi + arc[0] + (arc[1] - arc[0]) * e / seg; L.tube([p + (s * math.cos(a) + u * math.sin(a)) * (r + wall / 2) for p, s, u, _ in rows], wall * .75, mat, surf, seg=6, cseg=4, zone=zone)
def column(L, x, z, y0, y1, r, mat, cap='pooltile', surf='tile', seg=20):
    L.lathe((x, y0, z), [(r * 1.35, 0), (r * 1.35, .14), (r * 1.12, .20), (r, .30), (r, y1 - y0 - .34), (r * 1.14, y1 - y0 - .22), (r * 1.4, y1 - y0 - .14), (r * 1.4, y1 - y0)], mat, seg=seg, surf=surf)
