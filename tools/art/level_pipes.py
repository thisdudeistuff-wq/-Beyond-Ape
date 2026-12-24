"""The Pipeworks: service tunnels around a boiler hall that should not still be running."""
from build import *
from dress import *
from place import tidy, stock
from dread import *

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

def make():
    L = Level('pipes', UVS); P = Plan(32, 32); rng = np.random.default_rng(4); hr = np.random.default_rng(431)     # hr: everything that was added to frighten people
    AIR, TUN, BOI, PMP, STO, CTL, FLD, GEN, BLA, LF, CRL = range(1, 12)
    t = dict(wall='concrete', wsurf='concrete', floor='concrete_floor', fsurf='concrete', ceil='concrete_dark', trim='metal_grey', fog=.036, fogColor=(.034, .024, .015), ambience='pipes', reverb='tunnel')
    Z = {AIR: dict(t, name='Airlock', h=3.2, dado=(1.25, 'metal_green', 'metal_grey'), ambience='machine'), TUN: dict(t, name='Service Tunnels', h=3.1), BOI: dict(t, name='Boiler Hall', h=11.0, wall='brick_cream', ambience='boiler', reverb='hall', fog=.030, fogColor=(.055, .028, .012), dado=(2.0, 'concrete_rough', 'metal_grey')),
         PMP: dict(t, name='Pump Room', h=5.0, wall='brick', dado=(1.4, 'metal_green', 'metal_grey'), ambience='machine', reverb='hall'), STO: dict(t, name='Dead Storage', h=4.4, wall='concrete_rough', fog=.028, ambience='dark', reverb='room'), CTL: dict(t, name='Control Room', h=2.9, wall='plaster_worn', dado=(1.05, 'metal_cream', 'metal_grey'), floor='linoleum', fsurf='tile', ceil='ceiltile_d', ambience='machine', reverb='room'),
         FLD: dict(t, name='The Flooded Line', h=3.1, floor_y=-1.0, wall='concrete_rough', fsurf='wet', fog=.045, fogColor=(.012, .026, .024), ambience='drip', reverb='wet'), GEN: dict(t, name='Generator Hall', h=6.0, wall='brick', dado=(1.6, 'metal_cream', 'metal_grey'), ambience='dark', reverb='hall', dark=True, fog=.04, fogColor=(.05, .02, .015)),
         BLA: dict(t, name='Blast Door', h=4.2, wall='concrete_rough', ambience='machine', reverb='hall'), LF: dict(name='Freight Lift', h=3.0, wall='steel_dark', wsurf='metal', floor='grate', fsurf='metal', ceil='steel_dark', fog=.03, fogColor=(.08, .07, .05), ambience='machine', reverb='metal', trim='steel_dark', casing=False), CRL: dict(t, name='The Crawl', h=1.25, wall='rust', wsurf='metal', floor='grate', fsurf='metal', ceil='rust', ambience='dark', reverb='metal', fog=.08, casing=False)}
    L.zdefs = Z
    for r in ((2, 12, 4, 26), (4, 20, 21, 22), (10, 14, 12, 26), (4, 12, 11, 14), (22, 4, 24, 28), (11, 24, 24, 26), (6, 26, 12, 28), (12, 1, 22, 2), (10, 1, 12, 12), (24, 13, 31, 15), (13, 26, 14, 31), (14, 29, 23, 31), (21, 26, 23, 31)): P.z[r[1]:r[3], r[0]:r[2]] = TUN
    P.room(1, 27, 6, 31, AIR); P.room(12, 3, 22, 13, BOI); P.room(1, 1, 9, 10, PMP); P.room(24, 1, 31, 12, STO); P.room(13, 14, 19, 18, CTL); P.room(4, 15, 10, 18, FLD, False); P.room(1, 22, 2, 26, 0) if False else None; P.room(24, 16, 31, 23, GEN); P.room(25, 24, 31, 28, BLA); P.room(27, 28, 29, 30, LF)
    P.z[10:12, 5:7] = TUN; P.z[14:15, 4:10] = FLD; P.z[18:19, 6:8] = FLD
    for r in ((14, 22, 15, 24), (8, 22, 9, 26), (19, 15, 22, 16)): P.z[r[1]:r[3], r[0]:r[2]] = CRL
    D = lambda x0, z0, x1, z1, k: P.wall(x0, z0, x1, z1, k)
    D(2, 26, 2, 27, 'wall'); D(4, 12, 4, 14, None); D(6, 27, 6, 28, 'wide'); D(12, 7, 12, 8, 'wide'); D(12, 10, 12, 11, 'wide'); D(22, 9, 22, 10, 'wide'); D(22, 5, 22, 6, 'wide'); D(16, 3, 17, 3, 'wide'); D(15, 13, 17, 13, 'window'); D(9, 8, 10, 8, None); D(9, 7, 9, 8, 'wide'); P.z[7:8, 9:10] = TUN; D(5, 10, 6, 10, 'wide')
    D(24, 6, 24, 7, 'wide'); D(24, 9, 24, 10, 'wide'); D(28, 12, 29, 12, 'door'); P.z[12:13, 28:29] = TUN; D(13, 16, 13, 17, 'door'); P.z[16:17, 12:13] = TUN; D(19, 16, 19, 17, 'door'); P.z[16:17, 19:22] = TUN; D(24, 18, 24, 19, 'wide'); D(24, 21, 24, 22, 'wide'); D(28, 23, 29, 23, 'wide'); P.z[23:24, 28:29] = TUN; D(24, 26, 24, 27, 'wide'); P.z[26:27, 24:25] = TUN; D(25, 26, 25, 27, None); D(28, 24, 29, 24, None)     # both ways into the Blast Door room: without these the room's own wall stands behind each doorway
    D(28, 15, 29, 15, 'arch'); D(28, 16, 29, 16, 'wide'); P.z[15:16, 28:29] = TUN; D(28, 28, 29, 28, None); D(27, 28, 28, 28, None)
    for i, j in ((14, 22), (14, 24), (8, 22), (8, 26)): D(i, j, i + 1, j, 'vent')
    D(19, 15, 19, 16, 'vent'); D(22, 15, 22, 16, 'vent')
    P.build(L, Z, t=.36)
    # ramps down into the flooded line
    for x0, x1, z0, z1, d in ((8, 20, 28, 28.02, 0),): pass
    for (x0, x1, za, zb) in ((8.2, 19.8, 28.0, 30.4), (12.2, 15.8, 40.0, 37.4)):
        L.quad((x0, 0, za), (0, -1.0, zb - za) if za < zb else (x1 - x0, 0, 0), (x1 - x0, 0, 0) if za < zb else (0, -1.0, zb - za), 'concrete_rough', 'concrete', split=False) if za < zb else L.quad((x1, 0, za), (0, -1.0, zb - za), (x0 - x1, 0, 0), 'concrete_rough', 'concrete', split=False)
    # ---------------- lamps
    def caged(x, y, z, yaw, col=SOD, p=34, zone=None):
        L.prop('industrial_caged_sconce', (x, y, z), yaw, 1.0); d = roty(yaw) @ A(0, 0, 1); q = A(x, y, z) + d * .22; L.emit(q + roty(yaw) @ A(-.05, -.02, .02), roty(yaw) @ A(.1, 0, 0), (0, .12, 0), 'plain', zone, 3.0, col); L.light(q + d * .2 - A(0, .05, 0), (.08,), p, col, zone, 'point')
    def tube_light(x, y, z, rot, col=COLD, p=42, on=True, zone=None):
        w, d = (1.25, .12) if not rot else (.12, 1.25); L.box((x - w / 2 - .02, y, z - d / 2 - .02), (x + w / 2 + .02, y + .07, z + d / 2 + .02), 'metal_cream', bevel=.012, density=.6); L.emit((x - w / 2, y - .002, z - d / 2), (w, 0, 0), (0, 0, d), 'plain', zone, 2.4 if on else .02, col)
        if on:      # the open top spills onto the slab, so a fitting never hangs in blackness
            L.light((x, y - .02, z), (w, d), p, col, zone); L.light((x, y + .12, z), (w, d), p * .16, col, zone, dir=(0, 1, 0))
        for s in (-.45, .45): L.tube([(x + (0 if rot else s), y + .07, z + (s if rot else 0)), (x + (0 if rot else s), Z[P.zone(x, z)]['h'], z + (s if rot else 0))], .008, 'steel_dark', None, seg=5, density=.4)
    for x, z, r in ((8, 25.6, 0), (8, 41.9, 0), (14, 41.9, 1), (28, 41.9, 0), (38, 41.9, 0), (22, 31, 1), (22, 48, 1), (26, 49.8, 0), (40, 49.8, 0), (46, 11, 1), (46, 22, 1), (46, 33, 1), (46, 44, 1), (46, 53.5, 1), (5.9, 31, 1), (5.9, 47, 1), (22, 6, 1), (22, 18, 1), (30, 3, 0), (40, 3, 0), (52, 27.9, 0), (58, 27.9, 0), (16, 53.9, 0), (30, 59.8, 0), (41, 59.8, 0), (27, 55, 1)):
        k = rng.random(); tube_light(x, 2.72, z, r, SOD if k < .6 else COLD, 84, on=k > .34)
    for x, z in ((6, 56.5), (10, 59.5)): tube_light(x, 2.8, z, 0, COLD, 58)
    for x, z in ((4.5, 5.5), (13, 5.5), (8.5, 14), (15, 15.5)): tube_light(x, 4.0, z, 0, COLD, 70, on=x == 4.5)
    for x in (28.5, 32, 35.6): troffer(L, x, 32, 2.9, False, 22, COLD, size=(1.1, .5))
    for x, z in ((51, 5), (59, 9), (51, 17), (58, 20)): tube_light(x, 3.7, z, 1, COLD if z > 6 else SOD, 70, on=z in (5, 20))
    for x, z in ((52, 36), (58.5, 41.5)): caged(x, 4.6, 32.25 if z < 39 else 45.75, 0 if z < 39 else math.pi, RED, 60, GEN)
    for x, z in ((50.5, 39), (57, 36)): L.light((x, 5.4, z), (1.2, .2), 70, COLD, GEN); L.box((x - .65, 5.42, z - .12), (x + .65, 5.5, z + .12), 'metal_cream', bevel=.012); L.emit((x - .6, 5.415, z - .1), (1.2, 0, 0), (0, 0, .2), 'fluoro', GEN, 1.0, COLD)
    for x, z in ((53, 50), (59.5, 53.5)): tube_light(x, 3.7, z, 0, COLD, 52, on=z > 52)
    L.light((56, 2.95, 58), (1.4, 1.4), 44, COLD, LF); L.light((56, 1.4, 59.6), (1.6, 1.2), 14, COLD, LF, dir=(0, 0, -1)); L.emit((55.4, 2.985, 57.4), (1.2, 0, 0), (0, 0, 1.2), 'fluoro', LF, 1.0, COLD)
    for x, z in ((29, 11), (39, 11), (29, 21), (39, 21)):   # high bays
        L.tube([(x, 11, z), (x, 9.3, z)], .012, 'steel_dark', None, seg=5); L.lathe((x, 8.85, z), [(.36, 0), (.33, .10), (.14, .34), (.08, .48), (0, .5)], 'metal_green', seg=18); L.disc((x, 8.88, z), (0, -1, 0), .32, 'paint_white', 18); L.emit((x - .14, 8.87, z - .14), (.28, 0, 0), (0, 0, .28), 'plain', BOI, 5, SOD); L.light((x, 8.8, z), (.5, .5), 330, SOD, BOI)
    # Bulkhead lamps: warm pools along the tunnels, green over the flooded line, so there is always somewhere to aim for.
    def bulkhead(p, n, col, pw, zone=None):
        p, u, n = on_wall(L, p, n); L.tube([p, p + n * .05], .13, 'steel_dark', None, seg=14, caps=True, density=.7); q = p + n * .052; glow_globe(L, q + n * .035, .085, P.zone(*(q + n * .3)[[0, 2]]) if zone is None else zone, col, 2.6, 8, 4)
        for s in (-1, 0, 1): L.tube([q + u * s * .06 - A(0, .11, 0), q + u * s * .07 - A(0, .06, 0) + n * .10, q + u * s * .07 + A(0, .06, 0) + n * .10, q + u * s * .06 + A(0, .11, 0)], .006, 'steel_dark', None, seg=5, density=.4)
        L.light(p + n * .36, (.10,), pw, col, zone, 'point')
    GRN = (.45, 1.0, .72); free = Walls(L, ('concrete', 'concrete_rough', 'brick'), 21, 1.6)
    for zs, n, col, pw in (((TUN,), 26, SOD, 17), ((FLD,), 6, GRN, 24), ((STO,), 7, SOD, 24), ((PMP,), 4, COLD, 22)):
        for _ in range(n):
            r = free.pick(.4, .4, 1.95 if zs[0] != FLD else 1.55, zs, 3.6)
            if r: bulkhead(r[0], r[2], col, pw)
    # ---------------- boiler hall  x 24..44, z 6..26
    boiler(L, 35.5, 11.2, 9.5); boiler(L, 35.5, 20.8, 9.5)
    for z in (11.2, 20.8):
        for x in (33, 37.5): pipe_run(L, [(x, 4.0, z), (x, 7.4, z), (x, 7.4, 16), (43.6, 7.4, 16)] if x > 35 else [(x, 4.0, z), (x, 10.98, z)], .20 if x > 35 else .32, 'rust' if x > 35 else 'steel_dark', seg=16, climb=True)
    L.tube([(27.2, 0, 23.4), (27.2, 7.6, 23.4)], 1.05, 'metal_green', 'metal', seg=26, cseg=12); L.tube([(27.2, 7.6, 23.4), (27.2, 7.95, 23.4), (27.2, 8.1, 23.4)], 1.05, 'metal_green', 'metal', seg=26, cseg=12, radii=[1.05, .72, .02]); [L.tube([(27.2, y, 23.4), (27.2, y + .1, 23.4)], 1.075, 'steel_dark', None, seg=26, caps=True, density=.6) for y in (.0, 2.4, 4.9, 7.3)]
    catwalk(L, 24.2, 6.2, 26.2, 20.2, 4.2, 'e0.0-0.42 e0.60-1', 1); catwalk(L, 26.2, 6.2, 43.8, 7.8, 4.2, 's0-0.44 s0.56-1', 1); catwalk(L, 42.0, 7.8, 43.8, 25.8, 4.2, 'w0-0.40 w0.52-1', 1); catwalk(L, 26.2, 12.0, 42.0, 13.6, 4.2 + 1.9, 'n s'); catwalk(L, 35.2, 7.8, 36.4, 12.0, 4.2 + 1.9, 'w e') if False else None
    for x in (26.9, 41.4): L.tube([(x, 4.2, 12.8), (x, 6.1, 12.8)], .05, 'metal_grey', 'climb', seg=8)
    shaft_ladder(L, (24.18, 0, 16.0), 5.0, (1, 0, 0)); shaft_ladder(L, (43.82, 0, 24.6), 5.0, (-1, 0, 0)); shaft_ladder(L, (40.0, 0, 6.18), 5.0, (0, 0, 1))
    L.prop('wooden_crate_02', (42.9, 4.2, 25.2), 0); L.box((24.3, 7.3, 18.8), (26.0, 7.42, 25.6), 'steel_dark', 'metal', bevel=.01); L.tube([(25, 7.42, 19.2), (25, 11, 19.2)], .03, 'steel_dark', 'climb', seg=6); L.prop('garden_gnome', (25, 7.42, 25.0), math.pi)
    # ---------------- pump room x 2..18, z 2..20
    for k, x in enumerate((4.6, 8.2, 11.8, 15.4)):
        L.box((x - .8, 0, 7.2), (x + .8, .28, 10.4), 'concrete_rough', 'concrete', bevel=.03); L.tube([(x, .95, 7.5), (x, .95, 9.1)], .46, VALVE[k][1], 'metal', seg=20, caps=True); L.tube([(x, .95, 9.1), (x, .95, 9.5)], .24, 'steel_dark', 'metal', seg=16, caps=True); L.tube([(x, .95, 9.5), (x, .95, 10.0)], .58, 'rust', 'metal', seg=20, caps=True); [L.box((x - .5, .28, z - .08), (x + .5, .6, z + .08), 'steel_dark', 'metal', bevel=.01) for z in (7.9, 8.8)]
        for a in np.arange(0, 6.28, .524): L.box((x + math.cos(a) * .47 - .012, .95 + math.sin(a) * .47 - .012, 7.55), (x + math.cos(a) * .47 + .012, .95 + math.sin(a) * .47 + .012, 9.05), VALVE[k][1], density=.3)
        pipe_run(L, [(x, 1.5, 9.75), (x, 4.3, 9.75), (x, 4.3, 2.3)], .16, 'rust', climb=True, seg=12); pipe_run(L, [(x, .95, 10.0), (x, .95, 11.4), (x, .02, 11.4)], .2, 'metal_grey', seg=14); gauge(L, (x + .165, 1.9, 9.75), (1, 0, 0))
    pipe_run(L, [(2.4, 3.4, 2.5), (17.6, 3.4, 2.5)], .26, 'metal_green', seg=16, climb=True); pipe_run(L, [(17.5, 2.6, 2.6), (17.5, 2.6, 13.2)], .14, 'metal_red', climb=True)
    L.lathe((4.6, 0, 16.2), [(1.4, 0), (1.4, .12), (1.3, .14), (1.3, 3.0), (1.05, 3.3), (.3, 3.45), (0, 3.46)], 'rust', seg=26, surf='metal'); L.lathe((8.4, 0, 16.6), [(1.1, 0), (1.1, .12), (1.0, .14), (1.0, 2.4), (.8, 2.65), (0, 2.75)], 'metal_cream', seg=24, surf='metal')
    # ---------------- control room x 26..38, z 28..36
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
    L.box((27.7, 1.42, 28.15), (34.7, 2.30, 28.25), 'metal_green', 'metal', bevel=.02)      # the instrument wall above the desks
    for q in range(14):
        lx = 28.05 + q * .485; gauge(L, (lx, 2.02, 28.25), (0, 0, 1), .15 if q % 3 else .19); L.box((lx - .10, 1.70, 28.25), (lx + .10, 1.75, 28.256), 'metal_cream', None, density=.3)
        L.emit((lx - .03, 1.54, 28.262), (.06, 0, 0), (0, .06, 0), 'plain', CTL, 2.0 if rng.random() < .35 else .08, [(1, .2, .1), (.2, 1, .3), (1, .75, .15)][q % 3])
    for q in (27.78, 31.2, 34.62): [L.tube([(q, y, 28.25), (q, y, 28.258)], .014, 'steel_dark', None, seg=8, caps=True, density=.3) for y in (1.5, 2.22)]
    L.box((29.0, .9, 35.70), (35.0, 2.35, 35.82), 'metal_cream', 'metal', bevel=.02); L.mark('board', (32, 1.62, 35.69), math.pi, w=5.4, h=1.25)
    for x in (26.5, 27.6): L.prop('drawer_cabinet', (x + .3, 0, 35.4), math.pi)
    L.prop('SchoolChair_01', (30.4, 0, 30.4), math.pi + .4); L.prop('SchoolChair_01', (34.0, 0, 30.2), math.pi - .3); L.prop('vintage_oil_lamp', (28.5, .84, 28.6), 0) if False else None; L.emit((33.2, 2.52, 27.80), (-2.4, 0, 0), (0, .24, 0), 'sign_control', BOI, 1.6)
    # ---------------- storage aisles x 48..62, z 2..24
    for x in (50.6, 54.6, 58.6):
        for z in (6.5, 9.1, 11.7, 16.4, 19.0): L.prop('steel_frame_shelves_03', (x, 0, z), math.pi / 2)
        for q in L.props[-5:]: stock(L, q, (('cardboard_box_01', .8), ('cardboard_box_01', .62), ('plastic_crate_01', .8), ('metal_jerrycan', .85), ('medical_box', .8), ('vintage_oil_lamp', .9)), int(rng.integers(3, 7)), rng)
    for x, z, a in ((61.3, 3.2, 0), (61.0, 4.4, .4), (49, 23, .2), (50.4, 23.1, 1.5)): L.prop('wooden_crate_02', (x, 0, z), a)
    L.prop('hand_truck', (56.6, 0, 22.8), 2.2); L.prop('wheelchair_01', (52.8, 0, 14.0), 1)
    # ---------------- generator hall x 48..62, z 32..46
    for z in (35.4, 39.2, 43): L.box((52, 0, z - 1.1), (58, .22, z + 1.1), 'concrete_rough', 'concrete', bevel=.03); L.tube([(52.6, 1.25, z), (55.4, 1.25, z)], .92, 'metal_blue', 'metal', seg=24, caps=True); L.tube([(55.4, 1.25, z), (55.8, 1.25, z)], .4, 'steel_dark', 'metal', seg=16); L.tube([(55.8, 1.25, z), (57.4, 1.25, z)], .72, 'metal_cream', 'metal', seg=22, caps=True); [L.box((x - .1, .22, z - .8), (x + .1, .6, z + .8), 'steel_dark', 'metal', bevel=.01) for x in (53, 55, 56.6)]; [L.tube([(x, 1.25, z), (x + .07, 1.25, z)], .95, 'steel_dark', None, seg=24, caps=True, density=.5) for x in (52.9, 54, 55.1)]; pipe_run(L, [(54, 2.1, z), (54, 5.2, z), (61.7, 5.2, z)], .17, 'rust', climb=True)
    L.prop('portable_generator', (50, 0, 45), 1.2); L.prop('utility_box_02', (61.4, 0, 33.2), -math.pi / 2); L.prop('utility_box_01', (61.5, 0, 34.8), -math.pi / 2)
    L.mark('lever', (48.24, 1.25, 34.2), math.pi / 2, group=0); L.mark('lever', (61.76, 1.25, 44.6), -math.pi / 2, group=0)
    # canister sockets on the generator plinths
    for i, z in enumerate((35.4, 39.2, 43)): L.mark('socket', (51.5, .55, z), -math.pi / 2, idx=i); L.box((51.2, 0, z - .28), (51.8, .5, z + .28), 'steel_dark', 'metal', bevel=.02)
    # ---------------- blast lobby x 50..62, z 48..56 -> lift x 54..58, z 56..60
    for x0, x1 in ((53.2, 54.18), (57.82, 58.8)): L.box((x0, 0, 55.45), (x1, 3.5, 55.84), 'concrete_rough', 'concrete', bevel=.03); L.decal((x0 + .05, .3, 55.445), (x1 - x0 - .1, 0, 0), (0, .45, 0), 'hazard') if False else None
    L.box((53.2, 3.0, 55.45), (58.8, 3.6, 55.84), 'steel_dark', 'metal', bevel=.03); L.emit((56.6, 3.18, 55.44), (-1.2, 0, 0), (0, .22, 0), 'sign_exit', BLA, 1.8)
    lift_interior(L, 56, 58, (0, 0, 1), 3.0, LF, (.86, .95, 1.0), 14)
    L.mark('exit', (56, 0, 58), math.pi, size=[1.9, 2.8, 1.9], doorAxis='x', door=[56, 55.95, 3.62], doorH=2.98)
    for x, z in ((51.2, 49), (52, 49.3), (60.9, 55.2)): L.prop('Barrel_01', (x, 0, z), rng.uniform(0, 6))
    # ---------------- valves
    L.mark('valve', (8.2, 1.35, 2.34), 0, color=1); L.box((8.0, 1.15, 2.18), (8.4, 1.55, 2.32), 'steel_dark', bevel=.02)
    L.mark('valve', (34, 7.05, 12.12), 0, color=0); L.box((33.8, 6.85, 11.98), (34.2, 7.25, 12.10), 'steel_dark', bevel=.02); pipe_run(L, [(34, 6.0, 12.0), (34, 6.9, 12.0)], .06, 'metal_red')
    L.mark('valve', (61.70, 1.3, 13.8), -math.pi / 2, color=2); L.box((61.72, 1.1, 13.6), (61.86, 1.5, 14.0), 'steel_dark', bevel=.02); pipe_run(L, [(61.72, 1.5, 13.8), (61.72, 4.3, 13.8)], .07, 'metal_green')
    L.mark('valve', (8.32, .55, 33.6), math.pi / 2, color=3); L.box((8.16, .35, 33.4), (8.30, .75, 33.8), 'steel_dark', bevel=.02); pipe_run(L, [(8.27, .75, 33.6), (8.27, 3.0, 33.6)], .07, 'metal_blue')
    # Steel steps under the wheels and levers.
    for x0, z0, x1, z1 in ((7.80, 2.42, 8.60, 2.98), (61.10, 13.4, 61.68, 14.2), (48.34, 33.8, 48.92, 34.6), (61.10, 44.2, 61.68, 45.0)):
        L.box((x0, .40, z0), (x1, .45, z1), 'steel_dark', 'metal', bevel=.012)
        for sx in (x0 + .03, x1 - .08):
            for sz in (z0 + .03, z1 - .08): L.box((sx, 0, sz), (sx + .05, .40, sz + .05), 'steel_dark', 'metal')
        L.box((x0 + .05, .16, z0 + .04), (x1 - .05, .20, z0 + .07), 'steel_dark', 'metal'); L.box((x0 + .05, .16, z1 - .07), (x1 - .05, .20, z1 - .04), 'steel_dark', 'metal')
    for p, y in (((29.2, 1.0, 16.0), 0), ((22.0, 1.0, 13.2), 0), ((46, 1.0, 24.6), 0)): L.mark('steam', p, y)
    # ---------------- tunnel piping
    runs = [([(4.35, 2.75, 24.5), (4.35, 2.75, 51.6)], .13, 'rust'), ([(4.32, 2.42, 24.5), (4.32, 2.42, 51.6)], .07, 'metal_red'), ([(8.5, 2.72, 40.4), (41.6, 2.72, 40.4)], .15, 'metal_grey'), ([(8.5, 2.40, 40.35), (41.6, 2.40, 40.35)], .06, 'metal_blue'), ([(44.35, 2.75, 8.4), (44.35, 2.75, 55.6)], .16, 'rust'), ([(44.32, 2.38, 8.4), (44.32, 2.38, 55.6)], .08, 'metal_green'),
            ([(23.65, 2.72, 28.4), (23.65, 2.72, 39.7)], .12, 'rust'), ([(24.4, 2.75, 48.35), (43.6, 2.75, 48.35)], .13, 'metal_grey'), ([(24.4, 2.45, 48.32), (43.6, 2.45, 48.32)], .06, 'metal_red'), ([(20.35, 2.75, 2.5), (20.35, 2.75, 23.6)], .14, 'metal_green'), ([(48.4, 2.75, 26.35), (61.6, 2.75, 26.35)], .12, 'rust'), ([(8.5, 2.1, 28.3), (19.6, 2.1, 28.3)], .16, 'rust'), ([(28.4, 2.75, 61.65), (45.5, 2.75, 61.65)], .14, 'metal_green')]
    for path, r, m in runs:     # every run turns up through the slab at both ends, behind a collar
        a, b = A(*path[0]), A(*path[1]); d = norm(b - a); top = Z[P.zone(*(a + d * .5)[[0, 2]])]['h']
        pipe_run(L, [(a[0], top + .02, a[2]), a, b, (b[0], top + .02, b[2])], r, m, climb=True, flange=3.1)
        for e in (a, b): L.lathe((e[0], top - .035, e[2]), [(r * 1.05, 0), (r * 1.7, .012), (r * 1.7, .036)], 'steel_dark', seg=12, density=.6)
    for path, r, m in runs[::2]:
        a, b = A(*path[0]), A(*path[1]); d = norm(b - a)
        for s in np.arange(1.2, np.linalg.norm(b - a), 2.4): c = a + d * s; L.tube([c + A(0, r, 0), (c[0], 3.1, c[2])], .012, 'steel_dark', None, seg=5, density=.4); L.tube([c - d * .02, c + d * .02], r * 1.12, 'steel_dark', None, seg=10, caps=True, density=.4)
    for p, a in (((23.5, 0, 30.6), -math.pi / 2), ((44.7, 0, 38), math.pi / 2), ((13, 0, 24.5), 0)): L.prop('utility_box_01', p, a)
    for x, z in ((7.2, 36), (7.1, 37), (47.3, 20), (21, 26.6), (25, 51.4), (45.3, 60.9), (26.9, 60)): L.prop(rng.choice(['Barrel_01', 'barrel_03']), (x, 0, z), rng.uniform(0, 6))
    for x, z in ((41, 50.9), (6.6, 25.2), (47.2, 47)): L.prop('trashbag', (x, 0, z), rng.uniform(0, 6))
    L.prop('old_military_compressor', (12.6, 0, 18.6), math.pi / 2); L.prop('propane_tank', (15.8, 0, 18.9), 0); L.prop('propane_tank', (16.3, 0, 18.7), 1); L.prop('old_tyre', (3.0, .1, 13.4), 0, R=rotx(math.pi / 2)); L.prop('WetFloorSign_01', (17.2, 0, 41.2), .6); L.prop('korean_public_payphone_01', (3.0, 0, 61.4), math.pi); L.prop('metal_trash_can', (11.2, 0, 61.2), 0); L.prop('metal_tool_chest', (4.4, 0, 55.0), 0)
    for x in (4.2, 6, 7.8): L.prop('SchoolChair_01', (x, 0, 54.7), 0)
    for i, (x, z) in enumerate(((29, 24.9), (30.2, 25.1), (28.6, 7.2))): L.prop('barrel_03', (x, 0, z), i)
    # ---------------- somebody worked here once
    for n, p, a in (('tool_cart', (7.4, 0, 45.6), 1.2), ('industrial_storage_cart', (45.0, 0, 27.0), .15), ('industrial_storage_cart', (23.0, 0, 44.2), 1.62), ('portable_welding_cart', (40.9, 0, 8.6), 2.6), ('drill_press_01', (14.6, 0, 19.4), math.pi), ('tool_cart', (12.6, 0, 3.1), 0), ('tool_cart', (50.0, 0, 21.6), .3), ('industrial_storage_cart', (60.3, 0, 22.8), 1.5), ('metal_tool_chest', (4.75, 0, 29.4), 1.5), ('wooden_crate_01', (5.0, 0, 45.6), .2), ('wooden_crate_01', (4.95, 0, 44.4), .5), ('barrel_03', (4.9, 0, 46.6), 1), ('wooden_crate_01', (34.6, 0, 61.2), .1), ('tool_cart', (51.2, 0, 53.9), .2), ('medical_box', (6.9, 0, 55.5), .3)): L.prop(n, p, a)
    for n, p, a in (('metal_trash_can', (61.2, 0, 49.4), 0), ('industrial_storage_cart', (60.6, 0, 52.4), 1.6), ('korean_fire_extinguisher_01', (50.9, 0, 48.7), .4), ('wheelchair_01', (53.8, 0, 50.6), 2.6), ('plastic_crate_01', (33.0, 0, 61.0), .3), ('drawer_cabinet', (45.2, 0, 57.4), math.pi / 2), ('Barrel_01', (5.0, 0, 34.2), 0), ('propane_tank', (5.0, 0, 34.9), 0),
                    ('metal_jerrycan', (22.7, 0, 9.2), .6), ('cardboard_box_01', (22.8, 0, 20.4), 1), ('cardboard_box_01', (22.9, 0, 21.0), 1.8), ('trashbag', (45.2, 0, 13.4), 0), ('old_tyre', (45.0, .1, 34.4), 0)): L.prop(n, p, a, R=rotx(math.pi / 2) if n == 'old_tyre' else None)
    tidy(L)
    # ---------------- decals
    W = Walls(L, ('concrete', 'concrete_rough', 'brick', 'brick_cream', 'plaster_worn', 'metal_green', 'metal_cream'), 9)
    for c, w, h, y, zs in (('t_quiet', 3.2, .8, 1.6, (TUN,)), ('t_quiet', 2.6, .65, 1.6, (AIR,)), ('t_door', 2.8, .7, 1.5, (TUN,)), ('t_count', 2.8, .7, 1.6, (STO, GEN)), ('eye', .9, .9, 1.4, (TUN,)), ('tally', .8, .8, 1.1, (STO,)), ('ape', .5, .5, .8, (AIR, TUN)), ('t_real', 2.6, .65, 1.6, (BOI,)), ('poster1', .62, .62, 1.55, (AIR,)), ('poster1', .62, .62, 1.55, (CTL, PMP)), ('poster2', .62, .62, 1.55, (CTL,))): W.decal(c, w, h, y, zs)
    for _ in range(10): W.decal('arrow', .5, .5, W.rng.uniform(.8, 1.5), (TUN,))
    for _ in range(12): W.decal(str(W.rng.choice(['hand0', 'hand1'])), .26, .26, W.rng.uniform(.4, 1.6), (TUN, STO, GEN, BOI))
    for _ in range(120):
        w = W.rng.uniform(.6, 1.8); r = W.pick(w, .9, None, None, .1)
        if r and r[3] in Z: h = Z[r[3]]['h']; hh = min(W.rng.uniform(.8, 2.2), h * .6); c = r[0].copy(); c[1] = h - hh / 2 - .003; k = str(W.rng.choice(['drip0', 'drip1', 'rust0', 'rust0'])); L.decal(c - r[1] * w / 2 - A(0, hh / 2, 0), r[1] * w, A(0, hh, 0), k, zone=r[3], alpha=W.rng.uniform(.4, .8), tint=(.50, .42, .36) if k == 'rust0' else (1, 1, 1))     # always from the ceiling down, and the colour of old iron
    for _ in range(40): W.decal(str(W.rng.choice(['crack0', 'crack1', 'mold0', 'mold1'])), *(2 * [W.rng.uniform(.5, 1.3)]), alpha=.9)
    for _ in range(110):
        i, j = rng.integers(0, 32, 2); z = P.z[j, i]
        if z and z not in (LF, CRL, FLD): floor_decal(L, i * 2 + 1, j * 2 + 1, rng.uniform(.8, 1.8), dict(scorch='stain2', puddle='crack0').get(k_ := str(rng.choice(['stain1', 'scorch', 'puddle', 'stain2', 'crack1'])), k_), rng.integers(4) * math.pi / 2, Z[z].get('floor_y', 0), rng.uniform(.4, .9))
    floor_decal(L, 56, 54.9, 3.6, 'stripes', 0, 0, 1, .7)
    dragged(L, (54.6, 52.6), (51.0, 46.9), seed=1) if False else dragged(L, (56.6, 51.0), (56.4, 48.6), seed=1); dragged(L, (50.2, 37.2), (50.0, 44.4), seed=2); dragged(L, (46.0, 26.0), (46.2, 30.4), seed=3); dragged(L, (5.8, 40.6), (5.9, 36.6), seed=4)

    # ---------------- dread
    busy = [q['pos'] for q in L.props if q['pos'][1] < 1.6] + [A(*m['pos']) for k, l in L.markers.items() for m in l]; clear = lambda c, n, d=1.0: all(np.linalg.norm((c + n * .5 - b)[[0, 2]]) > d for b in busy)
    F = Walls(L, ('concrete', 'concrete_rough', 'brick'), 432, 2.2); F.used = list(free.used) + list(W.used)
    for zs, k in (((TUN,), 5), ((STO,), 1), ((GEN,), 1), ((BLA,), 1)):
        for _ in range(80):
            if k == 0: break
            r = F.pick(1.6, 2.3, 1.15, zs, 4)
            if r and clear(r[0], r[2]): shut_door(L, r[0] * A(1, 0, 1), r[2], hr, mat=('rust_paint', 'metal_green', 'metal_grey')[k % 3], frame='metal_grey', boards=int(hr.integers(0, 5))); busy.append(r[0]); k -= 1
    # Boiler Hall: hooks on chains, three of them in use
    for k, (x, z, l) in enumerate(((27.6, 15.0, 6.2), (29.4, 17.4, 7.0), (30.2, 14.4, 5.4), (28.4, 19.4, 7.4), (39.8, 17.2, 6.8), (41.0, 14.6, 5.9), (32.4, 16.2, 6.9), (36.2, 16.0, 6.0))): chain(L, x, z, 11.0, l)
    for x, z, d in ((28.9, 16.2, 7.6), (31.3, 15.4, 8.0), (40.4, 15.8, 7.2)): wrapped(L, x, 11.0, z, d, hr, 1.05)
    # Dead Storage: where the rest of them are kept
    for x, z, d in ((52.6, 17.8, .9), (56.6, 15.2, .7), (52.6, 5.4, 1.0), (56.6, 8.2, .8), (60.4, 18.8, .9), (56.5, 19.6, 1.05)): wrapped(L, x, 4.4, z, d, hr)
    for x, z, a in ((49.3, 10.4, .1), (49.3, 11.9, -.12), (49.35, 13.3, .06)): bundle(L, x, 0, z, a + math.pi / 2, hr)
    # Pump Room: one lamp, one bed
    x, z = 13.4, 14.6; lay(L, 'old_bed_frame', x, z, roty(.35)); L.tube([(x, 5, z), (x, 2.62, z)], .010, 'rubber', None, seg=5); L.lathe((x, 2.40, z), [(.30, 0), (.27, .07), (.12, .19), (.05, .23), (.02, .26)], 'metal_green', seg=18, surf='metal'); L.disc((x, 2.415, z), (0, -1, 0), .27, 'paint_white', 18); glow_globe(L, (x, 2.43, z), .06, PMP, (1, .9, .7), 5, 8, 4); L.light((x, 2.36, z), (.16, .16), 74, (1, .88, .66), PMP); L.lights[-1]['flick'] = 1; surgery = L.lights[-1]
    for a, d in ((.35, .95), (.35 + math.pi, .95)): cable(L, (x + math.sin(a) * d, .52, z + math.cos(a) * d), (x + math.sin(a) * d + .5, .02, z + math.cos(a) * d + .3), .06, .012, 'hide')
    floor_decal(L, x, z, 2.6, 'stain0', .4, 0, .95, tint=OLD); floor_decal(L, x + .9, z - .7, 1.4, 'stain0', 2.4, 0, .9, tint=OLD); dragged(L, (x - .2, z - 1.2), (x - 1.4, z - 3.6), seed=21); lay(L, 'metal_tool_chest', x + 1.5, z + .5, roty(-1.4)); lay(L, 'wheelchair_01', x - 1.7, z + .9, roty(2.2)); dummy(L, (x - 1.7, .50, z + .9), 2.2, 1)
    # Airlock: masks for everybody who came down here
    for k in range(8): L.box((5.0 + k * .62 - .03, 1.52, 61.60), (5.0 + k * .62 + .03, 1.58, 61.70), 'steel_dark', bevel=.006) if k not in (2, 5) else None
    masks = 0
    for k in range(8):
        if k in (2, 5, 6): continue
        q = dict(name='old_gas_mask', pos=A(5.0 + k * .62, 1.30, 61.55), M=roty(math.pi), col='none', surf=None, tint=(1, 1, 1), fixed=True); w = verts(q); q['pos'] = q['pos'] + A(0, 0, 61.63 - w[:, 2].max()); L.props.append(q); masks += 1
    for x, z, a in ((28.6, 30.2, 0),): pass
    for q in [q for q in L.props if q['name'] == 'SchoolChair_01' and L.zone_at(q['pos'][0], q['pos'][2]) in (CTL, AIR)][:4]: dummy(L, q['pos'] + A(0, .46, 0), math.atan2(q['M'][0, 2], q['M'][2, 2]), 1)
    for p, a in (((50.0, 0, 42.4), 1.2), ((45.4, 0, 43.0), -1.4), ((23.0, 0, 38.2), 0)): dummy(L, p, a, 0)
    barricade(L, (61.86, 0, 51.6), (-1, 0, 0), 2.6, hr) if False else None
    # cables that let go of the ceiling
    tun = [(i, j) for j in range(1, 31) for i in range(1, 31) if P.z[j, i] == TUN and P.z[j, i + 1] == TUN and P.z[j, i - 1] == TUN]; hr.shuffle(tun)
    for i, j in tun[:15]:
        x, z = i * 2 + 1, j * 2 + 1; a = hr.uniform(-.6, .6, 2)
        for k in range(3): cable(L, (x - 1.6 + a[0], 3.09, z + a[1] + k * .07), (x + 1.6, 3.09, z + a[1] * .3 - k * .05), hr.uniform(.12, .62), hr.uniform(.008, .016), ('rubber', 'rubber', 'metal_red')[k])
        loose(L, (x + a[1], 3.09, z - a[0]), hr.uniform(.5, 1.1), hr, .010)
    for x, z in ((46, 38.5), (22, 40), (32, 41), (30, 35)): L.emit((x - .14, 2.96, z - .06), (.28, 0, 0), (0, 0, .12), 'plain', None, 3.0, RED); L.light((x, 2.94, z), (.28, .12), 16, RED)
    W3 = Walls(L, ('concrete', 'concrete_rough', 'brick', 'brick_cream', 'plaster_worn'), 434); streaks(L, W3, 120, (TUN, STO, FLD, GEN, BLA, AIR, PMP), ('drip0', 'drip1', 'rust0'), (.34, .27, .21)); streaks(L, W3, 26, (BOI,), ('rust0', 'drip1'), (.40, .24, .14))
    for _ in range(40): W3.decal(str(W3.rng.choice(['mold0', 'mold1', 'crack0', 'crack1'])), *(2 * [W3.rng.uniform(.8, 2.0)]), alpha=.9)
    for _ in range(16): W3.decal(str(W3.rng.choice(['hand0', 'hand1'])), .26, .26, W3.rng.uniform(.4, 2.0), (TUN, STO, PMP, BLA), tint=OLD)
    for x, z in ((30.4, 32.6), (34.6, 31.4), (28, 34.2)): papers(L, x, z, 9, 1.3, hr)
    last = dying(L, hr, 9, (TUN, STO, AIR, BLA, CTL), 8); shafts(L, last + [surgery], 1.0, 1.9); shafts(L, [l for l in L.lights if l['zone'] == BOI and l['kind'] == 'rect' and l['dir'][1] < -.9 and l['power'] > 60], 1.1, 2.6)
    # ---------------- markers
    for k in range(12): L.mark('spawn', (3.6 + (k % 6) * 1.3, 0, 57.6 + (k // 6) * 1.9), -math.pi / 2)
    L.mark('monster', (46, 0, 10)); L.mark('monster', (28.5, 0, 16)); L.mark('monster', (30, 0, 60))
    for p in ((60.6, .05, 11), (49.4, .05, 9.5), (61, .05, 21), (25.2, 4.25, 8), (42.9, 4.25, 20), (16.6, .05, 12.8), (3.2, .05, 3.4), (31.5, .05, 61), (58, .05, 28.8), (30, 6.15, 12.8)): L.mark('item', p, rng.uniform(0, 6))
    for p in ((25, 7.5, 24.2), (28.9, .1, 46.2), (17, .1, 48), (27.2, 8.3, 23.4), (3.4, .1, 18.6), (61.3, .1, 62) if False else (61.2, .1, 32.8), (37.4, .1, 35.2)): L.mark('tape', p)
    for k in range(200):
        i, j = rng.integers(0, 32, 2); z = P.z[j, i]
        if z in (TUN, STO, PMP, BOI, GEN, FLD) and len(L.markers['shard']) < 26:
            x, zz = i * 2 + 1 + rng.uniform(-.4, .4), j * 2 + 1 + rng.uniform(-.4, .4)
            if all((q['pos'][0] - x) ** 2 + (q['pos'][2] - zz) ** 2 > 20 for q in L.markers['shard']): L.mark('shard', (x, Z[z].get('floor_y', 0), zz))
    for p in ((30, 4.25, 7), (43, 4.25, 12), (38, 6.15, 12.8), (8.2, 4.5, 6), (55, 2.4, 35.4)): L.mark('shard', p)
    L.water.append(dict(x0=8, z0=28, x1=20, z1=38, y=-.32, kind='dark', zone=FLD))
    # Concrete drinks light: the tunnels, stores and airlock need far more of it than the boiler hall does.
    for l in L.lights: l['power'] *= {TUN: 2.7, AIR: 2.5, STO: 3.0, FLD: 2.4, PMP: 2.2, GEN: 2.4}.get(P.zone(l['pos'][0], l['pos'][2]), 1.5)
    M = mats_for(L)
    for m, k in (('concrete_floor', 1.0), ('concrete_rough', .7), ('linoleum', .5), ('grate', 0)):
        if m in M: M[m]['wet'] = k
    for m in ('concrete', 'concrete_rough', 'brick', 'concrete_dark'): M[m]['grime'] = 1.0
    return L, P, Z, dict(title='The Pipeworks', materials=M, sky=(0, 0, 0), ground_markers=('spawn', 'monster'), probe_y=[.6, 2.3, 5.2], spp=32)
if __name__ == '__main__':
    L, P, Z, meta = make(); Builder(L, P, Z, None, meta).run()
