"""The Yellow Halls: 64 x 64 m of wrong office."""
from build import *
from dress import *
from place import tidy, stock, television

def make():
    L = Level('yellow', UVS); P = Plan(32, 32); rng = np.random.default_rng(20)
    TH, MZ, PI, OF, DK, RD, HI, WT, FL, EX, LF, NK = range(1, 13)
    base = dict(wall='wallpaper', wsurf='wallpaper', floor='carpet', fsurf='carpet', ceil='ceiltile', base=(.11, 'paint_brown'), trim='paint_brown', fog=.020, fogColor=(.42, .36, .17), ambience='hum', reverb='room')
    Z = {TH: dict(base, name='Threshold', h=2.8), MZ: dict(base, name='The Maze', h=2.8), PI: dict(base, name='Pillar Hall', h=3.4, reverb='hall', crown=(.07, 'paint_white')),
         OF: dict(base, name='Dead Offices', h=2.7, wall='plaster_warm', wsurf='default', dado=(1.0, 'wallpaper_b', 'paint_brown'), panel='screen', cap='metal_cream', floor='linoleum', fsurf='tile', ceil='ceiltile_d'),
         DK: dict(base, name='The Dim Wing', h=2.8, wall='wallpaper_b', ceil='ceiltile_d', fog=.05, fogColor=(.05, .045, .03), ambience='dark', dark=True), RD: dict(base, name='The Red Room', h=2.8, wall='red_paper', fog=.05, fogColor=(.16, .02, .015), ambience='red'),
         HI: dict(base, name='The Well', h=9.0, reverb='shaft', fog=.022, ambience='shaft'), WT: dict(base, name='Waiting Room', h=3.2, crown=(.07, 'paint_white')), FL: dict(base, name='The Damp', h=2.7, floor_y=-.24, fsurf='wet', wall='wallpaper_b', fog=.035, fogColor=(.30, .29, .15), ambience='drip', reverb='wet'),
         EX: dict(base, name='Service Lobby', h=3.0, wall='plaster_worn', wsurf='concrete', floor='concrete_floor', fsurf='concrete', ceil='ceiltile_d', base=(.12, 'metal_grey'), trim='metal_grey', ambience='machine'),
         LF: dict(name='Lift', h=2.5, wall='steel_dark', wsurf='metal', floor='grate', fsurf='metal', ceil='steel_dark', fog=.02, fogColor=(.2, .2, .18), ambience='machine', reverb='metal', casing=False, trim='steel_dark'), NK: dict(base, name='The Nook', h=2.2, wall='paint_brown', wsurf='wood', ceil='paint_brown', ambience='nook')}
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
    # pillars
    for x in range(12, 22, 2):
        for z in range(12, 21, 2):
            if (x, z) != (16, 16): s = .32 if (x + z) % 4 else .46; P.solid.append(sbox(x * 2 - s, z * 2 - s, x * 2 + s, z * 2 + s))
    # The Well has a mezzanine ledge and stacked closets, all built below
    P.build(L, Z, t=.22)

    C2 = lambda i, j: (i * 2 + 1, j * 2 + 1)
    # lights
    warm = (1.0, .90, .62)
    for j in range(32):
        for i in range(32):
            z = P.z[j, i]; x, zz = C2(i, j)
            if not z or z in (RD, HI, LF, NK): continue
            step = 2
            if (i % step) or (j % step): continue
            if z == DK: troffer(L, x, zz, Z[z]['h'], j % 4 == 0, 30, (1, .92, .72), on=rng.random() < .75); continue
            r = rng.random(); on = r > (.20 if z in (MZ, FL) else .08); troffer(L, x, zz, Z[z]['h'], (i // 2 + j // 2) % 2 == 0 if z == MZ else False, dict([(PI, 46), (OF, 27), (WT, 40), (EX, 34), (TH, 38), (FL, 26)]).get(z, 36), (.92, .98, .86) if z in (OF, EX) else warm, on=on)
    for x, z in ((29, 6), (33, 5)): L.lathe((x, 2.62, z), [(.02, .18), (.02, .1), (.16, .03), (.17, 0), (.15, 0)], 'metal_red', seg=14); L.emit((x - .1, 2.63, z - .1), (.2, 0, 0), (0, 0, .2), 'plain', RD, 2.5, (1, .12, .06)); L.light((x, 2.6, z), (.2,), 34, (1, .10, .05), RD, 'point')
    for y, p in ((8.92, 150),): troffer(L, 54, 32, 9.0, False, p, warm, size=(2.4, 1.2)); troffer(L, 51, 29, 9.0, False, 60, warm)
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
    L.water.append(dict(x0=2, z0=24, x1=16, z1=42, y=-.10, kind='puddle', zone=FL))
    meta = dict(title='The Yellow Halls', materials=mats_for(L), sky=(0, 0, 0), ground_markers=('spawn', 'monster', 'item', 'shard_', 'exit'), spp=30)
    return L, P, Z, meta
if __name__ == '__main__':
    L, P, Z, meta = make(); Builder(L, P, Z, None, meta).run()
