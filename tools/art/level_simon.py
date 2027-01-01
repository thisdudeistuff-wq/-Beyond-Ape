"""Studio Nine: a game show that never went off the air. Simon says, and everybody on the painted floor does it."""
from games import *
PADS = ((GRN, -1, 1), (RED, 1, 1), (YEL, -1, -1), (BLU, 1, -1))      # the four glasses of the big wheel: colour, side, up or down

def camera(L, x, z, yaw, y=0.0):
    """A studio camera on its column, with the red lamp on."""
    R = roty(yaw); at = lambda q: A(x, y, z) + R @ A(*q); B = lambda c, s, m, b=.02: (lambda c, h: L.box(c - h, c + h, m, 'metal', bevel=b, R=R, at=c, density=.7))(at(c), A(*s) / 2)
    L.lathe((x, y, z), [(.46, 0), (.48, .05), (.44, .16), (.20, .22), (.12, .30), (.12, .70), (.09, .72), (.09, 1.02), (.14, 1.04), (.14, 1.10), (0, 1.10)], 'gloss_black', seg=22, surf='metal')
    for a in range(3): q = a * 2.094; L.lathe((x + math.cos(q) * .42, y, z + math.sin(q) * .42), [(.0, 0), (.07, .02), (.07, .10), (0, .12)], 'rubber', seg=10, density=.3)
    B((0, 1.32, -.08), (.30, .36, .74), 'metal_grey', .05); B((0, 1.32, .02), (.32, .10, .50), 'metal_blue', .01); B((0, 1.60, -.22), (.24, .18, .22), 'gloss_black', .03); B((0, 1.32, .36), (.24, .24, .18), 'gloss_black', .03); L.tube([at((0, 1.32, .44)), at((0, 1.32, .60)), at((0, 1.32, .66))], .10, 'gloss_black', None, seg=16, radii=[.09, .11, .12], density=.5); L.disc(at((0, 1.32, .645)), R @ A(0, 0, 1), .105, 'steel', 16, density=.5)
    for s in (-1, 1): L.tube([at((s * .13, 1.26, -.40)), at((s * .26, 1.10, -.78))], .014, 'steel_dark', None, seg=6, density=.4); L.tube([at((s * .24, 1.13, -.72)), at((s * .28, 1.075, -.84))], .022, 'rubber', None, seg=8, caps=True, density=.4)
    q = at((0, 1.535, .30)); L.lathe(q, [(.028, 0), (.028, .03), (.018, .05), (0, .055)], 'metal_red', seg=10, density=.3); f = R @ A(0, 0, 1); u = R @ A(1, 0, 0); L.emit(q + f * .030 - u * .02, u * .04, (0, .04, 0), 'plain', None, 6, RED); g = at((0, 1.60, -.335)); L.emit(g + u * .09 - A(0, .06, 0), -u * .18, (0, .12, 0), 'plain', None, .7, (.6, .8, 1))
    L.tube([at((0, .10, -.42)), at((.2, .03, -.9)), at((-.15, .025, -1.6)), at((.25, .025, -2.6))], .020, 'rubber', None, seg=6, bend=.3, density=.4)

def rays(L, x, s, z0, z1, y0, y1, oz, oy, mats, n=18, zone=None):
    """A painted sunburst on a side wall: wedges that start at one point and stop at the frame."""
    def out(a):
        dz, dy = math.cos(a), math.sin(a); t = min(((z1 - oz) / dz if dz > 1e-6 else (z0 - oz) / dz if dz < -1e-6 else 99), (y1 - oy) / dy if dy > 1e-6 else 99); return A(x, oy + dy * t, oz + dz * t)
    for k in range(n):
        a = [math.pi * (k + e / 3) / n for e in range(4)]; c = [out(q) for q in a]
        for i in range(3):      # a wedge that turns a corner of the frame has to follow it
            if abs(c[i][2] - c[i + 1][2]) > 1e-4 and abs(c[i][1] - c[i + 1][1]) > 1e-4: c.insert(i + 1, A(x, y1, z1 if c[i][2] > oz else z0)); break
        V = [A(x, oy, oz)] + c; I = [v for i in range(1, len(V) - 1) for v in ((0, i, i + 1) if s < 0 else (0, i + 1, i))]; n_ = np.cross(V[I[1]] - V[I[0]], V[I[2]] - V[I[0]]); I = I if n_[0] * s > 0 else [v for i in range(0, len(I), 3) for v in (I[i], I[i + 2], I[i + 1])]
        L.patch(mats[k % len(mats)], V, [A(s, 0, 0)] * len(V), [(v[2], v[1]) for v in V], [((v[2] - z0) / (z1 - z0), (v[1] - y0) / (y1 - y0)) for v in V], I, ((z1 - z0) * .5, (y1 - y0) * .5), zone)
    for a, b in (((z0, y0), (z1, y0)), ((z0, y1), (z1, y1)), ((z0, y0), (z0, y1)), ((z1, y0), (z1, y1))): L.box((min(x - s * .02, x + s * .07), a[1] - .06, a[0] - .06), (max(x - s * .02, x + s * .07), b[1] + .06, b[0] + .06), 'brass', None, bevel=.012, density=.4)
def fans(L, rng):
    """Every ticket was sold. What came and sat down was balloons, and somebody has drawn them faces."""
    from level_party import balloon
    for s in (-1, 1):
        for k in range(3):
            y, c = .42 * (k + 1), 16 + s * (9.75 + 1.7 * k)
            for z0, z1 in ((5.0, 12.3), (13.7, 21.0)):
                for i in range(11):
                    if rng.random() > .44: continue
                    z = z0 + (i + .5) * (z1 - z0) / 11; r = rng.uniform(.17, .22); h = y + .46 + rng.uniform(.42, .62); m = ('toy_red', 'toy_yellow', 'toy_blue', 'toy_green', 'toy_pink')[rng.integers(5)]; x = c - s * .02; balloon(L, x, h, z, r, m, h - r * 1.34 - y - .44); f = A(16, 1.8, 16) - A(x, h, z); f = norm(f * A(1, .25, 1)); u = norm(np.cross((0, 1, 0), f)); v = np.cross(f, u); at = lambda a, b: A(x, h + .02, z) + (f * math.cos(a) * math.cos(b) + u * math.sin(a) * math.cos(b) + v * math.sin(b)) * r * A(1, 1.15, 1) * 1.02
                    for e in (-1, 1): L.disc(at(e * .36, .28), norm(at(e * .36, .28) - A(x, h, z)), r * .12, 'gloss_black', 8, density=.3)
                    L.tube([at(a, -.30 - (.18 if rng.random() < .8 else -.05) * math.cos(a * 2.0)) for a in np.linspace(-.62, .62, 7)], r * .045, 'gloss_black', None, seg=4, density=.2)
def show(L, rng):
    """What makes it a show: a crown of light over the floor, painted suns behind the seats, colour on every wall, and confetti from a party long ago."""
    C = A(16, 5.15, 16); n = 48; R = 4.75; p = lambda a, r, y: C + A(math.cos(a) * r, y, math.sin(a) * r); ring = [p(2 * math.pi * k / 48, R, 0) for k in range(49)]; L.tube(ring, .17, 'gloss_black', 'climb', seg=8, cseg=5, density=.5)
    for k in range(n):
        a, b = 2 * math.pi * k / n, 2 * math.pi * (k + 1) / n; c = (CYA, MAG, YEL, CYA)[k * 4 // n]
        for r, y0, y1, sg, st in ((R - .172, -.06, .06, -1, 3.2), (R + .172, -.06, .06, 1, 3.2)): q = [p(a, r, y0), p(b, r, y0), p(b, r, y1), p(a, r, y1)]; m = (a + b) / 2; N = A(math.cos(m), 0, math.sin(m)) * sg; q = q if np.cross(q[1] - q[0], q[3] - q[0]) @ N > 0 else q[::-1]; L.emissive.append(dict(P=q, N=N, tex='plain', zone=1, strength=st, color=c))
        q = [p(a, R - .06, -.176), p(b, R - .06, -.176), p(b, R + .06, -.176), p(a, R + .06, -.176)]; q = q if np.cross(q[1] - q[0], q[3] - q[0])[1] < 0 else q[::-1]; L.emissive.append(dict(P=q, N=A(0, -1, 0), tex='plain', zone=1, strength=4.0, color=(1, .94, .84)))
        if k % 6 == 3: L.light(p(a, R, -.30), (.7, .7), 120, tuple(.5 + .5 * v for v in c), 1)
    for k in range(4): a = math.pi * (k + .5) / 2; L.tube([p(a, R, .1), p(a, R * .55, 2.3)], .018, 'steel', 'climb', seg=5, cseg=4, density=.3)
    for x, s in ((2.19, 1), (29.81, -1)):
        rays(L, x, s, 3.9, 21.9, 2.55, 8.3, 13.0, 2.55, ('toy_red', 'toy_yellow'), 22, 1); L.box((min(x, x + s * .30), 2.30, 3.9), (max(x, x + s * .30), 2.52, 21.9), 'gloss_black', 'metal', bevel=.02, density=.5)
        for z in np.arange(4.3, 21.6, 2.16): L.light((x + s * .42, 2.62, z + 1.0), (.2, 1.8), 84, (1, .74, .46), 1, dir=(-s * .45, 1, 0))
        for z in np.arange(4.1, 21.8, .60): L.emit((x + s * .305, 2.36, z + (.06 if s > 0 else -.06)), (0, 0, -.12 * s), (0, .10, 0), 'plain', 1, 4.4, TUNG)
    for k in range(3): L.light((16, 8.7, 7.5 + 6.5 * k), (16, 2.2), 260, (.60, .58, 1.0), 1)
    PAL = ('toy_red', 'toy_yellow', 'toy_blue', 'toy_green', 'toy_pink')
    for _ in range(190):
        x, z = rng.uniform(7.9, 24.1), rng.uniform(4.2, 22.4); a = rng.uniform(0, 6.28); u = A(math.cos(a), 0, math.sin(a)) * rng.uniform(.05, .09); v = A(-math.sin(a), 0, math.cos(a)) * .035; L.quad(A(x, .0135, z), v, u, PAL[rng.integers(5)], None, 1, density=.25, split=False)

def make():
    L = Level('simon', UVS); P = Plan(16, 16); rng = np.random.default_rng(9); pr = L.prop; STU, BTH = 1, 2
    t = dict(wall='foam', wsurf='fabric', floor='night_floor', fsurf='concrete', ceil='concrete_dark', trim='steel_dark', dado=(1.3, 'steel_dark', 'brass'), base=(.12, 'gloss_black'), fog=.012, fogColor=(.040, .042, .095), ambience='partydark', reverb='hall', casing=False); Z = {STU: dict(t, name='Studio Nine', h=9.0)}
    L.zdefs = Z; P.room(1, 1, 15, 15, STU); P.build(L, Z, t=.30); C = A(16, 0, 16)

    # ---------------------------------------------------------------- the floor everybody plays on: lamps under glass, a colour for each quarter, and a steel rim
    L.lathe(C, [(4.62, 0), (4.62, .010), (4.34, .010), (4.34, 0)], 'brass', seg=72, density=.6); L.disc(C + A(0, .003, 0), (0, 1, 0), 4.36, 'gloss_black', 64)
    for i in range(-8, 8):
        for j in range(-8, 8):
            x, z = (i + .5) * .48, (j + .5) * .48
            if math.hypot(x, z) > 3.72: continue
            c = PADS[(0 if x < 0 else 1) + (0 if z > 0 else 2)][0]; dead = rng.random() < .10; L.emit((16 + i * .48 + .02, .006, 16 + j * .48 + .46), (.44, 0, 0), (0, 0, -.44), 'sign_pr_tile', STU, .05 if dead else .22 + .16 * rng.random(), c)
    for c, sx, sz in PADS: L.light((16 + sx * 1.7, .06, 16 + sz * 1.7), (2.4, 2.4), 13, c, STU, dir=(0, 1, 0))
    for r, m in ((5.6, 'chalk'), (7.0, 'chalk')):
        for k in range(24 if r < 6 else 30): a = k * 2 * math.pi / (24 if r < 6 else 30); d = A(math.cos(a), 0, math.sin(a)); e = A(-d[2], 0, d[0]); L.quad(C + d * r - e * .20 + A(0, .003, 0), d * .06, e * .40, m, None, STU, density=.5, split=False) if (np.cross(d, e) @ A(0, 1, 0)) > 0 else L.quad(C + d * r - e * .20 + A(0, .003, 0), e * .40, d * .06, m, None, STU, density=.5, split=False)

    # ---------------------------------------------------------------- Simon's stage, and the wheel behind him
    L.box((8.2, 0, 23.0), (23.8, .42, 29.85), 'parquet', 'wood', bevel=.03); L.box((8.14, .34, 22.94), (23.86, .43, 23.04), 'brass', 'metal', bevel=.012)
    for k in range(30): x = 8.6 + k * .511; L.emit((x + .035, .155, 22.985), (-.07, 0, 0), (0, .07, 0), 'plain', STU, 4.5, TUNG)
    L.light((16, .2, 22.7), (14, .1), 60, TUNG, STU, dir=(0, -.2, -1))
    for x in (8.9, 23.1): [L.box((x - .5, .14 * k, 22.94 - .30 * (3 - k)), (x + .5, .14 * (k + 1), 22.98 - .30 * (2 - k)), 'parquet', 'wood', bevel=.012) for k in range(2)]
    W = A(16, 4.05, 29.62); f = A(0, 0, -1); R0, R1, n = 1.34, 3.10, 9
    L.tube([W - f * .22, W + f * .02], 3.42, 'gloss_black', 'metal', seg=56, caps=True, cseg=16, density=.6); L.tube([W + f * .02, W + f * .10, W + f * .13], 3.42, 'steel', None, seg=56, radii=[3.42, 3.42, 3.34], density=.5); L.tube([W + f * .02, W + f * .16], 1.24, 'steel', None, seg=36, caps=True, density=.6)
    for i, (c, sx, sy) in enumerate(PADS):
        a0 = {(1, 1): 0, (-1, 1): 1, (-1, -1): 2, (1, -1): 3}[(sx, sy)] * math.pi / 2 + .07; T = np.linspace(a0, a0 + math.pi / 2 - .14, n); pt = lambda r, q: W + A(-math.cos(q) * r if False else math.cos(q) * r, math.sin(q) * r, -.045)
        for a, b in zip(T, T[1:]):
            for r0, r1, s in ((R0, R0 + .3, .50), (R0 + .3, R1 - .3, .72), (R1 - .3, R1, .46)): q = [pt(r0, a), pt(r0, b), pt(r1, b), pt(r1, a)]; q = q if np.cross(q[1] - q[0], q[3] - q[0]) @ f > 0 else q[::-1]; L.emissive.append(dict(P=q, N=f, tex='plain', zone=STU, strength=s, color=c))
        m = pt(2.2, a0 + math.pi / 4 - .07); L.light(m + f * .35, (1.8, 1.8), 95, c, STU, dir=(0, -.1, -1)); L.mark('pane', m, math.pi, slot=i, a0=round(a0, 4), a1=round(a0 + math.pi / 2 - .14, 4), r0=R0, r1=R1)
    L.mark('wheel', W, math.pi); L.emit(W + f * .166 + A(1.02, -.17, 0), (-2.04, 0, 0), (0, .34, 0), 'sign_si_title', STU, 1.7)
    L.box((10.6, 7.62, 29.30), (21.4, 8.76, 29.85), 'gloss_black', 'metal', bevel=.04); L.emit((19.9, 7.72, 29.29), (-7.8, 0, 0), (0, .94, 0), 'sign_si_title', STU, 1.9); L.light((16, 8.1, 28.7), (8.4, .5), 150, YEL, STU, dir=(0, -.5, -1))
    for k in range(38):       # bulbs that run round the name
        s = k / 38 * 23.0; x, y = (10.8 + s, 8.66) if s < 10.4 else (21.2, 8.66 - (s - 10.4)) if s < 11.5 else (21.2 - (s - 11.5), 7.72) if s < 21.9 else (10.8, 7.72 + (s - 21.9)); L.lathe((x, y - .05, 29.27), [(0, 0), (.048, .02), (.048, .08), (0, .10)], 'brass', seg=7, density=.2); L.emit((x + .036, y - .036, 29.215), (-.072, 0, 0), (0, .072, 0), 'plain', STU, 5 if k % 2 else 2.4, TUNG)
    for x0, x1 in ((8.3, 11.2), (20.8, 23.7)): LX.curtain(L, (x0, .42, 29.2), (x1, .42, 29.2), 6.9, 0, 'velour', .13)
    L.tube([(8.2, 7.4, 29.2), (23.8, 7.4, 29.2)], .05, 'brass', None, seg=8, density=.5)
    L.lathe((16, .42, 24.3), [(1.15, 0), (1.15, .05), (1.05, .07), (0, .07)], 'steel', seg=40, surf='metal'); L.lathe((16, .42, 24.3), [(1.19, 0), (1.19, .03), (1.15, .03)], 'brass', seg=40, density=.4)       # his mark
    for s in (-1, 1): x = 16 + s * 1.5; L.lathe((x, .42, 23.55), [(.17, 0), (.17, .02), (.03, .04), (.016, .06), (.016, 1.42)], 'steel', seg=12, density=.4); L.tube([(x, 1.82, 23.55), (x - s * .28, 1.98, 23.72)], .012, 'steel', None, seg=6, density=.3); L.lathe((x - s * .30, 1.955, 23.73), [(0, 0), (.035, .01), (.045, .06), (.04, .09), (0, .11)], 'gloss_black', seg=10, density=.4)
    for x, c in ((9.9, 'metal_red'), (22.1, 'metal_blue')): L.box((x - .55, .42, 24.6), (x + .55, 1.40, 25.4), c, 'metal', bevel=.05); L.box((x - .60, 1.40, 24.5), (x + .60, 1.46, 25.5), 'brass', 'metal', bevel=.012); L.lathe((x, 1.46, 25.0), [(.20, 0), (.20, .03), (.15, .05), (.13, .10), (0, .13)], 'metal_red' if x > 16 else 'paint_yellow', seg=20)      # two buzzers
    pr('Megaphone_01', (9.6, 1.46, 25.2), .6, .8) if False else None; pr('boombox', (22.9, .42, 27.2), -.6)

    # ---------------------------------------------------------------- the audience. They are very quiet
    seat = 0
    for s in (-1, 1):
        X = lambda d: 16 + s * d
        for k in range(3):
            y = .42 * (k + 1); a, b = X(8.6 + 1.7 * k), X(13.85); L.box((min(a, b), y - .42, 4.6), (max(a, b), y, 21.4), 'carpet', 'carpet', bevel=.02); e = X(8.6 + 1.7 * k); L.box((min(e, e + s * .05), y - .05, 4.6), (max(e, e + s * .05), y + .012, 21.4), 'brass', 'metal', bevel=.006, density=.5)
            for z in np.arange(5.0, 21.2, .9): L.emit((e - s * .004, y - .30, z + (.06 if s > 0 else -.06)), (0, 0, -.12 * s), (0, .05, 0), 'plain', STU, 2.0, TUNG)
            for z0, z1 in ((5.0, 12.3), (13.7, 21.0)):
                c = X(9.75 + 1.7 * k); L.box((c - .26, y + .30, z0), (c + .26, y + .46, z1), 'velour', 'fabric', bevel=.05); L.box((c - .20, y, z0 + .05), (c + .20, y + .31, z1 - .05), 'gloss_black', 'metal', bevel=.01, density=.6); m = int((z1 - z0) / .62); w = (z1 - z0) / m
                for i in range(m): q = z0 + (i + .5) * w; b0 = c + s * .30; L.box((b0 - .055, y + .40, q - w / 2 + .03), (b0 + .055, y + 1.0, q + w / 2 - .03), 'velour', None, bevel=.045, density=.8, collide=False)
                L.collide([(c + s * .245 + dx, yy, zz) for zz in (z0, z1) for yy in (y + .3, y + 1.0) for dx in (0, s * .11)], [0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5], 'fabric', opaque=False)
                for i in (range(m)):
                    if rng.random() < (.17 if k else .10) and seat < 15: seat += 1
        x = X(13.7); L.tube([(x, 1.26, 4.7), (x, 2.36, 4.7), (x, 2.36, 21.3), (x, 1.26, 21.3)], .03, 'brass', 'climb', seg=8, bend=.12)
        sign(L, (X(13.85), 5.6, 13.0), (-s, 0, 0), 4.6, 'si_clap', STU, RED, 46, 1.5)
        for z in (7.0, 19.0): sign(L, (X(13.85), 5.6, z), (-s, 0, 0), 2.4, 'si_air' if (z < 9) == (s < 0) else 'si_still', STU, RED, 20, 1.3)

    # ---------------------------------------------------------------- cameras, a crane, and what stands about in a studio
    camera(L, 9.6, 21.6, 2.4 - math.pi * 0 + .2); camera(L, 22.4, 21.6, -2.4 - .2); camera(L, 16, 5.4, 0)
    L.lathe((12.0, 0, 4.2), [(.55, 0), (.55, .14), (.16, .22), (.12, .3), (.12, 1.5), (0, 1.56)], 'signal', seg=20, surf='metal'); a, b = A(10.6, .75, 3.4), A(17.6, 5.2, 8.2); d = norm(b - a); truss(L, a, b, .13, 'metal_grey'); L.box(a - A(.35, .30, .35), a + A(.35, .30, .35), 'steel_dark', 'metal', bevel=.05); q = b + A(0, -.42, 0); L.box(q - A(.16, .18, .30), q + A(.16, .18, .30), 'metal_grey', 'metal', bevel=.04); L.tube([b, q], .03, 'steel_dark', None, seg=6); L.tube([q + A(0, 0, .28), q + A(0, -.05, .52)], .09, 'gloss_black', None, seg=14, radii=[.08, .11], caps=True, density=.5)
    for n_, p, h, s in (('standing_chalkboard_01', (6.0, 0, 26.0), .9, 1.1), ('CoffeeCart_01', (4.3, 0, 28.6), 2.6, 1), ('metal_tool_chest', (27.9, 0, 27.4), -1.9, 1), ('mid_century_lounge_chair', (6.6, 0, 23.6), 1.2, 1), ('ladder_sectioned_01', (28.9, 0, 23.6), -1.4, 1), ('industrial_storage_cart', (26.4, 0, 28.7), 3.0, 1), ('metal_office_desk', (24.4, 0, 3.0), 0, 1), ('Television_01', (24.0, .76, 3.0), .1, 1), ('SchoolChair_01', (24.5, 0, 4.2), 3.3, 1), ('metal_trash_can', (20.6, 0, 3.0), 0, 1), ('Sofa_01', (7.0, 0, 3.0), 0, 1), ('potted_plant_04', (4.4, 0, 3.0), 1, 1)): pr(n_, p, h, s)
    hatch = [(8.5, 5.0), (23.3, 5.6), (8.2, 21.9), (23.9, 22.2)]
    for k in range(7):       # cables over the floor
        a0 = A(rng.uniform(3, 7) if k % 2 else rng.uniform(25, 29), .018, rng.uniform(22.2, 27)); b0 = A(rng.uniform(9, 11) if k % 2 else rng.uniform(21, 23), .018, 22.4 + .06 * k); m = (a0 + b0) / 2 + A(rng.uniform(-1, 1), 0, rng.uniform(-1, 1)); L.tube([a0, m, b0], .016, 'rubber', None, seg=5, bend=1.0, density=.3)

    # ---------------------------------------------------------------- the lighting rig
    for z in (9.5, 16.0, 22.5): truss(L, (3.2, 7.3, z), (28.8, 7.3, z)); [L.tube([(x, 7.4, z), (x, 9.0, z)], .02, 'steel_dark', None, seg=5, density=.3) for x in (4.0, 16.0, 28.0)]
    for x in (8.0, 24.0): truss(L, (x, 7.3, 3.4), (x, 7.3, 28.4)); rope(L, x, 12.8, 1.3, 7.2); rope(L, x, 19.2, 1.3, 7.2)
    for x, z, to, c, pw, sh in ((8.0, 9.5, (14.0, 0, 14.0), CYA, 900, .55), (24.0, 9.5, (18.0, 0, 14.0), MAG, 900, .55), (8.0, 22.3, (14.2, 0, 17.8), YEL, 700, .5), (24.0, 22.3, (17.8, 0, 17.8), CYA, 800, .5), (13.0, 16.0, (13.4, 0, 16.2), (1, .9, .8), 620, .6), (19.0, 16.0, (18.6, 0, 16.2), (1, .9, .8), 620, .6), (12.0, 22.5, (15.2, 1.6, 24.6), (1, .92, .82), 1100, 0), (20.0, 22.5, (16.8, 1.6, 24.6), (1, .92, .82), 1100, .0), (16.0, 22.5, (16, 1.4, 24.3), (1, .95, .9), 700, .8), (5.6, 9.5, (4.6, 1, 9.0), VIO, 420, .4), (26.4, 9.5, (27.4, 1, 9.0), VIO, 420, .4), (5.6, 16.0, (4.4, 1, 17.0), BLU, 420, 0), (26.4, 16.0, (27.6, 1, 17.0), BLU, 420, 0)): can(L, (x, 6.88, z), to, c, pw, STU, shaft=sh)
    for x, c in ((2.16, MAG), (29.84, CYA)):       # tubes of light up the walls
        for z in (3.4, 9.4, 16.4, 22.6, 27.4): s = 1 if x < 16 else -1; L.box((x, 1.6, z - .07), (x + s * .05, 8.2, z + .07), 'gloss_black', None, bevel=.01, density=.5); L.emit((x + s * .055, 1.7, z + s * .035), (0, 0, -s * .07), (0, 6.4, 0), 'plain', STU, 3.0, c); L.light((x + s * .2, 4.8, z), (.2, 5.6), 44, c, STU, dir=(s, 0, 0))
    for x in (4.0, 10.0, 22.0, 28.0): L.box((x - .07, 1.6, 2.15), (x + .07, 8.2, 2.20), 'gloss_black', None, bevel=.01, density=.5); L.emit((x - .035, 1.7, 2.206), (.07, 0, 0), (0, 6.4, 0), 'plain', STU, 3.0, VIO); L.light((x, 4.8, 2.4), (.2, 5.6), 44, VIO, STU, dir=(0, 0, 1))
    for x in (9, 16, 23): L.light((x, 8.6, 13), (3, 3), 60, (.55, .62, 1.0), STU)

    # ---------------------------------------------------------------- the control room over the door, with the ones who are still watching
    L.box((11.6, 3.7, 2.15), (20.4, 3.95, 4.3), 'steel_dark', 'metal', bevel=.03); L.box((11.6, 6.1, 2.15), (20.4, 6.35, 4.3), 'steel_dark', 'metal', bevel=.03); L.box((11.6, 3.95, 4.18), (20.4, 4.55, 4.3), 'metal_grey', 'metal', bevel=.02)
    for x in (11.6, 14.5, 17.4, 20.28): L.box((x, 3.9, 2.15) if x in (11.6, 20.28) else (x, 3.9, 4.16), (x + .12, 6.15, 4.3), 'steel_dark', 'metal', bevel=.012)
    for i in range(7): L.emit((12.4 + i * 1.12, 4.9 + .1 * (i % 2), 2.17), (.8, 0, 0), (0, .55, 0), 'plain', STU, .35 + .5 * (i % 3 == 0), (.5, .75, 1.0) if i % 3 else (1, .3, .2))
    L.light((16, 5.9, 3.2), (6, .6), 46, (.55, .72, 1.0), STU); sign(L, (16, 3.2, 2.15), (0, 0, 1), 3.4, 'si_air', STU, RED, 40, 1.8)
    L.box((14.9, 0, 2.15), (17.1, 2.35, 2.24), 'steel_dark', 'metal', bevel=.02); [L.box((x0, .02, 2.2), (x1, 2.28, 2.28), 'metal_grey', 'metal', bevel=.015) for x0, x1 in ((14.98, 15.98), (16.02, 17.02))]; [L.tube([(x, .9, 2.32), (x, 1.5, 2.32)], .018, 'brass', None, seg=8) for x in (15.86, 16.14)]
    screen(L, (6.4, 2.6, 29.85), (0, 0, -1), 'scoreboard', STU, k=0); screen(L, (25.6, 2.6, 29.85), (0, 0, -1), 'scoreboard', STU, k=1)
    DR.television(L, (5.0, 0, 21.9), 2.0, STU, power=8) if hasattr(DR, 'television') else None

    show(L, rng); fans(L, rng)

    # ---------------------------------------------------------------- nobody has cleaned up
    WW = Walls(L, ('foam', 'steel_dark'), 5)
    for c, w in (('claw', .9), ('claw', .7), ('eye', .6), ('tally', .8), ('ape', .7)): WW.decal(c, w, w, 1.9, (STU,))
    for _ in range(26): x, z = rng.uniform(3, 29), rng.uniform(3, 22); (floor_decal(L, x, z, rng.uniform(.5, 1.4), str(rng.choice(['stain0', 'stain2', 'ring', 'scorch'])), rng.uniform(0, 6), .002, rng.uniform(.2, .5)) if math.hypot(x - 16, z - 16) > 4.8 and 7.9 < x < 24.1 else None)
    DR.papers(L, 10.2, 7.6, 7, 1.5, rng); DR.papers(L, 22.0, 24.0, 5, 1.0, rng) if False else None; DR.dying(L, rng, 1, (STU,), 6); spawns(L, (16, 16), look=(16, 24)); return done(L, P, Z, 'Studio Nine', gain=2.0, spp=30)
VIO = (.46, .24, 1.0)
if __name__ == '__main__': run(make)
