"""The Night House: where Be the Monster starts. The zoo kept what nobody was meant to see in here after dark. One of the cages is open, and has been for a while."""
from build import *
from dress import *
from place import tidy, television
from outdoor import bars
import dread as DR, lobby_extra as LX
MOON = (.46, .62, 1.0); TUNG = (1.0, .66, .34); RED = (1.0, .15, .07); SICK = (.74, 1.0, .58); EMB = (1.0, .34, .12); GRN = (.46, 1.0, .60)

def eyes(L, x, y, z, yaw, zone, col=(1.0, .42, .10), gap=.13, r=.022, k=6):
    """Two points of light at the back of a cell. Something is in there, and it is awake."""
    u = A(math.cos(yaw), 0, -math.sin(yaw))
    for s in (-1, 1): L.emit(A(x, y, z) + u * (s * gap / 2 - r) - A(0, r * .6, 0), u * 2 * r, A(0, r * 1.2, 0), 'plain', zone, k, col)
def hunched(L, x, y, z, yaw, s=1.0):
    """What the eyes belong to: a back, two shoulders and arms that reach the floor, black against black."""
    R = roty(yaw); at = lambda a, b, c: A(x, y, z) + R @ A(a * s, b * s, c * s); ball = lambda p, r, k=1.25: L.lathe(p - A(0, r * k, 0), [(0 if abs(a) > 1.57 else r * math.cos(a), r * k * (1 + math.sin(a))) for a in np.linspace(-math.pi / 2, math.pi / 2, 9)], 'rubber', seg=12, density=.3)
    ball(at(0, .58, .10), .40 * s, 1.35); ball(at(0, 1.02, -.20), .20 * s, 1.15)
    for q in (-1, 1): L.tube([at(q * .30, .86, .02), at(q * .50, .46, -.16), at(q * .42, .05, -.36)], .10 * s, 'rubber', None, seg=8, bend=.16, radii=None, density=.3)
def cell(L, x0, x1, z0, z1, h, zone, face, rng, open_=None, bent=False):
    """One cell against a wall: a raised floor, tiled sides, a roof to stand on and bars in front. `face`: +1 when the bars look towards +x. `open_`: how far its door stands open."""
    xb = x1 if face > 0 else x0; m = .07; L.box((x0, 0, z0), (x1, .14, z1), 'concrete', 'concrete', bevel=.015); L.box((x0, h, z0 - m), (x1 + .10 * (face > 0), h + .16, z1 + m), 'concrete_dark', 'concrete', bevel=.02); L.box((xb - .05, h - .10, z0), (xb + .05, h, z1), 'rust_paint', 'metal', bevel=.01)
    d = 1.06; zd = z1 - .12; bars(L, (xb, z0 + .1), (xb, zd - d), h - .14, zone, gap=.15, y=.14, mat='rust'); L.box((xb - .04, 2.12, zd - d), (xb + .04, h - .1, zd), 'rust_paint', 'metal', density=.6)
    a = (open_ or 0) * face; q = A(xb, 0, zd); e = q + A(math.sin(a), 0, -math.cos(a)) * (d - .04); bars(L, (q[0], q[2]), (e[0], e[2]), 1.94, zone, gap=.15, y=.15, mat='rust')
    if open_ is None or open_ < .2: p = e + A(.05 * face, 1.02, .10); L.box(p - A(.035, .08, .07), p + A(.035, .08, .07), 'brass', 'metal', bevel=.01)       # still locked
    L.box((x0 + .1, .50, z0 + .25) if face > 0 else (x1 - .72, .50, z0 + .25), (x0 + .72, .56, z0 + 1.75) if face > 0 else (x1 - .1, .56, z0 + 1.75), 'plank', 'wood', bevel=.012)       # a shelf to sleep on
    for k in range(9): c = A(rng.uniform(x0 + .3, x1 - .3), .15, rng.uniform(z0 + .4, z1 - .4)); w = rng.uniform(0, 6.28); L.tube([c, c + A(math.cos(w) * .3, .02, math.sin(w) * .3)], .008, 'plank', None, seg=3, density=.3)

def make():
    L = Level('lair', UVS); P = Plan(14, 13); rng = np.random.default_rng(77); pr = L.prop; HAL, CLB, FED, KEP = 1, 2, 3, 4
    t = dict(wall='brick_dark', wsurf='concrete', floor='concrete_wet', fsurf='wet', ceil='concrete_dark', trim='steel_dark', dado=(1.70, 'pooltile', 'steel_dark'), base=(.14, 'concrete_dark'), fog=.018, fogColor=(.030, .046, .066), ambience='lair', reverb='hall', casing=False)
    Z = {HAL: dict(t, name='The Night House', h=7.0), CLB: dict(t, name='The Enclosure', h=7.0, floor='concrete_rough', fsurf='concrete', dado=None, wall='concrete_rough', reverb='hall'), FED: dict(t, name='The Feeding Room', h=3.0, wall='pooltile', wsurf='tile', dado=None, fog=.030, fogColor=(.085, .022, .012), ambience='den', reverb='wet'), KEP: dict(t, name='The Keeper\u2019s Room', h=3.4, wall='plaster_worn', dado=(1.25, 'metal_green', 'steel_dark'), floor='linoleum', fsurf='tile', ceil='ceiltile_d', fogColor=(.040, .052, .034), fog=.012, ambience='nook', reverb='room')}
    L.zdefs = Z; P.room(1, 1, 13, 8, HAL); P.room(1, 8, 6, 12, CLB); P.room(6, 8, 8, 12, FED); P.room(8, 8, 13, 12, KEP); D = P.wall
    for x in (2, 3, 4, 6, 7, 9, 10, 11): D(x, 8, x + 1, 8, None)
    D(6, 10, 6, 11, 'low'); D(8, 10, 8, 11, 'wide'); P.build(L, Z, t=.30)
    beam = lambda x0, x1, h: (L.box((x0, h - .34, 15.76), (x1, h + .06, 16.24), 'rust_paint', 'metal', bevel=.02), [L.lathe((x, h - .14, 15.75), [(.0, -.03), (.028, -.02), (.028, .02), (0, .03)], 'steel_dark', seg=6, density=.3) for x in np.arange(x0 + .3, x1 - .1, .5)])
    beam(12, 16, 3.0); beam(18, 24, 3.4); L.box((4, 6.4, 15.8), (10, 7.0, 16.2), 'rust_paint', 'metal', bevel=.02)
    for x in (4, 10, 12, 16, 18, 24): L.box((x - .22, 0, 15.78), (x + .22, 7.0 if x < 11 else 3.5, 16.22), 'rust_paint', 'metal', bevel=.02); L.box((x - .30, 0, 15.70), (x + .30, .30, 16.30), 'concrete_dark', 'concrete', bevel=.03)
    bars(L, (4.22, 16), (6.9, 16), 3.0, HAL, mat='rust'); bars(L, (6.9, 16), (6.15, 17.1), 2.6, HAL, mat='rust')       # the gate to the enclosure, pulled open

    # ---------------------------------------------------------------- the roof: a long window with bars in it, and the moon
    sx0, sx1, sz0, sz1 = 9.2, 18.8, 6.8, 11.6
    L.emit((sx0, 6.985, sz0), (sx1 - sx0, 0, 0), (0, 0, sz1 - sz0), 'sign_lv_sky', HAL, 1.5); [L.box((x - .05, 6.84, sz0 - .1), (x + .05, 6.98, sz1 + .1), 'steel_dark', 'metal', density=.5) for x in np.linspace(sx0, sx1, 9)]; [L.box((sx0 - .1, 6.80, z - .07), (sx1 + .1, 6.99, z + .07), 'rust_paint', 'metal', bevel=.01) for z in (sz0, (sz0 + sz1) / 2, sz1)]
    L.light((14, 6.75, 9.2), (9.2, 4.4), 900, MOON, HAL); L.light((14, 6.6, 9.2), (.6, .6), 1500, MOON, HAL, 'spot', dir=(0, -1, 0), angle=.46)
    for x in (5.5, 9.0, 19.0, 22.5): L.box((x - .10, 6.62, 2.15), (x + .10, 6.98, 15.8), 'rust_paint', 'metal', bevel=.015)

    # ---------------------------------------------------------------- the board everybody votes at, and the name of the place
    L.box((10.9, .0, 2.15), (17.1, 4.46, 2.30), 'steel_dark', 'metal', bevel=.03); L.mark('voteboard', (14.0, 2.62, 2.312), 0, w=5.4, h=2.85); L.light((14, 2.7, 2.8), (5.0, 2.4), 66, (1, .62, .44), HAL, dir=(0, -.15, 1))
    for s in (-1, 1): L.box((14 + s * 3.02 - .12, 0, 2.15), (14 + s * 3.02 + .12, 5.7, 2.46), 'rust_paint', 'metal', bevel=.02)
    for y in (.5, .84): L.tube([(11.1, y, 2.36), (16.9, y, 2.36)], .022, 'rust', 'climb', seg=8)
    L.box((11.2, 4.72, 2.15), (16.8, 5.56, 2.34), 'steel_dark', 'metal', bevel=.03); L.emit((11.9, 4.79, 2.35), (4.2, 0, 0), (0, .70, 0), 'sign_lh_title', HAL, 1.9); L.light((14, 5.1, 2.75), (4.2, .4), 62, RED, HAL, dir=(0, -.5, 1))

    # ---------------------------------------------------------------- the four cages you vote at. Over each of them, one that is not empty
    for k, (x, c) in enumerate(((4.15, EMB), (7.35, RED), (20.65, (.62, 1.0, .30)), (23.85, (.66, .36, 1.0)))):
        L.mark('gamestand', (x, 0, 2.15), 0, slot=k); L.light((x, 1.5, 3.1), (1.8, 1.6), 24, (1, .60, .40), HAL, dir=(0, -.35, 1)); L.light((x, 6.5, 5.0), (.12,), 620, TUNG, HAL, 'spot', dir=(0, -1, -.40), angle=.62); L.lathe((x, 6.50, 5.0), [(.17, 0), (.15, .08), (.06, .22), (.05, .40)], 'steel_dark', seg=14); L.disc((x, 6.505, 5.0), (0, -1, 0), .13, 'paint_white', 10)
        y0, y1, w, d = 3.52, 6.05, 1.34, 1.30; L.box((x - w, y0 - .12, 2.15), (x + w, y0, 2.15 + d), 'rust_paint', 'metal', bevel=.015); L.box((x - w, y1, 2.15), (x + w, y1 + .10, 2.15 + d), 'rust_paint', 'metal', bevel=.015); z = 2.15 + d - .05
        if k != 3: bars(L, (x - w + .05, z), (x + w - .05, z), y1 - y0, HAL, gap=.17, y=y0, mat='rust')
        else: bars(L, (x - w + .05, z), (x - .5, z), y1 - y0, HAL, gap=.17, y=y0, mat='rust'); bars(L, (x + .5, z), (x + w - .05, z), y1 - y0, HAL, gap=.17, y=y0, mat='rust'); [L.tube([(x + s * .44, y0, z), (x + s * .46, y0 + .7, z + .10), (x + s * .62, y0 + 1.3, z + .34), (x + s * .48, y0 + 1.95, z + .08), (x + s * .44, y1, z)], .020, 'rust', 'climb', seg=6, bend=.3, density=.4) for s in (-1, 1)]        # the last one has been bent open, from the inside
        for s in (-1, 1): bars(L, (x + s * w * .96, 2.2), (x + s * w * .96, z), y1 - y0, HAL, gap=.2, y=y0, mat='rust')
        L.quad((x - w, y0, 2.17), (2 * w, 0, 0), (0, y1 - y0, 0), 'rubber', density=.3)
        if k < 3: hunched(L, x + (.25, -.3, .1)[k], y0, 2.62, math.pi + (.3, -.2, .1)[k], .95); eyes(L, x + (.25, -.3, .1)[k] + (.06, -.04, .02)[k], y0 + .99, 2.90, math.pi, HAL, c)
        L.light((x, y0 + .35, 2.9), (1.6, .3), 26, c, HAL, dir=(0, .7, -.6))

    # ---------------------------------------------------------------- the ring in the middle, and the cage that hangs over it. Whoever it picks stands in its light
    cx, cz = 14.0, 9.2; L.lathe((cx, 0, cz), [(2.62, 0), (2.62, .20), (2.56, .25), (2.20, .25), (2.14, .20), (2.14, .02)], 'oldstone', seg=44, surf='concrete'); L.disc((cx, .022, cz), (0, 1, 0), 2.14, 'grate', 40, 'metal', r0=.34); L.disc((cx, .012, cz), (0, 1, 0), .40, 'rubber', 20)
    for k in range(8): a = k * math.pi / 4 + .39; q = A(cx + math.cos(a) * 2.38, .25, cz + math.sin(a) * 2.38); L.lathe(q, [(.05, 0), (.05, .03), (.028, .05), (.028, .16), (.04, .19), (0, .21)], 'steel_dark', seg=8, density=.4); L.light(q + A(-math.cos(a) * .3, .05, -math.sin(a) * .3), (.3, .08), 6, RED, HAL, dir=(-math.cos(a), -.6, -math.sin(a)))
    R0, Y0, Y1 = 1.16, 4.15, 6.05; L.lathe((cx, Y0, cz), [(0, 0), (R0 + .06, 0), (R0 + .06, .07), (0, .07)], 'rust_paint', seg=28, surf='metal'); L.lathe((cx, Y1, cz), [(R0 + .04, 0), (R0 + .04, .06), (.30, .34), (.10, .42), (0, .42)], 'rust_paint', seg=28, surf='metal')
    for k in range(20):
        a = k * math.pi / 10
        if k in (4, 5): continue        # where its door was
        L.tube([(cx + math.cos(a) * R0, Y0 + .06, cz + math.sin(a) * R0), (cx + math.cos(a) * R0, Y1, cz + math.sin(a) * R0)], .018, 'rust', 'climb' if k % 3 == 0 else None, seg=6, density=.4)
    for y in (Y0 + .55, Y0 + 1.25): L.tube([(cx + math.cos(a) * R0, y, cz + math.sin(a) * R0) for a in np.linspace(1.95, 1.95 + 2 * math.pi - .75, 26)], .022, 'rust', 'climb', seg=6, cseg=4, density=.4)
    for a in (.4, 2.5, 4.6): LX.chain(L, cx + math.cos(a) * .05, cz + math.sin(a) * .05, Y1 + .40, 6.95); L.tube([(cx + math.cos(a) * (R0 - .05), Y1 + .05, cz + math.sin(a) * (R0 - .05)), (cx, Y1 + .62, cz)], .012, 'steel_dark', None, seg=5, density=.4)
    DR.chain(L, cx + .55, cz - .3, Y0, 1.1); DR.chain(L, cx - .6, cz + .35, Y0, .8); L.mark('lamp', (cx, 6.30, cz + 1.9), 0)
    for a, l in ((.9, 1.5), (2.3, 1.2), (4.0, 1.7), (5.4, 1.1)): floor_decal(L, cx + math.cos(a) * 3.3, cz + math.sin(a) * 3.3, l, 'claw', a + 1.6, .002, .8)

    # ---------------------------------------------------------------- the cells along the walls. Apes can stand on top of them
    Cw = ((5.5, 8.5, None), (8.64, 11.64, .9), (11.78, 14.78, None))
    for k, (a, b, o) in enumerate(Cw): cell(L, 2.15, 4.55, a, b, 2.9, HAL, 1, rng, o); L.light((2.9, 2.7, (a + b) / 2), (.5, .5), (7, 16, 9)[k], (MOON, EMB, RED)[k], HAL)
    for z in (5.43, 8.57, 11.71, 14.85): L.box((2.15, 0, z - .07), (4.60, 2.9, z + .07), 'pooltile', 'tile', density=.8)
    hunched(L, 2.85, .14, 6.9, -math.pi / 2 - .3, 1.0); eyes(L, 3.14, 1.15, 6.98, -math.pi / 2 - .3, HAL, EMB); eyes(L, 2.7, .62, 13.6, -math.pi / 2, HAL, RED, .10, .016); LX.chain(L, 3.3, 10.2, 1.3, 2.9); pr('old_bed_frame', (3.2, .14, 12.9), 0); pr('wooden_bucket_01', (3.6, .14, 9.3), .4)
    shaft_ladder(L, (4.62, 0, 14.4), 3.2, (1, 0, 0), mat='rust_paint'); pr('wooden_crate_02', (3.3, 3.06, 6.2), .3); pr('wooden_crate_02', (3.0, 3.06, 13.6), .9, .8)
    cell(L, 23.45, 25.85, 11.78, 14.78, 2.9, HAL, -1, rng, 1.9); [L.box((23.40, 0, z - .07), (25.85, 2.9, z + .07), 'pooltile', 'tile', density=.8) for z in (11.71, 14.85)]; L.light((25.0, 2.7, 13.3), (.5, .5), 20, RED, HAL); dragged(L, (24.6, 13.2), (16.6, 10.0), 0, 5)        # the one that is open
    L.box((25.72, .75, 7.0), (25.85, 3.35, 11.0), 'steel_dark', 'metal', bevel=.03); L.mark('leaderboard', (25.71, 2.05, 9.0), -math.pi / 2, w=3.7, h=2.42); L.light((25.3, 2.1, 9.0), (2.2, 3.2), 24, (.8, .88, 1), HAL, dir=(-1, -.2, 0))
    for x, z in ((8.6, 5.6), (19.4, 5.6), (8.6, 13.0), (19.4, 13.0)): L.lathe((x, 4.55, z), [(.40, 0), (.36, .08), (.12, .30), (.05, .36)], 'metal_green', seg=22); L.tube([(x, 4.9, z), (x, 6.98, z)], .012, 'steel_dark', None, seg=5); L.emit((x - .13, 4.57, z - .13), (.26, 0, 0), (0, 0, .26), 'plain', HAL, 4, TUNG); L.light((x, 4.53, z), (.5, .5), 560, TUNG, HAL)
    for x, z, y in ((10.6, 4.9, 3.6), (17.6, 5.0, 3.2), (11.0, 13.6, 3.4), (17.2, 13.2, 3.0), (21.6, 9.8, 3.5)): DR.chain(L, x, z, 7.0, 7.0 - y)
    for x, z, a in ((6.6, 15.3, 2.9), (21.0, 15.3, 3.4)): bench(L, x - .9, z - .2, x + .9, z + .2)
    for n, p, a in (('wooden_crate_02', (22.6, 0, 6.0), .2), ('wooden_crate_02', (23.5, 0, 5.5), .7), ('Barrel_01', (25.2, 0, 5.6), 0), ('wooden_bucket_01', (21.9, 0, 6.7), 1.0), ('metal_trash_can', (11.3, 0, 15.3), 0), ('industrial_storage_cart', (17.3, 0, 15.0), 1.5)): pr(n, p, a)
    for z in (4.9,): pr('industrial_caged_sconce', (25.86, 3.6, z), -math.pi / 2); L.light((25.5, 3.6, z), (.07,), 20, RED, HAL, 'point')

    # ---------------------------------------------------------------- the enclosure: what they gave it to climb on
    for (x0, z0, x1, z1, h) in ((2.2, 20.6, 5.0, 23.8, 1.1), (2.2, 22.2, 4.0, 23.8, 2.3), (8.9, 21.9, 11.8, 23.8, .8), (10.2, 22.6, 11.8, 23.8, 1.9)): L.box((x0, 0, z0), (x1, h, z1), 'concrete_rough', 'concrete', bevel=.10)
    for (x, z, h, lean) in ((5.9, 19.6, 5.9, .25), (8.6, 21.0, 6.6, -.18)):
        L.tube([(x, -.1, z), (x + lean * .4, h * .45, z + .12), (x + lean, h, z - .10)], .22, 'bark', 'climb', seg=12, bend=.5, radii=None, cseg=8)
        for k, (y, a, l) in enumerate(((h * .42, 1.0 + x, 1.7), (h * .62, 3.3 + x, 1.9), (h * .80, 5.0 + x, 1.5))): b = A(x + lean * y / h, y, z + .05); L.tube([b, b + A(math.cos(a) * l * .55, .18, math.sin(a) * l * .55), b + A(math.cos(a) * l, .50, math.sin(a) * l)], .085, 'bark', 'climb', seg=8, bend=.2, cseg=6)
    L.box((2.15, 3.55, 16.9), (4.6, 3.72, 19.4), 'plank', 'wood', bevel=.02); [L.box((4.45, 0, z - .07), (4.60, 3.55, z + .07), 'plank', 'wood', bevel=.01) for z in (17.0, 19.3)]; shaft_ladder(L, (4.66, 0, 18.2), 3.85, (1, 0, 0), mat='rust_paint'); L.box((9.4, 4.75, 17.0), (11.85, 4.92, 19.3), 'plank', 'wood', bevel=.02)
    for a, b, s in (((4.6, 4.1, 18.2), (9.4, 5.2, 18.2), .7), ((6.1, 5.6, 19.5), (8.4, 6.2, 20.9), .2), ((9.5, 4.9, 19.2), (4.0, 3.2, 22.4), .9)): L.tube([A(*a) + (A(*b) - A(*a)) * q - A(0, s * 4 * q * (1 - q), 0) for q in np.linspace(0, 1, 11)], .036, 'plank', 'climb', seg=8, cseg=6)
    LX.chain(L, 7.1, 17.9, 2.1, 6.98); q = A(7.1, 1.72, 17.9); L.tube([q + A(math.cos(a) * .34, math.sin(a) * .34, 0) for a in np.linspace(math.pi / 2, math.pi * 2.5, 21)], .105, 'rubber', 'climb', seg=10, cseg=8)        # the tyre
    L.emit((5.2, 6.985, 18.4), (3.6, 0, 0), (0, 0, 2.6), 'sign_lv_sky', CLB, 1.5); [L.box((x - .04, 6.84, 18.3), (x + .04, 6.98, 21.1), 'steel_dark', 'metal', density=.5) for x in np.linspace(5.2, 8.8, 7)]; L.light((7.0, 6.75, 19.7), (3.4, 2.4), 420, MOON, CLB); L.light((10.9, 2.6, 23.4), (.5, .3), 26, EMB, CLB, dir=(-.4, -.5, -1)); pr('industrial_caged_sconce', (11.0, 2.8, 23.86), math.pi)
    for x, z in ((3.2, 19.9), (9.9, 20.6), (6.9, 23.2)): LX.bone(L, (x, .03, z), (x + .26, .03, z + .10), .020); LX.bone(L, (x + .3, .03, z - .2), (x + .12, .035, z - .38), .017)

    # ---------------------------------------------------------------- the feeding room: a crate that came yesterday, and nobody has dared to open it
    L.box((12.5, 0, 21.0), (14.9, 1.62, 23.2), 'plank', 'wood', bevel=.02)
    for x in (12.44, 13.68, 14.84): L.box((x, 0, 20.94), (x + .12, 1.68, 21.0), 'plank', None, bevel=.01, density=.7)
    for y in (.0, .78, 1.54): L.box((12.44, y, 20.93), (14.96, y + .13, 20.99), 'plank', None, bevel=.01, density=.7); L.box((14.9, y, 21.0), (14.97, y + .13, 23.2), 'plank', None, bevel=.01, density=.7)
    for y in (1.02, 1.16, 1.30): L.box((12.72, y, 20.985), (13.56, y + .05, 20.997), 'rubber', None, density=.4, collide=False)
    eyes(L, 13.1, 1.19, 20.978, math.pi, FED, EMB, .16, .020, 9); L.box((13.9, .98, 20.975), (14.7, 1.44, 20.998), 'paint_yellow', None, density=.8, collide=False); floor_decal(L, 13.7, 20.2, 1.3, 'claw', .3, .002, .9)
    L.box((12.15, 0, 17.0), (12.75, .55, 20.2), 'steel', 'metal', bevel=.03); L.box((12.24, .36, 17.1), (12.66, .552, 20.1), 'rubber', None, density=.5, collide=False)        # the trough
    for x, z, l in ((13.4, 17.9, 1.0), (14.3, 18.9, .8), (13.6, 19.7, 1.1), (14.7, 17.4, .9)): DR.chain(L, x, z, 3.0, l)
    DR.bundle(L, 15.2, 0, 19.9, .7, rng, .9); pr('wooden_bucket_01', (13.2, 0, 17.0), .3); pr('wooden_bucket_01', (15.3, 0, 17.3), 1.3)
    L.light((14, 2.86, 18.6), (.5, .5), 60, (1.0, .30, .14), FED); L.lathe((14, 2.86, 18.6), [(.16, 0), (.16, .03), (.05, .12), (0, .13)], 'steel_dark', seg=14); L.emit((13.9, 2.858, 18.5), (.2, 0, 0), (0, 0, .2), 'plain', FED, 4, (1.0, .30, .14)); L.light((13.7, .9, 20.5), (1.4, .4), 9, EMB, FED, dir=(0, .2, -1))

    # ---------------------------------------------------------------- the keeper's room: the computer, the players' board, the way home, and who you would be
    L.mark('computer', (18.6, 0, 23.30), math.pi); L.box((17.9, 1.55, 23.72), (19.3, 1.80, 23.85), 'steel_dark', 'metal', bevel=.015); L.emit((19.25, 1.57, 23.71), (-1.3, 0, 0), (0, .217, 0), 'sign_pr_desk', KEP, 1.5); L.light((18.6, 1.7, 23.3), (1.2, .2), 14, TUNG, KEP, dir=(0, -.6, -1))
    L.box((20.72, .72, 23.72), (24.08, 2.90, 23.85), 'steel_dark', 'metal', bevel=.03); L.mark('formboard', (22.4, 1.81, 23.71), math.pi, w=3.2, h=1.85); L.light((22.4, 1.9, 23.2), (3.0, 1.6), 30, (1, .60, .44), KEP, dir=(0, -.2, -1))
    L.mark('wayhome', (25.84, 0, 19.2), -math.pi / 2); L.light((24.9, 1.6, 19.6), (1.6, 1.8), 22, (.60, 1.0, .70), KEP, dir=(-1, -.3, 0))
    for a, b in ((20.34, 20.46), (21.94, 22.06)): L.box((25.66, 0, a), (25.85, 2.42, b), 'steel_dark', 'metal', bevel=.012)
    L.box((25.66, 2.30, 20.34), (25.85, 2.42, 22.06), 'steel_dark', 'metal', bevel=.012); L.mark('exitdoor', (25.62, 1.02, 21.2), -math.pi / 2)
    for a, b, s in ((20.47, 21.19, 1), (21.21, 21.93, -1)):
        L.box((25.74, .012, a), (25.84, 2.29, b), 'rust_paint', 'metal', bevel=.008); m = (a + b) / 2; L.tube([(25.66, 1.02, a + .08), (25.66, 1.02, b - .08)], .021, 'steel', 'metal', seg=10); [L.box((25.65, .98, z - .03), (25.75, 1.06, z + .03), 'steel_dark', 'metal', bevel=.006) for z in (a + .08, b - .08)]
        L.box((25.715, 1.42, m - .19), (25.75, 1.98, m + .19), 'steel_dark', 'metal', bevel=.008); L.emit((25.713, 1.46, m - .15), (0, 0, .30), (0, .48, 0), 'plain', KEP, .55, GRN)
    L.box((25.70, 2.50, 20.46), (25.85, 2.80, 21.94), 'steel_dark', 'metal', bevel=.015); L.emit((25.695, 2.535, 20.51), (0, 0, 1.38), (0, .23, 0), 'sign_pr_out', KEP, 1.6); L.light((25.55, 2.62, 21.2), (.24, 1.4), 20, GRN, KEP, dir=(-1, -.8, 0))
    L.box((16.15, .72, 16.5), (16.28, 3.26, 19.74), 'steel_dark', 'metal', bevel=.03); L.mark('partyboard', (16.29, 1.99, 18.12), math.pi / 2); L.light((16.75, 2.0, 18.1), (2.2, 2.6), 24, (.8, .88, 1), KEP, dir=(1, -.2, 0))
    pr('metal_office_desk', (20.9, 0, 19.6), math.pi / 2, 1.0); pr('SchoolChair_01', (22.0, 0, 19.7), -1.9); pr('boombox', (20.9, .76, 20.15), 1.2, .9); L.mark('radio', (20.9, .95, 20.15), 1.2); pr('vintage_flashlight', (20.85, .77, 19.1), .6)
    pr('steel_frame_shelves_03', (24.95, 0, 23.45), math.pi); pr('drawer_cabinet', (25.4, 0, 17.0), -math.pi / 2); pr('drawer_cabinet', (25.4, 0, 17.6), -math.pi / 2)
    for x, z, on in ((18.8, 20.4, 1), (23.0, 18.4, 1), (23.0, 21.8, 0)): troffer(L, x, z, 3.4, False, 62, SICK, on=bool(on), zone=KEP)

    # ---------------------------------------------------------------- where everybody appears, and the marks it has left
    for k in (2, 3, 1, 4, 8, 9, 7, 10, 0, 5, 6, 11): x, z = 9.0 + (k % 6) * 2.0, 13.3 - (k // 6) * 1.1; L.mark('spawn', (x, 0, z), math.atan2(-(14 - x), z - 3))
    W = Walls(L, ('brick_dark', 'pooltile', 'plaster_worn', 'concrete_rough'), 9)
    for c, w, n, zs in (('claw', .9, 7, (HAL, CLB)), ('tally', .8, 3, (HAL, CLB)), ('hand0', .26, 5, (HAL, FED)), ('hand1', .26, 4, (HAL, KEP)), ('eye', .5, 1, (CLB,)), ('drip0', .7, 6, (HAL, FED))):
        for _ in range(n): W.decal(c, w, w, None if c in ('claw', 'drip0') else float(rng.uniform(.7, 1.9)), zs, tint=DR.OLD if c[:4] in ('hand', 'drip') else (.6, .55, .5), clear=.10)
    for _ in range(46): x, z = rng.uniform(4.9, 23.2), rng.uniform(5.2, 23.4); (floor_decal(L, x, z, rng.uniform(.5, 1.5), str(rng.choice(['stain0', 'stain2', 'ring', 'scorch'])), rng.uniform(0, 6), .001, rng.uniform(.25, .55)) if P.zone(x, z) and math.hypot(x - cx, z - cz) > 2.9 else None)
    DR.papers(L, 23.4, 20.4, 8, 1.5, rng); DR.papers(L, 20.4, 7.4, 6, 1.4, rng); DR.dying(L, rng, 2, (HAL,), 6)
    tidy(L); return L, P, Z, dict(title='The Night House', materials=mats_for(L), sky=(0, 0, 0), ground_markers=('spawn',), probe_y=[.5, 1.6, 3.2, 5.6], spp=32)
if __name__ == '__main__':
    L, P, Z, meta = make(); Builder(L, P, Z, None, meta).run()
