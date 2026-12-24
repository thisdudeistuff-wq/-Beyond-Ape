"""The Proving Ground: where whoever ran this place found out what apes, and the things that hunt them, can take. Now it is a playground."""
from build import *
from dress import *
from level_pipes import railing, catwalk, gauge
from place import tidy, stock
import props as PRP, dread, cavern
import lobby_extra as LX, playground as PG
WHT = (.90, .96, 1.0); AMB = (1.0, .62, .24); RED = (1.0, .12, .06); AQU = (.35, .92, 1.0); YEL = (1.0, .84, .46); ICE = (.66, .86, 1.0)

BRUSHED = dict(tex='paint_metal', tint=[1.22, 1.25, 1.30], rough=-.22, metal=.55, uv=1.0)      # plain steel: a tread plate looks woven on anything round
def make():
    L = Level('sandbox', UVS); P = Plan(44, 22); rng = np.random.default_rng(12); pr = L.prop
    HUB, CTL, RNG, PRS, DCK, TNK, MAZ, CLD = range(1, 9)
    t = dict(wall='concrete', wsurf='concrete', floor='concrete_floor', fsurf='concrete', ceil='concrete_dark', trim='metal_grey', fog=.007, fogColor=(.10, .11, .12), ambience='machine', reverb='hall', casing=False)
    Z = {HUB: dict(t, name='The Test Floor', h=9.0, dado=(2.4, 'metal_cream', 'paint_yellow'), wsurf='concrete'), CTL: dict(t, name='Control', h=4.0, wall='plaster_worn', dado=(1.1, 'metal_green', 'metal_grey'), floor='terrazzo_dark', fsurf='tile', ceil='ceiltile_d', reverb='room'),
         RNG: dict(t, name='The Range', h=6.0, wall='brick_cream', dado=(1.5, 'metal_blue', 'metal_grey'), floor='rubber', fsurf='fabric'), PRS: dict(t, name='The Press', h=6.0, wall='brick', dado=(1.6, 'metal_red', 'steel_dark'), fog=.016, fogColor=(.13, .045, .03), ambience='dark'),
         DCK: dict(t, name='The Tank', h=5.0, wall='pooltile', wsurf='tile', floor='poolfloor', fsurf='wet', ceil='plaster', base=None, ambience='drip', reverb='wet', fog=.014, fogColor=(.06, .13, .14)), TNK: dict(t, name='The Tank', h=5.0, floor_y=-1.9, wall='pooltile_aqua', wsurf='tile', floor='pooltile_aqua', fsurf='tile', ceil='plaster', base=None, ambience='drip', reverb='wet', fog=.014, fogColor=(.06, .13, .14)),
         MAZ: dict(t, name='The Copy', h=2.7, wall='wallpaper', wsurf='wallpaper', floor='carpet', fsurf='carpet', ceil='ceiltile', base=(.1, 'paint_brown'), trim='paint_brown', fog=.030, fogColor=(.34, .29, .13), ambience='hum', reverb='room'), CLD: dict(t, name='Cold Storage', h=3.2, wall='pooltile', wsurf='tile', floor='poolfloor', fsurf='tile', ceil='steel_dark', base=None, ambience='dark', reverb='metal', fog=.022, fogColor=(.10, .14, .17))}
    Z.update(PG.zones(t)); L.zdefs = Z
    P.room(9, 6, 21, 16, HUB); P.room(1, 7, 9, 14, CTL); P.room(3, 1, 27, 6, RNG); P.room(1, 14, 9, 21, PRS); P.room(21, 6, 27, 13, DCK); P.room(22, 8, 26, 12, TNK, False); P.room(9, 16, 27, 21, MAZ); P.room(21, 13, 27, 16, CLD); PG.plan(P)
    D = lambda x0, z0, x1, z1, k: P.wall(x0, z0, x1, z1, k)
    for z in (9, 10, 11): D(9, z, 9, z + 1, None)
    for x in (10, 11, 18, 19): D(x, 6, x + 1, 6, None)
    for z in (14, 15): D(9, z, 9, z + 1, None)
    for z in (8, 9, 10): D(21, z, 21, z + 1, None)
    D(5, 14, 6, 14, 'wide'); D(12, 16, 13, 16, 'wide'); D(18, 16, 19, 16, 'wide'); D(9, 18, 9, 19, 'wide'); D(21, 14, 21, 15, 'wide'); D(24, 16, 25, 16, 'wide'); D(23, 13, 24, 13, 'wide'); D(4, 7, 5, 7, 'wide') if False else None
    for x in range(22, 26):
        for z in (8, 12): D(x, z, x + 1, z, None)
    for z in range(8, 12):
        for x in (22, 26): D(x, z, x, z + 1, None)
    # The Copy: a piece of the Yellow Halls, rebuilt from memory, to see how things hunt in it
    for a in ((11, 16, 11, 18), (11, 19, 11, 20), (13, 17, 15, 17), (13, 17, 13, 19), (11, 20, 14, 20), (15, 18, 15, 21), (15, 18, 17, 18), (17, 16, 17, 17), (18, 18, 18, 20), (18, 20, 20, 20), (19, 18, 21, 18), (21, 17, 21, 19), (22, 19, 22, 21), (22, 18, 24, 18), (24, 19, 26, 19), (24, 18, 24, 19)): D(*a, 'wall')
    for a in ((13, 18, 13, 19), (15, 19, 15, 20), (18, 19, 18, 20), (22, 19, 22, 20)): D(*a, 'low')
    P.build(L, Z, t=.30)

    def haybay(x, z, h, pw, col=WHT, zone=None, r=.40):
        top = Z[P.zone(x, z)]['h']; L.tube([(x, top, z), (x, h + .5, z)], .014, 'steel_dark', None, seg=5); L.lathe((x, h, z), [(r, 0), (r * .92, .10), (r * .40, .36), (r * .24, .50), (0, .52)], 'metal_green', seg=18); L.disc((x, h + .03, z), (0, -1, 0), r * .9, 'paint_white', 18); L.emit((x - r * .4, h + .02, z - r * .4), (r * .8, 0, 0), (0, 0, r * .8), 'plain', zone, 5, col); L.light((x, h - .05, z), (r * 1.4, r * 1.4), pw, col, zone)
    def strip(x, z, h, col, pw, rot=False, zone=None, l=1.25, on=True):
        w, d = (l, .12) if not rot else (.12, l); L.box((x - w / 2 - .02, h, z - d / 2 - .02), (x + w / 2 + .02, h + .07, z + d / 2 + .02), 'metal_cream', bevel=.012, density=.6); L.emit((x - w / 2, h - .002, z - d / 2), (w, 0, 0), (0, 0, d), 'plain', zone, 2.4 if on else .02, col)
        if on: L.light((x, h - .02, z), (w, d), pw, col, zone); L.light((x, h + .12, z), (w, d), pw * .14, col, zone, dir=(0, 1, 0))
        for s in (-.45, .45): L.tube([(x + (0 if rot else s * l), h + .07, z + (s * l if rot else 0)), (x + (0 if rot else s * l), Z[P.zone(x, z)]['h'], z + (s * l if rot else 0))], .008, 'steel_dark', None, seg=5, density=.4)
    def panel(cx, cy, cz, n, w, h, kind, zone, sign=None, sw=0, col=AMB):
        """A steel frame on a wall that a screen goes into, with a lit sign over it."""
        n = A(*n); u = A(n[2], 0, -n[0]); c = A(cx, cy, cz); a, b = c - u * (w / 2 + .10) - A(0, h / 2 + .10, 0), c + u * (w / 2 + .10) + A(0, h / 2 + .10, 0) + n * .10; L.box(np.minimum(a, b), np.maximum(a, b), 'steel_dark', 'metal', bevel=.03); L.mark(kind, c + n * .112, math.atan2(n[0], n[2]), w=w, h=h); L.light(c + n * .30, (w * .8, h * .8), 16, (.75, .9, 1), zone, dir=tuple(n))
        if sign: sh = sw * .167; q = c + A(0, h / 2 + .16 + sh / 2, 0); a, b = q - u * (sw / 2 + .06) - A(0, sh / 2 + .05, 0), q + u * (sw / 2 + .06) + A(0, sh / 2 + .05, 0) + n * .10; L.box(np.minimum(a, b), np.maximum(a, b), 'steel_dark', 'metal', bevel=.02); L.emit(q - u * sw / 2 - A(0, sh / 2, 0) + n * .104, u * sw, A(0, sh, 0), 'sign_' + sign, zone, 1.6); L.light(q + n * .3, (sw * .8, .2), 14, col, zone, dir=(n[0], -.4, n[2]))
    def sign(p, n, w, name, zone, col=AMB, pw=18): n = A(*n); u = A(n[2], 0, -n[0]); h = w * .167; q = A(*p); a, b = q - u * (w / 2 + .06) - A(0, h / 2 + .05, 0), q + u * (w / 2 + .06) + A(0, h / 2 + .05, 0) + n * .10; L.box(np.minimum(a, b), np.maximum(a, b), 'steel_dark', 'metal', bevel=.02); L.emit(q - u * w / 2 - A(0, h / 2, 0) + n * .104, u * w, A(0, h, 0), 'sign_' + name, zone, 1.7); L.light(q + n * .3, (w * .8, .2), pw, col, zone, dir=(n[0], -.4, n[2]))
    def hazard(x0, z0, x1, z1): w = max(abs(x1 - x0), abs(z1 - z0)); L.decal(A(x0, .002, z0 + .17), A(x1 - x0, 0, 0), A(0, 0, -.34), 'stripes', alpha=.85) if abs(x1 - x0) > abs(z1 - z0) else L.decal(A(x0 - .17, .002, z0), A(0, 0, z1 - z0), A(.34, 0, 0), 'stripes', alpha=.85)
    def pad(x, z, y=0.0, col='paint_yellow'): L.lathe((x, y, z), [(.86, 0), (.86, .07), (.80, .10), (.66, .10)], 'steel_dark', seg=32, surf='metal'); L.lathe((x, y, z), [(.66, .10), (.62, .13), (.10, .13), (0, .13)], col, seg=32, surf='bouncy'); L.mark('pad', (x, y + .13, z))

    # ---------------------------------------------------------------- the test floor  x 18..42, z 12..32
    for x in (22, 30, 38):
        for z in (16, 22, 28): haybay(x, z, 7.4, 330 if (x, z) != (30, 22) else 460, WHT if x != 22 else (1, .90, .74), HUB)
    for a in np.arange(0, 2 * math.pi, math.pi / 24): c, s = math.cos(a), math.sin(a); L.decal(A(30 + c * 4.0 - s * .20 - c * .06, .002, 22 + s * 4.0 + c * .20 - s * .06), A(s * .40, 0, -c * .40), A(c * .12, 0, s * .12), 'stripes', alpha=.0) if False else None
    L.lathe((30, 0, 22), [(4.10, 0), (4.10, .006), (3.94, .006), (3.94, 0)], 'paint_yellow', seg=64, surf='concrete'); L.lathe((30, 0, 22), [(2.10, 0), (2.10, .006), (2.02, .006), (2.02, 0)], 'paint_yellow', seg=48, surf='concrete'); floor_decal(L, 30, 22, 2.8, 'ape', 0, .002, .8)
    for x, z in ((24.0, 17.0), (36.0, 17.0), (24.0, 27.0), (36.0, 27.0)): pad(x, z)
    for x, z in ((20.6, 14.4), (39.4, 14.4), (20.6, 29.6), (39.4, 29.6)):   # columns to climb and to throw people at
        L.box((x - .42, 0, z - .42), (x + .42, 9, z + .42), 'concrete_rough', 'concrete', bevel=.06); [L.box((x - .45, y, z - .45), (x + .45, y + .22, z + .45), 'paint_yellow', 'metal', bevel=.015, density=.6) for y in (.0, 1.5)]
        for k in range(9): L.tube([(x - .42, 2.2 + k * .66, z + .46), (x + .42, 2.2 + k * .66, z + .46)], .022, 'metal_grey', 'climb', seg=6, cseg=5)
    # the tower, north-east: three decks, poles, and a long way down
    for (x0, z0, x1, z1, y) in ((33.6, 12.2, 38.6, 14.4, 2.2), (36.4, 12.2, 41.8, 14.0, 4.4), (33.0, 12.2, 37.2, 13.8, 6.4)): catwalk(L, x0, z0, x1, z1, y, 's', 0)
    for x, z in ((33.7, 14.3), (38.5, 14.3), (41.7, 13.9), (33.1, 13.7), (37.1, 13.7)): L.tube([(x, 0, z), (x, 7.4, z)], .06, 'metal_red', 'climb', seg=10, cseg=6)
    for x in (35.0, 40.0): L.tube([(x, 8.9, 15.4), (x, 1.0, 15.4)], .036, 'bark', 'climb', seg=8, cseg=5); L.lathe((x, .85, 15.4), [(0, 0), (.08, .02), (.1, .09), (.05, .16)], 'bark', seg=10)
    shaft_ladder(L, (41.82, 0, 17.2), 7.2, (-1, 0, 0), mat='metal_red')
    for z in (18.0, 20.0, 22.0, 24.0, 26.0): L.tube([(18.2, 6.6, z), (41.8, 6.6, z)], .045, 'metal_grey', 'climb', seg=8, cseg=6) if z in (20.0, 24.0) else None
    # blocks to fight over, and a soft pit
    for x, z, h, m in ((26.4, 29.2, 1.0, 'metal_blue'), (27.9, 29.9, 1.8, 'metal_red'), (32.2, 29.6, 1.2, 'metal_green'), (33.6, 28.8, .7, 'paint_yellow'), (21.6, 21.0, .9, 'metal_red'), (21.4, 22.8, 1.6, 'metal_blue')): L.box((x - .62, 0, z - .62), (x + .62, h, z + .62), m, 'default', bevel=.06)
    L.box((37.6, 0, 21.0), (41.6, .55, 25.2), 'velour', 'bouncy', bevel=.12); L.mark('bouncy', (39.6, .55, 23.1))
    for n, p, a in (('industrial_storage_cart', (19.4, 0, 16.6), 1.5), ('wooden_crate_01', (19.0, 0, 26.0), .2), ('wooden_crate_02', (19.1, 0, 27.0), .5), ('tool_cart', (40.9, 0, 30.8), -1.4), ('metal_tool_chest', (27.6, 0, 12.6), 0), ('portable_generator', (32.4, 0, 31.2), 3.0), ('steel_frame_shelves_03', (28.6, 0, 31.5), math.pi)): pr(n, p, a)
    for x0, x1 in ((20.2, 23.8), (36.2, 39.8)): hazard(x0, 12.5, x1, 12.5)
    hazard(18.5, 18.2, 18.5, 23.8); hazard(41.5, 16.2, 41.5, 21.8); hazard(24.2, 31.5, 25.8, 31.5); hazard(36.2, 31.5, 37.8, 31.5)
    sign((30.0, 5.4, 12.155), (0, 0, 1), 7.2, 'sb_title', HUB, AMB, 60); sign((22.0, 3.3, 12.155), (0, 0, 1), 2.6, 'sb_range', HUB, AMB); sign((38.0, 7.7, 12.155), (0, 0, 1), 2.6, 'sb_range', HUB, AMB) if False else None
    sign((41.845, 3.3, 19.0), (-1, 0, 0), 2.6, 'sb_tank', HUB, AQU); sign((41.845, 2.95, 29.0), (-1, 0, 0), 2.2, 'sb_cold', HUB, ICE); sign((25.0, 2.95, 31.845), (0, 0, -1), 2.2, 'sb_copy', HUB, YEL); sign((37.0, 2.95, 31.845), (0, 0, -1), 2.2, 'sb_copy', HUB, YEL); sign((18.155, 3.4, 30.0), (1, 0, 0), 2.6, 'sb_press', HUB, RED); sign((18.155, 3.4, 21.0), (1, 0, 0), 2.6, 'sb_control', HUB, AMB)
    panel(30.0, 1.65, 12.155, (0, 0, 1), 2.6, 1.56, 'board', HUB); panel(31.0, 1.65, 31.845, (0, 0, -1), 2.6, 1.56, 'board', HUB)

    # ---------------------------------------------------------------- control  x 2..18, z 14..28
    for x, z in ((5, 17), (5, 21), (5, 25), (9.5, 17), (9.5, 25), (14, 17), (14, 21), (14, 25)): troffer(L, x, z, 4.0, False, 40, (1, .95, .84))
    panel(9.0, 1.75, 14.155, (0, 0, 1), 3.0, 1.80, 'board', CTL, 'sb_board', 3.0); panel(2.155, 1.75, 19.0, (1, 0, 0), 3.0, 1.80, 'board', CTL, 'sb_board', 3.0) if False else None
    # the way home: a lit frame like the ones in the lobby
    x0 = 2.155; L.box((x0, 0, 20.35), (x0 + .5, 3.35, 20.8), 'metal_cream', 'metal', bevel=.03); L.box((x0, 0, 23.2), (x0 + .5, 3.35, 23.65), 'metal_cream', 'metal', bevel=.03); L.box((x0, 2.75, 20.35), (x0 + .5, 3.45, 23.65), 'metal_cream', 'metal', bevel=.03); L.emit((x0 + .505, 2.90, 23.1), (0, 0, -2.2), (0, .367, 0), 'sign_sb_home', CTL, 1.7); L.light((x0 + .3, 1.4, 22), (2.3, 2.5), 70, (1, .80, .5), CTL, dir=(1, 0, 0)); L.mark('home', (x0 + .24, 1.38, 22.0), math.pi / 2, w=2.4, h=2.7); L.decal((x0 + 1.4, .002, 23.8), (0, 0, -3.6), (-.5, 0, 0), 'stripes', alpha=.8)
    # what a test looks like from here: a console that faces the floor through the open wall
    L.box((14.9, 0, 18.9), (15.7, .62, 23.1), 'metal_green', 'metal', bevel=.03); L.box((14.8, .62, 18.8), (15.8, .68, 23.2), 'metal_grey', 'metal', bevel=.015); L.box((14.95, 0, 18.85), (15.65, .08, 23.15), 'steel_dark', 'metal', bevel=.01)
    for k, z in enumerate((19.5, 20.4, 21.6, 22.5)):
        LX.television(L, (15.35, .68, z), -math.pi / 2, CTL, ((.65, .9, 1), (1, .74, .42))[k % 2], .85, 3 + k)
    for z in (19.0, 21.0, 23.0): L.lathe((15.05, .68, z), [(.045, 0), (.05, .012), (.03, .03), (0, .034)], ('metal_red', 'paint_yellow', 'metal_red')[int(z) % 3], seg=14); gauge(L, (14.895, .40, z), (-1, 0, 0), .09)
    for x, z, a in ((14.0, 19.8, 1.9), (14.1, 22.2, 1.2)): pr('SchoolChair_01', (x, 0, z), a)
    # a mirror, to see what you have become
    L.mark('mirror', (5.95, 1.87, 27.815), math.pi, w=7.0, h=3.46)
    for a, b in (((2.28, .0, 27.74), (9.62, .14, 27.86)), ((2.28, 3.60, 27.72), (9.62, 3.72, 27.86)), ((2.28, .0, 27.72), (2.45, 3.72, 27.86)), ((9.45, .0, 27.72), (9.62, 3.72, 27.86))): L.box(a, b, 'metal_grey', 'metal', bevel=.02)
    for x in (3.4, 5.95, 8.5): L.light((x, 3.5, 27.2), (.9, .2), 26, (1, .95, .84), CTL, dir=(0, -1, -.5))
    # files, gas masks, a chart of the building, and somebody's plant
    pr('metal_office_desk', (13.4, 0, 14.9), 0); LX.television(L, (13.4, .76, 14.9), 0, CTL, (.65, .9, 1), .9, 3); pr('SchoolChair_01', (13.2, 0, 15.9), 3.0)
    for n, p, a in (('drawer_cabinet', (15.6, 0, 27.4), math.pi), ('drawer_cabinet', (16.5, 0, 27.4), math.pi), ('steel_frame_shelves_01', (3.0, 0, 15.0), math.pi / 2), ('steel_frame_shelves_01', (3.0, 0, 16.9), math.pi / 2), ('metal_trash_can', (16.8, 0, 15.0), 0), ('wheelchair_01', (16.4, 0, 25.6), -2.2), ('medical_box', (14.1, .77, 14.8), .2), ('Megaphone_01', (12.7, .77, 15.0), .5), ('old_gas_mask', (15.6, .92, 27.4), 2.9), ('potted_plant_02', (13.1, 0, 27.2), 0), ('wall_clock', (2.17, 2.9, 25.6), 0), ('hand_truck', (4.6, 0, 14.9), .1)): pr(n, p, a, R=roty(math.pi / 2) if n == 'wall_clock' else None)
    L.box((5.4, 0, 14.4), (6.4, .55, 15.2), 'metal_blue', 'metal', bevel=.03); lightbox(L, (17.845, 2.0, 15.7), (-1, 0, 0), 1.0, 1.5, 'poster_map', CTL, 10); grille(L, (13.4, 3.4, 27.845), (0, 0, -1), 1.0, .4)
    for z in (17.4, 24.6): floor_decal(L, 9.0, z, 1.5, 'ring', z, .002, .3)
    for x, z in ((6.4, 18.6), (8.4, 18.6), (10.4, 18.6), (12.4, 18.6), (6.4, 21), (8.4, 21), (10.4, 21), (12.4, 21), (6.4, 23.4), (8.4, 23.4), (10.4, 23.4), (12.4, 23.4)): L.mark('spawn', (x, 0, z), 0)

    # ---------------------------------------------------------------- the range  x 6..54, z 2..12
    for x in range(9, 54, 5): strip(x, 4.6, 4.7, WHT, 82, True, RNG, 1.6); strip(x, 9.8, 4.7, WHT, 82, True, RNG, 1.6)
    L.box((16.0, 0, 7.05), (51.0, .62, 7.35), 'metal_blue', 'metal', bevel=.04); L.box((16.0, .62, 7.02), (51.0, .70, 7.38), 'metal_grey', 'climb', bevel=.02)
    for z0, z1 in ((2.2, 7.0), (7.4, 11.8)): hazard(16.0, z0, 16.0, z1)
    for k, x in enumerate(range(21, 52, 5)):   # one line every five metres, with its number on the wall
        L.box((x - .04, 0, 2.2), (x + .04, .006, 7.0), 'paint_white', None, skip='y-', density=.5); q = L.emit((x - .42, 2.35, 2.156), (.84, 0, 0), (0, .42, 0), f'sign_sb_m{(k + 1) * 5}', RNG, 1.3); L.box((x - .47, 2.30, 2.13), (x + .47, 2.82, 2.153), 'steel_dark', None, bevel=.008)
    for r, m in ((2.0, 'paint_white'), (1.45, 'metal_red'), (.90, 'paint_white'), (.40, 'metal_red')): L.tube([(53.82 - .012 * (2.2 - r), 2.7, 4.6), (53.80 - .012 * (2.2 - r), 2.7, 4.6)], r, m, 'concrete', seg=40, caps=True, density=.8)
    for y in (0.0,): L.box((53.0, y, 7.8), (53.8, 2.6, 11.4), 'velour', 'fabric', bevel=.08)
    for j in range(3):                          # ten pins would be cruel; six apes will do
        for i in range(j + 1): L.mark('pin', (41.0 + j * 1.25, 0, 9.6 + (i - j / 2) * 1.35), math.pi / 2)
    for x in (20, 26, 32): floor_decal(L, x, 9.6, 1.1, 'arrow', -math.pi / 2, .002, .7)
    # the cannon stands on a turntable at the end of the left lane; its barrel is a part of its own
    L.lathe((9.4, 0, 4.6), [(1.55, 0), (1.55, .16), (1.45, .22), (0, .22)], 'steel_dark', seg=36, surf='metal'); hazard(11.4, 2.4, 11.4, 6.8); L.mark('cannon', (9.4, .22, 4.6), -math.pi / 2)
    panel(13.2, 1.65, 2.155, (0, 0, 1), 2.6, 1.56, 'board', RNG); sign((8.0, 3.2, 2.155), (0, 0, 1), 2.4, 'sb_cannon', RNG, RED); pad(12.8, 9.6)
    for n, p, a in (('worn_metal_rack', (6.7, 0, 9.4), math.pi / 2), ('industrial_storage_cart', (8.4, 0, 11.2), .2), ('old_tyre', (7.4, 0, 7.6), 0), ('old_tyre', (7.4, .22, 7.6), .5), ('plastic_crate_01', (18.6, 0, 11.3), .3), ('Barrel_01', (52.4, 0, 6.2), 0), ('wheelchair_01', (17.4, 0, 6.3), 1.2)): pr(n, p, a)

    # ---------------------------------------------------------------- the press  x 2..18, z 28..42
    for x, z in ((5, 31), (15, 31), (5, 39), (15, 39)): haybay(x, z, 4.7, 130, (1, .74, .50), PRS, .32)
    cx, cz = 10.0, 35.4; L.box((cx - 1.9, 0, cz - 1.9), (cx + 1.9, .18, cz + 1.9), 'steel_dark', 'metal', bevel=.03); L.box((cx - 1.55, .18, cz - 1.55), (cx + 1.55, .22, cz + 1.55), 'steel', 'metal', bevel=.01)
    for sx in (-1, 1):
        for sz in (-1, 1): L.tube([(cx + sx * 1.72, .18, cz + sz * 1.72), (cx + sx * 1.72, 5.0, cz + sz * 1.72)], .11, 'steel', 'climb', seg=14, cseg=7); [L.tube([(cx + sx * 1.72, y, cz + sz * 1.72), (cx + sx * 1.72, y + .14, cz + sz * 1.72)], .17, 'steel_dark', None, seg=14, caps=True, density=.6) for y in (.18, 4.86)]
    L.box((cx - 2.0, 5.0, cz - 2.0), (cx + 2.0, 6.0, cz + 2.0), 'metal_red', 'metal', bevel=.05); L.mark('press', (cx, .22, cz), 0, top=5.0); hazard(cx - 2.6, cz - 2.45, cx + 2.6, cz - 2.45); hazard(cx - 2.6, cz + 2.45, cx + 2.6, cz + 2.45); hazard(cx - 2.45, cz - 2.6, cx - 2.45, cz + 2.6); hazard(cx + 2.45, cz - 2.6, cx + 2.45, cz + 2.6)
    for sx in (-1, 1): L.light((cx + sx * 1.9, 4.9, cz), (.3, 2.0), 60, RED, PRS); L.emit((cx + sx * 1.9 - .08, 4.985, cz - 1), (.16, 0, 0), (0, 0, 2), 'plain', PRS, 3, RED)
    pipe_run(L, [(cx - 1.2, 5.6, cz - 2.0), (cx - 1.2, 5.6, 28.6), (2.6, 5.6, 28.6)], .13, 'rust', seg=12, climb=True); pipe_run(L, [(cx + 1.2, 5.4, cz + 2.0), (cx + 1.2, 5.4, 41.4), (17.4, 5.4, 41.4)], .13, 'rust', seg=12, climb=True)
    for k in range(3): gauge(L, (3.4 + k * .5, 1.7, 41.845), (0, 0, -1), .15)
    floor_decal(L, cx, cz + 3.2, 2.2, 'stain0', .4, .002, .9, tint=OLD); dragged(L, (cx + 1.2, cz + 3.0), (15.6, 40.2), seed=3); dragged(L, (cx - 2.4, cz - .5), (3.6, 33.0), seed=4)
    panel(2.155, 1.65, 35.4, (1, 0, 0), 2.6, 1.56, 'board', PRS, 'sb_press', 2.4, RED)
    for n, p, a in (('portable_generator', (15.8, 0, 29.6), .2), ('drill_press_01', (3.2, 0, 40.8), math.pi), ('metal_tool_chest', (5.6, 0, 41.3), math.pi), ('barrel_03', (16.9, 0, 40.8), 0), ('barrel_03', (16.1, 0, 41.2), 1), ('Barrel_01', (16.9, 0, 39.8), 2), ('hand_truck', (13.4, 0, 41.2), 2.9), ('trashbag', (3.0, 0, 29.5), 0), ('trashbag', (3.8, 0, 29.2), 1.4), ('portable_welding_cart', (12.6, 0, 29.3), .4)): pr(n, p, a)

    # ---------------------------------------------------------------- the tank  x 42..54, z 12..26, water at -0.35
    L.water.append(dict(x0=44, z0=16, x1=52, z1=24, y=-.35, kind='pool', zone=TNK))
    for x in (45.5, 48, 50.5):
        for z in (14, 20, 25): haybay(x, z, 3.9, 64, (.86, .97, 1), P.zone(x, z), .26)
    for x, z in ((46, 18), (50, 18), (46, 22), (50, 22)): L.light((x, -1.7, z), (.9, .9), 70, AQU, TNK, dir=(0, 1, 0)); L.disc((x, -1.89, z), (0, 1, 0), .26, 'steel', 18, 'tile'); L.emit((x - .13, -1.885, z + .13), (.26, 0, 0), (0, 0, -.26), 'plain', TNK, 4, AQU)
    L.profile([(44, 0, 16), (52, 0, 16), (52, 0, 24), (44, 0, 24)], [(0, 0), (0, .10), (.22, .10), (.26, .0)], 'pooltile', closed=True, surf='tile') if False else None
    for (x0, z0, x1, z1) in ((43.74, 15.74, 52.26, 16.0), (43.74, 24.0, 52.26, 24.26), (43.74, 16.0, 44.0, 24.0), (52.0, 16.0, 52.26, 24.0)): L.box((x0, -.01, z0), (x1, .09, z1), 'pooltile', 'tile', bevel=.02, density=.8)
    for z in (18.2, 21.8): shaft_ladder(L, (44.02, -1.9, z), 2.6, (1, 0, 0), mat='steel')
    L.box((48.0 - .5, 1.9, 24.4), (48.5, 2.05, 25.84), 'steel_dark', 'metal', bevel=.02); L.box((47.65, 2.05, 22.0), (48.35, 2.13, 25.6), 'paint_white', 'bouncy', bevel=.02); shaft_ladder(L, (47.3, 0, 25.82), 2.6, (0, 0, -1), mat='steel')
    for n, p, a in (('lifebuoy', (53.83, 1.6, 14.0), 0), ('WetFloorSign_01', (43.0, 0, 14.6), .6), ('plastic_monobloc_chair_01', (53.0, 0, 13.2), -.8), ('plastic_monobloc_chair_01', (51.6, 0, 13.1), .3), ('wooden_stool_01', (53.2, 0, 25.2), 0)): pr(n, p, a, R=roty(-math.pi / 2) if n == 'lifebuoy' else None)

    # ---------------------------------------------------------------- cold storage  x 42..54, z 26..32
    for x in (44.5, 48, 51.5): strip(x, 29, 2.75, ICE, 40, False, CLD, 1.25, x != 48)
    for k in range(4):
        for j in range(3): x = 49.6 + k * 1.02 - 1.0; y = .22 + j * .82; L.box((x - .46, y, 31.80), (x + .46, y + .74, 31.87), 'steel', 'metal', bevel=.02); L.box((x - .16, y + .34, 31.74), (x + .16, y + .38, 31.80), 'steel_dark', 'climb', bevel=.008, density=.5)
    x = 45.4; L.box((x - .5, 0, 31.2), (x + .5, .74, 31.86), 'steel', 'metal', bevel=.02); L.box((x - .55, .74, 31.1), (x + .55, .78, 31.86), 'steel_dark', None, bevel=.01)
    for x, z in ((46.6, 28.6), (50.0, 28.6)): L.box((x - 1.05, .62, z - .42), (x + 1.05, .70, z + .42), 'steel', 'metal', bevel=.02); [L.tube([(x + a * .9, 0, z + b * .32), (x + a * .9, .62, z + b * .32)], .03, 'steel', 'climb', seg=8) for a in (-1, 1) for b in (-1, 1)]; L.disc((x, .004, z), (0, 1, 0), .16, 'steel_dark', 14)
    for n, p, a in (('medical_box', (45.3, .78, 31.5), math.pi), ('worn_metal_rack', (53.4, 0, 31.0), -math.pi / 2), ('trashbag', (43.0, 0, 26.9), 0), ('metal_trash_can', (43.0, 0, 31.2), 0)): pr(n, p, a)
    dragged(L, (46.6, 29.4), (43.0, 29.0), seed=6); floor_decal(L, 50, 28.6, 1.5, 'stain0', 1, .002, .8, tint=OLD)

    # ---------------------------------------------------------------- the copy  x 18..54, z 32..42
    for x, z, on in ((20, 34, 1), (20, 38, 1), (24, 35, 1), (27, 33, 1), (28, 38, 1), (24.8, 41, 0), (32, 34, 1), (33, 38.6, 1), (35, 41, 0), (38, 34.8, 1), (39, 41, 1), (41, 38, 0), (44, 34, 1), (45.6, 38, 1), (48, 41, 1), (49, 34, 0), (52, 35, 1), (52, 40, 1)): troffer(L, x, z, 2.7, False, 30, YEL, on=bool(on), zone=MAZ)
    for n, p, a in (('SchoolChair_01', (19.0, 0, 41.0), .8), ('metal_office_desk', (31.5, 0, 41.2), math.pi), ('drawer_cabinet', (53.2, 0, 41.2), math.pi), ('cardboard_box_01', (45.0, 0, 41.2), .3), ('Sofa_01', (53.1, 0, 38.6), -math.pi / 2), ('cardboard_box_01', (28.8, 0, 32.9), 1.2), ('old_bed_frame', (40.6, 0, 33.4), math.pi / 2), ('wall_clock', (31.0, 2.1, 32.17), 0)): pr(n, p, a)
    LX.television(L, (31.4, .76, 41.3), math.pi, MAZ, (.7, .9, 1), .8, 3)
    panel(18.155, 1.5, 34.4, (1, 0, 0), 2.2, 1.32, 'board', MAZ)

    # ---------------------------------------------------------------- the new wing, and what makes the old one worth a second look
    PG.canopy(L, P, sign, panel); PG.shaft(L, sign); PG.tunnel(L, sign); PG.nest(L); PG.grotto(L)
    sign((53.845, 4.1, 20.0), (-1, 0, 0), 3.4, 'sb_canopy', DCK, PG.GRN, 26); sign((53.845, 2.8, 29.0), (-1, 0, 0), 1.8, 'sb_tunnel', CLD, AMB, 10); sign((53.845, 2.45, 35.0), (-1, 0, 0), 1.4, 'sb_tunnel', MAZ, AMB, 8)
    # lines on the floor lead out of Control, one colour for every place
    for pts, m in (([(14, 22.6), (17.6, 22.6), (17.6, 30.0), (16.0, 30.0)], 'line_red'), ([(14, 18.4), (19.4, 18.4), (19.4, 13.6), (22, 13.6), (22, 12.3)], 'line_orange'), ([(14, 20.4), (25.0, 20.4)], 'line_aqua'), ([(35.0, 20.4), (41.6, 20.4)], 'line_aqua'), ([(35.0, 26.0), (37.0, 26.0), (37.0, 31.7)], 'line_yellow')): LX.line(L, pts, m, .12, .0045)
    # a crane across the test floor, with a crate that nobody ever took down
    for z in (19.0, 25.0): L.box((18.2, 7.98, z - .13), (41.8, 8.30, z + .13), 'metal_blue', 'metal', bevel=.02, density=.5)
    L.box((29.2, 7.7, 18.8), (30.8, 7.98, 25.2), 'paint_yellow', 'metal', bevel=.03, density=.6); L.box((29.55, 7.35, 21.4), (30.45, 7.7, 22.6), 'steel_dark', 'metal', bevel=.03); LX.chain(L, 30, 22, 5.15, 7.35); L.box((29.25, 3.7, 21.25), (30.75, 5.0, 22.75), 'plank', 'wood', bevel=.04); [L.box(a, b, 'steel_dark', 'climb', bevel=.01, density=.5) for a, b in (((29.2, 3.66, 21.9), (30.8, 3.74, 22.1)), ((29.2, 4.97, 21.9), (30.8, 5.05, 22.1)), ((29.19, 3.7, 21.9), (29.27, 5.0, 22.1)), ((30.73, 3.7, 21.9), (30.81, 5.0, 22.1)))]
    for x in (26.0, 34.0):                         # spotlights over the ring
        for z in (18.9, 25.1): L.lathe((x, 7.55, z), [(.20, 0), (.24, .05), (.18, .34), (.05, .40)], 'steel_dark', seg=16); L.emit((x - .14, 7.56, z - .14), (.28, 0, 0), (0, 0, .28), 'plain', HUB, 7, AMB); L.light((x, 7.5, z), (.3, .3), 260, AMB, HUB, dir=(30 - x, -7, 22 - z))
    for x in (20.2, 28.8, 39.7): L.box((x - .9, 6.0, 12.16), (x + .9, 6.06, 12.24), 'steel_dark', None); LX.curtain(L, (x - .85, 2.9, 12.22), (x + .85, 2.9, 12.22), 3.1, 0, 'velour' if x != 28.8 else 'awning_blue', .06) if x != 39.7 and x != 28.8 else None
    # a hoop, for anything that fits through it
    L.box((33.2, 3.0, 31.72), (35.0, 4.2, 31.80), 'paint_white', 'concrete', bevel=.02); [L.box(a, b, 'metal_red', None, density=.6) for a, b in (((33.75, 3.20, 31.70), (34.45, 3.24, 31.722)), ((33.75, 3.66, 31.70), (34.45, 3.70, 31.722)), ((33.75, 3.20, 31.70), (33.79, 3.70, 31.722)), ((34.41, 3.20, 31.70), (34.45, 3.70, 31.722)))]
    L.tube([(34.1 + math.cos(a) * .42, 3.1, 31.22 + math.sin(a) * .42) for a in np.linspace(0, 2 * math.pi, 25)], .022, 'metal_red', 'climb', seg=7, cseg=5); [L.tube([(34.1 + s * .2, 3.08, 31.6), (34.1 + s * .2, 3.0, 31.76)], .02, 'metal_red', None, seg=6) for s in (-1, 1)]
    for a in np.arange(14) * math.pi / 7: L.tube([(34.1 + math.cos(a) * .42, 3.09, 31.22 + math.sin(a) * .42), (34.1 + math.cos(a + .22) * .30, 2.82, 31.22 + math.sin(a + .22) * .30), (34.1 + math.cos(a) * .24, 2.58, 31.22 + math.sin(a) * .24)], .007, 'rope', None, seg=4, density=.3)
    L.mark('hoop', (34.1, 3.1, 31.22), 0, w=.40); L.mark('bull', (53.76, 2.7, 4.6), 0, w=2.0)
    # Control: a corner to sit in, and machines that hum
    for n, p, a in (('Sofa_01', (2.95, 0, 25.6), math.pi / 2), ('coffee_table_round_01', (4.4, 0, 25.8), .3), ('ClassicConsole_01', (11.0, 0, 27.4), math.pi), ('ClassicConsole_01', (12.0, 0, 27.4), math.pi), ('old_military_compressor', (16.9, 0, 17.4), -math.pi / 2), ('standing_chalkboard_01', (11.6, 0, 15.0), .3), ('potted_plant_04', (2.9, 0, 27.2), 0), ('potted_plant_04', (17.2, 0, 27.2), 2), ('utility_box_02', (2.5, 0, 18.4), math.pi / 2)): pr(n, p, a)
    pipe_run(L, [(2.5, 3.72, 14.4), (17.6, 3.72, 14.4)], .09, 'metal_red', seg=10, climb=True); pipe_run(L, [(2.5, 3.50, 14.3), (17.6, 3.50, 14.3)], .05, 'metal_blue', seg=8)
    # Range: somewhere to stand behind, and something to aim at
    for x, z, a in ((26.0, 8.4, .1), (31.0, 10.8, -.2), (37.0, 8.3, .3)): pr('concrete_road_barrier_02', (x, 0, z), a)
    for x, z in ((23.4, 3.0), (33.6, 6.2), (43.4, 3.1)): pr('Barrel_01', (x, 0, z), x)
    # Cold storage: what the drawers are for
    L.light((50.0, 2.2, 28.6), (.5, .5), 60, (.86, .96, 1), CLD); L.lathe((50.0, 2.25, 28.6), [(.42, 0), (.40, .05), (.12, .18), (.05, .26)], 'steel', seg=22, surf='metal'); L.tube([(50, 2.5, 28.6), (50, 3.2, 28.6)], .02, 'steel', None, seg=6); L.emit((49.8, 2.24, 28.4), (.4, 0, 0), (0, 0, .4), 'plain', CLD, 6, (.86, .96, 1))
    for n, p, a in (('propane_tank', (44.0, 0, 31.3), 0), ('propane_tank', (43.6, 0, 31.4), 1), ('wheelchair_01', (52.6, 0, 27.0), -2.0), ('metal_toolbox', (46.6, .71, 28.6), .3)): pr(n, p, a)
    # ---- things to throw, and five that are hidden
    for x, z, k in ((26.0, 17.4, 'ball'), (34.0, 26.6, 'ball'), (33.2, 25.4, 'ball'), (23.0, 30.9, 'tyre'), (22.0, 30.2, 'tyre'), (40.6, 26.8, 'keg'), (41.2, 27.8, 'keg'), (20.0, 23.6, 'block'), (20.0, 24.4, 'block'), (20.8, 24.0, 'block'), (24.6, 22.4, 'block'), (47.0, 14.6, 'duck'), (52.8, 22.0, 'duck'), (13.6, 11.0, 'melon'), (13.0, 10.6, 'melon'), (29.6, 3.4, 'keg'), (46.4, 6.0, 'keg'), (60.4, 15.0, 'melon'), (65.0, 17.6, 'ball'), (59.6, 38.0, 'ball'), (68.6, 38.0, 'duck')): L.mark('toy', (x, 0, z), x * 1.7, id=k)
    for k, p in enumerate(((74.9, 11.2 + .02, 34.4), (83.7, .02, 12.7), (34.4, 6.5, 12.9), (51.6, -1.88, 23.4), (24.2, .02, 41.3))): L.mark('goldduck', p, k * 1.3, slot=k)
    for x, z in ((58.6, 18.6), (66.0, 18.0), (64.6, 8.6), (70.0, 24.2), (60.6, 36.6), (56.0, 40.0)): L.mark('npc', (x, 0, z), x)
    for x, z, a in ((74.0, 24.4, 0), (66.2, 31.0, math.pi)): L.mark('monster', (x, 0, z), a)

    # ---------------------------------------------------------------- marks, stains and where things appear
    W = Walls(L, ('concrete', 'brick', 'brick_cream'), 6); Y = Walls(L, ('wallpaper',), 9)
    for c, w, zs in (('tally', .9, (HUB, PRS)), ('tally', .8, (RNG,)), ('t_count', 2.4, (HUB,)), ('ape', .8, (HUB, RNG)), ('poster1', .7, (PRS, RNG)), ('poster2', .7, (HUB,)), ('arrow', .5, (PRS,))): W.decal(c, w, w if not c.startswith('t_') else w / 4, 1.5, zs)
    for c, w in (('t_door', 1.8), ('eye', .5), ('t_real', 1.7), ('claw', .8), ('claw', .7)): Y.decal(c, w, w if not c.startswith('t_') else w / 4, 1.4, (MAZ,))
    for _ in range(46):
        i, j = rng.integers(1, 27), rng.integers(1, 21); z = P.z[j, i]
        if z and z not in (TNK,): floor_decal(L, i * 2 + 1 + rng.uniform(-.5, .5), j * 2 + 1 + rng.uniform(-.5, .5), rng.uniform(.6, 1.5), str(rng.choice(['stain0', 'stain2', 'ring', 'puddle', 'scorch'])), rng.uniform(0, 6), .001, rng.uniform(.15, .45))
    for x, z in ((27.0, 20.0), (33.0, 20.0), (27.0, 24.4), (33.0, 24.4), (30.0, 18.4), (30.0, 26.0), (25.0, 22.2), (35.4, 22.2), (22.6, 25.4), (34.8, 19.0), (28.2, 27.4), (22.8, 19.0)): L.mark('npc', (x, 0, z), math.atan2(x - 30, z - 22))
    for x, z in ((21, 34.6), (29, 35), (38, 37), (45.5, 35), (50.4, 38.8), (35, 34.0)): L.mark('npc', (x, 0, z), rng.uniform(0, 6))
    for x, z in ((14.6, 33.0), (6.0, 38.6), (24.0, 9.6), (47.6, 13.4), (44.2, 28.0)): L.mark('npc', (x, 0, z), rng.uniform(0, 6))
    for x, z, a in ((30, 29.0, 0), (40.6, 18.8, math.pi / 2), (20.0, 26.0, -math.pi / 2), (52.0, 41.0, 0), (41.0, 35.4, math.pi)): L.mark('monster', (x, 0, z), a)
    tidy(L); LITE = dict(shrub_03=420, weed_plant_02=330, fern_far=380, calathea_solo=800, calathea_orbifolia_01=1200, potted_plant_04=1000, garden_gnome=1300, tree_stump_01=620, old_tyre=480, wheelchair_01=1900, namaqualand_boulder_04=420, moss_rock1=300, moss_rock2=300, moss_rock3=300, potted_plant_02=1800, portable_generator=1400, old_military_compressor=2200, drawer_cabinet=1100, SchoolChair_01=650)
    for p in L.props: p['name'] = PRP.lite(p['name'], LITE[p['name']]) if p['name'] in LITE else p['name']      # the jungle is in view from three rooms
    return L, P, Z, dict(title='The Proving Ground', materials={**mats_for(L), 'steel': BRUSHED}, sky=(0, 0, 0), ground_markers=('spawn', 'monster', 'npc', 'pin', 'toy'), probe_y=[-.6, .6, 2.4, 5.0, 8.4, 12.6], spp=28)
if __name__ == '__main__':
    L, P, Z, meta = make(); Builder(L, P, Z, None, meta).run()
