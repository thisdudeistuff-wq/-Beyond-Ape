"""The other half of the Proving Ground: the Canopy, an ape house with real trees and a waterfall; the Shaft, where the air holds you up; the tunnel between them; and two rooms nobody mentions."""
from build import *
from dress import *
from level_pipes import railing, catwalk, gauge
from outdoor import Ground, fbm, planks, scatter, step
from cavern import crystal
import lobby_extra as LX
MATS.update(turf=dict(tex='grass', layers=('mud', 'mud', 'rock'), tint=(1.15, 1.42, .80)), jungle=dict(tex='oldstone', tint=(.60, .74, .52)), vine=dict(tex='bark', tint=(.40, .66, .24)), wetrock=dict(tex='rock', tint=(.74, .80, .74), rough=-.28), shaftwall=dict(tex='corrugated', tint=(.80, .92, 1.0)), nestwall=dict(tex='woodslat', tint=(1.0, .82, .62)))
UVS.update(turf=2.6, jungle=2.8, vine=1.0, wetrock=3.0, shaftwall=2.2, nestwall=1.4)
DAY = (.86, .95, 1.0); SUN = (1.0, .90, .66); AQU = (.35, .92, 1.0); AMB = (1.0, .62, .24); GRN = (.52, 1.0, .46)
CAN, COR, WND, NST, FAL = 9, 10, 11, 12, 13
POND = (74.2, 11.0); PONDY = -.32; WIND = (64.0, 34.0); FALLX = 80.35
RINGS = ((60.5, 3.7, 8.0), (67.0, 5.5, 5.5), (78.2, 6.7, 5.0), (79.0, 9.4, 11.0), (78.0, 4.3, 23.6), (71.0, 7.3, 20.5), (62.0, 8.7, 19.0), (64.0, 6.6, 28.0), (64.0, 14.6, 34.0))

def zones(t):
    return {CAN: dict(t, name='The Canopy', h=12.0, floor=None, fsurf='foliage', wall='jungle', ceil='steel_dark', base=None, trim='metal_green', ambience='jungle', reverb='vast', fog=.010, fogColor=(.17, .23, .19)), COR: dict(t, name='The Tunnel', h=3.2, wall='brick', dado=(1.2, 'metal_green', 'metal_grey'), ambience='pipes', reverb='room', fog=.016, fogColor=(.08, .09, .08)),
            WND: dict(t, name='The Shaft', h=17.0, wall='shaftwall', wsurf='metal', floor='concrete_floor', ceil='steel_dark', ambience='shaft', reverb='vast', base=(.18, 'steel_dark'), fog=.006, fogColor=(.08, .12, .14)), NST: dict(t, name='The Nest', h=14.3, floor_y=11.2, wall='nestwall', wsurf='wood', floor='parquet', fsurf='wood', ceil='plank', base=None, ambience='nook', reverb='room', fog=.004),
            FAL: dict(t, name='Behind the Water', h=2.6, wall='wetrock', wsurf='concrete', floor='cavefloor', fsurf='wet', ceil='wetrock', base=None, ambience='drip', reverb='wet', fog=.02, fogColor=(.05, .12, .13))}
def plan(P):
    P.room(27, 1, 41, 14, CAN); P.room(27, 14, 29, 21, COR); P.room(29, 14, 35, 20, WND); P.room(35, 15, 38, 18, NST); P.room(41, 4, 43, 7, FAL); D = P.wall
    for z in range(8, 12): D(27, z, 27, z + 1, None)
    for x in (31, 32): D(x, 14, x + 1, 14, None)
    D(27, 14, 28, 14, 'wide'); D(27, 14, 27, 15, 'wide'); D(27, 17, 27, 18, 'wide'); D(29, 17, 29, 18, 'wide'); D(35, 16, 35, 17, None); D(41, 5, 41, 6, 'low')

def land():
    """The ground of the Canopy: flat where people walk in, a mound to run up, and a bowl for the pond."""
    G = Ground(88, 44); X, Z = G.X, G.Z; G.H = fbm(X, Z, 5, 9) * .30 + 1.5 * np.exp(-(((X - 77) / 5.5) ** 2 + ((Z - 21.5) / 4.5) ** 2)) + .8 * np.exp(-(((X - 59.5) / 4) ** 2 + ((Z - 5.5) / 3.5) ** 2))
    r = np.hypot((X - POND[0]) / 5.6, (Z - POND[1]) / 4.8) + fbm(X, Z, 31, 5) * .10; G.H = G.H * step(.95, 1.4, r) + (-.20 - 1.15 * step(1.0, .55, r)) * (1 - step(.95, 1.4, r))
    for a in ((54, 15, 57.5, 25), (54, 25, 58, 28), (60.5, 25.4, 67.5, 28)): G.flat(*a, 0, 2.2)
    G.path([(55, 20), (60, 17), (65, 15.5), (64.5, 21), (64, 27.5)], 1.8); G.path([(60, 17), (62, 12), (66.5, 9.5)], 1.4); G.path([(56, 27), (58, 23), (60, 18)], 1.2); G.paint(1, np.maximum(step(.10, -.30, G.H) * (r < 1.35), np.clip(step(.25, .8, fbm(X, Z, 41, 6)) * .7, 0, 1) * (G.W.sum(-1) < .3))); G.r = r; return G

def cliff(L, z0=2.0, z1=20.0, h=11.4, st=.5):
    """The rock the water comes out of. It is one skin over the east wall, rough enough to climb, with a gap at the bottom that the water hides."""
    nz, ny = int((z1 - z0) / st) + 1, int(h / st) + 1; Zg, Yg = np.meshgrid(np.linspace(z0, z1, nz), np.linspace(0, h, ny)); e = np.minimum(Zg - z0, z1 - Zg); lip = np.exp(-((Zg - 11) / 1.9) ** 2)
    d = .30 + 1.25 * step(0, 5, e) * (1 - .55 * (Yg / h) ** 1.5) + .95 * fbm(Zg * 1.0, Yg * 1.0, 71, 3.2) * step(0, 2, e) + .30 * fbm(Zg, Yg * 2.2, 72, 1.1) + 1.0 * lip * np.exp(-((Yg - 7.6) / .9) ** 2) - .75 * lip * step(7.0, 5.6, Yg); d = np.maximum(d, .08) * step(h + .1, h - 1.2, Yg) ** .5
    X = 82 - d; P = np.stack([X, Yg - .35 * (Yg < .1), Zg], -1); gy, gz = np.gradient(X, st); N = np.stack([-np.ones_like(X), gy, gz], -1); N /= np.linalg.norm(N, axis=-1, keepdims=True); hole = lambda i, j: abs(Zg[j, i] + st / 2 - 11) < .80 and Yg[j, i] < 1.2
    for a in range(0, nz - 1, 12):
        for b in range(0, ny - 1, 12):
            I, ids = [], {}
            for j in range(b, min(b + 12, ny - 1)):
                for i in range(a, min(a + 12, nz - 1)):
                    if hole(i, j): continue
                    q = [ids.setdefault(k, len(ids)) for k in ((j, i), (j, i + 1), (j + 1, i + 1), (j + 1, i))]; I += [q[0], q[1], q[2], q[0], q[2], q[3]]
            if not I: continue
            K = np.array(list(ids)); j, i = K[:, 0], K[:, 1]; p = P[j, i]; t = np.array(I).reshape(-1, 3); f = np.cross(p[t[0][1]] - p[t[0][0]], p[t[0][2]] - p[t[0][0]])
            if f[0] > 0: t = t[:, ::-1]
            m = L.uvscale['wetrock']; lo, hi = K.min(0), K.max(0); w = np.maximum(hi - lo, 1); L.patch('wetrock', p, N[j, i], np.stack([p[:, 2] / m, p[:, 1] / m], 1), ((K - lo) / w)[:, ::-1], t.reshape(-1), (w[1] * st * .8, w[0] * st * .8), CAN, 'climb')
    return lambda z, y: float(82 - d[min(ny - 1, int(round(y / st))), min(nz - 1, max(0, int(round((z - z0) / st))))])

def tree(L, G, x, z, h, r, seed, first=2.2, n=11, reach=2.6):
    """A living tree: a trunk with ledges for hands, limbs that wind up it, and leaves at the end of every one."""
    g = np.random.default_rng(seed); y0 = G.y(x, z); a0 = g.uniform(0, 6); at = lambda t: A(x + math.sin(t * 2.6 + a0) * .34 * t, y0 - .2 + t * h, z + math.cos(t * 2.1 + a0) * .34 * t); k = 12; L.tube([at(i / k) for i in range(k + 1)], r, 'bark', 'climb', seg=13, radii=[r * (1 + 1.1 * math.exp(-i / k * h / .5)) * (1 - .62 * i / k) for i in range(k + 1)], cseg=8, density=.5)
    for i in range(6): q = a0 + i * 1.047 + g.normal(0, .2); l = r * g.uniform(3.2, 5.0); L.tube([(x + math.cos(q) * r * .7, y0 + .5, z + math.sin(q) * r * .7), (x + math.cos(q) * l * .6, y0 + .16, z + math.sin(q) * l * .6), (x + math.cos(q) * l, y0 - .16, z + math.sin(q) * l)], r * .5, 'bark', 'climb', seg=7, radii=[r * .55, r * .36, r * .12], cseg=5, density=.4)
    for i in range(n):
        t = (first + (h - first) * (i + .3) / n) / h; b = at(t); q = a0 + i * 2.4; l = reach * g.uniform(.72, 1.05) * (1 - .35 * t); e = b + A(math.cos(q) * l, l * g.uniform(.18, .42), math.sin(q) * l); m = (b + e) / 2 + A(0, l * .12, 0); rr = r * (1 - .62 * t) * .52; L.tube(LX.curve([b, m, e], 4), rr, 'bark', 'climb', seg=7, radii=list(np.linspace(rr, .035, 9)), cseg=5, density=.4)
        for s in range(2): L.prop('fern_far', tuple(e + A(g.normal(0, .25), -.10 + s * .16, g.normal(0, .25))), g.uniform(0, 6), g.uniform(2.0, 2.7)); L.props[-1]['fixed'] = True
    top = at(1)
    for s in range(3): L.prop('fern_far', tuple(top + A(math.cos(s * 2.1) * .4, .05 + s * .1, math.sin(s * 2.1) * .4)), s * 2.1, 2.9); L.props[-1]['fixed'] = True
    return at
def deck(L, x, y, z, r=1.55):
    L.lathe((x, y - .09, z), [(.30, 0), (r, 0), (r, .09), (.30, .09)], 'plank', seg=26, surf='wood'); L.lathe((x, y - .16, z), [(r - .06, 0), (r + .03, 0), (r + .03, .12), (r - .06, .12)], 'bark', seg=26, density=.6)
    for a in np.arange(0, 6.2, math.pi / 4): L.tube([(x + math.cos(a) * .22, y - 1.1, z + math.sin(a) * .22), (x + math.cos(a) * (r - .12), y - .12, z + math.sin(a) * (r - .12))], .05, 'bark', 'climb', seg=6, cseg=5, density=.4)
def bridge(L, a, b, seed, w=.95):
    """Planks on two ropes, sagging in the middle, with a rope on either side to hold."""
    a, b = A(*a), A(*b); g = np.random.default_rng(seed); l = np.linalg.norm(b - a); u = (b - a) / l; s = norm(np.cross(A(0, 1, 0), u)); sag = lambda t: A(0, -l * .055 * 4 * t * (1 - t), 0); n = int(l / .30); pts = [a + (b - a) * i / 8 + sag(i / 8) for i in range(9)]
    for i in range(n):
        if i and g.random() < .06: continue
        t = (i + .5) / n; c = a + (b - a) * t + sag(t); e = norm((b - a) + (sag(min(1, t + .02)) - sag(max(0, t - .02))) / .04); R = np.stack([e, norm(np.cross(s, e)) * (1 if np.cross(s, e)[1] > 0 else -1), s], 1); d = A(.115, .022, w / 2 + g.uniform(-.03, .05)); L.box(c - d, c + d, 'plank', None, R=R @ roty(g.normal(0, .03)), at=c, density=.6, bevel=.004)
    for p, q in zip(pts, pts[1:]): L.collide([p - s * w / 2, p + s * w / 2, q + s * w / 2, q - s * w / 2], [0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3], 'wood')
    for k in (-1, 1):
        L.tube([p + s * k * w * .48 - A(0, .04, 0) for p in pts], .028, 'rope', None, seg=6, density=.4); L.tube([p + s * k * (w * .5 + .05) + A(0, .78, 0) for p in pts], .026, 'rope', 'climb', seg=6, cseg=5, density=.4)
        for p in pts[1:-1]: L.tube([p + s * k * w * .48, p + s * k * (w * .5 + .05) + A(0, .78, 0)], .012, 'rope', None, seg=5, density=.3)
def vine(L, x, z, y0, y1, seed):
    g = np.random.default_rng(seed); k = 9; p = [A(x + math.sin(i * .9 + seed) * .10, y1 + (y0 - y1) * i / k, z + math.cos(i * 1.1 + seed) * .10) for i in range(k + 1)]; L.tube(p, .042, 'vine', 'climb', seg=7, cseg=5, density=.4)
    for i in range(2, k, 2): L.prop('fern_far', tuple(p[i] - A(0, .10, 0)), g.uniform(0, 6), .75); L.props[-1]['fixed'] = True

def canopy(L, P, sign, panel):
    rng = np.random.default_rng(77); G = land(); G.mesh(L, lambda x, z: CAN if 54 < x < 82 and 2 < z < 28 else 0, 'turf'); pr = L.prop
    # ---- the roof: iron beams and glass with the day behind it
    for x in (54.4, 61, 68, 75, 81.6): L.box((x - .14, 11.55, 2), (x + .14, 12, 28), 'metal_green', None, bevel=.02, density=.6)
    for z in (8.5, 15, 21.5): L.box((54, 11.66, z - .11), (82, 12, z + .11), 'metal_green', None, bevel=.02, density=.6)
    for i, x in enumerate((57.7, 64.5, 71.5, 78.3)):
        for j, z in enumerate((5.2, 11.7, 18.2, 24.8)):
            if (i + j) % 2: continue
            c = SUN if (i, j) in ((1, 1), (2, 2)) else DAY; L.emit((x - 2.4, 11.94, z - 2.1), (4.8, 0, 0), (0, 0, 4.2), 'plain', CAN, 3.4, c); L.light((x, 11.9, z), (4.8, 4.2), 1750, c, CAN); [L.box((x + k * 1.2 - .03, 11.84, z - 2.1), (x + k * 1.2 + .03, 11.95, z + 2.1), 'metal_green', None, density=.4) for k in (-2, -1, 0, 1, 2)]
    X = cliff(L)
    # ---- where the water comes from, and what it falls into
    L.water.append(dict(x0=POND[0] - 6.1, z0=POND[1] - 5.4, x1=POND[0] + 6.1, z1=POND[1] + 5.4, y=PONDY, kind='pond', zone=CAN)); L.mark('falls', (FALLX, 7.72, 11.0), -math.pi / 2, h=7.72 - PONDY, w=2.3); L.light((79.6, 6.4, 11.0), (.5, 2.2), 60, AQU, CAN, dir=(-1, -.3, 0)); L.light((75.5, -.9, 11.0), (.8, .8), 60, AQU, CAN, dir=(0, 1, 0))
    for k, (x, z, s) in enumerate(((69.2, 7.6, 1.0), (70.0, 14.6, 1.25), (75.8, 16.0, 1.1), (79.0, 7.2, 1.3), (78.8, 14.6, 1.35), (73.6, 5.8, .9), (57.9, 12.7, .62), (69.6, 24.0, 1.0), (57.6, 4.6, .70), (81.0, 26.6, 1.4))): pr('namaqualand_boulder_04' if k % 2 else ('moss_rock1', 'moss_rock2', 'moss_rock3')[k // 2 % 3], (x, G.y(x, z) - .12 * s, z), k * 1.3, s * (1.0 if k % 2 else 1.6)); L.props[-1]['fixed'] = True
    # ---- the trees, and the way from one to the next
    for q in ((60.5, 8.0, 9.4, .36, 1), (67.0, 5.5, 10.6, .40, 2), (62.0, 19.0, 10.6, .42, 3), (71.0, 20.5, 10.6, .40, 4), (78.0, 23.6, 8.4, .36, 5), (77.6, 5.0, 9.4, .34, 6)): tree(L, G, *q)
    for x, y, z in ((60.5, 2.7, 8.0), (67.0, 4.5, 5.5), (77.6, 5.7, 5.0), (78.0, 3.3, 23.6), (71.0, 6.3, 20.5), (62.0, 7.7, 19.0)): deck(L, x, y, z)
    bridge(L, (61.9, 2.72, 7.5), (65.6, 4.5, 6.0), 1); bridge(L, (68.55, 4.52, 5.5), (76.05, 5.7, 5.05), 2); bridge(L, (69.5, 6.32, 20.3), (63.5, 7.7, 19.2), 3); bridge(L, (76.6, 3.32, 23.0), (72.3, 6.2, 21.2), 4); bridge(L, (62.5, 7.6, 20.5), (63.4, 6.0, 27.8), 5)
    L.box((61.85, 5.72, 27.72), (66.15, 5.98, 28.28), 'metal_green', 'metal', bevel=.03); [L.tube([(x, 5.98, 28), (x, 12, 28)], .05, 'metal_green', 'climb', seg=9, cseg=6) for x in (62.2, 65.8)]
    for k, (x, z, y) in enumerate(((64.0, 12.4, 1.3), (70.2, 13.2, 1.0), (74.8, 17.2, 1.4), (66.8, 23.2, 1.2), (57.4, 23.4, 1.2), (79.0, 16.6, 1.6), (72.2, 8.2, .9), (57.2, 10.4, 1.4), (75.0, 26.2, 1.4), (69.0, 16.6, 2.4))): vine(L, x, z, y, 11.6, k)
    # ---- a tyre on a rope, a table, and what the apes left
    L.tube([(66.4, 11.6, 12.4), (66.4, 1.72, 12.4)], .03, 'rope', 'climb', seg=7, cseg=5); L.lathe((0, 0, 0), [(.30, -.11), (.44, -.12), (.52, -.06), (.52, .06), (.44, .12), (.30, .11), (.30, -.11)], 'rubber', seg=26, surf='bouncy') if False else None; pr('old_tyre', (66.4, 1.35, 12.06), 0, 1.15, R=rotx(math.pi / 2)); L.props[-1]['fixed'] = True
    pr('wooden_picnic_table', (57.0, G.y(57, 17), 17.0), 1.5); pr('bananas', (57.0, G.y(57, 17) + .74, 17.0), .4, 1.2); pr('garden_gnome', (80.6, G.y(80.6, 21.2), 21.2), -1.9); pr('tree_stump_01', (63.4, G.y(63.4, 24.4), 24.4), .4); pr('wooden_crate_01', (55.2, 0, 26.0), .2); pr('wooden_crate_02', (55.0, 0, 25.1), .5); pr('bananas', (55.2, .62, 26.0), 1.4); pr('watering_can_metal_01', (58.8, G.y(58.8, 15.2), 15.2), 2)
    dry = lambda x, z, k=.35: 54.6 < x < 81 - (abs(z - 11) < 9) * 1.4 and 2.6 < z < 27.4 and G.r[int(round(z)), int(round(x))] > 1.12 and G.W[int(round(z)), int(round(x))][0] < k and not (x < 57.4 and 15 < z < 25) and not (60.8 < x < 67.2 and z > 25)
    scatter(L, G, ('weed_plant_02', 'fern_far', 'weed_plant_02'), 120, dry, rng, (.9, 1.7), 0, .45); scatter(L, G, ('fern_far', 'shrub_03', 'weed_plant_02'), 46, dry, rng, (1.5, 2.6), 0, 1.0); scatter(L, G, ('calathea_solo', 'calathea_orbifolia_01'), 12, dry, rng, (1.1, 1.7), 0, 2.2); scatter(L, G, ('reed_clump',), 16, lambda x, z: .74 < G.r[int(round(z)), int(round(x))] < 1.0 and not (z > 8.4 and z < 13.6 and x > 77), rng, (.8, 1.3), .02, .8)
    # ---- the way in from the Tank, the sign, and the lamps for the evening
    sign((57.0, 3.3, 27.845), (0, 0, -1), 2.2, 'sb_tunnel', CAN, AMB); sign((69.6, 3.4, 27.845), (0, 0, -1), 2.6, 'sb_shaft', CAN, AQU); L.box((53.8, 4.6, 15.8), (54.25, 5.05, 24.2), 'metal_green', 'metal', bevel=.03); panel(72.6, 1.65, 27.845, (0, 0, -1), 2.6, 1.56, 'climb', CAN, 'sb_climb', 2.4, GRN)
    for x, z in ((58.4, 26.9), (74.6, 27.0), (54.9, 13.2)): L.tube([(x, 0, z), (x, 2.3, z)], .05, 'metal_green', 'climb', seg=9, cseg=6); glow_globe(L, A(x, 2.45, z), .16, CAN, (1, .80, .50), 2.6); L.light((x, 2.45, z), (.16,), 34, (1, .80, .50), CAN, 'point')
    for i, p in enumerate(RINGS): L.mark('ring', p, 0, slot=i)
    return G
def shaft(L, sign):
    """Seventeen metres of moving air. Its fan sits in a drum in the floor, under bars."""
    cx, cz = WIND; L.lathe((cx, 0, cz), [(3.62, 0), (3.62, .40), (3.44, .55), (3.26, .55), (3.26, .04), (0, .04)], 'steel_dark', seg=48, surf='metal'); L.lathe((cx, 0, cz), [(3.70, .005), (4.10, .005)][::-1], 'paint_yellow', seg=48, density=.6)
    for r in (.55, 1.25, 1.95, 2.65): L.tube([(cx + math.cos(a) * r, .53, cz + math.sin(a) * r) for a in np.linspace(0, 2 * math.pi, 33)], .018, 'steel', None, seg=5, density=.4)
    for a in np.arange(12) * math.pi / 6: L.tube([(cx + math.cos(a) * .2, .53, cz + math.sin(a) * .2), (cx + math.cos(a) * 3.28, .53, cz + math.sin(a) * 3.28)], .022, 'steel', None, seg=6, density=.4)
    k = 24; q = [A(cx, .55, cz)] + [A(cx + math.cos(a) * 3.3, .55, cz + math.sin(a) * 3.3) for a in np.arange(k) * 2 * math.pi / k]; L.collide(q, [v for i in range(k) for v in (0, 1 + (i + 1) % k, 1 + i)], 'metal', opaque=False)
    for a in np.arange(8) * math.pi / 4 + .39: L.emit(A(cx + math.cos(a) * 3.1, .30, cz + math.sin(a) * 3.1) - A(-math.sin(a), 0, math.cos(a)) * .5, A(-math.sin(a), 0, math.cos(a)) * 1.0, A(0, .14, 0), 'plain', WND, 4, AQU); L.light((cx + math.cos(a) * 2.6, .34, cz + math.sin(a) * 2.6), (.5, .5), 26, AQU, WND, dir=(0, 1, 0))
    L.mark('fan', (cx, .24, cz), 0); L.mark('fan', (cx, 16.1, cz), 0); L.mark('wind', (cx, .55, cz), 0, w=3.3, h=15.4); L.mark('bell', (cx, 15.05, cz), 0); L.lathe((cx, 16.4, cz), [(3.3, 0), (3.3, .6), (3.7, .6), (3.7, 0), (3.3, 0)], 'steel_dark', seg=40)
    for x, z in ((59.2, 29.2), (68.8, 29.2), (59.2, 38.8), (68.8, 38.8)):
        L.box((x - .20, 0, z - .20), (x + .20, 17, z + .20), 'metal_blue', 'metal', bevel=.03, density=.5); [L.tube([(x - .42, y, z), (x + .42, y, z)], .03, 'metal_grey', 'climb', seg=7, cseg=5) for y in np.arange(1.1, 11.4, .8)]
        for y in (3.4, 8.6, 13.6): s = 1 if x < 64 else -1; L.emit((x + s * .205, y - .7, z - .05), (0, 1.4, 0), (0, 0, .10), 'plain', WND, 4, AQU if y != 8.6 else (1, .78, .46)); L.light((x + s * .3, y, z), (.12, 1.4), 74, AQU if y != 8.6 else (1, .78, .46), WND, dir=(s, 0, 0))
    catwalk(L, 58.16, 36.9, 69.84, 39.84, 5.6, 'n0-.28 n.72-1', 0); catwalk(L, 58.16, 31.2, 60.3, 36.9, 5.6, 'e', 0); catwalk(L, 67.5, 30.6, 69.84, 35.4, 11.2, 'w0-.2 w.8-1 s', 0); shaft_ladder(L, (58.16, 0, 32.6), 6.4, (1, 0, 0), mat='metal_red')
    L.box((69.86, 0, 32), (70.14, 11.2, 34), 'shaftwall', 'metal'); sign((64.0, 3.5, 39.845), (0, 0, -1), 3.6, 'sb_shaft', WND, AQU, 34); L.light((64, 1.8, 38.9), (3, .3), 40, (1, .86, .66), WND)
    for x in (60.4, 67.6): gauge(L, (x, 1.6, 39.845), (0, 0, -1), .16)
    for n, p, a in (('portable_generator', (67.9, 0, 30.2), .3), ('metal_tool_chest', (60.2, 0, 39.2), math.pi), ('tool_cart', (69.0, 0, 36.4), -1.5), ('propane_tank', (58.7, 0, 30.4), 0), ('propane_tank', (58.7, 0, 31.0), 1)): L.prop(n, p, a)
def tunnel(L, sign):
    for z in (31.4, 38.6): L.box((55.4, 2.98, z - .7), (56.6, 3.06, z + .7), 'metal_cream', None, bevel=.01); L.emit((55.5, 2.976, z - .6), (1.0, 0, 0), (0, 0, 1.2), 'plain', COR, 2.6, (1, .86, .62)); L.light((56, 2.96, z), (1.0, 1.2), 62, (1, .86, .62), COR)
    L.light((56, 2.9, 35), (.4, .4), 18, (1, .30, .12), COR)
    for x, y, r, m in ((57.55, 2.6, .13, 'rust'), (57.62, 2.22, .07, 'metal_red'), (54.42, 2.72, .10, 'metal_green')): pipe_run(L, [(x, y, 28.2), (x, y, 41.8)], r, m, seg=10, climb=True)
    sign((54.155, 2.85, 35.0), (1, 0, 0), 1.6, 'sb_copy', COR, (1, .84, .46), 8); sign((57.845, 2.85, 35.0), (-1, 0, 0), 1.6, 'sb_shaft', COR, AQU, 8)
    for n, p, a in (('trashbag', (54.7, 0, 41.2), 0), ('Barrel_01', (57.3, 0, 41.2), .4), ('barrel_03', (56.6, 0, 41.4), 1), ('steel_frame_shelves_01', (54.6, 0, 38.8), math.pi / 2), ('hand_truck', (57.4, 0, 32.4), -1.5), ('cardboard_box_01', (54.8, 0, 32.4), .5)): L.prop(n, p, a)
def nest(L):
    """Somebody lived up here. They had good taste in cushions."""
    y = 11.2; pr = L.prop; L.box((70.6, y, 31.0), (75.2, y + .012, 35.2), 'velour', 'carpet', skip='y-', bevel=.005)
    for n, p, a, s in (('Sofa_01', (75.2, y, 33.2), -math.pi / 2, 1), ('coffee_table_round_01', (73.2, y, 33.0), 0, 1), ('boombox', (73.2, y + .47, 33.1), 1.3, 1), ('bananas', (73.5, y + .47, 32.7), 1, 1.2), ('wooden_bookshelf_worn', (72.8, y, 35.65), math.pi, .9), ('ArmChair_01', (72.0, y, 30.9), .5, 1), ('potted_plant_04', (75.4, y, 30.6), 1, 1.2), ('vintage_oil_lamp', (74.9, y, 35.2), 0, 1), ('binoculars', (70.9, y + .02, 34.4), 2.2, 1.1), ('garden_gnome', (75.3, y, 35.6), -2.4, 1)): pr(n, p, a, s)
    hang(L, 'art_canopy', (75.84, y + 1.7, 33.2), -math.pi / 2, 1.5); hang(L, 'art_bananas', (73.8, y + 1.7, 30.16), 0, 1.2); LX.television(L, (71.6, y, 35.4), 2.7, NST, (1, .74, .42), .9, 5)
    for i in range(9): t = i / 8; p = A(70.3 + 5.4 * t, y + 2.86 - .5 * 4 * t * (1 - t), 30.4); glow_globe(L, p, .045, NST, (1, .72, .36), 3, seg=7, rows=4); q = A(70.3 + 5.4 * t, y + 2.86 - .5 * 4 * t * (1 - t), 35.6); glow_globe(L, q, .045, NST, (1, .72, .36), 3, seg=7, rows=4)
    for x, z in ((71.6, 30.6), (74.4, 30.6), (71.6, 35.4), (74.4, 35.4)): L.light((x, y + 2.5, z), (.3,), 15, (1, .72, .40), NST, 'point')
    L.light((74.9, y + .5, 35.2), (.1,), 10, (1, .60, .26), NST, 'point')
def grotto(L):
    for k, (b, w, l, c) in enumerate((((85.4, 0, 8.6), (-.4, 1, .3), 1.1, AQU), ((84.8, 0, 8.4), (.1, 1, .4), .7, GRN), ((85.6, 0, 9.3), (-.7, .8, 0), .6, AQU), ((85.5, 0, 13.4), (-.4, 1, -.4), .9, GRN), ((82.8, 2.6, 13.6), (.2, -1, -.2), .7, AQU))): crystal(L, b, w, l, l * .16, FAL, c, 900 + k)
    L.light((85.0, 1.0, 9.0), (.12,), 34, AQU, FAL, 'point'); L.light((85.1, .8, 13.0), (.12,), 24, GRN, FAL, 'point')
    for n, p, a, s in (('wooden_crate_02', (84.9, 0, 12.0), .5, 1), ('vintage_suitcase', (83.0, 0, 8.5), .2, 1), ('rubber_duck_toy', (84.8, .46, 12.0), 2.4, 2.0), ('garden_gnome', (83.0, 0, 13.4), 2.5, 1)): L.prop(n, p, a, s)
