"""Crossing Street: where children used to learn how to cross a road. The lights still work. So does the one who watches."""
from games import *
from outdoor import Ground, tree, lamp, hedge, moon, bars, SODIUM
WARM = (1.0, .66, .30); SICK = (.72, 1.0, .62)

def window(L, x, y, z, n, w, h, lit, zone, frame='chalk', bars_=(1, 1), seed=0):
    """A sash window in a house front: a lamp behind the curtain, or nothing at all."""
    n = A(*n); u = A(n[2], 0, -n[0]); c = A(x, y, z); Q = lambda a, b, d0, d1, m, bv=0: L.box(np.minimum(c + u * a[0] + A(0, a[1], 0) + n * d0, c + u * b[0] + A(0, b[1], 0) + n * d1), np.maximum(c + u * a[0] + A(0, a[1], 0) + n * d0, c + u * b[0] + A(0, b[1], 0) + n * d1), m, None, skip='z+' if n[2] < 0 else 'z-' if n[2] > 0 else 'x+' if n[0] < 0 else 'x-', bevel=bv, density=.7, zone=zone)
    Q((-w / 2 - .16, -h / 2 - .14), (w / 2 + .16, -h / 2 - .04), 0, .17, 'concrete'); Q((-w / 2 - .12, h / 2 + .06), (w / 2 + .12, h / 2 + .20), 0, .10, 'concrete')
    for s in (-1, 1): Q((s * w / 2 - .055, -h / 2), (s * w / 2 + .055, h / 2), 0, .075, frame); Q((-w / 2, s * h / 2 - .055), (w / 2, s * h / 2 + .055), 0, .075, frame)
    for k in range(bars_[0]): a = -w / 2 + w * (k + 1) / (bars_[0] + 1); Q((a - .018, -h / 2), (a + .018, h / 2), 0, .05, frame)
    for k in range(bars_[1]): a = -h / 2 + h * (k + 1) / (bars_[1] + 1); Q((-w / 2, a - .022), (w / 2, a + .022), 0, .055, frame)
    if lit:
        col, st = lit; m = .30 + .12 * (seed % 3)      # curtains half drawn: the middle is brighter than the sides
        for a, b, k in ((-w / 2, -w * m / 2, .42), (-w * m / 2, w * m / 2, 1.0), (w * m / 2, w / 2, .42)): L.emit(c + u * a - A(0, h / 2, 0) + n * .012, u * (b - a), A(0, h, 0), 'plain', zone, st * k, col)
        L.light(c + n * .22, (w * .8, h * .8), 26 * st, col, zone, dir=tuple(n * A(1, 0, 1) + A(0, -.35, 0)))
    else: L.quad(c - u * w / 2 - A(0, h / 2, 0) + n * .012, u * w, A(0, h, 0), 'glass_dark', None, zone, split=False, density=.6)
def front_door(L, x, z, n, mat, zone, lamp_on=True, num=0):
    n = A(*n); u = A(n[2], 0, -n[0]); c = A(x, 0, z); Q = lambda a, b, d0, d1, m, bv=.015, s='wood': (lambda p, q: L.box(np.minimum(p, q), np.maximum(p, q), m, s, bevel=bv, density=.8, zone=zone))(c + u * a[0] + A(0, a[1], 0) + n * d0, c + u * b[0] + A(0, b[1], 0) + n * d1)
    Q((-.95, .12), (.95, .34), 0, 1.10, 'concrete', .03, 'concrete'); Q((-.80, .12), (.80, .23), 1.10, 1.45, 'concrete', .03, 'concrete')
    for s in (-1, 1): Q((s * .62 - .09, .34), (s * .62 + .09, 2.72), 0, .16, 'chalk')
    Q((-.78, 2.72), (.78, 2.92), 0, .24, 'chalk', .03); Q((-.53, .34), (.53, 2.32), 0, .07, mat); L.emit(c + u * -.50 + A(0, 2.40, 0) + n * .03, u * 1.0, A(0, .28, 0), 'plain', zone, .9 if lamp_on else .02, WARM)
    for a, b in ((-.42, -.05), (.05, .42)):
        for y0, y1 in ((.50, 1.12), (1.26, 2.18)): Q((a, y0), (b, y1), .07, .092, mat, .010, None)
    L.lathe(c + u * .40 + A(0, 1.16, 0) + n * .12, [(0, -.035), (.035, -.012), (.035, .012), (0, .035)], 'brass', seg=10, density=.3); Q((-.16, 1.18), (.16, 1.225), .09, .104, 'brass', .004, None)
def house(L, x0, x1, side, h, mat, base, door, zone, rng, lit=(), shop=None, dcol='door_green', gable=False):
    """The front of a house. side -1: the north side of the street, its front looks south."""
    z = 2.15 if side < 0 else 25.85; n = A(0, 0, -side); d = n[2]; w = x1 - x0; Q = lambda a, b, y0, y1, d0, d1, m, bv=.02, s='concrete', den=1: L.box((a, y0, min(z + d * d0, z + d * d1)), (b, y1, max(z + d * d0, z + d * d1)), m, s, bevel=bv, zone=zone, density=den)
    o = A(x0 if d > 0 else x1, 0, z + d * .16); u = A(d * w, 0, 0); L.quad(o + A(0, .9, 0), u, (0, h - .9, 0), mat, 'concrete', zone); L.quad(o + A(0, .1, 0) + n * .05, u, (0, .8, 0), base, 'concrete', zone); Q(x0, x1, .86, .94, .16, .24, 'concrete', .02, 'concrete', .6)
    for x in (x0, x1): L.quad((x, .1, z) if (d > 0) == (x == x1) else (x, .1, z + d * .16), (0, 0, d * .16) if (d > 0) == (x == x1) else (0, 0, -d * .16), (0, h - .1, 0), mat, None, zone, split=False, density=.5)
    Q(x0 - .06, x1 + .06, h - .10, h + .16, 0, .42, 'concrete', .04); Q(x0, x1, h - .32, h - .10, .16, .30, 'chalk', .02, None, .6)
    for x in np.arange(x0 + .5, x1 - .2, .9): Q(x - .05, x + .05, h - .34, h - .12, .16, .38, 'chalk', 0, None, .5)
    e = 1.72; top = h + 1.55; a, b = z + d * .40, z - d * (e - .4) * .9; L.quad((x0 if d > 0 else x1, h + .14, a), (d * w, 0, 0), (0, top - h - .14, b - a), 'rooftile', 'concrete', zone)
    for x in ([x0 + .7] if w < 7 else [x0 + .8, x1 - 1.4]): Q(x, x + .7, h + .4, h + 2.35, -.95, -.35, 'brick', .02); [L.lathe((x + .20 + .3 * k, h + 2.33, z - d * .65), [(.10, 0), (.11, .05), (.09, .12), (.10, .34), (.07, .34)], 'rust', seg=10, density=.4) for k in (0, 1)]
    q = z + d * .16; m = max(2, int(round((w - .6) / 2.1))); X = [x0 + w * (k + .5) / m for k in range(m)]
    for f in range(1 if h < 5.6 else 2):       # upstairs
        y = 4.15 + 2.55 * f
        if y + 1 > h - .3: break
        for k, x in enumerate(X): window(L, x, y, q, n, 1.05, 1.55, (WARM, .55) if (f, k) in lit else None, zone, seed=k)
    if shop:
        name, col = shop; k = door * (w / 2 - 1.15); cx = (x0 + x1) / 2 - np.sign(k) * .95; ww = w - 3.3; window(L, cx, 1.78, q, n, ww, 1.75, (col, .62), zone, 'gloss_black', (2, 0)); front_door(L, (x0 + x1) / 2 + k, q, n, dcol, zone)
        sign(L, (cx, 3.12, q), tuple(n), min(ww, 4.2), name, zone, col, 40, 1.3)
        for s in range(int(ww / .42)):      # the awning, in two colours
            xa = cx - ww / 2 + s * .42; o = A(xa if d > 0 else xa + .42, 2.92, q); L.quad(o + n * 1.15 - A(0, .48, 0), (d * .42, 0, 0), -n * 1.15 + A(0, .48, 0), 'booth' if s % 2 else 'chalk', None, zone, split=False, density=.7); L.quad(o + n * 1.15 - A(0, .66, 0), (d * .42, 0, 0), (0, .18, 0), 'booth' if s % 2 else 'chalk', None, zone, split=False, density=.7)
    else:
        for k, x in enumerate(X):
            if abs(x - ((x0 + x1) / 2 + door * (w / 2 - 1.2))) < 1.2: continue
            window(L, x, 1.85, q, n, 1.15, 1.6, (WARM, .5) if ('g', k) in lit else None, zone, seed=k + 1)
        front_door(L, (x0 + x1) / 2 + door * (w / 2 - 1.2), q, n, dcol, zone, bool(lit))
    L.tube([A(x1 - .18, h - .1, q + d * .10), A(x1 - .18, .3, q + d * .10), A(x1 - .18, .16, q + d * .30)], .05, 'signal', 'climb', seg=8, cseg=5, bend=.1, density=.4, zone=zone)
def car(L, x, z, yaw, mat, zone):
    """A small old saloon with its tyres down, that nobody came back for."""
    R = roty(yaw); at = lambda p: A(x, 0, z) + R @ A(*p); prof = [(-1.95, .42), (-1.98, .62), (-1.90, .82), (-1.12, .92), (-.72, 1.36), (.52, 1.40), (1.00, .96), (1.72, .88), (1.92, .74), (1.96, .50), (1.90, .36)]; W = .74
    def shell(pr_, w0, m, z0=0, k=1.0):
        n = len(pr_)
        for s in (-1, 1):
            P = [at((s * (w0 - (.13 if q[1] > .95 else 0)), q[1], q[0])) for q in pr_]; c = at((s * w0, .7, 0)); nn = R @ A(s, .12, 0); I = [t for i in range(n) for t in (n, i, (i + 1) % n)]; facing(L, m, P + [c], [nn] * (n + 1), [(q[0], q[1]) for q in pr_] + [(0, .7)], [((q[0] + 2) / 4, q[1] / 1.5) for q in pr_] + [(.5, .5)], I, (4, 1.4), zone)
        for i in range(n - 1):
            a, b = pr_[i], pr_[i + 1]; wa, wb = (w0 - (.13 if q[1] > .95 else 0) for q in (a, b)); t = A(0, b[1] - a[1], b[0] - a[0]); nn = R @ norm(A(0, t[2], -t[1])); facing(L, m, [at((-wa, a[1], a[0])), at((wa, a[1], a[0])), at((wb, b[1], b[0])), at((-wb, b[1], b[0]))], [nn] * 4, [(0, 0), (1.5, 0), (1.5, np.linalg.norm(t)), (0, np.linalg.norm(t))], [(0, 0), (1, 0), (1, 1), (0, 1)], [0, 1, 2, 0, 2, 3], (1.5, float(np.linalg.norm(t))), zone)
    shell(prof, W, mat); G = lambda a, b, s: (lambda P: facing(L, 'glass_dark', P, [R @ A(s, .35, 0)] * 4, [(0, 0), (1, 0), (1, 1), (0, 1)], [(0, 0), (1, 0), (1, 1), (0, 1)], [0, 1, 2, 0, 2, 3], (.6, .4), zone))([at((s * (W - .015), .97, a)), at((s * (W - .015), .97, b)), at((s * (W - .11), 1.31, b + (.24 if b < 0 else -.10 if b < .3 else -.34))), at((s * (W - .11), 1.31, a + (.30 if a < -.5 else .04)))])
    for s in (-1, 1): G(-1.02, -.22, s); G(-.12, .86, s)
    for a, b in (((.98, .985), (.55, 1.375)), ((-1.10, .945), (-.75, 1.335))): t = A(0, b[1] - a[1], b[0] - a[0]); nn = R @ norm(A(0, abs(t[2]), .8 * np.sign(a[0]))); o = nn * .012; facing(L, 'glass_dark', [at((-.60, a[1], a[0])) + o, at((.60, a[1], a[0])) + o, at((.52, b[1], b[0])) + o, at((-.52, b[1], b[0])) + o], [nn] * 4, [(0, 0), (1, 0), (1, 1), (0, 1)], [(0, 0), (1, 0), (1, 1), (0, 1)], [0, 1, 2, 0, 2, 3], (1.2, .5), zone)
    for zz in (-1.22, 1.22):
        for s in (-1, 1): L.tube([at((s * (W - .10), .27, zz)), at((s * (W + .02), .27, zz))], .29, 'rubber', None, seg=18, caps=True, density=.4, zone=zone); L.tube([at((s * (W + .0), .27, zz)), at((s * (W + .035), .27, zz))], .16, 'steel', None, seg=14, caps=True, density=.4, zone=zone)
    for zz in (-1.99, 1.97): c = at((0, .46, zz)); L.box(c - A(.78, .06, .05), c + A(.78, .06, .05), 'steel', None, bevel=.03, R=R, at=c, density=.5, zone=zone)
    for s in (-1, 1): c = at((s * .52, .70, 1.93)); L.tube([c - R @ A(0, 0, .04), c + R @ A(0, 0, .03)], .10, 'steel', None, seg=14, caps=True, density=.4, zone=zone); c = at((s * .56, .68, -1.965)); L.box(c - A(.09, .06, .02), c + A(.09, .06, .02), 'metal_red', None, bevel=.01, R=R, at=c, density=.4, zone=zone)
    P = [at(p) for p in ((-W, .2, -1.95), (W, .2, -1.95), (-W, .2, 1.95), (W, .2, 1.95), (-W, .92, -1.95), (W, .92, -1.95), (-W, .90, 1.95), (W, .90, 1.95), (-.62, 1.39, -.74), (.62, 1.39, -.74), (-.62, 1.40, .54), (.62, 1.40, .54), (-W, .93, -1.12), (W, .93, -1.12), (-W, .95, 1.02), (W, .95, 1.02))]
    Q = lambda a, b, c, d: [a, b, c, a, c, d]; L.collide(P, Q(0, 4, 5, 1) + Q(2, 3, 7, 6) + Q(0, 2, 6, 4) + Q(1, 5, 7, 3) + Q(4, 12, 13, 5) + Q(12, 8, 9, 13) + Q(8, 10, 11, 9) + Q(10, 14, 15, 11) + Q(14, 6, 7, 15) + Q(12, 14, 10, 8) + Q(13, 9, 11, 15), 'metal')

def make():
    MATS['glass_dark'] = dict(tex='paint_metal', tint=(.055, .065, .085), rough=-.55, metal=.1); UVS['glass_dark'] = 1.6
    L = Level('street', UVS); P = Plan(32, 14); rng = np.random.default_rng(4); pr = L.prop; RD, SCH, PRK = 1, 2, 3; L.lm_density = 12.0
    t = dict(h=9.0, wall='brick', wsurf='concrete', floor='asphalt', fsurf='concrete', ceil=None, trim='concrete', fog=.018, fogColor=(.036, .046, .072), ambience='night', reverb='open', casing=False, out=1, facade={0: dict(wall='brick', h=5.0)}); Z = {RD: dict(t, name='Crossing Street'), SCH: dict(t, name='The School Gate'), PRK: dict(t, name='The Far Side', fog=.024, fogColor=(.030, .038, .058))}
    L.zdefs = Z; P.z[1:13, 1:31] = RD; P.z[1:13, 1:7] = SCH; P.z[1:13, 23:31] = PRK; P.build(L, Z, t=.30)

    # ---------------------------------------------------------------- pavements and what is painted on the road
    for z0, z1, e in ((2.15, 7.6, 7.6), (20.4, 25.85, 20.4)):
        for x0 in range(2, 48, 8):
            a, b = max(x0, 2.15), min(x0 + 8, 48.5); L.box((a, -.05, z0), (b, .12, z1), 'cobble', 'concrete', skip='y-,x-,x+')
        for x0 in np.arange(2.2, 48.4, 1.0): L.box((x0 + .012, -.05, e - .09), (min(x0 + .988, 48.5), .145, e + .09), 'concrete', 'concrete', bevel=.03, density=.6)
    zebra = lambda x0, x1: [L.quad((x0, .005, z + .56), (x1 - x0, 0, 0), (0, 0, -.56), 'chalk', None, density=.6, split=False) for z in np.arange(8.05, 19.9, 1.12)]
    zebra(14.7, 17.1); zebra(45.6, 48.0)
    for x in np.arange(18.6, 44.6, 2.6): L.quad((x, .005, 14.06), (1.3, 0, 0), (0, 0, -.12), 'chalk', None, density=.6, split=False)
    for x in (13.9, 48.7): L.quad((x, .005, 20.2), (.30, 0, 0), (0, 0, -12.4), 'chalk', None, density=.6)
    for z in (8.05, 19.85): [L.quad((x, .005, z + .05), (6.0, 0, 0), (0, 0, -.10), 'paint_yellow', None, density=.6, split=False) for x in np.arange(18.0, 44, 6.4)]
    for k, (i, j) in enumerate(((0, 0), (1, 0), (2, 0), (3, -.5), (3, .5), (4, 0), (5, -.5), (5, .5), (6, 0))):       # hopscotch, in chalk
        x, z = 22.4 + i * .52, 23.2 + j * .52
        for a, b in (((x - .24, z - .24), (x + .24, z - .24)), ((x - .24, z + .24), (x + .24, z + .24)), ((x - .24, z - .24), (x - .24, z + .24)), ((x + .24, z - .24), (x + .24, z + .24))): w = .018; L.quad((min(a[0], b[0]) - w, .125, max(a[1], b[1]) + w), (abs(a[0] - b[0]) + 2 * w, 0, 0), (0, 0, -abs(a[1] - b[1]) - 2 * w), 'chalk', None, density=.5, split=False)

    # ---------------------------------------------------------------- the houses. Somebody is at home in some of them
    N_ = ((2.4, 10.2, 7.7, 'brick', 'concrete', -.9, {(0, 1), ('g', 2)}, None, 'door_red'), (10.2, 17.0, 6.9, 'stucco', 'oldstone', .9, {(0, 0)}, None, 'door_green'), (17.0, 24.6, 7.7, 'brick_cream', 'concrete_dark', .9, {(1, 1)}, ('rl_toys', (1.0, .52, .22)), 'door_blue'), (24.6, 31.0, 6.9, 'stucco_b', 'oldstone', -.9, set(), None, 'door_red'), (31.0, 39.0, 7.9, 'brick', 'concrete', .9, {(0, 2), ('g', 0)}, None, 'door_green'), (39.0, 46.0, 6.9, 'stucco', 'oldstone', -.9, {(0, 1)}, None, 'door_blue'))
    S_ = ((2.4, 9.4, 6.9, 'stucco_b', 'oldstone', .9, {(0, 0)}, None, 'door_blue'), (9.4, 17.6, 7.9, 'brick', 'concrete', -.9, {(0, 2), (1, 0)}, None, 'door_green'), (17.6, 24.2, 6.9, 'stucco', 'oldstone', .9, set(), None, 'door_red'), (24.2, 32.2, 7.7, 'brick_cream', 'concrete_dark', -.9, {(0, 0)}, ('rl_bread', (1.0, .74, .34)), 'door_green'), (32.2, 38.8, 6.9, 'brick', 'concrete', .9, {(0, 1)}, None, 'door_blue'), (38.8, 46.0, 7.9, 'stucco_b', 'oldstone', -.9, {('g', 2), (1, 1)}, None, 'door_red'))
    for side, H in ((-1, N_), (1, S_)):
        for x0, x1, h, m, b, dr, lit, shop, dc in H: house(L, x0, x1, side, h, m, b, dr, None, rng, lit, shop, dc)

    # ---------------------------------------------------------------- behind the start: the school, and its gate
    L.quad((2.17, 0, 20.4), (0, 0, -12.8), (0, 7.6, 0), 'brick', 'concrete', SCH); L.box((2.15, 7.5, 7.4), (2.75, 7.86, 20.6), 'concrete', 'concrete', bevel=.04); L.box((2.15, 3.3, 7.6), (2.36, 3.5, 20.4), 'concrete', 'concrete', bevel=.02)
    for y in (2.0, 5.3):
        for z in (8.9, 11.0, 17.0, 19.1): window(L, 2.18, y, z, (1, 0, 0), 1.35, 1.8, (SICK, .42) if (y, z) in ((5.3, 11.0), (2.0, 19.1)) else None, SCH, bars_=(2, 2), seed=int(z))
    for z0, z1 in ((12.86, 13.96), (14.04, 15.14)): L.box((2.18, .12, z0), (2.28, 2.5, z1), 'door_green', 'wood', bevel=.02)
    L.box((2.18, 2.5, 12.5), (2.46, 2.75, 15.5), 'concrete', 'concrete', bevel=.03); [L.box((2.18, 0, z - .16), (2.42, 2.5, z + .16), 'concrete', 'concrete', bevel=.03) for z in (12.66, 15.34)]; [L.box((2.18, 0, 12.3), (3.2 - .4 * k, .06 + .06 * k, 15.7), 'concrete', 'concrete', bevel=.02) for k in (0, 1)]
    sign(L, (2.18, 4.35, 14.0), (1, 0, 0), 5.0, 'rl_school', SCH, (1.0, .84, .50), 46, 1.2)
    sc = [(7.7, 9.9), (18.1, 20.3)]
    for z0, z1 in sc: L.box((11.86, 0, z0), (12.14, .5, z1), 'brick', 'concrete', bevel=.02); bars(L, (12, z0), (12, z1), 1.9, SCH, y=.5) if False else [L.tube([(12, .5, z), (12, 1.9, z)], .016, 'signal', None, seg=5, density=.4) for z in np.arange(z0 + .1, z1, .16)]; [L.tube([(12, y, z0), (12, y, z1)], .022, 'signal', 'metal', seg=6, density=.4) for y in (.62, 1.78)]; L.collide([(12, y, z) for y in (.5, 1.85) for z in (z0, z1)], [0, 1, 2, 1, 3, 2, 0, 2, 1, 1, 2, 3], 'metal', opaque=False)
    for z in (7.75, 9.95, 18.05, 20.25): L.box((11.72, 0, z - .28), (12.28, 2.25, z + .28), 'brick', 'climb', bevel=.03); L.box((11.64, 2.25, z - .36), (12.36, 2.42, z + .36), 'concrete', 'concrete', bevel=.04); L.lathe((12, 2.42, z), [(.10, 0), (.24, .14), (.26, .26), (.16, .44), (0, .48)], 'concrete', seg=16, surf='concrete')
    screen(L, (2.18, 1.72, 10.0), (1, 0, 0), 'scoreboard', SCH, k=0) if False else None

    # ---------------------------------------------------------------- the lights: two over the road, two at its sides, and the big one behind her
    for z in (6.9, 21.1): L.tube([(47.1, 0, z), (47.1, 6.1, z)], .11, 'signal', 'climb', seg=12, cseg=6); L.lathe((47.1, .1, z), [(.26, 0), (.26, .2), (.15, .34)], 'signal', seg=14, surf='metal')
    truss(L, (47.1, 5.75, 6.9), (47.1, 5.75, 21.1), .16, 'signal')
    for z in (10.8, 17.2): signal(L, 47.0, 4.55, z, -math.pi / 2, .26, RD); L.tube([(47.1, 5.55, z), (47.1, 5.68, z)], .05, 'signal', None, seg=8)
    sign(L, (46.9, 6.5, 14.0), (-1, 0, 0), 4.6, 'rl_stop', RD, (1, .84, .5), 40, 1.4)
    for x, z in ((17.8, 7.2), (17.8, 20.8), (30.8, 7.2), (33.4, 20.8)): signal(L, x, 2.75, z, -math.pi / 2, .15, RD, pole=.12)
    L.lathe((52.2, 0, 14), [(1.75, -.05), (1.75, .10), (1.66, .14), (0, .16)], 'concrete', seg=40, surf='concrete'); L.lathe((52.2, .0, 14), [(1.80, 0), (1.80, .09), (1.74, .10)], 'paint_yellow', seg=40, density=.6)
    signal(L, 57.6, 5.0, 14.0, -math.pi / 2, .84, PRK, pole=0.0); L.light((56.2, 5.0, 14), (2.0, 5.0), 40, (.6, .7, 1), PRK, dir=(1, 0, 0))

    # ---------------------------------------------------------------- the far side: a park that nobody was allowed to reach
    G = Ground(64, 28); L.box((49.0, -.05, 2.15), (61.85, .06, 7.4), 'moss', 'foliage', skip='y-'); L.box((49.0, -.05, 20.6), (61.85, .06, 25.85), 'moss', 'foliage', skip='y-'); L.box((56.0, -.05, 7.4), (61.85, .06, 20.6), 'moss', 'foliage', skip='y-')
    for a, b in (((49.0, 7.4), (56.1, 7.4)), ((49.0, 20.6), (56.1, 20.6)), ((56.0, 7.4), (56.0, 20.6))): L.box((min(a[0], b[0]) - .09, -.05, min(a[1], b[1]) - .09), (max(a[0], b[0]) + .09, .14, max(a[1], b[1]) + .09), 'concrete', 'concrete', bevel=.03)
    for x, z, h, sd in ((53.5, 4.6, 7.2, 3), (59.6, 8.6, 7.8, 5), (59.8, 19.2, 7.4, 8), (54.0, 23.2, 7.0, 11), (49.6, 4.0, 6.0, 14)): tree(L, G, x, z, h, np.random.default_rng(sd), y=.02, limbs=5)
    for z0, z1 in ((2.4, 9.8), (18.2, 25.6)): hedge(L, G, 60.8, z0, 61.7, z1, 2.4, .8, rng, PRK)
    hedge(L, G, 60.8, 9.8, 61.7, 18.2, 3.2, .8, rng, PRK); hedge(L, G, 49.2, 2.35, 60.6, 3.0, 2.2, .7, rng, PRK); hedge(L, G, 49.2, 25.0, 60.6, 25.65, 2.2, .7, rng, PRK)
    # swings, one of them still going
    for x in (56.6, 59.4): L.tube([(x, 0, 21.9), (x, 2.5, 22.6), (x, 0, 23.3)], .04, 'metal_red', 'climb', seg=8, cseg=5, density=.5)
    L.tube([(56.5, 2.5, 22.6), (59.5, 2.5, 22.6)], .045, 'metal_red', 'climb', seg=8, cseg=5, density=.5)
    for x, a in ((57.4, .0), (58.6, .55)): b = A(x, 2.5 - 1.95 * math.cos(a), 22.6 + 1.95 * math.sin(a)); [L.tube([(x + s, 2.5, 22.6), b + A(s, 0, 0)], .010, 'steel', None, seg=4, density=.3) for s in (-.2, .2)]; L.box(b - A(.24, .02, .10), b + A(.24, .02, .10), 'plank', None, bevel=.012, R=rotx(-a), at=b, density=.6)
    for z, x in ((5.6, 57.4), (5.6, 51.6)): pr('painted_wooden_bench', (x, .06, z), 0 if x > 55 else .2)
    DR.dummy(L, (57.4, .06, 5.6), 0, 1, 1)

    # ---------------------------------------------------------------- light
    moon(L, d=(.38, -.70, .46), power=.62)
    for x, z in ((8.0, 7.0), (22.0, 21.0), (28.6, 7.0), (36.6, 21.0), (43.4, 7.0), (14.4, 21.0)): lamp(L, G, x, z, 0 if z < 14 else math.pi, None, 120, y=.12)
    lamp(L, G, 50.4, 9.0, 0, PRK, 100, y=0, flick=True); lamp(L, G, 50.4, 19.4, 0, PRK, 100, on=False, y=0)

    # ---------------------------------------------------------------- what is left in the street
    for x, z, a, m in ((21.6, 7.0, math.pi / 2, 'metal_green'), (36.8, 6.9, math.pi / 2 + .03, 'metal_red'), (28.4, 21.0, -math.pi / 2, 'metal_cream'), (41.6, 21.1, -math.pi / 2 + .04, 'metal_blue'), (6.2, 9.2, 1.2, 'metal_cream')): car(L, x, z, a, m, None)
    pr('covered_car', (7.4, 0, 18.6), .35); [pr('concrete_road_barrier_02', (3.6 + .05 * k, 0, 12.6 + 1.9 * k), math.pi / 2 + .1 * k) for k in ()]
    for n_, p, a in (('korean_public_payphone_01', (13.0, .12, 2.9), 0), ('metal_trash_can', (10.0, .12, 6.6), 0), ('metal_trash_can', (33.0, .12, 6.7), .4), ('trashbag', (32.3, .12, 6.4), 0), ('trashbag', (24.0, .12, 3.0), 1), ('metal_trash_can', (25.6, .12, 21.4), 0), ('painted_wooden_bench', (27.6, .12, 4.0), 0), ('painted_wooden_bench', (20.6, .12, 24.0), math.pi), ('garden_gnome', (25.4, .12, 3.0), .2), ('garden_gnome', (39.8, .12, 24.9), 3.0), ('garden_gnome', (12.2, .12, 24.9), 2.6), ('planter_box_01', (31.8, .12, 3.0), 0), ('planter_box_02', (18.2, .12, 3.0), 0), ('planter_box_01', (39.2, .12, 24.9), 0), ('planter_box_02', (25.0, .12, 25.0), 0), ('rubber_duck_toy', (23.2, .125, 23.9), 1), ('WetFloorSign_01', (34.4, 0, 9.0), .4), ('wheelchair_01', (43.6, .12, 23.6), 2.2), ('old_tyre', (9.8, 0, 19.6), 0), ('vintage_suitcase', (4.6, 0, 11.6), .5), ('Television_01', (30.2, .12, 24.0), 3.4), ('cardboard_box_01', (31.0, .12, 24.4), .6), ('SchoolChair_01', (4.0, 0, 16.6), 1.8), ('fern_02', (31.6, .12, 25.0), 0), ('utility_box_01', (16.6, .12, 2.9), 0)): pr(n_, p, a)
    for x, z, a, s in ((24.0, 5.0, .4, 0), (33.6, 3.6, -.3, 0), (42.0, 4.4, .6, 0), (19.2, 23.4, 2.8, 0), (35.6, 23.4, 3.3, 0), (30.0, 23.4, 2.6, 0), (20.6, 23.92, math.pi, 1), (27.6, 4.06, 0, 1), (45.0, 23.0, 3.6, 0)): DR.dummy(L, (x, .12, z), a, s, 1)      # the ones who were too slow
    for x, z in ((26.4, 11.2), (32.8, 16.8), (39.8, 12.4)): L.lathe((x, .004, z), [(.42, 0), (.42, .02), (.38, .026), (0, .026)], 'signal', seg=24, surf='metal')       # manholes
    for x, z, a in ((20.8, 16.6, .2), (24.8, 9.6, -.3), (30.4, 13.0, .1), (35.2, 10.4, .5), (40.8, 16.4, -.2)): DR.prints_up if False else None
    for x, z in ((29.6, 9.4), (38.2, 18.4), (23.4, 18.6), (42.8, 9.6)):      # cones
        L.box((x - .19, 0, z - .19), (x + .19, .035, z + .19), 'gloss_black', 'default', bevel=.012, density=.5); L.lathe((x, .035, z), [(.135, 0), (.105, .17), (.085, .27), (.06, .40), (.032, .56), (0, .57)], 'cone', seg=16, surf='default', density=.7); L.lathe((x, .035, z), [(.107, .175), (.0875, .268)], 'chalk', seg=16, density=.4)
    W = Walls(L, ('brick', 'stucco', 'stucco_b', 'brick_cream'), 8)
    for c, w in (('claw', .9), ('tally', .8), ('eye', .7), ('poster1', .6), ('poster1', .6), ('ape', .7)): W.decal(c, w, w, 1.7, None)
    for _ in range(30): x, z = rng.uniform(4, 56), rng.uniform(8.4, 19.6); floor_decal(L, x, z, rng.uniform(.6, 1.9), str(rng.choice(['stain0', 'stain2', 'ring', 'scorch'])), rng.uniform(0, 6), .004, rng.uniform(.2, .55))
    for a, b in (((19.0, 12.0), (26.0, 13.4)), ((34.0, 15.6), (41.0, 14.6)), ((44.0, 13.4), (51.2, 14.0))): dragged(L, a, b, .004, 5)
    DR.papers(L, 13.0, 16.5, 8, 2.0, rng); screen(L, (2.18, 1.75, 10.0), (1, 0, 0), 'scoreboard', SCH, k=0) if False else None
    # two boards beside the start line, where those who are out can read them too
    for k, z in enumerate((5.4, 22.6)): L.box((12.9, .12, z - 1.36), (13.02, .95, z - 1.24), 'signal', 'metal', bevel=.01); L.box((12.9, .12, z + 1.24), (13.02, .95, z + 1.36), 'signal', 'metal', bevel=.01); L.box((12.86, .90, z - 1.42), (12.98, 2.70, z + 1.42), 'steel_dark', 'metal', bevel=.03); L.mark('scoreboard', (12.985, 1.80, z), math.pi / 2, w=2.6, h=1.56, slot=k); L.light((13.3, 1.8, z), (1.2, 2.0), 12, (.75, .9, 1), None, dir=(1, 0, 0))
    for k in range(12): L.mark('spawn', (15.0 if k % 2 == 0 else 13.9, 0, 9.9 + (k // 2) * 1.64), -math.pi / 2)
    M = done(L, P, Z, 'Crossing Street', gain=2.1, sky=(.085, .115, .185), ground_markers=('spawn',), probe_y=[.5, 1.7, 3.6, 6.4], spp=28); return M
MATS['cone'] = dict(tex='plaster', tint=(1.0, .30, .06), rough=-.2); UVS['cone'] = 1.0
if __name__ == '__main__': run(make)
