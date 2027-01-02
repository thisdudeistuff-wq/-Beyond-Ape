"""The Pipeworks: a city of pipes that all lead to one hall, and what hangs in the middle of it and has never stopped beating."""
from build import *
from dress import *
from place import tidy, stock
from works import *

SOD = (1.0, .56, .22); COLD = (.80, .93, 1.0); RED = (1.0, .10, .05)
VALVE = [('red', 'metal_red'), ('yellow', 'paint_yellow'), ('green', 'metal_green'), ('blue', 'metal_blue')]

def railing(L, a, b, h=1.05, mat='metal_grey'):
    a, b = A(*a), A(*b); l = np.linalg.norm(b - a); n = max(1, round(l / 1.6)); up = A(0, 1, 0)
    for k in (h, h * .55): L.tube([a + up * k, b + up * k], .022, mat, 'climb', seg=7, cseg=5)
    for i in range(n + 1): p = a + (b - a) * i / n; L.tube([p, p + up * h], .022, mat, 'climb', seg=7, cseg=5)
    d = (b - a) / l; q = np.abs(np.cross(d, up)) * .008; L.box(np.minimum(a, b) - q, np.maximum(a, b) + q + up * .12, mat, density=.5)
def catwalk(L, x0, z0, x1, z1, y, rails='', legs=0, th=.10):
    L.quad((x0, y, z1), (x1 - x0, 0, 0), (0, 0, z0 - z1), 'grate', 'metal'); L.quad((x0, y - .02, z0), (x1 - x0, 0, 0), (0, 0, z1 - z0), 'grate', 'metal')
    for a, b in (((x0, z0), (x1, z0 + .06)), ((x0, z1 - .06), (x1, z1)), ((x0, z0), (x0 + .06, z1)), ((x1 - .06, z0), (x1, z1))): L.box((a[0], y - th * 1.6, a[1]), (b[0], y + .004, b[1]), 'metal_grey', 'metal', bevel=.006, density=.6)
    n = max(1, int(max(x1 - x0, z1 - z0) / 2))
    for i in range(1, n):
        t = i / n
        if x1 - x0 > z1 - z0: L.box((x0 + (x1 - x0) * t - .03, y - .14, z0), (x0 + (x1 - x0) * t + .03, y - .02, z1), 'metal_grey', density=.4)
        else: L.box((x0, y - .14, z0 + (z1 - z0) * t - .03), (x1, y - .02, z0 + (z1 - z0) * t + .03), 'metal_grey', density=.4)
    for r in rails.split():
        e = dict(n=((x0, y, z0 + .03), (x1, y, z0 + .03)), s=((x0, y, z1 - .03), (x1, y, z1 - .03)), w=((x0 + .03, y, z0), (x0 + .03, y, z1)), e=((x1 - .03, y, z0), (x1 - .03, y, z1)))[r[0]]
        if len(r) > 1: s, t = (float(q) for q in r[1:].split('-')); a, b = A(*e[0]), A(*e[1]); e = (a + (b - a) * s, a + (b - a) * t)
        railing(L, *e)
    if legs:
        for x in np.linspace(x0 + .1, x1 - .1, max(2, int((x1 - x0) / 4) + 1)):
            for z in np.linspace(z0 + .1, z1 - .1, max(2, int((z1 - z0) / 4) + 1)): L.box((x - .05, 0, z - .05), (x + .05, y - .1, z + .05), 'metal_grey', 'climb', bevel=.01, density=.6)
def boiler(L, x, z, length, r=1.75, y=2.35):
    """Riveted horizontal boiler on concrete saddles with firebox door and gauges."""
    a, b = x - length / 2, x + length / 2; L.tube([(a, y, z), (b, y, z)], r, 'rust', 'metal', seg=28, cseg=14)
    for ex, sg in ((a, -1), (b, 1)): n = 5; L.tube([(ex + sg * .55 * math.sin(k / n * math.pi / 2), y, z) for k in range(n + 1)], r, 'rust', 'metal', seg=28, cseg=14, radii=[max(r * math.cos(k / n * math.pi / 2), .02) for k in range(n + 1)])
    for t in np.linspace(a + .3, b - .3, max(3, int(length / 1.5))):
        L.tube([(t - .06, y, z), (t + .06, y, z)], r + .025, 'steel_dark', None, seg=28, caps=True, density=.6)
        for q in np.arange(0, 2 * math.pi, math.pi / 12): c = A(t, y + math.sin(q) * (r + .025), z + math.cos(q) * (r + .025)); L.disc(c + A(0, math.sin(q), math.cos(q)) * .01, (0, math.sin(q), math.cos(q)), .022, 'steel_dark', 6, density=.3)
    for t in (a + length * .2, b - length * .2): L.box((t - .35, 0, z - r * .95), (t + .35, y - r * .72, z + r * .95), 'concrete_rough', 'concrete', bevel=.04)
    L.tube([(a - .52, y - .15, z), (a - .78, y - .15, z)], .62, 'steel_dark', 'metal', seg=22, caps=True); L.tube([(a - .78, y - .15, z), (a - .84, y - .15, z)], .52, 'rust_paint', None, seg=22, caps=True); L.emit((a - .845, y - .38, z - .22), (0, 0, .44), (0, .13, 0), 'plain', None, 3.2, (1, .34, .06)); L.light((a - 1.1, y - .3, z), (.3, .3), 26, (1, .38, .10), dir=(-1, -.2, 0))
    for k in range(3): L.lathe(A(a + 1 + k * .7, y + r - .02, z), [(.10, 0), (.10, .10), (.16, .10), (.16, .15), (.05, .17), (.05, .42)], 'steel_dark', seg=12)
def gauge(L, p, n, r=.11):
    p, u, n = on_wall(L, p, n); L.tube([p, p + n * .05], r, 'brass', None, seg=18, caps=True, density=.8); L.disc(p + n * .0515, n, r * .86, 'paint_white', 18, density=.8); L.tube([p + n * .054 - u * r * .2, p + n * .054 + u * r * .6 + A(0, r * .35, 0)], .005, 'metal_red', None, seg=4)

def shifted(L, dz, build):
    """Build something where it used to stand and put it dz further south."""
    at = L.zone_at; n = len(L.patches), len(L.col), len(L.emissive), len(L.lights), len(L.props), len(L.decals); L.zone_at = lambda x, z, y=0: at(x, z + dz, y); build(); L.zone_at = at
    for p in L.patches[n[0]:]: p.P = p.P + [0, 0, dz]
    for i in range(n[1], len(L.col)): L.col[i] = (L.col[i][0] + [0, 0, dz], *L.col[i][1:])
    for e in L.emissive[n[2]:]: e['P'] = [np.asarray(q) + [0, 0, dz] for q in e['P']]
    for l in L.lights[n[3]:]: l['pos'] = np.asarray(l['pos'], 'f8') + [0, 0, dz]
    for q in L.props[n[4]:]: q['pos'] = q['pos'] + [0, 0, dz]
def vessel(L, x, z, r, h, look, mat, zone, rng, door=True):
    """A tall iron stove. look: which way its fire door faces."""
    L.lathe((x, 0, z), [(r * 1.12, 0), (r * 1.12, .22), (r, .26), (r, h - .7), (r * .80, h - .22), (r * .30, h), (0, h + .01)], mat, seg=24, surf='metal'); [L.tube([(x, y, z), (x, y + .11, z)], r + .03, 'steel_dark', None, seg=24, caps=True, density=.5) for y in np.arange(1.9, h - .7, 1.7)]; R = roty(look); f = lambda a, b, c: A(x, 0, z) + R @ A(a, b, r + c)
    if door:
        for a, b, y0, y1 in ((-.52, -.36, .42, 1.42), (.36, .52, .42, 1.42), (-.52, .52, .30, .44), (-.52, .52, 1.40, 1.54)): q = np.array([A(a, y0, r - .16), A(b, y1, r + .09)]); L.box(A(x, 0, z) + q[0], A(x, 0, z) + q[1], 'steel_dark', 'metal', bevel=.02, R=R, at=A(x, 0, z))
        L.emit(f(-.36, .44, -.02), R @ A(.72, 0, 0), (0, .96, 0), 'plain', zone, 2.1, (1, .27, .04)); [L.tube([f(a, .44, .03), f(a, 1.40, .03)], .022, 'steel_dark', None, seg=6, density=.4) for a in np.linspace(-.27, .27, 5)]; L.light(f(0, .95, .30), (.5, .6), 62, (1, .32, .07), zone, dir=tuple(R @ A(0, -.15, 1)))
    L.tube([(x, h - .05, z), (x, 12.98, z)], r * .30, mat, 'climb', seg=14)
def bones(L, x, z, r, n, rng, y=0.0):
    """What was left over, swept into a corner."""
    for k in range(n):
        a, q = rng.uniform(0, 6.3), r * math.sqrt(rng.random()); c = A(x + math.cos(a) * q, y + .05 + max(0, .42 * (1 - q / r)) * rng.random(), z + math.sin(a) * q); d = norm(A(rng.normal(), rng.normal(0, .22), rng.normal())); l = rng.uniform(.16, .42); t = rng.uniform(.018, .034); L.tube([c - d * l / 2, c - d * l * .38, c, c + d * l * .38, c + d * l / 2], t, 'bone', None, seg=6, radii=[t * 1.5, t * .95, t * .8, t * .95, t * 1.6], caps=True, density=.4)
def tank(L, x, z, pic, zone, rng, lit=1.0, yaw=0.0):
    """A glass cell in an iron frame, full of something cloudy, with somebody in it."""
    w = .72; L.box((x - .86, 0, z - .86), (x + .86, .36, z + .86), 'steel_dark', 'metal', bevel=.03); L.box((x - .84, 2.62, z - .84), (x + .84, 2.96, z + .84), 'rust_paint', 'metal', bevel=.03); L.box((x - w, .36, z - w), (x + w, 2.62, z + w), 'void', 'glass', bevel=0)
    for a in (-1, 1):
        for b in (-1, 1): L.box((x + a * .78 - .07, .36, z + b * .78 - .07), (x + a * .78 + .07, 2.62, z + b * .78 + .07), 'metal_grey', 'climb', bevel=.012, density=.6)
    for k in range(4):
        R = roty(k * math.pi / 2); o = A(x, .37, z) + R @ A(-w, 0, w + .012); L.emit(o, R @ A(2 * w, 0, 0), (0, 2.24, 0), f'sign_pw_tank{(pic + k) % 3 + 1}' if pic >= 0 else 'sign_pw_tank0', zone, 1.05 * lit, (1, 1, 1))
        if lit > .3: L.light(A(x, 1.5, z) + R @ A(0, 0, w + .1), (1.1, 1.9), 15 * lit, (.46, 1.0, .50), zone, dir=tuple(R @ A(0, 0, 1)))
        for y in (1.0, 1.9): p = A(x, y, z) + R @ A(0, 0, w + .05); L.tube([p + R @ A(-.72, 0, 0), p + R @ A(.72, 0, 0)], .020, 'metal_grey', None, seg=6, density=.4)
    for a, r in ((-.45, .10), (.3, .15)): pipe_run(L, [(x + a, 2.9, z + a * .5), (x + a, 5.48, z + a * .5)], r, 'rust', climb=True, seg=9)
def steps(L, x0, x1, z, dz, y0, y1, n=5, along='z'):
    """Concrete steps from y0 down to y1, from a doorway at z."""
    for k in range(n - 1):
        a, b = z + dz * k / n, z + dz * (k + 1) / n; y = y0 + (y1 - y0) * (k + 1) / n; q = ((x0, a), (x1, b)) if along == 'z' else ((a, x0), (b, x1)); q = np.array(q); L.box((q[:, 0].min(), y1, q[:, 1].min()), (q[:, 0].max(), y, q[:, 1].max()), 'concrete_rough', 'concrete', bevel=.015)

def desks(L, rng, CTL):
    """Four desks full of switches and dials."""
    for x in (28.2, 30.2, 32.2, 34.2):
        L.box((x - .95, 0, 28.5), (x + .95, .82, 29.2), 'metal_cream', 'metal', bevel=.02); L.quad((x - .93, .83, 29.18), (1.86, 0, 0), (0, .34, -.52), 'steel_dark', 'metal', split=False); L.quad((x + .93, .83, 28.66 - .14), (-1.86, 0, 0), (0, .34, .14), 'metal_cream', 'metal', split=False)
        on = lambda a, t, o=0: A(x + a, .83 + .34 * t, 29.18 - .52 * t) + A(0, .837, .547) * o     # a point on the sloping desk
        for q in range(9): L.emit(on(-.75 + q * .19, .12, .004), (.045, 0, 0), (0, .03, -.045), 'plain', CTL, 2.2 if rng.random() < .5 else .1, [(1, .2, .1), (.2, 1, .3), (1, .75, .15)][rng.integers(3)])
        for q in range(4): gauge(L, on(-.66 + q * .24, .66), (0, .837, .547), .085)
        for q in range(8): c = on(-.76 + q * .115, .34); L.box(c - A(.016, .004, .016), c + A(.016, .014, .016), 'steel_dark', 'metal', density=.3); up = rng.random() < .5; L.tube([c, c + A(0, .05, .012 if up else .045)], .006, 'metal_cream', None, seg=6, caps=True, density=.3)
        for q, m in enumerate(('metal_red', 'metal_green', 'metal_red')): c = on(.42 + q * .17, .36); L.tube([c, c + A(0, .025, .016)], .038, 'steel_dark', None, seg=14, caps=True, density=.4); L.tube([c + A(0, .025, .016), c + A(0, .048, .031)], .029, m, None, seg=14, caps=True, density=.4)
        for q in range(2): c = on(.46 + q * .26, .72); L.tube([c, c + A(0, .03, .02)], .055, 'rubber', None, seg=16, caps=True, density=.4); L.box(c + A(-.006, .03, -.02), c + A(.006, .042, .055), 'metal_cream', None, density=.3)
        for a, b in ((-.90, -.03), (.03, .90)):      # access doors below, with louvres and a latch
            L.box((x + a, .14, 29.2), (x + b, .72, 29.212), 'metal_cream', 'metal', bevel=.006, density=.6); L.box((x + b - .09, .40, 29.212), (x + b - .06, .50, 29.232), 'steel_dark', 'metal', density=.4)
            for y in np.arange(.22, .36, .035): L.box((x + a + .1, y, 29.212), (x + b - .16, y + .014, 29.220), 'steel_dark', None, density=.3)
        L.box((x - .95, 0, 29.2), (x + .95, .09, 29.21), 'rubber', None, density=.5)

def make():
    L = Level('pipes', UVS); P = Plan(32, 32); rng = np.random.default_rng(4); hr = np.random.default_rng(431)
    AIR, TUN, HRT, PMP, STO, CTL, FLD, GEN, BLA, LF, CRL, PIP, SLT, TNK = range(1, 15)
    t = dict(wall='concrete', wsurf='concrete', floor='concrete_floor', fsurf='concrete', ceil='concrete_dark', trim='metal_grey', fog=.036, fogColor=(.036, .020, .012), ambience='pipes', reverb='tunnel')
    Z = {AIR: dict(t, name='Airlock', h=3.2, dado=(1.25, 'metal_green', 'metal_grey'), ambience='machine'), TUN: dict(t, name='Service Tunnels', h=3.1), HRT: dict(t, name='The Heart', h=13.0, wall='brick', ambience='boiler', reverb='hall', fog=.026, fogColor=(.070, .020, .008), dado=(2.4, 'concrete_rough', 'metal_grey')),
         PMP: dict(t, name='Pump Room', h=5.0, wall='brick', dado=(1.4, 'metal_green', 'metal_grey'), ambience='machine', reverb='hall'), STO: dict(t, name='Dead Storage', h=3.4, wall='concrete_rough', fog=.028, ambience='dark', reverb='room'), CTL: dict(t, name='Control Room', h=2.9, wall='plaster_worn', dado=(1.05, 'metal_cream', 'metal_grey'), floor='linoleum', fsurf='tile', ceil='ceiltile_d', ambience='machine', reverb='room'),
         FLD: dict(t, name='The Red Drain', h=3.1, floor_y=-1.0, wall='concrete_rough', fsurf='wet', fog=.045, fogColor=(.040, .010, .008), ambience='drip', reverb='wet'), GEN: dict(t, name='Generator Hall', h=6.0, wall='brick', dado=(1.6, 'metal_cream', 'metal_grey'), ambience='dark', reverb='hall', dark=True, fog=.04, fogColor=(.05, .02, .015)),
         BLA: dict(t, name='Blast Door', h=4.2, wall='concrete_rough', ambience='machine', reverb='hall'), LF: dict(name='Freight Lift', h=3.0, wall='steel_dark', wsurf='metal', floor='grate', fsurf='metal', ceil='steel_dark', fog=.03, fogColor=(.08, .07, .05), ambience='machine', reverb='metal', trim='steel_dark', casing=False), CRL: dict(t, name='The Crawl', h=1.25, wall='rust', wsurf='metal', floor='grate', fsurf='metal', ceil='rust', ambience='dark', reverb='metal', fog=.08, casing=False),
         PIP: dict(t, name='The Throat', h=3.2, wall='concrete_rough', floor='rust', fsurf='metal', ambience='pipes', reverb='metal', fog=.040, fogColor=(.045, .018, .008)), SLT: dict(t, name='The Boning Room', h=5.0, wall='plaster_worn', dado=(2.3, 'pooltile', 'steel_dark'), fsurf='wet', ambience='drip', reverb='hall', fog=.030, fogColor=(.040, .016, .012)), TNK: dict(t, name='The Tanks', h=5.5, wall='concrete_rough', ambience='dark', reverb='hall', fog=.034, fogColor=(.016, .036, .018))}
    L.zdefs = Z; C = lambda x0, z0, x1, z1, k: P.z.__setitem__((slice(z0, z1), slice(x0, x1)), k); D = P.wall
    for r in ((9, 7, 24, 9), (22, 9, 24, 31), (21, 13, 22, 15), (9, 13, 11, 15), (4, 9, 6, 11), (4, 21, 11, 23), (19, 21, 22, 23), (28, 11, 30, 16), (15, 29, 22, 31)): C(*r, TUN)
    for r in ((6, 27, 22, 29), (11, 20, 13, 27), (2, 17, 4, 26)): C(*r, PIP)
    for r in ((1, 26, 6, 31, AIR), (11, 9, 21, 20, HRT), (1, 1, 9, 9, PMP), (12, 1, 22, 7, SLT), (24, 1, 31, 11, TNK), (13, 20, 19, 24, CTL), (1, 11, 9, 17, FLD), (24, 16, 31, 23, GEN), (25, 24, 31, 28, BLA), (27, 28, 29, 30, LF), (9, 29, 15, 31, STO)): P.room(*r)
    for r in ((10, 9, 11, 13), (20, 23, 21, 27), (26, 11, 27, 16)): C(*r, CRL)
    C(24, 26, 25, 27, TUN); C(28, 23, 29, 24, TUN); D(13, 29, 22, 29, 'wall')
    for a in ((2, 26, 4, 26), (6, 27, 6, 29), (11, 29, 13, 29), (11, 20, 13, 20), (15, 9, 17, 9), (21, 13, 21, 15), (11, 13, 11, 15), (9, 13, 9, 15), (4, 11, 6, 11), (2, 17, 4, 17), (28, 24, 29, 24), (28, 28, 29, 28), (27, 28, 28, 28), (25, 26, 25, 27)): D(*a, None)
    for a in ((9, 7, 9, 8), (5, 9, 6, 9), (13, 7, 14, 7), (19, 7, 20, 7), (24, 7, 24, 8), (24, 10, 24, 11), (24, 18, 24, 19), (24, 21, 24, 22), (28, 23, 29, 23), (24, 26, 24, 27), (28, 16, 29, 16), (15, 30, 15, 31)): D(*a, 'wide')
    for a in ((28, 11, 29, 11), (13, 22, 13, 23), (19, 21, 19, 22)): D(*a, 'door')
    for a in ((10, 9, 11, 9), (10, 13, 11, 13), (20, 23, 21, 23), (20, 27, 21, 27), (26, 11, 27, 11), (26, 16, 27, 16)): D(*a, 'vent')
    D(14, 20, 18, 20, 'window'); P.build(L, Z, t=.36)

    # ================================================================ lamps
    def tube_light(x, y, z, rot, col=COLD, p=42, on=True, zone=None):
        w, d = (1.25, .12) if not rot else (.12, 1.25); L.box((x - w / 2 - .02, y, z - d / 2 - .02), (x + w / 2 + .02, y + .07, z + d / 2 + .02), 'metal_cream', bevel=.012, density=.6); L.emit((x - w / 2, y - .002, z - d / 2), (w, 0, 0), (0, 0, d), 'plain', zone, 2.4 if on else .02, col)
        if on: L.light((x, y - .02, z), (w, d), p, col, zone); L.light((x, y + .12, z), (w, d), p * .16, col, zone, dir=(0, 1, 0))
        for s in (-.45, .45): L.tube([(x + (0 if rot else s), y + .07, z + (s if rot else 0)), (x + (0 if rot else s), Z[P.zone(x, z)]['h'], z + (s if rot else 0))], .008, 'steel_dark', None, seg=5, density=.4)
    def bulkhead(p, n, col, pw, zone=None):
        p, u, n = on_wall(L, p, n); L.tube([p, p + n * .05], .13, 'steel_dark', None, seg=14, caps=True, density=.7); q = p + n * .052; glow_globe(L, q + n * .035, .085, P.zone(*(q + n * .3)[[0, 2]]) if zone is None else zone, col, 2.6, 8, 4)
        for s in (-1, 0, 1): L.tube([q + u * s * .06 - A(0, .11, 0), q + u * s * .07 - A(0, .06, 0) + n * .10, q + u * s * .07 + A(0, .06, 0) + n * .10, q + u * s * .06 + A(0, .11, 0)], .006, 'steel_dark', None, seg=5, density=.4)
        L.light(p + n * .36, (.10,), pw, col, zone, 'point')
    def crown(x, z, d, col=SOD, pw=30, on=True):
        """A caged lamp at the top of a walk-through pipe."""
        y = CY + CR - .05; e = A(*d) * .24 + np.cross(UP, A(*d)) * .09; c = A(x, y, z); L.box(c - np.abs(e) - UP * .06, c + np.abs(e), 'steel_dark', None, bevel=.01, density=.5); q = np.abs(e) * .8; L.emit(c - q - UP * .063, (2 * q[0], 0, 0), (0, 0, 2 * q[2]), 'plain', PIP, 2.5 if on else .03, col); L.light(c - UP * .10, (2 * q[0], 2 * q[2]), pw, col, PIP) if on else None
    GRN = (.45, 1.0, .72)

    # ================================================================ the pipes you walk through
    pipe_run2(L, (11.82, 0, 56), (21.6, 0, 56), 'rust', 3.2); pipe_run2(L, (26.4, 0, 56), (39.6, 0, 56), 'rust_paint', 3.2); pipe_run2(L, (24, 0, 46.4), (24, 0, 53.6), 'rust', 3.2); pipe_run2(L, (24, 0, 39.82), (24, 0, 41.6), 'rust', 3.2); pipe_run2(L, (6, 0, 46.4), (6, 0, 52.18), 'rust_paint', 3.2); pipe_run2(L, (6, 0, 33.82), (6, 0, 41.6), 'rust', 3.2)
    for x, on in ((14.2, 1), (19.4, 0), (28.6, 1), (33.0, 0), (37.4, 1)): crown(x, 56, (1, 0, 0), SOD, 34, on)
    for x, z, on in ((24, 50, 1), (6, 49.4, 0), (6, 37.4, 1)): crown(x, z, (0, 0, 1), SOD if z != 37.4 else RED, 34 if z != 37.4 else 26, on)
    for x, z, r, c, p in ((24, 56, 0, COLD, 54), (42, 56, 1, SOD, 54), (24, 44, 1, SOD, 60), (6, 44, 0, COLD, 50)): tube_light(x, 2.78, z, r, c, p)
    for a, b, k in (((12, 0, 56), (21.4, 0, 56), 3), ((26.6, 0, 56), (39.4, 0, 56), 5), ((24, 0, 46.6), (24, 0, 53.4), 4), ((6, 0, 34), (6, 0, 41.4), 5), ((6, 0, 46.6), (6, 0, 52), 1)):      # what has grown along the inside
        f = inside(a, b); l = math.dist(a, b); arc = (math.pi + 2 * CUT) * CR
        for i in range(k): growth(L, f, l * (i + .5) / k + hr.uniform(-.5, .5), arc * hr.choice((.24, .33, .68, .76)) + hr.uniform(-.2, .2), hr.uniform(.7, 1.35), hr, PIP, lit=.9 if i == k // 2 and k > 1 else 0, n=6)
        for i in range(k): vein(L, f, hr.uniform(.5, l - .5), hr.uniform(.3, arc - .3), hr.choice((0, math.pi)) + hr.normal(0, .3), 4.5, .045, hr, 'gut', .8, .24)

    # ================================================================ the tunnels: every wall is pipes
    T = lambda a, b, n, lo=.22, hi=2.60, full=1.0: rack(L, (a[0], 0, a[1]), (b[0], 0, b[1]), n, rng, lo, hi, None, full)
    N_, S_, E_, W_ = (0, 0, 1), (0, 0, -1), (-1, 0, 0), (1, 0, 0)      # the way a wall on that side faces
    for a, b in ((18.4, 25.7), (28.3, 37.7), (40.3, 47.6)): T((a, 14.18), (b, 14.18), N_)
    for a, b, lo in ((22.4, 29.6, .22), (34.4, 43.9, 1.35)): T((a, 17.82), (b, 17.82), S_, lo)
    for a, b, lo in ((18.4, 25.5, .22), (30.5, 41.5, .22), (46.5, 53.5, 1.2)): T((44.18, a), (44.18, b), W_, lo)
    for a, b, lo in ((22.4, 35.6, 1.45), (44.4, 51.6, .22), (54.4, 61.6, 1.3)): T((47.82, a), (47.82, b), E_, lo)
    T((8.4, 42.18), (21.5, 42.18), N_, 1.2); T((8.4, 45.82), (21.5, 45.82), S_); T((38.4, 45.82), (39.8, 45.82), S_); T((30.4, 58.18), (43.6, 58.18), N_); T((30.4, 61.82), (43.6, 61.82), S_, 1.5); T((8.18, 18.4), (8.18, 21.6), W_); T((11.82, 18.4), (11.82, 21.6), E_, 1.2); T((56.18, 22.5), (56.18, 31.5), W_); T((59.82, 22.5), (59.82, 31.5), E_, 1.4); T((18.4, 29.82), (21.6, 29.82), S_)
    for a, b, w in (((18.3, 0, 15.3), (30, 0, 15.3), 1.1), ((34, 0, 16.7), (47.7, 0, 16.7), 1.1), ((45.3, 0, 18.3), (45.3, 0, 41.7), 1.2), ((46.8, 0, 44), (46.8, 0, 61.7), .9), ((8.3, 0, 44.6), (21.6, 0, 44.6), 1.0), ((30.3, 0, 59.3), (44, 0, 59.3), 1.0), ((58.6, 0, 22.3), (58.6, 0, 31.7), .9)): overhead(L, a, b, rng, 3.1, w)
    for x, z, r, c, on in ((21, 16.9, 0, COLD, 1), (27, 16.9, 0, SOD, 1), (37, 15.0, 0, SOD, 0), (43, 15.0, 0, COLD, 1), (46.9, 20.5, 1, SOD, 1), (46.9, 28, 1, COLD, 1), (46.9, 35, 1, SOD, 0), (46.9, 40.5, 1, SOD, 1), (45.3, 47, 1, COLD, 0), (45.3, 53, 1, SOD, 1), (45.3, 60, 1, COLD, 1), (12, 43.2, 0, SOD, 1), (18, 43.2, 0, COLD, 0), (40.6, 44, 0, COLD, 1), (34, 60.9, 0, SOD, 1), (40, 60.9, 0, COLD, 0), (10, 20, 1, SOD, 1), (57.2, 25, 1, SOD, 1), (20, 27.2, 0, RED, 1), (43, 28, 1, RED, 1)): tube_light(x, 2.84, z, r, c, 78 if c != RED else 30, bool(on))
    for (x0, z0, x1, z1), hot in (((18.4, 15.6, 47.6, 16.4), (22, 30)), ((45.6, 18.4, 46.4, 61.6), (31, 41)), ((8.4, 43.6, 21.6, 44.4), (14, 18)), ((30.4, 59.6, 43.8, 60.4), (99, 99))):     # gratings down the middle, and what is under them
        along = x1 - x0 > z1 - z0
        for a, b in zip(np.arange(x0 if along else z0, x1 if along else z1, 2.0), list(np.arange(x0 if along else z0, x1 if along else z1, 2.0)[1:]) + [x1 if along else z1]):
            q = (a, z0, b, z1) if along else (x0, a, x1, b); glow = hot[0] <= (a + b) / 2 <= hot[1]; L.quad((q[0], .020, q[3]), (q[2] - q[0], 0, 0), (0, 0, q[1] - q[3]), 'grate', None, TUN, split=False)
            if glow: L.emit((q[0], .007, q[3]), (q[2] - q[0], 0, 0), (0, 0, q[1] - q[3]), 'plain', TUN, .85, (1, .20, .03)); L.light(((q[0] + q[2]) / 2, .05, (q[1] + q[3]) / 2), (q[2] - q[0], q[3] - q[1]), 15, (1, .26, .05), TUN, dir=(0, 1, 0))
            else: L.quad((q[0], .007, q[3]), (q[2] - q[0], 0, 0), (0, 0, q[1] - q[3]), 'void', None, TUN, split=False)
        for s in (0, 1): e = (x0, .0, z0 - .03 + s * (z1 - z0 + .03), x1, .026, z0 + s * (z1 - z0 + .03)) if along else (x0 - .03 + s * (x1 - x0 + .03), .0, z0, x0 + s * (x1 - x0 + .03), .026, z1); L.box(e[:3], e[3:], 'steel_dark', None, density=.4, skip='y-')

    # ================================================================ the Heart  x 22..42, z 18..40
    c = A(32, 0, 29); L.lathe(c, [(3.35, 0), (3.35, .30), (3.20, .36), (0, .361)], 'concrete_rough', seg=30, surf='concrete'); ribs(L, c, hr); L.mark('heart', (32, 3.75, 29.0), 0)
    for x0, z0, x1, z1 in ((27.1, 24.1, 36.9, 25.3), (27.1, 32.7, 36.9, 33.9), (27.1, 25.3, 28.3, 32.7), (35.7, 25.3, 36.9, 32.7)):       # the fire under it
        L.quad((x0, .026, z1), (x1 - x0, 0, 0), (0, 0, z0 - z1), 'grate', None, HRT); L.emit((x0, .009, z1), (x1 - x0, 0, 0), (0, 0, z0 - z1), 'plain', HRT, 1.5, (1, .19, .025)); L.light(((x0 + x1) / 2, .07, (z0 + z1) / 2), (x1 - x0 - .1, z1 - z0 - .1), 150, (1, .19, .035), HRT, dir=(0, 1, 0))
        for s in (0, 1): L.box((x0, 0, z0 - .04 + s * (z1 - z0 + .04)), (x1, .034, z0 + s * (z1 - z0 + .04)), 'steel_dark', None, density=.5); L.box((x0 - .04 + s * (x1 - x0 + .04), 0, z0), (x0 + s * (x1 - x0 + .04), .034, z1), 'steel_dark', None, density=.5)
    L.light((32, 3.8, 29), (.5,), 210, (1, .20, .05), HRT, 'point'); L.light((32, 1.3, 30.6), (1.6, 1.6), 60, (1, .24, .05), HRT, dir=(0, -1, 0))
    for k, (x, z, look) in enumerate(((26.0, 21.9, .8), (38.0, 21.9, -.8), (38.6, 37.2, -2.2))): vessel(L, x, z, 1.15, (7.4, 8.1, 7.6)[k], look, ('rust', 'metal_green', 'rust')[k], HRT, rng)
    big = [((31.6, 8.3, 26.4), (22.18, 8.9, 27.5), .44), ((32.4, 8.0, 26.4), (41.82, 8.4, 27.2), .44), ((31.3, 9.4, 26.1), (22.18, 10.8, 33.5), .34), ((32.7, 9.2, 26.1), (41.82, 10.6, 34.2), .34), ((32, 9.9, 26.0), (32, 10.6, 39.82), .40), ((32, 7.6, 25.9), (30.4, 9.6, 18.18), .36), ((32.3, 11.0, 25.6), (37.5, 11.6, 18.18), .28)]
    for a, b, r in big:      # the great pipes, and what holds on to them
        q = split(a, b, 3.0); L.tube(q, r, 'rust', 'climb', seg=16, cseg=8); d = norm(A(*b) - A(*a)); [L.tube([p - d * .05, p + d * .05], r * 1.2, 'steel_dark', None, seg=16, caps=True, density=.6) for p in q[1:]]; wound(L, a, A(*a) + (A(*b) - A(*a)) * .72, r, hr, 3, .30, 'gut', .085); strands(L, a, A(32, 6.4, 28), hr, 4, .25, 'sinew', .022); [cable(L, q[1] - UP * r, q[1] - UP * (r + hr.uniform(.7, 1.9)) + A(hr.normal(0, .1), 0, 0), .0, .020, 'gut') for _ in range(2)]
    for s in (-1, 1): [L.tube([A(32 + s * .25, 4.7, 29), A(32 + s * (.5 + .2 * k), 5.9 + .3 * k, 28.6 - .3 * k), A(32 + s * (.35 + .1 * k), 7.3 + .4 * k, 27.2), A(32 + s * .3, 8.3 + .3 * k, 26.3)], .13, 'gut', None, seg=9, bend=.5, radii=None, density=.6) for k in range(3)]; strands(L, (32 + s * .8, 3.9, 29), (32 + s * 2.2, 3.6, 28.6), hr, 7, .55, 'sinew', .020)
    for k in range(7): cable(L, (32 + hr.normal(0, .3), 2.9, 29 + hr.normal(0, .25)), (32 + hr.normal(0, .5), .36, 29 + hr.normal(0, .5)), 0, hr.uniform(.012, .035), 'gut')
    pool(L, 32, 29, 3.0, hr, .363, FRESH, 4); pool(L, 32.3, 31.4, 1.7, hr, .363); pool(L, 32, 34.8, 2.2, hr); catwalk(L, 22.2, 18.2, 24.2, 31.0, 4.2, 'e0.0-0.36 e0.48-1', 1); catwalk(L, 24.2, 18.2, 40.0, 19.8, 4.2, 's0-0.44 s0.56-1', 1); catwalk(L, 40.0, 18.2, 41.8, 33.0, 4.2, 'w0.11-0.34 w0.44-1', 1); catwalk(L, 24.2, 22.7, 40.0, 24.3, 6.1, 'n s')
    shaft_ladder(L, (22.18, 0, 31.5), 5.2, (1, 0, 0)); shaft_ladder(L, (41.82, 0, 33.5), 5.2, (-1, 0, 0)); shaft_ladder(L, (24.30, 4.2, 23.5), 7.0, (-1, 0, 0)); shaft_ladder(L, (39.90, 4.2, 23.5), 7.0, (1, 0, 0))
    for x in (28.2, 35.8): [L.tube([(x, 6.0, z), (x, 12.98, z)], .03, 'steel_dark', 'climb', seg=6) for z in (22.75, 24.25)]
    for x, z, l in ((27.2, 27.0, 7.6), (36.9, 27.6, 8.2), (29.4, 35.6, 8.4), (35.2, 35.2, 7.0), (24.6, 33.2, 8.0), (39.5, 30.4, 7.3), (30.6, 20.9, 7.9), (33.6, 37.6, 7.6)): chain(L, x, z, 13.0, l, link=.075)
    for x, z, d, s in ((28.2, 30.6, 8.6, 1.1), (36.1, 31.4, 9.3, 1.1), (28.9, 37.3, 9.9, 1.0), (35.0, 38.0, 8.9, 1.05), (39.4, 26.0, 9.6, 1.1), (25.0, 28.6, 9.9, 1.0)): wrapped(L, x, 13.0, z, d, hr, s); pool(L, x, z, 1.1, hr, 0, FRESH, 1)
    for x0, z0, x1, z1, n in ((22.4, 18.18, 41.6, 18.18, N_), (22.18, 32.6, 22.18, 39.6, W_), (41.82, 34.4, 41.82, 39.6, E_)):        # pipes up the walls
        l = math.hypot(x1 - x0, z1 - z0); d = A(x1 - x0, 0, z1 - z0) / l; s = .4
        while s < l - .4:
            r = float(rng.choice((.07, .10, .15, .21))); p = A(x0, 0, z0) + d * s + A(*n) * (r + .06); lo = 3.3 if n == N_ and 29.4 < p[0] < 34.6 else 0
            L.tube([p + UP * y for y in np.linspace(lo, 12.98, 4)], r, str(rng.choice(('rust', 'metal_grey', 'steel_dark', 'metal_green'))), 'climb', seg=10, cseg=5); [L.tube([p + UP * (y - .03), p + UP * (y + .03)], r * 1.28, 'steel_dark', None, seg=10, caps=True, density=.5) for y in np.arange(2.2 + rng.uniform(0, 1), 12, 3.3)]; s += 2 * r + float(rng.choice((.10, .35, 1.1, 2.2)))
    for x, z in ((26.6, 30.5), (37.4, 30.5)):      # two bay lamps, high up in the smoke
        L.tube([(x, 13, z), (x, 11.2, z)], .012, 'steel_dark', None, seg=5); L.lathe((x, 10.75, z), [(.36, 0), (.33, .10), (.14, .34), (.08, .48), (0, .5)], 'metal_green', seg=16); L.emit((x - .15, 10.77, z - .15), (.30, 0, 0), (0, 0, .30), 'plain', HRT, 5, SOD); L.light((x, 10.7, z), (.5, .5), 150, SOD, HRT)
    L.prop('garden_gnome', (38.0, 8.12, 21.9), math.pi) if False else L.prop('garden_gnome', (41.2, 4.2, 18.7), math.pi * .75)
    for o, u, n, k in (((22.18, 0, 26), (0, 0, -6), (1, 0, 0), 4), ((41.82, 0, 25), (0, 0, -5), (-1, 0, 0), 3), ((26.5, 0, 39.82), (11, 0, 0), (0, 0, -1), 4)):
        f = face(o, u, (0, 9, 0), n); [growth(L, f, np.linalg.norm(u) * (i + .5) / k, hr.uniform(5.4, 7.2) if n[2] else hr.uniform(1.2, 3.4), hr.uniform(1.2, 2.0), hr, HRT, lit=1.1 if i % 2 else 0) for i in range(k)]

    # ================================================================ the Pump Room  x 2..18, z 2..18
    for k, x in enumerate((4.6, 8.2, 11.8, 15.4)):
        L.box((x - .8, 0, 7.2), (x + .8, .28, 10.4), 'concrete_rough', 'concrete', bevel=.03); L.tube([(x, .95, 7.5), (x, .95, 9.1)], .46, VALVE[k][1], 'metal', seg=20, caps=True); L.tube([(x, .95, 9.1), (x, .95, 9.5)], .24, 'steel_dark', 'metal', seg=16, caps=True); L.tube([(x, .95, 9.5), (x, .95, 10.0)], .58, 'rust', 'metal', seg=20, caps=True); [L.box((x - .5, .28, z - .08), (x + .5, .6, z + .08), 'steel_dark', 'metal', bevel=.01) for z in (7.9, 8.8)]
        for a in np.arange(0, 6.28, .524): L.box((x + math.cos(a) * .47 - .012, .95 + math.sin(a) * .47 - .012, 7.55), (x + math.cos(a) * .47 + .012, .95 + math.sin(a) * .47 + .012, 9.05), VALVE[k][1], density=.3)
        pipe_run(L, [(x, 1.5, 9.75), (x, 4.3, 9.75), (x, 4.3, 2.3)], .16, 'rust', climb=True, seg=12); pipe_run(L, [(x, .95, 10.0), (x, .95, 11.4), (x, .02, 11.4)], .2, 'metal_grey', seg=14); gauge(L, (x + .165, 1.9, 9.75), (1, 0, 0))
    pipe_run(L, [(2.4, 3.4, 2.5), (17.6, 3.4, 2.5)], .26, 'metal_green', seg=16, climb=True); pipe_run(L, [(17.5, 2.6, 2.6), (17.5, 2.6, 13.2)], .14, 'metal_red', climb=True)
    L.lathe((4.4, 0, 12.6), [(1.4, 0), (1.4, .12), (1.3, .14), (1.3, 3.0), (1.05, 3.3), (.3, 3.45), (0, 3.46)], 'rust', seg=26, surf='metal'); L.lathe((8.0, 0, 15.6), [(1.1, 0), (1.1, .12), (1.0, .14), (1.0, 2.4), (.8, 2.65), (0, 2.75)], 'metal_cream', seg=24, surf='metal')
    for x, z in ((4.5, 5.5), (13, 5.5), (8.0, 12.6), (15, 15.0)): tube_light(x, 4.0, z, 0, COLD, 120, on=True); L.lights[-2]['flick'] = int(x == 15)
    x, z = 13.2, 14.2; lay(L, 'old_bed_frame', x, z, roty(.35)); L.tube([(x, 5, z), (x, 2.62, z)], .010, 'rubber', None, seg=5); L.lathe((x, 2.40, z), [(.30, 0), (.27, .07), (.12, .19), (.05, .23), (.02, .26)], 'metal_green', seg=18, surf='metal'); L.disc((x, 2.415, z), (0, -1, 0), .27, 'paint_white', 18); glow_globe(L, (x, 2.43, z), .06, PMP, (1, .9, .7), 5, 8, 4); L.light((x, 2.36, z), (.16, .16), 78, (1, .88, .66), PMP); L.lights[-1]['flick'] = 1; surgery = L.lights[-1]
    for a, d in ((.35, .95), (.35 + math.pi, .95)): cable(L, (x + math.sin(a) * d, .52, z + math.cos(a) * d), (x + math.sin(a) * d + .5, .02, z + math.cos(a) * d + .3), .06, .012, 'hide')
    pool(L, x, z, 2.7, hr); pool(L, x + .9, z - .8, 1.4, hr); dragged(L, (x - .2, z - 1.2), (x - 1.4, z - 3.6), seed=21); lay(L, 'metal_tool_chest', x + 1.5, z + .5, roty(-1.4)); lay(L, 'wheelchair_01', x - 1.7, z + .9, roty(2.2)); T((17.82, 2.6), (17.82, 13.6), E_, 2.1, 4.4); T((2.4, 2.18), (17.6, 2.18), N_, 3.6, 4.7)
    f = face((17.82, 0, 17.6), (0, 0, -3), (0, 5, 0), (-1, 0, 0)); growth(L, f, .9, 2.6, 1.6, hr, PMP, .9)

    # ================================================================ the Red Drain  x 2..18, z 22..34, a metre down
    steps(L, 4.3, 7.7, 33.82, -2.3, 0, -1); steps(L, 8.2, 11.8, 22.18, 2.3, 0, -1); steps(L, 26.2, 29.8, 17.82, -2.3, 0, -1, along='x'); L.water.append(dict(x0=2, z0=22, x1=18, z1=34, y=-.34, kind='blood', zone=FLD))
    for x, z in ((6.2, 26.6), (6.2, 30.0), (12.6, 26.6), (12.6, 30.6)): L.box((x - .32, -1, z - .32), (x + .32, 3.1, z + .32), 'concrete_rough', 'concrete', bevel=.03); pipe_run(L, [(x + .44, -1, z + .1), (x + .44, 3.08, z + .1)], .09, 'rust', climb=True, seg=9); g = face((x - .32, -1, z + .33), (.64, 0, 0), (0, 4.1, 0), (0, 0, 1)); [vein(L, g, hr.uniform(.1, .5), .3, math.pi / 2, 3.4, .035, hr, 'gut', .2, .2) for _ in range(2)]
    overhead(L, (2.4, 0, 24.4), (17.6, 0, 24.4), rng, 3.1, 1.6); overhead(L, (2.4, 0, 31.9), (17.6, 0, 31.9), rng, 3.1, 1.3); T((2.18, 22.6), (2.18, 26.6), W_, -.6, 2.5); T((17.82, 22.5), (17.82, 25.6), E_, .2, 2.5); pipe_run(L, [(2.1, .2, 32.6), (4.9, .2, 32.6), (4.9, -1, 32.6)], .24, 'rust', climb=True, seg=12); pipe_run(L, [(13.2, 3.08, 28.6), (13.2, 1.0, 28.6)], .30, 'rust', climb=True, seg=14); [cable(L, (13.2 + hr.normal(0, .1), 1.0, 28.6 + hr.normal(0, .1)), (13.2 + hr.normal(0, .12), -.34, 28.6 + hr.normal(0, .12)), 0, .030, 'gut') for _ in range(5)]
    for x, z, d, s in ((9.3, 28.6, 1.35, 1.0), (15.4, 32.2, 1.2, .95), (4.0, 24.2, 1.45, 1.0), (15.6, 24.4, 1.1, 1.0)): wrapped(L, x, 3.1, z, d, hr, s, stain=False)
    for x, z, a in ((10.6, 31.6, .6), (3.6, 29.4, 1.9)): bundle(L, x, -.50, z, a, hr)
    tube_light(9.4, 2.84, 27.4, 0, COLD, 56, zone=FLD); L.lights[-2]['flick'] = 1; L.light((4.2, 2.9, 33.0), (.3, .12), 20, RED, FLD); f = face((18 - .18, -1, 33.6), (0, 0, -3.2), (0, 4, 0), (-1, 0, 0)); growth(L, f, 1.5, 2.4, 1.7, hr, FLD, 1.2); f = face((2.2, 0, 22.18), (5.6, 0, 0), (0, 3, 0), (0, 0, 1)); growth(L, f, 2.6, 1.5, 1.6, hr, FLD, 1.2); f = face((8.6, 0, 33.82), (9, 0, 0), (0, 3, 0), (0, 0, -1)); growth(L, f, 2.4, 1.6, 1.5, hr, FLD, 1.0); growth(L, f, 6.4, 1.1, 1.2, hr, FLD)

    # ================================================================ the Boning Room  x 24..44, z 2..14
    x0, x1, z0, z1, y = 27, 41, 5, 11, 4.40; L.tube([(34, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1), (x0, y, z0), (34, y, z0)], .045, 'steel_dark', 'climb', seg=8, bend=1.5, cseg=5)
    for a in np.arange(x0 + 1, x1, 2.4): [L.tube([(a, y + .04, b), (a, 4.99, b)], .018, 'steel_dark', None, seg=6, density=.4) for b in (z0, z1)]
    L.mark('hookline', (34, y, 8), 0, hx=7.0, hz=3.0, r=1.5, n=9)
    for x, k in ((31.0, 0), (37.0, 1)):       # the tables
        L.box((x - 1.15, .84, 7.45), (x + 1.15, .90, 8.55), 'steel', 'metal', bevel=.02); [L.box((x + a - .04, 0, 8 + b - .04), (x + a + .04, .84, 8 + b + .04), 'steel_dark', 'metal', density=.5) for a in (-1.05, 1.05) for b in (-.45, .45)]; L.box((x - 1.05, .28, 7.55), (x + 1.05, .31, 8.45), 'steel_dark', 'metal', density=.5); pool(L, x, 8, 2.2, hr); floor_decal(L, x + (.3 if k else -.2), 8, 1.0, 'stain0', k * 2, .903, .97, .95, FRESH)
        L.tube([(x, 5, 8), (x, 2.5, 8)], .010, 'rubber', None, seg=5); L.lathe((x, 2.28, 8), [(.30, 0), (.27, .07), (.12, .19), (.05, .23), (.02, .26)], 'metal_grey', seg=16, surf='metal'); glow_globe(L, (x, 2.31, 8), .06, SLT, (1, .92, .8), 5, 8, 4); L.light((x, 2.24, 8), (.16, .16), 120 if k == 0 else 90, (1, .90, .74), SLT)
    bundle(L, 31.0, .90, 8, math.pi / 2 + .05, hr, .95)
    for k, (px, pz, yw) in enumerate(((36.4, 7.85, .3), (37.1, 8.2, 1.2), (37.7, 7.8, 2.0))): c_ = A(px, .915, pz); d = roty(yw) @ A(1, 0, 0); q = np.cross(UP, d); L.tube([c_ - d * .22, c_ - d * .05], .018, 'rubber', None, seg=6, caps=True, density=.4); L.box(c_ - A(0, .004, .045 - .02 * k), c_ + A(.30 - .05 * k, .004, .045 - .02 * k), 'steel', None, R=roty(yw), at=c_, density=.4)
    for vx, vz in ((25.3, 3.5), (42.4, 3.4)):       # the vats
        for a, b in (((-.9, -.9), (.9, -.8)), ((-.9, .8), (.9, .9)), ((-.9, -.8), (-.8, .8)), ((.8, -.8), (.9, .8))): L.box((vx + a[0], 0, vz + a[1]), (vx + b[0], .78, vz + b[1]), 'steel', 'metal', bevel=.012)
        L.box((vx - .8, 0, vz - .8), (vx + .8, .30, vz + .8), 'steel_dark', 'metal', skip='y-'); L.water.append(dict(x0=vx - .8, z0=vz - .8, x1=vx + .8, z1=vz + .8, y=.64, kind='blood', zone=SLT)); pool(L, vx, vz + 1.3, 1.5, hr); wrapped(L, vx, 5.0, vz, 1.05 if vx < 30 else 1.3, hr, 1.0, stain=False)
    bones(L, 43.0, 12.9, .85, 70, hr); bones(L, 25.0, 12.9, .7, 46, hr); pipe_run(L, [(24.3, 3.6, 2.5), (43.7, 3.6, 2.5)], .20, 'rust', climb=True, seg=12); T((43.82, 5.4), (43.82, 11.8), E_, 2.5, 4.6); overhead(L, (24.4, 0, 12.8), (43.6, 0, 12.8), rng, 5.0, 1.2)
    for x, zz, on in ((27, 3.6, 1), (34, 3.6, 1), (41, 3.6, 1), (29.5, 12.6, 1), (38.5, 12.6, 0)): tube_light(x, 4.62, zz, 0, COLD, 78, bool(on))
    for x in (26.2, 34, 41.8): L.light((x, .12, 9.5), (.9, .4), 42, (1, .10, .05), SLT, dir=(0, 1, 0)); L.emit((x - .45, .010, 9.72), (.9, 0, 0), (0, 0, -.44), 'plain', SLT, 1.1, (1, .07, .03))      # red light from the drain, up at what hangs over it
    for a in np.arange(25, 43, 2.0): L.quad((a, .020, 9.75), (2.0, 0, 0), (0, 0, -.5), 'grate', None, SLT, split=False); L.quad((a, .007, 9.75), (2.0, 0, 0), (0, 0, -.5), 'void', None, SLT, split=False)
    dragged(L, (27.4, 9.0), (27.0, 13.6), seed=5); dragged(L, (38.6, 8.4), (39.0, 13.6), seed=6)

    # ================================================================ the Tanks  x 48..62, z 2..22
    k = 0
    for z in (4.6, 9.0, 13.2, 17.6):
        for x in (52.0, 58.0): tank(L, x, z, k if k not in (3, 5) else -1, TNK, rng, 1.0 if k not in (3, 5) else .05); k += 1
    x, z = 55.0, 2.9      # the ninth: nobody is in it any more
    L.box((x - .86, 0, z - .7), (x + .86, .30, z + .8), 'steel_dark', 'metal', bevel=.03); L.box((x - .84, 2.62, z - .7), (x + .84, 2.96, z + .78), 'rust_paint', 'metal', bevel=.03); [L.box((x + a * .78 - .07, .30, z + .62), (x + a * .78 + .07, 2.62, z + .76), 'metal_grey', 'climb', bevel=.012) for a in (-1, 1)]; L.box((x - .78, .30, z - .68), (x + .78, 2.62, z - .60), 'rust', 'metal'); [L.box((x + a * .78 - .03, .30, z - .6), (x + a * .78 + .03, 2.62, z + .62), 'rust', 'metal') for a in (-1, 1)]; growth(L, face((x - .7, .3, z - .59), (1.4, 0, 0), (0, 2.3, 0), (0, 0, 1)), .7, 1.3, 1.3, hr, TNK, .8); strands(L, (x - .5, 2.5, z), (x + .4, .9, z + .2), hr, 9, .35)
    pool(L, x, z + 1.5, 2.1, hr, 0, (.10, .22, .07)); dragged(L, (55, 5.0), (55, 11.4), seed=8); dragged(L, (54.6, 13.0), (49.4, 15.0), seed=9); overhead(L, (55.6, 0, 2.5), (55.6, 0, 21.6), rng, 5.5, 1.6); T((61.82, 2.6), (61.82, 12.9), E_, 2.0, 4.9); T((61.82, 14.8), (61.82, 21.5), E_, 1.3, 4.9); T((48.18, 2.6), (48.18, 13.4), W_, .22, 4.4)
    for x, z, on in ((55, 20.0, 1), (55, 11.1, 0)): tube_light(x, 3.9, z, 0, COLD, 60, bool(on))

    # ================================================================ the Control Room  x 26..38, z 40..48
    shifted(L, 12, lambda: desks(L, rng, CTL))
    L.box((27.7, 2.30, 40.19), (36.3, 2.80, 40.29), 'metal_green', 'metal', bevel=.02)
    for q in range(16): lx = 28.15 + q * .515; gauge(L, (lx, 2.55, 40.29), (0, 0, 1), .15 if q % 3 else .19)
    L.box((29.0, .9, 47.70), (35.0, 2.35, 47.82), 'metal_cream', 'metal', bevel=.02); L.mark('board', (32, 1.62, 47.69), math.pi, w=5.4, h=1.25)
    for x in (26.5, 27.6): L.prop('drawer_cabinet', (x + .3, 0, 47.4), math.pi)
    L.prop('SchoolChair_01', (30.4, 0, 42.4), math.pi + .4); L.prop('SchoolChair_01', (34.0, 0, 42.2), math.pi - .3)
    for x in (28.5, 32, 35.6): troffer(L, x, 44, 2.9, False, 22, COLD, size=(1.1, .5), on=x != 35.6)
    for x, z in ((30.4, 44.6), (34.6, 43.4), (28, 46.2)): papers(L, x, z, 9, 1.3, hr)
    pool(L, 34.2, 42.6, 1.5, hr); dragged(L, (34.0, 43.2), (37.0, 43.1), seed=12)

    # ================================================================ the Generator Hall, the Blast Door and the lift are where they always were
    for z in (35.4, 39.2, 43): L.box((52, 0, z - 1.1), (58, .22, z + 1.1), 'concrete_rough', 'concrete', bevel=.03); L.tube([(52.6, 1.25, z), (55.4, 1.25, z)], .92, 'metal_blue', 'metal', seg=24, caps=True); L.tube([(55.4, 1.25, z), (55.8, 1.25, z)], .4, 'steel_dark', 'metal', seg=16); L.tube([(55.8, 1.25, z), (57.4, 1.25, z)], .72, 'metal_cream', 'metal', seg=22, caps=True); [L.box((x - .1, .22, z - .8), (x + .1, .6, z + .8), 'steel_dark', 'metal', bevel=.01) for x in (53, 55, 56.6)]; [L.tube([(x, 1.25, z), (x + .07, 1.25, z)], .95, 'steel_dark', None, seg=24, caps=True, density=.5) for x in (52.9, 54, 55.1)]; pipe_run(L, [(54, 2.1, z), (54, 5.2, z), (61.7, 5.2, z)], .17, 'rust', climb=True)
    L.prop('portable_generator', (50, 0, 45), 1.2); L.prop('utility_box_02', (61.4, 0, 33.2), -math.pi / 2); L.prop('utility_box_01', (61.5, 0, 34.8), -math.pi / 2)
    L.mark('lever', (48.24, 1.25, 34.2), math.pi / 2, group=0); L.mark('lever', (61.76, 1.25, 44.6), -math.pi / 2, group=0)
    # canister sockets on the generator plinths
    for i, z in enumerate((35.4, 39.2, 43)): L.mark('socket', (51.5, .55, z), -math.pi / 2, idx=i); L.box((51.2, 0, z - .28), (51.8, .5, z + .28), 'steel_dark', 'metal', bevel=.02)
    for x, z in ((52, 36), (58.5, 41.5)): zz = 32.25 if z < 39 else 45.75; L.prop('industrial_caged_sconce', (x, 4.6, zz), 0 if z < 39 else math.pi, 1.0); s = 1 if z < 39 else -1; L.emit((x - .05 * s, 4.58, zz + .24 * s), (.1 * s, 0, 0), (0, .12, 0), 'plain', GEN, 3.0, RED); L.light((x, 4.55, zz + .42 * s), (.08,), 64, RED, GEN, 'point')
    for x, z in ((50.5, 39), (57, 36)): L.light((x, 5.4, z), (1.2, .2), 70, COLD, GEN); L.box((x - .65, 5.42, z - .12), (x + .65, 5.5, z + .12), 'metal_cream', bevel=.012); L.emit((x - .6, 5.415, z - .1), (1.2, 0, 0), (0, 0, .2), 'fluoro', GEN, 1.0, COLD)
    T((48.18, 44.3), (48.18, 45.6), W_, .3, 4.6) if False else None; T((60.0, 32.18), (61.0, 32.18), N_, 2.4, 5.2) if False else None; overhead(L, (49.4, 0, 32.4), (49.4, 0, 45.6), rng, 6.0, 1.5); f = face((61.82, 0, 43.4), (0, 0, -7), (0, 6, 0), (-1, 0, 0)); [growth(L, f, a, b, 1.7, hr, GEN, l) for a, b, l in ((1.4, 3.4, 1.2), (4.6, 2.0, 0), (6.2, 4.2, .9))]; f = face((49, 0, 45.82), (11, 0, 0), (0, 6, 0), (0, 0, -1)); [growth(L, f, a, b, 1.5, hr, GEN, l) for a, b, l in ((3.0, 2.6, 1.0), (7.5, 3.7, 0))]
    for x, z in ((53, 50), (59.5, 53.5)): tube_light(x, 3.7, z, 0, COLD, 52, on=z > 52)
    L.light((56, 2.95, 58), (1.4, 1.4), 44, COLD, LF); L.light((56, 1.4, 59.6), (1.6, 1.2), 14, COLD, LF, dir=(0, 0, -1)); L.emit((55.4, 2.985, 57.4), (1.2, 0, 0), (0, 0, 1.2), 'fluoro', LF, 1.0, COLD)
    for x0, x1 in ((53.2, 54.18), (57.82, 58.8)): L.box((x0, 0, 55.45), (x1, 3.5, 55.84), 'concrete_rough', 'concrete', bevel=.03); L.decal((x0 + .05, .3, 55.445), (x1 - x0 - .1, 0, 0), (0, .45, 0), 'hazard') if False else None
    L.box((53.2, 3.0, 55.45), (58.8, 3.6, 55.84), 'steel_dark', 'metal', bevel=.03); L.emit((56.6, 3.18, 55.44), (-1.2, 0, 0), (0, .22, 0), 'sign_exit', BLA, 1.8)
    lift_interior(L, 56, 58, (0, 0, 1), 3.0, LF, (.86, .95, 1.0), 14)
    L.mark('exit', (56, 0, 58), math.pi, size=[1.9, 2.8, 1.9], doorAxis='x', door=[56, 55.95, 3.62], doorH=2.98)
    for x, z in ((51.2, 49), (52, 49.3), (60.9, 55.2)): L.prop('Barrel_01', (x, 0, z), rng.uniform(0, 6))
    T((61.82, 48.6), (61.82, 54.6), E_, 1.6, 3.9); f = face((50.18, 0, 51.8), (0, 0, -3.4), (0, 4, 0), (1, 0, 0)); growth(L, f, 1.7, 2.3, 1.7, hr, BLA, 1.0)

    # ================================================================ the Airlock  x 2..12, z 52..62, and the store behind it
    for x, z in ((5, 54.6), (8.6, 58.6)): tube_light(x, 2.86, z, 0, COLD, 58)
    for z in (55.0, 56.7, 58.4): L.prop('SchoolChair_01', (2.75, 0, z), math.pi / 2)
    L.prop('korean_public_payphone_01', (3.0, 0, 61.4), math.pi); L.prop('metal_trash_can', (11.2, 0, 61.2), 0); L.prop('metal_tool_chest', (4.2, 0, 56.0), .4); L.prop('medical_box', (5.3, 0, 54.0), .3)
    for k in range(8):
        if k in (2, 5): continue
        L.box((5.0 + k * .62 - .03, 1.52, 61.60), (5.0 + k * .62 + .03, 1.58, 61.70), 'steel_dark', bevel=.006)
        if k == 6: continue
        q = dict(name='old_gas_mask', pos=A(5.0 + k * .62, 1.30, 61.55), M=roty(math.pi), col='none', surf=None, tint=(1, 1, 1), fixed=True); w = verts(q); q['pos'] = q['pos'] + A(0, 0, 61.63 - w[:, 2].max()); L.props.append(q)
    T((8.5, 52.18), (11.6, 52.18), N_, 1.6, 2.9); rack(L, (2.3, 0, 52.8), (2.3, 0, 61.6), (1, 0, 0), rng, 2.1, 3.0)
    for x, z in ((20, 60.6), (23.5, 60.6)): L.prop('steel_frame_shelves_03', (x, 0, z), 0); stock(L, L.props[-1], (('cardboard_box_01', .8), ('cardboard_box_01', .62), ('plastic_crate_01', .8), ('metal_jerrycan', .85), ('medical_box', .8), ('vintage_oil_lamp', .9)), 6, rng)
    for x, z, a in ((27.4, 60.9, .1), (28.4, 60.85, -.12)): bundle(L, x, 0, z, a, hr)
    wrapped(L, 26.6, 3.4, 59.6, .6, hr); tube_light(21, 3.0, 59.2, 0, SOD, 50); L.prop('hand_truck', (18.9, 0, 59.0), 2.2)

    # ================================================================ wheels
    L.mark('valve', (8.2, 1.35, 2.34), 0, color=1); L.box((8.0, 1.15, 2.18), (8.4, 1.55, 2.32), 'steel_dark', bevel=.02); pipe_run(L, [(8.2, 1.5, 2.26), (8.2, 3.5, 2.26)], .07, 'paint_yellow')
    L.mark('valve', (32, 7.05, 22.84), 0, color=0); L.box((31.8, 6.85, 22.70), (32.2, 7.25, 22.82), 'steel_dark', bevel=.02); pipe_run(L, [(32, 6.0, 22.72), (32, 6.9, 22.72)], .06, 'metal_red')
    L.mark('valve', (61.70, 1.3, 13.8), -math.pi / 2, color=2); L.box((61.72, 1.1, 13.6), (61.86, 1.5, 14.0), 'steel_dark', bevel=.02); pipe_run(L, [(61.72, 1.5, 13.8), (61.72, 5.4, 13.8)], .07, 'metal_green')
    L.mark('valve', (2.34, .55, 28.4), math.pi / 2, color=3); L.box((2.18, .35, 28.2), (2.32, .75, 28.6), 'steel_dark', bevel=.02); pipe_run(L, [(2.29, .75, 28.4), (2.29, 3.0, 28.4)], .07, 'metal_blue')
    for x0, z0, x1, z1 in ((7.80, 2.42, 8.60, 2.98), (61.10, 13.4, 61.68, 14.2), (48.34, 33.8, 48.92, 34.6), (61.10, 44.2, 61.68, 45.0)):      # steel steps under the wheels and levers
        L.box((x0, .40, z0), (x1, .45, z1), 'steel_dark', 'metal', bevel=.012)
        for sx in (x0 + .03, x1 - .08):
            for sz in (z0 + .03, z1 - .08): L.box((sx, 0, sz), (sx + .05, .40, sz + .05), 'steel_dark', 'metal')
        L.box((x0 + .05, .16, z0 + .04), (x1 - .05, .20, z0 + .07), 'steel_dark', 'metal'); L.box((x0 + .05, .16, z1 - .07), (x1 - .05, .20, z1 - .04), 'steel_dark', 'metal')
    for p, y in (((20.6, 1.0, 16.0), 0), ((24, 1.0, 48.6), 0), ((46, 1.0, 32.6), 0)): L.mark('steam', p, y)

    # ================================================================ what people left
    for n, p, a in (('tool_cart', (9.6, 0, 43.2), 1.2), ('industrial_storage_cart', (47.1, 0, 27.0), .15), ('portable_welding_cart', (28.8, 0, 20.6), 2.6), ('drill_press_01', (3.2, 0, 15.6), math.pi / 2), ('tool_cart', (12.6, 0, 3.1), 0), ('tool_cart', (50.2, 0, 21.2), .3), ('tool_cart', (34.2, 0, 7.2), .4), ('wooden_crate_01', (26.6, 0, 44.9), .2) if False else ('wooden_crate_01', (41.4, 0, 42.9), .2), ('wooden_crate_01', (34.6, 0, 61.2), .1), ('tool_cart', (51.2, 0, 53.9), .2), ('metal_trash_can', (61.2, 0, 49.4), 0), ('industrial_storage_cart', (60.6, 0, 52.4), 1.6), ('korean_fire_extinguisher_01', (50.9, 0, 48.7), .4), ('wheelchair_01', (53.8, 0, 50.6), 2.6), ('plastic_crate_01', (33.0, 0, 61.0), .3), ('wheelchair_01', (55.2, 0, 14.6), 1.0), ('utility_box_01', (43.0, 0, 18.5), 0) if False else ('wooden_crate_02', (61.0, 0, 4.0), .1),
                    ('old_military_compressor', (16.4, 0, 12.3), -math.pi / 2), ('propane_tank', (10.6, 0, 17.2), 0), ('propane_tank', (11.1, 0, 17.0), 1), ('old_tyre', (3.0, .1, 13.0), 0), ('WetFloorSign_01', (26.2, 0, 13.0), .6), ('Barrel_01', (47.2, 0, 19.0), 0), ('barrel_03', (47.3, 0, 48.0), 1), ('Barrel_01', (23.0, 0, 42.9), 2), ('barrel_03', (40.9, 0, 35.2), 0), ('Barrel_01', (40.6, 0, 36.3), 1), ('barrel_03', (23.1, 0, 20.2), 2), ('trashbag', (41.4, 0, 61.0), 0), ('trashbag', (44.9, 0, 33.2), 0) if False else ('trashbag', (47.2, 0, 37.2), 0)): L.prop(n, p, a, R=rotx(math.pi / 2) if n == 'old_tyre' else None)
    tidy(L)
    dragged(L, (50.2, 37.2), (50.0, 44.4), seed=2); dragged(L, (46.0, 22.0), (46.2, 27.4), seed=3); dragged(L, (16.0, 44.0), (9.0, 44.0), seed=4); dragged(L, (56.6, 51.0), (56.4, 48.6), seed=1); dragged(L, (24, 43.4), (24, 41.0), seed=14); pool(L, 32, 16, 2.0, hr); pool(L, 46, 44, 2.1, hr); pool(L, 24, 56, 1.9, hr); pool(L, 58, 27, 1.7, hr); pool(L, 20, 28, 1.8, hr)

    # ================================================================ on the walls
    W = Walls(L, ('concrete', 'concrete_rough', 'brick', 'plaster_worn', 'metal_green', 'metal_cream', 'pooltile'), 9)
    for c, w, h, y, zs in (('t_quiet', 2.6, .65, 1.6, (AIR,)), ('t_door', 2.8, .7, 1.5, (BLA,)), ('t_count', 2.8, .7, 1.6, (GEN,)), ('eye', .9, .9, 1.4, (TNK,)), ('tally', .8, .8, 1.1, (STO,)), ('ape', .5, .5, .8, (AIR,)), ('t_real', 2.6, .65, 3.4, (SLT,)), ('poster1', .62, .62, 1.55, (AIR,)), ('poster1', .62, .62, 1.55, (CTL,)), ('poster2', .62, .62, 1.55, (CTL,))): W.decal(c, w, h, y, zs)
    splashed(L, W, 7, (SLT,), hr, y=(.9, 2.0)); splashed(L, W, 3, (GEN,), hr); splashed(L, W, 2, (BLA, PMP), hr); splashed(L, W, 2, (CTL,), hr, y=(1.2, 1.9)); splashed(L, W, 3, (TNK, STO), hr); splashed(L, W, 2, (FLD,), hr, y=(1.2, 2.2))
    for _ in range(26): W.decal(str(W.rng.choice(['b_hand0', 'b_hand1'])), .36, .36, W.rng.uniform(.4, 1.9), (TUN, STO, GEN, SLT, PMP, BLA, TNK))
    gripped(L, W, 14, (TUN, GEN, SLT, PMP, TNK, CTL), hr); splashed(L, W, 9, (TUN, AIR, CTL), hr, size=(.8, 1.7))
    for a in np.linspace(0, 1, 15)[:-1]:      # what dripped from the hooks on their way round
        q = a * 40; px, pz = (27 + q, 5) if q < 14 else (41, 5 + q - 14) if q < 20 else (41 - (q - 20), 11) if q < 34 else (27, 11 - (q - 34)); floor_decal(L, px + hr.normal(0, .15), pz + hr.normal(0, .15), hr.uniform(1.0, 1.9), str(hr.choice(('b_drops', 'b_mist', 'b_pool2', 'b_splat1'))), hr.uniform(0, 6), 0, 1)
    for (a0, b0), (a1, b1) in (((35, 12.6), (34.4, 9.0)), ((28.2, 12.4), (29.6, 8.8)), ((32, 39.0), (32, 33.4)), ((36.6, 20.4), (34.0, 24.4))): dragged(L, (a0, b0), (a1, b1), seed=int(a0 * 10))
    pool(L, 29.2, 5.4, 2.6, hr); pool(L, 39.4, 10.7, 2.8, hr); pool(L, 34.2, 11.2, 2.0, hr); pool(L, 41.2, 6.4, 1.7, hr)
    for _ in range(50): W.decal(str(W.rng.choice(['crack0', 'crack1', 'mold0', 'mold1'])), *(2 * [W.rng.uniform(.6, 1.2)]), alpha=.9)
    streaks(L, W, 150, (TUN, STO, FLD, GEN, BLA, AIR, PMP, TNK, SLT, CTL), ('drip0', 'drip1', 'rust0'), (.34, .25, .19)); streaks(L, W, 30, (HRT,), ('rust0', 'drip1'), (.40, .22, .12))
    for _ in range(110):
        i, j = rng.integers(0, 32, 2); z = P.z[j, i]
        if z and z not in (LF, CRL, FLD, PIP): floor_decal(L, i * 2 + 1, j * 2 + 1, rng.uniform(.8, 1.8), str(rng.choice(['stain1', 'stain2', 'crack0', 'crack1'])), rng.integers(4) * math.pi / 2, 0, rng.uniform(.4, .9))
    floor_decal(L, 56, 54.9, 3.6, 'stripes', 0, 0, 1, .7)
    for o, u, v, n, k, z in (((22.6, 0, 42.18), (3, 0, 0), (0, 3, 0), (0, 0, 1), 1, PIP), ((18.4, 0, 26.18), (1.5, 0, 0), (0, 3, 0), (0, 0, 1), 1, TUN), ((42.2, 0, 29.82), (1.6, 0, 0), (0, 3, 0), (0, 0, -1), 1, TUN), ((47.82, 0, 34.8), (0, 0, -11), (0, 1.3, 0), (-1, 0, 0), 4, TUN), ((36, 3.095, 14.4), (10, 0, 0), (0, 0, 3.2), (0, -1, 0), 3, TUN), ((44.4, 3.095, 46.4), (3.2, 0, 0), (0, 0, 7), (0, -1, 0), 3, TUN)):
        f = face(o, u, v, n); a, b = np.linalg.norm(u), np.linalg.norm(v); [growth(L, f, a * (i + .5) / k, b * hr.uniform(.35, .7), hr.uniform(.9, 1.5), hr, z, lit=.9 if i % 2 == 0 else 0) for i in range(k)]
    busy = [q['pos'] for q in L.props if q['pos'][1] < 1.6] + [A(*m['pos']) for k, l in L.markers.items() for m in l]; clear = lambda c, n, d=1.0: all(np.linalg.norm((c + n * .5 - b)[[0, 2]]) > d for b in busy)
    for zs, k in (((STO,), 1), ((GEN,), 1), ((BLA,), 1), ((PMP,), 1), ((TNK, SLT), 1)):
        for _ in range(120):
            if k == 0: break
            r = W.pick(1.6, 2.3, 1.15, zs, 1.2)
            if r and clear(r[0], r[2], 1.3): shut_door(L, r[0] * A(1, 0, 1), r[2], hr, mat=('rust_paint', 'metal_green', 'metal_grey')[int(hr.integers(3))], frame='metal_grey', boards=int(hr.integers(0, 5))); busy.append(r[0]); k -= 1
    for p, n in (((35.0, 1.15, 17.82), (0, 0, -1)), ((47.82, 1.15, 31.0), (-1, 0, 0)), ((12.0, 1.15, 42.18), (0, 0, 1))): L.mark('knock', p, math.atan2(n[0], n[2]))
    last = dying(L, hr, 9, (TUN, STO, AIR, BLA, CTL, PIP), 7); shafts(L, last + [surgery], 1.0, 1.9); shafts(L, [l for l in L.lights if l['zone'] in (HRT, SLT) and l['kind'] == 'rect' and l['dir'][1] < -.9 and l['power'] > 85], 1.1, 2.6)

    # ================================================================ where things begin
    for k in range(12): L.mark('spawn', (4.6 + (k % 6) * 1.2, 0, 57.8 + (k // 6) * 1.7), -math.pi / 2)
    L.mark('monster', (46, 0, 20)); L.mark('monster', (28.0, 0, 35.4)); L.mark('monster', (37, 0, 60))
    for p in ((60.6, .05, 20.6), (49.4, .05, 3.4), (42.9, .05, 11.0), (23.2, 4.25, 20), (40.9, 4.25, 31), (16.6, .05, 12.8), (3.2, .05, 3.4), (19.2, .05, 61.0), (58, .05, 28.8), (29, 6.15, 23.5)): L.mark('item', p, rng.uniform(0, 6))
    for p in ((23.2, 4.3, 30.2), (25.0, .1, 7.4), (20.6, .1, 43.0), (3.4, .1, 17.0), (61.2, .1, 32.8), (37.3, .1, 47.2)): L.mark('tape', p)
    for k in range(400):
        i, j = rng.integers(0, 32, 2); z = P.z[j, i]
        if z in (TUN, STO, PMP, HRT, GEN, FLD, SLT, TNK, PIP) and len(L.markers['shard']) < 27:
            x, zz = i * 2 + 1 + rng.uniform(-.4, .4), j * 2 + 1 + rng.uniform(-.4, .4)
            if all((q['pos'][0] - x) ** 2 + (q['pos'][2] - zz) ** 2 > 20 for q in L.markers['shard']) and not (28.4 < x < 35.6 and 25.4 < zz < 32.6): L.mark('shard', (x, Z[z].get('floor_y', 0), zz))
    for p in ((30, 4.25, 19), (41, 4.25, 26), (36, 6.15, 23.5), (8.2, 4.5, 6), (55, 2.4, 35.4)): L.mark('shard', p)
    # Concrete drinks light: the tunnels, stores and airlock need far more of it than the hall does.
    for l in L.lights: l['power'] *= {TUN: 2.4, AIR: 2.5, STO: 2.6, FLD: 2.2, PMP: 2.2, GEN: 2.3, PIP: 2.6, TNK: 2.2, SLT: 2.0}.get(P.zone(l['pos'][0], l['pos'][2]), 1.5)
    M = mats_for(L)
    for m, k in (('concrete_floor', 1.0), ('concrete_rough', .7), ('linoleum', .5), ('grate', 0)):
        if m in M: M[m]['wet'] = k
    for m in ('concrete', 'concrete_rough', 'brick', 'concrete_dark', 'pooltile'): M[m]['grime'] = 1.0
    return L, P, Z, dict(title='The Pipeworks', materials=M, sky=(0, 0, 0), ground_markers=('spawn', 'monster'), probe_y=[.6, 2.3, 5.2], spp=32)
if __name__ == '__main__':
    L, P, Z, meta = make(); Builder(L, P, Z, None, meta).run()
