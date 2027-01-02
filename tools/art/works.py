"""What the Pipeworks and the floors under it are made of: walls that are nothing but pipes, pipes big enough to walk through, and something alive that has grown over both."""
from levelkit import *
from dress import *
from dread import *

MATS.update(gut=dict(tex='bark', tint=(1.15, .155, .115), rough=-.42), sinew=dict(tex='bark', tint=(1.75, .74, .52), rough=-.34), bone=dict(tex='bark', tint=(2.05, 1.66, 1.12), rough=-.12), char=dict(tex='bark', tint=(.26, .22, .20), rough=-.1))
UVS.update(gut=.8, sinew=.6, bone=1.1, char=.9)
FRESH = (.66, .030, .020)        # blood that has not had time to dry
WET = (1, 1, 1)                  # the same, for the pictures of blood, which have their own colour
HOT = (1.0, .30, .07)
CY, CR = 1.25, 1.79; CUT = math.asin(CY / CR)     # a pipe to walk through: how high its middle is, its radius, and where the floor cuts it

def split(a, b, step=4.0):
    a, b = A(*a), A(*b); n = max(1, round(np.linalg.norm(b - a) / step)); return [a + (b - a) * i / n for i in range(n + 1)]
def rim(c, s, r, n=20, cut=CUT + .04): return [A(*c) + (s * math.cos(a) + UP * math.sin(a)) * r for a in np.linspace(-cut, math.pi + cut, n + 1)]
def blob(L, c, n, r, mat, seg=8, rows=5, flat=1.0, density=.5):
    c, n = A(*c), norm(n); ph = np.linspace(-math.pi / 2, math.pi / 2, rows + 1); L.tube([c + n * math.sin(a) * r * flat for a in ph], r, mat, None, seg=seg, radii=[max(.004, math.cos(a) * r) for a in ph], density=density)

def tunnel_pipe(L, a, b, mat='rust', sect=2.0, zone=None):
    """A pipe to walk through, in welded lengths, seen from inside. a, b: the middle of its floor at both ends."""
    a, b = A(*a), A(*b); d = norm(b - a); l = np.linalg.norm(b - a); s = np.cross(UP, d); k = max(1, round(l / sect)); C = UP * CY; m = L.uvscale[mat]; N = 20; arc = (math.pi + 2 * CUT) * CR; rep = round(arc / m * 2) / 2
    for i in range(k):
        r = CR - (.03 if i % 2 else 0); ends = [a + d * l * (i + e) / k + C for e in (0, 1)]; P = [q for e in ends for q in rim(e, s, r, N)]; NN = [norm(e - q) for e in ends for q in rim(e, s, r, N)]; UV = [(j / N * rep, l * (i + e) / k / m) for e in (0, 1) for j in range(N + 1)]; I = []
        for j in range(N): q = j + N + 1; I += [j, j + 1, q, j + 1, q + 1, q]
        f = np.cross(P[I[1]] - P[I[0]], P[I[2]] - P[I[0]]); I = I if f @ NN[0] > 0 else [x for t in np.array(I).reshape(-1, 3) for x in t[::-1]]; L.patch(mat, P, NN, UV, [(j / N, e) for e in (0, 1) for j in range(N + 1)], I, (arc, l / k), zone, 'metal')
        big = i % 2 == 0; L.tube(rim(ends[0], s, CR - .025, N), .060 if big else .026, 'steel_dark', None, seg=6, density=.5)
        if big:
            for q in np.linspace(-CUT + .15, math.pi + CUT - .15, 15): n = s * math.cos(q) + UP * math.sin(q); p = ends[0] + n * (CR - .03) + d * .115; L.tube([p, p - n * .035], .020, 'steel_dark', None, seg=5, caps=True, density=.3)
def collar(L, p, n, hw=1.82, h=3.2, mat='concrete_rough', zone=None):
    """The wall a big pipe comes out of. p: the middle of its foot; n: which way it faces."""
    p, n = A(*p), norm(n); s = np.cross(UP, n); N = 20; c = p + UP * CY; m = L.uvscale[mat]; ang = np.linspace(-CUT, math.pi + CUT, N + 1); P = []; UV = []; I = []
    for a in ang:
        co, si = math.cos(a), math.sin(a); t = min(hw / max(abs(co), 1e-6), (h - CY) / si if si > 1e-6 else CY / -si if si < -1e-6 else 1e9)
        for r in (min(CR, t), t): P.append(c + (s * co + UP * si) * r); UV.append((co * r / m, (CY + si * r) / m))
    for j in range(N): q = j * 2; I += [q, q + 1, q + 2, q + 1, q + 3, q + 2]
    f = sum(np.cross(P[I[i + 1]] - P[I[i]], P[I[i + 2]] - P[I[i]]) for i in range(0, len(I), 3)); I = I if f @ n > 0 else [x for t in np.array(I).reshape(-1, 3) for x in t[::-1]]
    L.patch(mat, P, [n] * len(P), UV, [(.5 + u[0] * m / (2 * hw), u[1] * m / h) for u in UV], I, (2 * hw, h), zone, 'concrete')
    L.tube(rim(c + n * .04, s, CR + .0, N), .085, 'rust', 'climb', seg=8, cseg=4, density=.6)
    for a in np.linspace(-CUT + .12, math.pi + CUT - .12, 17): q = c + (s * math.cos(a) + UP * math.sin(a)) * (CR - .005) + n * .10; L.tube([q, q + n * .045], .024, 'steel_dark', None, seg=6, caps=True, density=.3)
def pipe_run2(L, a, b, mat='rust', h=3.2, ends=(1, 1)):
    """A walk-through pipe with the wall at each end that it comes out of."""
    a, b = A(*a), A(*b); d = norm(b - a); tunnel_pipe(L, a, b, mat)
    if ends[0]: collar(L, a, -d, h=h)
    if ends[1]: collar(L, b, d, h=h)

PIPES = (('rust', .42), ('steel_dark', .22), ('metal_grey', .15), ('rust_paint', .09), ('metal_green', .04), ('metal_red', .04), ('metal_cream', .04))
def rack(L, a, b, n, rng, lo=.22, hi=2.72, up=None, full=1.0, tall=3.1, big=.19):
    """A wall that is all pipes. a, b: its ends, on the floor; n: the way it faces; up: the way they are stacked (a ceiling stacks them sideways)."""
    a, b, n = A(*a), A(*b), norm(n); up = UP if up is None else norm(up); d = norm(b - a); l = np.linalg.norm(b - a); y = lo; out = []; names, ps = zip(*PIPES); R = (.032, .05, .07, .095, .13, .165, big)
    while True:
        r = float(rng.choice(R, p=(.13, .20, .22, .18, .13, .09, .05)))
        if y + 2 * r > hi: break
        if rng.random() > full: y += 2 * r + .05; continue
        m = str(rng.choice(names, p=ps)); o = n * (r + .07); e0, e1 = rng.uniform(.06, .30), rng.uniform(.06, .30); q = a + up * (y + r); p = [q + d * e0 - n * .02] + [q + d * e0 + o + (d * (l - e0 - e1)) * t for t in np.linspace(0, 1, max(2, round(l / 4) + 1))] + [q + d * (l - e1) - n * .02]
        L.tube(p, r, m, 'climb' if r > .045 else None, seg=5 if r < .06 else 7 if r < .12 else 9 if r < .16 else 11, bend=min(r * 2.2, .3) if r > .06 else 0, cseg=5, turn=.8)
        for k in range(int(l // 3.1)): c = q + o + d * (1.0 + k * 3.1 + rng.uniform(-.3, .3)); L.tube([c - d * .022, c + d * .022], r * 1.30, m if r > .09 else 'steel_dark', None, seg=6 if r < .1 else 9, caps=True, density=.5) if r > .06 and e0 + .2 < 1.0 + k * 3.1 < l - e1 - .2 else None
        out.append((y + r, r, m)); y += 2 * r + float(rng.choice((.025, .05, .11), p=(.5, .35, .15)))
    for k in range(max(1, round(l / 2.4))):        # the irons that carry them
        c = a + d * (l * (k + .5) / max(1, round(l / 2.4))); q = np.array([c + up * (lo - .05) - d * .025, c + up * (min(y, hi) + .02) + d * .025 + n * .05])
        if abs(up[1]) > .5: L.box(q.min(0), q.max(0), 'steel_dark', None, density=.4)
    return out
def overhead(L, a, b, rng, y=3.1, w=1.3, full=.85):
    """Pipes hung under a ceiling, on rods."""
    a, b = A(*a), A(*b); d = norm(b - a); s = np.cross(UP, d); a, b = a + UP * (y - .16) - s * w / 2, b + UP * (y - .16) - s * w / 2; rack(L, a, b, -UP, rng, 0, w, s, full, big=.16); l = np.linalg.norm(b - a)
    for k in range(max(1, round(l / 2.6))): c = a + d * l * (k + .5) / max(1, round(l / 2.6)); L.tube([c - s * .04, c + s * (w + .04)], .016, 'steel_dark', None, seg=5, density=.4); [L.tube([c + s * t, c + s * t + UP * .16], .009, 'steel_dark', None, seg=5, density=.3) for t in (.0, w)]

# ------------------------------------------------------------------------------------------------ the part of it that is alive
def face(o, u, v, n):
    """A flat piece of wall, floor or ceiling as somewhere to grow: metres along u and v give a point and the way out."""
    o, u, v, n = A(*o), A(*u), A(*v), norm(n); lu, lv = np.linalg.norm(u), np.linalg.norm(v); u, v = u / lu, v / lv; return lambda x, y: (o + u * x + v * y, n) if -.05 <= x <= lu + .05 and -.05 <= y <= lv + .05 else None
def inside(a, b):
    """The same for the inside of a walk-through pipe: x along it, y around it from the foot of one side to the other."""
    a, b = A(*a), A(*b); d = norm(b - a); l = np.linalg.norm(b - a); s = np.cross(UP, d); arc = (math.pi + 2 * CUT) * CR
    def f(x, y):
        if not (.1 <= x <= l - .1 and 0 <= y <= arc): return None
        q = -CUT + y / CR; n = s * math.cos(q) + UP * math.sin(q); return a + UP * CY + d * x + n * (CR - .03), -n
    return f
def vein(L, f, x, y, a, l, r, rng, mat='gut', fork=.5, wild=.38):
    """One strand that feels its way over a surface."""
    pts = []; n = max(3, int(l / .27)); go = a
    for i in range(n):
        q = f(x, y)
        if q is None: break
        pts.append(q[0] + q[1] * r * .25); go += rng.normal(0, wild * 1.15); x += math.cos(go) * .27; y += math.sin(go) * .27
        if fork and i and rng.random() < .20 * fork: vein(L, f, x, y, go + rng.choice((-1, 1)) * rng.uniform(.5, 1.1), l * (1 - i / n) * .6, r * .62, rng, mat, fork * .5, wild)
    if len(pts) < 3: return
    k = np.linspace(0, 1, len(pts)); L.tube(pts, r, mat, None, seg=5 if r < .04 else 6, radii=[max(.004, r * (1 - .86 * t ** 1.4) * (1 + .22 * math.sin(i * 1.7 + x))) for i, t in enumerate(k)], density=.4)
def growth(L, f, x, y, size, rng, zone=None, lit=0.0, mat='gut', n=7):
    """A lump of it, with strands reaching out. lit: how brightly it burns inside."""
    q = f(x, y)
    if q is None: return
    p, o = q; r = .19 * size
    if lit:
        z = L.zone_at(*(p + o * .3)[[0, 2]]) if zone is None else zone; glow_globe(L, p + o * r * .7, r * .80, z, HOT, 1.35, 8, 5); L.light(p + o * (r * 2 + .18), (.08,), 20 * lit, HOT, z, 'point'); t = norm(np.cross(o, UP if abs(o[1]) < .9 else A(1, 0, 0))); b = np.cross(o, t)
        for k in range(5): a = k * math.pi / 5 + rng.uniform(-.15, .15); e = t * math.cos(a) + b * math.sin(a); L.tube([p + o * r * .7 + (e * math.cos(w) + o * math.sin(w)) * r * (.90 + rng.uniform(0, .07)) for w in np.linspace(-.5, math.pi + .5, 9)], r * .15, mat, None, seg=5, density=.4)
    else: blob(L, p + o * r * .35, o, r * rng.uniform(.9, 1.15), mat)
    for k in range(6): a = rng.uniform(0, 6.3); d = rng.uniform(1.1, 2.3); g = f(x + math.cos(a) * r * d, y + math.sin(a) * r * d); blob(L, g[0] + g[1] * r * .05, g[1], r * rng.uniform(.25, .7), mat, 7, 4, .6) if g else None
    for k in range(n): a = k / n * 2 * math.pi + rng.uniform(-.3, .3); vein(L, f, x + math.cos(a) * r * .5, y + math.sin(a) * r * .5, a, size * rng.uniform(1.0, 2.3), r * rng.uniform(.22, .46), rng, mat, .9)
def wound(L, a, b, r, rng, strands=2, turns=.5, mat='gut', thick=.05):
    """Strands wound round a pipe from a to b. turns: how often per metre."""
    a, b = A(*a), A(*b); d = norm(b - a); l = np.linalg.norm(b - a); s = norm(np.cross(d, UP if abs(d[1]) < .9 else A(1, 0, 0))); t = np.cross(d, s); n = max(6, int(l * 3.2))
    for k in range(strands):
        ph = rng.uniform(0, 6.3); way = rng.choice((-1, 1)); q = rng.uniform(.6, 1.2) * thick; w = np.cumsum(rng.normal(turns * 2 * math.pi * l / n, .22, n + 1)) * way + ph; L.tube([a + d * l * i / n + (s * math.cos(w[i]) + t * math.sin(w[i])) * (r + q * .35) for i in range(n + 1)], q, mat, None, seg=6, radii=[q * (1 + .35 * math.sin(i * .9 + ph)) * (.35 if i in (0, n) else 1) for i in range(n + 1)], density=.4)
def strands(L, a, b, rng, n=5, spread=.5, mat='sinew', r=.014):
    """Wet strings pulled tight between two things."""
    for _ in range(n): cable(L, A(*a) + rng.normal(0, spread, 3) * (1, .6, 1), A(*b) + rng.normal(0, spread, 3) * (1, .6, 1), rng.uniform(.01, .14), r * rng.uniform(.6, 1.5), mat, 7)
def pool(L, x, z, w, rng, y=0.0, tint=FRESH, n=3):
    """Blood on a floor: one big pool, what ran out of it and what flew."""
    floor_decal(L, x, z, w * 1.15, str(rng.choice(('b_pool0', 'b_pool1'))), rng.uniform(0, 6), y, 1, tint=WET)
    for _ in range(n): a = rng.uniform(0, 6.3); floor_decal(L, x + math.cos(a) * w * .55, z + math.sin(a) * w * .55, w * rng.uniform(.35, .75), str(rng.choice(('b_pool2', 'b_drops', 'b_mist', 'b_splat0'))), rng.uniform(0, 6), y, 1, tint=WET)
def splashed(L, W, n, zones, rng, tint=FRESH, y=(.5, 1.9), size=(1.0, 2.2)):
    """It hit the wall, and then it ran down."""
    for k in range(n):
        w = rng.uniform(*size); r = W.pick(w, .9, None, zones, .2)
        if not r: continue
        f = L.zdefs[r[3]].get('floor_y', 0); c = r[0].copy(); c[1] = max(f + rng.uniform(*y), f + w * .5 + .06); stamp(L, c, r[2], UP if k % 2 else UP + r[1] * rng.uniform(-.8, .8), w, str(rng.choice(('b_splat0', 'b_splat1', 'b_spray', 'b_mist'), p=(.35, .35, .2, .1))), 1, WET)
        h = min(c[1] - f - .03, 1.5)
        if h > .5: stamp(L, A(c[0], c[1] - h / 2 + .06, c[2]) + r[1] * rng.uniform(-.1, .1), r[2], UP, min(w * .8, h * 1.1), str(rng.choice(('b_run0', 'b_run1', 'b_run2'))), 1, WET, h)
def gripped(L, W, n, zones, rng, y=(.6, 1.6)):
    """Hands that slid down a wall."""
    for _ in range(n):
        r = W.pick(.5, .5, None, zones, .2)
        if r: f = L.zdefs[r[3]].get('floor_y', 0); c = r[0].copy(); c[1] = f + rng.uniform(*y); [stamp(L, c + r[1] * (s * .17) + UP * rng.uniform(-.12, .12), r[2], UP + r[1] * rng.uniform(-.25, .25), .36, str(rng.choice(('b_hand0', 'b_hand1', 'b_hand1'))), 1, WET) for s in (-1, 1)]
def ribs(L, c, rng, w=2.25, d=2.45, lo=1.45, hi=6.7, n=8, r=.17, mat='bone', gap=.34, top=13.0, back=-2.45):
    """A ribcage the size of a house, open at the front (+z). c: the middle of its floor."""
    c = A(*c); ys = np.linspace(lo, hi, n)
    for i, y in enumerate(ys):
        k = math.sin((i + .9) / (n + .6) * math.pi) ** .45; W, D = w * (.55 + .45 * k), d * (.72 + .28 * k)
        for s in (-1, 1):
            broken = (i, s) in ((5, 1), (2, -1)); e = math.pi * (gap - (.28 if broken else 0)); th = np.linspace(-math.pi / 2, e, 11 if not broken else 8); t = np.linspace(0, 1, len(th)); P = [c + A(s * (W * math.cos(a) + .14), y - 1.05 * q ** 1.5 + .28 * math.sin(math.pi * q), D * math.sin(a) + (back + D) * (1 - q)) for a, q in zip(th, t)]
            L.tube(P, r, mat, 'climb', seg=9, cseg=5, radii=[r * (1.10 - .62 * q - .30 * max(0, q - .8) * 5 * (not broken)) * (1.15 if j in (0, 1) else 1) * (1 + rng.uniform(-.11, .11)) for j, q in enumerate(t)], density=.8)
            m = int(rng.integers(4, 7)); L.tube(P[:m], r, 'gut', None, seg=9, radii=[r * (1.45 - .9 * (j / (m - 1)) ** 2) * (1 + rng.uniform(-.12, .12)) for j in range(m)], density=.6)      # meat that still hangs on it
            for j in range(2, 9, 2): cable(L, P[min(j, len(P) - 1)] - UP * r * .6, P[min(j, len(P) - 1)] - UP * rng.uniform(.25, .9) + A(rng.normal(0, .05), 0, 0), 0, rng.uniform(.012, .030), 'gut', 4)
            if not broken: blob(L, P[-1], P[-1] - P[-2], r * .62, mat, 8, 4)
            wound(L, P[2], P[4], r * 1.0, rng, 1, .9, 'gut', .035); strands(L, P[6], P[6] - UP * .6, rng, 2, .10)
    y = .35; k = 0
    while y < top:        # the spine, up into the ceiling
        q = max(0, (y - hi) / (top - hi)); z = back - .05 - q * .9; s = .94 - .25 * q; L.tube([c + A(0, y + t * .5 * s, z) for t in (0, .18, .5, .82, 1)], .3, mat, 'climb', seg=10, cseg=6, radii=[.30 * s, .34 * s, .24 * s, .34 * s, .30 * s], density=.7); L.tube([c + A(0, y + .26 * s, z - .2 * s), c + A(0, y + .16 * s, z - .62 * s), c + A(0, y - .04, z - .86 * s)], .1, mat, None, seg=7, radii=[.13 * s, .08 * s, .03], density=.5)
        for e in (-1, 1): L.tube([c + A(e * .2 * s, y + .26 * s, z), c + A(e * .62 * s, y + .30 * s, z - .10)], .08, mat, None, seg=7, radii=[.11 * s, .05 * s], caps=True, density=.5)
        y += .60 * s; k += 1
