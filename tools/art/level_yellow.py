"""The Yellow Halls: 64 x 64 m of wrong office."""
from build import *
from dress import *
from place import tidy, stock, television
from dread import *

PLAN = False
def make():
    L = Level('yellow', UVS); P = Plan(32, 32); rng = np.random.default_rng(20); hr = np.random.default_rng(231)     # hr: everything that was added to frighten people
    TH, MZ, PI, OF, DK, RD, HI, WT, FL, EX, LF, NK = range(1, 13)
    base = dict(wall='wallpaper', wsurf='wallpaper', floor='carpet', fsurf='carpet', ceil='ceiltile', base=(.11, 'paint_brown'), trim='paint_brown', fog=.040, fogColor=(.055, .041, .014), ambience='hum', reverb='room')
    Z = {TH: dict(base, name='Threshold', h=2.8, fog=.030), MZ: dict(base, name='The Maze', h=2.8), PI: dict(base, name='Pillar Hall', h=3.4, fog=.034, reverb='hall', crown=(.07, 'paint_white')),
         OF: dict(base, name='Dead Offices', h=2.7, wall='plaster_warm', wsurf='default', dado=(1.0, 'wallpaper_b', 'paint_brown'), panel='screen', cap='metal_cream', floor='linoleum', fsurf='tile', ceil='ceiltile_d', fogColor=(.036, .040, .028)),
         DK: dict(base, name='The Dim Wing', h=2.8, wall='wallpaper_b', ceil='ceiltile_d', fog=.07, fogColor=(.018, .014, .008), ambience='dark', dark=True), RD: dict(base, name='The Red Room', h=2.8, wall='red_paper', fog=.06, fogColor=(.11, .010, .007), ambience='red'),
         HI: dict(base, name='The Well', h=9.0, reverb='shaft', fog=.036, fogColor=(.040, .031, .012), ambience='shaft'), WT: dict(base, name='Waiting Room', h=3.2, fogColor=(.040, .026, .010), crown=(.07, 'paint_white')), FL: dict(base, name='The Damp', h=2.7, floor_y=-.24, fsurf='wet', wall='wallpaper_b', fog=.055, fogColor=(.026, .030, .014), ambience='drip', reverb='wet'),
         EX: dict(base, name='Service Lobby', h=3.0, wall='plaster_worn', wsurf='concrete', floor='concrete_floor', fsurf='concrete', ceil='ceiltile_d', base=(.12, 'metal_grey'), trim='metal_grey', fogColor=(.030, .034, .029), ambience='machine'),
         LF: dict(name='Lift', h=2.5, wall='steel_dark', wsurf='metal', floor='grate', fsurf='metal', ceil='steel_dark', fog=.02, fogColor=(.10, .10, .09), ambience='machine', reverb='metal', casing=False, trim='steel_dark'), NK: dict(base, name='The Nook', h=2.2, wall='paint_brown', wsurf='wood', ceil='paint_brown', ambience='nook')}
    L.zdefs = Z; P.z[:] = MZ
    P.room(2, 25, 8, 31, TH); P.room(11, 11, 22, 21, PI, False); P.room(22, 1, 31, 11, OF, False); P.room(1, 1, 10, 9, DK, False); P.room(13, 1, 18, 5, RD, True); P.room(24, 13, 30, 19, HI, True); P.room(11, 24, 19, 31, WT, True); P.room(1, 12, 8, 21, FL, False); P.room(24, 23, 31, 29, EX, True); P.room(27, 29, 29, 31, LF, True, 'wall'); P.room(20, 1, 21, 3, NK, True)
    # outer skin
    for k in range(32):
        for e, q in ((P.V, (0, k)), (P.V, (32, k)), (P.H, (k, 0)), (P.H, (k, 32))): e[q] = 'wall'
    # maze partitions
    for _ in range(330):
        x, z = rng.integers(1, 31, 2); l = rng.integers(1, 5); vert = rng.random() < .5; keys = [(x, z + i) if vert else (x + i, z) for i in range(l)]; E = P.V if vert else P.H
        def ok(k):
            i, j = k
            if not (0 < i < 31 and 0 < j < 31): return False
            a = P.z[j, i - 1] if vert else P.z[j - 1, i]; return a == P.z[j, i] and a in (MZ, DK, FL)
        if all(ok(k) and k not in E for k in keys):
            for k in keys: E[k] = 'wall'
            if len(connected(P, (4, 28))) < (P.z > 0).sum() - 200 and False: pass
    # borders between open zones: mostly wall, regularly pierced
    def border(z1, kinds, p):
        for j in range(32):
            for i in range(1, 32):
                a, b = P.z[j, i - 1], P.z[j, i]
                if a != b and z1 in (a, b) and (i, j) not in P.V: P.V[(i, j)] = 'wall' if rng.random() > p else rng.choice(kinds)
        for j in range(1, 32):
            for i in range(32):
                a, b = P.z[j - 1, i], P.z[j, i]
                if a != b and z1 in (a, b) and (i, j) not in P.H: P.H[(i, j)] = 'wall' if rng.random() > p else rng.choice(kinds)
    border(PI, ['arch', 'arch', 'half'], .42); border(OF, ['door', 'window', 'door'], .34); border(DK, ['arch', 'door', 'low'], .34); border(FL, ['arch', 'arch', 'low'], .34)
    D = lambda x0, z0, x1, z1, k: P.wall(x0, z0, x1, z1, k)
    D(8, 27, 8, 28, 'wide'); D(4, 25, 5, 25, 'arch'); D(13, 24, 14, 24, 'wide'); D(19, 27, 19, 28, 'door'); D(11, 29, 11, 30, 'low'); D(24, 15, 24, 16, 'arch'); D(27, 19, 28, 19, 'arch'); D(28, 13, 29, 13, 'door'); D(24, 25, 24, 26, 'wide'); D(26, 23, 27, 23, 'door'); D(27, 29, 28, 29, None); D(28, 29, 29, 29, None); D(18, 3, 18, 4, 'vent'); D(20, 3, 21, 3, 'vent')
    # office cubicles
    for x in (23, 26, 29):
        for z in (2, 5, 8): D(x, z, x, z + 2, 'half'); D(x, z, min(x + 1, 31), z, 'half')
    D(26, 9, 31, 9, 'wall'); D(28, 9, 29, 9, 'door'); D(26, 9, 26, 11, 'wall')
    # knock out maze walls until everything meant to be reachable is
    must = {(i, j) for j in range(32) for i in range(32) if P.z[j, i] not in (RD, NK)}
    for _ in range(400):
        seen = connected(P, (4, 28)); miss = must - seen
        if not miss: break
        cand = [(E, k) for E, di, dj in ((P.V, 1, 0), (P.H, 0, 1)) for k, v in E.items() if v in ('wall', 'window', 'low', 'half') and ((k[0] - di, k[1] - dj) in seen) != ((k[0], k[1]) in seen) and (k[0] - di, k[1] - dj) in must and k in must and P.z[k[1], k[0]] not in (LF,) and P.z[k[1] - dj, k[0] - di] not in (LF, TH, EX, HI, WT) and P.z[k[1], k[0]] not in (TH, EX, HI, WT)]
        E, k = cand[rng.integers(len(cand))]; E[k] = rng.choice([None, None, 'arch', 'door'])
    for E in (P.V, P.H):     # a few low gaps only an ape can use
        ks = [k for k, v in E.items() if v == 'wall' and 2 < k[0] < 30 and 2 < k[1] < 30 and P.z[k[1], k[0]] in (MZ, DK, FL) and P.z[k[1] - (E is P.H), k[0] - (E is P.V)] in (MZ, DK, FL)]
        for i in rng.choice(len(ks), 9, replace=False): E[ks[i]] = 'low' if rng.random() < .7 else 'vent'
    # It is not a maze of corridors any more: big low halls that open into each other, held up by pillars, with a few partitions left standing in them for no reason
    op = np.random.default_rng(470); loose_ = (MZ, DK, FL); halls = [(9, 12, 11, 22), (11, 5, 19, 11), (18, 1, 22, 8), (22, 12, 32, 23), (9, 21, 24, 24), (19, 24, 24, 32), (2, 2, 9, 8), (2, 13, 7, 20), (1, 21, 8, 25), (9, 24, 11, 31), (1, 9, 11, 12)]
    inside = lambda i, j: any(x0 <= i < x1 and z0 <= j < z1 for x0, z0, x1, z1 in halls)
    for E, di, dj in ((P.V, 1, 0), (P.H, 0, 1)):
        for k in sorted(k for k, v in E.items() if v is not None):
            i, j = k
            if not (0 < i - di + di and i < 32 and j < 32 and i - di >= 0 and j - dj >= 0 and P.z[j, i] in loose_ and P.z[j - dj, i - di] in loose_): continue
            if P.z[j, i] != P.z[j - dj, i - di]:     # between two kinds of hall: wide openings instead of doors
                if op.random() < .5: E[k] = 'wide' if op.random() < .6 else None
            elif op.random() < (.40 if inside(i, j) and inside(i - di, j - dj) else .22): E[k] = None
    for E, di, dj in ((P.V, 1, 0), (P.H, 0, 1)):     # one lonely segment of wall is only in the way
        for k in sorted(k for k, v in E.items() if v == 'wall'):
            i, j = k
            if not (0 < i < 32 and 0 < j < 32 and P.z[j, i] in loose_ and P.z[j - dj, i - di] in loose_): continue
            near = [E.get((i, j + s)) if di else E.get((i + s, j)) for s in (-1, 1)] + [o.get(q) for o in (P.H if di else P.V,) for q in (((i, j), (i - 1, j), (i, j + 1), (i - 1, j + 1)) if di else ((i, j), (i, j - 1), (i + 1, j), (i + 1, j - 1)))]
            if not any(near) and op.random() < .2: E[k] = None
    for x in range(2, 31, 2):
        for z in range(2, 31, 2):
            if all(0 < i < 32 and 0 < j < 32 and P.z[j, i] in loose_ for i, j in ((x, z), (x - 1, z), (x, z - 1), (x - 1, z - 1))) and not any((P.V.get((x, z)), P.V.get((x, z - 1)), P.H.get((x, z)), P.H.get((x - 1, z)))) and op.random() < .8: s = .30 if (x // 2 + z // 2) % 3 else .42; P.solid.append(sbox(x * 2 - s, z * 2 - s, x * 2 + s, z * 2 + s))
    if PLAN: return P
    # pillars
    for x in range(12, 22, 2):
        for z in range(12, 21, 2):
            if (x, z) != (16, 16): s = .32 if (x + z) % 4 else .46; P.solid.append(sbox(x * 2 - s, z * 2 - s, x * 2 + s, z * 2 + s))
    # The Well has a mezzanine ledge and stacked closets, all built below
    P.build(L, Z, t=.22)

    C2 = lambda i, j: (i * 2 + 1, j * 2 + 1)
    # lights
    warm = (1.0, .86, .52); sick = lambda r, g, b: (r * hr.uniform(.86, 1), g, b * hr.uniform(.78, 1.05))      # no two tubes have aged the same
    for j in range(32):
        for i in range(32):
            z = P.z[j, i]; x, zz = C2(i, j)
            if not z or z in (RD, HI, LF, NK): continue
            step = 2
            if (i % step) or (j % step): continue
            if z == DK: troffer(L, x, zz, Z[z]['h'], j % 4 == 0, 30, (1, .92, .72), on=rng.random() < .75); continue
            r = rng.random(); on = r > {MZ: .60, FL: .52, OF: .52, PI: .58, WT: .60, TH: .40, EX: .42}.get(z, .4)
            if not on and hr.random() < .30: fallen(L, x, zz, Z[z]['h'], hr, bool((i // 2 + j // 2) % 2)); continue
            troffer(L, x, zz, Z[z]['h'], (i // 2 + j // 2) % 2 == 0 if z == MZ else False, dict([(PI, 60), (OF, 40), (WT, 58), (EX, 44), (TH, 38), (FL, 36)]).get(z, 46), sick(.92, .98, .86) if z in (OF, EX) else sick(*warm), on=on)
    for x, z in ((29, 6), (33, 5)): L.lathe((x, 2.62, z), [(.02, .18), (.02, .1), (.16, .03), (.17, 0), (.15, 0)], 'metal_red', seg=14); L.emit((x - .1, 2.63, z - .1), (.2, 0, 0), (0, 0, .2), 'plain', RD, 2.5, (1, .12, .06)); L.light((x, 2.6, z), (.2,), 34, (1, .10, .05), RD, 'point')
    for y, p in ((8.92, 150),): troffer(L, 54, 32, 9.0, False, 190, warm, size=(2.4, 1.2))
    L.light((56, 2.44, 60), (1.2, 1.2), 40, (.85, .95, 1.0)); L.light((56, 1.3, 61.7), (1.6, 1.2), 12, (.85, .95, 1.0), dir=(0, 0, -1)); L.emit((55.4, 2.485, 59.4), (1.2, 0, 0), (0, 0, 1.2), 'fluoro', LF, .9, (.85, .95, 1))
    L.light((41, 2.1, 5.2), (.05,), 5, (1, .62, .25), NK, 'point')

    # --- The Well: closets and ledges spiralling up to a hidden landing
    def shelf(x0, z0, x1, z1, y, m='wallpaper', top='carpet'): L.box((x0, y - .34, z0), (x1, y, z1), m, 'wallpaper', skip='y+', bevel=.02); L.quad((x0 + .01, y, z1 - .01), (x1 - x0 - .02, 0, 0), (0, 0, z0 - z1 + .02), top, 'carpet')
    X0, Z0, X1, Z1 = 48.11, 26.11, 59.89, 37.89
    shelf(X0, 34.5, X0 + 2.6, Z1, 1.3); shelf(X0, 28.6, X0 + 1.5, 32.4, 2.6); shelf(X0, Z0, X0 + 3.4, Z0 + 1.6, 3.8); shelf(53.6, Z0, 56.6, Z0 + 1.5, 5.0); shelf(X1 - 1.5, 28.2, X1, 31.6, 5.9); shelf(X1 - 2.4, 33.6, X1, Z1, 6.9)
    L.tube([(54, 9, 33.5), (54, 1.6, 33.5)], .035, 'steel_dark', 'climb', seg=8); L.lathe((54, 1.42, 33.5), [(0, 0), (.09, .02), (.11, .09), (.06, .17), (.035, .2)], 'steel_dark', seg=12)
    for k, y in enumerate((2.9, 5.6, 8.0)): L.prop(('print_guest', 'print_hallway', 'print_guest')[k], (X0 + 5, y, Z0 + .02), 0)
    L.prop('ArmChair_01', (X1 - 1.1, 6.9, 36.6), -2.4); L.mark('tape', (X1 - .9, 7.05, 35.0)); L.mark('shard', (X0 + .8, 4.0, Z0 + .8)); L.mark('shard', (55, 5.2, Z0 + .7)); L.mark('shard', (X1 - .7, 6.1, 29.8))

    # --- furniture
    pr = L.prop
    for z0 in (51, 53.4, 55.8, 58.2):
        for k in range(6):
            if rng.random() < .82: pr('SchoolChair_01', (24.4 + k * 1.05 + rng.normal(0, .04), 0, z0 + rng.normal(0, .05)), math.pi + rng.normal(0, .12))
    pr('metal_office_desk', (29.5, 0, 48.9), 0); television(L, (29.4, .79, 48.8), .1, WT, (.65, .82, 1), 1.2, 7)
    pr('SchoolChair_01', (34.6, .4, 60.4), .4, R=roty(.4) @ rotx(1.52)); pr('potted_plant_02', (36.9, 0, 61.2), 1); pr('wall_clock', (30.0, 2.35, 61.86), math.pi)
    for x, z in ((23, 2), (26, 2), (29, 2), (23, 5), (26, 5), (29, 5), (23, 8), (26, 8)):
        cx, cz = x * 2 + 1.5, z * 2 + .75; pr('metal_office_desk', (cx, 0, cz), 0); a = rng.uniform(-.7, .7); pr('SchoolChair_01', (cx + rng.uniform(-.3, .3), 0, cz + 1.0 + rng.uniform(0, .5)), a)
        k = rng.integers(4)
        if k == 0: television(L, (cx - .5, .79, cz), .2, OF, lit=False)
        elif k == 1: pr('cardboard_box_01', (cx + .5, .79, cz), rng.uniform(0, 3))
        elif k == 2: television(L, (cx + .4, .79, cz - .05), -.3, OF, (.6, .9, .7), .8, 3)
    for p, a in (((46.6, 0, 20.9), math.pi), ((60.9, 0, 3), -math.pi / 2), ((60.9, 0, 4.3), -math.pi / 2), ((45.0, 0, 2.6), 0)): pr('drawer_cabinet', p, a)
    pr('drawer_cabinet', (57.3, .27, 20.2), 0, R=roty(.5) @ rotx(-1.5)); pr('trashbag', (61.2, 0, 21.2), 1); pr('trashbag', (60.6, 0, 21.4), 2.4); pr('metal_trash_can', (45.0, 0, 9.0), 0)
    pr('wheelchair_01', (9.0, 0, 9.4), 2.2); pr('ArmChair_01', (3.2, 0, 3.4), .8); television(L, (4.7, 0, 5.2), -2.3, DK, (.55, .7, .8), .35, 2); pr('ArmChair_01', (31, 0, 7.6), math.pi); television(L, (31, 0, 4.2), 0, RD, (1, .25, .2), 1.0, 5)
    for x, z, a in ((5, 51.6, .1), (5.55, 51.5, .5), (5.2, 51.55, 1.2)): pr('cardboard_box_01', (x, 0 if a < 1 else .28, z), a)
    pr('ArmChair_01', (14.4, 0, 60.4), math.pi + .6); pr('potted_plant_02', (4.8, 0, 61.0), 0); pr('SchoolChair_01', (33, 0, 33), 0); pr('SchoolChair_01', (34.1, .3, 33.4), 0, R=roty(1.0) @ rotz(math.pi / 2)); pr('WetFloorSign_01', (16.8, 0, 32.6), 1.2); pr('WetFloorSign_01', (51, 0, 48.2), .3)
    for x, z in ((27, 27), (38, 38), (39.4, 23.6)): pr('SchoolChair_01', (x, 0, z), rng.uniform(0, 6))
    pr('steel_frame_shelves_01', (59.9, 0, 47.2), math.pi) if False else None
    for x, z, n in ((61.2, 50, 0), (61.2, 51, 1), (60.4, 50.3, 2)): pr('Barrel_01', (x, 0, z), n)
    pr('steel_frame_shelves_03', (52.4, 0, 46.62), 0); stock(L, L.props[-1], (('cardboard_box_01', .8), ('cardboard_box_01', .62), ('metal_jerrycan', .9), ('medical_box', .8)), 6, np.random.default_rng(52)); pr('metal_trash_can', (48.8, 0, 57.2), 0); pr('power_box_01', (49.0, 1.4, 46.17), 0)
    for i, j in ((9, 23), (21, 9), (10, 10), (30, 21), (9, 30), (20, 22), (31, 31)):
        x, z = C2(min(i, 31), min(j, 31)); pr('cardboard_box_01', (x + .5, 0, z + .4), rng.uniform(0, 3)); 
        if rng.random() < .6: pr('trashbag', (x - .2, 0, z + .5), rng.uniform(0, 3))
    pr('garden_gnome', (41.4, 0, 2.5), math.pi); pr('bananas', (40.7, 0, 2.7), .4); L.box((40.6, 0, 3.6), (41.5, .42, 4.2), 'paint_brown', 'wood', bevel=.02); pr('vintage_oil_lamp', (41.2, .42, 3.9), 0) ; L.mark('tape', (40.9, .5, 3.9))

    # --- things nobody came back for
    for n, p, a in (('Ottoman_01', (7.6, 0, 61.0), .3), ('drawer_cabinet', (15.3, 0, 52.6), -math.pi / 2), ('wooden_bookshelf_worn', (15.4, 0, 57.4), -math.pi / 2), ('old_bed_frame', (4.2, 0, 13.6), .1) if False else ('old_bed_frame', (17.2, 0, 7.0), 1.2), ('vintage_cabinet_01', (30.0, 0, 48.0), 0) if False else ('wooden_bookshelf_worn', (22.8, 0, 48.6), 0), ('ArmChair_01', (23.4, 0, 60.6), 2.3), ('tool_cart', (59.6, 0, 57.0), .1), ('industrial_storage_cart', (49.4, 0, 52.6), 1.55), ('wicker_basket_01', (13.0, 0, 60.9), .4)): pr(n, p, a)

    # --- lift fascia, exit signage
    L.box((53.9, 2.3, 57.80), (58.1, 2.62, 57.89), 'steel_dark', 'metal', bevel=.012)
    for x in (53.95, 57.75): L.box((x, 0, 57.80), (x + .30, 2.3, 57.89), 'steel_dark', 'metal', bevel=.012)
    L.emit((55.4, 2.36, 57.795), (1.2, 0, 0), (0, .2, 0), 'sign_exit', EX, 1.6) if False else L.emit((56.6, 2.36, 57.795), (-1.2, 0, 0), (0, .2, 0), 'sign_exit', EX, 1.6)
    grille(L, (56, 1.9, 61.88), (0, 0, -1), 1.0, .5, 'steel_dark')
    lift_interior(L, 56, 60, (0, 0, 1), 2.5, LF, (1, .90, .72))
    L.mark('exit', (56, 0, 60), math.pi, size=[1.8, 2.4, 1.8], doorAxis='x', door=[56, 57.9, 3.5])
    L.mark('keypad', (53.72, 1.05, 57.78), math.pi)
    L.mark('breaker', (61.86, 1.25, 54.5), -math.pi / 2, sockets=3)
    # Crates under the machinery: apes have short arms.
    for x0, z0, x1, z1 in ((53.36, 57.20, 54.08, 57.74), (61.18, 54.05, 61.80, 54.95)):
        L.box((x0, .06, z0), (x1, .38, z1), 'paint_brown', 'wood', bevel=.012); L.box((x0 - .03, .38, z0 - .03), (x1 + .03, .43, z1 + .02), 'paint_brown', 'wood', bevel=.012); L.box((x0 + .02, 0, z0 + .02), (x1 - .02, .06, z1 - .02), 'paint_brown', 'wood')

    # --- wall and ceiling detail
    W = Walls(L, ('wallpaper', 'wallpaper_b', 'plaster_warm', 'plaster_worn', 'red_paper'), 5)
    for _ in range(58):
        r = W.pick(.12, .16, .34, None, .5)
        if r: outlet(L, r[0], r[2])
    for _ in range(26):
        r = W.pick(.7, .4, Z[MZ]['h'] - .42, (MZ, TH, DK, FL, WT), .8)
        if r: grille(L, r[0], r[2])
    for _ in range(10):
        r = W.pick(.12, .14, 1.15, (MZ, TH, WT, OF), .6)
        if r: plate(L, r[0], r[2], .08, .12); q = r[0] + r[2] * .012; u = r[1]; L.box(np.minimum(q - u * .009 - A(0, .016, 0), q + u * .009 + A(0, .016, 0)), np.maximum(q - u * .009 - A(0, .016, 0), q + u * .009 + A(0, .016, 0)) + np.abs(r[2]) * .008, 'paint_white', bevel=.002)
    for _ in range(4):
        r = W.pick(.4, .8, .62, (MZ, PI, WT, EX), .8)
        if r: pr('korean_fire_extinguisher_01', r[0] - A(0, .62, 0) + r[2] * .19, math.atan2(r[2][0], r[2][2]))
    for _ in range(9):
        r = W.pick(.6, .8, 1.55, (MZ, WT, OF, DK), .7)
        if r: pr(str(rng.choice(['print_hallway', 'print_canopy', 'print_guest'])), r[0] - A(0, .42, 0), math.atan2(r[2][0], r[2][2]))
    for _ in range(5):
        r = W.pick(.3, .5, 2.3, (MZ, PI, OF, EX), .8)
        if r: pr('security_camera_01', r[0] - A(0, .12, 0), math.atan2(r[2][0], r[2][2]))
    # Rooms that go on for too long still have furniture in them. Never enough of it, and never quite right.
    vr = np.random.default_rng(77); spots = [(i, j) for j in range(1, 31) for i in range(1, 31) if P.z[j, i] in (MZ, DK, FL)]; vr.shuffle(spots); used = []; marks = [m['pos'] for ms in L.markers.values() for m in ms]
    def fy(z): return Z[z].get('floor_y', 0)
    for kind in ('row', 'boxes', 'tv', 'facing', 'plant', 'cabinet', 'boxes', 'tv', 'shrine', 'facing', 'bins', 'row', 'boxes', 'cabinet', 'facing', 'plant', 'bins', 'tv', 'boxes', 'chair', 'chair', 'ottoman'):
        for i, j in spots:
            x, z = C2(i, j)
            if all((x - a) ** 2 + (z - b) ** 2 > 64 for a, b in used) and all((x - m[0]) ** 2 + (z - m[2]) ** 2 > 9 for m in marks): break
        else: continue
        used.append((x, z)); y = fy(P.z[j, i]); a = vr.integers(4) * math.pi / 2; q = lambda u, v: (x + math.cos(a) * u + math.sin(a) * v, y, z - math.sin(a) * u + math.cos(a) * v)
        if kind == 'row': [pr('SchoolChair_01', q(u, .45), a + math.pi + vr.normal(0, .05)) for u in (-.55, .05, .65)]
        elif kind == 'boxes': pr('cardboard_box_01', q(.4, .4), a + .2); pr('cardboard_box_01', q(-.2, .55), a - .3, .85); pr('cardboard_box_01', A(*q(.38, .42)) + A(0, .62, 0), a + .6, .8)
        elif kind == 'tv': p = q(0, .4); television(L, p, a + math.pi, P.z[j, i], (.75, .85, 1), .9, 4); pr('SchoolChair_01', q(.1, -.55), a)
        elif kind == 'facing': pr('ArmChair_01', q(0, .3), a)
        elif kind == 'plant': pr('potted_plant_02', q(.4, .4), a); pr('Ottoman_01', q(-.4, .4), a)
        elif kind == 'cabinet': pr('drawer_cabinet', q(0, .5), a + math.pi); pr('cardboard_box_01', A(*q(0, .5)) + A(0, 1.5, 0), a, .7)
        elif kind == 'shrine': television(L, q(0, .5), a + math.pi, P.z[j, i], (1, .25, .2), .9, 5); [pr('SchoolChair_01', q(u, v), a + math.pi + math.atan2(-u, -(v - .5)) + math.pi) for u, v in ((-.7, -.5), (0, -.8), (.7, -.5))]
        elif kind == 'bins': pr('metal_trash_can', q(.3, .5), a); pr('trashbag', q(-.55, .45), a + 1); pr('trashbag', q(-.25, -.35), a + 2.2)
        elif kind == 'ottoman': pr('Ottoman_01', q(0, 0), a)
        else: pr('SchoolChair_01', q(vr.uniform(-.5, .5), vr.uniform(-.5, .5)), vr.uniform(0, 6))
    for n, p, a in (('metal_office_desk', (12.6, 0, 51.4), 0), ('SchoolChair_01', (12.6, 0, 52.5), math.pi), ('cardboard_box_01', (15.2, 0, 55.6), .3), ('wheelchair_01', (5.6, 0, 58.6), 1.0), ('ArmChair_01', (50.4, 0, 28.4), 1.6), ('potted_plant_02', (58.6, 0, 27.4), 0), ('metal_office_desk', (57.4, 0, 36.4), math.pi)): pr(n, p, a)
    television(L, (12.4, .79, 51.4), .15, TH, (.7, .85, 1), 1.0, 5)
    tidy(L)
    for c, w, h, y, zs in (('t_quiet', 3.2, .8, 1.5, (MZ,)), ('t_up', 3.0, .75, 1.6, (HI,)), ('t_real', 2.6, .65, 1.5, (HI,)), ('t_door', 2.8, .7, 1.5, (MZ, DK)), ('t_count', 2.8, .7, 1.6, (WT, PI, MZ)), ('t_blink', 2.4, .6, 1.5, (RD,)), ('eye', .9, .9, 1.4, (DK, RD)), ('eye', .7, .7, 1.2, (MZ,)), ('tally', .8, .8, 1.1, (MZ, DK)), ('tally', .7, .7, .9, (RD,)), ('ape', .55, .55, .8, (TH, MZ)), ('ape', .4, .4, .5, (MZ, DK, FL)), ('t_banana', 1.4, .35, .5, (MZ,))): W.decal(c, w, h, y, zs)
    for _ in range(9): W.decal('arrow', .5, .5, W.rng.uniform(.7, 1.5), (MZ, DK, FL))
    for _ in range(17): W.decal(W.rng.choice(['hand0', 'hand1']), .26, .26, W.rng.uniform(.4, 1.6), (MZ, DK, RD, WT, HI, FL))
    for _ in range(6): W.decal('claw', .8, 1.1, W.rng.uniform(1.1, 1.9), (MZ, DK, RD))
    for _ in range(8): W.decal(W.rng.choice(['poster0', 'poster1', 'poster2']), .62, .62, 1.45, (OF, MZ, WT, EX, TH))
    for _ in range(64):
        w = W.rng.uniform(.6, 1.5); r = W.pick(w, .9, None, None, .1)
        if r: z = r[3]; h = Z[z]['h']; hh = min(W.rng.uniform(.7, 1.6), h * .55); c = r[0].copy(); c[1] = h - hh / 2 - .003; L.decal(c - r[1] * w / 2 - A(0, hh / 2, 0), r[1] * w, A(0, hh, 0), str(W.rng.choice(['drip0', 'drip0', 'drip1'])), zone=z, alpha=W.rng.uniform(.35, .85))
    for _ in range(34): W.decal(str(W.rng.choice(['mold0', 'mold1', 'peel0', 'peel1', 'crack0', 'crack1'])), *(2 * [W.rng.uniform(.4, 1.0)]), alpha=.9)
    for _ in range(150):
        i, j = rng.integers(0, 32, 2); z = P.z[j, i]
        if z and z not in (LF, NK): w = rng.uniform(.6, 1.7); floor_decal(L, i * 2 + 1, j * 2 + 1, w, str(rng.choice(['stain0', 'stain1', 'stain2', 'puddle'])), rng.integers(4) * math.pi / 2, Z[z].get('floor_y', 0), rng.uniform(.4, .95))
        if z and z not in (LF, NK, HI): w = rng.uniform(.5, 1.5); ceil_decal(L, i * 2 + 2 - (i % 2) * 1.0 if False else i * 2 + 1 + (.0 if i % 2 else .0), j * 2 + 1 if (i % 2 or j % 2) else j * 2 + 1, w if (i % 2 or j % 2) else .01, str(rng.choice(['stain0', 'stain1', 'mold0'])), Z[z]['h'], rng.uniform(.5, 1))

    for k, (a, b) in enumerate((((6.0, 14.4), (6.2, 8.0)), ((31.0, 7.4), (31.2, 3.2)), ((27, 25.0), (27.2, 21.6)), ((56.4, 52.6), (56.2, 47.4)), ((44.2, 17.6), (47.4, 17.8)), ((9.0, 38.0), (9.2, 34.0)))): dragged(L, a, b, Z[P.zone(*a)].get('floor_y', 0), k)
    # --- gameplay markers
    for k in range(12): L.mark('spawn', (5.4 + (k % 4) * 2.6, 0, 53.0 + (k // 4) * 3.0), -math.pi / 2)
    L.mark('monster', (17, 0, 5)) ; L.mark('monster', (7.75, 0, 5.75)); L.mark('monster', (47, 0, 25))
    ok = [(i, j) for j in range(1, 31) for i in range(1, 31) if P.z[j, i] in (MZ, PI, OF, DK, WT, FL)]; rng.shuffle(ok); taken = []
    def spread(kind, n, zs, d, y=.0, **kw):
        c = 0
        for i, j in ok:
            if c >= n: break
            if P.z[j, i] not in zs: continue
            x, z = i * 2 + 1 + rng.uniform(-.35, .35), j * 2 + 1 + rng.uniform(-.35, .35)
            if any((x - a) ** 2 + (z - b) ** 2 < d * d for a, b in taken) or any(abs(q['pos'][0] - x) < 1.0 and abs(q['pos'][2] - z) < 1.0 and q['col'] != 'none' for q in L.props): continue
            taken.append((x, z)); L.mark(kind, (x, Z[P.z[j, i]].get('floor_y', 0) + y, z), rng.uniform(0, 6.28), **kw); c += 1
    spread('item', 4, (DK,), 6); spread('item', 2, (OF,), 6); spread('item', 2, (FL,), 6); spread('item', 4, (MZ,), 9); spread('item', 1, (WT,), 5)
    spread('shard', 26, (MZ, PI, OF, DK, WT, FL), 4); spread('tape', 6, (MZ, DK, OF, FL), 8)
    for c in range(12):
        r = W.pick(.55, .7, 1.45, ((DK,), (OF,), (WT,), (FL,), (PI,), (MZ,), (MZ,), (MZ,))[c % 8], .6)
        if r: L.mark('digit', r[0] + r[2] * .006, math.atan2(r[2][0], r[2][2]))

    # --- dread ------------------------------------------------------------------------------------------------
    up_ = lambda q: q['M'][1, 1] / max(np.linalg.norm(q['M'][:, 1]), 1e-6) > .98
    seats = [q for q in L.props if q['name'] == 'SchoolChair_01' and up_(q) and L.zone_at(q['pos'][0], q['pos'][2]) == WT and q['pos'][1] < .1]; hr.shuffle(seats)
    # The tower in the middle of the Pillar Hall, and the ones who watch it
    for k, (dx, dy, dz, a, on) in enumerate(((-.62, 0, .02, .10, 1), (.04, 0, 0, -.06, 1), (.70, 0, .05, -.16, 0), (-.45, .47, .02, .16, 1), (.33, .47, -.02, -.08, 1), (-.02, .94, 0, .05, 1))):
        q = lay(L, 'Television_01', 32.3 + dx, 31.6 + dz, roty(a), dy)
        if on: L.props.pop(); television(L, q['pos'], a, PI, (.72, .84, 1), 1.15, 9 if k in (1, 5) else 5); L.props[-1]['fixed'] = True
    for a in range(9): q = a * .7; cable(L, (32.3 + math.cos(q) * .5, .02, 31.2 + math.sin(q) * .3), (32.3 + math.cos(q) * hr.uniform(1.4, 2.6), .012, 31.2 + math.sin(q) * hr.uniform(1.2, 2.2)), 0, .012)
    for k in range(7):
        a = -1.15 + k * .385; p = A(32.3 + math.sin(a) * 3.0, 0, 31.6 + math.cos(a) * 3.0); q = lay(L, 'SchoolChair_01', p[0], p[2], roty(a + math.pi + hr.normal(0, .05)))
    # The Well: every chair that is missing downstairs
    for k in range(17):
        a = k * 2.4; d = 1.0 + 2.6 * math.sqrt((k + .5) / 17); x, z = 54 + math.cos(a) * d, 32 + math.sin(a) * d; y = 3.1 + (k * .61 % 1) * 4.4
        if abs(x - 54) < .5 and abs(z - 33.5) < .7: continue
        q = lay(L, 'SchoolChair_01', x, z, roty(hr.uniform(0, 6)) @ rotx(hr.uniform(-.5, .5)) @ rotz(hr.uniform(-.5, .5)), y); t = verts(q)[:, 1].max(); L.tube([(x, t - .10, z), (x, 9.0, z)], .008, 'rope', None, seg=5, density=.4)
    wrapped(L, 52.2, 9.0, 34.4, 3.4, hr)
    # doors that stay shut, and a wall of furniture holding one of them
    F = Walls(L, ('wallpaper', 'wallpaper_b', 'plaster_warm', 'plaster_worn'), 232, 2.2)
    busy = [q['pos'] for q in L.props if q['pos'][1] < 1.6] + [A(*m['pos']) for k, l in L.markers.items() for m in l]; clear = lambda c, n, d=1.0: all(np.linalg.norm((c + n * .5 - b)[[0, 2]]) > d for b in busy)
    for zs, k in (((MZ,), 5), ((DK,), 2), ((PI,), 1), ((EX,), 1), ((FL,), 1)):
        for _ in range(60):
            if k == 0: break
            r = F.pick(1.6, 2.3, 1.15 + Z[zs[0]].get('floor_y', 0), zs, 5)
            if r and clear(r[0], r[2]): shut_door(L, r[0] * A(1, 0, 1) + A(0, Z[zs[0]].get('floor_y', 0), 0), r[2], hr, mat='metal_green' if zs[0] == EX else 'paint_brown', boards=int(hr.integers(2, 6))); busy.append(r[0]); k -= 1
    # holes in the ceiling, and what used them
    cells = [(i, j) for j in range(1, 31) for i in range(1, 31) if P.z[j, i] in (MZ, FL, OF, PI, TH, EX, DK) and (i % 2 or j % 2)]; hr.shuffle(cells); holes = []
    for i, j in cells:
        x, z = C2(i, j)
        if len(holes) < 30 and all((x - a) ** 2 + (z - b) ** 2 > 26 for a, b in holes): hole(L, x, z, Z[P.z[j, i]]['h'], hr, *((1.0, .5) if hr.random() < .5 else (.5, 1.0)), mess=all((x - q[0]) ** 2 + (z - q[2]) ** 2 > 1.2 for q in busy)); holes.append((x, z))
    faces = [(o, u, v, n, z) for o, u, v, n, z in F.f if np.linalg.norm(v) > 2.2]; k = 0
    for x, z in holes:
        for o, u, v, n, zn in faces:
            lu = np.linalg.norm(u); d = (A(x, 0, z) - o) @ n; a = (A(x, 0, z) - o) @ (u / lu)
            if .5 < d < 1.3 and .4 < a < lu - .4 and k < 9 and o[1] < .6: prints_up(L, A(*(o + u / lu * a)[[0]], Z[zn].get('floor_y', 0), (o + u / lu * a)[2]) + n * 0, n, Z[zn]['h'] - Z[zn].get('floor_y', 0), (x, z), hr) if False else prints_up(L, (o + u / lu * a) * A(1, 0, 1) + A(0, Z[zn].get('floor_y', 0), 0), n, Z[zn]['h'] - Z[zn].get('floor_y', 0), (x, z), hr); k += 1; break
    # paper everywhere in the offices; candles where somebody waited
    for x, z in ((47, 5.5), (53, 9), (58, 13), (50, 17), (59, 19), (47, 13), (55, 3.4), (32, 34.4), (26, 50.2), (57, 48.5)): papers(L, x, z, int(hr.integers(7, 14)), 1.5, hr)
    candles(L, [(9.0 + math.cos(a) * d, 0, 9.4 + math.sin(a) * d) for a, d in ((.2, 1.0), (1.1, 1.1), (1.9, .95), (2.8, 1.12), (3.7, 1.0), (4.6, 1.1), (5.5, 1.02))], hr, DK, pw=15); candles(L, [(3.0, 0, 4.9), (3.2, 0, 5.15), (2.8, 0, 5.3)], hr, DK, pw=7)
    wrapped(L, 9.0, 2.8, 36.6, .35, hr, .95); wrapped(L, 5.4, 2.7, 29.6, .30, hr, .95); wrapped(L, 41.0, 3.4, 24.6, .8, hr)
    corner = Walls(L, ('wallpaper', 'wallpaper_b'), 233, 1.4)
    for _ in range(40):
        r = corner.pick(.6, 1.2, .6, (MZ,), 9)
    W3 = Walls(L, ('wallpaper', 'wallpaper_b', 'plaster_warm', 'plaster_worn'), 234); streaks(L, W3, 110, (MZ, PI, TH, WT, FL, DK, HI), ('drip0', 'drip1'), (.42, .34, .20)); streaks(L, W3, 30, (OF, EX), ('drip0', 'rust0'))
    for _ in range(96): W3.decal(str(W3.rng.choice(['peel0', 'peel1'])), *(2 * [W3.rng.uniform(.8, 1.75)]), None, (MZ, PI, TH, WT, FL, DK), alpha=.97)
    for _ in range(64): W3.decal(str(W3.rng.choice(['mold0', 'mold1'])), *(2 * [W3.rng.uniform(.9, 1.75)]), alpha=.95, tint=(.75, .68, .55))
    for _ in range(16): W3.decal(str(W3.rng.choice(['hand0', 'hand1'])), .26, .26, W3.rng.uniform(.4, 2.0), (MZ, PI, WT, FL, TH), tint=OLD)
    last = dying(L, hr, 15); shafts(L, last, 1.0); shafts(L, [l for l in L.lights if l['zone'] in (HI, WT) and l['power'] > 40 and not l.get('flick')], 1.0)
    L.water.append(dict(x0=2, z0=24, x1=16, z1=42, y=-.10, kind='puddle', zone=FL))
    meta = dict(title='The Yellow Halls', materials=mats_for(L), sky=(0, 0, 0), ground_markers=('spawn', 'monster', 'item', 'shard_', 'exit'), spp=30)
    for m, k in (('linoleum', .55), ('concrete_floor', .85), ('carpet', .42)): meta['materials'][m]['wet'] = k
    for m in ('wallpaper', 'wallpaper_b', 'ceiltile', 'ceiltile_d', 'plaster_warm'): meta['materials'][m]['grime'] = 1.35
    return L, P, Z, meta
if __name__ == '__main__':
    L, P, Z, meta = make(); Builder(L, P, Z, None, meta).run()
