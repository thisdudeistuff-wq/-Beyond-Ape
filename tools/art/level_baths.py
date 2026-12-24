"""The Drowned Baths: a municipal swimming pool that goes on for much too long."""
from build import *
from dress import *
from place import tidy
from dread import *
DAY = (.86, .97, 1.0); AQ = (.45, .95, 1.0); WARM = (1.0, .80, .55); MOON = (.50, .72, 1.0); SICK = (.62, 1.0, .80)

def make():
    L = Level('baths', UVS); P = Plan(32, 32); rng = np.random.default_rng(11); hr = np.random.default_rng(131)     # hr: everything that was added to frighten people
    CHG, HAL, POOL, COR, CAN, BLK, BLD, COL, STM, ROT, EXC, LF, NCH = range(1, 14)
    t = dict(wall='pooltile', wsurf='tile', floor='poolfloor', fsurf='tile', ceil='plaster', riser='pooltile_aqua', trim='pooltile', casing=False, fog=.026, fogColor=(.016, .036, .038), ambience='baths', reverb='baths')
    Z = {CHG: dict(t, name='Changing Rooms', h=3.0, dado=(1.2, 'pooltile_aqua', 'pooltile'), ceil='ceiltile', reverb='room'), HAL: dict(t, name='The Grand Pool', h=9.0, fsurf='wet'), POOL: dict(t, name='The Grand Pool', h=9.0, floor_y=-2.4, floor='pooltile_aqua', fsurf='wet'),
         COR: dict(t, name='Tiled Halls', h=3.4, dado=(.8, 'pooltile_aqua', 'pooltile')), CAN: dict(t, name='The Channel', h=3.8, floor_y=-.5, floor='pooltile_aqua', fsurf='wet', wall='pooltile_aqua', fog=.040, fogColor=(.010, .034, .034), ambience='drip'), BLK: dict(t, name='The Deep End', h=6.0, wall='pooltile_aqua', fog=.045, fogColor=(.006, .022, .028), ambience='dark'),
         BLD: dict(t, name='The Deep End', h=6.0, floor_y=-4.6, floor='pooltile_aqua', wall='pooltile_aqua', fsurf='wet', fog=.045, fogColor=(.006, .022, .028), ambience='dark'), COL: dict(t, name="Children's Pool", h=5.4, floor_y=-.5, floor='pooltile_aqua', fsurf='wet'), STM: dict(t, name='Steam Room', h=2.8, wall='woodslat', wsurf='wood', floor='poolfloor', ceil='woodslat', fog=.12, fogColor=(.036, .012, .006), ambience='steam', reverb='room'),
         ROT: dict(t, name='The Rotunda', h=10.0, wall='plaster_warm', dado=(3.2, 'pooltile', 'pooltile_aqua'), floor='terrazzo', fog=.028, fogColor=(.034, .026, .016), reverb='hall'), EXC: dict(t, name='Plant Passage', h=3.0, wall='concrete', wsurf='concrete', floor='concrete_floor', fsurf='concrete', ceil='concrete_dark', fog=.036, fogColor=(.020, .026, .026), ambience='machine', reverb='tunnel'),
         LF: dict(name='Service Lift', h=2.6, wall='steel_dark', wsurf='metal', floor='grate', fsurf='metal', ceil='steel_dark', fog=.02, fogColor=(.08, .10, .10), ambience='machine', reverb='metal', trim='steel_dark', casing=False), NCH: dict(t, name='The Overflow', h=1.3, wall='pooltile_aqua', ceil='pooltile_aqua', fog=.09, fogColor=(.04, .10, .10), ambience='drip', reverb='wet')}
    L.zdefs = Z
    for r in ((8, 21, 12, 23), (8, 19, 9, 31), (7, 28, 9, 30), (12, 21, 25, 22), (23, 8, 25, 21), (9, 6, 25, 8), (8, 1, 9, 8), (25, 11, 31, 13), (25, 20, 31, 21), (29, 13, 31, 20)): P.z[r[1]:r[3], r[0]:r[2]] = COR
    P.room(1, 24, 7, 31, CHG); P.room(9, 8, 23, 20, HAL, False); P.z[10:18, 12:20] = POOL; P.room(1, 11, 7, 22, CAN, False); P.z[13:20, 3:5] = 0; P.z[8:11, 4:6] = CAN; P.room(1, 1, 8, 8, COL, False); P.room(25, 1, 31, 10, BLK, False); P.z[3:9, 26:30] = BLD
    P.room(25, 14, 28, 19, STM); P.room(12, 23, 20, 31, ROT); P.room(21, 25, 25, 29, EXC); P.room(25, 26, 27, 28, LF)
    P.z[22:24, 5:6] = CAN; P.z[10:11, 28:29] = BLK; P.z[23:24, 6:9] = COR; P.z[13:14, 7:9] = COR; P.z[17:18, 7:9] = NCH; P.z[31:32, 0:1] = 0; P.z[22:23, 15:17] = COR; P.z[26:27, 20:21] = EXC
    D = lambda x0, z0, x1, z1, k: P.wall(x0, z0, x1, z1, k)
    for z in range(8, 20): D(9, z, 9, z + 1, 'wall'); D(23, z, 23, z + 1, 'wall')
    for x in range(9, 23): D(x, 8, x + 1, 8, 'wall'); D(x, 20, x + 1, 20, 'wall')
    D(7, 28, 7, 29, 'wide'); D(4, 24, 5, 24, 'wall'); D(9, 13, 9, 14, 'arch'); D(23, 10, 23, 11, 'arch'); D(23, 16, 23, 17, 'arch'); D(14, 8, 15, 8, 'arch'); D(18, 8, 19, 8, 'arch'); D(11, 20, 12, 20, 'arch'); P.z[20:21, 11:12] = COR; D(20, 20, 21, 20, 'arch'); P.z[20:21, 20:21] = COR; D(8, 3, 8, 4, 'arch'); D(8, 6, 8, 7, 'arch'); D(5, 24, 6, 24, 'wide'); D(5, 23, 5, 24, 'wall')
    D(25, 12, 25, 13, None); D(28, 10, 29, 10, 'arch'); D(28, 11, 29, 11, 'arch'); D(28, 15, 28, 16, 'wall'); D(28, 16, 28, 17, 'wall'); P.z[16:17, 28:29] = COR; D(28, 16, 28, 17, 'door'); D(29, 16, 29, 17, None); D(15, 23, 16, 23, 'wide'); D(16, 23, 17, 23, 'wide'); D(20, 26, 20, 27, 'wide'); D(21, 26, 21, 27, None); D(25, 26, 25, 28, None); D(7, 13, 7, 14, 'arch'); D(7, 17, 7, 18, 'vent'); D(9, 17, 9, 18, 'vent'); D(25, 4, 25, 5, 'arch'); D(24, 4, 24, 5, None); P.z[4:5, 9:25] = COR; D(9, 4, 9, 5, 'arch'); D(9, 5, 25, 5, None)
    P.build(L, Z, t=.30)
    water = lambda x0, z0, x1, z1, y, k, z: L.water.append(dict(x0=x0, z0=z0, x1=x1, z1=z1, y=y, kind=k, zone=z))
    water(24, 20, 40, 36, -.22, 'pool', POOL); water(2, 16, 14, 48, -.14, 'pool', CAN); water(2, 2, 16, 16, -.14, 'pool', COL); water(52, 6, 60, 18, -.25, 'dark', BLD)
    # -------- coping and pool furniture
    def coping(x0, z0, x1, z1):
        for a, b in (((x0 - .34, z0 - .34), (x1 + .34, z0)), ((x0 - .34, z1), (x1 + .34, z1 + .34)), ((x0 - .34, z0), (x0, z1)), ((x1, z0), (x1 + .34, z1))): L.box((a[0], -.02, a[1]), (b[0], .07, b[1]), 'pooltile', 'tile', bevel=.03, skip='y-')
    coping(24, 20, 40, 36); coping(52, 6, 60, 18)
    def pool_ladder(x, z, n, depth):
        n = A(*n); u = np.cross(A(0, 1, 0), n)
        for s in (-.24, .24): b = A(x, 0, z) + u * s; L.tube([b - n * .55 + A(0, .02, 0), b - n * .5 + A(0, .85, 0), b + n * .02 + A(0, .95, 0), b + n * .12 + A(0, .5, 0), b + n * .12 - A(0, depth, 0)], .024, 'steel_dark', 'climb', seg=8, bend=.25, cseg=5)
        for y in np.arange(-.3, -depth, -.3): c = A(x, y, z) + n * .12; L.tube([c - u * .24, c + u * .24], .02, 'steel_dark', 'climb', seg=8, cseg=5)
    for x, z, n in ((27, 20, (0, 0, 1)), (37, 36, (0, 0, -1)), (24, 31, (1, 0, 0)), (40, 25, (-1, 0, 0))): pool_ladder(x, z, n, 1.7)
    for x, z, n in ((56, 18, (0, 0, -1)), (52, 10, (1, 0, 0))): pool_ladder(x, z, n, 3.6)
    for k in range(1, 6): z = 20 + k * 16 / 6; L.quad((25.2, -2.392, z + .12), (13.6, 0, 0), (0, 0, -.24), 'rubber')
    for x in (26.7, 29.3, 32, 34.7, 37.3): L.box((x - .28, .05, 36.5), (x + .28, .62, 37.1), 'pooltile_aqua', 'tile', bevel=.03); L.quad((x - .26, .625, 37.08), (.52, 0, 0), (0, 0, -.56), 'rubber', 'tile')
    # diving tower
    for x in (31.2, 32.8): L.box((x - .12, 0, 17.0), (x + .12, 3.4, 17.3), 'pooltile', 'tile', bevel=.02)
    L.box((30.9, 3.4, 16.7), (33.1, 3.6, 19.2), 'pooltile', 'tile', bevel=.03); L.box((31.6, 3.6, 18.2), (32.4, 3.66, 22.2), 'plaster', 'bouncy', bevel=.02); shaft_ladder(L, (32, 0, 16.7), 4.6, (0, 0, -1), mat='steel_dark')
    for x in (30.94, 33.06): L.tube([(x, 3.6, 16.8), (x, 4.5, 16.8), (x, 4.5, 19.0), (x, 3.6, 19.0)], .024, 'steel_dark', 'climb', seg=8, bend=.12)
    # arcades along both long sides, supporting a gallery at 4.2 m
    for zf, sg in ((19.0, 1), (37.2, -1)):
        for i in range(7):
            if zf < 20 and i == 3: continue
            x = 18.15 + i * 3.957; arch_panel(L, (x, 0, zf + .2) if sg > 0 else (x + 3.957, 0, zf - .2), (3.957 * sg, 0, 0), 4.0, 1.25, 2.1, .4, 'pooltile', trim='pooltile_aqua')
    for z0, z1 in ((16.15, 19.2), (37.0, 39.85)):
        for x0, x1 in (((18.15, 30.02), (33.98, 45.85)) if z0 < 20 else ((18.15, 45.85),)):
            L.box((x0, 4.0, z0), (x1, 4.25, z1), 'pooltile', 'tile', bevel=.02); zr = z1 - .06 if z0 < 20 else z0 + .06; n = int((x1 - x0) / 1.4)
            for yy in (5.1, 4.7): L.tube([(x0, yy, zr), (x1, yy, zr)], .025, 'steel_dark', 'climb', seg=8, cseg=5)
            for k in range(n + 1): xx = x0 + .05 + (x1 - x0 - .1) * k / n; L.tube([(xx, 4.25, zr), (xx, 5.1, zr)], .02, 'steel_dark', 'climb', seg=6, cseg=4)
    shaft_ladder(L, (18.15, 0, 39.0), 5.3, (1, 0, 0), mat='steel_dark'); shaft_ladder(L, (45.85, 0, 17.0), 5.3, (-1, 0, 0), mat='steel_dark')
    # skylights
    for k in range(5):
        x = 22.8 + k * 4.6
        for z in (24.4, 31.6): L.emit((x - 1.5, 8.96, z - 2.5), (3.0, 0, 0), (0, 0, 5.0), 'sky', HAL, .16, MOON); L.light((x, 8.9, z), (3.0, 5.0), 95 if (k + (z > 28)) % 2 else 18, MOON, HAL); [L.box((x - 1.55 + i * 1.0, 8.88, z - 2.55), (x - 1.45 + i * 1.0, 9.0, z + 2.55), 'metal_cream', skip='y+', density=.4) for i in range(4)]; [L.box((x - 1.55, 8.89, z - 2.55 + j * 1.25), (x + 1.55, 8.99, z - 2.47 + j * 1.25), 'metal_cream', skip='y+', density=.4) for j in range(5)]
    # -------- lamps
    def globe(x, y, z, col=WARM, p=26, zone=None, r=.16): glow_globe(L, (x, y, z), r, zone, col, 2.4, 12, 6); L.lathe((x, y + r * .86, z), [(r * .5, 0), (r * .56, .02), (r * .3, .07), (.012, .09)], 'steel_dark', seg=12, density=.6); L.light((x, y - .34, z), (.14,), p, col, zone, 'point')
    def cove(x, y, z, w, rot, col=DAY, p=30, on=True, zone=None):
        a, b = (w, .16) if not rot else (.16, w); L.box((x - a / 2 - .03, y - .05, z - b / 2 - .03), (x + a / 2 + .03, y, z + b / 2 + .03), 'plaster', skip='y+', bevel=.01, density=.6); L.emit((x - a / 2, y - .052, z - b / 2), (a, 0, 0), (0, 0, b), 'plain', zone, 1.9 if on else .02, col)
        if on: L.light((x, y - .07, z), (a, b), p, col, zone)
    for x, z, r in ((20, 43, 0), (30, 43, 0), (40, 43, 0), (47.9, 24, 1), (47.9, 34, 1), (47.9, 40, 1), (20, 14, 0), (28, 14, 0), (36, 14, 0), (44, 14, 0), (22, 9, 0), (34, 9, 0), (45, 9, 0), (17, 5, 1), (17, 47, 1), (17, 58, 1), (54, 24, 0), (60, 30, 1), (60, 38, 1), (54, 41, 0), (17, 40, 1)): cove(x, 3.4, z, 1.8, r, SICK if rng.random() < .8 else AQ, 74, rng.random() > .52)
    for x, z in ((5, 51), (10, 51), (5, 58), (10, 58)): troffer(L, x, z, 3.0, False, 50, SICK, on=(x, z) in ((5, 51), (10, 58)))
    for x, z in ((3, 24), (3, 34), (3, 43), (13, 28), (13, 38), (9, 45), (9, 24.2), (9, 41.6), (10, 18.6)): cove(x, 3.8, z, 1.3, 1, AQ, 50, rng.random() > .42)
    for x, z in ((5.4, 5.4), (12.6, 5.4), (5.4, 12.6), (12.6, 12.6)): L.emit((x - 1, 5.36, z - 1), (2, 0, 0), (0, 0, 2), 'sky', COL, .14, MOON); L.light((x, 5.33, z), (2, 2), 62 if x != z else 10, MOON, COL)
    for x, z in ((56, 3.4), (61, 14.5)): cove(x, 6.0, z, 1.4, 0, AQ, 30, z > 10)
    for z in (8, 12, 16): L.light((52.05 if z != 12 else 59.95, -2.4, z), (.3, .3), 26, AQ, BLD, dir=(1 if z != 12 else -1, 0, 0)); L.emit((52.004, -2.55, z + .15) if z != 12 else (59.996, -2.55, z - .15), (0, 0, -.3 if z != 12 else .3), (0, .3, 0), 'plain', BLD, 2.6, AQ)
    for x, z, dx in ((24.004, 24, 1), (24.004, 32, 1), (39.996, 24, -1), (39.996, 32, -1)): L.emit((x, -1.45, z + .17 * dx), (0, 0, -.34 * dx), (0, .34, 0), 'plain', POOL, 2.4, AQ); L.light((x + .04 * dx, -1.3, z), (.34, .34), 62, AQ, POOL, dir=(dx, 0, 0))
    globe(53, 2.72, 30.4, WARM, 26, STM); globe(53, 2.72, 35.6, WARM, 26, STM); L.light((54.9, 1.25, 30.1), (.8, .5), 30, (1, .28, .06), STM, dir=(0, .2, 1)); L.emit((55.45, .22, 29.504), (-.9, 0, 0), (0, .34, 0), 'plain', STM, 3.4, (1, .30, .05)); 
    for a in range(6): q = a * math.pi / 3 + .52; globe(32 + math.cos(q) * 6.2, 4.6, 54 + math.sin(q) * 6.2, WARM, 30, ROT, .2) if a in (1, 4) else (glow_globe(L, (32 + math.cos(q) * 6.2, 4.6, 54 + math.sin(q) * 6.2), .2, ROT, WARM, .03, 12, 6), L.lathe((32 + math.cos(q) * 6.2, 4.772, 54 + math.sin(q) * 6.2), [(.10, 0), (.112, .02), (.06, .07), (.012, .09)], 'steel_dark', seg=12, density=.6)); L.tube([(32 + math.cos(q) * 6.2, 4.8, 54 + math.sin(q) * 6.2), (32 + math.cos(q) * 6.2, 10, 54 + math.sin(q) * 6.2)], .012, 'steel_dark', None, seg=5)
    L.emit((30, 9.96, 52), (4, 0, 0), (0, 0, 4), 'sky', ROT, .18, MOON); L.light((32, 9.9, 54), (4, 4), 130, MOON, ROT)
    for x, z in ((43.6, 53.6), (47.5, 56), (47.6, 52.4)): cove(x, 3.0, z, 1.3, 0, SICK, 58, x > 47.55)
    L.light((52, 2.55, 54), (1.4, 1.4), 44, DAY, LF); L.light((53.8, 1.3, 54), (1.6, 1.2), 12, DAY, LF, dir=(-1, 0, 0)); L.emit((51.4, 2.585, 53.4), (1.2, 0, 0), (0, 0, 1.2), 'fluoro', LF, 1.0, DAY)
    # -------- children's pool: columns, slide, ducks
    for x in (5.2, 9, 12.8):
        for z in (5.2, 9, 12.8):
            if (x, z) != (9, 9): column(L, x, z, -.5, 5.4, .34, 'pooltile' if (x + z) % 2 > 1 else 'pooltile_aqua')
    hel = [(9 + math.cos(a) * 2.4, 3.6 - 3.5 * (a / (2 * math.pi * 1.35)), 9 + math.sin(a) * 2.4) for a in np.linspace(0, 2 * math.pi * 1.35, 44)]; channel(L, hel, .55, 'metal_blue', 'wet'); column(L, 9, 9, -.5, 5.4, .22, 'plaster'); L.box((10.6, 3.35, 7.2), (12.4, 3.45, 9.2), 'metal_blue', 'metal', bevel=.02); shaft_ladder(L, (11.5, -.5, 7.2), 4.4, (0, 0, -1), mat='metal_red')
    for q in (0, 1.35 * math.pi * .7, 1.35 * math.pi * 1.4): L.tube([(9, 3.0 - q * .4, 9), (9 + math.cos(q) * 2.4, 3.0 - q * .41, 9 + math.sin(q) * 2.4)], .05, 'steel_dark', 'climb', seg=8)
    for k in range(7): L.prop('rubber_duck_toy', (rng.uniform(3, 15), -.17, rng.uniform(3, 15)), rng.uniform(0, 6), 1.0 if k else 3.2)
    for x, z, a in ((20.5, 17.4, 1), (21.6, 17.3, .6), (42.6, 38.4, 2.2), (18.9, 22.4, 1.4), (47.0, 30.4, -1.6), (19.0, 38.9, 2.6)): L.prop('plastic_monobloc_chair_01', (x, 0, z), a)
    for p, y in (((18.18, 1.7, 30), math.pi / 2), ((45.82, 1.7, 28), -math.pi / 2)): L.prop('lifebuoy', p, y) if False else L.prop('lifebuoy', p, 0, R=roty(y))
    for x, z in ((19, 19.4), (44.6, 36.6), (4, 60.6)): L.prop('potted_plant_04', (x, 0, z), 1, 2.2)
    # -------- changing rooms: lockers, benches
    for x0, z, n, sg in ((2.2, 48.17, 11, 1), (2.2, 61.83, 9, -1)):
        for k in range(n):
            x = x0 + k * .42; a, b = (z, z + .45 * sg); op = rng.random() < .14
            L.box((x, .08, min(a, b)), (x + .41, 1.95, max(a, b)), 'metal_blue', 'metal', bevel=.012, density=.7); zf = b + .003 * sg
            for y in (1.62, 1.68, 1.74): L.box((x + .1, y, min(zf, zf + .006 * sg)), (x + .31, y + .02, max(zf, zf + .006 * sg)), 'rubber', density=.3)
            L.box((x + .34, .95, min(zf, zf + .03 * sg)), (x + .365, 1.08, max(zf, zf + .03 * sg)), 'steel_dark', density=.3)
    for z in (53, 57): L.box((4, .42, z - .2), (10.4, .48, z + .2), 'woodslat', 'wood', bevel=.012); [L.box((x - .04, 0, z - .16), (x + .04, .42, z + .16), 'steel_dark', 'metal', density=.5) for x in (4.5, 7.2, 9.9)]
    L.prop('trashbag', (12.9, 0, 49), 0); L.prop('WetFloorSign_01', (16.6, 0, 54), 1.7); L.prop('WetFloorSign_01', (44.6, 0, 43.0), .4); L.prop('life_jacket', (2.4, 1.0, 55), 0, R=roty(math.pi / 2)); L.emit((9, 2.55, 48.165), (1.8, 0, 0), (0, .24, 0), 'sign_nodive', CHG, .5)
    for n, p, a in (('painted_wooden_bench', (13.3, 0, 51.6), -math.pi / 2), ('wicker_basket_01', (5.2, .48, 53.0), .3), ('wicker_basket_01', (9.0, .48, 57.0), 1.4), ('wicker_basket_01', (12.9, 0, 60.4), .8), ('potted_plant_04', (13.2, 0, 49.6), .4), ('metal_trash_can', (2.7, 0, 56.0), 0)): L.prop(n, p, a, 2.2 if n == 'potted_plant_04' else 1.0)
    for z0, z1 in ((48.17, 48.62),):     # a second bank of lockers and a mirror-tiled wash shelf
        for k in range(7): x = 7.6 + k * .42; L.box((x, .08, z0), (x + .41, 1.95, z1), 'metal_blue', 'metal', bevel=.012, density=.7); [L.box((x + .1, y, z1), (x + .31, y + .02, z1 + .006), 'rubber', density=.3) for y in (1.62, 1.68, 1.74)]; L.box((x + .34, .95, z1), (x + .365, 1.08, z1 + .03), 'steel_dark', density=.3)
    # -------- plant passage: the machinery that still filters the water
    for x in (43.6, 45.3): L.lathe((x, 0, 57.0), [(.62, 0), (.62, .08), (.55, .12), (.55, 1.45), (.40, 1.72), (.12, 1.80), (.12, 1.92)], 'metal_blue', seg=22, surf='metal'); L.tube([(x, 1.9, 57.0), (x, 2.72, 57.0), (x, 2.72, 50.3)], .09, 'metal_green', 'climb', seg=12, bend=.2); [L.tube([(x, y, 57.0), (x, y + .06, 57.0)], .57, 'steel_dark', None, seg=22, caps=True, density=.6) for y in (.42, 1.12)]; L.tube([(x, .9, 56.45), (x, .9, 56.38)], .10, 'brass', None, seg=16, caps=True); L.disc((x, .9, 56.378), (0, 0, -1), .085, 'paint_white', 16)
    for n, p, a in (('utility_box_02', (46.9, 0, 57.4), math.pi), ('industrial_storage_cart', (48.6, 0, 51.2), 1.57), ('barrel_03', (42.8, 0, 51.0), 0), ('barrel_03', (43.4, 0, 51.3), 1), ('plastic_crate_01', (44.4, 0, 51.0), .4), ('plastic_crate_01', (44.4, .27, 51.0), .7), ('tool_cart', (47.6, 0, 51.0), .1), ('portable_welding_cart', (42.7, 0, 54.6), 1.5)): L.prop(n, p, a)
    # -------- steam room benches
    for y, d in ((.45, 1.3), (.9, .65)): L.box((50.15, y - .08, 28.15), (50.15 + d, y, 37.85), 'woodslat', 'wood', bevel=.01); L.box((50.15, 0, 28.15), (50.15 + d - .08, y - .08, 37.85), 'woodslat', 'wood')
    L.box((54.3, 0, 28.3), (55.7, .8, 29.5), 'rust', 'metal', bevel=.03); [L.mark('steam', p, 0, soft=1) for p in ((55, .9, 28.9), (52.4, .2, 33))]
    # -------- rotunda: columns, altars, pads, dome ribs
    for a in range(12):
        q = a * math.pi / 6 + math.pi / 12; x, z = 32 + math.cos(q) * 7.0, 54 + math.sin(q) * 7.0
        if abs(z - 46) > 1.4: column(L, x, z, 0, 10, .30, 'plaster')
    L.tube([(32 + math.cos(q) * 7.0, 9.3, 54 + math.sin(q) * 7.0) for q in np.linspace(0, 2 * math.pi, 37)], .22, 'plaster', 'tile', seg=10); L.disc((32, .012, 54), (0, 1, 0), 3.4, 'pooltile_aqua', 40, r0=2.9); L.disc((32, .014, 54), (0, 1, 0), 1.2, 'grate', 28)
    for i in range(3):
        q = -math.pi / 2 + (i - 1) * 1.15 + math.pi; x, z = 32 + math.cos(q) * 4.6, 54 + math.sin(q) * 4.6; L.lathe((x, 0, z), [(.5, 0), (.5, .1), (.36, .16), (.30, .3), (.30, .74), (.40, .84), (.46, .88), (.46, .98), (0, .98)], 'pooltile', seg=20, surf='tile'); L.mark('socket', (x, 1.0, z), math.atan2(32 - x, 54 - z), idx=i)
    for i in range(4): q = math.pi / 4 + i * math.pi / 2; L.mark('pad', (32 + math.cos(q) * 2.05, .02, 54 + math.sin(q) * 2.05), 0, idx=i)
    L.prop('marble_bust_01', (32, 2.2, 60.6), math.pi, 2.0); L.box((31.2, 0, 60.1), (32.8, 2.2, 61.4), 'plaster', 'tile', bevel=.05)
    for x, z in ((26, 48.2), (38, 48.2)): L.prop('marble_bust_01', (x, 1.1, z), 0, 1.3); L.box((x - .3, 0, z - .3), (x + .3, 1.1, z + .3), 'pooltile', 'tile', bevel=.03)
    # -------- lift
    L.box((49.55, 2.4, 51.7), (49.84, 2.75, 56.3), 'steel_dark', 'metal', bevel=.012); L.emit((49.54, 2.47, 53.4), (0, 0, 1.2), (0, .2, 0), 'sign_exit', EXC, 1.8); [L.box((49.55, 0, z), (49.84, 2.4, z + .4), 'steel_dark', 'metal', bevel=.012) for z in (51.7, 55.9)]
    lift_interior(L, 52, 54, (1, 0, 0), 2.6, LF, (.80, .97, 1.0))
    L.mark('exit', (52, 0, 54), -math.pi / 2, size=[1.9, 2.5, 1.9], doorAxis='z', door=[49.95, 54, 3.9], doorH=2.4)
    pipe_run(L, [(42.4, 2.7, 50.3), (49.6, 2.7, 50.3)], .13, 'metal_green', climb=True); pipe_run(L, [(42.4, 2.4, 50.25), (49.6, 2.4, 50.25)], .06, 'metal_blue')
    W = Walls(L, ('pooltile', 'pooltile_aqua', 'plaster_warm', 'concrete'), 31)
    for c, w, h, y, zs in (('t_blink', 3.2, .8, 1.7, (COR,)), ('t_look', 3.4, .85, 1.7, (HAL,)), ('t_look', 2.8, .7, 1.6, (COR, CHG)), ('t_count', 2.8, .7, 1.7, (COR,)), ('eye', 1, 1, 1.5, (COR,)), ('eye', 1.2, 1.2, 1.6, (BLK,)), ('ape', .5, .5, .8, (CHG, COR)), ('tally', .8, .8, 1.1, (COR,)), ('poster3', .7, .7, 1.6, (CHG,)), ('poster3', .7, .7, 1.6, (COR,)), ('poster3', .7, .7, 1.6, (HAL,)), ('poster0', .62, .62, 1.55, (CHG,))): W.decal(c, w, h, y, zs)
    for _ in range(14): W.decal(str(W.rng.choice(['hand0', 'hand1'])), .26, .26, W.rng.uniform(.4, 1.6), (COR, BLK, CAN, CHG))
    for _ in range(8): W.decal('arrow', .5, .5, W.rng.uniform(.8, 1.4), (COR, CAN))
    for _ in range(70):
        w = W.rng.uniform(.6, 1.6); r = W.pick(w, .9, None, None, .1)
        if r and r[3] not in (POOL, BLD, NCH): h = Z[r[3]]['h']; hh = W.rng.uniform(.8, 1.8); c = r[0].copy(); hh = min(hh, h * .6); c[1] = h - hh / 2 - .003; k = str(W.rng.choice(['drip1', 'rust0', 'drip0'])); L.decal(c - r[1] * w / 2 - A(0, hh / 2, 0), r[1] * w, A(0, hh, 0), k, zone=r[3], alpha=W.rng.uniform(.18, .55), tint=(.55, .46, .40) if k == 'rust0' else (1, 1, 1))
    for _ in range(26): W.decal(str(W.rng.choice(['mold0', 'mold1', 'crack0', 'crack1'])), *(2 * [W.rng.uniform(.4, 1.0)]), alpha=.7)
    for k in range(12): L.mark('spawn', (3.6 + (k % 6) * 1.5, 0, 54.1 + (k // 6) * 1.7), -math.pi / 2)
    L.mark('monster', (32, 0, 14)); L.mark('monster', (47.8, 0, 38)); L.mark('monster', (20, 0, 26))
    # The pool still has its lane ropes, and somebody lined the chairs up to watch it.
    for k in range(1, 6):
        z = 20 + k * 16 / 6; n = 34; pts = [(24.1 + 15.8 * i / n, -.19 + .018 * math.sin(i * 1.7 + k), z + .07 * math.sin(i * .5 + k * 2)) for i in range(n + 1)]; L.tube(pts, .012, 'steel_dark', None, seg=5, density=.4)
        for i in range(0, n, 1): a, b = A(*pts[i]), A(*pts[i + 1]); m = (a + b) / 2; d = norm(b - a) * .13; L.tube([m - d, m + d], .055, ('metal_red', 'paint_white')[(i // 3) % 2], None, seg=8, caps=True, density=.4)
    for i in range(7): L.prop('plastic_monobloc_chair_01', (42.6, 0, 22.4 + i * 1.5), -math.pi / 2 + rng.normal(0, .05))
    for n, p, a in (('plastic_monobloc_chair_01', (57.0, 0, 3.2), 0), ('wheelchair_01', (30.4, 0, 14.2), .5), ('metal_trash_can', (18.7, 0, 28.6), 0), ('cardboard_box_01', (17.1, 0, 41.0), .4), ('painted_wooden_bench', (28.0, 0, 13.0), 0), ('painted_wooden_bench', (38.0, 0, 13.0), 0), ('wicker_basket_01', (47.2, 0, 26.2), 0), ('lifebuoy', (31.0, 1.7, 39.83), 0), ('wall_clock', (18.17, 2.9, 24), 0)):
        L.prop(n, p, a, R=roty(math.pi) if n == 'lifebuoy' else roty(math.pi / 2) if n == 'wall_clock' else None)
    dragged(L, (44.4, 33.4), (40.7, 30.2), seed=5); dragged(L, (58.2, 4.2), (57.6, 6.0), seed=6); dragged(L, (17.0, 50.6), (17.0, 45.4), seed=7); dragged(L, (47.0, 21.6), (47.2, 14.6), seed=8)
    tidy(L)
    # -------- dread
    line = [q for q in L.props if q['name'] == 'plastic_monobloc_chair_01' and 42 < q['pos'][0] < 43.4 and 21 < q['pos'][2] < 33]
    for k, q in enumerate(line):
        if k != 3: dummy(L, q['pos'] + A(0, .43, 0), math.atan2(q['M'][0, 2], q['M'][2, 2]), 1)
    dummy(L, (33.0, -2.4, 26.6), math.pi / 2, 0, 1); dummy(L, (17.0, 0, 57.6), math.pi, 0); dummy(L, (54.0, 0, 41.0), math.pi / 2, 0); dummy(L, (47.4, 0, 41.2), -2.3, 0); dummy(L, (7.2, .48, 53.0), 0, 1); dummy(L, (5.6, .48, 57.0), math.pi, 1)
    for z in (30.4, 32.2, 35.6): dummy(L, (50.44, .90, z), math.pi / 2, 1)
    for x, z, a, y in ((28.4, 24.6, .5, -.34), (36.2, 32.6, 2.0, -.33), (31.0, 34.2, 1.2, -.36)): bundle(L, x, y, z, a, hr, 1.05)      # still floating
    wrapped(L, 56.0, 6.0, 6.8, 2.2, hr, 1.05, stain=False); wrapped(L, 58.8, 6.0, 13.4, 2.7, hr, stain=False); wrapped(L, 54.2, 6.0, 15.2, 2.4, hr, stain=False); wrapped(L, 6.6, 5.4, 12.0, 1.7, hr, stain=False)
    # Rotunda: somebody still comes here
    ring = []
    for a in np.arange(0, 6.28, .30):
        if hr.random() < .72: d = 3.15 + hr.normal(0, .10); ring.append((32 + math.cos(a) * d, .012, 54 + math.sin(a) * d))
    for k in range(4): part = [p for p in ring if int((math.atan2(p[2] - 54, p[0] - 32) + math.pi) / (math.pi / 2)) % 4 == k]; candles(L, part, hr, ROT, pw=17) if part else None
    for sx in (-.62, -.34, .36, .60, .80): candles(L, [(32 + sx, 2.2, 60.3)], hr, ROT, light=False)
    L.light((32, 2.75, 60.0), (.2,), 16, (1, .56, .20), ROT, 'point'); floor_decal(L, 32, 54, 2.2, 'stain0', .8, .0, .95, tint=OLD) if False else None
    for q in L.markers['socket']: x, _, z = q['pos']; candles(L, [(x + math.cos(a) * d, 0, z + math.sin(a) * d) for a, d in ((.4, .72), (1.7, .66), (3.0, .74), (4.4, .70))], hr, ROT, pw=8)
    # Children's Pool: they have all turned to look at the door
    for k in range(26): x, z = hr.uniform(3, 15, 2); yaw = math.atan2(16.4 - x, 9 - z); L.prop('rubber_duck_toy', (x, -.17, z), yaw, 1.0); L.props[-1]['fixed'] = True
    F = Walls(L, ('pooltile', 'plaster_warm', 'concrete'), 132, 2.2); F.used = list(W.used); busy = [q['pos'] for q in L.props if q['pos'][1] < 1.6] + [A(*m['pos']) for k, l in L.markers.items() for m in l]; clear = lambda c, n, d=1.0: all(np.linalg.norm((c + n * .5 - b)[[0, 2]]) > d for b in busy)
    for zs, k in (((COR,), 5), ((HAL,), 1), ((CHG,), 1), ((EXC,), 1)):
        for _ in range(80):
            if k == 0: break
            r = F.pick(1.6, 2.3, 1.15, zs, 4)
            if r and clear(r[0], r[2]): shut_door(L, r[0] * A(1, 0, 1), r[2], hr, mat='metal_blue', frame='metal_grey', boards=int(hr.integers(0, 5))); busy.append(r[0]); k -= 1
    W3 = Walls(L, ('pooltile', 'pooltile_aqua', 'plaster_warm', 'concrete'), 134); walls = (COR, HAL, CHG, CAN, BLK, COL, EXC)
    streaks(L, W3, 150, walls, ('drip1', 'drip0', 'rust0'), (.36, .30, .20), .4, .9); streaks(L, W3, 22, (ROT,), ('drip0', 'drip1'), (.30, .24, .16))
    for _ in range(90): W3.decal(str(W3.rng.choice(['mold0', 'mold1', 'mold1', 'crack0', 'crack1'])), *(2 * [W3.rng.uniform(.8, 2.0)]), alpha=.95, tint=(.62, .66, .50))
    for _ in range(26): W3.decal(str(W3.rng.choice(['hand0', 'hand1'])), .26, .26, W3.rng.uniform(.3, 2.2), (COR, BLK, HAL, CHG, CAN), tint=OLD)
    for _ in range(90):
        i, j = hr.integers(0, 32, 2); z = P.z[j, i]
        if z in (COR, HAL, CHG, BLK, ROT, EXC): floor_decal(L, i * 2 + 1, j * 2 + 1, hr.uniform(1.0, 1.9), str(hr.choice(['stain1', 'mold0', 'mold1', 'stain2', 'crack1'])), hr.uniform(0, 6), 0, hr.uniform(.5, .95), tint=(.56, .52, .38))
    for x, z in ((17, 13.4), (32.6, 14), (53.6, 24), (60, 34), (13.4, 40), (47, 21)): 
        for k in range(3): cable(L, (x - .9, 3.39, z + k * .08), (x + .9, 3.39, z - k * .1), hr.uniform(.15, .7), .010)
        loose(L, (x, 3.39, z), .9, hr, .011)
    last = dying(L, hr, 9, (COR, CHG, CAN, EXC, BLK), 7); shafts(L, last, 1.0, 1.7); shafts(L, [l for l in L.lights if l['zone'] in (HAL, ROT, COL) and l['kind'] == 'rect' and l['dir'][1] < -.9 and l['power'] > 60 and l['pos'][1] > 5], 1.0, 1.25)
    for p in ((56, -4.4, 12), (58.4, -4.4, 8), (3.6, -.45, 3.6), (14.6, -.45, 14.4), (3, -.45, 31), (3, -.45, 41), (60.6, .05, 40.8), (54.6, .05, 36.4), (32, -2.3, 28), (22, 4.3, 17), (44, 4.3, 38.6)): L.mark('item', p, rng.uniform(0, 6))
    for p in ((32, 3.75, 21.4), (11.5, 3.5, 8.4), (12.8, .1, 60.4), (61.2, .1, 25.2), (32, 2.3, 61.0) if False else (38, .1, 60), (15.9, .1, 35.0), (28, -2.3, 34)): L.mark('tape', p)
    for k in range(300):
        i, j = rng.integers(0, 32, 2); z = P.z[j, i]
        if z in (COR, HAL, CAN, COL, ROT, BLK, POOL, EXC) and len(L.markers['shard']) < 28:
            x, zz = i * 2 + 1 + rng.uniform(-.4, .4), j * 2 + 1 + rng.uniform(-.4, .4)
            if all((q['pos'][0] - x) ** 2 + (q['pos'][2] - zz) ** 2 > 20 for q in L.markers['shard']): L.mark('shard', (x, Z[z].get('floor_y', 0), zz))
    M = mats_for(L)
    for m, k in (('poolfloor', .9), ('terrazzo', .8), ('concrete_floor', .9)): M[m]['wet'] = k
    for m in ('pooltile', 'pooltile_aqua', 'poolfloor', 'plaster', 'plaster_warm', 'terrazzo'): M[m]['grime'] = 1.25
    return L, P, Z, dict(title='The Drowned Baths', materials=M, sky=(0, 0, 0), ground_markers=('spawn', 'monster', 'exit'), probe_y=[.5, 2.4, 5.5], spp=30)
if __name__ == '__main__':
    L, P, Z, meta = make(); Builder(L, P, Z, None, meta).run()
