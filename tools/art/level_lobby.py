"""The Canopy: the lobby. A forgotten mall atrium the apes have made their own."""
from build import *
from dress import *
from level_pipes import railing
TUNG = (1.0, .76, .48); MOON = (.62, .78, 1.0); PINK = (1.0, .36, .55); AMB = (1.0, .62, .22)

def make():
    L = Level('lobby', UVS); P = Plan(24, 20); rng = np.random.default_rng(8)
    ATR, SHP, MIR, LNG, GYM, DEP, ENT, SEC, VNT = range(1, 10)
    t = dict(wall='plaster_warm', wsurf='default', floor='terrazzo', fsurf='tile', ceil='plaster', trim='brass', base=(.14, 'woodslat'), casing=False, fog=.006, fogColor=(.16, .13, .10), ambience='lobby', reverb='hall')
    Z = {ATR: dict(t, name='The Canopy', h=11.0, dado=(4.15, 'woodslat', 'brass'), wsurf='wood'), SHP: dict(t, name='Oddities', h=3.9, wall='velour', floor='parquet', fsurf='wood', dado=(1.1, 'woodslat', 'brass'), ceil='paint_brown', reverb='room', ambience='shop', crown=(.1, 'brass')), MIR: dict(t, name='Mirror Hall', h=4.4, floor='parquet', fsurf='wood', reverb='room', crown=(.08, 'brass')),
         LNG: dict(t, name='The Lounge', h=3.9, floor='carpet', fsurf='carpet', dado=(1.1, 'woodslat', 'brass'), reverb='room', ambience='shop'), GYM: dict(t, name='The Jungle Gym', h=7.5, wall='concrete', wsurf='concrete', floor='rubber', fsurf='fabric', ceil='concrete_dark'), DEP: dict(t, name='Departures', h=6.2, wall='concrete', wsurf='concrete', ceil='concrete_dark', ambience='portal', fog=.012),
         ENT: dict(t, name='Arrivals', h=3.9, dado=(1.1, 'woodslat', 'brass'), reverb='room'), SEC: dict(t, name='???', h=2.4, wall='wallpaper', wsurf='wallpaper', floor='carpet', fsurf='carpet', ceil='ceiltile', base=(.1, 'paint_brown'), fog=.03, fogColor=(.42, .36, .17), ambience='hum', reverb='room'), VNT: dict(t, name='A vent', h=1.2, wall='steel_dark', wsurf='metal', floor='steel_dark', fsurf='metal', ceil='steel_dark', base=None, reverb='metal')}
    L.zdefs = Z
    P.room(6, 5, 17, 15, ATR); P.room(17, 5, 23, 10, SHP); P.room(17, 10, 23, 15, MIR); P.room(1, 10, 6, 15, LNG); P.room(1, 3, 6, 10, GYM); P.room(6, 1, 17, 5, DEP); P.room(8, 15, 15, 19, ENT); P.room(18, 16, 21, 19, SEC); P.room(16, 16, 18, 17, VNT); P.z[15:16, 16:17] = 0
    D = lambda x0, z0, x1, z1, k: P.wall(x0, z0, x1, z1, k)
    for z in (6, 7, 8): D(17, z, 17, z + 1, None)
    for z in (11, 12, 13): D(17, z, 17, z + 1, None); D(6, z, 6, z + 1, None)
    for z in (6, 7, 8): D(6, z, 6, z + 1, None)
    for x in range(7, 16): D(x, 5, x + 1, 5, None)
    for x in range(9, 14): D(x, 15, x + 1, 15, None)
    P.z[16:17, 15:16] = VNT; D(15, 16, 15, 17, 'vent'); D(16, 16, 16, 17, None); D(18, 16, 18, 17, 'vent'); D(3, 10, 4, 10, 'low'); D(20, 10, 21, 10, 'low')
    P.build(L, Z, t=.30)
    cx, cz = 23, 20    # tree centre
    # ------------- piers, fascia and gallery around the atrium (x 12..34, z 10..30)
    def pier(x, z, h=11.0, w=.34): L.box((x - w, 0, z - w), (x + w, h, z + w), 'concrete', 'concrete', bevel=.05); [L.box((x - w - .02, y, z - w - .02), (x + w + .02, y + .05, z + w + .02), 'brass', bevel=.01, density=.6) for y in (.30, 4.02)]
    for x, zs in ((14.6, (12.6, 17.2, 22.8, 27.4)), (31.4, (12.6, 17.5, 22.3, 27.4))):   # the middle pairs frame the two wall screens
        for z in zs: pier(x, z)
    G = 4.3
    for lo, hi in (((12.15, 10.15), (14.4, 29.85)), ((31.6, 10.15), (33.85, 29.85)), ((14.4, 27.6), (31.6, 29.85))):
        L.box((lo[0], G - .32, lo[1]), (hi[0], G, hi[1]), 'plaster_warm', 'wood', skip='y+', bevel=.03); L.quad((lo[0], G, hi[1]), (hi[0] - lo[0], 0, 0), (0, 0, lo[1] - hi[1]), 'parquet', 'wood')
    def balustrade(a, b):
        a, b = A(*a), A(*b); l = np.linalg.norm(b - a); d = (b - a) / l; n = max(1, round(l / 1.5)); L.tube([a + A(0, 1.0, 0), b + A(0, 1.0, 0)], .035, 'brass', 'climb', seg=10, cseg=6)
        for i in range(n + 1): p = a + d * l * i / n; L.tube([p, p + A(0, 1, 0)], .02, 'brass', 'climb', seg=8, cseg=5)
        q = np.abs(np.cross(d, A(0, 1, 0))) * .012; L.box(np.minimum(a, b) - q + A(0, .1, 0), np.maximum(a, b) + q + A(0, .84, 0), 'velour', 'fabric', density=.6)
    for a, b in ((((14.36, G, 10.2)), (14.36, G, 14.9)), ((14.36, G, 16.5), (14.36, G, 27.6)), ((31.64, G, 10.2), (31.64, G, 22.8)), ((31.64, G, 24.4), (31.64, G, 27.6)), ((14.4, G, 27.64), (21.8, G, 27.64)), ((24.2, G, 27.64), (31.6, G, 27.64))): balustrade(a, b)
    # skylight: deep coffers with moonlight
    for i in range(5):
        for j in range(4):
            x, z = 14.9 + i * 4.05, 12.4 + j * 5.05; L.emit((x - 1.65, 10.97, z - 2.1), (3.3, 0, 0), (0, 0, 4.2), 'sky', ATR, .55, MOON); L.light((x, 10.9, z), (3.3, 4.2), 62, MOON, ATR)
            for e in (-1, 1): L.box((x + e * 1.8 - .16, 10.45, z - 2.5), (x + e * 1.8 + .16, 11.0, z + 2.5), 'plaster_warm', skip='y+', bevel=.02, density=.5); L.box((x - 1.66, 10.45, z + e * 2.3 - .16), (x + 1.66, 11, z + e * 2.3 + .16), 'plaster_warm', skip='y+', bevel=.02, density=.5)
    # ------------- the tree
    L.lathe((cx, 0, cz), [(2.75, 0), (2.8, .12), (2.72, .52), (2.6, .58), (2.35, .58), (2.3, .42)], 'concrete', seg=40, surf='concrete'); L.disc((cx, .44, cz), (0, 1, 0), 2.32, 'moss', 32, 'foliage'); L.lathe((cx, .58, cz), [(2.72, 0), (2.72, .06), (2.2, .06), (2.2, 0)], 'woodslat', seg=40, surf='wood', density=.7)
    for a in np.arange(0, 2 * math.pi, math.pi / 8): L.light((cx + math.cos(a) * 2.95, .10, cz + math.sin(a) * 2.95), (.25, .1), 2.2, TUNG, ATR, dir=(math.cos(a) * .3, -1, math.sin(a) * .3))
    def limb(pts, r0, r1, seg=14):
        pts = [A(*p) for p in pts]; out = []
        for i in range(len(pts) - 1):
            p0, p1, p2, p3 = pts[max(i - 1, 0)], pts[i], pts[i + 1], pts[min(i + 2, len(pts) - 1)]
            for t in np.linspace(0, 1, 6)[:-1]: out.append(.5 * ((2 * p1) + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
        out.append(pts[-1]); n = len(out); rr = [(r0 + (r1 - r0) * (i / (n - 1)) ** .8) * (1 + .07 * math.sin(i * 2.3)) for i in range(n)]; L.tube(out, r0, 'bark', 'climb', seg=seg, radii=rr, cseg=9); return out[-1]
    limb([(cx, .3, cz), (cx + .15, 2.2, cz - .1), (cx - .1, 4.6, cz + .15), (cx + .2, 7.0, cz), (cx + .1, 8.6, cz + .1)], .82, .34, 20)
    for a in np.arange(0, 6.28, .9): q = a + rng.uniform(-.2, .2); limb([(cx + math.cos(q) * .5, 1.0, cz + math.sin(q) * .5), (cx + math.cos(q) * .95, .62, cz + math.sin(q) * .95), (cx + math.cos(q) * rng.uniform(1.4, 1.9), .38, cz + math.sin(q) * 1.6)], .28, .07, 8)
    tips = []
    for y, a, l, up, r in ((2.6, .3, 3.6, .8, .30), (3.3, 2.5, 4.3, 1.0, .32), (3.9, 4.6, 4.0, 1.1, .30), (4.9, 1.3, 4.5, 1.1, .27), (5.4, 3.6, 4.6, 1.0, .27), (6.0, 5.6, 4.4, .9, .25), (6.9, .2, 3.6, 1.2, .21), (7.2, 2.3, 3.8, 1.0, .21), (7.6, 4.2, 3.4, 1.1, .19)):
        c, s = math.cos(a), math.sin(a); k = rng.uniform(-.35, .35); e = limb([(cx, y - .4, cz), (cx + c * l * .35, y + up * .25, cz + s * l * .35), (cx + c * l * .7 - s * k, y + up * .75, cz + s * l * .7 + c * k), (cx + c * l, y + up, cz + s * l)], r, .09, 11); tips.append((e, a))
        for t, da in ((.55, .8), (.8, -.7)): b = A(cx + c * l * t, y + up * t * .95, cz + s * l * t); q = a + da; e2 = limb([b, b + A(math.cos(q) * .8, .35, math.sin(q) * .8), b + A(math.cos(q) * 1.5, .75, math.sin(q) * 1.5)], r * .42, .04, 8); tips.append((e2, q))
    for (e, a) in tips: L.prop('calathea_orbifolia_01', e - A(0, .22, 0), a + rng.uniform(-1, 1), rng.uniform(2.6, 3.7))
    for x, z, y0, y1 in ((cx + 3.1, cz + 1.3, 1.2, 10.45), (cx - 3.2, cz + 2.4, 1.0, 10.45), (cx - 1.8, cz - 3.7, 1.4, 10.45)):
        n = 14; L.tube([(x + .10 * math.sin(k * .9), y0 + (y1 - y0) * k / n, z + .10 * math.cos(k * 1.1)) for k in range(n + 1)], .035, 'bark', 'climb', seg=8, cseg=5); L.lathe((x + .0, y0 - .14, z + .1), [(0, 0), (.09, .03), (.11, .1), (.06, .18)], 'bark', seg=10)
    for a, r in ((.5, 1.6), (1.7, 1.75), (3.1, 1.6), (4.4, 1.7), (5.4, 1.6)): L.prop('fern_02', (cx + math.cos(a) * r, .44, cz + math.sin(a) * r), a * 2, 1.2)
    L.prop('garden_gnome', (cx - 1.5, .44, cz + .9), -2.0, .8); L.mark('egg', (cx - 1.5, .8, cz + .9), 0, id='gnome')
    # ------------- departures: three thresholds along the north wall (z = 2)
    for i, (x, key, col, wall, tr) in enumerate(((16.0, 'yellow', (1, .84, .42), 'wallpaper', 'paint_brown'), (23.0, 'pipes', (1, .42, .14), 'rust', 'steel_dark'), (30.0, 'baths', (.35, .92, 1.0), 'pooltile_aqua', 'pooltile'))):
        zf = 2.15; L.box((x - 2.3, 0, zf), (x - 1.35, 4.4, zf + .55), wall, 'metal', bevel=.03); L.box((x + 1.35, 0, zf), (x + 2.3, 4.4, zf + .55), wall, 'metal', bevel=.03); L.box((x - 2.3, 3.35, zf), (x + 2.3, 4.4, zf + .55), wall, 'metal', bevel=.03)
        for s in (-1, 1): L.box((x + s * 1.35 - .07, 0, zf - .02), (x + s * 1.35 + .07, 3.42, zf + .64), tr, 'metal', bevel=.02)
        L.box((x - 1.42, 3.28, zf - .02), (x + 1.42, 3.42, zf + .64), tr, 'metal', bevel=.02); L.box((x - 1.9, 0, zf), (x + 1.9, .10, zf + 1.4), tr, 'metal', bevel=.03)
        L.emit((x - 1.7, 3.62, zf + .56), (3.4, 0, 0), (0, .46, 0), 'sign_' + key, DEP, 1.7); L.light((x, 1.7, zf + .3), (2.5, 3.1), 130, col, DEP, dir=(0, 0, 1)); L.mark('portal', (x, 1.72, zf + .26), 0, map=key, w=2.56, h=3.12, color=list(col))
        L.decal((x - 1.8, .001, zf + 2.0), (3.6, 0, 0), (0, 0, -.62), 'stripes', alpha=.8)
    for x in (19.5, 26.5): L.box((x - .55, 0, 2.15), (x + .55, 6.2, 2.6), 'concrete', 'concrete', bevel=.05); L.prop('industrial_wall_lamp', (x, 2.9, 2.61), 0); L.light((x, 2.7, 2.95), (.08,), 20, AMB, DEP, 'point')
    L.box((21.6, 0, 7.35), (24.4, .82, 7.95), 'steel_dark', 'metal', bevel=.04); L.box((21.45, 0, 7.25), (24.55, .10, 8.05), 'brass', 'metal', bevel=.02); L.mark('console', (23, 1.42, 7.62), 0, w=2.6, h=1.12, tilt=.12)
    L.emit((20.6, 5.02, 9.835), (4.8, 0, 0), (0, .8, 0), 'sign_title', ATR, 1.6) if False else L.emit((20.6, 5.12, 10.02), (4.8, 0, 0), (0, .8, 0), 'sign_title', ATR, 1.7); L.box((20.45, 4.98, 9.86), (25.55, 6.06, 10.0), 'steel_dark', 'metal', bevel=.03); [L.tube([(x, 6.0, 9.93), (x, 11.0, 9.93)], .02, 'steel_dark', 'climb', seg=6) for x in (20.9, 25.1)]
    # ------------- shop  x 34..46, z 10..20
    pr = L.prop
    L.box((37.6, 0, 16.6), (43.6, .98, 17.4), 'woodslat', 'wood', bevel=.03); L.box((37.5, .98, 16.5), (43.7, 1.05, 17.5), 'brass', 'metal', bevel=.012); pr('CashRegister_01', (42.6, 1.05, 16.95), math.pi, 1.0); pr('vintage_oil_lamp', (38.1, 1.05, 16.9), 0); L.light((38.1, 1.6, 16.9), (.05,), 5, AMB, SHP, 'point')
    for k in range(6):
        x = 35.9 + k * 1.82; L.box((x - .42, 0, 10.55), (x + .42, .92, 11.35), 'woodslat', 'wood', bevel=.03); L.box((x - .46, .92, 10.51), (x + .46, .97, 11.39), 'brass', 'metal', bevel=.01); L.mark('display', (x, .97, 10.95), 0, slot=k); L.light((x, 3.6, 11.4), (.10,), 90, TUNG, SHP, 'spot', dir=(0, -1, -.16), angle=.9); L.lathe((x, 3.66, 11.4), [(.05, 0), (.07, .02), (.07, .2), (.0, .22)], 'steel_dark', seg=10)
    for k in range(4):
        z = 12.4 + k * 1.75; L.box((45.05, 0, z - .42), (45.82, .92, z + .42), 'woodslat', 'wood', bevel=.03); L.box((45.0, .92, z - .46), (45.84, .97, z + .46), 'brass', 'metal', bevel=.01); L.mark('display', (45.42, .97, z), -math.pi / 2, slot=6 + k); L.light((44.6, 3.6, z), (.10,), 90, TUNG, SHP, 'spot', dir=(.18, -1, 0), angle=.75)
    L.emit((36.7, 3.05, 19.835), (0.0001, 0, 0), (0, .01, 0), 'plain', SHP, .01); L.emit((33.835, 3.98, 16.9), (0, 0, -3.8), (0, .66, 0), 'sign_shop', ATR, 1.8) if False else L.emit((33.83, 2.9 + 1.5, 13.1), (0, 0, 0.0001), (0, .01, 0), 'plain', ATR, .01)
    L.box((33.72, 3.98 + .42, 12.9), (33.84, 5.15, 17.1), 'steel_dark', 'metal', bevel=.02); L.emit((33.71, 4.47, 13.1), (0, 0, 3.8), (0, .62, 0), 'sign_shop', ATR, 1.9); L.light((33.4, 4.7, 15), (.4, 3.6), 24, PINK, ATR, dir=(-1, -.3, 0))
    L.mark('shop', (40.6, 1.95, 19.80), math.pi, w=3.4, h=1.9); pr('wooden_display_shelves_01', (35.0, 0, 19.64), math.pi / 2); pr('Chandelier_03', (40, 2.95, 14.2), 0, 1.1); L.light((40, 2.70, 14.2), (.3,), 120, TUNG, SHP, 'point')
    for x, z in ((36.6, 13.6), (43.4, 13.6), (36.6, 17.6), (43.4, 17.6), (40, 18.4)): L.box((x - .5, 3.84, z - .5), (x + .5, 3.9, z + .5), 'brass', skip='y+', bevel=.01); L.emit((x - .44, 3.838, z - .44), (.88, 0, 0), (0, 0, .88), 'plain', SHP, 1.6, TUNG); L.light((x, 3.82, z), (.9, .9), 86, TUNG, SHP)
    for p, a in (((44.9, 0, 19.2), -2.2), ((35.4, 0, 12.6), .4)): pr('vintage_grandfather_clock_01' if a < 0 else 'standing_chalkboard_01', p, a)
    pr('Shelf_01', (36.6, 0, 19.65), math.pi); pr('marble_bust_01', (39.1, 1.05, 16.95), .2, .7); pr('vintage_suitcase', (43.4, 0, 15.9), .3); pr('boombox', (36.6, 1.33, 19.6), math.pi, .8) if False else None; pr('concrete_cat_statue', (45.2, 0, 18.9), -2, 1.3); L.mark('egg', (45.2, .3, 18.9), 0, id='cat'); pr('dartboard', (34.18, 1.75, 18.6), 0, R=roty(math.pi / 2))
    # stock on the shelves: (item, x along the board, scale, turn)
    for y, row in ((.42, (('rubber_duck_toy', -.34, .9, 2.8), ('rubber_duck_toy', -.06, .9, 3.3), ('vintage_flashlight', .28, 1.1, .9))), (.80, (('binoculars', -.26, 1.2, 1.9), ('Megaphone_01', .20, 1.0, 2.6))), (1.17, (('boombox', .0, .62, 3.14),)), (1.55, (('Lantern_01', -.28, .9, .4), ('vintage_oil_lamp', .26, .55, 0)))):
        for n, dx, sc, a in row: pr(n, (35.0 + dx, y + (.18 if n == 'Megaphone_01' else 0), 19.60), a, sc)
    for y, row in ((.15, (('vintage_suitcase', .0, .42, 1.6),)), (.39, (('rubber_duck_toy', -.30, .72, 3.0), ('binoculars', .05, 1.0, 1.4), ('rubber_duck_toy', .33, .72, 2.5))), (.67, (('vintage_flashlight', -.28, 1.0, 2.2), ('vintage_flashlight', .0, 1.0, 2.6), ('binoculars', .32, 1.0, 1.7))), (.95, (('Megaphone_01', -.22, .8, 2.9), ('concrete_cat_statue', .26, .55, 3.0))), (1.23, (('concrete_cat_statue', -.30, .55, 3.2), ('rubber_duck_toy', .0, .72, 3.1), ('concrete_cat_statue', .30, .55, 2.9))), (1.52, (('rubber_duck_toy', -.2, .72, 2.6), ('vintage_flashlight', .24, 1.0, 3.0)))):
        for n, dx, sc, a in row: pr(n, (36.6 + dx, y + (.15 if n == 'Megaphone_01' else 0), 19.53), a, sc)
    # ------------- mirror hall  x 34..46, z 20..30: mirror on the east wall
    L.mark('mirror', (45.81, 1.87, 25.0), -math.pi / 2, w=7.0, h=3.46)
    for a, b in (((45.74, .0, 21.32), (45.86, .14, 28.68)), ((45.72, 3.60, 21.32), (45.86, 3.72, 28.68)), ((45.72, .0, 21.32), (45.86, 3.72, 21.5)), ((45.72, .0, 28.5), (45.86, 3.72, 28.68))): L.box(a, b, 'brass', 'metal', bevel=.02)
    for z in (21.0, 29.0):
        for y in (1.0, 1.7, 2.4, 3.1): L.lathe((45.70, y - .07, z), [(0, 0), (.06, .02), (.08, .07), (.05, .13), (0, .14)], 'plaster', seg=10, density=.5); L.light((45.55, y, z), (.06,), 9, TUNG, MIR, 'point'); L.emit((45.615, y - .05, z - .05), (0, 0, .1), (0, .1, 0), 'plain', MIR, 3.0, TUNG)
    for x, z in ((37, 23), (37, 27), (41.5, 23), (41.5, 27)): pr('modern_ceiling_lamp_01', (x, 3.4, z), 0); L.light((x, 3.3, z), (.16,), 64, TUNG, MIR, 'point')
    L.mark('wardrobe', (40.0, 1.6, 29.80), math.pi, w=3.4, h=1.9); L.emit((44.4, 3.7, 29.83), (-2.6, 0, 0), (0, .32, 0), 'sign_mirror', MIR, 1.5); L.box((36.2, 0, 20.4), (39.4, .44, 21.0), 'velour', 'fabric', bevel=.06); pr('calathea_solo', (35.0, .35, 29.1), 0, 1.7); pr('planter_box_01', (35.0, 0, 29.1), 0)
    # ------------- lounge  x 2..12, z 20..30
    pr('Sofa_01', (4.0, 0, 21.2), 0); pr('Sofa_01', (2.95, 0, 24.0), math.pi / 2); pr('mid_century_lounge_chair', (6.7, 0, 21.8), -.7); pr('coffee_table_round_01', (4.9, 0, 23.4), 0); pr('bananas', (4.8, .45, 23.3), .5, 1.3); L.mark('egg', (4.8, .55, 23.3), 0, id='bananas'); pr('ClassicConsole_01', (8.6, 0, 29.4), math.pi); pr('Television_01', (8.4, .86, 29.4), math.pi); L.emit((8.58, .99, 29.13), (-.36, 0, 0), (0, .27, 0), 'crt', LNG, 1.0, (.7, .9, 1)); pr('boombox', (9.05, .86, 29.4), math.pi - .2, .7); L.mark('radio', (9.05, 1.0, 29.3), math.pi)
    pr('CoffeeCart_01', (10.4, 0, 21.3), 0); pr('hanging_industrial_lamp', (4.9, 2.5, 23.4), 0); L.light((4.9, 2.35, 23.4), (.2,), 85, TUNG, LNG, 'point'); pr('hanging_industrial_lamp', (8.4, 2.5, 27), 0); L.light((8.4, 2.35, 27), (.2,), 85, TUNG, LNG, 'point'); L.lathe((2.9, 0, 28.9), [(.42, 0), (.48, .06), (.42, .5), (.5, .62), (.44, .62), (.4, .5)], 'concrete', seg=22, surf='concrete'); L.disc((2.9, .52, 28.9), (0, 1, 0), .42, 'moss', 16); pr('pachira_aquatica_01', (2.9, .5, 28.9), 1, 1.0); pr('vintage_suitcase', (6.4, 0, 20.7), .2)
    L.box((3.6, 1.0, 29.72), (6.2, 2.5, 29.84), 'steel_dark', 'metal', bevel=.03); L.mark('settings', (4.9, 1.75, 29.71), math.pi, w=2.4, h=1.34); L.emit((5.7, 2.6, 29.83), (-1.6, 0, 0), (0, .27, 0), 'sign_settings', LNG, 1.3)
    # ------------- jungle gym  x 2..12, z 6..20
    for z0, z1, y, x0, x1 in ((6.2, 8.4, 1.4, 2.15, 6.0), (6.2, 8.0, 2.9, 7.6, 11.85), (12, 14.2, 4.2, 2.15, 5.2), (16.2, 19.85, 2.2, 2.15, 5.4)): L.box((x0, y - .22, z0), (x1, y, z1), 'woodslat', 'wood', bevel=.04)
    for x, z, h in ((5.2, 10.2, 1.0), (7.4, 11.6, 1.7), (9.2, 9.8, 2.4), (8.6, 14.0, 1.3), (6.4, 15.6, .8), (10.4, 16.8, 2.0)): L.box((x - .5, 0, z - .5), (x + .5, h, z + .5), ('metal_red', 'metal_blue', 'metal_green', 'paint_yellow')[int(h * 10) % 4], 'default', bevel=.06)
    for z in (9.5, 11.2, 12.9): L.tube([(2.15, 5.6, z), (11.85, 5.6, z)], .05, 'brass', 'climb', seg=10, cseg=6)
    for x, z in ((4, 10.4), (7, 12.0), (9.6, 13.4)): L.tube([(x, 7.5, z), (x, 1.1, z)], .036, 'bark', 'climb', seg=8, cseg=5); L.lathe((x, .95, z), [(0, 0), (.08, .02), (.1, .09), (.05, .16)], 'bark', seg=10)
    shaft_ladder(L, (2.16, 0, 15.2), 6.6, (1, 0, 0), mat='metal_red'); L.box((9.0, .0, 18.3), (11.85, .5, 19.85), 'velour', 'bouncy', bevel=.1); L.mark('bouncy', (10.4, .5, 19.1))
    hold = Walls(L, ('concrete',), 3); hold.f = [f for f in hold.f if f[4] == GYM and f[0][0] < 2.4]; hold.w = np.ones(len(hold.f)) / max(len(hold.f), 1)
    for _ in range(26):
        r = hold.pick(.2, .2, rng.uniform(.9, 6.4), None, .42)
        if r: L.lathe(r[0] - A(0, .05, 0) + r[2] * .05, [(0, 0), (.08, .02), (.10, .06), (.06, .11), (0, .12)], ('metal_red', 'metal_blue', 'metal_green', 'paint_yellow')[rng.integers(4)], seg=9, surf='climb')
    for x, z in ((4.5, 9.5), (9, 9.5), (4.5, 16.5), (9, 16.5)): L.tube([(x, 7.5, z), (x, 6.75, z)], .012, 'steel_dark', None, seg=5); L.lathe((x, 6.45, z), [(.26, 0), (.24, .08), (.1, .26), (0, .34)], 'paint_yellow', seg=16); L.emit((x - .1, 6.47, z - .1), (.2, 0, 0), (0, 0, .2), 'plain', GYM, 4, TUNG); L.light((x, 6.42, z), (.36, .36), 270, TUNG, GYM)
    for x0, x1, y, z in ((2.7, 5.4, 1.16, 7.3), (8.2, 11.3, 2.66, 7.1), (2.7, 4.7, 3.96, 13.1), (2.7, 4.9, 1.96, 18.0)):
        L.box((x0, y - .05, z - .06), (x1, y + .02, z + .06), 'steel_dark', 'metal', bevel=.01); L.emit((x0 + .05, y - .053, z - .035), (x1 - x0 - .1, 0, 0), (0, 0, .07), 'plain', GYM, 2.6, TUNG); L.light(((x0 + x1) / 2, y - .07, z), (x1 - x0 - .1, .07), 34, TUNG, GYM)
    # ------------- arrivals  x 16..30, z 30..38
    for x in (19, 23, 27): troffer(L, x, 34, 3.9, False, 34, TUNG)
    pr('sofa_02', (17.2, 0, 34.8), math.pi / 2); pr('wall_clock', (23, 2.7, 37.84), math.pi); L.lathe((28.9, 0, 37.1), [(.42, 0), (.48, .06), (.42, .5), (.5, .62), (.44, .62), (.4, .5)], 'concrete', seg=22, surf='concrete'); L.disc((28.9, .52, 37.1), (0, 1, 0), .42, 'moss', 16); pr('pachira_aquatica_01', (28.9, .5, 37.1), 2, 1.0); pr('hanging_picture_frame_01', (19.2, 1.35, 37.83), math.pi); pr('hanging_picture_frame_01', (26.6, 1.35, 37.83), math.pi); pr('korean_public_payphone_01', (29.6, 0, 32.2), -math.pi / 2)
    L.box((21.3, 1.0, 37.72), (24.7, 2.45, 37.84), 'steel_dark', 'metal', bevel=.03); L.mark('welcome', (23, 1.725, 37.71), math.pi, w=3.2, h=1.3)
    # ------------- atrium dressing
    L.box((18.3, .75, 29.56), (27.7, 3.45, 29.84), 'steel_dark', 'metal', bevel=.03) if False else None
    for sx, xw, a in ((1, 12.16, math.pi / 2),): L.box((xw, .85, 14.2 + 4.2), (xw + .12, 3.25, 18.4 + 3.3 - .0), 'steel_dark', 'metal', bevel=.03) if False else None
    L.box((12.15, .75, 17.95 + .1), (12.28, 3.35, 21.95), 'steel_dark', 'metal', bevel=.03); L.mark('leaderboard', (12.29, 2.05, 20.0), math.pi / 2, w=3.7, h=2.42)
    L.box((33.72, .75, 18.35), (33.85, 3.35, 21.65), 'steel_dark', 'metal', bevel=.03); L.mark('party', (33.71, 2.05, 20.0), -math.pi / 2, w=3.1, h=2.42)
    for x, z, a in ((17.2, 24.6, .4), (28.8, 15.4, 3.5), (28.6, 25.0, 2.6), (17.0, 15.2, -.6)): pr('mid_century_lounge_chair', (x, 0, z), a)
    for x, z in ((13.4, 11.3), (32.6, 11.3), (13.3, 28.9), (32.6, 28.8)): L.lathe((x, 0, z), [(.42, 0), (.48, .06), (.42, .5), (.5, .62), (.44, .62), (.4, .5)], 'concrete', seg=22, surf='concrete'); L.disc((x, .52, z), (0, 1, 0), .42, 'moss', 16); pr('pachira_aquatica_01', (x, .5, z), x, 1.05)
    for x, z in ((12.9, 15.6), (12.9, 24.4), (33.1, 24.6), (33.1, 13.4 + 9.2)): L.light((x, 4.1 - .28, z), (.3, .3), 26, TUNG, ATR)
    for x in (16.5, 20.5, 25.5, 29.5): L.lathe((x, 3.80, 28.7), [(.10, 0), (.14, .03), (.14, .17)], 'brass', seg=14); L.emit((x - .08, 3.797, 28.62), (.16, 0, 0), (0, 0, .16), 'plain', ATR, 3, TUNG); L.light((x, 3.78, 28.7), (.16, .16), 26, TUNG, ATR)
    for z in (12.4, 16.2, 20.0, 23.8, 27.4):
        for x in (13.2, 32.8): L.lathe((x, 3.80, z), [(.10, 0), (.14, .03), (.14, .17)], 'brass', seg=14); L.emit((x - .08, 3.797, z - .08), (.16, 0, 0), (0, 0, .16), 'plain', ATR, 3, TUNG); L.light((x, 3.78, z), (.16, .16), 24, TUNG, ATR)
    for a in range(9):   # lanterns in the branches
        q = a * 2.4; r = 1.7 + (a % 3) * 1.0; y = 3.4 + a * .55; x, z = cx + math.cos(q) * r, cz + math.sin(q) * r; pr('Lantern_01', (x, y, z), q, 1.5); L.tube([(x, y + .45, z), (x, y + 1.5, z)], .006, 'steel_dark', None, seg=4); L.light((x, y + .16, z), (.06,), 13, AMB, ATR, 'point'); L.emit((x - .03, y + .08, z), (.06, 0, 0), (0, .12, 0), 'plain', ATR, 4, AMB); L.emit((x + .03, y + .08, z), (-.06, 0, 0), (0, .12, 0), 'plain', ATR, 4, AMB)
    # ------------- the room that should not be here
    troffer(L, 39, 35, 2.4, False, 30, (1, .9, .62)); pr('SchoolChair_01', (39, 0, 35.6), math.pi); pr('Television_01', (39, .0, 37.2), math.pi); L.emit((39.18, .13, 36.93), (-.36, 0, 0), (0, .27, 0), 'crt', SEC, 1, (.8, .9, 1)); L.mark('egg', (39, .4, 37.0), 0, id='tv'); L.light((33.6, 1.15, 33), (.15, .1), 3, AMB, VNT)
    W = Walls(L, ('wallpaper',), 2); W.decal('t_banana', 1.6, .4, 1.4, (SEC,)); W.decal('ape', .6, .6, 1.2, (SEC,)); W.decal('t_real', 1.8, .45, 1.6, (SEC,))
    V = Walls(L, ('concrete',), 6)
    for c, w, zs in (('ape', .8, (DEP, GYM)), ('ape', .6, (GYM,)), ('t_count', 2.8, (DEP, GYM)), ('poster0', .7, (DEP,)), ('poster1', .7, (DEP,)), ('arrow', .5, (GYM,)), ('tally', .8, (GYM,))): V.decal(c, w, w if not c.startswith('t_') else w / 4, 1.5, zs)
    for _ in range(26): i, j = rng.integers(6, 17), rng.integers(1, 15); floor_decal(L, i * 2 + 1, j * 2 + 1, rng.uniform(.7, 1.4), str(rng.choice(['stain0', 'stain2', 'ring', 'puddle'])), 0, 0, rng.uniform(.15, .4))
    for k in (2, 3, 1, 4, 8, 9, 7, 10, 0, 5, 6, 11): L.mark('spawn', (18.0 + (k % 6) * 2.0, 0, 32.4 + (k // 6) * 2.4), math.atan2(-(23 - (18.0 + (k % 6) * 2.0)), 32.4 + (k // 6) * 2.4 - 25.5))
    for p in ((23, 9.0, 20.3), (13.0, 4.35, 28.8), (3.6, 4.25, 13.2), (32.8, 4.35, 11)): L.mark('orb', p)
    return L, P, Z, dict(title='The Canopy', materials=mats_for(L), sky=(0, 0, 0), ground_markers=('spawn',), probe_y=[.6, 2.4, 5.2, 8.6], spp=48)
if __name__ == '__main__':
    L, P, Z, meta = make(); Builder(L, P, Z, None, meta).run()
