"""The Den, where you choose to be the monster, and the finishing of the lobby around it."""
from dress import *
from place import television, tidy, stock
RED = (1.0, .10, .04); EMBER = (1.0, .42, .13); CANDLE = (1.0, .62, .25); TUNG = (1.0, .76, .48); COLD = (.62, .80, 1.0)
MATS.update(brick_dark=dict(tex='brick', tint=(.40, .31, .30)), concrete_wet=dict(tex='concrete_floor', tint=(.62, .54, .52), rough=-.42), gum=dict(tex='plaster', tint=(.50, .055, .045), rough=-.50), flesh=dict(tex='bark', tint=(.80, .13, .10), rough=-.40), bone=dict(tex='plaster', tint=(1.0, .90, .70), rough=-.34),
    terrazzo_fine=dict(tex='terrazzo', tint=(.52, .47, .43), rough=-.46), line_orange=dict(tex='plaster', tint=(.95, .34, .08), rough=-.45), line_aqua=dict(tex='plaster', tint=(.20, .74, .78), rough=-.45), line_red=dict(tex='plaster', tint=(.74, .05, .04), rough=-.45), line_yellow=dict(tex='plaster', tint=(.98, .72, .16), rough=-.45))
UVS.update(brick_dark=2.0, concrete_wet=3.2, gum=.9, flesh=1.1, bone=1.1, terrazzo_fine=2.0, line_orange=1.2, line_aqua=1.2, line_red=1.2, line_yellow=1.2)
DEN = dict(name='The Den', h=4.6, wall='brick_dark', wsurf='concrete', floor='concrete_wet', fsurf='wet', ceil='flesh', trim='steel_dark', base=None, casing=False, fog=.024, fogColor=(.17, .025, .015), ambience='den', reverb='room')

def curve(pts, n=6):
    """A smooth line through the points."""
    p = [A(*q) for q in pts]; out = []
    for i in range(len(p) - 1):
        a, b, c, d = p[max(i - 1, 0)], p[i], p[i + 1], p[min(i + 2, len(p) - 1)]
        for t in np.linspace(0, 1, n + 1)[:-1]: out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [p[-1]]
def fang(L, base, way, l, r, hook=(0, 0, 0), mat='bone', surf=None, seg=9):
    b, w = A(*base), norm(way); q = curve([b - w * r * .8, b + w * l * .4 + A(*hook) * l * .10, b + w * l * .8 + A(*hook) * l * .34, b + w * l + A(*hook) * l * .62], 4 if l > .5 else 2); t = np.linspace(0, 1, len(q)); L.tube(q, r, mat, surf, seg=seg, radii=list(r * np.maximum(1 - t ** 1.6, .02)), cseg=5)
def flame(L, p, h, zone, strength=5):
    for a in (0, math.pi / 2):
        u = A(math.cos(a), 0, math.sin(a)) * h * .30
        for s in (1, -1): L.emissive.append(dict(P=[A(*p) + A(0, h * .28, 0) - u * s, A(*p), A(*p) + A(0, h * .28, 0) + u * s, A(*p) + A(0, h, 0)], N=np.cross(u * s, A(0, 1, 0)) / (h * .30), tex='plain', zone=zone, strength=strength, color=CANDLE))
def candles(L, x, y, z, zone, n, seed, spread=.20, power=7):
    """A huddle of candles that have been burning for a while."""
    r = np.random.default_rng(seed); done = []
    for _ in range(n * 6):
        if len(done) >= n: break
        a, d = r.random() * 6.283, spread * r.random() ** .6; p = (x + math.cos(a) * d, z + math.sin(a) * d); w = r.uniform(.020, .034); h = r.uniform(.05, .17)
        if any(math.hypot(p[0] - q[0], p[1] - q[1]) < w + q[2] + .006 for q in done): continue
        done.append((*p, w)); L.lathe((p[0], y, p[1]), [(w * 1.7, 0), (w * 1.45, .008), (w, .014), (w, h - .006), (w * .82, h), (w * .3, h - .008)], 'bone', seg=9, density=.4); flame(L, (p[0], y + h - .002, p[1]), .052, zone)
    L.light((x, y + .30, z), (.06,), power, CANDLE, zone, 'point')
def bone(L, a, b, r=.024):
    a, b = A(*a), A(*b); d = norm(b - a); s = norm(np.cross(d, A(.2, 1, .1))); L.tube([a, a + (b - a) * .25, a + (b - a) * .75, b], r, 'bone', None, seg=7, radii=[r, r * .72, r * .72, r])
    for e, w in ((a, -d), (b, d)):
        for k in (-1, 1): L.tube([e + s * k * r * .7 - w * r * .4, e + s * k * r * 1.0 + w * r * .9], r, 'bone', None, seg=7, radii=[r * .8, r * .72], caps=True)
def chain(L, x, z, y0, y1, r=.034, mat='steel_dark'):
    n = int((y1 - y0) / (r * 2.6))
    for i in range(n):
        c = A(x, y1 - (i + .5) * (y1 - y0) / n, z); u = A(1, 0, 0) if i % 2 else A(0, 0, 1); L.tube([c + u * math.cos(q) * r * .62 + A(0, math.sin(q) * r * 1.65, 0) for q in np.linspace(0, 2 * math.pi, 8)], r * .22, mat, None, seg=5)

def maw(L, DEP, zone):
    """The way in: a mouth, four metres wide, in the east wall of Departures."""
    X, c = 33.80, 6.0; L.box((33.85, 3.55, 3.84), (34.15, 6.2, 8.16), 'concrete', 'concrete', density=1)
    for x, r, k in ((X - .02, .30, 1.0), (34.02, .25, .965), (34.26, .20, .95)):
        q = curve([(x, -.1, c - 2.06 * k), (x, 1.2, c - 2.10 * k), (x, 2.45, c - 1.92 * k), (x, 3.28, c - 1.22 * k), (x, 3.62, c), (x, 3.28, c + 1.22 * k), (x, 2.45, c + 1.92 * k), (x, 1.2, c + 2.10 * k), (x, -.1, c + 2.06 * k)], 7); L.tube(q, r, 'gum', 'fabric', seg=13, radii=[r * (1 + .13 * math.sin(i * 1.7) + .07 * math.sin(i * 4.1 + r * 9)) for i in range(len(q))], cseg=7, density=.8)
    for s in (-1, 1):
        at = lambda y, d: (X - .10, y, c + s * d)
        fang(L, at(3.02, 1.33), (-.10, -1, -s * .10), 1.10, .135, (.0, 0, -s * .5), surf='climb', seg=12); fang(L, at(3.32, .95), (-.12, -1, 0), .46, .075); fang(L, at(3.42, .62), (-.12, -1, 0), .56, .082, (0, 0, s * .3)); fang(L, at(3.47, .24), (-.12, -1, 0), .42, .070)
        fang(L, at(2.55, 1.66), (-.10, -.75, -s), .42, .075, (0, -.4, 0)); fang(L, at(1.95, 1.80), (-.10, -.35, -s), .34, .066); fang(L, at(1.45, 1.86), (-.10, .10, -s), .30, .060)
        fang(L, at(.0, 1.52), (-.08, 1, -s * .12), .86, .115, (0, 0, s * .4), surf='climb', seg=12); fang(L, at(.0, 1.20), (-.10, 1, 0), .36, .066); fang(L, at(.0, .98), (-.10, 1, 0), .24, .052); fang(L, at(.86, 1.86), (-.10, .4, -s), .30, .060)
        # an eye under a heavy brow
        e = lambda y, d, o=0: A(X - .06 - o, y, c + s * d); P = [e(4.74, 1.72), e(4.34, 1.10), e(4.33, .52), e(4.70, 1.02)]; P = P if s < 0 else [P[2], P[1], P[0], P[3]]; L.emissive.append(dict(P=P, N=A(-1, 0, 0), tex='plain', zone=DEP, strength=3.4, color=EMBER)); L.tube([e(4.78, 1.04, .012), e(4.56, 1.03, .02), e(4.30, 1.02, .012)], .05, 'rubber', None, seg=6, radii=[.012, .052, .012])
        q = curve([e(5.02, 2.06), e(5.03, 1.60), e(4.80, .98), e(4.46, .36), e(4.30, .12)], 6); L.tube(q, .19, 'gum', None, seg=11, radii=[.19 * (.45 + .6 * math.sin(math.pi * (.12 + .80 * i / (len(q) - 1)))) for i in range(len(q))]); q = curve([e(4.52, 1.98), e(4.16, 1.40), e(4.10, .70), e(4.26, .20)], 6); L.tube(q, .10, 'gum', None, seg=9)
        L.light((33.3, 4.5, c + s * 1.1), (.10,), 9, EMBER, DEP, 'point')
        for y, d, w, a in ((2.0, 2.95, 1.0, 0), (3.4, 2.75, .8, 0), (1.05, 3.35, .7, 0)): L.decal((33.849, y - w / 2, c + s * d - w / 2), (0, 0, w), (0, w, 0), 'claw', zone=DEP, tint=(.5, .4, .4))
    L.box((33.60, 5.24, c - 1.86), (33.85, 5.94, c + 1.86), 'steel_dark', 'metal', bevel=.02); L.emit((33.592, 5.30, c - 1.74), (0, 0, 3.48), (0, .58, 0), 'sign_monster', DEP, 2.2); L.light((33.2, 5.5, c), (.3, 3.4), 40, RED, DEP, dir=(-1, -.55, 0)); L.light((31.4, 5.2, c), (.5, 2.4), 60, (1, .30, .16), DEP, dir=(1, -.9, 0)); L.light((32.3, .35, c), (.4, 3.0), 30, RED, DEP, dir=(1, .55, 0))

def den(L, Z, DEP):
    """x 34..46, z 2..10: inside something. Ribs, a spine, four promises on the wall and the thing itself."""
    maw(L, DEP, Z); H = 4.6; c = 6.0
    for i in range(25):
        x = 34.75 + i * .435; L.tube([(x - .15, H - .20, c), (x + .15, H - .20, c)], .17, 'bone', None, seg=9, radii=[.185, .185], caps=True, density=.7); fang(L, (x, H - .34, c), (.35, -1, 0), .26, .062, seg=6)
        for s in (-1, 1): fang(L, (x, H - .19, c + s * .12), (.25, .18, s), .36, .055, seg=6)
    for x in (35.35, 37.70, 40.0, 42.30, 44.65):
        for s in (-1, 1):
            q = curve([(x, H - .18, c + s * .10), (x + .05, H - .13, c + s * 1.5), (x + .12, H - .55, c + s * 2.95), (x + .18, 3.15, c + s * 3.58), (x + .22, 2.0, c + s * 3.66), (x + .20, .95, c + s * 3.52), (x + .10, .16, c + s * 3.10)] if not (x == 40.0 and s < 0) else [(x, H - .18, c + s * .10), (x + .05, H - .13, c + s * 1.5), (x + .12, H - .55, c + s * 2.95), (x + .14, 3.45, c + s * 3.44), (x + .14, 3.12, c + s * 3.50)], 6)
            t = np.linspace(0, 1, len(q)); L.tube(q, .13, 'bone', 'climb', seg=10, radii=list(.13 * (.78 + .5 * np.sin(np.pi * np.minimum(t * 1.15, 1)) - .62 * t ** 5)), cseg=6, density=.8); L.tube([A(*q[0]) + A(0, .05, 0), A(*q[2])], .19, 'flesh', None, seg=9, radii=[.20, .14])
    for k, x in enumerate((36.52, 38.85, 41.15, 43.48)): lightbox(L, (x, 1.80, 9.85), (0, 0, -1), 1.26, 1.92, f'hunt{k + 1}', Z, 20, (1, .42, .28), 'steel_dark')
    # where you choose, and the horns around it
    L.box((38.12, .62, 2.15), (41.88, 2.94, 2.27), 'steel_dark', 'metal', bevel=.03); L.mark('hunt', (40.0, 1.78, 2.28), 0, w=3.5, h=2.02)
    for s in (-1, 1):
        for y, l, w in ((2.86, .72, .10), (2.42, .46, .075), (1.10, .42, .070), (.70, .60, .09)): fang(L, (40 + s * 1.84, y, 2.24), (s, .35 if y > 1.8 else -.25, .22), l, w, (-s * .3, .9 if y > 1.8 else -.5, .1), seg=9)
    # its place at the end of the room
    L.lathe((44.15, 0, c), [(1.62, 0), (1.62, .09), (1.50, .14), (1.44, .40), (1.52, .46), (1.52, .54), (1.44, .56)], 'concrete_dark', seg=36, surf='concrete'); L.disc((44.15, .56, c), (0, 1, 0), 1.45, 'flesh', 36, 'fabric'); L.lathe((44.15, 0, c), [(1.635, .03), (1.635, .06), (1.60, .06)], 'brass', seg=36); L.mark('den', (40, 0, c), 0); L.mark('watcher', (44.15, .56, c), -math.pi / 2)
    for a in np.arange(0, 6.28, math.pi / 7): L.light((44.15 + math.cos(a) * 1.75, .06, c + math.sin(a) * 1.75), (.2, .08), 1.6, RED, Z, dir=(math.cos(a) * .4, -1, math.sin(a) * .4))
    r = np.random.default_rng(5)
    for _ in range(15): a = r.uniform(1.7, 4.6); d = r.uniform(1.75, 2.45); p = A(44.15 + math.cos(a) * d, .028, c + math.sin(a) * d); q = r.uniform(0, 6.28); l = r.uniform(.12, .30); bone(L, p - A(math.cos(q), 0, math.sin(q)) * l / 2, p + A(math.cos(q), 0, math.sin(q)) * l / 2 + A(0, r.uniform(0, .02), 0), r.uniform(.016, .026))
    for x, z, y in ((36.3, 3.5, 2.5), (43.2, 3.3, 2.15), (36.6, 8.4, 2.3), (41.0, 8.5, 2.7), (42.9, 8.7, 2.0)):
        chain(L, x, z, y, H); fang(L, (x, y + .03, z), (.05, -1, 0), .05, .012, mat='steel_dark'); L.tube([(x + math.cos(q) * .07 - .07 * 0, y - .10 + math.sin(q) * .07, z) for q in np.linspace(math.pi * .5, math.pi * 2.1, 9)], .012, 'steel_dark', None, seg=6)
    L.box((34.9, .0, 5.82), (42.4, .010, 6.18), 'grate', 'metal', skip='y-', density=.7); [L.box((34.88, 0, z - .02), (42.42, .014, z + .02), 'steel_dark', 'metal', skip='y-', bevel=.004, density=.4) for z in (5.80, 6.20)]
    for x, z, n, k in ((42.55, 4.2, 9, 1), (42.5, 7.8, 10, 2), (37.0, 2.75, 6, 3), (44.9, 8.9, 7, 4), (35.0, 9.1, 6, 5), (44.7, 2.9, 7, 6)): candles(L, x, 0, z, Z, n, k)
    for x, pw in ((36.4, 95), (39.9, 110), (42.4, 60)): L.light((x, 3.75, c), (.25,), pw, (1.0, .20, .10), Z, 'point')
    L.light((40, 3.9, 3.6), (2.8, .2), 26, (1, .62, .46), Z, dir=(0, -.9, -.6)); L.light((40, 3.7, 8.9), (6.5, .15), 30, (1, .5, .34), Z, dir=(0, -1, .35))
    L.light((41.4, 4.1, 5.0), (.12,), 230, (1, .74, .52), Z, 'spot', dir=(.62, -.62, .24), angle=.95); L.light((45.6, 1.0, c), (.3, 1.8), 34, RED, Z, dir=(-1, .5, 0))
    for y, z, n in ((2.35, 3.05, 1), (2.35, 8.95, 1)): L.prop('industrial_caged_sconce', (34.16, y, z), math.pi / 2); L.light((34.45, y, z), (.07,), 16, RED, Z, 'point')
    W = Walls(L, ('brick_dark',), 12)
    for cell, w, k in (('claw', .8, 5), ('hand0', .26, 6), ('hand1', .26, 6), ('drip0', .6, 4), ('eye', .5, 2), ('tally', .7, 2)):
        for _ in range(k): W.decal(cell, w, w, None if cell in ('claw', 'drip0') else W.rng.uniform(.6, 1.9), (Z,), tint=OLD if cell != 'claw' else (.5, .4, .4), clear=.12)
    dragged(L, (30.6, 6.9), (42.2, 6.35), 0, 9)

def line(L, pts, mat, w=.15, y=.0045):
    """A coloured line let into the floor, to follow to a door."""
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]): h = w / 2; a, b = min(x0, x1) - h, max(x0, x1) + h; c, d = min(z0, z1) - h, max(z0, z1) + h; L.quad((a, y, d), (b - a, 0, 0), (0, 0, c - d), mat, None, density=.6)
def curtain(L, a, b, h, y=0.0, mat='velour', deep=.075):
    a, b = A(*a), A(*b); l = np.linalg.norm(b - a); n = max(3, int(l / .115))
    for i in range(n): p = a + (b - a) * (i + .5) / n; k = .8 + .35 * math.sin(i * 2.3); L.tube([p + A(0, y, 0), p + A(0, y + h * .5, 0), p + A(0, y + h, 0)], deep, mat, None, seg=8, radii=[deep * k * 1.05, deep * k * .92, deep * k * .8], density=.6)

def finish(L, ATR, SHP, MIR, LNG, GYM, DEP, ENT):
    """What turns the rooms into a place: things to follow, places to sit, the dead remembered and the lights chosen."""
    pr = L.prop; q = lambda x0, z0, x1, z1, m, y=.0040: L.quad((x0, y, z1), (x1 - x0, 0, 0), (0, 0, z0 - z1), m, None, density=.7)
    # ---- the floor: a dark border with brass edges, and four lines that lead from the tree to the four doors
    for x0, z0, x1, z1 in ((15.14, 10.4, 15.56, 27.34), (30.44, 10.4, 30.86, 27.34), (15.56, 26.92, 21.45, 27.34), (24.55, 26.92, 30.44, 27.34)): q(x0, z0, x1, z1, 'terrazzo_dark', .0030)
    for x in (15.12, 15.56, 30.44, 30.86): q(x - .014, 10.4, x + .014, 27.34, 'brass')
    line(L, [(22.67, 12.5), (22.67, 11.3), (16.0, 11.3), (16.0, 4.5)], 'line_yellow'); line(L, [(22.89, 12.5), (22.89, 9.24)], 'line_orange'); line(L, [(23.0, 5.36), (23.0, 4.5)], 'line_orange'); line(L, [(23.11, 12.5), (23.11, 11.0), (30.0, 11.0), (30.0, 4.5)], 'line_aqua'); line(L, [(23.33, 12.5), (23.33, 11.3), (31.6, 11.3), (31.6, 6.0), (33.3, 6.0)], 'line_red')
    # ---- a carpet from Arrivals to the tree
    L.box((21.72, 0, 27.5), (24.28, .014, 38.2), 'velour', 'carpet', skip='y-', bevel=.005); [L.box((x - .03, 0, 27.5), (x + .03, .017, 38.2), 'brass', 'metal', skip='y-', bevel=.004, density=.5) for x in (21.72, 24.28)]
    for s in (-1, 1):
        x = 23 + s * 1.62
        for z in (27.95, 30.05): L.lathe((x, 0, z), [(.17, 0), (.17, .018), (.12, .035), (.030, .05), (.026, .06), (.026, .80), (.045, .82), (.052, .87), (.030, .92), (0, .93)], 'brass', seg=16, surf='metal', density=.6)
        L.tube(curve([(x, .80, 27.98), (x, .62, 28.45), (x, .56, 29.0), (x, .62, 29.55), (x, .80, 30.02)], 5), .024, 'velour', None, seg=8)
    # ---- a wall of old sets, by the way to Departures
    b = PR_box('Television_01'); w, h, d = b[1] - b[0]; rr = np.random.default_rng(4); L.box((33.05, 0, 10.32), (33.84, .30, 11.86), 'woodslat', 'wood', bevel=.02); y = .30; k = 0
    for row, n in enumerate((3, 3, 2, 1)):
        for i in range(n): z = 11.09 + (i - (n - 1) / 2) * (w + .012) + (0 if row < 2 else .10); a = -math.pi / 2 + rr.uniform(-.06, .06); on = k not in (4, 6); television(L, (33.42, y - b[0][1], z), a, ATR, ((.7, .85, 1), (1, .35, .25), (.75, .95, .8))[k % 3 if k in (1, 5, 7) else 0], .95, 5 if on else 0, lit=on); L.props[-1]['fixed'] = True; k += 1
        y += h + .002
    for z, y1 in ((10.45, 1.2), (11.7, .9), (11.2, 1.7)): L.tube(curve([(33.80, y1, z), (33.84, y1 * .5, z + .08), (33.72, .02, z + .15), (33.2, .012, z + .5 * (1 if z < 11 else -1))], 5), .011, 'rubber', None, seg=6)
    # ---- the ones who did not come back: candles and pictures at the foot of the tree
    cx, cz = 23, 20; seat = lambda a, r=2.47: (cx + math.cos(a) * r, .64, cz + math.sin(a) * r)
    for i, (a, n) in enumerate(((1.20, 7), (1.46, 5), (1.72, 8), (1.98, 6), (3.6, 6), (4.9, 7), (5.9, 6), (.35, 5))): x, y, z = seat(a); candles(L, x, y, z, ATR, n, 30 + i, .16, 5)
    for a, n in ((1.33, 'print_guest'), (1.59, 'print_canopy'), (1.85, 'print_hallway'), (4.7, 'print_guest'), (5.7, 'print_canopy')):
        x, y, z = seat(a, 2.38); yaw = math.pi / 2 - a; b = PR_box(n); L.prop(n, (x, y - b[0][1] * .62, z), 0, R=roty(yaw) @ rotx(-.30) * .62); L.props[-1]['fixed'] = True
    # ---- green along the galleries, warm light under their edges
    b = PR_box('planter_box_01')
    for x, z, a in ((13.95, 12.4, math.pi / 2), (13.95, 19.4, math.pi / 2), (13.95, 25.6, math.pi / 2), (32.05, 12.4, math.pi / 2), (32.05, 19.4, math.pi / 2), (32.05, 26.4, math.pi / 2), (18.6, 28.05, 0), (27.4, 28.05, 0)): pr('planter_box_01', (x, 4.3 - b[0][1], z), a); L.props[-1]['fixed'] = True; pr('fern_far', (x, 4.3 + (b[1] - b[0])[1] * .82, z), a + 1, 1.15)
    for x in (14.34, 31.66): L.emit((x - .03, 3.975, 10.4), (.06, 0, 0), (0, 0, 17.0), 'plain', ATR, 1.7, TUNG); L.light((x, 3.95, 18.9), (.08, 16.5), 95, TUNG, ATR)
    L.emit((14.6, 3.975, 27.64), (16.8, 0, 0), (0, 0, .06), 'plain', ATR, 1.7, TUNG); L.light((23, 3.95, 27.67), (16.4, .08), 80, TUNG, ATR)
    for x, z in ((14.6, 17.2), (14.6, 22.8), (31.4, 17.5), (31.4, 22.3)):
        s = 1 if x < 20 else -1; L.lathe((x + s * .62, 0, z), [(.09, 0), (.10, .02), (.10, .10), (.075, .11)], 'steel_dark', seg=12, surf='metal'); L.disc((x + s * .62, .105, z), (0, 1, 0), .078, 'brass', 12); L.light((x + s * .62, .16, z), (.07,), 30, TUNG, ATR, 'spot', dir=(-s * .22, 1, 0), angle=.7); L.emit((x + s * .62 - .05, .112, z + .05), (.10, 0, 0), (0, 0, -.10), 'plain', ATR, 4, TUNG)
    # ---- Departures: steel overhead
    for z in (3.2, 5.4, 7.6, 9.4):
        for y0, y1, w in ((5.98, 6.03, .11), (5.66, 5.71, .11), (5.71, 5.98, .014)): L.box((12.15, y0, z - w), (32.1, y1, z + w), 'steel_dark', None, density=.6)
    L.box((32.1, 5.62, 2.15), (32.36, 6.05, 10.0), 'steel_dark', None, density=.6)
    pipe_run(L, [(12.3, 5.45, 4.4), (31.6, 5.45, 4.4), (31.6, 6.2, 4.4)], .085, 'rust_paint'); pipe_run(L, [(12.3, 5.50, 8.5), (31.75, 5.50, 8.5), (31.75, 6.2, 8.5)], .06, 'metal_grey'); pipe_run(L, [(12.3, 5.42, 8.72), (31.5, 5.42, 8.72), (31.5, 6.2, 8.72)], .045, 'metal_red')
    # ---- the mirror gets a stage: curtains, a pelmet and a light on whoever stands there
    for z0, z1 in ((20.24, 20.78), (29.22, 29.76)): curtain(L, (45.70, 0, z0), (45.70, 0, z1), 4.05)
    L.box((45.50, 3.84, 20.18), (45.85, 4.36, 29.82), 'velour', 'fabric', bevel=.03, density=.7); L.box((45.48, 3.80, 20.16), (45.85, 3.85, 29.84), 'brass', 'metal', bevel=.008); L.emit((45.56, 3.795, 21.6), (.05, 0, 0), (0, 0, 6.8), 'plain', MIR, 2.4, TUNG); L.light((45.4, 3.76, 25), (.10, 6.6), 60, TUNG, MIR, dir=(-.75, -1, 0))
    for z in (23.6, 26.4): L.lathe((41.0, 4.16, z), [(.05, 0), (.075, .02), (.075, .20), (0, .24)], 'steel_dark', seg=10); L.light((41.0, 4.12, z), (.09,), 170, TUNG, MIR, 'spot', dir=(.32, -1, (25 - z) * .16), angle=.7)
    L.box((34.4, 0, 24.1), (40.5, .013, 25.9), 'velour', 'carpet', skip='y-', bevel=.005); [L.box((34.4, 0, z - .025), (40.5, .016, z + .025), 'brass', 'metal', skip='y-', bevel=.004, density=.5) for z in (24.1, 25.9)]
    # ---- the lounge: a fire that has burned down to its embers
    z0, z1 = 22.95, 25.05; L.box((2.15, 0, z0), (2.72, 1.05, z0 + .46), 'brick', 'concrete', bevel=.01); L.box((2.15, 0, z1 - .46), (2.72, 1.05, z1), 'brick', 'concrete', bevel=.01); L.box((2.15, 1.05, z0), (2.72, 3.9, z1), 'brick', 'concrete', bevel=.01, skip='y+'); L.quad((2.17, 0, z1 - .46), (0, 0, z0 - z1 + .92), (0, 1.05, 0), 'rubber', 'concrete')
    L.box((2.10, 1.16, z0 - .10), (2.92, 1.27, z1 + .10), 'woodslat', 'wood', bevel=.02); L.box((2.15, 0, z0 - .12), (3.20, .07, z1 + .12), 'concrete_dark', 'concrete', bevel=.015); [L.tube([(x, .10, 24 - .42), (x, .13, 24 + .42)], .013, 'steel_dark', None, seg=6) for x in (2.36, 2.50, 2.62)]
    for i, (x, y, a) in enumerate(((2.42, .19, .1), (2.56, .20, -.12), (2.47, .31, .28), (2.52, .30, -.35))): d = A(math.sin(a) * .34, 0, math.cos(a) * .34); L.tube([A(x, y, 24) - d, A(x, y + .01, 24), A(x, y, 24) + d], .055, 'bark', None, seg=8, caps=True)
    r = np.random.default_rng(6)
    for _ in range(46): x, z, s = r.uniform(2.28, 2.66), 24 + r.normal() * .26, r.uniform(.018, .05); y = .085 + r.uniform(0, .10); L.emit((x - s, y, z + s), (2 * s, r.uniform(-.01, .02), 0), (0, r.uniform(0, .02), -2 * s), 'plain', LNG, r.uniform(1.2, 4.2), (1, r.uniform(.22, .45), .06))
    L.light((2.62, .34, 24), (.16,), 46, EMBER, LNG, 'point'); L.light((3.0, .45, 24), (.7, .5), 22, EMBER, LNG, dir=(1, .2, 0)); candles(L, 2.52, 1.27, 23.25, LNG, 4, 51, .09, 4); candles(L, 2.52, 1.27, 24.8, LNG, 3, 52, .08, 3); hang(L, 'art_doorway', (2.735, 2.35, 24.0), math.pi / 2, 1.9)
    # ---- the gym: crates with edges, marks and somewhere to fall
    for x, z, h in ((5.2, 10.2, 1.0), (7.4, 11.6, 1.7), (9.2, 9.8, 2.4), (8.6, 14.0, 1.3), (6.4, 15.6, .8), (10.4, 16.8, 2.0)):
        for sx in (-1, 1):
            for sz in (-1, 1): p = A(x + sx * .485, 0, z + sz * .485); L.box(p - A(.045, 0, .045), p + A(.045, h + .012, .045), 'steel_dark', 'metal', bevel=.008, density=.5)
        for y in (.05, h - .035):
            for sz in (-1, 1): L.box((x - .5, y - .04, z + sz * .485 - .035), (x + .5, y + .045, z + sz * .485 + .035), 'steel_dark', 'metal', bevel=.006, density=.5); L.box((x + sz * .485 - .035, y - .04, z - .5), (x + sz * .485 + .035, y + .045, z + .5), 'steel_dark', 'metal', bevel=.006, density=.5)
        s = min(.72, h - .3); L.decal((x - s / 2, h * .5 - s / 2, z + .5005), (s, 0, 0), (0, s, 0), 'ape', zone=GYM, tint=(1, .92, .72), alpha=.85)
    for x0, z0, x1, z1, m in ((2.4, 9.0, 4.6, 11.6, 'metal_blue'), (6.0, 12.6, 8.0, 15.0, 'metal_red'), (8.7, 7.2, 11.4, 9.0, 'metal_blue'), (5.6, 16.6, 8.4, 19.4, 'metal_red')): L.box((x0, 0, z0), (x1, .05, z1), m, 'fabric', skip='y-', bevel=.02, density=.7)
    chain(L, 7.2, 18.0, 2.35, 7.5, .045); L.lathe((7.2, 1.05, 18.0), [(0, 0), (.17, .02), (.205, .08), (.21, .60), (.205, 1.16), (.16, 1.24), (.03, 1.30)], 'velour', seg=18, surf='fabric'); [L.lathe((7.2, 1.05 + y, 18.0), [(.214, 0), (.214, .05), (.208, .05)], 'rubber', seg=18) for y in (.14, 1.02)]
    L.box((2.15, 5.0, 15.4), (2.17, 6.6, 19.6), 'metal_red', None) if False else None
    # ---- Arrivals: faces that nobody has seen again
    W = Walls(L, ('plaster_warm',), 21)
    for k in range(9): W.decal(f'poster{k % 4}', .42, .42, W.rng.uniform(1.42, 2.1), (ENT,), clear=.10)
    floor_decal(L, 23, 33.6, 1.7, 'ape', 0, .0165, .55)
def PR_box(n):
    import props; P = np.asarray(props.load_prop(n)['P']); return np.array([P.min(0), P.max(0)])
