"""Mother's Field: a playground as long as a football pitch, with the sky painted on its walls. Somebody very large stands at the far end."""
from games import *
from outdoor import Ground, tree, scatter, fbm, bars
W_, D_ = 104, 40; WARM = (1.0, .66, .30); DAY = (1.0, .93, .80); H_ = 12.5; LINE, FAR = 17.2, 87.0
MATS.update(sand=dict(tex='sand'), mural_sky=dict(tex='mural_sky'), mural_field=dict(tex='mural_field'), coat=dict(tex='paint_metal', tint=(.10, .22, .52), rough=-.22))
UVS.update(sand=2.4, mural_sky=12.5, mural_field=5.0, coat=1.6)

def block(L, G, x, z, s, yaw, tilt, letter, frame, face='cream', sink=.16):
    """A child's building block, s metres wide, half swallowed by the sand. A letter stands out on every side."""
    R = roty(yaw) @ rotx(tilt); c = A(x, G.y(x, z) + s * (.5 - sink), z); h = s / 2; L.box(c - h, c + h, frame, 'wood', bevel=s * .06, R=R, at=c, density=.8)
    F = dict(A=('.###.', '#...#', '#####', '#...#', '#...#'), P=('####.', '#...#', '####.', '#....', '#....'), E=('#####', '#....', '####.', '#....', '#####'), B=('####.', '#...#', '####.', '#...#', '####.'), O=('.###.', '#...#', '#...#', '#...#', '.###.'), N=('#...#', '##..#', '#.#.#', '#..##', '#...#'))[letter]
    for k in range(4):
        T = R @ roty(k * math.pi / 2); Q = lambda a, b, d, m, bv: (lambda lo, hi: L.box(c + lo, c + hi, m, None, skip='z-', bevel=bv, R=T, at=c, density=.5))(A(a[0], a[1], h), A(b[0], b[1], h + d))
        Q((-h * .74, -h * .74), (h * .74, h * .74), s * .012, face, 0); u = s * .105
        for j, row in enumerate(F):
            i = 0
            while i < 5:
                if row[i] == '#':
                    n = i
                    while n < 5 and row[n] == '#': n += 1
                    Q(((i - 2.5) * u, (1.5 - j) * u), ((n - 2.5) * u, (2.5 - j) * u), s * .032, frame, 0); i = n
                else: i += 1
def soldier(L, x, z, yaw, s=1.0, plinth=.7):
    """A tin soldier, twice as tall as anybody who plays here. It has been painted without a face."""
    R = roty(yaw); at = lambda a, y, b: A(x, 0, z) + R @ A(a * s, 0, b * s) + A(0, plinth + y * s, 0); T = lambda p, prof, m, seg=14, den=.5: L.lathe(p, [(r * s, y * s) for r, y in prof], m, seg=seg, density=den)
    [L.lathe((x, 0, z), q_, 'toy_green', seg=24, surf='wood') for q_ in ([(.80 * s, -.15), (.80 * s, .16)], [(.80 * s, .16), (.70 * s, .20)], [(.70 * s, .20), (.66 * s, plinth - .12)], [(.66 * s, plinth - .12), (.76 * s, plinth - .07)], [(.76 * s, plinth - .07), (.76 * s, plinth)], [(.76 * s, plinth), (0, plinth + .004)])]; plinth += .004
    for k in (-1, 1): q = at(k * .16, 0, 0); T(q, [(.15, 0), (.17, .10), (.13, .22), (.115, .60), (.125, 1.16)], 'gloss_black'); L.box(at(k * .16, .0, .10) - A(.10, .0, .16) * s, at(k * .16, .0, .10) + A(.10, .13, .16) * s, 'gloss_black', None, bevel=.05 * s, R=R, at=at(k * .16, .06, .10), density=.4)
    b = at(0, 0, 0); T(b, [(.10, 1.06), (.34, 1.10), (.345, 1.30), (.285, 1.52), (.33, 1.92), (.30, 2.12), (.13, 2.20)], 'coat', 18, .7); T(b, [(.292, 1.47), (.300, 1.48), (.300, 1.57), (.292, 1.58)], 'cream', 18); T(b, [(.145, 2.17), (.150, 2.19), (.150, 2.27), (.13, 2.28)], 'toy_red', 14)
    T(b, [(.12, 2.24), (.205, 2.33), (.225, 2.47), (.205, 2.62), (.16, 2.68)], 'cream', 18); T(b, [(.205, 2.58), (.232, 2.60), (.232, 2.66), (.215, 2.68), (.250, 3.20), (.245, 3.26), (.20, 3.30), (0, 3.31)], 'gloss_black', 18); T(b, [(.236, 2.66), (.240, 2.67), (.240, 2.71), (.236, 2.72)], 'toy_yellow', 18)
    L.tube([at(.0, 3.16, .245), at(.0, 3.46, .225)], .045 * s, 'toy_red', None, seg=8, radii=[.03 * s, .055 * s], caps=True, density=.4)
    for j in range(5): L.lathe(at(0, 1.66 + j * .095, .322 - .002 * abs(j - 2)), [(0, -.022 * s), (.022 * s, 0), (0, .022 * s)], 'brass', seg=7, density=.3)
    for k in (-1, 1):
        sh, el, ha = at(k * .36, 2.00, 0), at(k * .47, 1.66, .03), at(k * (.44 if k < 0 else .42), 1.34, .10 if k < 0 else .17); L.tube([sh, el, ha], .09 * s, 'coat', None, seg=10, bend=.1 * s, caps=True, density=.5); L.tube([ha, ha + (ha - el) * .32], .075 * s, 'cream', None, seg=9, caps=True, density=.4); L.lathe(at(k * .36, 2.05, 0), [(0, -.02 * s), (.15 * s, 0), (.13 * s, .05 * s), (0, .07 * s)], 'toy_yellow', seg=14, density=.4)
    g = at(.44, 1.10, .22); L.tube([g, at(.44, 1.52, .20)], .045 * s, 'plank', None, seg=8, caps=True, density=.4); L.tube([at(.44, 1.50, .20), at(.44, 2.86, .16)], .022 * s, 'steel_dark', None, seg=7, caps=True, density=.4); L.tube([at(.44, 2.84, .16), at(.44, 3.20, .15)], .014 * s, 'steel', None, seg=5, radii=[.016 * s, .002 * s], density=.4)
def cloud(L, x, y, z, s, lumps):
    """A cloud of plywood on two wires. Nobody has painted its back."""
    for k, (a, b, r) in enumerate(lumps): e = .05 * (k % 2) + .025 * k; L.tube([(x - e, y + b * s, z + a * s), (x + .07 + e, y + b * s, z + a * s)], r * s, 'cream', None, seg=24, caps=True, density=.5)
    w = max(a + r * .7 for a, b, r in lumps) * s; L.box((x + .004, y - .30 * s, z - w), (x + .066, y + .1 * s, z + w), 'cream', None, density=.5)
    for k in (-.5, .5): L.tube([(x + .03, y + .2 * s, z + k * w), (x + .03, H_ - .2, z + k * w)], .012, 'steel_dark', None, seg=4, density=.3)

def make():
    L = Level('street', UVS); P = Plan(W_ // 2, D_ // 2); rng = np.random.default_rng(4); pr = L.prop; BEG, FLD, END = 1, 2, 3; L.lm_density = 7.0
    t = dict(h=H_, wall='mural_sky', wsurf='concrete', floor=None, fsurf='concrete', ceil=None, trim='steel_dark', base=None, dado=(4.3, 'mural_field', 'mural_sky'), fog=.0095, fogColor=(.150, .142, .118), ambience='night', reverb='open', casing=False, out=1)
    G = Ground(W_, D_); G.H = fbm(G.X, G.Z, 7, 17) * .22 + fbm(G.X, G.Z, 8, 5) * .05; G.flat(0, 0, 20, D_, .0, 7); G.flat(FAR - 1, 8, 99, 32, .0, 6); G.H = np.maximum(G.H, -.10)
    Z = {BEG: dict(t, name='The Starting Line', ground=G.y, deep=-.6), FLD: dict(t, name="Mother's Field", ground=G.y, deep=-.6), END: dict(t, name='The Far Line', ground=G.y, deep=-.6)}; L.zdefs = Z
    P.z[1:19, 1:51] = FLD; P.z[1:19, 1:9] = BEG; P.z[1:19, 43:51] = END; P.build(L, Z, t=.30)
    G.mesh(L, lambda x, z: int(P.zone(x, z)), mat='sand', density=.9)
    for p in L.patches: p.C = None if p.mat == 'sand' else p.C

    # ---------------------------------------------------------------- the start: a slab with a ring for everybody, and the gate that closed behind them
    for z0 in range(2, 38, 6): L.box((2.15, -.3, max(z0, 2.15)), (LINE - .5, .035, min(z0 + 6, 37.85)), 'concrete_dark', 'concrete', skip='y-,z-,z+,x-'); L.box((LINE - .5, -.3, max(z0, 2.15)), (LINE - .05, .05, min(z0 + 6, 37.85)), 'chalk', 'concrete', skip='y-,z-,z+', bevel=.008)
    for k in range(12): L.disc((14.9 if k % 2 == 0 else 13.1, .038, 10 + k // 2 * 4), (0, 1, 0), .56, 'chalk', 28, density=.5, r0=.47)
    for z0, z1 in ((16.0, 19.96), (20.04, 24.0)):
        L.box((2.15, 0, z0), (2.42, 6.0, z1), 'steel_dark', 'metal', bevel=.02); [L.box((2.40, y, z0 + .15), (2.56, y + .22, z1 - .15), 'rust', 'metal', bevel=.02, density=.5) for y in (.5, 2.2, 3.9, 5.5)]; [L.box((2.40, .1, z), (2.52, 5.9, z + .16), 'rust', 'metal', bevel=.02, density=.5) for z in (z0 + .12, (z0 + z1) / 2 - .08, z1 - .28)]
    L.box((2.15, 6.0, 15.2), (2.80, 6.7, 24.8), 'concrete', 'concrete', bevel=.04); [L.box((2.15, 0, z - .4), (2.80, 6.0, z + .4), 'concrete', 'concrete', bevel=.04) for z in (15.6, 24.4)]; sign(L, (2.18, 8.1, 20), (1, 0, 0), 8.4, 'rl_gate', BEG, (1.0, .84, .50), 90, 1.3)
    for k, (z, s) in enumerate(((2.17, 1), (37.83, -1))): L.box((7.6, .9, z), (10.4, 2.7, z + s * .11), 'steel_dark', 'metal', bevel=.03); L.mark('scoreboard', (9.0, 1.80, z + s * .125), 0 if s > 0 else math.pi, w=2.6, h=1.56, slot=k); L.light((9.0, 1.8, z + s * .4), (2.0, 1.2), 12, (.75, .9, 1), BEG, dir=(0, 0, s))
    for z in (6.4, 33.6): [L.box((4.0, .0, z + k), (6.6, .46, z + k + .42), 'plank', 'wood', bevel=.02) for k in (-.21,)]

    # ---------------------------------------------------------------- the walls: steel between the painted panels, a cap on top, a picket fence that belongs to the picture
    for x in np.arange(12.0, 101, 12.5):
        for z, s in ((2.15, 1), (37.85, -1)): L.box((x - .14, 0, min(z, z + s * .26)), (x + .14, H_, max(z, z + s * .26)), 'rust_paint', 'climb', bevel=.02, density=.5); [L.box((x - .24, y, min(z, z + s * .30)), (x + .24, y + .30, max(z, z + s * .30)), 'steel_dark', None, bevel=.02, density=.4) for y in (0, 4.1, 8.3)]
    for z in (11.0, 29.0):
        L.box((101.59, 0, z - .14), (101.85, H_, z + .14), 'rust_paint', 'climb', bevel=.02, density=.5)
    for a, b in (((2, 1.85), (102, 2.25)), ((2, 37.75), (102, 38.15)), ((1.85, 2), (2.25, 38)), ((101.75, 2), (102.15, 38))): n = 8 if b[0] - a[0] > 5 else 3; [L.box((a[0] + (b[0] - a[0]) * (k / n if n == 8 else 0), H_ - .12, a[1] + (b[1] - a[1]) * (k / n if n == 3 else 0)), (a[0] + (b[0] - a[0]) * ((k + 1) / n if n == 8 else 1), H_ + .22, a[1] + (b[1] - a[1]) * ((k + 1) / n if n == 3 else 1)), 'concrete', 'concrete', density=.4) for k in range(n)]
    def pickets(p, q, out):
        p, q = A(p[0], 0, p[1]), A(q[0], 0, q[1]); d = q - p; n = int(np.linalg.norm(d) / .30); u = norm(d); o = A(*out)
        for k in range(n):
            if rng.random() < .07: continue
            c = p + d * (k + .5) / n; y = G.y(c[0], c[2]); h = 1.05 + rng.uniform(-.03, .03); R = R_ = np.eye(3); L.box(c - u * .055 + A(0, y - .1, 0) - np.abs(o) * .012, c + u * .055 + A(0, y + h, 0) + np.abs(o) * .012, 'chalk', None, skip='y-', density=.35)
        for h in (.34, .82): L.tube([p + A(0, h, 0) - o * .03, q + A(0, h, 0) - o * .03], .028, 'chalk', 'wood', seg=5, density=.3)
    for x0, x1 in ((18.0, 38.4), (41.6, 64.4), (67.6, 86.0)): pickets((x0, 3.1), (x1, 3.1), (0, 0, 1)); pickets((x0, 36.9), (x1, 36.9), (0, 0, -1))
    # the hatches, where those who were out have gone
    for x in (40.0, 66.0):
        for z, s in ((2.15, 1), (37.85, -1)):
            q = lambda a, b, y0, y1, d0, d1, m, sf='metal', bv=.02: L.box((a, y0, min(z + s * d0, z + s * d1)), (b, y1, max(z + s * d0, z + s * d1)), m, sf, bevel=bv, density=.7); q(x - 1.35, x + 1.35, 0, 2.5, 0, .10, 'gloss_black'); [q(x - 1.25, x + 1.25, .12 + k * .235, .32 + k * .235, .08, .13, 'steel', 'metal', .03) for k in range(10)]; [q(x + e - .12, x + e + .12, 0, 2.7, 0, .24, 'toy_yellow') for e in (-1.4, 1.4)]; q(x - 1.52, x + 1.52, 2.55, 2.85, 0, .28, 'toy_yellow')
            L.light((x, 2.3, z + s * .5), (.5, .2), 26, RED, FLD, dir=(0, -1, s * .4)); L.emit((x - .25, 2.64, z + s * .29) if s > 0 else (x + .25, 2.64, z + s * .29), (s * .5, 0, 0), (0, .12, 0), 'plain', FLD, 2.4, RED); dragged(L, (x + rng.uniform(-2, 2), 20 - s * 11), (x, 20 - s * 16.6), .03, int(x))

    # ---------------------------------------------------------------- whoever watches from behind the glass
    for z, s in ((2.15, 1), (37.85, -1)):
        q = lambda a, b, y0, y1, d0, d1, m, bv=.03: L.box((a, y0, min(z + s * d0, z + s * d1)), (b, y1, max(z + s * d0, z + s * d1)), m, 'metal', bevel=bv, density=.6); q(46.6, 57.4, 7.3, 7.7, 0, 1.3, 'steel_dark'); q(46.6, 57.4, 10.2, 10.6, 0, 1.3, 'steel_dark'); [q(x - .14, x + .14, 7.7, 10.2, 0, 1.26, 'steel_dark') for x in (46.74, 50.3, 53.7, 57.26)]
        zz = z + s * .9; L.emit((46.9, 7.7, zz) if s > 0 else (57.1, 7.7, zz), (s * 10.2, 0, 0), (0, 2.5, 0), 'plain', FLD, .34, (1.0, .50, .20)); L.light((52, 8.9, z + s * 1.5), (9, 2), 40, (1.0, .52, .22), FLD, dir=(0, -.5, s))
        for x, h in ((48.0, 1.55), (49.1, 1.40), (51.6, 1.70), (54.9, 1.48), (56.0, 1.62)): L.lathe((x, 7.7, zz + s * .17), [(.34, 0), (.36, h * .45), (.25, h * .72), (.11, h * .80), (.17, h * .88), (.16, h * .98), (0, h * 1.06)], 'gloss_black', seg=12, density=.3)
    # ---------------------------------------------------------------- lamps: a rack every twelve metres, and lattice girders across
    for x in (18.5, 31.0, 43.5, 60.5, 73.0, 85.5, 97.0):
        for z, s in ((2.6, 1), (37.4, -1)):
            L.box((x - 1.7, 11.55, z - .12), (x + 1.7, 11.75, z + .12), 'steel_dark', None, bevel=.02, density=.4); [L.box((x + e - .36, 11.05, z - .10), (x + e + .36, 11.60, z + .10), 'gloss_black', None, bevel=.03, density=.4) for e in (-1.2, -.4, .4, 1.2)]
            for e in (-1.2, -.4, .4, 1.2): o = A(x + e - .30, 11.10, z + s * .105) if s > 0 else A(x + e + .30, 11.10, z + s * .105); L.emit(o, (s * .60, 0, 0), (0, .44, 0), 'plain', None, 3.6, DAY)
            L.light((x, 11.3, z + s * .5), (3.0, .5), 820, DAY, None, dir=(0, -.72, s * .70))
    for x in (24.75, 49.75, 74.75, 93.0):
        truss(L, (x, 12.1, 2.2), (x, 12.1, 37.8), .26, 'steel_dark', 'climb')
        for z in (9.5, 20.0, 30.5): can(L, (x, 11.7, z), (x + (1.5 if x < 90 else 2.6), 0, 20 + (z - 20) * .8), DAY, 300, None, .55, .26, .5 if x > 60 else .32, 0.0)
    # ---------------------------------------------------------------- the sky of this place: plywood, wire, and a sun made of light bulbs
    for x, y, z, s in ((30.0, 9.0, 11.0, 1.9), (38.0, 8.4, 28.5, 1.5), (56.0, 9.3, 15.0, 1.7), (64.0, 8.6, 31.0, 2.1), (80.0, 9.5, 24.0, 1.5)): cloud(L, x, y, z, s, ((-1.15, .0, .48), (-.45, .28, .72), (.42, .40, .84), (1.15, .05, .55)))
    sx, sy, sz = 90.0, 9.3, 9.0; L.tube([(sx, sy, sz), (sx + .09, sy, sz)], 1.9, 'toy_yellow', None, seg=40, caps=True, density=.6)
    for k in range(16): a = k * math.pi / 8; d = A(0, math.sin(a), math.cos(a)); c = A(sx + .045, sy, sz) + d * 2.45; L.box(c - A(.035, .34, .17), c + A(.035, .34, .17), 'toy_yellow' if k % 2 else 'toy_red', None, bevel=.02, R=rotx(-a + math.pi / 2), at=c, density=.4)
    for k in range(20): a = k * math.pi / 10; LX.glow_globe(L, (sx - .05, sy + 1.62 * math.sin(a), sz + 1.62 * math.cos(a)), .075, END, WARM, 3.2, 8, 4) if hasattr(LX, 'glow_globe') else glow_globe(L, (sx - .05, sy + 1.62 * math.sin(a), sz + 1.62 * math.cos(a)), .075, END, WARM, 3.2, 8, 4)
    L.light((sx - .6, sy, sz), (3.0, 3.0), 240, WARM, END, dir=(-1, -.3, .1)); [L.tube([(sx + .045, sy + 1.6, sz + k), (sx + .045, H_ - .1, sz + k)], .016, 'steel_dark', None, seg=5, density=.3) for k in (-.9, .9)]

    # ---------------------------------------------------------------- the far end: two lines, a dead tree, and her
    for x0, x1 in ((FAR, FAR + .45), (FAR + .75, FAR + .90)):
        for z0 in range(2, 38, 6): L.box((x0, -.2, max(z0, 2.15)), (x1, .035, min(z0 + 6, 37.85)), 'toy_red', 'wood', skip='y-,z-,z+', bevel=.008)
    L.mark('mother', (96.6, 0, 20.0), math.pi / 2); L.collide(*(lambda n, r, h: ([(96.6 + r * math.cos(2 * math.pi * k / n), y, 20 + r * math.sin(2 * math.pi * k / n)) for y in (-.1, h) for k in range(n)] + [(96.6, h, 20)], [v for k in range(n) for v in (k, n + k, (k + 1) % n, (k + 1) % n, n + k, n + (k + 1) % n, n + k, 2 * n, n + (k + 1) % n)]))(16, 1.90, .19), 'wood'); L.collide(*(lambda n, pr_: ([(96.6 + r * math.cos(2 * math.pi * k / n), y, 20 + r * math.sin(2 * math.pi * k / n)) for r, y in pr_ for k in range(n)], [v for j in range(len(pr_) - 1) for k in range(n) for v in (j * n + k, (j + 1) * n + k, j * n + (k + 1) % n, j * n + (k + 1) % n, (j + 1) * n + k, (j + 1) * n + (k + 1) % n)]))(12, ((.85, .19), (1.55, 1.3), (1.1, 2.6), (.78, 3.3), (.66, 4.6), (1.05, 5.3), (1.08, 6.4), (.5, 7.3))), 'wood')
    tree(L, G, 97.2, 9.6, 10.5, np.random.default_rng(23), r=.52, y=-.1, limbs=8, twigs=False); tree(L, G, 99.0, 31.4, 7.6, np.random.default_rng(31), r=.36, y=-.1, limbs=6, twigs=False)
    for z in (5.0, 35.0): signal(L, 89.4, 5.6, z, -math.pi / 2, .62, END, pole=0.0)
    [signal(L, 101.5, 9.5, z, -math.pi / 2, .46, END) for z in (13.2, 26.8)]; sign(L, (101.84, 10.0, 20.0), (-1, 0, 0), 9.0, 'rl_stop', END, (1, .84, .5), 90, 1.4)
    for x in (30.0, 58.5, 76.0):
        for z, s in ((3.4, 1), (36.6, -1)): signal(L, x, 3.5, z, -math.pi / 2, .24, FLD, pole=G.y(x, z))

    # ---------------------------------------------------------------- what was left in the sand
    for x, z in ((23.5, 4.9), (35.0, 4.9), (47.0, 4.9), (57.0, 4.9), (72.0, 4.9), (83.0, 4.9)):
        for zz in (z, 40 - z): soldier(L, x, zz, 0 if zz < 20 else math.pi, 1.0)
    for x, z, s, yaw, tl, lt, fr in ((27.5, 15.5, 1.7, .4, .10, 'A', 'toy_red'), (31.5, 27.5, 2.1, -.5, -.12, 'P', 'toy_blue'), (41.0, 20.5, 1.6, .9, .16, 'E', 'toy_yellow'), (39.5, 10.5, 1.9, .2, .08, 'B', 'toy_green'), (48.5, 28.5, 1.5, -.3, .20, 'O', 'toy_red'), (54.0, 13.0, 2.3, .7, -.10, 'N', 'toy_blue'), (62.5, 23.0, 1.8, -.8, .14, 'A', 'toy_green'), (68.0, 10.5, 1.6, .3, .18, 'E', 'toy_red'), (72.5, 29.0, 2.2, .1, -.08, 'P', 'toy_yellow'), (79.5, 17.5, 1.7, -.4, .12, 'E', 'toy_blue')): block(L, G, x, z, s, yaw, tl, lt, fr)
    block(L, G, 54.4, 15.6, 1.5, -.2, .1, 'A', 'toy_yellow'); block(L, G, 31.0, 29.9, 1.3, .6, .1, 'N', 'toy_green')
    def ball(x, z, r, a, b): y = G.y(x, z) + r * .62; n = 9; pr_ = [(r * math.cos(t), r * math.sin(t)) for t in np.linspace(-math.pi / 2, math.pi / 2, 2 * n + 1)]; L.lathe((x, y, z), pr_[:n - 1], a, seg=26, surf='wood', density=.6); L.lathe((x, y, z), pr_[n - 2:n + 3], b, seg=26, surf='wood', density=.6); L.lathe((x, y, z), pr_[n + 2:], a, seg=26, surf='wood', density=.6)
    ball(45.0, 15.0, 1.15, 'toy_red', 'cream'); ball(65.5, 30.5, 1.5, 'toy_blue', 'toy_yellow'); ball(84.0, 30.0, .95, 'toy_green', 'cream')
    for x, z, s in ((36.0, 32.0, 1.3), (59.0, 8.5, 1.5)): y = G.y(x, z) - .12; L.lathe((x, y, z), [(.02, 0), (.10 * s, .22 * s), (.42 * s, .62 * s), (.78 * s, .88 * s), (.80 * s, 1.00 * s)], 'toy_red', seg=24, surf='wood', density=.6); L.lathe((x, y, z), [(.80 * s, 1.00 * s), (.74 * s, 1.12 * s), (.44 * s, 1.26 * s), (.12 * s, 1.34 * s)], 'toy_yellow', seg=24, surf='wood', density=.6); L.lathe((x, y, z), [(.10 * s, 1.32 * s), (.07 * s, 1.44 * s), (.07 * s, 1.84 * s), (.13 * s, 1.88 * s), (.13 * s, 1.98 * s), (0, 2.02 * s)], 'plank', seg=12, surf='climb', density=.5)
    wall_ = lambda x, z: (2.6 < z < 4.0 or 36.0 < z < 37.4) and 18 < x < 101 or x > 99.2 and not 15 < z < 25; scatter(L, G, ('grass_dry',), 90, wall_, rng, (.8, 1.5), .02, .55); scatter(L, G, ('grass_dry',), 26, lambda x, z: 20 < x < 99 and 5 < z < 35, rng, (.5, 1.0), .02, 3.0)
    for n_, p, a in (('vintage_suitcase', (5.2, .04, 9.2), .5), ('wheelchair_01', (21.2, .0, 33.2), 2.2), ('garden_gnome', (88.9, .0, 27.0), -1.5), ('garden_gnome', (88.6, .0, 12.4), -1.7), ('rubber_duck_toy', (44.2, G.y(44.2, 24.5), 24.5), 1), ('painted_wooden_bench', (11.6, .035, 3.2), 0), ('painted_wooden_bench', (11.6, .035, 36.8), math.pi), ('metal_trash_can', (13.4, .035, 2.9), 0), ('cardboard_box_01', (3.4, .04, 12.6), .6), ('trashbag', (3.5, .04, 27.6), 1)): pr(n_, p, a)
    for _ in range(46): x, z = rng.uniform(18, 98), rng.uniform(5, 35); floor_decal(L, x, z, rng.uniform(.7, 2.2), str(rng.choice(['stain0', 'stain2', 'stain1', 'smear0', 'smear1'], p=[.24, .2, .2, .18, .18])), rng.uniform(0, 6), G.y(x, z) + .012, rng.uniform(.25, .6), tint=(.55, .16, .12) if rng.random() < .55 else (1, 1, 1))
    for _ in range(10): x, z = rng.uniform(3, 16), rng.uniform(4, 36); floor_decal(L, x, z, rng.uniform(.7, 2.0), str(rng.choice(['stain0', 'stain2', 'ring'])), rng.uniform(0, 6), .038, rng.uniform(.25, .5))
    W = Walls(L, ('mural_field', 'mural_sky'), 8); [W.decal(c, w, w, 1.7, None) for c, w in (('claw', .9), ('tally', 1.0), ('tally', .8), ('eye', .7), ('hand0', .5), ('hand1', .5), ('claw', 1.1), ('crack0', 2.2), ('crack1', 2.4), ('crack0', 2.6), ('drip0', 1.8), ('drip1', 2.0), ('drip0', 2.4))]
    for k in range(12): L.mark('spawn', (14.9 if k % 2 == 0 else 13.1, .035, 10 + k // 2 * 4), -math.pi / 2)
    M = done(L, P, Z, "Mother's Field", gain=1.4, sky=(.030, .036, .055), ground_markers=('spawn',), probe_y=[.5, 1.7, 4.2, 8.0], spp=28); return M
if __name__ == '__main__': run(make)
