"""The Sanctuary: a park where apes were kept safe, until something got in. The place for Be the Monster: 96 by 96 metres, under a moon, with houses, tunnels, water and woods."""
from build import *
from dress import *
from outdoor import *
from dread import *
from level_pipes import catwalk
from place import tidy, stock
import paint_plants
WHT = (.90, .96, 1.0); WARM = (1.0, .78, .48); SICK = (.80, 1.0, .82); RED = (1.0, .13, .06); COLD = (.62, .84, 1.0)
LAWN, PLAZA, WOOD, HEDGE, LAKE, YARD, PIT, PLAY, GLASS, AVI, VIS, LFT, CAFE, APE, NIGHT, LAB, ROOMS, SHED, HUT, BOAT = range(1, 21)
OUT = (LAWN, PLAZA, WOOD, HEDGE, LAKE, YARD, PIT, PLAY, GLASS, AVI)
WATER = -.45

def bore(L, a, b, r, mat, zone, seg=18, floor=-.62):
    """The inside of a round tunnel along x, with a flat floor."""
    x0, x1 = a[0], b[0]; k = L.uvscale[mat]; q = np.linspace(-math.pi / 2, 1.5 * math.pi, seg + 1); Y = np.maximum(np.sin(q) * r, floor * r) + a[1] - floor * r; Z = np.cos(q) * r + a[2]; n = max(1, int((x1 - x0) / 3))
    for i in range(n):
        s, e = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n; P = [(x, y, z) for x in (s, e) for y, z in zip(Y, Z)]; N = [(0, 1, 0) if math.sin(t) * r < floor * r else (0, -math.sin(t), -math.cos(t)) for _ in (0, 1) for t in q]; U = [(x / k, t * r / k) for x in (s, e) for t in q]; I = []
        for j in range(seg): I += [j, seg + 1 + j, j + 1, j + 1, seg + 1 + j, seg + 2 + j]
        L.patch(mat, P, N, U, [(t, j / seg) for t in (0, 1) for j in range(seg + 1)], I, (e - s, 2 * math.pi * r * .8), zone, 'concrete')

def make():
    paint_plants.ensure(); L = Level('sanctuary', UVS); P = Plan(48, 48); rng = np.random.default_rng(31); hr = np.random.default_rng(77); pr = L.prop; L.lm_density = 9.0
    # ---------------------------------------------------------------- rooms, inside and out
    ind = dict(h=3.0, wall='plaster_worn', wsurf='concrete', floor='concrete_floor', fsurf='concrete', ceil='concrete_dark', trim='metal_grey', fog=.030, fogColor=(.020, .024, .026), ambience='dark', reverb='room', casing=True)
    air = dict(fog=.021, fogColor=(.040, .056, .082), ambience='night', reverb='open', out=1)
    face = {0: dict(wall='concrete', h=4.4), VIS: dict(wall='brick_cream', h=5.0, dado=(1.0, 'oldstone', 'concrete')), LFT: dict(wall='brick_cream', h=5.0, dado=(1.0, 'oldstone', 'concrete')), CAFE: dict(wall='brick_cream', h=4.2, dado=(1.0, 'oldstone', 'concrete')), APE: dict(wall='oldstone', h=7.6), NIGHT: dict(wall='brick', h=3.8), LAB: dict(wall='plaster_worn', h=3.9, dado=(1.1, 'pooltile', 'metal_grey')), ROOMS: dict(wall='plaster_worn', h=3.9, dado=(1.1, 'pooltile', 'metal_grey')), SHED: dict(wall='corrugated', h=6.0, dado=(1.0, 'concrete_rough', 'metal_grey')), HUT: dict(wall='woodslat', h=2.9), BOAT: dict(wall='woodslat', h=3.2)}
    o = dict(ind, **air, h=9.0, wall='concrete', floor=None, ceil=None, wsurf='concrete', facade=face, casing=True, trim='metal_grey')
    Z = {LAWN: dict(o, name='The Great Lawn'), PLAZA: dict(o, name='The Front Gate'), WOOD: dict(o, name='The Wood', fog=.034, fogColor=(.016, .024, .032)), HEDGE: dict(o, name='The Hedges', fog=.036, fogColor=(.016, .025, .030)), LAKE: dict(o, name='The Lake', fog=.026, fogColor=(.022, .034, .048)), YARD: dict(o, name='The Yard'), PIT: dict(o, name='The Pit', fog=.032), PLAY: dict(o, name='The Playground'), GLASS: dict(o, name='The Glasshouse', fog=.030, fogColor=(.018, .032, .030)), AVI: dict(o, name='The Aviary'),
         VIS: dict(ind, name='Visitor Centre', h=4.6, wall='plaster_warm', dado=(1.15, 'plank', 'paint_brown'), floor='terrazzo', fsurf='tile', ceil='plaster', trim='paint_brown', reverb='hall'), LFT: dict(ind, name='The Lift', h=2.6, wall='metal_cream', wsurf='metal', floor='grate', fsurf='metal', ceil='metal_cream', base=None),
         CAFE: dict(ind, name='The Café', h=3.4, wall='plaster_worn', dado=(1.1, 'pooltile_aqua', 'metal_cream'), floor='linoleum', fsurf='tile', ceil='ceiltile_d'), APE: dict(ind, name='The Ape House', h=7.0, wall='brick', wsurf='concrete', floor='concrete_floor', ceil='concrete_dark', reverb='hall', fog=.028, fogColor=(.024, .024, .020)),
         NIGHT: dict(ind, name='Night Quarters', h=3.0, wall='pooltile', wsurf='tile', floor='poolfloor', fsurf='wet', fog=.05, fogColor=(.018, .022, .020), reverb='metal', ambience='drip'), LAB: dict(ind, name='The Clinic', h=3.1, wall='plaster_worn', dado=(1.25, 'metal_green', 'metal_grey'), floor='linoleum', fsurf='tile', ceil='ceiltile_d', ambience='hum'), ROOMS: dict(ind, name='The Clinic', h=3.1, wall='pooltile', wsurf='tile', floor='poolfloor', fsurf='tile', ceil='ceiltile_d', ambience='hum'),
         SHED: dict(ind, name='The Workshop', h=5.6, wall='corrugated', wsurf='metal', dado=(1.0, 'concrete_rough', 'metal_grey'), reverb='metal', ambience='machine'), HUT: dict(ind, name='The Keeper\u2019s Hut', h=2.6, wall='woodslat', wsurf='wood', floor='plank', fsurf='wood', ceil='plank', trim='paint_brown'), BOAT: dict(ind, name='The Boathouse', h=2.9, wall='woodslat', wsurf='wood', floor='plank', fsurf='wood', ceil='plank', trim='paint_brown', ambience='drip')}
    L.zdefs = Z; P.z[1:47, 1:47] = LAWN
    for z, (x0, z0, x1, z1) in ((PLAZA, (15, 29, 47, 47)), (WOOD, (1, 27, 15, 38)), (HEDGE, (1, 38, 17, 47)), (LAKE, (32, 12, 47, 30)), (YARD, (1, 13, 14, 27)), (PIT, (1, 1, 14, 13)), (PLAY, (38, 37, 47, 47)), (GLASS, (34, 31, 46, 37)), (AVI, (23, 13, 33, 23))): P.z[z0:z1, x0:x1] = z
    for z, r in ((APE, (16, 2, 32, 12)), (NIGHT, (32, 2, 36, 12)), (ROOMS, (36, 1, 47, 12)), (SHED, (1, 16, 9, 26)), (HUT, (4, 31, 8, 35)), (BOAT, (33, 24, 37, 28)), (VIS, (18, 37, 30, 46)), (CAFE, (30, 42, 38, 47)), (LFT, (30, 39, 32, 41))): P.room(*r, z)
    P.z[6, 36:47] = LAB; P.z[1:12, 41] = LAB
    D = P.wall
    for x in (36, 37, 38, 39, 40, 42, 43, 44, 45, 46): D(x, 6, x + 1, 6); D(x, 7, x + 1, 7)
    for z in (1, 2, 3, 4, 5, 7, 8, 9, 10, 11): D(41, z, 41, z + 1); D(42, z, 42, z + 1)
    gates = []
    def way(x0, z0, x1, z1, style='door', kind='wide'):
        """An opening; style says what closes it: a door people can shut, boards only a monster gets through, or nothing."""
        D(x0, z0, x1, z1, kind); c = ((x0 + x1), 0, (z0 + z1)); yaw = math.pi / 2 if x0 == x1 else 0
        if style: gates.append((c, yaw, style, 1.72 if kind == 'wide' else 1.3, 2.5 if kind == 'wide' else 2.25))
    way(39, 6, 40, 6); way(38, 7, 39, 7); way(44, 6, 45, 6); way(43, 7, 44, 7); way(41, 3, 41, 4, 'boards'); way(42, 9, 42, 10, None); way(41, 9, 41, 10, None); way(41, 12, 42, 12); way(36, 6, 36, 7)      # clinic
    way(32, 4, 32, 5); way(32, 9, 32, 10, 'boards'); way(16, 6, 16, 7); way(22, 12, 23, 12, None); way(23, 12, 24, 12); way(24, 12, 25, 12, None); way(28, 12, 29, 12, 'boards')      # ape house
    way(4, 26, 5, 26); way(6, 16, 7, 16, 'boards'); way(6, 31, 7, 31); way(8, 33, 8, 34, 'boards'); way(4, 33, 4, 34, None, 'window'); way(33, 25, 33, 26); way(34, 28, 35, 28, 'boards')      # shed, hut, boathouse
    way(20, 37, 21, 37, None, 'window'); way(22, 37, 23, 37); way(25, 37, 26, 37); way(27, 37, 28, 37, None, 'window'); way(18, 40, 18, 41); way(18, 43, 18, 44, None, 'window'); way(30, 43, 30, 44); way(24, 46, 25, 46, 'boards'); way(35, 42, 36, 42); way(32, 42, 33, 42, None, 'window'); way(38, 44, 38, 45, 'boards')      # visitor centre, café
    for z in (39, 40): D(30, z, 30, z + 1, None)
    for z in (19, 20, 21): D(9, z, 9, z + 1, None)
    for z in (25, 26): D(37, z, 37, z + 1, None)
    P.build(L, Z, t=.30)
    inside = lambda x, z: (lambda i: i if i in OUT else 0)(P.zone(x, z))

    # ---------------------------------------------------------------- the ground
    G = Ground(96, 96); X, Y = G.X, G.Z; G.H = fbm(X, Y, 3, 26) * .55; wood = step(33, 27, X) * step(53, 58, Y) * step(78, 73, Y); G.H += wood * (.7 + .8 * fbm(X, Y, 9, 13)); G.H += .55 * np.exp(-(((X - 86) / 7) ** 2 + ((Y - 90) / 5) ** 2))
    # the pit: a sunken ape enclosure with rock walls, and one ramp out of it
    e = np.minimum.reduce([X - 4.0, 25.4 - X, Y - 4.0, 22.6 - Y]) + fbm(X, Y, 21, 8) * 1.5; G.H = G.H * (1 - step(-3, 1, e)) + (-2.9 + .25 * fbm(X, Y, 22, 6)) * step(-.1, 1.1, e)
    d, _ = G.line([(24.5, 27.5), (21.0, 24.0), (15.5, 16.5)]); t = np.clip(((X - 24.5) * (15.5 - 24.5) + (Y - 27.5) * (16.5 - 27.5)) / (81 + 121), 0, 1); k = step(2.6, 1.5, d); G.H = G.H * (1 - k) + (-2.85 * step(.08, .92, t)) * k
    # the lake, with an island
    r = np.hypot((X - 80.5) / 12.0, (Y - 41.5) / 13.6) + fbm(X, Y, 31, 11) * .10; G.H = G.H * step(.92, 1.25, r) + (-.45 - 2.1 * step(1.0, .62, r)) * (1 - step(.92, 1.25, r)) + 0; isl = np.hypot(X - 82, Y - 40) + fbm(X, Y, 33, 5) * .6; k = step(5.6, 2.2, isl); G.H = G.H * (1 - k) + (.55 + .1 * fbm(X, Y, 35, 4)) * k
    for a in ((30, 2, 74, 26), (70, 0, 96, 26), (0, 30, 20, 54), (6, 60, 18, 72), (34, 58, 78, 96), (66, 60, 94, 76), (28.5, 38.5, 47.5, 49.5)): G.flat(*a, 0, 4.0)
    G.flat(64.5, 47, 72.5, 57.5, 0, 2.0); G.flat(46, 26, 66, 46, 0, 5); G.flat(78, 76, 93, 86, 0, 3)
    ways = [G.path(p, w) for p, w in (([(48, 62), (50, 55), (53, 50), (50, 40), (47.4, 32), (47, 25)], 3.2), ([(40, 60), (31, 56), (27, 51), (25, 44), (20, 40)], 2.8), ([(47, 28), (57, 25.6), (68, 26.6), (78, 26.4), (83, 25)], 2.4), ([(58, 60), (64, 57.6), (63, 51), (65, 50)], 2.2), ([(62, 59.6), (72, 59.4), (84, 60), (92.6, 60)], 2.4), ([(32, 58), (24, 57.6), (13, 57.6), (13, 61)], 2.0), ([(18, 67), (23, 70), (22, 75), (18, 78)], 1.8), ([(34, 62), (33.6, 74), (33.6, 82), (35.6, 81)], 2.2), ([(31, 13), (28, 20), (27, 27), (25, 31)], 2.4), ([(77.5, 80), (81, 79), (86, 82)], 2.0))]
    shore = step(-.18, -.42, G.H) * (r < 1.4); G.paint(1, np.maximum(shore, step(6.5, 3, isl) * .6 * (G.H < .3))); G.paint(1, np.clip(step(.15, .75, fbm(X, Y, 41, 9)) * .8, 0, 1) * (G.W.sum(-1) < .3)); G.paint(1, step(2.2, .2, G.rect(4, 32, 30, 54)) * step(-.5, .3, fbm(X, Y, 43, 7)) * .8)
    G.paint(1, wood * step(-.2, .5, fbm(X, Y, 45, 8)) * .75); G.paint(2, step(.75, 1.25, G.steep())); G.paint(1, step(0, 1, e) * step(1.0, .5, G.steep()) * .85)
    paved = lambda x, z: 34.8 < x < 61.6 and 58.4 < z < 74 or 62 < x < 76 and 75 < z < 84
    G.mesh(L, lambda x, z: 0 if paved(x, z) and P.zone(x, z) == PLAZA else inside(x, z), skip=lambda x, z: 30.6 < x < 45.4 and 42.0 < z < 46.0)
    for q in OUT: Z[q]['ground'] = G.y; Z[q]['deep'] = -.75
    dry = lambda x, z, w=.25: inside(x, z) and G.W[int(round(z)), int(round(x))][0] < w and not paved(x, z) and G.y(x, z) > -.30
    for x0, z0, x1, z1 in ((35, 58, 62, 74), (62, 75, 76, 84)):      # setts in front of the visitor centre and on the café terrace
        for x in range(x0, x1, 8):
            for z in range(z0, z1, 8): L.quad((x, 0, min(z + 8, z1)), (min(8, x1 - x), 0, 0), (0, 0, -min(8, z1 - z)), 'cobble', 'concrete', PLAZA, density=.9)
        for a, b in (((x0, z0), (x1, z0)), ((x0, z0), (x0, z1)), ((x1, z0), (x1, z1))): L.box((min(a[0], b[0]) - .12, -.2, min(a[1], b[1]) - .12), (max(a[0], b[0]) + .12, .05, max(a[1], b[1]) + .12), 'concrete', 'concrete', bevel=.03, zone=PLAZA, density=.5)

    # nothing and nobody goes over the outer wall, however hard it is thrown: from the coping up there is a wall that cannot be seen
    e0, e1 = 2.26, 93.74
    for a, b in (((e0, e0), (e1, e0)), ((e1, e0), (e1, e1)), ((e1, e1), (e0, e1)), ((e0, e1), (e0, e0))): L.collide([(a[0], 4.3, a[1]), (b[0], 4.3, b[1]), (b[0], 60, b[1]), (a[0], 60, a[1])], [0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2], 'default', False)

    # ---------------------------------------------------------------- roofs, walls, wire
    roof(L, P, Z, (APE,), 7.55, LAWN, 'asphalt', .4, 'oldstone'); roof(L, P, Z, (NIGHT,), 3.75, LAWN, 'asphalt', .28, 'concrete'); roof(L, P, Z, (LAB, ROOMS), 3.85, LAWN, 'asphalt', .28, 'metal_grey'); roof(L, P, Z, (LFT, CAFE), 4.2, PLAZA, 'asphalt', .30, 'concrete'); roof(L, P, Z, (LFT,), 4.95, PLAZA, 'asphalt', .2, 'concrete')
    gable(L, 36, 74, 60, 92, 5.0, 3.6, PLAZA, .7, 'rooftile', 'brick_cream', 'x'); gable(L, 2, 32, 18, 52, 6.0, 2.0, YARD, .4, 'corrugated', 'corrugated', 'z', 'metal'); gable(L, 8, 62, 16, 70, 2.9, 1.9, WOOD, .5, 'rooftile', 'woodslat', 'x'); gable(L, 66, 48, 74, 56, 3.2, 2.1, LAKE, .5, 'rooftile', 'woodslat', 'x')
    big_door(L, 'x', 18.0, 38.0, 44.0, 3.6, 5.6, 'corrugated', SHED, (YARD, 1), fh=6.0); big_door(L, 'x', 74.0, 50.0, 54.0, 2.4, 2.9, 'woodslat', BOAT, (LAKE, 1), frame='plank', fh=3.2)
    for a, b in (((2, 2), (94, 2)), ((94, 2), (94, 94)), ((94, 94), (2, 94)), ((2, 94), (2, 2))):      # the outer wall: coping, posts leaning in, three strands of wire
        a, b = A(a[0], 4.4, a[1]), A(b[0], 4.4, b[1]); u = norm(b - a); n = np.cross(A(0, 1, 0), u) * -1; l = np.linalg.norm(b - a); c = [a - u * .3 - n * .30, b + u * .3 + n * .24]; L.box(np.minimum(*c), np.maximum(*c) + A(0, .16, 0), 'concrete', 'concrete', bevel=.03, zone=LAWN, density=.4)
        P0 = [a + u * t + n * .1 + A(0, .12, 0) for t in np.arange(0, l + .1, 4.0)]; tips = [p + A(0, .62, 0) + n * .42 for p in P0]
        for p, q in zip(P0, tips): L.tube([p, q], .028, 'rust', None, seg=5, density=.3, zone=LAWN)
        for f in (.35, .68, 1.0): Q = [p + (q - p) * f for p, q in zip(P0, tips)]; [cable(L, Q[i], Q[i + 1], .10, .008, 'steel_dark', 3) for i in range(len(Q) - 1)]
    for x in np.arange(6, 92, 8.0): L.box((x - .3, 0, 93.6), (x + .3, 4.4, 93.9), 'concrete', 'concrete', bevel=.04, zone=PLAZA, density=.4) if P.zone(x, 93.2) in OUT else None; L.box((x - .3, 0, 2.1), (x + .3, 4.4, 2.4), 'concrete', 'concrete', bevel=.04, zone=PIT, density=.4) if P.zone(x, 2.8) in OUT else None
    for z in np.arange(6, 92, 8.0): [L.box((min(x, x + s * .28), -.6, z - .3), (max(x, x + s * .28), 4.4, z + .3), 'concrete', 'concrete', bevel=.04, zone=LAWN, density=.4) for x, s, q in ((2.12, 1, 2.8), (93.88, -1, 93.2)) if P.zone(q, z) in OUT]

    # ---------------------------------------------------------------- the great lawn: the hill with a drain through it
    f = lambda z: 3.3 * float(step(6.4, 2.0, abs(z - 44))); g = np.arange(37.0, 51.01, 1.0); xs = np.arange(30.5, 45.51, 1.0); bump = lambda x, z: f(z) + .16 * float(fbm(x, z, 51, 6)) * float(step(6.4, 3.5, abs(z - 44)))
    Q = np.array([[(x, bump(x, z) - (.02 if abs(z - 44) < 6.4 else .3), z) for x in xs] for z in g]); gz, gx = np.gradient(Q[..., 1]); Nn = np.stack([-gx, np.ones_like(gx), -gz], -1); Nn /= np.linalg.norm(Nn, axis=-1, keepdims=True); nx, nz = len(xs), len(g); I = [v for j in range(nz - 1) for i in range(nx - 1) for v in (j * nx + i, (j + 1) * nx + i + 1, j * nx + i + 1, j * nx + i, (j + 1) * nx + i, (j + 1) * nx + i + 1)]
    q = Q.reshape(-1, 3); L.patches.append(Patch('ground', q, Nn.reshape(-1, 3), np.stack([q[:, 0] / 2.6, -q[:, 2] / 2.6], 1), np.stack([(q[:, 0] - 30.5) / 15, (q[:, 2] - 37) / 14], 1), I, (15 * .7, 17 * .7), LAWN, np.c_[np.zeros(len(q)), .35 + .35 * fbm(q[:, 0], q[:, 2], 52, 5), np.zeros((len(q), 2))].clip(0, 1))); L.collide(q, I, 'foliage')
    bore(L, (30.4, 0, 44), (45.6, 0, 44), 1.32, 'concrete_dark', LAWN)
    for x, s in ((30.5, -1), (45.5, 1)):
        for z in np.arange(38.0, 50.0, .8):      # stepped wing walls, and the arch over the mouth
            h = bump(38, z + .4) + .34; mid = 42.6 < z + .4 < 45.4; L.box((x - .22, -.4 if not mid else 2.16, z), (x + .22, h, z + .805), 'oldstone', 'concrete', bevel=.02, zone=LAWN, density=.8) if h > .4 else None
        L.tube([(x + s * .16, .82 + math.sin(a) * 1.36, 44 + math.cos(a) * 1.36) for a in np.linspace(-.62, math.pi + .62, 17)], .13, 'concrete', 'concrete', seg=8, cseg=5, density=.6, zone=LAWN)
        for sd in (-1, 1): L.box((x - .2, -.3, 44 + sd * 1.36 - .12), (x + .2, 2.2, 44 + sd * 1.62), 'oldstone', 'concrete', zone=LAWN, density=.7)
    hang_ = lambda x, z, y, yaw, s=1.0: (pr('ivy_hang', (x, y, z), yaw, s), L.props[-1].update(fixed=True))
    for z in (42.2, 43.3, 44.6, 45.6): hang_(30.24, z, 3.3, -math.pi / 2, rng.uniform(.8, 1.3)); hang_(45.76, z, 3.4, math.pi / 2, rng.uniform(.8, 1.3))
    L.light((38, 2.0, 44), (.3, .3), 26, SODIUM, LAWN); L.emit((37.85, 2.02, 43.85), (.3, 0, 0), (0, 0, .3), 'plain', LAWN, 3, SODIUM)
    # what is left of the climbing frame, big enough to fight on
    for x, z, h in ((35.0, 32.5, 5.2), (40.6, 32.5, 6.4), (35.0, 37.0, 4.0), (40.6, 36.6, 5.2)): y = G.y(x, z); L.tube([(x, y - .4, z), (x + rng.uniform(-.2, .2), y + h, z + rng.uniform(-.2, .2))], .15, 'bark', 'climb', seg=10, cseg=6, caps=True, zone=LAWN)
    for a, b, y in (((35, 32.5), (40.6, 32.5), 3.6), ((35, 32.5), (35, 37), 3.0), ((40.6, 32.5), (40.6, 36.6), 4.4), ((35, 37), (40.6, 36.6), 2.2), ((35, 37), (40.6, 32.5), 4.6 if False else 3.9)): L.tube([(a[0], y, a[1]), (b[0], y + .3, b[1])], .075, 'bark', 'climb', seg=8, cseg=5, zone=LAWN)
    planks(L, (35.3, 34.6), (40.4, 34.6), 1.5, 3.2, LAWN, rng=rng); [cable(L, (35 + i * 1.8, 3.7 + (.3 * i / 3), 32.5), (35 + i * 1.8 + .4, 2.4, 36.8), .5, .024, 'bark') for i in range(4)]
    for x, z, y in ((36.8, 32.5, 3.7), (38.8, 36.7, 2.35)): L.tube([(x, y, z), (x, y - 1.5, z)], .02, 'bark', 'climb', seg=5, cseg=4, zone=LAWN); L.props.append(dict(name='old_tyre', pos=A(x, y - 1.75, z), M=rotx(math.pi / 2) * 1.2, col='mesh', surf='climb', tint=(1, 1, 1), fixed=True))

    # ---------------------------------------------------------------- trees
    T = np.random.default_rng(12); spots = []
    for x, z, h in ((56, 36.4, 8.4), (82, 40, 8.6), (31, 30.4, 9.4), (59.4, 50.4, 9.0), (44.4, 54.6, 8.0), (66.4, 33.0, 7.4), (24.8, 65.8, 9.8), (6.0, 73.4, 8.8), (79, 90.4, 8.4), (13.4, 12.2, 6.6), (91, 57.4, 8.2)): tree(L, G, x, z, h, T, limbs=7, lean=.06); spots.append((x, z))
    n = 0
    for _ in range(900):      # the wood
        x, z = T.uniform(4, 30), T.uniform(56, 75.4)
        if n >= 21 or not dry(x, z, .12) or any((x - a) ** 2 + (z - b) ** 2 < 9.6 for a, b in spots) or 6.6 < x < 17.6 and 60.4 < z < 71.6: continue
        tree(L, G, x, z, T.uniform(5.6, 9.2), T, r=T.uniform(.12, .22), limbs=int(T.integers(3, 6)), fork=.52, spread=.42, lean=.05); spots.append((x, z)); n += 1
    for x, z in ((28.6, 41.0), (33.4, 52.4), (62.8, 44.4), (63.6, 29.6), (92.2, 27.6), (92.4, 44), (70.4, 29.4), (77, 57.4), (3.4, 28.4), (33.2, 90.2), (64.4, 61.6), (91.8, 78.4)): tree(L, G, x, z, T.uniform(4.6, 7), T, limbs=4, fork=.4, spread=.5); spots.append((x, z))

    # ---------------------------------------------------------------- rocks, roots, grass
    fx = lambda n, p, yaw=0.0, s=1.0, R=None, **k: (pr(n, p, yaw, s, R=R, **k), L.props[-1].update(fixed=True))
    for n, x, z, a, s, dy in (('rock_face_01', 3.7, 12, math.pi / 2, 1.0, -.7), ('rock_face_02', 12, 3.9, 0, 1.5, -.5), ('rock_face_01', 24.6, 9.8, -math.pi / 2, .95, -.6), ('rock_face_02', 20.6, 4.2, .1, 1.4, -.4), ('rock_face_02', 6.0, 22.8, math.pi, 1.3, -.3), ('rock_face_02', 25, 17.4, -1.4, 1.2, -.3), ('namaqualand_boulder_04', 9.6, 17.4, .6, .9, -.2), ('namaqualand_boulder_04', 18.6, 9.4, 2.2, 1.2, -.3), ('moss_rock1', 7.4, 8.0, .3, 1.0, 0), ('moss_rock2', 13.0, 19.2, 1.2, .9, 0)): fx(n, (x, -2.9 + dy + .35, z), a, s)
    for n, x, z, s in (('namaqualand_boulder_04', 27.2, 34.6, .9), ('moss_rock1', 52.2, 45.6, .9), ('moss_rock2', 69.4, 35.6, 1.1), ('moss_rock3', 73.6, 28.8, 1.0), ('moss_rock1', 91.2, 33.4, 1.2), ('namaqualand_boulder_04', 90.4, 50.6, 1.0), ('moss_rock3', 85.4, 37.4, .8), ('moss_rock2', 79.2, 43.0, .8), ('moss_rock2', 8.4, 58.6, 1.0), ('moss_rock3', 27.6, 61.6, 1.0), ('moss_rock1', 20.4, 73.0, .9), ('namaqualand_boulder_04', 3.6, 60.6, .8), ('moss_rock3', 34.2, 28.6, .9)): fx(n, (x, G.y(x, z) - .1 * s, z), rng.uniform(0, 6), s)
    for x, z, a, s in ((26.4, 72.4, .4, 1.6), (5.4, 67.6, 1.9, 1.5), (87.8, 30.0, 2.6, 1.7), (16.4, 9.4, 1.0, 1.8)): fx('dead_tree_trunk', (x, G.y(x, z) + .02, z), a, s)
    for x, z in ((21.6, 61.0), (10.6, 74.4), (30.4, 47.4), (89.2, 44.6), (66.6, 44.4)): fx('tree_stump_01', (x, G.y(x, z) + .10, z), rng.uniform(0, 6), rng.uniform(.8, 1.1))
    fx('root_cluster_01', (28.2, G.y(28.2, 68.4) - .15, 68.4), 1.2, .8); fx('root_cluster_01', (76.6, G.y(76.6, 30.6) - .3, 30.6), .2, .8)
    B = [(x, z) for x, z in spots]; near = lambda x, z: 27 < x < 36 or 44 < z < 60
    scatter(L, G, ('grass_tuft',), 430, lambda x, z: dry(x, z, .3) and P.zone(x, z) not in (HEDGE,) and G.W[int(z), int(x)][2] < .4 and not (30 < x < 46 and 37 < z < 51), rng, (.75, 1.6), .02)
    scatter(L, G, ('reed_clump',), 64, lambda x, z: inside(x, z) == LAKE and -.95 < G.y(x, z) < -.22, rng, (.8, 1.35), .02, .75); scatter(L, G, ('shrub_03', 'weed_plant_02', 'fern_far'), 90, lambda x, z: dry(x, z, .3) and P.zone(x, z) not in (HEDGE,), rng, (2.0, 3.2), .0, 1.2); scatter(L, G, ('dry_branches_medium_01',), 40, lambda x, z: dry(x, z, .5) and P.zone(x, z) in (WOOD, LAWN, LAKE, PIT), rng, (1.0, 1.8), .0, 2.0)
    for x, z in ((12, 7.4), (6.4, 14.6), (21.4, 13.6), (17.6, 20.0), (9.0, 21.0), (23.2, 6.6)): fx('grass_tuft', (x, G.y(x, z) - .02, z), rng.uniform(0, 6), 1.5)

    # ---------------------------------------------------------------- the pit: poles, a platform, a visitors' bridge over the top
    planks(L, (27.4, 8.6), (13.6, 8.6), 1.7, .35, PIT, rng=rng, posts=1, G=G, rail=True); planks(L, (13.6, 7.8), (13.6, 11.0), 2.4, .35, PIT, rng=rng, G=G, rail=False)
    for x, z, h in ((8.0, 12.0, 4.4), (11.0, 15.0, 5.2), (16.0, 13.0, 4.8)): L.tube([(x, -3.2, z), (x + .2, -2.9 + h, z)], .13, 'bark', 'climb', seg=9, cseg=6, caps=True, zone=PIT)
    for a, b in (((8.2, 1.2, 12), (11.2, 1.8, 15)), ((11.2, 1.6, 15), (16.2, 1.5, 13)), ((8.2, .2, 12), (16.2, .2, 13))): cable(L, a, b, .8, .035, 'bark'); L.tube([a, ((a[0] + b[0]) / 2, min(a[1], b[1]) - .75, (a[2] + b[2]) / 2), b], .03, 'bark', 'climb', seg=5, cseg=4, zone=PIT, density=.2)
    fence(L, G, [(27.0, 3.0), (26.8, 7.4)], 1.1, PIT, rng=rng); fence(L, G, [(26.8, 9.8), (26.6, 24.6)], 1.1, PIT, rng=rng, missing=.25); fence(L, G, [(19.0, 24.6), (3.0, 24.8)], 1.1, PIT, rng=rng, missing=.2)
    lamp(L, G, 27.6, 25.2, 0, YARD, 130); L.light((13.6, -.2, 9.4), (.3, .3), 30, SODIUM, PIT)

    # ---------------------------------------------------------------- the yard and the workshop
    for x, z, a, m in ((23.0, 32.0, 0, 'rust_paint'), (24.6, 48.4, math.pi / 2, 'metal_blue')):      # freight containers, one of them open at both ends
        R = roty(a); W3, H3, D3 = 6.0, 2.5, 2.4; open_ = m == 'metal_blue'
        def cb(lo, hi, mat, s='metal', bev=.0): c = A(x, 0, z); lo, hi = A(*lo), A(*hi); L.box(c + lo, c + hi, mat, s, R=R, at=c, bevel=bev, density=.6, zone=YARD)
        for sd in (-1, 1):
            cb((-W3 / 2, .12, sd * D3 / 2 - .04), (W3 / 2, H3, sd * D3 / 2 + .04), m)
            for k in range(20): cb((-W3 / 2 + .15 + k * .3, .2, sd * (D3 / 2 + .04) - .03), (-W3 / 2 + .30 + k * .3, H3 - .1, sd * (D3 / 2 + .04) + .03), m, None)
        cb((-W3 / 2, H3 - .06, -D3 / 2), (W3 / 2, H3 + .04, D3 / 2), m); cb((-W3 / 2, .08, -D3 / 2), (W3 / 2, .16, D3 / 2), 'plank', 'wood'); [cb((sx * W3 / 2 - .07, .05, sz * D3 / 2 - .07), (sx * W3 / 2 + .07, H3 + .06, sz * D3 / 2 + .07), 'metal_grey', None, .01) for sx in (-1, 1) for sz in (-1, 1)]
        if not open_: cb((-W3 / 2 - .04, .1, -D3 / 2), (-W3 / 2 + .04, H3, D3 / 2), m); cb((W3 / 2 - .04, .1, -D3 / 2), (W3 / 2 + .04, H3, D3 / 2), m)
        else: L.light(tuple(A(x, 2.2, z)), (.3, .3), 16, SODIUM, YARD)
    fx('covered_car', (24.4, 0, 41.6), .3); [fx(n, (x, G.y(x, z), z), a) for n, x, z, a in (('concrete_road_barrier_02', 21.0, 30.0, .2), ('concrete_road_barrier_02', 23.0, 29.8, -.1), ('old_tyre', 19.6, 36.4, 0), ('portable_generator', 19.4, 33.6, 1.4), ('Barrel_01', 19.2, 47.4, 0), ('barrel_03', 19.0, 48.2, 1), ('Barrel_01', 19.8, 48.1, 2), ('wooden_crate_01', 22.0, 53.0, .4), ('hand_truck', 19.0, 45.6, .4), ('trashbag', 20.2, 52.6, 0), ('trashbag', 21.0, 52.9, 1))]
    lamp(L, G, 27.8, 45.4, 0, YARD, 130); lamp(L, G, 20.2, 28.6, 0, YARD, 120, flick=True)
    for x, z, on in ((6, 36, 1), (14, 36, 0), (6, 42, 0), (13.4, 42, 1), (6, 48, 1), (13.4, 48.4, 1)):
        L.tube([(x, 5.6, z), (x, 4.5, z)], .012, 'steel_dark', None, seg=5); L.lathe((x, 4.1, z), [(.36, 0), (.33, .08), (.14, .30), (.09, .42), (0, .44)], 'metal_green', seg=16); L.emit((x - .15, 4.12, z - .15), (.3, 0, 0), (0, 0, .3), 'plain', SHED, 5 if on else .02, WARM)
        if on: L.light((x, 4.08, z), (.5, .5), 120, WARM, SHED)
    catwalk(L, 2.3, 32.4, 4.4, 51.4, 3.0, 'e', 0); shaft_ladder(L, (4.55, 0, 49.6), 3.4, (1, 0, 0), mat='metal_red'); [L.tube([(4.35, 0, z), (4.35, 3.0, z)], .06, 'metal_red', 'climb', seg=8, cseg=5) for z in (34, 40, 46)]
    for n, p, a in (('metal_tool_chest', (17.2, 0, 33.4), -math.pi / 2), ('drill_press_01', (16.9, 0, 35.2), -math.pi / 2), ('tool_cart', (10.6, 0, 40.4), .4), ('portable_welding_cart', (8.4, 0, 37.2), 1.0), ('steel_frame_shelves_03', (17.4, 0, 47.4), -math.pi / 2), ('steel_frame_shelves_03', (17.4, 0, 49.6), -math.pi / 2), ('industrial_storage_cart', (9.6, 0, 46.8), 1.2), ('old_military_compressor', (3.6, 0, 37.4), math.pi / 2), ('old_tyre', (3.2, 0, 34.0), 0), ('old_tyre', (3.2, .22, 34.0), .6), ('old_tyre', (3.2, .44, 34.1), .2), ('utility_box_02', (17.5, 0, 36.6), -math.pi / 2), ('power_box_01', (17.72, 1.3, 45.6), -math.pi / 2), ('metal_jerrycan', (16.6, 0, 46.2), .3), ('wooden_crate_02', (6.2, 0, 50.9), .1), ('wooden_crate_01', (7.3, 0, 50.9), .3), ('wooden_crate_02', (6.7, .80, 50.9), .2), ('propane_tank', (3.2, 0, 39.6), 0), ('barrel_stove', (15.9, 0, 50.7), 0)): pr(n, p, a)
    L.box((11.2, .82, 42.6), (14.2, .90, 43.9), 'woodslat', 'wood', bevel=.02); [L.box((x - .05, 0, z - .05), (x + .05, .82, z + .05), 'steel_dark', 'metal') for x in (11.35, 14.05) for z in (42.75, 43.75)]; pr('metal_toolbox', (11.8, .90, 43.2), .3); pr('crowbar_01', (13.0, .915, 43.2), .7, R=roty(.7) @ rotx(math.pi / 2)); pr('vintage_oil_lamp', (13.8, .90, 43.5), 0)
    for x, z, l in ((8.6, 34.6, 2.6), (9.4, 34.9, 3.2), (12.0, 48.0, 2.8), (11.0, 47.4, 2.2), (15.2, 40.0, 2.4)): chain(L, x, z, 5.6, l)
    for z in (36, 42, 48): L.tube([(2.2, 5.35, z), (17.8, 5.35, z)], .06, 'rust', 'climb', seg=8, cseg=6)

    # ---------------------------------------------------------------- the ape house
    for x, on in ((36, 1), (44, 1), (52, 1), (60, 1)):      # skylights: the moon gets in where the glass used to be
        for z in (8.0, 20.0): L.box((x - 1.3, 6.86, z - 1.3), (x + 1.3, 7.0, z + 1.3), 'metal_grey', skip='y-', density=.4); L.emit((x - 1.2, 6.855, z - 1.2), (2.4, 0, 0), (0, 0, 2.4), 'plain', APE, .55, MOONLIGHT); L.light((x, 6.8, z), (2.4, 2.4), 74, MOONLIGHT, APE); [L.box((x - 1.25, 6.82, z + d - .03), (x + 1.25, 6.88, z + d + .03), 'steel_dark', density=.3) for d in (-.6, 0, .6)]
    for z in (6, 11, 16, 21): L.tube([(48, 7, z), (48, 4.7, z)], .012, 'steel_dark', None, seg=5); L.lathe((48, 4.3, z), [(.34, 0), (.31, .08), (.13, .28), (.08, .40), (0, .42)], 'metal_cream', seg=16); on = z != 11; L.emit((47.86, 4.32, z - .14), (.28, 0, 0), (0, 0, .28), 'plain', APE, 5 if on else .02, WARM); L.light((48, 4.26, z), (.5, .5), 95, WARM, APE) if on else None
    for x, sg in ((43.0, -1), (53.0, 1)):
        L.box((x - .14, 0, 4.2), (x + .14, .55, 23.8), 'brick', 'concrete', bevel=.02); [L.box((x - .2, 0, z - .2), (x + .2, 7.0, z + .2), 'brick', 'concrete', bevel=.03) for z in (4.4, 10.4, 17.2, 23.6)]
        bars(L, (x, 4.6), (x, 7.4), 3.4, APE, y=.55); bars(L, (x, 9.0), (x, 10.2), 3.4, APE, y=.55); bars(L, (x, 10.6), (x, 17.0), 3.4, APE, y=.55) if sg < 0 else (bars(L, (x, 10.6), (x, 12.6), 3.4, APE, y=.55), bars(L, (x, 14.6), (x, 17.0), 3.4, APE, y=.55)); bars(L, (x, 17.4), (x, 20.0), 3.4, APE, y=.55); bars(L, (x, 21.8), (x, 23.4), 3.4, APE, y=.55)
        L.box((x - .16, 3.95, 4.2), (x + .16, 4.2, 23.8), 'metal_grey', 'metal', bevel=.02)
    bars(L, (32.2, 14), (42.8, 14), 4.0, APE, every=1, gap=.2); bars(L, (57.0, 14), (63.8, 14), 4.0, APE, gap=.2)
    for sg, x in ((-1, 45.0), (1, 51.0)): L.tube([(x, .92, 5.0), (x, .92, 23.0)], .035, 'brass', 'climb', seg=8, cseg=5); [L.tube([(x, 0, z), (x, .92, z)], .03, 'brass', None, seg=8) for z in np.arange(5, 23.1, 3)]
    for x, z, h in ((37, 9, 5.6), (60, 8.4, 5.8), (36.4, 19, 5.4), (59.4, 19.4, 5.2)): tree(L, G, x, z, h, T, r=.20, limbs=5, fork=.35, spread=.5, twigs=False, y=0.0)
    for n, x, z, s in (('moss_rock1', 34.0, 6.4, .9), ('moss_rock2', 40.6, 21.6, .8), ('namaqualand_boulder_04', 61.6, 5.8, .8), ('moss_rock3', 56.0, 21.8, .9), ('tree_stump_01', 40.8, 6.0, .8), ('tree_stump_01', 56.4, 11.2, .7)): fx(n, (x, -.08, z), rng.uniform(0, 6), s)
    for x, y, z, a, b in ((33, 4.6, 5, 41, 12.6), (56, 4.4, 5, 63, 12.6), (33, 4.4, 15.4, 42, 22.6), (55, 4.6, 15.4, 63, 23)): L.tube([(x, y, z), ((x + a) / 2, y - 1.1, (z + b) / 2), (a, y + .2, b)], .032, 'bark', 'climb', seg=6, cseg=4, density=.3)
    for x, z in ((35.4, 11.6), (62.0, 16.2)): L.tube([(x, 7, z), (x, 1.75, z)], .02, 'bark', 'climb', seg=5, cseg=4); L.props.append(dict(name='old_tyre', pos=A(x, 1.45, z), M=rotx(math.pi / 2) * 1.2, col='mesh', surf='climb', tint=(1, 1, 1), fixed=True))
    for x0, z0, x1, z1, y in ((32.2, 4.2, 35.0, 7.6, 2.6), (60.8, 20.2, 63.8, 23.8, 2.8), (32.2, 21.0, 35.4, 23.8, 3.2)): L.box((x0, y, z0), (x1, y + .12, z1), 'plank', 'wood', bevel=.02); [L.tube([(x, 0, z), (x, y, z)], .08, 'bark', 'climb', seg=8, cseg=5) for x, z in ((x1 - .15, z0 + .15), (x1 - .15, z1 - .15), (x0 + .15, z1 - .15), (x0 + .15, z0 + .15))]
    for n, p, a in (('painted_wooden_bench', (45.6, 0, 9.0), math.pi / 2), ('painted_wooden_bench', (50.4, 0, 18.6), -math.pi / 2), ('metal_trash_can', (45.5, 0, 14.4), 0), ('wooden_crate_01', (41.4, 0, 16.0), .3), ('wicker_basket_01', (38.6, 0, 5.4), 0), ('wicker_basket_01', (57.4, 0, 16.8), 1), ('bananas', (57.4, .24, 16.8), 1), ('WetFloorSign_01', (49.6, 0, 7.2), .5), ('cardboard_box_01', (46.2, 0, 22.6), .4), ('wheelchair_01', (50.0, 0, 13.2), 2.2)): pr(n, p, a)

    # ---------------------------------------------------------------- night quarters: cells either side of a narrow corridor
    for sd, x0, x1 in ((-1, 64.15, 66.7), (1, 69.3, 71.85)):
        xb = x1 if sd < 0 else x0; blocks = [z for z in (4.15, 7.4, 10.6, 14.4, 17.6, 20.8, 23.85)]
        for z in blocks[1:-1]: L.box((x0, 0, z - .08), (x1, 3.0, z + .08), 'pooltile', 'tile', density=.8)
        for z0, z1 in zip(blocks, blocks[1:]):
            clear = any(abs((z0 + z1) / 2 - q[0][2]) < 1.5 and abs(q[0][0] - (64 if sd < 0 else 72)) < .5 for q in gates)
            if clear: continue
            bars(L, (xb, z0 + .1), (xb, z1 - 1.15), 2.9, NIGHT, gap=.14); L.box((xb - .05, 2.1, z1 - 1.15), (xb + .05, 2.96, z1 - .1), 'metal_grey', 'metal', density=.6); L.box((x0 + .1 if sd < 0 else x1 - .75, .30, z0 + .2), (x0 + .75 if sd < 0 else x1 - .1, .36, z1 - .3), 'plank', 'wood', bevel=.01)
            op = rng.random() < .7; q = A(xb, 0, z1 - .12); a = (rng.uniform(.7, 1.5) if op else 0) * sd; e_ = q + A(-math.sin(a) * -1.0, 0, -math.cos(a)) * 1.0; bars(L, (q[0], q[2]), (e_[0], e_[2]), 2.05, NIGHT, gap=.14)
            if rng.random() < .6: pr('metal_trash_can' if rng.random() < .3 else 'wicker_basket_01', ((x0 + x1) / 2, 0, z0 + .7), rng.uniform(0, 6))
    for z, on in ((6, 1), (11, 0), (16, 1), (21.6, 1)): troffer(L, 68, z, 3.0, True, 30, SICK, on=bool(on), zone=NIGHT)
    pipe_run(L, [(66.95, 2.7, 4.2), (66.95, 2.7, 23.8)], .06, 'metal_green', climb=True); pipe_run(L, [(69.05, 2.75, 4.2), (69.05, 2.75, 23.8)], .045, 'metal_red')

    # ---------------------------------------------------------------- the clinic
    for x in (75, 79, 87, 91): troffer(L, x, 13, 3.1, False, 34, SICK, on=x != 79, zone=LAB)
    for z in (5, 9, 17, 21): troffer(L, 83, z, 3.1, True, 34, SICK, on=z != 17, zone=LAB)
    for x, z, on in ((75, 5, 1), (79, 9, 1), (87, 5, 1), (91, 9, 0), (75, 17, 1), (79, 21, 0), (87, 21, 1), (91, 17, 1)): troffer(L, x, z, 3.1, False, 44, COLD if x > 84 else WHT, on=bool(on), zone=ROOMS)
    # surgery: one steel table, one lamp, and everything pushed back against the walls in a hurry
    L.box((76.0, .80, 6.4), (78.2, .86, 7.3), 'steel', 'metal', bevel=.02); L.lathe((77.1, 0, 6.85), [(.42, 0), (.42, .05), (.12, .10), (.10, .80), (0, .80)], 'steel_dark', seg=18, surf='metal'); L.tube([(77.1, 3.1, 6.85), (77.1, 2.5, 6.85), (76.8, 2.25, 6.85)], .04, 'metal_cream', 'climb', seg=8, bend=.1); L.lathe((76.8, 2.02, 6.85), [(.44, 0), (.44, .05), (.20, .22), (0, .24)], 'metal_cream', seg=22); L.emit((76.5, 2.015, 6.55), (.6, 0, 0), (0, 0, .6), 'plain', ROOMS, 6, WHT); L.light((76.8, 2.0, 6.85), (.6, .6), 60, WHT, ROOMS)
    for n, p, a in (('tool_cart', (75.0, 0, 7.4), .4), ('medical_box', (72.32, 1.5, 9.0), math.pi / 2), ('vintage_cabinet_01', (73.0, 0, 2.6), 0), ('steel_frame_shelves_03', (80.6, 0, 2.6), 0), ('wheelchair_01', (79.6, 0, 10.4), 2.6), ('old_bed_frame', (73.4, 0, 9.6), 0), ('metal_trash_can', (78.8, 0, 7.8), 0), ('metal_office_desk', (76.4, 0, 22.9), math.pi), ('SchoolChair_01', (76.4, 0, 21.8), .3), ('drawer_cabinet', (72.6, 0, 16.0), math.pi / 2), ('drawer_cabinet', (72.6, 0, 16.7), math.pi / 2), ('drawer_cabinet', (72.6, 0, 17.4), math.pi / 2), ('wooden_bookshelf_worn', (80.6, 0, 15.0), -math.pi / 2), ('cardboard_box_01', (79.2, 0, 22.6), .5), ('cardboard_box_01', (79.8, 0, 21.9), 1.1), ('drawer_cabinet', (74.2, 0, 23.4), math.pi),
                    ('old_bed_frame', (86.0, 0, 3.6), 0), ('old_bed_frame', (88.6, 0, 3.6), 0), ('old_bed_frame', (91.4, 0, 3.7), .1), ('wheelchair_01', (92.4, 0, 9.4), -1.2), ('chinese_screen_panels', (87.3, 0, 4.0), math.pi / 2), ('utility_box_02', (93.4, 0, 6.2), -math.pi / 2), ('tool_cart', (85.2, 0, 9.8), 1.5), ('industrial_storage_cart', (90.4, 0, 20.0), .2), ('steel_frame_shelves_03', (85.0, 0, 23.2), math.pi), ('fire_alarm', (82.17, 1.9, 15.2), math.pi / 2), ('korean_fire_extinguisher_01', (82.4, 0, 15.2), 0), ('wall_clock', (83, 2.3, 2.17), 0)): pr(n, p, a, R=roty(math.pi / 2) if n == 'fire_alarm' else None)
    for k in range(4):      # cold drawers; some have been opened from the inside
        for y in (.25, 1.05, 1.85):
            z0 = 15.0 + k * 1.05; x = 93.85; op = (k, y) in ((1, 1.05), (3, .25)); L.box((x - .12, y, z0), (x, y + .72, z0 + .95), 'steel', 'metal', bevel=.02, density=.7) if not op else (L.box((x - 1.7, y + .10, z0 + .06), (x, y + .16, z0 + .89), 'steel', 'metal', bevel=.01), L.box((x - 1.76, y, z0), (x - 1.68, y + .72, z0 + .95), 'steel', 'metal', bevel=.02)); L.box((x - .17, y + .32, z0 + .36), (x - .12, y + .37, z0 + .59), 'brass', None, density=.4) if not op else None
    for x, z in ((74.6, 19.8), (78, 19.0), (88.0, 8.2)): papers(L, x, z, 9, 1.4, hr)
    dummy(L, (88.6, .46, 3.4), 0, 1); dummy(L, (83.0, 0, 3.0), 0, 0); dummy(L, (74.0, 0, 21.4), .8, 0); dummy(L, (78.4, 0, 4.4), -2.2, 0)

    # ---------------------------------------------------------------- the aviary: a cage big enough to fly in
    cx, cz, R0, H0 = 56.0, 36.4, 8.6, 8.6; dome = lambda a, t: (cx + math.cos(a) * R0 * math.cos(t) ** .72, .5 + H0 * math.sin(t), cz + math.sin(a) * R0 * math.cos(t) ** .72)
    for k in range(16):
        a = k * math.pi / 8; L.tube([dome(a, t) for t in np.linspace(0, 1.42, 11)], .05, 'metal_green', 'climb', seg=6, cseg=4, density=.4, zone=AVI); gap = k in (4, 11); L.tube([dome(a, 0), (dome(a, 0)[0], -.2, dome(a, 0)[2])], .06, 'metal_green', 'climb', seg=6, cseg=4, zone=AVI, density=.4)
        if not gap: b = a + math.pi / 8; q0, q1 = A(cx + math.cos(a) * R0, 0, cz + math.sin(a) * R0), A(cx + math.cos(b) * R0, 0, cz + math.sin(b) * R0); m = (q0 + q1) / 2; yaw_ = -math.atan2(q1[2] - q0[2], q1[0] - q0[0]); l = np.linalg.norm(q1 - q0); L.box(m - A(l / 2, .3, .14), m + A(l / 2, .62, .14), 'oldstone', 'concrete', R=roty(yaw_), at=m, bevel=.03, zone=AVI, density=.7)
    for t in (.22, .46, .70, .95, 1.2, 1.42): L.tube([dome(a, t) for a in np.linspace(0, 2 * math.pi, 33)], .035, 'metal_green', 'climb', seg=5, cseg=4, density=.3, zone=AVI)
    for k in range(12): a = rng.uniform(0, 6.283); t = rng.uniform(.5, 1.2); p = dome(a, t); hang_(p[0], p[2], p[1], a, rng.uniform(1.0, 1.8))
    for a, r_, y in ((1.0, 5.2, 2.4), (3.4, 5.6, 3.4), (5.2, 4.8, 1.9)): p = A(cx + math.cos(a) * r_, 0, cz + math.sin(a) * r_); L.tube([p, p + A(0, y, 0)], .06, 'bark', 'climb', seg=8, cseg=5, zone=AVI); L.tube([p + A(-1.1, y, .2), p + A(1.1, y, -.2)], .04, 'bark', 'climb', seg=7, cseg=5, zone=AVI)
    L.light((cx, 5.0, cz + 4), (.3,), 60, MOONLIGHT, AVI, 'point')

    # ---------------------------------------------------------------- the lake: boathouse, pier, stepping posts to the island
    L.water.append(dict(x0=65, z0=26, x1=94, z1=58, y=WATER, kind='lake', zone=LAKE))
    planks(L, (73.8, 52), (79.4, 52), 2.2, .02, LAKE, rng=rng, G=G, rail=True); planks(L, (78.6, 53.0), (78.6, 47.6), 1.8, .02, LAKE, rng=rng, G=G)
    for k, (x, z) in enumerate(((79.0, 46.2), (79.8, 45.0), (80.2, 44.0))): L.tube([(x, -2.8, z), (x, .10 + .06 * k, z)], .24, 'bark', 'wood', seg=10, cseg=8, caps=True, zone=LAKE)
    for k, (x, z) in enumerate(((86.6, 38.6), (88.0, 38.0), (89.4, 37.2), (90.6, 36.4))): L.tube([(x, -2.6, z), (x, .12 - .04 * (k % 2), z)], .26, 'bark', 'wood', seg=10, cseg=8, caps=True, zone=LAKE)
    def boat(x, y, z, a, tilt=0.0, zone=LAKE):
        R = roty(a) @ rotz(tilt); n, m = 13, 8; P1 = np.array([[(-1.45 + 2.9 * i / (n - 1), .46 * abs(2 * j / m - 1) ** 2.2 + .10 * abs(2 * i / (n - 1) - 1) ** 3, (.62 * (1 - abs(2 * i / (n - 1) - 1.0) ** 2.6) + .02) * math.sin((j / m - .5) * math.pi)) for j in range(m + 1)] for i in range(n)]); W1 = P1.reshape(-1, 3) @ R.T + (x, y, z); du = np.gradient(P1, axis=0); dv = np.gradient(P1, axis=1); N1 = np.cross(dv, du).reshape(-1, 3); N1 /= np.maximum(np.linalg.norm(N1, axis=1, keepdims=True), 1e-9); N1 = N1 * np.where(N1[:, 1:2] < 0, 1, -1) @ R.T; I1 = np.array([(i * (m + 1) + j, (i + 1) * (m + 1) + j, i * (m + 1) + j + 1, i * (m + 1) + j + 1, (i + 1) * (m + 1) + j, (i + 1) * (m + 1) + j + 1) for i in range(n - 1) for j in range(m)]).reshape(-1, 3)
        U1 = np.array([(i / (n - 1) * 2, j / m) for i in range(n) for j in range(m + 1)]); T1 = W1[I1[40]]; flip = np.cross(T1[1] - T1[0], T1[2] - T1[0]) @ N1[I1[40][0]] < 0; I2 = I1[:, ::-1] if flip else I1; L1 = [(i / (n - 1), j / m) for i in range(n) for j in range(m + 1)]
        L.patch('plank', W1, N1, U1, L1, I2.ravel(), (2.4, 1.2), zone); L.patch('plank', W1 - N1 * .025, -N1, U1, L1, I2[:, ::-1].ravel(), (2.4, 1.2), zone); L.collide(W1, I2.ravel(), 'wood', opaque=False)
        for t in (-.55, .35): c = A(x, y, z) + R @ A(t, .30, 0); L.box(c - A(.11, .015, .52), c + A(.11, .015, .52), 'plank', 'wood', R=R, at=c, bevel=.004, zone=zone, density=.6)
        for sd in (1,): L.tube([A(x, y, z) + R @ A(-.9, .42, .3), A(x, y, z) + R @ A(1.0, .52, -.35)], .025, 'plank', None, seg=6, zone=zone, density=.4)
    boat(76.6, -.60, 49.4, .4, .06); boat(70.6, .30, 50.0, .1, 0, BOAT); boat(88.4, G.y(88.4, 54.6) + .1, 54.6, 2.2, .35)
    for n, p, a, k in (('lifebuoy', (66.18, 1.6, 53.4), 0, roty(math.pi / 2)), ('life_jacket', (66.3, 1.2, 54.9), 0, roty(math.pi / 2)), ('barrel_wood', (67.0, 0, 48.8), 0, None), ('barrel_wood', (67.8, 0, 48.7), 1, None), ('wooden_crate_02', (72.6, 0, 48.8), .2, None), ('wooden_bucket_01', (68.6, 0, 55.2), 0, None), ('Lantern_01', (72.7, .8, 48.8), 0, None), ('wooden_ladder_02', (67.6, 0, 55.6), 0, None)): pr(n, p, a, R=k)
    for x, z in ((71, 49.2), (71, 50.9)): L.box((x - 1.0, 0, z - .06), (x + 1.0, .32, z + .06), 'plank', 'wood', bevel=.01)
    L.tube([(70, 2.9, 52), (70, 2.35, 52)], .01, 'steel_dark', None, seg=5); glow_globe(L, (70, 2.2, 52), .11, BOAT, WARM, 3.0, 10, 6); L.light((70, 2.05, 52), (.12,), 34, WARM, BOAT, 'point'); lamp(L, G, 75.2, 53.6, 0, LAKE, 120, y=0.0); lamp(L, G, 64.4, 46.6, 0, LAKE, 120); lamp(L, G, 75.8, 27.8, 0, LAKE, 120, flick=True); lamp(L, G, 88, 27.2, 0, LAKE, 0, on=False)

    # ---------------------------------------------------------------- the keeper's hut
    for n, p, a in (('old_bed_frame', (9.3, 0, 68.6), math.pi / 2), ('barrel_stove', (15.2, 0, 69.2), 0), ('Shelf_01', (12.4, 1.4, 69.82), math.pi), ('mid_century_lounge_chair', (14.0, 0, 66.9), -2.4), ('vintage_oil_lamp', (9.4, .77, 64.2), 0), ('portable_cassette_player', (10.0, .77, 64.1), .4), ('fishermans_hat', (9.1, 1.0, 63.7), .6), ('wooden_stool_01', (10.4, 0, 65.4), 0), ('rubber_boots', (15.0, 0, 62.8), .4), ('dartboard', (8.17, 1.5, 68.0), math.pi / 2)): pr(n, p, a, R=roty(math.pi / 2) if n == 'dartboard' else None)
    L.box((8.5, .71, 63.6), (10.9, .77, 64.7), 'woodslat', 'wood', bevel=.015); [L.box((x - .04, 0, z - .04), (x + .04, .71, z + .04), 'plank', 'wood') for x in (8.6, 10.8) for z in (63.7, 64.6)]; L.tube([(15.2, .8, 69.2), (15.2, 3.9, 69.2)], .09, 'rust', None, seg=10); L.light((9.4, 1.25, 64.2), (.08,), 26, (1, .66, .3), HUT, 'point'); L.light((14.8, .45, 68.8), (.3, .2), 16, (1, .4, .1), HUT, dir=(-.6, .1, -.8)); L.light((12, 2.4, 66), (.3, .3), 14, WARM, HUT); fx('stone_fire_pit', (21.0, G.y(21, 64) + .12, 64), 0); [fx('wooden_stool_01', (21 + math.cos(a) * 1.7, G.y(21 + math.cos(a) * 1.7, 64 + math.sin(a) * 1.7), 64 + math.sin(a) * 1.7), a) for a in (.4, 2.0, 4.1)]; candles(L, [(21.1, G.y(21, 64) + .14, 64.1), (20.8, G.y(21, 64) + .14, 63.9), (21.2, G.y(21, 64) + .14, 63.7)], hr, WOOD, pw=22)
    lamp(L, G, 14.6, 59.4, 0, WOOD, 110); lamp(L, G, 27.4, 58.4, 0, WOOD, 110); wrapped(L, 24.9, G.y(24.8, 65.8) + 6.2, 63.6, 2.9, hr, 1.0, stain=False); wrapped(L, 7.6, G.y(6, 73.4) + 5.6, 72.4, 2.6, hr, .9, stain=False)

    # ---------------------------------------------------------------- the hedges
    mx, mz, st = 9, 5, 3.05; X0, Z0 = 4.2, 78.2; M = np.random.default_rng(4); V = np.ones((mz, mx + 1), bool); H = np.ones((mz + 1, mx), bool); seen = np.zeros((mz, mx), bool); stack = [(0, 0)]; seen[0, 0] = True
    while stack:
        j, i = stack[-1]; o_ = [(a, b) for a, b in ((0, 1), (1, 0), (0, -1), (-1, 0)) if 0 <= j + a < mz and 0 <= i + b < mx and not seen[j + a, i + b]]
        if not o_: stack.pop(); continue
        a, b = o_[int(M.integers(len(o_)))]; seen[j + a, i + b] = True
        if a: H[max(j, j + a), i] = False
        else: V[j, max(i, i + b)] = False
        stack.append((j + a, i + b))
    for _ in range(9): a = M.integers(2); (H.__setitem__((int(M.integers(1, mz)), int(M.integers(mx))), False) if a else V.__setitem__((int(M.integers(mz)), int(M.integers(1, mx))), False))      # more than one way through: a maze to be chased in must not have dead ends everywhere
    H[0, 4] = H[0, 5] = False; V[1, mx] = False; V[3, mx] = False; V[2, 4:6] = False; H[2, 4] = False; H[3, 4] = False
    G.flat(X0, Z0, X0 + mx * st, Z0 + mz * st, 0, 1.5) if False else None
    for j in range(mz + 1):
        i = 0
        while i < mx:
            if not H[j, i]: i += 1; continue
            k = i
            while k < mx and H[j, k]: k += 1
            hedge(L, G, X0 + i * st, Z0 + j * st, X0 + k * st, Z0 + j * st, rng.uniform(2.15, 2.6), .78, rng, HEDGE); i = k
    for i in range(mx + 1):
        j = 0
        while j < mz:
            if not V[j, i]: j += 1; continue
            k = j
            while k < mz and V[k, i]: k += 1
            hedge(L, G, X0 + i * st, Z0 + j * st, X0 + i * st, Z0 + k * st, rng.uniform(2.15, 2.6), .78, rng, HEDGE); j = k
    c = (X0 + 4.5 * st, Z0 + 2.5 * st); L.lathe((c[0], G.y(*c) - .1, c[1]), [(.62, 0), (.62, .22), (.44, .30), (.36, .42), (.36, .96), (.50, 1.06), (.54, 1.18), (0, 1.18)], 'concrete', seg=20, surf='concrete', zone=HEDGE); fx('concrete_cat_statue', (c[0], G.y(*c) + 1.06, c[1]), .4, 2.0); L.light((c[0], G.y(*c) + 2.6, c[1]), (.12,), 34, MOONLIGHT, HEDGE, 'point')
    for i, j in ((1, 1), (7, 3), (7, 0), (2, 4)): x, z = X0 + (i + .5) * st, Z0 + (j + .5) * st; candles(L, [(x + .7, G.y(x + .7, z + .8), z + .8), (x + .85, G.y(x + .8, z + .6), z + .62)], hr, HEDGE, pw=16)

    # ---------------------------------------------------------------- the glasshouse: iron ribs, no glass left in them
    for x in np.arange(69, 92, 2.75):
        rib = [(x, 0, 63.0), (x, 2.7, 63.0), (x, 4.3, 64.2), (x, 5.6, 66.4), (x, 6.0, 68.0), (x, 5.6, 69.6), (x, 4.3, 71.8), (x, 2.7, 73.0), (x, 0, 73.0)]; L.tube(rib, .055, 'metal_cream', 'climb', seg=7, cseg=5, density=.4, zone=GLASS, bend=.3)
    for y, z in ((2.7, 63.0), (4.3, 64.2), (5.6, 66.4), (6.0, 68.0), (5.6, 69.6), (4.3, 71.8), (2.7, 73.0)): L.tube([(69, y, z), (91, y, z)], .04, 'metal_cream', 'climb', seg=6, cseg=4, density=.4, zone=GLASS)
    for y, z in ((1.5, 63.0), (3.5, 63.6), (4.95, 65.3), (4.95, 70.7), (3.5, 72.4), (1.5, 73.0)): L.tube([(69, y, z), (91, y, z)], .02, 'metal_cream', None, seg=4, density=.3, zone=GLASS)
    for z in (63.0, 73.0):
        for x0, x1 in ((69, 77.2), (80.0, 91.0)): L.box((x0, -.2, z - .14), (x1, .60, z + .14), 'brick_cream', 'concrete', bevel=.03, zone=GLASS, density=.8)
    for x in (69.0, 91.0): [L.box((x - .14, -.2, a), (x + .14, .60, b), 'brick_cream', 'concrete', bevel=.03, zone=GLASS, density=.8) for a, b in ((63.0, 66.8), (69.2, 73.0))]
    for x in np.arange(71, 90, 3.1): [ (L.box((x - 1.2, .55, z - .5), (x + 1.2, .62, z + .5), 'plank', 'wood', bevel=.01, zone=GLASS), [L.box((x + a - .04, 0, z + b - .04), (x + a + .04, .55, z + b + .04), 'steel_dark', None, zone=GLASS, density=.4) for a in (-1.1, 1.1) for b in (-.42, .42)]) for z in (65.0, 71.0)]
    for _ in range(46): x, z = rng.uniform(70, 90), rng.choice([65.0, 71.0]) + rng.uniform(-.35, .35); x = 71 + round((x - 71) / 3.1) * 3.1 + rng.uniform(-1.0, 1.0); fx(str(rng.choice(['fern_far', 'potted_plant_04', 'calathea_solo', 'shrub_03'])), (min(x, 90), .62, z), rng.uniform(0, 6), rng.uniform(.7, 1.2) if rng.random() < .8 else 1.5)
    for x, z, n, s in ((74, 68, 'planter_box_02', 1.3), (80, 68.2, 'planter_box_02', 1.3), (86, 68, 'planter_box_02', 1.3)): fx(n, (x, 0, z), .02, s); [fx('pachira_aquatica_01' if k == 0 else 'fern_far', (x + (k - .5) * .5, .34, z), k, 1.1) for k in range(2)]
    for k in range(30): x = rng.uniform(70, 90); z, y = ((63.05, 2.7), (64.2, 4.3), (66.4, 5.6), (69.6, 5.6), (71.8, 4.3), (72.95, 2.7))[int(rng.integers(6))]; hang_(x, z, y, 0 if z < 68 else math.pi, rng.uniform(.8, 1.5))
    fx('watering_can_metal_01', (77.4, 0, 66.6), .7); fx('wooden_bucket_01', (83.0, 0, 69.8), 0); L.light((80, 4.6, 68), (.3,), 70, (.7, 1.0, .72), GLASS, 'point'); L.light((72, 2.2, 68), (.2,), 26, SODIUM, GLASS, 'point'); lamp(L, G, 66.6, 61.6, 0, PLAZA, 120)

    # ---------------------------------------------------------------- the front gate: fountain, kiosks, benches
    fz = 64.6; L.lathe((48, 0, fz), [(3.3, -.1), (3.3, .42), (3.2, .50), (2.9, .50), (2.84, .42), (2.84, .10), (0, .10)], 'concrete', seg=40, surf='concrete', zone=PLAZA); L.lathe((48, .10, fz), [(.62, 0), (.40, .30), (.30, .90), (.42, 1.10), (1.35, 1.30), (1.42, 1.42), (1.30, 1.42), (.34, 1.28), (.24, 1.9), (.60, 2.10), (.64, 2.18), (0, 2.18)], 'concrete', seg=28, surf='concrete', zone=PLAZA); fx('marble_bust_01', (48, 2.24, fz), 0, 2.1); L.water.append(dict(x0=45.2, z0=fz - 2.8, x1=50.8, z1=fz + 2.8, y=.30, kind='pond', zone=PLAZA, round=1))
    for a in range(5): q = a * 1.257 + .3; hang_(48 + math.cos(q) * 1.36, fz + math.sin(q) * 1.36, 1.5, math.pi / 2 - q, .6)
    for x, z, on, f_ in ((37, 60.2, 1, 0), (43, 58.9, 1, 1), (53, 58.9, 1, 0), (59.4, 60.2, 1, 0), (37, 71.6, 1, 0), (59.4, 71.6, 0, 0), (45, 72.8, 1, 0), (51.4, 72.8, 1, 0), (64, 76.4, 1, 0), (74.8, 76.2, 1, 1)): lamp(L, G, x, z, 0, PLAZA, 135, on=bool(on), y=0.0, flick=bool(f_))
    for x, z, a in ((41.4, 62.0, math.pi / 2), (41.4, 66.8, math.pi / 2), (54.6, 62.0, -math.pi / 2), (54.6, 66.8, -math.pi / 2)): fx('painted_wooden_bench', (x, 0, z), a, 1.2)
    for x, z, a, col in ((38.0, 66.0, math.pi / 2, 'metal_red'), (58.4, 66.0, -math.pi / 2, 'metal_blue')):      # two kiosks with their awnings half down
        R = roty(a); c = A(x, 0, z); bx = lambda lo, hi, m, s='wood', b=.01: L.box(c + A(*lo), c + A(*hi), m, s, R=R, at=c, bevel=b, zone=PLAZA, density=.7)
        bx((-1.4, 0, -.9), (1.4, 1.0, .9), 'woodslat'); bx((-1.5, 1.0, -.95), (1.5, 1.06, 1.05), 'plank'); [bx((sx * 1.35 - .05, 1.0, sz * .85 - .05), (sx * 1.35 + .05, 2.5, sz * .85 + .05), 'plank') for sx in (-1, 1) for sz in (-1, 1)]; bx((-1.4, 1.06, -.9), (1.4, 2.5, -.84), 'woodslat'); bx((-1.6, 2.5, -1.05), (1.6, 2.58, 1.1), col, 'metal'); p = c + R @ A(0, 2.45, 1.1)
        for k in range(8): q0 = c + R @ A(-1.6 + k * .4, 2.52, 1.08); L.quad(q0, R @ A(.4, 0, 0), R @ A(0, -.46, .62), col if k % 2 else 'paint_white', None, PLAZA, split=False, density=.5); L.quad(q0 + R @ A(.4, 0, 0), R @ A(-.4, 0, 0), R @ A(0, -.46, .62), col if k % 2 else 'paint_white', None, PLAZA, split=False, density=.3)
        L.light(tuple(c + A(0, 2.3, 0)), (.3, .3), 22, WARM, PLAZA); pr('cardboard_box_01', tuple(c + R @ A(.7, 1.06, 0)), a); pr('garden_gnome', tuple(c + R @ A(-.6, 1.06, .3)), a, .7)
    for x, z in ((36.4, 58.8), (60.2, 58.8), (36.4, 73.0), (60.4, 73.0)): fx('planter_box_02', (x, 0, z), 0, 1.4); fx('shrub_03', (x - .3, .5, z), 0, 2.4); fx('shrub_03', (x + .35, .5, z), 1, 2.0)
    for x, z, a in ((66, 78.4, .3), (72.4, 80.6, 1.4), (67.0, 82.0, 2.2)): fx('outdoor_table_chair_set_01', (x, 0, z), a, 1.0)
    fx('metal_trash_can', (43.2, 0, 60.4), 0); fx('metal_trash_can', (61.0, 0, 79.4 - 2.4), 0); [fx('trashbag', (62.8 + k * .7, 0, 77.6 - .2 * k), k) for k in range(3)]
    for x in (34.4, 61.8): L.tube([(x, 0, 57.4), (x, 7.4, 57.4)], .06, 'metal_cream', 'climb', seg=9, cseg=6, zone=PLAZA); L.lathe((x, 7.4, 57.4), [(.09, 0), (.12, .08), (.06, .2), (0, .22)], 'brass', seg=10, zone=PLAZA)
    def sign(p, n, w, name, zone, col=WARM, pw=18, post=0): n = A(*n); u = A(n[2], 0, -n[0]); h = w * .167; q = A(*p); a, b = q - u * (w / 2 + .06) - A(0, h / 2 + .05, 0), q + u * (w / 2 + .06) + A(0, h / 2 + .05, 0) + n * .10; L.box(np.minimum(a, b), np.maximum(a, b), 'steel_dark', 'metal', bevel=.02, zone=zone); L.emit(q - u * w / 2 - A(0, h / 2, 0) + n * .104, u * w, A(0, h, 0), 'sign_' + name, zone, 1.4); L.light(q + n * .3, (w * .8, .2), pw, col, zone, dir=(n[0], -.4, n[2])); [L.tube([q + u * s * w * .4 - A(0, 0, 0) + n * .05, A((q + u * s * w * .4)[0], G.y((q + u * s * w * .4)[0], q[2]) - .3, (q + u * s * w * .4)[2]) + n * .05], .05, 'steel_dark', 'climb', seg=7, cseg=5, zone=zone) for s in (-1, 1)] if post else None
    sign((48, 4.3, 73.85), (0, 0, -1), 7.0, 'sn_title', PLAZA, WARM, 60); sign((47, 5.4, 24.155), (0, 0, 1), 5.0, 'sn_apes', LAWN, WARM, 40); sign((83, 3.2, 24.155), (0, 0, 1), 2.6, 'sn_clinic', LAKE, COLD); sign((71, 3.5, 83.845), (0, 0, -1), 2.8, 'sn_cafe', PLAZA, WARM); sign((18.155, 4.6, 41), (1, 0, 0), 3.6, 'sn_shop', YARD, WARM); sign((55.4, 1.9, 48.2), (0, 0, 1), 2.0, 'sn_birds', LAWN, WARM, 12, 1); sign((29.2, 1.8, 57.0), (1, 0, 0), 1.9, 'sn_wood', WOOD, WARM, 10, 1); sign((19.2, 1.9, 76.6), (0, 0, -1), 1.9, 'sn_hedge', WOOD, WARM, 10, 1); sign((62.6, 1.9, 55.0), (0, 0, 1), 1.9, 'sn_lake', LAKE, WARM, 10, 1); sign((80, 2.2, 74.8), (0, 0, 1), 2.4, 'sn_play', PLAY, WARM, 14, 1); sign((67.9, 2.2, 62.2), (-1, 0, 0), 1.9, 'sn_glass', PLAZA, WARM, 10, 1); sign((27.9, 1.9, 12.4), (1, 0, 0), 1.9, 'sn_pit', LAWN, WARM, 10, 1)

    # ---------------------------------------------------------------- the visitor centre
    for x in (40, 46, 52, 57): [troffer(L, x, z, 4.6, False, 80, WARM, on=(x, z) not in ((40, 88), (57, 78)), zone=VIS) for z in (78, 83, 88)]
    for x in (42, 48, 54): L.box((x - .28, 0, 82.6), (x + .28, 4.6, 83.2), 'plank', 'climb', bevel=.03)
    for k in range(4): x = 44.4 + k * 2.4; L.box((x - .7, 0, 78.6), (x + .7, 1.02, 79.3), 'plank', 'wood', bevel=.02); L.box((x - .75, 1.02, 78.5), (x + .75, 1.07, 79.4), 'brass', 'wood', bevel=.01); pr('CashRegister_01', (x - .2, 1.07, 78.95), math.pi) if k in (1, 2) else None; [L.tube([(x + 1.2, 0, z), (x + 1.2, 1.0, z)], .035, 'brass', 'climb', seg=8, cseg=5) for z in (78.6, 79.3)] if k < 3 else None
    shelves = ((36.38, 84.9, 0), (36.38, 89.6, 0), (39.4, 91.62, math.pi / 2), (41.0, 91.62, math.pi / 2), (43.6, 91.62, math.pi / 2), (45.2, 91.62, math.pi / 2)); goods = [('rubber_duck_toy', .9), ('rubber_duck_toy', .7), ('garden_gnome', .5), ('binoculars', 1.0), ('concrete_cat_statue', .5), ('brass_vase_01', .6), ('watering_can_metal_01', .6), ('fishermans_hat', .9), ('vintage_flashlight', 1.0)]
    for k, (x, z, a) in enumerate(shelves): L.prop('wooden_display_shelves_01', (x, 0, z), a); L.props[-1].update(fixed=True); stock(L, L.props[-1], goods, 6 - k % 3 * 2, hr, 1.5)
    L.box((40.0, 0, 84.2), (45.6, .016, 89.4), 'velour', 'carpet', skip='y-', bevel=.006, zone=VIS); L.box((50.2, 0, 75.6), (52.0, .016, 86.6), 'velour', 'carpet', skip='y-', bevel=.006, zone=VIS)      # the gift shop's carpet, and the one from the door to the tree
    L.box((41.8, 0, 86.2), (44.0, .78, 87.4), 'plank', 'wood', bevel=.02, zone=VIS); L.box((41.72, .78, 86.12), (44.08, .82, 87.48), 'woodslat', 'wood', bevel=.012, zone=VIS)      # a table of toys nobody came back for
    for n, p, a, s in (('garden_gnome', (42.1, .82, 86.6), .4, .8), ('garden_gnome', (42.5, .82, 87.1), 2.0, .7), ('concrete_cat_statue', (43.1, .82, 86.6), 2.8, .8), ('rubber_duck_toy', (43.6, .82, 87.0), 1.1, 1.2), ('rubber_duck_toy', (43.7, .82, 86.5), 4.0, 1.0)): fx(n, p, a, s)
    for n, p, a, s in (('painted_wooden_bench', (51.1, 0, 80.6), 0, 1), ('painted_wooden_bench', (49.6, 0, 84.0), math.pi / 2, 1), ('painted_wooden_bench', (53.4, 0, 78.4), .18, 1), ('Ottoman_01', (57.0, 0, 83.2), .4, 1), ('mid_century_lounge_chair', (56.0, 0, 86.9), 2.4, 1), ('wheelchair_01', (53.0, 0, 82.4), 2.2, 1), ('WetFloorSign_01', (47.4, 0, 82.4), .7, 1), ('Television_01', (57.4, .76, 90.4), 2.9, 1), ('calathea_orbifolia_01', (43.2, 0, 75.0), 0, 1.4), ('calathea_orbifolia_01', (53.0, 0, 74.9), 1, 1.4), ('potted_plant_04', (46.6, 0, 90.9), .6, 1.4), ('trashbag', (38.2, 0, 77.6), .8, 1), ('trashbag', (38.8, 0, 78.1), 2.1, .8), ('vintage_suitcase', (50.0, 0, 82.0), 1.2, 1), ('plastic_monobloc_chair_01', (39.0, 0, 78.8), .9, 1), ('standing_chalkboard_01', (45.0, 0, 84.6), .5, 1)): pr(n, p, a, s)
    for n, p, a, s in (('plastic_monobloc_chair_01', (45, 0, 86.6), 2.4, 1), ('mid_century_lounge_chair', (53.4, 0, 90.4), 2.9, 1), ('potted_plant_02', (58.9, 0, 75.2), 0, 1.2), ('potted_plant_02', (37.2, 0, 75.2), 0, 1.2), ('standing_chalkboard_01', (50.6, 0, 76.0), .3, 1), ('metal_office_desk', (57.4, 0, 90.4), math.pi, 1), ('Sofa_01', (58.9, 0, 85.0), -math.pi / 2, 1), ('coffee_table_round_01', (57.2, 0, 85.0), 0, 1), ('vintage_grandfather_clock_01', (47.4, 0, 91.5), math.pi, 1), ('cardboard_box_01', (40.0, 0, 90.2), .4, 1), ('cardboard_box_01', (44.6, 0, 90.0), 1.4, 1), ('vintage_suitcase', (55.2, 0, 81.2), .5, 1), ('wall_clock', (48, 3.4, 74.17), 0, 1.4)): pr(n, p, a, s)
    L.lathe((54.6, 0, 87.4), [(1.3, 0), (1.3, .42), (1.24, .50), (0, .50)], 'plank', seg=30, surf='wood'); tree(L, G, 54.6, 87.4, 3.6, T, r=.13, limbs=5, fork=.3, spread=.42, twigs=False, y=.62); dummy(L, (54.6 + .9, .50, 87.6), .6, 0); dummy(L, (45.6, 0, 80.4), math.pi, 0); dummy(L, (48.0, 0, 80.4), math.pi, 0); [hang(L, 'print_guest' if k % 2 else 'print_canopy', (59.82, 1.9, z), -math.pi / 2, 1.0) for k, z in enumerate((76.4, 84.4, 90.0))]
    # the lift: the only way out
    L.box((59.75, 2.4, 77.8), (60.05, 2.75, 82.2), 'steel_dark', 'metal', bevel=.012, zone=VIS); L.emit((59.74, 2.47, 79.4), (0, 0, 1.2), (0, .2, 0), 'sign_exit', VIS, 1.8); [L.box((59.75, 0, z), (60.04, 2.4, z + .4), 'steel_dark', 'metal', bevel=.012, zone=VIS) for z in (77.7, 81.9)]; L.box((59.85, 2.6, 78), (60.05, 4.6, 82), 'plaster_warm', 'concrete', zone=VIS); lift_interior(L, 62, 80, (1, 0, 0), 2.6, LFT, (.80, .97, 1.0)); L.light((62, 2.5, 80), (1.4, 1.4), 40, WHT, LFT); L.mark('exit', (62, 0, 80), -math.pi / 2, size=[1.9, 2.5, 1.9], doorAxis='z', door=[59.95, 80, 3.9], doorH=2.4)

    # ---------------------------------------------------------------- the café
    for x, z, on in ((64, 87, 1), (69, 87, 1), (74, 87, 0), (64, 91.6, 0), (69, 91.6, 1), (74, 91.6, 1)): troffer(L, x, z, 3.4, False, 46, WARM, on=bool(on), zone=CAFE)
    L.box((68.4, 0, 90.6), (75.0, 1.0, 91.4), 'pooltile_aqua', 'tile', bevel=.02); L.box((68.3, 1.0, 90.5), (75.1, 1.05, 91.5), 'steel', 'metal', bevel=.01); pr('CashRegister_01', (69.2, 1.05, 91.0), math.pi); pr('CoffeeCart_01', (62.0, 0, 92.6), math.pi); [pr('bar_chair_round_01', (69.4 + k * 1.2, 0, 90.0), k) for k in range(5)]; [ (pr('coffee_table_round_01', (x, 0, z), 0, 1.3), pr('SchoolChair_01', (x + .9, 0, z), -1.6), pr('SchoolChair_01', (x - .9, 0, z + .1), 1.5)) for x, z in ((63.4, 87.6), (67.0, 86.4), (71.6, 87.4))]; pr('steel_frame_shelves_03', (72.6, 0, 93.4), math.pi); pr('vintage_cabinet_01', (75.4, 0, 86.4), -math.pi / 2); dummy(L, (67.9, .44, 86.4), -1.6, 1); dummy(L, (70.6, .44, 87.5), 1.5, 1); dummy(L, (72.0, 0, 92.2), math.pi, 0)

    # ---------------------------------------------------------------- the playground
    y0 = lambda x, z: G.y(x, z)
    for x, z, w in ((82.0, 84.0, 5.2),):      # swings
        for sx in (-1, 1): [L.tube([(x + sx * w / 2, y0(x, z) - .2, z + sz * 1.1), (x + sx * w / 2, 2.9, z)], .05, 'metal_red', 'climb', seg=8, cseg=5, zone=PLAY) for sz in (-1, 1)]
        L.tube([(x - w / 2, 2.9, z), (x + w / 2, 2.9, z)], .05, 'metal_red', 'climb', seg=8, cseg=5, zone=PLAY)
        for k, (dx, sw) in enumerate(((-1.6, .5), (0, -.25), (1.6, 0))): [L.tube([(x + dx + s * .24, 2.9, z), (x + dx + s * .24, .62 + abs(sw) * .2, z + sw)], .012, 'steel_dark', None, seg=5, zone=PLAY, density=.3) for s in (-1, 1)]; L.box((x + dx - .28, .58 + abs(sw) * .2, z + sw - .12), (x + dx + .28, .62 + abs(sw) * .2, z + sw + .12), 'plank', 'wood', bevel=.008, zone=PLAY)
    x, z = 89.2, 84.4; [L.tube([(x + a, y0(x, z) - .2, z + b), (x + a, 3.1 if b < 0 else 2.2, z + b)], .05, 'metal_blue', 'climb', seg=8, cseg=5, zone=PLAY) for a in (-.55, .55) for b in (-.6, .6)]; L.box((x - .6, 1.9, z - .7), (x + .6, 1.98, z + .7), 'metal_blue', 'metal', bevel=.01, zone=PLAY); channel(L, [(x, 1.92, z + .7), (x, 1.5, z + 1.5), (x, .75, z + 2.7), (x, .32, z + 3.5), (x, .28, z + 4.1)], .42, 'metal_red', 'wet', zone=PLAY); shaft_ladder(L, (x, 0, z - .78), 2.6, (0, 0, -1), mat='metal_blue')
    for i in range(4):      # a climbing cube
        for j in range(4): L.tube([(84.4 + i * .9, .0, 89.0 + j * .9), (84.4 + i * .9, 2.7, 89.0 + j * .9)], .028, 'paint_yellow', 'climb', seg=6, cseg=4, zone=PLAY, density=.4)
        for y in (.9, 1.8, 2.7): L.tube([(84.4 + i * .9, y, 89.0), (84.4 + i * .9, y, 91.7)], .028, 'paint_yellow', 'climb', seg=6, cseg=4, zone=PLAY, density=.4); L.tube([(84.4, y, 89.0 + i * .9), (87.1, y, 89.0 + i * .9)], .028, 'paint_yellow', 'climb', seg=6, cseg=4, zone=PLAY, density=.4)
    L.lathe((79.6, y0(79.6, 87.6), 87.6), [(1.3, .22), (1.3, .28), (.12, .30), (.10, 1.0), (0, 1.0)], 'metal_blue', seg=26, surf='metal', zone=PLAY); [L.tube([(79.6 + math.cos(a) * 1.15, .28, 87.6 + math.sin(a) * 1.15), (79.6 + math.cos(a) * 1.0, 1.05, 87.6 + math.sin(a) * 1.0), (79.6, .98, 87.6)], .025, 'metal_red', 'climb', seg=6, cseg=4, bend=.15, zone=PLAY) for a in np.arange(0, 6.2, 1.047)]
    for x, z, a in ((78.4, 77.2, .1), (92.0, 88.6, 1.5)): fx('wooden_picnic_table', (x, y0(x, z), z), a, .8)
    fx('rubber_duck_toy', (84.0, y0(84, 86.6), 86.6), .6, 3.4); lamp(L, G, 86.6, 79.6, 0, PLAY, 130); lamp(L, G, 77.6, 91.8, 0, PLAY, 130, flick=True); dummy(L, (83.6, .62, 84.0), 0, 1); dummy(L, (89.2, 1.98, 84.2), 0, 1)

    # ---------------------------------------------------------------- marks on the walls and floors
    W = Walls(L, ('plaster_worn', 'plaster_warm', 'pooltile', 'brick', 'brick_cream', 'oldstone', 'concrete', 'corrugated', 'woodslat'), 41); rooms = (VIS, CAFE, APE, NIGHT, LAB, ROOMS, SHED, HUT)
    W.used += [(A(36.15 if a == 0 else x, 1.7, z if a == 0 else 91.85), 1.9) for x, z, a in shelves] + [(A(q['pos'][0], 1.7, q['pos'][2]), .6) for q in L.props if q['name'] in ('vintage_grandfather_clock_01', 'steel_frame_shelves_01', 'steel_frame_shelves_03', 'worn_metal_rack', 'wooden_bookshelf_worn')]      # nothing is written behind furniture
    for c, w, h, y, zs in (('t_quiet', 3.4, .85, 1.7, (LAB,)), ('t_look', 3.2, .8, 1.7, (APE,)), ('t_count', 3.0, .75, 1.7, (VIS,)), ('t_up', 3.0, .75, 1.8, (SHED,)), ('claw', 1.3, 1.3, 1.5, (NIGHT,)), ('claw', 1.2, 1.2, 1.4, (NIGHT,)), ('claw', 1.5, 1.5, 1.6, (APE,)), ('claw', 1.3, 1.3, 1.5, (ROOMS,)), ('claw', 1.2, 1.2, 1.3, (VIS,)), ('eye', 1.0, 1.0, 1.5, (HUT,)), ('tally', .9, .9, 1.2, (NIGHT,)), ('ape', .7, .7, 1.2, (APE, VIS)), ('ape', .7, .7, 1.2, (CAFE,)), ('t_door', 3.0, .75, 1.7, (PLAZA,)), ('t_look', 4.0, 1.0, 2.2, (LAWN, YARD))): W.decal(c, w, h, y, zs)
    streaks(L, W, 130, rooms, ('drip1', 'drip0', 'rust0'), (.36, .32, .24), .4, .9); streaks(L, W, 150, OUT, ('drip1', 'drip0', 'rust0'), (.20, .20, .17), .5, .95)
    for _ in range(90): W.decal(str(W.rng.choice(['mold0', 'mold1', 'crack0', 'crack1'])), *(2 * [W.rng.uniform(.8, 2.0)]), None, None, alpha=.9, tint=(.6, .66, .5))
    for _ in range(24): W.decal(str(W.rng.choice(['hand0', 'hand1'])), .26, .26, W.rng.uniform(.3, 1.8), rooms, tint=OLD)
    for _ in range(120):
        i, j = hr.integers(1, 47, 2); q = P.z[j, i]
        if q in rooms: floor_decal(L, i * 2 + 1, j * 2 + 1, hr.uniform(1.0, 2.0), str(hr.choice(['stain1', 'mold0', 'mold1', 'stain2', 'crack1', 'stain0'])), hr.uniform(0, 6), 0, hr.uniform(.45, .9), tint=(.5, .46, .36))
    dragged(L, (83.0, 21.0), (83.0, 14.0), seed=5); dragged(L, (68.0, 20.0), (68.0, 8.0), seed=6); dragged(L, (48.0, 21.0), (48.0, 9.0), seed=7); dragged(L, (50.0, 86.0), (46.0, 77.0), seed=8); dragged(L, (12.0, 38.0), (7.0, 46.0), seed=9)
    # ivy on the houses
    for x0, z0, x1, z1, n, top, k in ((32, 24.17, 64, 24.17, 0, 7.5, 22), (31.83, 4, 31.83, 24, -math.pi / 2, 7.5, 12), (36, 73.83, 60, 73.83, math.pi, 4.9, 14), (35.83, 74, 35.83, 92, -math.pi / 2, 4.9, 10), (72, 24.17, 94, 24.17, 0, 3.8, 10), (18.17, 32, 18.17, 52, math.pi / 2, 5.9, 6)):
        for _ in range(k): t = rng.uniform(0, 1); x, z = x0 + (x1 - x0) * t, z0 + (z1 - z0) * t; hang_(x + math.sin(n) * .03, z + math.cos(n) * .03, top - rng.uniform(-.1, .5), n, rng.uniform(1.2, 2.2)) if not any(abs(x - g_[0][0]) + abs(z - g_[0][2]) < 2.4 and top < 4 for g_ in gates) else None
    L.props[:] = [p for p in L.props if not (p['name'] == 'ivy_hang' and abs(p['pos'][2] - 24.2) < .1 and abs(p['pos'][0] - 47) < 3.4 and p['pos'][1] - 1.3 * p['M'][1, 1] < 6.0)]      # nothing grows over the name of the ape house
    for p in L.props:
        if p['name'] in ('Shelf_01', 'medical_box') and p['pos'][1] > 1: p['fixed'] = True      # screwed to the wall
    tidy(L); last = dying(L, hr, 8, (NIGHT, LAB, ROOMS, VIS, CAFE), 8); shafts(L, [l for l in L.lights if l['zone'] == APE and l['pos'][1] > 6], 1.0, 1.15); shafts(L, last, 1.0, 1.5)

    # ---------------------------------------------------------------- what the game needs to know
    moon(L, power=1.35)
    for (x, _, z), yaw, style, w, h in gates: L.mark('gate', (x, 0, z), yaw, w=w, h=h, id=style)
    for (x, y, z), yaw, q in (((72.18, 1.35, 13.6), math.pi / 2, LAB), ((61.0 - 1.18, 1.35, 76.0), -math.pi / 2, VIS), ((45.6, 1.35, 4.18), 0, APE), ((17.82, 1.35, 44.6), -math.pi / 2, SHED), ((60.18, 1.35, 92.0), math.pi / 2, CAFE)): L.mark('fuse', (x, y, z), yaw, id=str(q))
    for k in range(12): L.mark('spawn', (40.0 + (k % 6) * 2.6, 0, 85.4 + (k // 6) * 2.6 if False else 76.2 + (k // 6) * 1.5), math.pi)
    for x, z, a in ((48, 15, 0), (68, 12.4, 0), (90, 12.9, -1.5), (12, 14.4, 0), (84, 57.6, 0)): L.mark('monster', (x, G.y(x, z) if inside(x, z) else 0, z), a)
    for n, x, z, a in (('barrel', 20.6, 45.4, 0), ('barrel', 28.8, 53.0, 0), ('barrel', 52.6, 28.6, 0), ('crate', 42.0, 56.6, .4), ('crate', 62.4, 74.0, .2), ('barrel', 74.6, 84.0 - 1.4, 0), ('crate', 48.8, 17.8, .4), ('barrel', 46.0, 6.0, 0), ('crate', 83.2, 18.0, .2), ('barrel', 10.4, 44.6, 0), ('crate', 9.0, 39.2, 1.0), ('barrel', 69.8, 55.2, 0), ('crate', 65.0, 90.0, .4), ('barrel', 40.6, 83.0, 0), ('crate', 56.0, 80.0, .3), ('barrel', 23.6, 63.0, 0), ('crate', 88.6, 78.2, .6), ('barrel', 77.0, 62.0 - 1.2, 0), ('crate', 33.4, 71.0, .3), ('barrel', 86.8, 11.0, 0)): L.mark('heavy', (x, G.y(x, z) if inside(x, z) else 0, z), a, id=n)
    quota = {}; S_ = np.random.default_rng(8)
    for _ in range(4000):
        x, z = S_.uniform(3, 93, 2); q = P.zone(x, z)
        if not q or q == LFT or quota.get(q, 0) >= {LAWN: 4, PLAZA: 3, WOOD: 4, HEDGE: 4, LAKE: 4, APE: 3, PLAY: 3, ROOMS: 3}.get(q, 2) or q in OUT and (G.y(x, z) < -.2 and q != PIT or G.steep()[int(z), int(x)] > .5 or paved(x, z) and 44 < x < 52 and 61 < z < 68): continue
        if q == HEDGE and not (.7 < (x - X0) % st < st - .7 and .7 < (z - Z0) % st < st - .7 and X0 < x < X0 + mx * st and Z0 < z < Z0 + mz * st): continue
        if any((m['pos'][0] - x) ** 2 + (m['pos'][2] - z) ** 2 < 24 for m in L.markers['shard']) or any(np.hypot(*(a['pos'][[0, 2]] - (x, z))) < .9 for a in L.props if a['pos'][1] < 2) or 29 < x < 47 and 36 < z < 52: continue
        L.mark('shard', (x, G.y(x, z) if inside(x, z) else 0, z)); quota[q] = quota.get(q, 0) + 1
    L.mark('shard', (38, 0, 44)); L.mark('shard', (38, 3.32, 44)); L.mark('shard', (82, .6, 42.4)); print('amber', len(L.markers['shard']), 'gates', len(gates), 'props', len(L.props))
    M = mats_for(L)
    for m, k in (('concrete_floor', .85), ('poolfloor', .8), ('cobble', .7), ('linoleum', .5), ('asphalt', .8), ('terrazzo', .35)): M[m]['wet'] = k
    for m in ('plaster_worn', 'plaster_warm', 'pooltile', 'brick', 'brick_cream', 'concrete', 'oldstone'): M[m]['grime'] = 1.25
    LITE = dict(shrub_03=420, weed_plant_02=330, fern_far=380, potted_plant_04=800, dry_branches_medium_01=300, street_lamp_01=760, pachira_aquatica_01=2400, calathea_solo=800, potted_plant_02=1800, steel_frame_shelves_03=1300, wheelchair_01=1900, garden_gnome=1300, tree_stump_01=620, old_tyre=480, drawer_cabinet=1100, metal_trash_can=640, bar_chair_round_01=700, wicker_basket_01=640, CashRegister_01=1200, dead_tree_trunk=1000, old_bed_frame=850, SchoolChair_01=650, old_military_compressor=2200, CoffeeCart_01=2600, portable_welding_cart=1300, portable_generator=1400, planter_box_02=600, wooden_bookshelf_worn=1000)
    for p in L.props: p['name'] = PR.lite(p['name'], LITE[p['name']]) if p['name'] in LITE else p['name']      # out of doors a lot is in view at once
    return L, P, Z, dict(title='The Sanctuary', materials=M, sky=(.070, .098, .150), ground_markers=('spawn', 'monster', 'shard', 'exit'), probe_y=[-2.2, .6, 2.4, 5.0, 8.4], spp=28)
if __name__ == '__main__':
    L, P, Z, meta = make(); Builder(L, P, Z, None, meta).run()
