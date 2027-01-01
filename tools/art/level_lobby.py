"""The Canopy: the lobby. A forgotten mall atrium the apes have made their own."""
import props as PR
from build import *
from dress import *
from level_pipes import railing
import lobby_extra as LX, hub as HB, cavern as CV
TUNG = (1.0, .76, .48); MOON = (.50, .70, 1.0); PINK = (1.0, .36, .55); AMB = (1.0, .62, .22)

def make():
    L = Level('lobby', UVS); P = Plan(38, 44); rng = np.random.default_rng(8)
    ATR, SHP, MIR, LNG, GYM, DEP, ENT, SEC, VNT, DEN = range(1, 11)
    t = dict(wall='plaster_warm', wsurf='default', floor='terrazzo_fine', fsurf='tile', ceil='plaster', trim='brass', base=(.14, 'paint_brown'), casing=False, fog=.006, fogColor=(.16, .13, .10), ambience='lobby', reverb='hall')
    Z = {ATR: dict(t, name='The Canopy', h=11.0, wall='mural_jungle', dado=(4.15, 'woodslat', 'brass'), wsurf='wood'), SHP: dict(t, name='Oddities', h=3.9, wall='velour', floor='parquet', fsurf='wood', dado=(1.1, 'woodslat', 'brass'), ceil='paint_brown', reverb='room', ambience='shop', crown=(.1, 'brass')), MIR: dict(t, name='Mirror Hall', h=4.4, floor='parquet', fsurf='wood', dado=(1.1, 'woodslat', 'brass'), reverb='room', crown=(.08, 'brass')),
         LNG: dict(t, name='The Lounge', h=3.9, wall='lounge_teal', floor='hub_green', fsurf='carpet', dado=(1.1, 'woodslat', 'brass'), reverb='room', ambience='shop'), GYM: dict(t, name='The Jungle Gym', h=7.5, wall='concrete', wsurf='concrete', floor='rubber', fsurf='fabric', ceil='concrete_dark'), DEP: dict(t, name='Departures', h=6.2, wall='concrete', wsurf='concrete', ceil='concrete_dark', ambience='portal', fog=.012),
         ENT: dict(t, name='Arrivals', h=7.0, wall='mural_jungle', dado=(1.1, 'woodslat', 'brass'), reverb='hall'), SEC: dict(t, name='???', h=2.4, wall='wallpaper', wsurf='wallpaper', floor='carpet', fsurf='carpet', ceil='ceiltile', base=(.1, 'paint_brown'), fog=.03, fogColor=(.42, .36, .17), ambience='hum', reverb='room'), VNT: dict(t, name='A vent', h=1.2, wall='steel_dark', wsurf='metal', floor='steel_dark', fsurf='metal', ceil='steel_dark', base=None, reverb='metal'), DEN: LX.DEN}
    L.zdefs = Z
    P.room(6, 5, 17, 15, ATR); P.room(17, 5, 23, 10, SHP); P.room(17, 10, 23, 15, MIR); P.room(1, 10, 6, 15, LNG); P.room(1, 3, 6, 10, GYM); P.room(6, 1, 17, 5, DEP); P.room(17, 1, 23, 5, DEN); P.room(8, 15, 15, 19, ENT); P.room(18, 16, 21, 19, SEC); P.room(16, 16, 18, 17, VNT); P.z[15:16, 16:17] = 0
    D = lambda x0, z0, x1, z1, k: P.wall(x0, z0, x1, z1, k)
    for z in (6, 7, 8): D(17, z, 17, z + 1, None)
    for z in (2, 3): D(17, z, 17, z + 1, None)
    for z in (11, 12, 13): D(17, z, 17, z + 1, None); D(6, z, 6, z + 1, None)
    for z in (6, 7, 8): D(6, z, 6, z + 1, None)
    for x in range(7, 16): D(x, 5, x + 1, 5, None)
    for x in range(9, 14): D(x, 15, x + 1, 15, None)
    P.z[16:17, 15:16] = VNT; D(15, 16, 15, 17, 'vent'); D(16, 16, 16, 17, None); D(18, 16, 18, 17, 'vent'); D(3, 10, 4, 10, 'low'); D(20, 10, 21, 10, 'low')
    CV.plan(P, Z); P.build(L, Z, t=.30); CV.hollow(Z)
    cx, cz = 23, 20    # tree centre
    # ------------- piers, fascia and gallery around the atrium (x 12..34, z 10..30)
    def pier(x, z, h=11.0, w=.34): L.box((x - w, 0, z - w), (x + w, h, z + w), 'concrete', 'concrete', bevel=.05); [L.box((x - w - .02, y, z - w - .02), (x + w + .02, y + .05, z + w + .02), 'brass', bevel=.01, density=.6) for y in (.30, 4.02)]
    for x, zs in ((14.6, (12.6, 17.2, 22.8, 27.4)), (31.4, (12.6, 17.5, 22.3, 27.4))):   # the middle pairs frame the two wall screens
        for z in zs: pier(x, z)
    G = 4.3
    for lo, hi in (((12.15, 10.15), (14.4, 29.85)), ((31.6, 10.15), (33.85, 29.85))):
        L.box((lo[0], G - .32, lo[1]), (hi[0], G, hi[1]), 'plaster_warm', 'wood', skip='y+', bevel=.03); L.quad((lo[0], G, hi[1]), (hi[0] - lo[0], 0, 0), (0, 0, lo[1] - hi[1]), 'parquet', 'wood')
    def balustrade(a, b):
        a, b = A(*a), A(*b); l = np.linalg.norm(b - a); d = (b - a) / l; n = max(1, round(l / 1.5)); L.tube([a + A(0, 1.0, 0), b + A(0, 1.0, 0)], .035, 'brass', 'climb', seg=10, cseg=6)
        for i in range(n + 1): p = a + d * l * i / n; L.tube([p, p + A(0, 1, 0)], .02, 'brass', 'climb', seg=8, cseg=5)
        q = np.abs(np.cross(d, A(0, 1, 0))) * .012; L.box(np.minimum(a, b) - q + A(0, .1, 0), np.maximum(a, b) + q + A(0, .84, 0), 'velour', 'fabric', density=.6)
    for a, b in ((((14.36, G, 10.2)), (14.36, G, 14.9)), ((14.36, G, 16.5), (14.36, G, 19.25)), ((14.36, G, 20.75), (14.36, G, 29.8)), ((31.64, G, 10.2), (31.64, G, 19.25)), ((31.64, G, 20.75), (31.64, G, 22.8)), ((31.64, G, 24.4), (31.64, G, 29.8))): balustrade(a, b)
    # skylight: deep coffers with moonlight
    for i in range(5):
        for j in range(4):
            x, z = 14.9 + i * 4.05, 12.4 + j * 5.05; L.emit((x - 1.65, 10.97, z - 2.1), (3.3, 0, 0), (0, 0, 4.2), 'sky', ATR, .55, MOON); L.light((x, 10.9, z), (3.3, 4.2), 150, (.66, .78, 1.0), ATR)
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
    for y, a, l, up, r in ((2.6, .3, 3.6, .8, .30), (3.3, 2.5, 4.3, 1.0, .32), (3.9, 4.0, 4.0, 1.1, .30), (4.9, 1.3, 4.5, 1.1, .27), (5.4, 3.6, 4.6, 1.0, .27), (6.0, 5.6, 4.4, .9, .25), (6.9, .2, 3.6, 1.2, .21), (7.2, 2.3, 3.8, 1.0, .21), (7.6, 4.2, 3.4, 1.1, .19)):
        c, s = math.cos(a), math.sin(a); k = rng.uniform(-.35, .35); e = limb([(cx, y - .4, cz), (cx + c * l * .35, y + up * .25, cz + s * l * .35), (cx + c * l * .7 - s * k, y + up * .75, cz + s * l * .7 + c * k), (cx + c * l, y + up, cz + s * l)], r, .09, 11); tips.append((e, a))
        for t, da in ((.55, .8), (.8, -.7)): b = A(cx + c * l * t, y + up * t * .95, cz + s * l * t); q = a + da; e2 = limb([b, b + A(math.cos(q) * .8, .35, math.sin(q) * .8), b + A(math.cos(q) * 1.5, .75, math.sin(q) * 1.5)], r * .42, .04, 8); tips.append((e2, q))
    HB.crown(L, rng, tips, ATR); HB.treehouse(L, ATR); HB.deck(L, ATR); HB.ways(L, ATR); HB.strings(L, ATR); HB.arrivals(L, ENT); HB.lounge(L, LNG)
    for x, z, y0, y1 in ((cx + 3.1, cz + 1.3, 1.2, 10.45), (cx - 3.2, cz + 2.4, 1.0, 10.45), (cx - 1.8, cz - 3.7, 1.4, 10.45)):
        n = 14; L.tube([(x + .10 * math.sin(k * .9), y0 + (y1 - y0) * k / n, z + .10 * math.cos(k * 1.1)) for k in range(n + 1)], .035, 'bark', 'climb', seg=8, cseg=5); L.lathe((x + .0, y0 - .14, z + .1), [(0, 0), (.09, .03), (.11, .1), (.06, .18)], 'bark', seg=10)
    for a, r in ((.5, 1.6), (1.7, 1.75), (3.1, 1.6), (4.4, 1.7), (5.4, 1.6)): L.prop('fern_02', (cx + math.cos(a) * r, .44, cz + math.sin(a) * r), a * 2, 1.2)
    L.prop('garden_gnome', (cx - 1.5, .44, cz + .9), -2.0, .8); L.mark('egg', (cx - 1.5, .8, cz + .9), 0, id='gnome')
    # ------------- departures: three thresholds along the north wall (z = 2)
    XS = (15.0, 20.33, 25.67, 31.0); HB.departures(L, DEP, XS, (('wallpaper', (1, .74, .24)), ('rust', (1, .34, .10)), ('pooltile_aqua', (.16, .84, 1.0)), ('plank', (.66, .90, .30))))
    for i, (x, key, col, wall, tr) in enumerate(((XS[0], 'yellow', (1, .84, .42), 'wallpaper', 'paint_brown'), (XS[1], 'pipes', (1, .42, .14), 'rust', 'steel_dark'), (XS[2], 'baths', (.35, .92, 1.0), 'pooltile_aqua', 'pooltile'), (XS[3], 'harvest', (.70, .92, .46), 'plank', 'bark'))):
        zf = 2.15; L.box((x - 2.3, 0, zf), (x - 1.35, 4.4, zf + .55), wall, 'metal', bevel=.03); L.box((x + 1.35, 0, zf), (x + 2.3, 4.4, zf + .55), wall, 'metal', bevel=.03); L.box((x - 2.3, 3.35, zf), (x + 2.3, 4.4, zf + .55), wall, 'metal', bevel=.03)
        for s in (-1, 1): L.box((x + s * 1.35 - .07, 0, zf - .02), (x + s * 1.35 + .07, 3.42, zf + .64), tr, 'metal', bevel=.02)
        L.box((x - 1.42, 3.28, zf - .02), (x + 1.42, 3.42, zf + .64), tr, 'metal', bevel=.02); L.box((x - 1.9, 0, zf), (x + 1.9, .10, zf + 1.4), tr, 'metal', bevel=.03)
        L.emit((x - 1.7, 3.62, zf + .56), (3.4, 0, 0), (0, .46, 0), 'sign_' + key, DEP, 1.7); L.light((x, 1.7, zf + .3), (2.5, 3.1), 130, col, DEP, dir=(0, 0, 1)); L.mark('portal', (x, 1.72, zf + .26), 0, map=key, w=2.56, h=3.12, color=list(col))
        L.decal((x - 1.8, .001, zf + 2.0), (3.6, 0, 0), (0, 0, -.62), 'stripes', alpha=.8)
    for x in (17.67, 23.0, 28.33): L.box((x - .34, 0, 2.15), (x + .34, 6.2, 2.6), 'concrete', 'concrete', bevel=.05); L.prop('industrial_wall_lamp', (x, 2.9, 2.61), 0); L.light((x, 2.7, 2.95), (.08,), 20, AMB, DEP, 'point')
    if os.environ.get('NO_DESK'):   # the Unity game votes on where to go: open floor with the troop's emblem let into it, instead of the leader's desk
        L.lathe((23, 0, 7.3), [(1.92, 0), (1.92, .006), (1.86, .009), (1.80, .009)], 'brass', seg=56, surf='metal'); L.disc((23, .009, 7.3), (0, 1, 0), 1.80, 'terrazzo_dark', 56, 'tile'); L.lathe((23, 0, 7.3), [(1.50, .009), (1.50, .011), (1.47, .011), (1.47, .009)], 'brass', seg=56); floor_decal(L, 23, 7.3, 2.1, 'ape', 0, .009, .95)
    else:
        L.box((21.6, 0, 7.35), (24.4, .82, 7.95), 'woodslat', 'wood', bevel=.03); L.box((21.52, .78, 7.29), (24.48, .84, 8.01), 'brass', 'metal', bevel=.015); [L.box((x - .03, .10, z), (x + .03, .78, z + .012), 'brass', None, density=.5) for x in (21.66, 22.55, 23.45, 24.34) for z in (7.338, 7.95)]; L.box((21.45, 0, 7.25), (24.55, .10, 8.05), 'brass', 'metal', bevel=.02); L.mark('console', (23, 1.42, 7.62), 0, w=2.6, h=1.12, tilt=.12)
    L.emit((20.6, 5.02, 9.835), (4.8, 0, 0), (0, .8, 0), 'sign_title', ATR, 1.6) if False else L.emit((20.6, 5.12, 10.02), (4.8, 0, 0), (0, .8, 0), 'sign_title', ATR, 1.7); L.box((20.45, 4.98, 9.86), (25.55, 6.06, 10.0), 'steel_dark', 'metal', bevel=.03); [L.tube([(x, 6.0, 9.93), (x, 11.0, 9.93)], .02, 'steel_dark', 'climb', seg=6) for x in (20.9, 25.1)]
    # ------------- shop  x 34..46, z 10..20
    pr = L.prop
    L.box((37.6, 0, 16.6), (43.6, .50, 17.4), 'woodslat', 'wood', bevel=.03); L.box((37.5, .50, 16.5), (43.7, .57, 17.5), 'brass', 'metal', bevel=.012); pr('CashRegister_01', (42.6, .57, 16.95), math.pi, 1.0); pr('vintage_oil_lamp', (38.1, .57, 16.9), 0); L.light((38.1, 1.12, 16.9), (.05,), 5, AMB, SHP, 'point')
    def stand(x, z, yaw, k):
        # ape-height pedestal with a glowing top, in front of a softly lit niche so every item reads against the dark velour
        n = A(math.sin(yaw), 0, math.cos(yaw)); L.box((x - .32, 0, z - .32), (x + .32, .42, z + .32), 'woodslat', 'wood', bevel=.02); L.box((x - .36, .42, z - .36), (x + .36, .47, z + .36), 'brass', 'metal', bevel=.012)
        L.emit((x - .27, .474, z + .27), (.54, 0, 0), (0, 0, -.54), 'plain', SHP, 1.0, TUNG); L.light((x, .50, z), (.5, .5), 7, TUNG, SHP, dir=(0, 1, 0)); L.mark('display', (x, .47, z), yaw, slot=k)
        p, u, n = on_wall(L, (x, 1.12, 10.165) if yaw == 0 else (45.835, 1.12, z), n); q = lambda a, b, o: p + u * a + A(0, b, 0) + n * o
        for a, b in (((-.50, -.62), (.50, -.57)), ((-.50, .57), (.50, .62)), ((-.50, -.57), (-.45, .57)), ((.45, -.57), (.50, .57))): i, j = q(*a, 0), q(*b, .10); L.box(np.minimum(i, j), np.maximum(i, j), 'brass', 'metal', bevel=.008, density=.7)
        L.emit(q(-.45, -.57, .06), u * .90, A(0, 1.14, 0), 'sign_niche', SHP, .85); L.light(q(0, 0, .10), (.8, 1.0), 16, TUNG, SHP, dir=tuple(n))
    L.box((37.95, 2.62, 10.15), (42.05, 3.30, 10.26), 'steel_dark', 'metal', bevel=.02); L.emit((38.1, 2.65, 10.268), (3.8, 0, 0), (0, .62, 0), 'sign_shop', SHP, 1.7); L.light((40, 2.95, 10.45), (3.6, .4), 26, PINK, SHP, dir=(0, -.3, 1)); hang(L, 'art_guest', (36.4, 2.62, 10.17), 0, 1.3); hang(L, 'art_canopy', (43.7, 2.62, 10.17), 0, 1.3)
    L.box((38.3, 0, 12.9), (41.7, .016, 15.1), 'velour', 'carpet', skip='y-', bevel=.006); L.box((38.42, .016, 13.02), (41.58, .0175, 14.98), 'screen', None, skip='y-,x-,x+,z-,z+'); pr('coffee_table_round_01', (40, .016, 14.0), .3, .8); pr('Ottoman_01', (38.95, .016, 13.8), .5, .8); pr('Ottoman_01', (41.0, .016, 14.3), 1.9, .8); pr('wicker_basket_01', (43.3, 0, 19.3), .4)
    R = roty(.4); b = A(35.4, 0, 12.6)
    for f in (1, -1): L.emit(b + R @ A(-.335 * f, .365, .293 * f), R @ A(.70 * f, 0, 0), R @ A(0, 1.03, -.219 * f), 'sign_chalk', SHP, .55)
    for k in range(6):
        x = 35.9 + k * 1.82; stand(x, 10.95, 0, k); L.light((x, 3.6, 11.4), (.10,), 150, TUNG, SHP, 'spot', dir=(0, -1, -.16), angle=.9); L.lathe((x, 3.66, 11.4), [(.05, 0), (.07, .02), (.07, .2), (.0, .22)], 'steel_dark', seg=10)
    for k in range(4):
        z = 12.4 + k * 1.75; stand(45.40, z, -math.pi / 2, 6 + k); L.light((44.6, 3.6, z), (.10,), 150, TUNG, SHP, 'spot', dir=(.18, -1, 0), angle=.75)
    L.emit((36.7, 3.05, 19.835), (0.0001, 0, 0), (0, .01, 0), 'plain', SHP, .01); L.emit((33.835, 3.98, 16.9), (0, 0, -3.8), (0, .66, 0), 'sign_shop', ATR, 1.8) if False else L.emit((33.83, 2.9 + 1.5, 13.1), (0, 0, 0.0001), (0, .01, 0), 'plain', ATR, .01)
    L.box((33.72, 3.98 + .42, 12.9), (33.84, 5.15, 17.1), 'steel_dark', 'metal', bevel=.02); L.emit((33.71, 4.47, 13.1), (0, 0, 3.8), (0, .62, 0), 'sign_shop', ATR, 1.9); L.light((33.4, 4.7, 15), (.4, 3.6), 24, PINK, ATR, dir=(-1, -.3, 0))
    L.mark('shop', (40.6, 1.80, 19.80), math.pi, w=3.4, h=1.9); pr('wooden_display_shelves_01', (35.0, 0, 19.64), math.pi / 2); pr('Chandelier_03', (40, 2.95, 14.2), 0, 1.1); LX.chain(L, 40, 14.2, 2.93, 3.9, .03, 'brass'); L.lathe((40, 3.84, 14.2), [(.12, 0), (.14, .03), (.14, .06)], 'brass', seg=16); L.light((40, 2.70, 14.2), (.3,), 120, TUNG, SHP, 'point')
    for x, z in ((36.6, 13.6), (43.4, 13.6), (36.6, 17.6), (43.4, 17.6), (40, 18.4)): L.box((x - .5, 3.84, z - .5), (x + .5, 3.9, z + .5), 'brass', skip='y+', bevel=.01); L.emit((x - .44, 3.838, z - .44), (.88, 0, 0), (0, 0, .88), 'plain', SHP, 1.8, TUNG); L.light((x, 3.82, z), (.9, .9), 130, TUNG, SHP)
    for p, a in (((44.9, 0, 19.2), -2.2), ((35.4, 0, 12.6), .4)): pr('vintage_grandfather_clock_01' if a < 0 else 'standing_chalkboard_01', p, a)
    pr('Shelf_01', (36.6, 0, 19.65), math.pi); pr('marble_bust_01', (39.1, .57, 16.95), .2, .7); pr('vintage_suitcase', (43.4, 0, 15.9), .3); pr('boombox', (36.6, 1.33, 19.6), math.pi, .8) if False else None; pr('concrete_cat_statue', (45.2, 0, 18.9), -2, 1.3); L.mark('egg', (45.2, .3, 18.9), 0, id='cat'); pr('dartboard', (34.18, 1.75, 18.6), 0, R=roty(math.pi / 2))
    # stock on the shelves
    goods = [('rubber_duck_toy', .9), ('rubber_duck_toy', .8), ('vintage_flashlight', 1.0), ('binoculars', 1.0), ('Megaphone_01', .8), ('brass_vase_01', .6), ('metal_jerrycan', .5), ('medical_box', .6)]
    for name in ('wooden_display_shelves_01', 'Shelf_01'): LX.stock(L, next(q for q in L.props if q['name'] == name), goods, 11, rng, 1.9)
    # ------------- mirror hall  x 34..46, z 20..30: mirror on the east wall
    L.mark('mirror', (45.81, 1.87, 25.0), -math.pi / 2, w=7.0, h=3.46)
    for a, b in (((45.74, .0, 21.32), (45.86, .14, 28.68)), ((45.72, 3.60, 21.32), (45.86, 3.72, 28.68)), ((45.72, .0, 21.32), (45.86, 3.72, 21.5)), ((45.72, .0, 28.5), (45.86, 3.72, 28.68))): L.box(a, b, 'brass', 'metal', bevel=.02)
    for z in (21.0, 29.0):
        for y in (1.0, 1.7, 2.4, 3.1): L.lathe((45.70, y - .07, z), [(0, 0), (.06, .02), (.08, .07), (.05, .13), (0, .14)], 'plaster', seg=10, density=.5); L.light((45.55, y, z), (.06,), 9, TUNG, MIR, 'point'); L.emit((45.615, y - .05, z - .05), (0, 0, .1), (0, .1, 0), 'plain', MIR, 3.0, TUNG)
    for x, z in ((37, 23), (37, 27), (41.5, 23), (41.5, 27)): glow_globe(L, (x, 3.45, z), .17, MIR, TUNG, 2.6); L.lathe((x, 3.60, z), [(.075, 0), (.085, .02), (.05, .05), (.012, .07), (.012, .80)], 'brass', seg=12); L.light((x, 3.2, z), (.16,), 64, TUNG, MIR, 'point')
    L.mark('wardrobe', (40.0, 1.6, 29.80), math.pi, w=3.4, h=1.9); L.emit((44.4, 3.7, 29.83), (-2.6, 0, 0), (0, .32, 0), 'sign_mirror', MIR, 1.5); L.box((36.2, 0, 20.4), (39.4, .44, 21.0), 'velour', 'fabric', bevel=.06); pr('calathea_solo', (35.0, .35, 29.1), 0, 1.7); pr('planter_box_01', (35.0, 0, 29.1), 0)
    # ------------- lounge  x 2..12, z 20..30
    pr('Sofa_01', (4.0, 0, 21.2), 0); pr('Sofa_01', (7.6, 0, 24.0), -math.pi / 2); pr('mid_century_lounge_chair', (6.7, 0, 21.8), -.7); pr('coffee_table_round_01', (4.9, 0, 23.4), 0); pr('bananas', (4.8, .45, 23.3), .5, 1.3); L.mark('egg', (4.8, .55, 23.3), 0, id='bananas'); pr('ClassicConsole_01', (8.6, 0, 29.4), math.pi); LX.television(L, (8.4, .948, 29.4), math.pi, LNG, (.7, .9, 1), 1.0, 5); pr('boombox', (9.05, .86, 29.4), math.pi - .2, .7); L.mark('radio', (9.05, 1.0, 29.3), math.pi)
    pr('hanging_industrial_lamp', (4.9, 3.05, 23.4), 0); L.tube([(4.9, 2.36, 23.4), (4.9, 3.9, 23.4)], .008, 'steel_dark', None, seg=5); glow_globe(L, (4.9, 1.80, 23.4), .07, LNG, TUNG, 4); L.light((4.9, 1.64, 23.4), (.12,), 85, TUNG, LNG, 'point'); pr('hanging_industrial_lamp', (8.4, 3.05, 27), 0); L.tube([(8.4, 2.36, 27), (8.4, 3.9, 27)], .008, 'steel_dark', None, seg=5); glow_globe(L, (8.4, 1.80, 27), .07, LNG, TUNG, 4); L.light((8.4, 1.64, 27), (.12,), 85, TUNG, LNG, 'point'); L.lathe((2.9, 0, 28.9), [(.42, 0), (.48, .06), (.42, .5), (.5, .62), (.44, .62), (.4, .5)], 'concrete', seg=22, surf='concrete'); L.disc((2.9, .52, 28.9), (0, 1, 0), .42, 'moss', 16); pr('pachira_aquatica_01', (2.9, .5, 28.9), 1, 1.0); pr('vintage_suitcase', (6.4, 0, 20.7), .2)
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
    pr('sofa_02', (17.2, 0, 34.8), math.pi / 2); pr('wall_clock', (29.05, 2.75, 37.84), math.pi); L.lathe((28.9, 0, 37.1), [(.42, 0), (.48, .06), (.42, .5), (.5, .62), (.44, .62), (.4, .5)], 'concrete', seg=22, surf='concrete'); L.disc((28.9, .52, 37.1), (0, 1, 0), .42, 'moss', 16); pr('pachira_aquatica_01', (28.9, .5, 37.1), 2, 1.0); pr('korean_public_payphone_01', (29.6, 0, 32.2), -math.pi / 2)
    L.box((16.42, 1.0, 37.72), (19.66, 2.45, 37.84), 'steel_dark', 'metal', bevel=.03); L.mark('welcome', (18.04, 1.725, 37.71), math.pi, w=3.2, h=1.3)
    # ------------- atrium dressing
    L.box((18.3, .75, 29.56), (27.7, 3.45, 29.84), 'steel_dark', 'metal', bevel=.03) if False else None
    for sx, xw, a in ((1, 12.16, math.pi / 2),): L.box((xw, .85, 14.2 + 4.2), (xw + .12, 3.25, 18.4 + 3.3 - .0), 'steel_dark', 'metal', bevel=.03) if False else None
    L.box((12.15, .75, 17.95 + .1), (12.28, 3.35, 21.95), 'steel_dark', 'metal', bevel=.03); L.mark('leaderboard', (12.29, 2.05, 20.0), math.pi / 2, w=3.7, h=2.42)
    L.box((33.72, .75, 18.35), (33.85, 3.35, 21.65), 'steel_dark', 'metal', bevel=.03); L.mark('party', (33.71, 2.05, 20.0), -math.pi / 2, w=3.1, h=2.42)
    for x, z in ((17.4, 13.6), (28.6, 13.6), (17.4, 26.4), (28.6, 26.4)): HB.paper(L, (x, 7.7, z), .55, ATR, HB.PAPER[int(x + z) % 6], 190, 2.6)
    for x, d in ((12.9, -1), (33.1, 1)):      # light on the painted forest
        for z in (12.5, 16.25, 20.0, 23.75, 27.5): L.light((x, 4.75, z), (.3, 1.6), 150, (1.0, .88, .74), ATR, dir=(d * .35, 1, 0))
    for x in (15.2, 30.8): L.light((x, 9.4, 28.9), (1.2, .4), 90, (1.0, .84, .66), ATR, dir=(0, -.2, 1))
    for x, z in ((13.4, 11.3), (13.3, 28.9), (32.6, 28.8)): L.lathe((x, 0, z), [(.42, 0), (.48, .06), (.42, .5), (.5, .62), (.44, .62), (.4, .5)], 'concrete', seg=22, surf='concrete'); L.disc((x, .52, z), (0, 1, 0), .42, 'moss', 16); pr('pachira_aquatica_01', (x, .5, z), x, 1.05)
    for x, z in ((12.9, 15.6), (12.9, 24.4), (33.1, 24.6), (33.1, 13.4 + 9.2)): L.light((x, 4.1 - .28, z), (.3, .3), 26, TUNG, ATR)
    for z in (12.4, 16.2, 20.0, 23.8, 27.4):
        for x in (13.2, 32.8): L.lathe((x, 3.80, z), [(.10, 0), (.14, .03), (.14, .17)], 'brass', seg=14); L.emit((x - .08, 3.797, z - .08), (.16, 0, 0), (0, 0, .16), 'plain', ATR, 3, TUNG); L.light((x, 3.78, z), (.16, .16), 24, TUNG, ATR)
    for a in range(9):   # lanterns in the branches
        q = a * 2.4; r = 1.7 + (a % 3) * 1.0; y = 3.4 + a * .55; x, z = cx + math.cos(q) * r, cz + math.sin(q) * r; pr('lantern_far', (x, y, z), q, 1.5); L.tube([(x, y + .45, z), (x, y + 1.5, z)], .006, 'steel_dark', None, seg=4); L.light((x, y + .16, z), (.06,), 13, AMB, ATR, 'point'); L.emit((x - .03, y + .08, z), (.06, 0, 0), (0, .12, 0), 'plain', ATR, 4, AMB); L.emit((x + .03, y + .08, z), (-.06, 0, 0), (0, .12, 0), 'plain', ATR, 4, AMB)
    # ------------- finishing touches: things to look at on every wall
    for x0, z0, x1, z1, h in ((34, 22, 34, 28, 4.4), (34, 12, 34, 18, 3.9), (12, 22, 12, 28, 3.9), (12, 12, 12, 18, 7.5), (14, 10, 32, 10, 6.2)):    # lintels, so no sky shows between a ceiling and the gallery floor
        n = A(.17, 0, 0) if x0 == x1 else A(0, 0, .17); lo, hi = A(x0, min(h, 4.3) - .52, z0) - n, A(x1, max(h, 4.42), z1) + n
        if h > 4.5: lo[1], hi[1] = 3.94, 4.42
        L.box(lo, hi, 'paint_brown', 'wood', bevel=.02, skip='y+'); L.box(A(lo[0], lo[1] + .05, lo[2]) - n * .08, A(hi[0], lo[1] + .09, hi[2]) + n * .08, 'brass', None, density=.6)
    for r0, r1, m in ((4.05, 4.12, 'brass'), (4.12, 4.95, 'terrazzo_dark'), (4.95, 5.02, 'brass'), (6.9, 6.96, 'brass'), (6.96, 7.35, 'terrazzo_red'), (7.35, 7.41, 'brass')): L.disc((cx, .004, cz), (0, 1, 0), r1, m, 64, r0=r0, density=.35)
    for a in range(16):
        q = a * math.pi / 8; d = A(math.cos(q), 0, math.sin(q)); w = A(-d[2], 0, d[0]) * .022; c = A(cx, .004, cz); L.patch('brass', [c + d * 5.02 - w, c + d * 5.02 + w, c + d * 6.9 + w, c + d * 6.9 - w][::-1], [A(0, 1, 0)] * 4, [(0, 0), (1, 0), (1, .1), (0, .1)], [(0, 0), (1, 0), (1, 1), (0, 1)], [0, 1, 2, 0, 2, 3], (.6, .1), ATR)
    def banner(p, n, w=1.5, h=3.7):
        p, u, n = on_wall(L, p, n); a, b = p - u * w / 2 - A(0, h, 0) + n * .10, p + u * w / 2 + n * .115; L.box(np.minimum(a, b), np.maximum(a, b), 'velour', None, density=.6); L.tube([p - u * (w / 2 + .12) + n * .108 + A(0, .02, 0), p + u * (w / 2 + .12) + n * .108 + A(0, .02, 0)], .03, 'brass', None, seg=8, caps=True)
        L.tube([p - u * (w / 2) + n * .108 - A(0, h, 0), p + u * (w / 2) + n * .108 - A(0, h, 0)], .018, 'brass', None, seg=6, caps=True); [L.tube([p + u * s * w * .42, p + u * s * w * .42 + n * .108 + A(0, .02, 0)], .014, 'brass', None, seg=6) for s in (-1, 1)]
        c = p + n * .115 - A(0, h * .42, 0); L.decal(c - u * .5 - A(0, .5, 0), u, A(0, 1, 0), 'ape', zone=ATR, tint=(1.0, .80, .42)); L.light(p + n * .75 + A(0, .3, 0), (.5, .2), 20, TUNG, ATR, dir=tuple(-n * .55 + A(0, -1, 0)))
    # departures: a travel poster for every line, with somewhere to sit
    for z, k, g in ((3.25, 'poster_yellow', (1, .85, .5)), (5.72, 'poster_pipes', (1, .55, .28)), (8.19, 'poster_baths', (.5, .95, 1))): lightbox(L, (12.15, 2.35, z), (1, 0, 0), 1.7, 2.55, k, DEP, 26, g)
    bench(L, 12.5, 4.62, 12.95, 6.82); pr('vintage_suitcase', (12.75, 0, 7.5), 1.2); pr('metal_trash_can', (33.4, 0, 9.55), 0)
    for x in (12.15, 33.85):
        for z in ((4.48, 6.95, 9.4) if x < 20 else (2.5, 9.3)): q = .10 if x < 20 else -.10; L.box((min(x, x + q), 0, z - .09), (max(x, x + q), 6.2, z + .09), 'steel_dark', 'metal', bevel=.012, density=.5)
    # arrivals: pilasters, beams, a directory and places to wait
    for x in (16.3, 29.7): L.box((x - .16, 0, 37.68), (x + .16, 7.0, 37.86), 'woodslat', 'wood', bevel=.015); L.box((x - .175, 1.06, 37.665), (x + .175, 1.12, 37.86), 'brass', 'metal', bevel=.008)
    for z in (34.0,): L.box((16.15, 6.66, z - .12), (29.85, 7.0, z + .12), 'paint_brown', 'wood', skip='y+', bevel=.02, density=.7)
    lightbox(L, (16.15, 2.05, 32.7), (1, 0, 0), 1.6, 1.6, 'directory', ENT, 16); lightbox(L, (29.85, 2.3, 35.6), (-1, 0, 0), 1.1, 1.65, 'poster_map', ENT, 12, (1, .93, .82)); lightbox(L, (29.85, 2.45, 33.95), (-1, 0, 0), 1.4, 2.1, 'poster_harvest', ENT, 22, (.86, 1, .70)); bench(L, 29.2, 34.6, 29.65, 36.6); pr('vintage_suitcase', (29.3, 0, 33.9), 1.5); pr('painted_wooden_bench', (27.2, 0, 37.35), math.pi, .9)
    hang(L, 'art_canopy', (27.6, 2.35, 37.84), math.pi, 1.5); L.lathe((17.0, 0, 31.0), [(.42, 0), (.48, .06), (.42, .5), (.5, .62), (.44, .62), (.4, .5)], 'concrete', seg=22, surf='concrete'); L.disc((17.0, .52, 31.0), (0, 1, 0), .42, 'moss', 16); pr('pachira_aquatica_01', (17.0, .5, 31.0), 1.2, 1.0)
    # mirror hall: a dais to pose on, a dressing corner, pictures
    L.lathe((42.4, 0, 25.0), [(1.75, 0), (1.75, .10), (1.70, .13), (1.55, .13)], 'paint_brown', seg=40, surf='wood', density=.8); L.disc((42.4, .131, 25.0), (0, 1, 0), 1.56, 'velour', 40, 'fabric', density=.8); L.lathe((42.4, 0, 25.0), [(1.77, .04), (1.77, .07), (1.74, .07)], 'brass', seg=40)
    pr('vintage_cabinet_01', (44.0, 0, 20.55), 0, .95); pr('chinese_screen_panels', (36.4, 0, 29.0), 2.7, 1.15); pr('Ottoman_01', (37.6, 0, 28.6), .5, .8); pr('Ottoman_01', (37.9, 0, 21.9), 1.3, .8); hang(L, 'art_guest', (36.0, 2.35, 20.17), 0, 1.4); hang(L, 'art_doorway', (37.6, 2.3, 20.17), 0, 1.7); hang(L, 'art_founder', (39.1, 2.4, 20.17), 0, 1.2); pr('brass_vase_01', (35.0, 0, 20.7), .3, 1.1); hang(L, 'art_canopy', (43.4, 2.2, 29.84), math.pi, 1.3)
    # lounge: rug, books, stools by the coffee cart
    L.box((3.3, 0, 22.1), (6.7, .016, 24.9), 'velour', 'carpet', skip='y-', bevel=.006); L.box((3.42, .016, 22.22), (6.58, .0175, 24.78), 'screen', None, skip='y-,x-,x+,z-,z+')
    pr('wooden_bookshelf_worn', (2.48, 0, 27.0), math.pi / 2, .9);  hang(L, 'art_guest', (2.17, 2.05, 22.1), math.pi / 2, 1.3); hang(L, 'art_bananas', (10.2, 2.25, 20.17), 0, 2.0); pr('Ottoman_01', (4.1, 0, 25.9), .9, .75)
    # ------------- the room that should not be here
    troffer(L, 39, 35, 2.4, False, 30, (1, .9, .62)); pr('SchoolChair_01', (39, 0, 35.6), math.pi); LX.television(L, (39, .0, 37.2), math.pi, SEC, (.8, .9, 1), 1.0, 4); L.mark('egg', (39, .4, 37.0), 0, id='tv'); L.light((33.6, 1.15, 33), (.15, .1), 3, AMB, VNT)
    W = Walls(L, ('wallpaper',), 2); W.decal('t_banana', 1.6, .4, 1.4, (SEC,)); W.decal('ape', .6, .6, 1.2, (SEC,)); W.decal('t_real', 1.8, .45, 1.6, (SEC,))
    V = Walls(L, ('concrete',), 6)
    for c, w, zs in (('ape', .8, (DEP, GYM)), ('ape', .6, (GYM,)), ('t_count', 2.8, (DEP, GYM)), ('poster0', .7, (DEP,)), ('poster1', .7, (DEP,)), ('arrow', .5, (GYM,)), ('tally', .8, (GYM,))): V.decal(c, w, w if not c.startswith('t_') else w / 4, 1.5, zs)
    for _ in range(26): i, j = rng.integers(6, 17), rng.integers(1, 15); floor_decal(L, i * 2 + 1, j * 2 + 1, rng.uniform(.7, 1.4), str(rng.choice(['stain0', 'stain2', 'ring', 'puddle'])), 0, 0, rng.uniform(.15, .4))
    for k in (2, 3, 1, 4, 8, 9, 7, 10, 0, 5, 6, 11): L.mark('spawn', (18.0 + (k % 6) * 2.0, 0, 32.4 + (k // 6) * 2.4), math.atan2(-(23 - (18.0 + (k % 6) * 2.0)), 32.4 + (k // 6) * 2.4 - 25.5))
    CV.market(L); CV.mine(L); LX.den(L, DEN, DEP); LX.finish(L, ATR, SHP, MIR, LNG, GYM, DEP, ENT); LX.tidy(L)
    for p in ((23, 9.0, 20.3), (13.0, 4.35, 28.8), (3.6, 4.25, 13.2), (32.8, 4.35, 11)): L.mark('orb', p)
    LITE = dict(calathea_orbifolia_01=1200, pachira_aquatica_01=2600, fern_far=420, fern_02=900, potted_plant_04=1000, calathea_solo=900, lantern_far=420, metal_jerrycan=420, planter_box_01=360, brass_vase_01=460, rock_07=360, rock_09=360, vintage_suitcase=760,
        vintage_flashlight=600, wicker_basket_01=420, vintage_oil_lamp=700, bananas=420, concrete_cat_statue=600, coffee_table_round_01=420, binoculars=700, rubber_duck_toy=600, Megaphone_01=700, CoffeeCart_01=2600, bar_chair_round_01=800, CashRegister_01=1200, mid_century_lounge_chair=1300, garden_gnome=1300, wooden_bookshelf_worn=1000, outdoor_table_chair_set_01=1100)
    for p in L.props: p['name'] = PR.lite(p['name'], LITE[p['name']]) if p['name'] in LITE else p['name']      # the big halls show most of it at once
    return L, P, Z, dict(title='The Canopy', materials=mats_for(L), sky=(0, 0, 0), ground_markers=('spawn',), probe_y=[.6, 2.4, 5.2, 8.6], spp=32)
if __name__ == '__main__':
    L, P, Z, meta = make(); Builder(L, P, Z, None, meta).run()
