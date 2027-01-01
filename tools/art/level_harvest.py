"""The Hollow Harvest: a farm in November, at night, in the fog. 80 by 80 metres of corn that nobody cut. There are more scarecrows than the farm ever needed, and one of them comes to the light."""
from build import *
from dress import *
from outdoor import *
from dread import *
from place import tidy, television
import paint_plants
WARM = (1.0, .70, .36); WORK = (1.0, .90, .70); RED = (1.0, .13, .06); EMBER = (1.0, .44, .10); COLD = (.62, .80, 1.0)
FIELD, YARD, GARDEN, GRAVES, MILLYD, PATCH, LANE, RING, SILOYD, BARN, HOUSE, MILL, CHAPEL, LFT = range(1, 15)
OUT = (FIELD, YARD, GARDEN, GRAVES, MILLYD, PATCH, LANE, RING, SILOYD)
MATS.update(barnred=dict(tex='woodslat', tint=(.62, .155, .105), rough=.1), clap=dict(tex='woodslat', tint=(.92, .93, .90), rough=.05), whitewash=dict(tex='woodslat', tint=(1.10, 1.08, 1.0)), pumpkin=dict(tex='plaster', tint=(.60, .205, .045), rough=-.2), farmpaper=dict(tex='wallpaper', tint=(.60, .74, .66)), stalk=dict(tex='bark', tint=(.62, .66, .36)), bell=dict(tex='paint_metal', tint=(.62, .46, .24), rough=-.25, metal=.9), sackcloth=dict(tex='cloth', tint=(1.5, 1.15, .72)))
UVS.update(barnred=1.9, clap=1.5, whitewash=1.7, pumpkin=1.0, farmpaper=1.6, stalk=.8, bell=1.2, sackcloth=.9)
B0, ST, N_ = 2.0, 4.0, 19      # the corn stands on a lattice of four metres
CLEAR = {YARD: (0, 0, 8, 6), GARDEN: (11, 0, 19, 6), GRAVES: (0, 7, 5, 13), MILLYD: (14, 8, 19, 12), PATCH: (1, 15, 6, 19), SILOYD: (14, 14, 18, 18), LANE: (8, 16, 12, 19), RING: (8, 9, 11, 12)}      # in cells of the lattice
WAYS = [(YARD, 'S', 2), (YARD, 'S', 6), (YARD, 'E', 5), (GARDEN, 'W', 5), (GARDEN, 'S', 13), (GARDEN, 'S', 17), (GRAVES, 'N', 3), (GRAVES, 'E', 9), (GRAVES, 'S', 2), (MILLYD, 'W', 9), (MILLYD, 'N', 16), (MILLYD, 'S', 15), (PATCH, 'N', 3), (PATCH, 'E', 17), (SILOYD, 'W', 15), (SILOYD, 'N', 16), (LANE, 'N', 9), (LANE, 'W', 17), (LANE, 'E', 17), (RING, 'N', 9), (RING, 'S', 9), (RING, 'W', 10), (RING, 'E', 10)]

def rows(seed=12):
    """Which edges of the lattice have corn on them. Returns the walls along x, the walls along z, and the clearing each cell belongs to."""
    r = np.random.default_rng(seed); own = np.zeros((N_, N_), int)
    for q, (a, b, c, d) in CLEAR.items(): own[b:d, a:c] = q
    H = np.ones((N_ + 1, N_), bool); V = np.ones((N_, N_ + 1), bool); H[0] = H[-1] = False; V[:, 0] = V[:, -1] = False      # H[j, i]: above cell (i, j). The rim is the map's own wall
    for j in range(N_):
        for i in range(N_):
            if i and own[j, i] and own[j, i] == own[j, i - 1]: V[j, i] = False
            if j and own[j, i] and own[j, i] == own[j - 1, i]: H[j, i] = False
    root = {}; node = lambda j, i: ('c', int(own[j, i])) if own[j, i] else (j, i)
    def find(a):
        while root.get(a, a) != a: a = root[a]
        return a
    for q, side, k in WAYS:
        a, b, c, d = CLEAR[q]; e = dict(N=('H', b, k), S=('H', d, k), W=('V', k, a), E=('V', k, c))[side]; (H if e[0] == 'H' else V)[e[1], e[2]] = False
    E = [('H', j, i) for j in range(1, N_) for i in range(N_)] + [('V', j, i) for j in range(N_) for i in range(1, N_)]; ends = lambda e: ((e[1] - 1, e[2]), (e[1], e[2])) if e[0] == 'H' else ((e[1], e[2] - 1), (e[1], e[2])); get = lambda e: (H if e[0] == 'H' else V)[e[1], e[2]]
    def drop(e): (H if e[0] == 'H' else V)[e[1], e[2]] = False
    for e in E:
        if not get(e): a, b = ends(e); root[find(node(*a))] = find(node(*b))
    r.shuffle(E)
    for strict in (True, False):      # first a tree through the corn alone, then whatever is still cut off
        for e in E:
            a, b = ends(e)
            if get(e) and not (strict and (own[a] or own[b])) and find(node(*a)) != find(node(*b)): root[find(node(*a))] = find(node(*b)); drop(e)
    dead = []
    for j in range(N_):
        for i in range(N_):
            if own[j, i]: continue
            W = [e for e in (('H', j, i), ('H', j + 1, i), ('V', j, i), ('V', j, i + 1)) if get(e) or (e[0] == 'H' and e[1] in (0, N_)) or (e[0] == 'V' and e[2] in (0, N_))]
            if len(W) >= 3:
                W = [e for e in W if get(e) and not own[ends(e)[0]] and not own[ends(e)[1]]]
                if W and r.random() < .72: drop(W[int(r.integers(len(W)))])      # a maze to be hunted in needs more than one way out of most places
                else: dead.append((i, j))
    return H, V, own, dead

def runs(M, axis):
    """Straight stretches of corn of at most four cells."""
    for a in range(M.shape[0] if axis == 'x' else M.shape[1]):
        line = M[a] if axis == 'x' else M[:, a]; k = 0
        while k < len(line):
            if not line[k]: k += 1; continue
            e = k
            while e < len(line) and line[e] and e - k < 4: e += 1
            yield a, k, e; k = e

def pumpkin(L, x, y, z, r, rng, zone, face=None, lit=False, tip=0.0):
    """Eight ribs, a stalk, and sometimes a face with something burning behind it."""
    nu, nv = 24, 9; R = roty(rng.uniform(0, 6.28) if face is None else face) @ rotx(tip); sq = rng.uniform(.70, .86); P, N, U = [], [], []
    for j in range(nv + 1):
        t = math.pi * j / nv; rr = math.sin(t) ** .8
        for i in range(nu + 1): a = 2 * math.pi * i / nu; k = 1 - .13 * (1 - abs(math.sin(a * 4))) ** 2; P.append((math.sin(a) * rr * k * r, (-math.cos(t) * sq * (1 - .16 * math.exp(-(t - math.pi) ** 2 * 9)) + sq) * r, math.cos(a) * rr * k * r)); U.append((a * r, t * r))
    P = np.array(P); G = P.reshape(nv + 1, nu + 1, 3); du = np.gradient(G, axis=1); du[:, 0] = du[:, -1] = G[:, 1] - G[:, -2]; n = np.cross(np.gradient(G, axis=0), du).reshape(-1, 3); n *= np.sign((n * (P - [0, sq * r, 0])).sum(1, keepdims=True)) + 1e-9; n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-6); n[:nu + 1] = (0, -1, 0); n[-nu - 1:] = (0, 1, 0)
    I = [v for j in range(nv) for i in range(nu) for v in (j * (nu + 1) + i, j * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i + 1, j * (nu + 1) + i, (j + 1) * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i)]; W = P @ R.T + (x, y, z); L.patch('pumpkin', W, n @ R.T, U, [(i / nu, j / nv) for j in range(nv + 1) for i in range(nu + 1)], I, (r * 4, r * 2), zone, 'wood')
    at = lambda p: R @ A(*p) + (x, y, z); L.tube([at((0, sq * 1.84 * r, 0)), at((.02 * r, sq * 2.06 * r, 0)), at((.16 * r, sq * 2.34 * r, .05 * r))], .07 * r + .01, 'stalk', None, seg=7, radii=[.15 * r, .09 * r, .10 * r], caps=True, density=.4, zone=zone)
    if face is None: return
    def cut(a0, h0, a1, h1, a2, h2, a3=None, h3=None):
        Q = [at((math.sin(a) * r * 1.012 * math.sin(math.acos(np.clip(1 - h / sq, -1, 1))) ** .8, h * r, math.cos(a) * r * 1.012 * math.sin(math.acos(np.clip(1 - h / sq, -1, 1))) ** .8)) for a, h in ((a0, h0), (a1, h1), (a2, h2), (a3 if a3 is not None else a2, h3 if h3 is not None else h2))]; m = norm(np.cross(Q[1] - Q[0], Q[2] - Q[0])); m = m if m @ (sum(Q) / 4 - at((0, sq * r, 0))) > 0 else -m
        if np.cross(Q[1] - Q[0], Q[2] - Q[0]) @ m < 0: Q = [Q[0], Q[2], Q[1], Q[1]] if a3 is None else [Q[0], Q[3], Q[2], Q[1]]
        L.emissive.append(dict(P=Q, N=m, tex='plain', zone=zone, strength=2.6 if lit else .015, color=EMBER))
    for s in (-1, 1): cut(s * .18, .98 * sq, s * .58, .98 * sq + .02, s * .42, 1.36 * sq)
    cut(-.09, .80 * sq, .09, .80 * sq, 0, .98 * sq)
    for k in range(7): a = -.66 + k * .188; cut(a, (.50 + .22 * (a / .66) ** 2) * sq, a + .188, (.50 + .22 * ((a + .188) / .66) ** 2) * sq, a + .094, ((.72 if k % 2 else .34) + .22 * ((a + .094) / .66) ** 2) * sq)
    if lit: f = R @ A(0, 0, 1); L.light(A(x, y + sq * r, z) + f * (r + .10), (.16,), 7, EMBER, zone, 'point')

def bale(L, x, y, z, yaw, zone, rng, s=(1.1, .48, .56)): c = A(x, y + s[1] / 2, z); d = A(*s) / 2; L.box(c - d, c + d, 'hay', 'wallpaper' if False else 'foliage', R=roty(yaw), at=c, bevel=.035, zone=zone, density=.8)
def post(L, G, x, z, yaw, rng, y=None):
    """What a scarecrow hangs on: a pole and a bar, lashed together. Its own straw lies under it."""
    y = G.y(x, z) if y is None else y; R = roty(yaw); at = lambda p: A(x, y, z) + R @ A(*p); L.tube([at((0, -.3, -.17)), at((rng.normal(0, .01), 1.2, -.17)), at((rng.normal(0, .02), 2.52, -.17))], .05, 'plank', 'climb', seg=8, cseg=5, caps=True, density=.7, zone=LANE if False else None); L.tube([at((-1.36, 2.06, -.09)), at((0, 2.10, -.09)), at((1.36, 2.07, -.09))], .038, 'plank', 'climb', seg=7, cseg=4, caps=True, density=.7)
    for k in range(4): a = .9 * (1 if k % 2 else -1); c = at((0, 2.09, -.13)); u = R @ A(math.cos(a), math.sin(a), 0) * .078; f = R @ A(0, 0, .085); L.tube([c - u - f * .9, c - u + f, c + u + f, c + u - f * .9], .010, 'rope', None, seg=5, density=.3)
    for s in (-1, 1): c = at((s * 1.20, 2.07, -.09)); L.tube([c + R @ A(.02 * k, math.cos(k * 1.7) * .05, math.sin(k * 1.7) * .05) for k in range(6)], .009, 'rope', None, seg=5, density=.3)

def make():
    paint_plants.ensure(); L = Level('harvest', UVS); P = Plan(40, 40); rng = np.random.default_rng(41); hr = np.random.default_rng(51); pr = L.prop; L.lm_density = 11.0
    fx = lambda n, p, yaw=0.0, s=1.0, R=None, **k: (pr(n, p, yaw, s, R=R, **k), L.props[-1].update(fixed=True))
    # ---------------------------------------------------------------- zones
    ind = dict(h=5.2, wall='woodslat', wsurf='wood', floor='plank', fsurf='wood', ceil='woodslat', trim='plank', fog=.034, fogColor=(.018, .016, .012), ambience='dark', reverb='room', casing=True)
    air = dict(fog=.040, fogColor=(.046, .056, .066), ambience='corn', reverb='open', out=1)
    face = {0: dict(wall='corn', h=3.5, wsurf='foliage'), BARN: dict(wall='barnred', h=5.2, wsurf='wood', dado=(.5, 'oldstone', 'concrete')), HOUSE: dict(wall='clap', h=3.7, wsurf='wood', dado=(.45, 'oldstone', 'concrete')), CHAPEL: dict(wall='whitewash', h=4.5, wsurf='wood', dado=(.5, 'oldstone', 'concrete')), MILL: dict(wall='oldstone', h=5.0, wsurf='concrete'), LFT: dict(wall='corrugated', h=3.0, wsurf='metal')}
    o = dict(ind, **air, h=9.0, wall='corn', floor=None, ceil=None, wsurf='foliage', facade=face, trim='plank')
    Z = {FIELD: dict(o, name='The Corn', fog=.046, fogColor=(.040, .047, .050)), YARD: dict(o, name='The Farmyard'), GARDEN: dict(o, name='The Garden'), GRAVES: dict(o, name='The Graves', fog=.044, fogColor=(.042, .054, .060)), MILLYD: dict(o, name='Below the Mill'), PATCH: dict(o, name='The Pumpkin Patch', fogColor=(.060, .048, .034)), LANE: dict(o, name='The Lane', fog=.034), RING: dict(o, name='The Ring', fog=.040, fogColor=(.060, .040, .032)), SILOYD: dict(o, name='The Silo'),
         BARN: dict(ind, name='The Barn', dark=True, reverb='hall', floor='hay', fsurf='foliage', fog=.030), HOUSE: dict(ind, name='The Farmhouse', h=2.9, wall='farmpaper', wsurf='wallpaper', base=(.14, 'paint_brown'), dado=(.95, 'woodslat', 'paint_brown'), ceil='plaster', trim='paint_brown', dark=True), MILL: dict(ind, name='The Mill', h=4.6, wall='oldstone', wsurf='concrete', floor='plank', dark=True, reverb='hall'),
         CHAPEL: dict(ind, name='The Chapel', h=4.3, wall='whitewash', dado=(1.1, 'woodslat', 'plank'), reverb='hall', ambience='shaft', fog=.040, fogColor=(.034, .026, .018)), LFT: dict(ind, name='The Lift', h=2.6, wall='steel_dark', wsurf='metal', floor='grate', fsurf='metal', ceil='steel_dark', base=None, fog=.02, fogColor=(.05, .05, .045), ambience='machine', reverb='metal')}
    L.zdefs = Z; P.z[1:39, 1:39] = FIELD
    for q, (a, b, c, d) in CLEAR.items(): P.z[1 + 2 * b:1 + 2 * d, 1 + 2 * a:1 + 2 * c] = q
    for q, r in ((BARN, (3, 3, 13, 9)), (HOUSE, (25, 3, 35, 9)), (CHAPEL, (3, 17, 8, 23)), (MILL, (33, 18, 37, 22)), (LFT, (33, 32, 35, 34))): P.room(*r, q)
    D = P.wall
    D(7, 9, 9, 9, None); D(13, 4, 13, 5, 'door'); D(3, 6, 3, 7, 'window'); D(4, 9, 5, 9, 'window'); D(11, 9, 12, 9, 'window'); D(10, 3, 11, 3, 'low')      # barn: the big doors, a side door, a hole at the back
    D(28, 9, 29, 9, 'door'); D(26, 3, 27, 3, 'door'); D(26, 9, 27, 9, 'window'); D(30, 9, 31, 9, 'window'); D(33, 9, 34, 9, 'window'); D(25, 4, 25, 5, 'window'); D(35, 4, 35, 5, 'window'); D(35, 7, 35, 8, 'window'); D(29, 3, 30, 3, 'window'); D(25, 7, 25, 8, 'window')      # house, from outside
    D(31, 3, 31, 9); D(25, 6, 31, 6); D(31, 6, 35, 6); D(28, 6, 29, 6, 'arch'); D(31, 4, 31, 5, 'door'); D(31, 7, 31, 8, 'door'); D(33, 6, 34, 6, 'low')
    D(5, 23, 6, 23, 'wide'); D(8, 21, 8, 22, 'door'); [D(x, z, x, z + 1, 'window') for x in (3, 8) for z in (18, 20)]; D(5, 17, 6, 17, 'window')
    D(33, 19, 33, 20, 'wide'); D(35, 22, 36, 22, 'door'); D(37, 20, 37, 21, 'window'); D(35, 18, 36, 18, 'window')
    for z in (32, 33): D(33, z, 33, z + 1, None)
    P.build(L, Z, t=.30); inside = lambda x, z: (lambda i: i if i in OUT else 0)(P.zone(x, z))
    for p, q in (((2.15, 2.15), (77.85, 2.15)), ((77.85, 2.15), (77.85, 77.85)), ((77.85, 77.85), (2.15, 77.85)), ((2.15, 77.85), (2.15, 2.15))): L.collide([(p[0], -3, p[1]), (q[0], -3, q[1]), (q[0], 16, q[1]), (p[0], 16, p[1])], [0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2], 'default', opaque=False)      # nobody gets over the last row, and nothing rolls out under it where the field dips

    # ---------------------------------------------------------------- the ground
    G = Ground(80, 80); X, Y = G.X, G.Z; G.H = fbm(X, Y, 4, 24) * .42
    for a in ((3, 3, 29, 26), (47, 3, 73, 26), (4, 32, 20, 48), (62, 34, 78, 48), (62, 60, 74, 72), (34, 64, 50, 78)): G.flat(*a, 0, 3.4)
    for x, z in ((8.2, 49.6), (14.0, 50.2), (19.0, 42.6)): k = np.maximum(np.abs(X - x) / 1.3, np.abs(Y - z) / 1.9); G.H = G.H - 1.35 * step(1.15, .5, k)      # three graves that are open
    for p, w in (([(42, 77), (42, 68), (40, 62), (40, 52), (40, 44), (40, 36), (40, 24), (38, 22)], 2.4), ([(6, 23), (16, 22.4), (28, 22.6), (40, 22), (50, 22.2), (57, 20.4), (57, 18.6)], 2.6), ([(16, 18), (16, 22)], 3.4), ([(40, 44), (30, 44), (22, 44), (12, 47.4)], 1.6), ([(40, 44), (50, 42), (58, 40), (66, 39)], 1.6), ([(42, 72), (52, 72), (60, 66), (66, 66)], 2.0), ([(42, 72), (32, 72), (24, 70), (14, 70)], 1.6)): G.path(p, w, layer=1 if w < 2.2 else 0, level=.5)
    field = np.ones_like(X) * 1.0
    for q, (a, b, c, d) in CLEAR.items(): field = np.minimum(field, step(-.6, 1.4, G.rect(B0 + a * ST, B0 + b * ST, B0 + c * ST, B0 + d * ST)))
    G.paint(1, field * step(-.55, .25, fbm(X, Y, 42, 7)) * (G.W.sum(-1) < .4)); G.paint(1, step(.1, .6, fbm(X, Y, 44, 6)) * .7 * (G.W.sum(-1) < .3)); G.paint(1, step(.35, .9, G.steep()))
    G.paint(1, step(1.6, .2, G.rect(6, 18, 26, 21)) * .8); G.mesh(L, inside, density=.9)
    for q in OUT: Z[q]['ground'] = G.y; Z[q]['deep'] = -1.6

    # ---------------------------------------------------------------- the corn
    H, V, own, dead = rows(); W_ = .92; tops = stands = 0
    def wall(axis, c, a, b):
        nonlocal tops, stands
        pts = [(a, c), (b, c), ((a + b) / 2, c)] if axis == 'x' else [(c, a), (c, b), (c, (a + b) / 2)]; y = min(G.y(*p) for p in pts) - .25; h = max(G.y(*p) for p in pts) - y + rng.uniform(2.55, 2.9); lo, hi = (A(a - W_ / 2, y, c - W_ / 2), A(b + W_ / 2, y + h, c + W_ / 2)) if axis == 'x' else (A(c - W_ / 2, y, a - W_ / 2), A(c + W_ / 2, y + h, b + W_ / 2)); L.box(lo, hi, 'corn', 'foliage', skip='y-', bevel=.10, zone=None, density=.6)
        for t in np.arange(a - .2, b + .2, 1.18): u = t + rng.uniform(0, .5); s = rng.uniform(-.22, .22); p = (u, c + s) if axis == 'x' else (c + s, u); fx('corn_top', (p[0], y + h - .42 - rng.uniform(0, .25), p[1]), rng.uniform(-.25, .25) - .3 + (0 if axis == 'x' else math.pi / 2), rng.uniform(.85, 1.12)); tops += 1
        for sd in (-1, 1):
            for t in np.arange(a + rng.uniform(0, 1.2), b, 1.9):
                s = sd * (W_ / 2 + rng.uniform(.02, .16)); p = (t, c + s) if axis == 'x' else (c + s, t)
                if inside(*p): fx('corn_stand', (p[0], G.y(*p) - .06, p[1]), rng.uniform(0, 6.28), rng.uniform(.80, 1.06)); stands += 1
    def wall_ends(axis, c, a, b):      # no row ends in a clean corner
        for e, s in ((a, -1), (b, 1)):
            for d in (-.26, .22): q = e + s * (W_ / 2 + .05); p = (q, c + d) if axis == 'x' else (c + d, q); inside(*p) and fx('corn_stand', (p[0], G.y(*p) - .06, p[1]), rng.uniform(0, 6.28), rng.uniform(.86, 1.05))
    for a, k, e in runs(H, 'x'): wall_ends('x', B0 + a * ST, B0 + k * ST, B0 + e * ST)
    for a, k, e in runs(V, 'z'): wall_ends('z', B0 + a * ST, B0 + k * ST, B0 + e * ST)
    for a, k, e in runs(H, 'x'): wall('x', B0 + a * ST, B0 + k * ST, B0 + e * ST)
    for a, k, e in runs(V, 'z'): wall('z', B0 + a * ST, B0 + k * ST, B0 + e * ST)
    for t in np.arange(2.6, 77.6, 1.25):      # the rim
        for p, yaw in (((t, 2.0), 0), ((t, 78.0), 0), ((2.0, t), math.pi / 2), ((78.0, t), math.pi / 2)): fx('corn_top', (p[0] + rng.uniform(-.2, .2), 3.05 + rng.uniform(-.15, .2), p[1]), yaw - .3 + rng.uniform(-.25, .25), rng.uniform(.95, 1.25)); tops += 1
        for p in ((t, 2.42), (t, 77.58), (2.42, t), (77.58, t)):
            if rng.random() < .55 and inside(*p): fx('corn_stand', (p[0], G.y(*p) - .06, p[1]), rng.uniform(0, 6.28), rng.uniform(.95, 1.2)); stands += 1
    print('corn', int(H.sum() + V.sum()), 'edges', tops, 'tops', stands, 'stands', len(dead), 'dead ends')
    for _ in range(60):      # trodden down in places, by something that went straight through
        x, z = rng.uniform(4, 76, 2)
        if inside(x, z) == FIELD: a = rng.uniform(0, 6.28); fx('corn_stand', (x, G.y(x, z) + .05, z), 0, rng.uniform(.6, .9), R=roty(a) @ rotx(1.50))
    scatter(L, G, ('grass_tuft',), 300, lambda x, z: inside(x, z) not in (0, FIELD) and G.W[int(round(z)), int(round(x))].sum() < .5, rng, (.8, 1.7), .02); scatter(L, G, ('grass_tuft',), 110, lambda x, z: inside(x, z) == FIELD, rng, (.6, 1.1), .02); scatter(L, G, ('weed_plant_02', 'shrub_03'), 34, lambda x, z: inside(x, z) in (GRAVES, GARDEN, YARD, MILLYD, LANE), rng, (1.8, 2.8), .0, 1.4); scatter(L, G, ('dry_branches_medium_01',), 18, lambda x, z: inside(x, z) in (GRAVES, GARDEN, RING, LANE), rng, (1.0, 1.7), .0)

    # ---------------------------------------------------------------- the barn
    big_door(L, 'z', 18.0, 14.0, 18.0, 3.5, 5.2, 'woodslat', BARN, (YARD, 1), frame='plank', fac='barnred', fh=5.2); gable(L, 6, 6, 26, 18, 5.2, 4.7, YARD, over=.7, wall='barnred', surf='wood', along='z')
    for sd, x0 in ((-1, 12.15), (1, 18.0)):      # the two leaves, slid aside, with a white cross on each
        L.box((x0, .08, 18.20), (x0 + 1.9, 3.5, 18.27), 'barnred', 'wood', bevel=.012, zone=YARD); [L.box((x0 + a, .08, 18.27), (x0 + b, 3.5, 18.30), 'whitewash', None, bevel=.008, zone=YARD, density=.6) for a, b in ((0, .14), (1.76, 1.9))]; [L.box((x0, y, 18.27), (x0 + 1.9, y + .14, 18.30), 'whitewash', None, bevel=.008, zone=YARD, density=.6) for y in (.08, 1.72, 3.36)]
        for y0, y1 in ((.22, 1.72), (1.86, 3.36)): a = math.atan2(y1 - y0, 1.62); c = A(x0 + .95, (y0 + y1) / 2, 18.285); d = A(math.hypot(1.62, y1 - y0) / 2, .055, .012); L.box(c - d, c + d, 'whitewash', None, R=rotz(a * sd), at=c, zone=YARD, density=.6)
    L.tube([(11.9, 3.66, 18.24), (20.1, 3.66, 18.24)], .035, 'rust', None, seg=7, zone=YARD); L.box((15.2, 5.9, 18.14), (16.8, 7.3, 18.24), 'void' if 'void' in MATS else 'rubber', None, zone=YARD); [L.box(a, b, 'whitewash', None, bevel=.01, zone=YARD, density=.6) for a, b in (((15.1, 5.8, 18.2), (16.9, 5.93, 18.30)), ((15.1, 7.25, 18.2), (16.9, 7.38, 18.30)), ((15.1, 5.8, 18.2), (15.24, 7.38, 18.30)), ((16.76, 5.8, 18.2), (16.9, 7.38, 18.30)))]; L.tube([(16, 7.9, 18.1), (16, 7.95, 19.5)], .08, 'plank', None, seg=7, zone=YARD); wrapped(L, 16, 7.85, 19.3, 2.35, hr, 1.0, stain=False)
    for x in (9.0, 13.0, 19.0, 23.0):      # posts, beams and braces
        for z in (10.4, 14.2): L.box((x - .11, 0, z - .11), (x + .11, 5.2, z + .11), 'plank', 'climb', bevel=.02, zone=BARN)
        L.box((x - .10, 4.70, 6.15), (x + .10, 4.95, 17.85), 'plank', 'wood', bevel=.02, zone=BARN, density=.6); [L.tube([(x, 3.9, z), (x, 4.72, z + d)], .06, 'plank', None, seg=6, density=.5) for z in (10.4, 14.2) for d in (-.85, .85)]
    L.box((6.15, 2.62, 6.15), (25.85, 2.76, 10.5), 'plank', 'wood', bevel=.01, zone=BARN); L.box((6.15, 2.40, 10.38), (25.85, 2.62, 10.52), 'plank', 'wood', bevel=.02, zone=BARN); shaft_ladder(L, (17.0, 0, 10.56), 3.5, (0, 0, 1), .5, 'plank') if False else [L.tube([(11.2 + s, 0, 11.35), (11.2 + s, 3.5, 10.55)], .035, 'plank', 'climb', seg=6, cseg=4, zone=BARN) for s in (-.24, .24)]; [L.tube([(10.96, y, 11.35 - .8 * y / 3.5), (11.44, y, 11.35 - .8 * y / 3.5)], .022, 'plank', 'climb', seg=5, cseg=4, zone=BARN, density=.4) for y in np.arange(.3, 3.4, .32)]
    for x, y, z, a in ((8.0, 0, 16.9, .05), (9.2, 0, 16.8, -.06), (8.5, .48, 16.9, .1), (7.0, 0, 16.0, 1.5), (23.9, 0, 16.9, .1), (25.0, 0, 16.2, 1.6), (24.4, .48, 16.7, .3), (22.8, 0, 17.1, -.1), (8.0, 2.76, 7.2, .1), (9.2, 2.76, 7.1, -.05), (8.6, 3.24, 7.2, .05), (10.4, 2.76, 7.2, .0), (7.1, 2.76, 8.6, 1.5), (20.0, 2.76, 7.0, .0), (21.2, 2.76, 7.1, .1), (22.4, 2.76, 7.0, -.1), (20.6, 3.24, 7.0, .05), (21.8, 3.24, 7.1, 0), (21.2, 3.72, 7.1, .1), (24.9, 2.76, 8.2, 1.5), (13.6, 0, 7.2, .2), (17.4, 0, 12.8, .6)): bale(L, x, y, z, a, BARN, rng)
    for x in (18.4, 20.8, 23.2, 25.6): L.box((x - .05, 0, 6.15), (x + .05, 1.25, 9.9), 'woodslat', 'wood', bevel=.012, zone=BARN); L.box((x - .08, 0, 9.82), (x + .08, 2.6, 9.98), 'plank', 'climb', bevel=.02, zone=BARN)      # stalls
    for x in (19.6, 22.0): L.box((x - 1.1, .25, 9.86), (x + 1.1, .40, 9.94), 'plank', 'wood', zone=BARN, density=.5); L.box((x - 1.1, .85, 9.86), (x + 1.1, 1.0, 9.94), 'plank', 'wood', zone=BARN, density=.5)
    for x, z, d in ((14.6, 12.2, 1.3), (20.6, 13.4, 1.7), (11.4, 14.6, 1.1)): chain(L, x, z, 4.7, d)
    wrapped(L, 21.2, 4.7, 15.2, 1.5, hr, .95); wrapped(L, 10.6, 4.7, 12.6, 1.7, hr, .9); dragged(L, (16.4, 21.0), (20.8, 15.0), .012, 3); floor_decal(L, 21.2, 15.2, 1.5, 'stain0', .3, .012, .9) if False else None
    for n, x, z, a, s in (('wooden_barrels_01', 7.2, 11.6, .4, 1), ('hand_truck', 12.4, 17.0, 2.6, 1), ('wooden_crate_02', 20.4, 17.0, .2, 1), ('wooden_crate_01', 21.5, 16.8, .7, 1), ('wooden_ladder_02', 25.2, 12.0, -1.57, 1), ('old_tyre', 7.0, 14.0, 0, 1), ('wooden_bucket_01', 17.9, 8.8, 0, 1), ('wooden_bucket_01', 22.6, 8.0, 1, 1), ('sledgehammer_01', 9.6, 14.5, .4, 1), ('metal_jerrycan', 24.6, 13.8, .5, 1)): pr(n, (x, 0, z), a, s)
    L.emit((15.5, 4.90, 8.44), (1.0, 0, 0), (0, 0, .12), 'plain', BARN, 2.6, WORK); L.light((16, 4.86, 8.5), (.9, .12), 90, WORK, BARN)
    for x, z in ((16, 15.6), (11, 9.6), (21, 9.6)): L.box((x - .5, 4.36 if z > 11 else 2.30, z - .09), (x + .5, 4.42 if z > 11 else 2.36, z + .09), 'steel_dark', None, bevel=.01, zone=BARN); y = 4.355 if z > 11 else 2.295; L.emit((x - .46, y, z - .06), (.92, 0, 0), (0, 0, .12), 'plain', BARN, 3.2, WORK); L.light((x, y - .03, z), (.9, .12), 130 if z > 11 else 60, WORK, BARN)
    pr('flood_lights', (13.0, 0, 16.4), 2.5); L.light((13.3, 1.7, 15.8), (.5, .3), 120, WORK, BARN, dir=(.5, -.1, -.85))

    # ---------------------------------------------------------------- the farmhouse
    gable(L, 50, 6, 70, 18, 3.7, 3.1, GARDEN, over=.55, wall='clap', surf='wood')
    for a, b in (((54.0, 0.0, 18.15), (61.0, .22, 20.6)),): L.box(a, b, 'plank', 'wood', bevel=.02, zone=GARDEN)
    for x in (54.15, 57.5 - 1.1, 58.6, 60.85): L.box((x - .07, .2, 20.35), (x + .07, 2.55, 20.49), 'whitewash', 'climb', bevel=.015, zone=GARDEN)
    o_ = A(53.8, 3.02, 18.14); L.quad((53.8, 2.55, 20.8), (7.4, 0, 0), (0, .50, -2.66), 'rooftile', 'concrete', GARDEN, density=.6, split=False); L.quad((61.2, 2.51, 20.8), (-7.4, 0, 0), (0, .50, -2.66), 'woodslat', None, GARDEN, density=.4, split=False); L.box((53.8, 2.44, 20.66), (61.2, 2.58, 20.82), 'whitewash', None, bevel=.01, zone=GARDEN)
    L.box((67.4, 3.4, 5.4), (68.5, 8.1, 6.3), 'brick', 'climb', bevel=.03, zone=GARDEN); L.box((67.3, 8.0, 5.3), (68.6, 8.2, 6.4), 'concrete', None, bevel=.03, zone=GARDEN)
    # the window under the roof. There is a light on, and somebody standing in front of it
    e = A(49.98, 5.0, 12.0); L.emit(e + A(-.02, -.55, -.42), (0, 0, .84), (0, 1.1, 0), 'plain', GARDEN, .95, WARM); L.light(e + A(-.3, 0, 0), (.8, 1.0), 34, WARM, GARDEN, dir=(-1, -.35, 0))
    for a, b in (((-.07, -.62, -.50), (0, -.55, .50)), ((-.07, .55, -.50), (0, .62, .50)), ((-.07, -.62, -.50), (0, .62, -.42)), ((-.07, -.62, .42), (0, .62, .50)), ((-.05, -.55, -.02), (0, .55, .02)), ((-.05, .10, -.42), (0, .14, .42))): L.box(e + A(*a), e + A(*b), 'whitewash', None, zone=GARDEN, density=.6)
    L.lathe(tuple(e + A(-.032, -.55, .17)), [(.17, 0), (.20, .30), (.15, .52), (.06, .58), (.075, .64), (.11, .74), (.09, .86), (0, .90)], 'rubber', seg=10, density=.3) if False else [L.quad(e + A(-.030, y0, .17 - w), (0, 0, 2 * w), (0, y1 - y0, 0), 'rubber', None, GARDEN, density=.3, split=False) for y0, y1, w in ((-.55, -.10, .20), (-.10, .02, .16), (.02, .10, .05), (.10, .14, .09), (.14, .30, .115), (.30, .345, .085))]
    tk = lambda n, x, z, a=0.0, s=1.0, y=0.0: pr(n, (x, y, z), a, s)
    # kitchen: the table is laid for six
    tk('wooden_table_02', 55.6, 9.0, 0, 1.15); [tk('SchoolChair_01', x, z, a) for x, z, a in ((54.9, 8.2, .1), (56.2, 8.2, -.1), (54.9, 9.9, math.pi), (56.3, 10.3, 2.4), (57.1, 9.0, -1.57))]; tk('vintage_cabinet_01', 60.9, 6.62, 0); tk('barrel_stove', 51.2, 7.2, .8); tk('drawer_cabinet', 59.4, 6.6, 0); tk('wicker_basket_01', 51.0, 9.4, 0); tk('wooden_stool_01', 52.6, 11.2, .4); tk('wooden_bucket_01', 53.4, 6.7, .4); tk('vintage_oil_lamp', 55.6, 9.0, 0, 1, .80)
    # parlour: everything turned to the window
    tk('sofa_02', 53.2, 15.2, math.pi * .0 + .1); tk('modern_arm_chair_01', 56.6, 14.6, .5); tk('GothicCabinet_01', 51.0, 12.75, 0); tk('vintage_grandfather_clock_01', 60.8, 12.6, 0); television(L, (51.3, .48, 17.0), 2.5, HOUSE, strength=.9, power=9); tk('side_table_01', 51.3, 17.0, 2.5); tk('round_wooden_table_01', 58.6, 15.6, .3, .9); tk('ornate_mirror_01', 61.62, 15.2, -math.pi / 2)
    # bedroom, and the room with the boards
    tk('old_bed_frame', 67.6, 8.0, 0, 1.0); tk('side_table_01', 69.2, 6.8, 0); tk('wooden_bookshelf_worn', 63.0, 6.6, 0); tk('vintage_suitcase', 64.6, 10.6, .7); tk('wheelchair_01', 65.0, 8.0, 2.2); tk('wooden_crate_01', 68.9, 16.9, .2); tk('wooden_barrels_01', 69.0, 13.6, -.8); tk('spinning_wheel_01', 64.0, 16.6, 2.2); tk('vintage_cabinet_01', 66.4, 17.4, math.pi)
    papers(L, 56, 10.4, 9, 2.2, hr); papers(L, 65.6, 15.0, 10, 1.9, hr); [stamp(L, (x, y, z), n, (0, 1, 0), w, c, .85, OLD) for x, y, z, n, w, c in ((61.84, 1.5, 9.6, (-1, 0, 0), .8, 'claw'), (58.0, 1.6, 12.16, (0, 0, 1), .9, 'claw'), (69.84, 1.5, 9.6, (-1, 0, 0), .9, 'claw'))]
    shut_door(L, (64.6, 0, 17.85), (0, 0, -1), hr); dragged(L, (57.0, 17.0), (57.2, 10.2), .008, 7)
    for x, z, on in ((55.8, 9.0, 1), (56.0, 15.0, 1), (66.0, 9.0, 1), (66.0, 15.0, 1)): L.tube([(x, 2.9, z), (x, 2.42, z)], .008, 'rubber', None, seg=5, zone=HOUSE, density=.3); L.lathe((x, 2.28, z), [(.20, 0), (.19, .03), (.07, .13), (.03, .16)], 'metal_cream', seg=18, density=.6); glow_globe(L, (x, 2.27, z), .05, HOUSE, WARM, 6, 8, 4); L.light((x, 2.20, z), (.14,), 78, WARM, HOUSE, 'point')

    # ---------------------------------------------------------------- the mill
    cx, cz = 70.0, 40.0; prof = [(4.15, 0), (3.95, .5), (2.75, 6.4), (2.95, 6.55), (2.95, 6.8)]; L.quad((66 - .15, 5.0, 44.15), (8.3, 0, 0), (0, 0, -8.3), 'plank', 'wood', MILLYD, density=.5); [L.box(a, b, 'plank', 'wood', bevel=.02, zone=MILLYD, density=.6) for a, b in (((65.5, 4.86, 35.5), (74.5, 5.06, 36.0)), ((65.5, 4.86, 44.0), (74.5, 5.06, 44.5)), ((65.5, 4.86, 35.9), (66.0, 5.06, 44.1)), ((74.0, 4.86, 35.9), (74.5, 5.06, 44.1)))]
    for k in range(8):
        a0, a1 = (k - .5) * math.pi / 4, (k + .5) * math.pi / 4
        for (r0, y0), (r1, y1) in zip(prof, prof[1:]): p = [A(cx + math.cos(a) * r * 1.0, 5.06 + y, cz + math.sin(a) * r) for a, r, y in ((a1, r0, y0), (a0, r0, y0), (a1, r1, y1))]; q = A(cx + math.cos(a0) * r1, 5.06 + y1, cz + math.sin(a0) * r1); n = norm(np.cross(p[1] - p[0], p[2] - p[0])); w0 = np.linalg.norm(p[1] - p[0]); h_ = np.linalg.norm((q + p[2] - p[0] - p[1]) / 2); w1 = np.linalg.norm(q - p[2]); k_ = UVS['woodslat']; L.patch('woodslat', [p[0], p[1], q, p[2]], [n] * 4, [(0, 0), (w0 / k_, 0), ((w0 + w1) / 2 / k_, h_ / k_), ((w0 - w1) / 2 / k_, h_ / k_)], [(0, 0), (1, 0), (1, 1), (0, 1)], [0, 1, 2, 0, 2, 3], (w0 * .7, h_ * .7), MILLYD, 'wood')
    L.lathe((cx, 11.8, cz), [(3.05, 0), (3.10, .12), (2.7, .9), (1.9, 1.7), (.8, 2.25), (.12, 2.45), (.12, 2.9), (0, 2.95)], 'rooftile', seg=8 if False else 16, surf='concrete', zone=MILLYD); L.tube([(cx - 2.2, 12.4, cz), (cx - 3.95, 12.25, cz)], .22, 'plank', None, seg=10, caps=True, zone=MILLYD); L.mark('sails', (cx - 3.85, 12.25, cz), -math.pi / 2)
    L.emit((cx - 2.74, 8.7, cz - .32), (0, 0, .64), (0, .9, 0), 'plain', MILLYD, .03, COLD)
    L.lathe((cx, 0, cz), [(1.35, 0), (1.35, .55), (1.25, .62), (0, .62)], 'oldstone', seg=28, surf='concrete', zone=MILL); L.lathe((cx, .64, cz), [(1.1, 0), (1.12, .05), (1.12, .30), (1.05, .36), (.16, .36), (.16, .30)], 'concrete', seg=32, surf='concrete', zone=MILL); L.tube([(cx, .9, cz), (cx, 4.6, cz)], .14, 'plank', 'climb', seg=10, cseg=6, zone=MILL)
    for y, r, n in ((3.3, 1.35, 20), (2.4, .62, 10)):      # the great wheel and its pinion
        L.tube([(cx + math.cos(a) * r, y, cz + math.sin(a) * r) for a in np.linspace(0, 2 * math.pi, 29)], .085, 'plank', 'climb', seg=8, cseg=4, zone=MILL); [L.tube([(cx, y, cz), (cx + math.cos(a) * r, y, cz + math.sin(a) * r)], .06, 'plank', None, seg=6, density=.5) for a in np.arange(6) * math.pi / 3]; [L.box(A(cx + math.cos(a) * (r + .10), y - .05, cz + math.sin(a) * (r + .10)) - .045, A(cx + math.cos(a) * (r + .10), y + .05, cz + math.sin(a) * (r + .10)) + .045, 'plank', None, density=.3) for a in np.arange(n) * 2 * math.pi / n]
    for x, z, n in ((67.0, 42.9, 3), (72.9, 37.0, 4), (73.1, 42.6, 2)):
        for k in range(n): a = k * 2.1; p = (x + math.cos(a) * .36 * (k < 3), .34 * (k > 2) * 1.5, z + math.sin(a) * .36 * (k < 3)); L.lathe(p, [(.20, 0), (.27, .06), (.28, .26), (.24, .46), (.11, .56), (.06, .60), (.10, .68), (0, .69)], 'sackcloth', seg=14, surf='fabric', density=.8)
    tk('wooden_barrels_01', 72.8, 43.0, 2.2); tk('wooden_ladder_02', 66.5, 37.2, 1.2); tk('wooden_crate_02', 67.2, 36.9, .3); wrapped(L, 68.2, 4.6, 42.2, 1.6, hr, .9)
    for x, z in ((68.0, 38.2), (72.0, 41.8)): L.tube([(x, 4.6, z), (x, 3.86, z)], .010, 'rubber', None, seg=5, zone=MILL, density=.3); L.lathe((x, 3.68, z), [(.26, 0), (.25, .03), (.09, .17), (.04, .22)], 'metal_green', seg=18, density=.6); glow_globe(L, (x, 3.69, z), .06, MILL, WORK, 6, 8, 4); L.light((x, 3.60, z), (.16,), 120, WORK, MILL, 'point')

    # ---------------------------------------------------------------- the chapel
    gable(L, 6, 34, 16, 46, 4.5, 3.6, GRAVES, over=.5, wall='whitewash', along='z', surf='wood'); L.box((9.9, 4.5, 44.3), (12.1, 9.4, 46.14), 'whitewash', 'wood', bevel=.02, zone=GRAVES)
    for x in (10.05, 11.95):
        for z in (44.45, 45.99): L.box((x - .12, 9.4, z - .12), (x + .12, 11.0, z + .12), 'whitewash', None, bevel=.015, zone=GRAVES, density=.6)
    L.box((9.75, 9.3, 44.15), (12.25, 9.46, 46.29), 'whitewash', None, bevel=.02, zone=GRAVES, density=.6); L.box((9.75, 10.95, 44.15), (12.25, 11.1, 46.29), 'whitewash', None, bevel=.02, zone=GRAVES, density=.6); L.lathe((11, 11.1, 45.22), [(1.62, 0), (.9, 1.6), (.30, 3.9), (0, 4.5)], 'rooftile', seg=4, zone=GRAVES) if False else L.lathe((11, 11.1, 45.22), [(1.55, 0), (.9, 1.5), (.30, 3.6), (0, 4.3)], 'rooftile', seg=8, zone=GRAVES)
    L.lathe((11, 9.75, 45.22), [(.52, 0), (.50, .06), (.40, .22), (.33, .52), (.26, .72), (.10, .80), (0, .81)], 'bell', seg=24, zone=GRAVES); L.tube([(11, 9.72, 45.22), (11, 10.5, 45.22)], .03, 'rust', None, seg=6, zone=GRAVES); L.tube([(10.05, 10.62, 45.22), (11.95, 10.62, 45.22)], .06, 'plank', None, seg=8, zone=GRAVES)
    for z in np.arange(37.4, 44.0, 1.25):
        for x0, x1 in ((6.5, 9.9), (12.1, 15.5)):
            if hr.random() < .14: continue
            a = hr.normal(0, .05); c = A((x0 + x1) / 2, 0, z); R = roty(a); q = lambda lo, hi: L.box(c + lo, c + hi, 'woodslat', 'wood', R=R, at=c, bevel=.012, zone=CHAPEL, density=.8); w = (x1 - x0) / 2; q((-w, .42, -.20), (w, .46, .20)); q((-w, .46, .18), (w, .95, .22)); [q((s - .03, 0, -.20), (s + .03, .95, .22)) for s in (-w, w)]
    L.box((9.4, 0, 35.3), (12.6, .16, 37.0), 'plank', 'wood', bevel=.02, zone=CHAPEL); L.box((9.9, .16, 35.5), (12.1, 1.02, 36.3), 'woodslat', 'wood', bevel=.02, zone=CHAPEL); L.box((9.75, 1.02, 35.4), (12.25, 1.08, 36.4), 'plank', 'wood', bevel=.015, zone=CHAPEL); candles(L, [(10.0, 1.08, 35.8), (10.2, 1.08, 36.1), (10.45, 1.08, 35.7), (11.5, 1.08, 35.7), (11.75, 1.08, 36.0), (12.0, 1.08, 35.8)], hr, CHAPEL, pw=95)
    for x, z in ((6.6, 36.6), (15.4, 36.8), (6.6, 44.6), (15.4, 43.0), (10.3, 37.4), (11.8, 40.9)): candles(L, [(x, 0, z), (x + .14, 0, z + .1), (x - .1, 0, z + .16)], hr, CHAPEL, pw=44)
    for z in (37.0, 41.0, 44.2): L.box((6.15, 3.75, z - .09), (15.85, 3.97, z + .09), 'plank', 'wood', bevel=.02, zone=CHAPEL, density=.6)
    bundle(L, 11.0, 1.08, 35.9, math.pi / 2, hr, .95); wrapped(L, 13.6, 3.75, 41.0, 1.2, hr, .9, stain=False); pr('Lantern_01' if True else '', (9.2, .16, 36.4), 0)
    for k in range(5): a = k * 1.2566; L.tube([(11 + math.cos(a) * 2.2, .006, 40.6 + math.sin(a) * 2.2), (11 + math.cos(a + 2.513) * 2.2, .006, 40.6 + math.sin(a + 2.513) * 2.2)], .012, 'hay', None, seg=4, density=.3) if False else None

    # ---------------------------------------------------------------- the graves
    def stone(x, z, a, s=1.0, tilt=0.0):
        y = G.y(x, z); R = roty(a) @ rotx(tilt); w, h = .32 * s, .78 * s; c = A(x, y, z); L.box(c - A(w, .25, .07), c + A(w, h, .07), 'oldstone', 'concrete', R=R, at=c, bevel=.025, zone=GRAVES, density=1.1); n = 8
        for k in range(n): a0, a1 = math.pi * k / n, math.pi * (k + 1) / n; m = (a0 + a1) / 2; l = w * math.sin(math.pi / n / 2) + .012; d = A(l, .05, .068); q = c + A(math.cos(m) * (w - .05), h - .03 + math.sin(m) * (w - .05), 0); L.box(c + (q - c) - d, c + (q - c) + d, 'oldstone', None, R=R @ rotz(m - math.pi / 2), at=c + R @ (q - c), density=.9, zone=GRAVES) if False else None
        L.tube([c + R @ A(0, h - .02, -.07), c + R @ A(0, h - .02, .07)], w, 'oldstone', None, seg=20, caps=True, density=.9, zone=GRAVES)
    for x, z in ((18.4, 33.0), (20.2, 35.0), (18.2, 36.6), (20.4, 38.6), (18.0, 46.2), (20.4, 47.0), (16.6, 49.0), (19.2, 51.4), (16.4, 52.2), (11.2, 49.2), (11.4, 52.0), (5.6, 48.6), (5.2, 51.6), (3.6, 40.0), (3.8, 44.4), (3.6, 36.2), (8.2, 47.9), (14.0, 48.4), (19.0, 40.9)): stone(x, z, hr.normal(0, .12) + (math.pi / 2 if x < 5 else 0), hr.uniform(.85, 1.2), hr.normal(0, .09))
    for x, z in ((8.2, 49.6), (14.0, 50.2), (19.0, 42.6)): [L.lathe((x + 1.5 + hr.uniform(-.2, .2), G.y(x + 1.7, z + d) - .1, z + d), [(.8, 0), (.55, .28), (.2, .46), (0, .5)], 'cavefloor', seg=12, surf='foliage', zone=GRAVES) for d in (-.5, .6)]
    fence(L, G, [(22.0 - .7, 31), (21.3, 37.4)], 1.0, GRAVES, rng=rng); fence(L, G, [(21.3, 40.6), (21.3, 53)], 1.0, GRAVES, rng=rng)
    tree(L, G, 4.6, 32.6, 6.4, np.random.default_rng(3)); tree(L, G, 20.2, 49.4, 7.0, np.random.default_rng(9))

    # ---------------------------------------------------------------- the ring: the dead tree, and the heads that hang in it
    tree(L, G, 40.0, 44.0, 8.4, np.random.default_rng(17), r=.42, limbs=8); ty = G.y(40, 44)
    for k, (x, z, t, d, s) in enumerate(((42.1, 43.1, 5.2, 2.2, .30), (37.9, 45.3, 5.0, 1.5, .26), (40.9, 46.1, 5.4, 2.7, .34), (38.5, 42.1, 5.1, 2.9, .28), (41.6, 45.2, 5.6, 3.3, .22), (39.2, 41.5, 5.5, 1.9, .24))):      # carved heads on ropes, and a candle in every one
        L.tube([(40, ty + 4.4, 44), (x, ty + t, z)], .07, 'bark', None, seg=7, radii=[.11, .05], zone=RING); L.tube([(x, ty + t, z), (x, ty + t - d + s * 1.3, z)], .014, 'bark', 'climb', seg=5, density=.4, zone=RING); pumpkin(L, x, ty + t - d, z, s, hr, RING, math.atan2(x - 40, z - 44) + hr.normal(0, .3), True, k % 2 == 0)
    candles(L, [(40 + math.cos(a) * 1.15, G.y(40 + math.cos(a) * 1.15, 44 + math.sin(a) * 1.15), 44 + math.sin(a) * 1.15) for a in np.arange(9) * .698], hr, RING, pw=60, light=False); L.light((40, ty + 1.0, 45.5), (.4,), 70, EMBER, RING, 'point'); L.light((40, ty + 1.0, 42.5), (.4,), 70, EMBER, RING, 'point')

    # ---------------------------------------------------------------- pumpkins
    for k in range(46):
        x, z = rng.uniform(7, 25), rng.uniform(63, 77)
        if abs(z - 70) < 1.3 or any(math.hypot(x - p[0], z - p[1]) < .7 for p in getattr(L, 'pk', [])): continue
        L.pk = getattr(L, 'pk', []) + [(x, z)]; f = k % 6 == 0; pumpkin(L, x, G.y(x, z) - .03, z, rng.uniform(.17, .36) * (1.25 if f else 1), rng, PATCH, math.atan2(16 - x, 70 - z) + rng.normal(0, .4) if f else None, f and k % 12 == 0)
    for _ in range(22):      # the vines they grew on
        x, z = rng.uniform(8, 24), rng.uniform(64, 76); a = rng.uniform(0, 6.28); q = []
        for k in range(9): q.append((x, G.y(x, z) + .03 + .03 * (k % 3 == 1), z)); a += rng.normal(0, .5); x = float(np.clip(x + math.cos(a) * .32, 6.6, 25.4)); z = float(np.clip(z + math.sin(a) * .32, 62.6, 77.4))
        L.tube(q, .013, 'stalk', None, seg=5, density=.3, zone=PATCH); [pr('weed_plant_02', (p[0], p[1] - .03, p[2]), rng.uniform(0, 6.28), rng.uniform(.5, .9)) for p in q[1::4]]
    for x, z in ((8.0, 73.0), (20.6, 64.6), (23.6, 69.0)):      # corn stood up to dry and never fetched
        for k in range(7): a = k * .9; fx('corn_stand', (x + math.cos(a) * .42, G.y(x, z) - .05, z + math.sin(a) * .42), a + rng.uniform(-.3, .3), .8, R=roty(-a + math.pi / 2) @ rotx(-.20))
        L.tube([(x + math.cos(a) * .36, G.y(x, z) + 1.0, z + math.sin(a) * .36) for a in np.linspace(0, 6.28, 15)], .022, 'rope', None, seg=5, zone=PATCH)
    for x, z, a, lit in ((38.6, 75.6, .4, 1), (45.6, 75.4, -.4, 1), (55.0, 20.8, 0, 1), (60.2, 20.9, .2, 0), (13.4, 19.0, .3, 1), (65.2, 64.0, -1.2, 1), (16.6, 47.0, .6, 0), (34.8, 44.0, 1.5, 1), (45.4, 44.2, -1.5, 1)): pumpkin(L, x, (.22 if 54 < x < 61 and z < 21 else G.y(x, z)) - .02, z, .27, rng, inside(x, z), a, bool(lit))
    for x, z, a in ((9.6, 65.4, .5), (22.4, 74.4, 2.2)):      # a cart, tipped over, and one that is not
        R = roty(a); c = A(x, G.y(x, z), z); q = lambda lo, hi, m='woodslat': L.box(c + lo, c + hi, m, 'wood', R=R, at=c, bevel=.012, zone=PATCH, density=.8); q((-.75, .62, -1.3), (.75, .70, 1.3)); [q((s * .75 - .03, .70, -1.3), (s * .75 + .03, 1.10, 1.3)) for s in (-1, 1)]; q((-.75, .70, -1.33), (.75, 1.10, -1.27)); q((-.05, .55, 1.3), (.05, .65, 2.7), 'plank')
        for s in (-1, 1): h = c + R @ A(s * .88, .48, -.3); ax = R @ A(1, 0, 0); v = R @ A(0, 0, 1); L.tube([h + (v * math.cos(t) + UP * math.sin(t)) * .46 for t in np.linspace(0, 2 * math.pi, 21)], .045, 'plank', 'climb', seg=6, cseg=4, zone=PATCH); [L.tube([h, h + (v * math.cos(t) + UP * math.sin(t)) * .46], .022, 'plank', None, seg=5, density=.4, zone=PATCH) for t in np.arange(8) * math.pi / 4]
        [pumpkin(L, *(c + R @ A(hr.uniform(-.5, .5), .70, hr.uniform(-1.0, 1.0))), hr.uniform(.16, .26), rng, PATCH) for _ in range(5)]

    # ---------------------------------------------------------------- the silo, and the lift inside it
    sx, sz, sr = 68.0, 66.0, 3.25; n = 28; k_ = UVS['corrugated']
    for k in range(n):
        a0, a1 = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n; m = (a0 + a1) / 2; gap = abs((m - math.pi + math.pi) % (2 * math.pi) - math.pi) < .56; p0, p1 = A(sx + math.cos(a0) * sr, 0, sz + math.sin(a0) * sr), A(sx + math.cos(a1) * sr, 0, sz + math.sin(a1) * sr); L.quad(p1 + A(0, 2.95 if gap else -.2, 0), p0 - p1, (0, 11.0 - (2.95 if gap else -.2), 0), 'corrugated', 'metal', SILOYD, density=.55, split=False, uv0=(0, 0))
        if k % 7 == 3 and not gap: L.box(A(sx + math.cos(m) * (sr + .03), -.1, sz + math.sin(m) * (sr + .03)) - A(.05, 0, .05), A(sx + math.cos(m) * (sr + .03), 11, sz + math.sin(m) * (sr + .03)) + A(.05, 0, .05), 'metal_grey', None, zone=SILOYD, density=.3)
    for y in (3.0, 5.6, 8.2, 10.8): L.tube([(sx + math.cos(a) * (sr + .03), y, sz + math.sin(a) * (sr + .03)) for a in np.linspace(0, 2 * math.pi, 33)], .05, 'rust', 'climb', seg=6, cseg=4, zone=SILOYD, density=.5)
    L.lathe((sx, 11.0, sz), [(sr + .10, 0), (sr + .05, .25), (2.5, 1.3), (1.3, 2.05), (.5, 2.3), (.5, 2.6), (0, 2.65)], 'metal_grey', seg=28, surf='metal', zone=SILOYD); glow_globe(L, (sx, 13.8, sz), .16, SILOYD, RED, 7, 10, 5); L.light((sx, 14.1, sz), (.2,), 60, RED, SILOYD, 'point')
    for z0, z1 in ((64.0, 64.28), (67.72, 68.0)): L.box((65.05, 0, z0), (65.86, 2.95, z1), 'corrugated', 'metal', bevel=.01, zone=SILOYD)
    L.box((65.0, 2.72, 64.0), (65.86, 2.95, 68.0), 'steel_dark', 'metal', bevel=.01, zone=SILOYD); L.box((65.74, 2.4, 63.9), (66.05, 2.72, 68.1), 'steel_dark', 'metal', bevel=.012, zone=SILOYD); [L.box((65.75, 0, z), (66.04, 2.4, z + .3), 'steel_dark', 'metal', bevel=.012, zone=SILOYD) for z in (63.9, 67.8)]; L.emit((64.66, 3.06, 65.3), (0, 0, 1.4), (0, .24, 0), 'sign_exit', SILOYD, 2.0); L.light((64.3, 3.1, 66), (.3, 2.6), 95, (.4, 1, .6), SILOYD, dir=(-1, -.5, 0))
    lift_interior(L, sx, sz, (1, 0, 0), 2.6, LFT, (1.0, .84, .60)); L.light((68, 2.5, 66), (1.4, 1.4), 40, (1.0, .88, .70), LFT); L.mark('exit', (68, 0, 66), -math.pi / 2, size=[1.9, 2.5, 1.9], doorAxis='z', door=[65.95, 66, 3.9], doorH=2.4)
    L.tube([(61.6, .3, 70.6), (66.6, 11.6, 67.4)], .20, 'metal_grey', 'climb', seg=10, cseg=6, zone=SILOYD); L.box((61.0, 0, 70.0), (62.2, .8, 71.2), 'rust', 'metal', bevel=.03, zone=SILOYD); lamp(L, G, 61.2, 62.4, 0, SILOYD, 120, flick=True); [fx(nm, (x, G.y(x, z), z), a) for nm, x, z, a in (('propane_tank', 72.6, 61.0, .4), ('old_tyre', 62.2, 72.4, 0), ('Barrel_01', 63.8, 72.6, 0), ('Barrel_01', 64.6, 72.9, 1), ('wooden_crate_01', 72.6, 71.8, .5))]

    # ---------------------------------------------------------------- where everybody comes in, the yard and the garden
    fx('covered_car', (36.1, 0, 71.4), .12); lamp(L, G, 48.6, 74.6, 0, LANE, 130); bars(L, (39.0, 77.5), (45.0, 77.5), 2.4, LANE, gap=.2); [L.box((x - .28, -.1, 77.2), (x + .28, 2.7, 77.8), 'oldstone', 'climb', bevel=.03, zone=LANE) for x in (38.7, 45.3)]
    def board(p, n, w, key, legs=True, zone=None, pw=5):
        n = norm(A(*n)); u = A(n[2], 0, -n[0]); q = A(*p); h = w / 6; L.box(np.minimum(q - u * w / 2 - A(0, h / 2, 0) - n * .035, q + u * w / 2 + A(0, h / 2, 0)), np.maximum(q - u * w / 2 - A(0, h / 2, 0) - n * .035, q + u * w / 2 + A(0, h / 2, 0)), 'plank', 'wood', zone=zone) if abs(n[0]) < .01 or abs(n[2]) < .01 else None; L.emit(q - u * w / 2 - A(0, h / 2, 0) + n * .006, u * w, A(0, h, 0), 'sign_' + key, zone, .30)
        if legs: [L.box(A(q[0], G.y(q[0], q[2]) - .2, q[2]) + u * s * w * .36 - n * .09 - A(.045, 0, .045), q + u * s * w * .36 - n * .09 + A(.045, h / 2 + .1, .045), 'plank', 'climb', bevel=.01, zone=zone, density=.5) for s in (-1, 1)]
    board((42, 3.15, 77.35), (0, 0, -1), 5.4, 'hv_title', False, LANE); [L.box((x - .06, 2.4, 77.4), (x + .06, 3.6, 77.52), 'plank', None, zone=LANE) for x in (39.6, 44.4)]; L.light((42, 3.0, 76.2), (3.0, .3), 20, WARM, LANE, dir=(0, .4, 1))
    board((44.0, 1.5, 66.35), (0, 0, 1), 2.6, 'hv_dark', True, LANE); board((30.2, 1.45, 24.6), (0, 0, -1), 2.4, 'hv_count', True, YARD); board((60.35, 1.5, 44.0), (1, 0, 0), 2.4, 'hv_still', True, MILLYD) if False else board((59.0, 1.5, 47.0), (1, 0, 0), 2.4, 'hv_still', True, MILLYD)
    lamp(L, G, 29.4, 20.0, math.pi / 2, YARD, 120, flick=True); [fx(nm, (x, 0, z), a, s) for nm, x, z, a, s in (('wooden_barrels_01', 27.8, 7.4, 0, 1), ('wooden_crate_02', 27.6, 15.6, .3, 1), ('propane_tank', 4.0, 12.0, 1.57, 1), ('old_tyre', 9.6, 19.0, 0, 1), ('old_tyre', 9.7, 19.4, .6, 1), ('watering_can_metal_01', 62.6, 20.6, .6, 1), ('painted_wooden_bench', 64.8, 18.9, 0, 1), ('hand_truck', 24.0, 19.2, .5, 1))]
    for x, z, a in ((5.0, 21.4, .2), (4.9, 24.0, 1.4), (31.6, 9.6, .7), (31.2, 12.6, 0)):      # round bales, as tall as a tall ape
        c = A(x, G.y(x, z) + .72, z); ax = roty(a) @ A(1, 0, 0); L.tube([c - ax * .62, c + ax * .62], .74, 'hay', 'foliage', seg=24, cseg=10, caps=True, density=.8, zone=YARD)
    wx, wz = 50.6, 22.6; L.lathe((wx - .0, 0, wz + 1.2), [(.95, 0), (.95, .78), (.70, .82), (.70, .2)], 'oldstone', seg=22, surf='concrete', zone=GARDEN); [L.box((wx + s * .85 - .06, 0, wz + 1.14), (wx + s * .85 + .06, 2.2, wz + 1.26), 'plank', 'climb', bevel=.015, zone=GARDEN) for s in (-1, 1)]; L.tube([(wx - .9, 1.75, wz + 1.2), (wx + .9, 1.75, wz + 1.2)], .09, 'plank', None, seg=10, caps=True, zone=GARDEN); [L.quad((wx - 1.1, 2.1, wz + 1.2 + s * .9) if s > 0 else (wx + 1.1, 2.1, wz + 1.2 + s * .9), (2.2 * s, 0, 0), (0, .55, -s * .9), 'rooftile', None, GARDEN, density=.6, split=False) for s in (-1, 1)]; L.tube([(wx, 1.7, wz + 1.2), (wx, .5, wz + 1.2)], .014, 'rope', None, seg=5, zone=GARDEN); L.quad((wx - .7, .22, wz + 1.9), (1.4, 0, 0), (0, 0, -1.4), 'rubber', None, GARDEN, split=False)
    tree(L, G, 74.8, 20.6, 7.6, np.random.default_rng(21)); sy = G.y(74, 20); [L.tube([(73.0 + s, 4.6, 20.2), (73.0 + s, .62, 20.3)], .014, 'rope', None, seg=5, zone=GARDEN) for s in (-.26, .26)]; L.tube([(74.8, 4.5, 20.6), (72.4, 4.7, 20.1)], .09, 'bark', 'climb', seg=8, cseg=5, zone=GARDEN); L.box((72.66, .58, 20.14), (73.34, .62, 20.46), 'plank', 'wood', zone=GARDEN)
    fence(L, G, [(48.0, 25.2), (56.0, 25.2)], 1.0, GARDEN, rng=rng); fence(L, G, [(60.4, 25.2), (77, 25.2)], 1.0, GARDEN, rng=rng); [lay_ for lay_ in ()]
    for z in np.arange(8.0, 18.0, .9): L.tube([(72.2, G.y(72.2, z), z), (72.2, 1.5 + .2 * math.sin(z), z)], .018, 'plank', None, seg=5, zone=GARDEN, density=.3)
    # washing, still on the line
    for s in (72.2, 77.0): L.tube([(s, -.2, 15.0 if s < 75 else 14.0), (s, 2.3, 15.0 if s < 75 else 14.0)], .05, 'plank', 'climb', seg=7, cseg=4, zone=GARDEN)
    cable(L, A(72.2, 2.25, 15.0), A(77.0, 2.25, 14.0), .16, .008, 'rope')
    for t, w, h in ((.22, .8, 1.3), (.44, .7, 1.05), (.68, .9, 1.5)):
        p = A(72.2, 2.12, 15.0) + A(4.8, 0, -1.0) * t; u = norm(A(4.8, 0, -1.0)); n = A(u[2], 0, -u[0])
        for sg in (1, -1): L.quad(p - u * w / 2 * sg - A(0, h, 0) + n * .03 * sg + A(0, 0, 0), u * w * sg, A(0, h, 0) - n * .03 * sg, 'shroud' if 'shroud' in MATS else 'screen', None, GARDEN, density=.8, split=False)
    for x, z, sd in ((31.0, 4.6, 5), (47.6, 4.6, 8), (59.8, 36.2, 12), (76.0, 48.2, 15), (24.6, 76.4, 19)): tree(L, G, x, z, 5.4 + sd % 3, np.random.default_rng(sd))

    # ---------------------------------------------------------------- scarecrows: the ones it uses, and the ones that are only straw
    PERCH = [(35.4, 39.4, .9), (44.8, 48.6, -2.4), (28.4, 23.8, -2.6), (74.6, 23.0, -2.4), (19.6, 53.0, 2.6), (60.2, 48.4, 2.2), (23.8, 64.2, -.9), (60.4, 60.2, .8), (53.8, 28.3, 1.96)]; STRAW = [(44.8, 39.4, -.9), (35.2, 48.6, 2.4), (10.6, 24.4, 2.9), (48.2, 11.6, 1.2), (4.2, 53.0, 2.4), (76.4, 35.4, -.8), (8.4, 76.2, 2.6), (16.2, 64.0, 0.0), (72.4, 59.6, -.6), (49.0, 67.4, -.7)]
    cells = [(B0 + (i + .5) * ST, B0 + (j + .5) * ST, i, j) for i, j in dead]; rng.shuffle(cells); free = lambda x, z: all(math.hypot(x - p[0], z - p[1]) > 7.5 for p in PERCH + STRAW)
    def turn(i, j):      # they look out of the dead end they stand in
        for di, dj, a in ((1, 0, math.pi / 2), (-1, 0, -math.pi / 2), (0, 1, 0.0), (0, -1, math.pi)):
            if 0 <= i + di < N_ and 0 <= j + dj < N_ and not (V[j, max(i, i + di)] if di else H[max(j, j + dj), i]): return a
        return 0.0
    for k, (x, z, i, j) in enumerate(cells):
        if free(x, z): a = turn(i, j); (PERCH if k % 2 else STRAW).append((x - math.sin(a) * .9, z - math.cos(a) * .9, a))
    for x, z, a in PERCH: post(L, G, x, z, a, rng); L.mark('perch', (x, G.y(x, z), z), a)
    for x, z, a in STRAW: post(L, G, x, z, a, rng); L.mark('scarecrow', (x, G.y(x, z), z), a)
    print('posts', len(PERCH), 'straw', len(STRAW))

    # ---------------------------------------------------------------- what there is to do here
    for i, (x, z, a, gx, gz, ga) in enumerate(((24.9, 11.2, -math.pi / 2, 24.6, 12.6, 1.6), (61.2, 11.0, -math.pi / 2, 60.9, 9.6, 1.6), (73.2, 38.8, -math.pi / 2, 73.0, 40.2, 1.6))): L.box((x - .3, 0, z - .28), (x + .3, .5, z + .28), 'steel_dark', 'metal', bevel=.02); L.mark('socket', (x, .55, z), a, idx=i); fx('portable_generator', (gx, 0, gz), ga); cable(L, A(x, .4, z), A(gx, .3, gz), .1, .018)
    L.mark('lever', (8.0, 1.25, 45.84), math.pi, group=0); L.mark('lever', (71.9, 1.25, 36.16), 0, group=0)
    for p in ((21.8, 2.80, 9.2), (15.4, .2, 66.4), (38.0, 0, 41.6), (14.8, .05, 35.4), (76.2, 0, 45.4), (46.8, 0, 76.4 - 2), (4.4, 0, 48.6), (75.8, 0, 8.4), (72.4, 0, 72.6), (32.6, 0, 4.6), (64.2, .05, 13.0)): L.mark('item', (p[0], max(p[1], G.y(p[0], p[2])) + .05 if inside(p[0], p[2]) else p[1], p[2]), rng.uniform(0, 6))
    for k in range(12): L.mark('spawn', (38.8 + (k % 6) * 1.45 + (1.2 if k % 6 > 2 else 0), 0, 74.2 - (k // 6) * 1.7), math.pi)
    for x, z, a in ((40, 41, 0), (20, 24, 0), (70, 34.9, 0), (12, 55.6 - 3, 0)): L.mark('monster', (x, G.y(x, z), z), a)
    for (x, y, z), a in (((51.2, .78, 8.6), 1.57), ((10.6, 1.1, 36.1), 0), ((7.4, 2.8, 9.6), .4), ((67.0, .05, 42.8), .6), ((21.0, G.y(21, 75.6) + .05, 75.6), .2), ((69.2, .62, 7.0), 1.0)): L.mark('tape', (x, y, z), a)
    for i, (x, z) in enumerate(((40, 30), (30, 36), (52, 54), (26, 58), (40, 58), (56, 30), (70, 54), (10, 58), (40, 44), (14, 42))): L.mark('steam', (x, G.y(x, z) + .1, z), 0, soft=1)
    quota = {}; S_ = np.random.default_rng(18)
    for _ in range(6000):
        x, z = S_.uniform(3.2, 76.8, 2); q = P.zone(x, z)
        if not q or q == LFT or quota.get(q, 0) >= {FIELD: 9, YARD: 2, GARDEN: 2, GRAVES: 3, BARN: 2, HOUSE: 3, CHAPEL: 2, PATCH: 2}.get(q, 1) or q in OUT and G.steep()[int(z), int(x)] > .8: continue
        if q == FIELD and not (.95 < (x - B0) % ST < ST - .95 and .95 < (z - B0) % ST < ST - .95): continue
        if any((m['pos'][0] - x) ** 2 + (m['pos'][2] - z) ** 2 < 42 for m in L.markers['shard']) or any(np.hypot(*(a['pos'][[0, 2]] - (x, z))) < .8 for a in L.props if a['pos'][1] < 1.5) or q == MILL and math.hypot(x - cx, z - cz) < 1.8 or q == CHAPEL and 37 < z < 44.4 and abs(x - 11) > .8 or math.hypot(x - 42, z - 73) < 6: continue
        L.mark('shard', (x, G.y(x, z) if inside(x, z) else 0, z)); quota[q] = quota.get(q, 0) + 1
    L.mark('shard', (8.2, G.y(8.2, 49.6), 49.6)); L.mark('shard', (9.0, 3.3, 9.3)); print('amber', len(L.markers['shard']), 'props', len(L.props))

    # ---------------------------------------------------------------- dirt and light
    W = Walls(L, ('woodslat', 'oldstone', 'farmpaper', 'whitewash'), 43); rooms = (BARN, HOUSE, MILL, CHAPEL); streaks(L, W, 46, rooms)
    for _ in range(40): W.decal(str(W.rng.choice(['mold0', 'mold1', 'crack0', 'crack1'])), *(2 * [W.rng.uniform(.7, 1.15)]), None, rooms, alpha=.9, tint=(.5, .5, .38))
    for _ in range(18): W.decal(str(W.rng.choice(['hand0', 'hand1'])), .26, .26, W.rng.uniform(.4, 1.9), (BARN, HOUSE, MILL), tint=OLD)
    moon(L, d=(.40, -.66, .52), power=.95, size=.36); L.light((40, 30, 40), (6,), .0001, COLD, FIELD, 'point') if False else None
    shafts(L, [l for l in L.lights if l['zone'] in (BARN, MILL) and l['kind'] == 'rect' and l['power'] > 50 and l['dir'][1] < -.9], .8)
    M = mats_for(L)
    for m in ('barnred', 'clap', 'whitewash', 'oldstone', 'woodslat', 'corrugated', 'farmpaper', 'plaster'):
        if m in M: M[m]['grime'] = 1.5
    LITE = dict(shrub_03=300, weed_plant_02=240, dry_branches_medium_01=240, street_lamp_01=760, old_tyre=480, drawer_cabinet=1100, SchoolChair_01=650, portable_generator=1400, wooden_bookshelf_worn=1000, vintage_cabinet_01=1600, old_bed_frame=850, wheelchair_01=1900, wicker_basket_01=640, hand_truck=900, sofa_02=1400, modern_arm_chair_01=1400, GothicCabinet_01=1600, vintage_grandfather_clock_01=1400, wooden_barrels_01=900, covered_car=2600, spinning_wheel_01=1500)
    for p in L.props: p['name'] = PR.lite(p['name'], LITE[p['name']]) if p['name'] in LITE and LITE[p['name']] < PR.SPEC[p['name']][0] else p['name']
    return L, P, Z, dict(title='The Hollow Harvest', materials=M, sky=(.135, .160, .190), ground_markers=('spawn', 'monster', 'shard', 'exit'), probe_y=[.5, 2.2, 4.0], spp=28)
if __name__ == '__main__':
    L, P, Z, meta = make(); Builder(L, P, Z, None, meta).run()
