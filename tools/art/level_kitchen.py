"""The Hot Potato: a diner that has been open all night for thirty years, with a kitchen, a potato store and a cold room, and a way from each of them into the next."""
from games import *
HEAT = (1.0, .50, .16); GAS = (.20, .46, 1.0); FROST = (.60, .84, 1.0); NEON = (1.0, .10, .16); MINT = (.10, 1.0, .68)

def spud(L, c, r, seed, mat='potato', n=14, squash=(1.0, 1.0), surf=None, zone=None, density=.6):
    """A potato: a lump that is nowhere quite round, with eyes in it."""
    g = np.random.default_rng(seed); f = g.uniform(-1, 1, (4, 3)); ph = g.uniform(0, 6.283, 4); c = A(*c); P, N, UV, LM, I = [], [], [], [], []; m = max(6, n // 2)
    def at(u, v): d = A(math.cos(v) * math.cos(u), math.sin(v), math.cos(v) * math.sin(u)); k = 1 + sum(.055 * math.sin(3.1 * (d @ f[i]) + ph[i]) for i in range(4)); return c + d * r * k * A(squash[0], squash[1], 1), d
    for j in range(m + 1):
        for i in range(n + 1): u, v = 2 * math.pi * (i % n) / n, math.pi * (j / m - .5); p, d = at(u, v); P.append(p); N.append(norm(d / A(squash[0], squash[1], 1))); UV.append((i / n * r * 5, j / m * r * 3)); LM.append((i / n, j / m))
    for j in range(m):
        for i in range(n): a = j * (n + 1) + i; b = a + n + 1; I += ([a, b, a + 1] if j else []) + [a + 1, b, b + 1] if j < m - 1 else [a, b, a + 1]
    facing(L, mat, P, N, UV, LM, I, (r * 5 * density, r * 3 * density), zone, surf)
def table(L, x, z, w, d, y=.60, zone=None): L.box((x - w / 2, y - .05, z - d / 2), (x + w / 2, y, z + d / 2), 'enamel', 'wood', bevel=.015); L.box((x - w / 2 - .012, y - .045, z - d / 2 - .012), (x + w / 2 + .012, y - .008, z + d / 2 + .012), 'brushed', None, bevel=.01, density=.5); L.lathe((x, 0, z), [(.26, 0), (.26, .02), (.05, .06), (.05, y - .08), (.16, y - .05)], 'brushed', seg=16, surf='metal', density=.5)
def bottle(L, x, y, z, m): L.lathe((x, y, z), [(.030, 0), (.033, .02), (.031, .11), (.012, .16), (.006, .20), (0, .20)], m, seg=10, density=.4)
def booth(L, x, z, along, w, zone, rng, wall=None):
    """Two red benches with a table between them. along: 'x' if one sits down facing along x."""
    for s in (-1, 1):
        a, b = (s * .62, s * 1.02), (-w / 2, w / 2); bx = lambda p, q, y0, y1, m, sf, bv: (lambda lo, hi: L.box((x + lo[0], y0, z + lo[1]) if along == 'x' else (x + lo[1], y0, z + lo[0]), (x + hi[0], y1, z + hi[1]) if along == 'x' else (x + hi[1], y1, z + hi[0]), m, sf, bevel=bv))((min(p[0], p[1]), q[0]), (max(p[0], p[1]), q[1]))
        bx((s * .52, s * 1.05), b, .0, .24, 'steel_dark', 'metal', .01); bx((s * .50, s * 1.05), b, .24, .40, 'booth', 'fabric', .05); bx((s * 1.02, s * 1.20), b, .12, 1.12, 'booth', 'fabric', .07); bx((s * 1.00, s * 1.22), (b[0] - .02, b[1] + .02), 1.10, 1.15, 'brushed', 'metal', .012)
    (table(L, x, z, .78, w - .12, zone=zone) if along == 'x' else table(L, x, z, w - .12, .78, zone=zone)); u = (0, 1) if along == 'x' else (1, 0); e = w / 2 - .22
    for k, m in enumerate(('metal_red', 'paint_yellow')): bottle(L, x + u[0] * e + .05 * k * (u[1] or 1), .60, z + u[1] * e + .05 * k * u[0], m)
    if rng.random() < .75: a = rng.uniform(-.3, .3); px, pz = x + u[0] * a + .16 * u[1], z + u[1] * a + .16 * u[0]; L.lathe((px, .60, pz), [(.11, 0), (.13, .012), (.09, .010), (0, .009)], 'chalk', seg=18, density=.4); spud(L, (px, .645, pz), .045, int(px * 97 + pz * 13), n=8, squash=(1.4, .9)) if rng.random() < .8 else None
def pendant(L, x, z, h, top, zone, col=TUNG, pw=150, mat='metal_red', r=.25): L.lathe((x, h, z), [(r, 0), (r * .9, .09), (r * .4, .24), (.04, .30), (0, .31)], mat, seg=18); L.tube([(x, h + .3, z), (x, top, z)], .009, 'steel_dark', None, seg=5, density=.3); L.emit((x - r * .5, h + .02, z - r * .5), (r, 0, 0), (0, 0, r), 'plain', zone, 4.5, col); L.light((x, h - .02, z), (r * 1.6, r * 1.6), pw, col, zone)
def sack(L, x, y, z, r, seed, top=True):
    g = np.random.default_rng(seed); k = g.uniform(.9, 1.1); spud(L, (x, y + r * .80, z), r, seed, 'sack', 14, (1.0 * k, .98), 'fabric', density=.8)
    if top: L.lathe((x, y + r * 1.62, z), [(r * .50, 0), (r * .22, .07), (r * .30, .17), (r * .42, .21), (r * .20, .15), (0, .15)], 'sack', seg=12, density=.6)
def crate(L, x, y, z, yaw, seed, fill=True):
    R = roty(yaw); at = lambda p: A(x, y, z) + R @ A(*p); B = lambda a, b: (lambda c, h: L.box(c - h, c + h, 'plank', 'wood', bevel=.008, R=R, at=c, density=.7))(at((A(*a) + A(*b)) / 2), (A(*b) - A(*a)) / 2)
    for s in (-1, 1):
        for k in range(3): B((-.42, .03 + .13 * k, s * .30 - .012), (.42, .13 + .13 * k, s * .30 + .012)); B((s * .42 - .012, .03 + .13 * k, -.30), (s * .42 + .012, .13 + .13 * k, .30))
    B((-.42, 0, -.30), (.42, .03, .30))
    if fill:
        g = np.random.default_rng(seed); L.quad(at((-.40, .27, .28)), R @ A(.80, 0, 0), R @ A(0, 0, -.56), 'potato', None, split=False, density=.5)
        for i in range(4):
            for j in range(3): spud(L, at((-.30 + .20 * i + g.uniform(-.03, .03), .30 + g.uniform(0, .05), -.19 + .19 * j + g.uniform(-.03, .03))), g.uniform(.085, .11), seed * 17 + i * 3 + j, n=8, squash=(1.25, .92), density=.5)

def range_(L, x, z, zone, lit=True, w=1.5):
    """A black stove against the north wall: an oven with a glass door, and blue rings on top."""
    L.box((x - w / 2, .08, z), (x + w / 2, .86, z + .78), 'gloss_black', 'metal', bevel=.02); L.box((x - w / 2, .86, z), (x + w / 2, .91, z + .80), 'brushed', 'metal', bevel=.012); L.box((x - w / 2, .91, z), (x + w / 2, 1.16, z + .07), 'brushed', 'metal', bevel=.012); L.box((x - w / 2 + .1, .20, z + .775), (x + w / 2 - .1, .66, z + .81), 'steel_dark', None, bevel=.012)
    L.emit((x - w / 2 + .22, .28, z + .814), (w - .44, 0, 0), (0, .28, 0), 'plain', zone, 1.7 if lit else .05, HEAT); L.tube([(x - w / 2 + .15, .71, z + .86), (x + w / 2 - .15, .71, z + .86)], .016, 'brushed', None, seg=8); [L.lathe((x - w / 2 + .18 + k * (w - .36) / 4, .79, z + .79), [(0, -.02), (.03, -.02), (.03, .02), (0, .02)], 'metal_red', seg=10, density=.3) for k in range(5)]
    if lit: L.light((x, .42, z + .95), (w * .7, .3), 60, HEAT, zone, dir=(0, -.15, 1))
    for i, (dx, dz) in enumerate(((-w * .27, .24), (w * .27, .24), (-w * .27, .56), (w * .27, .56))):
        c = (x + dx, .912, z + dz); L.lathe(c, [(.13, 0), (.13, .012), (.10, .014), (.10, 0)], 'gloss_black', seg=16, density=.4)
        if lit and i != 1:
            for k in range(6): a = k * math.pi / 3; p = A(*c) + A(math.cos(a) * .075, .012, math.sin(a) * .075); u = A(-math.sin(a), 0, math.cos(a)) * .022; L.emissive.append(dict(P=[p - u, p + u, p + A(0, .055, 0), p + A(0, .055, 0)], N=A(math.cos(a), 0, math.sin(a)), tex='plain', zone=zone, strength=3.2, color=GAS)); L.emissive.append(dict(P=[p + u, p - u, p + A(0, .055, 0), p + A(0, .055, 0)], N=-A(math.cos(a), 0, math.sin(a)), tex='plain', zone=zone, strength=3.2, color=GAS))
def pot(L, x, y, z, r, h, m='brushed', lid=True): L.lathe((x, y, z), [(r * .96, 0), (r, .02), (r, h), (r * 1.04, h + .008), (r * .97, h + .008)] + ([(r * .8, h + .03), (.03, h + .05), (.03, h + .08), (0, h + .085)] if lid else [(r * .97, .03), (0, .03)]), m, seg=18, surf='metal', density=.7); [L.tube([(x + s * r, y + h * .72, z - .05), (x + s * (r + .05), y + h * .75, z - .04), (x + s * (r + .05), y + h * .75, z + .04), (x + s * r, y + h * .72, z + .05)], .008, m, None, seg=5, density=.3) for s in (-1, 1)]
def pan(L, x, y, z, r, a=0.0):
    """Hanging from a hook by its handle."""
    L.tube([(x, y, z), (x, y - .22, z)], .010, 'gloss_black', None, seg=6, density=.4); q = A(x, y - .22 - r, z); f = A(math.sin(a), 0, math.cos(a)); L.tube([q - f * .02, q + f * .02], r, 'gloss_black', None, seg=18, radii=[r * .86, r], caps=False, density=.5); L.disc(q - f * .02, -f, r * .86, 'gloss_black', 18, density=.5); L.disc(q - f * .012, f, r * .87, 'gloss_black', 18, density=.5)
def counter(L, x0, x1, z0, z1, y=.88, shelf=True):
    L.box((x0, y - .05, z0), (x1, y, z1), 'brushed', 'metal', bevel=.012)
    for x in (x0 + .06, x1 - .06):
        for z in (z0 + .06, z1 - .06): L.tube([(x, 0, z), (x, y - .05, z)], .028, 'brushed', 'metal', seg=8, cseg=4, density=.4)
    if shelf: L.box((x0 + .03, .26, z0 + .03), (x1 - .03, .30, z1 - .03), 'brushed', 'metal', bevel=.01)

def neon(L, pts, zone, c, strength=1.5, w=.022, n=(0, 0, 1), power=0.0):
    """A glass tube that glows, along a row of points. n: the way it faces."""
    n = norm(A(*n)); pts = [A(*p) for p in pts]; L.tube([p - n * .035 for p in pts], .012, 'gloss_black', None, seg=4, density=.2)
    for a, b in zip(pts, pts[1:]):
        t = norm(b - a); u = np.cross(n, t) * w; e = t * w * .4
        for k, (g, v, o) in enumerate(((1.0, strength, .012), (.26, strength * 1.9, .016))):      # the coloured gas, and the thin hot line down the middle of it: any stronger and the colour burns out to white
            q = [a - u * g + n * o - e, b - u * g + n * o + e, b + u * g + n * o + e, a + u * g + n * o - e]; q = q if np.cross(q[1] - q[0], q[3] - q[0]) @ n > 0 else q[::-1]; L.emissive.append(dict(P=q, N=n, tex='plain', zone=zone, strength=v, color=c if not k else tuple(.55 + .45 * h for h in c)))
    if power: m = (pts[0] + pts[-1]) / 2 + n * .25; l = float(np.linalg.norm(pts[-1] - pts[0])); L.light(m, (.2, .2) if l < .3 else (.3, .3), power, c, zone, 'point')
def jukebox(L, x, z, yaw, zone):
    """It knows one song. Nobody has put a coin in it for thirty years."""
    R = roty(yaw); at = lambda a, y, b: A(x, y, z) + R @ A(a, 0, b); f = R @ A(0, 0, 1); B = lambda a, b, m, bv=.02, sf='metal': (lambda c, h: L.box(c - h, c + h, m, sf, bevel=bv, R=R, at=c, density=.8))(at(*(A(*a) + A(*b)) / 2), (A(*b) - A(*a)) / 2)
    B((-.56, 0, -.36), (.56, 1.15, .30), 'paint_brown', .03, 'wood'); L.tube([at(0, 1.12, -.36), at(0, 1.12, .30)], .56, 'paint_brown', 'wood', seg=28, caps=True, density=.7); B((-.44, .12, .28), (.44, .66, .33), 'gloss_black', .012); [B((-.40, .17 + k * .095, .32), (.40, .215 + k * .095, .345), 'brass', .008) for k in range(5)]; B((-.46, .72, .28), (.46, 1.02, .345), 'brushed', .012)
    for k in range(18): B((-.42 + .049 * k * 1.0, .80, .34), (-.386 + .049 * k, .86, .36), 'chalk' if k % 3 else 'toy_red', .004, None)
    L.disc(at(0, 1.18, .315), f, .36, 'enamel', 26, density=.6); L.disc(at(0, 1.18, .325), f, .30, 'gloss_black', 26, density=.6); L.disc(at(0, 1.18, .333), f, .09, 'toy_red', 16, density=.4)
    for r, c in ((.52, NEON), (.45, AMB), (.39, MINT)): neon(L, [at(-r, .74, .325)] + [at(-r * math.cos(t), 1.14 + r * math.sin(t), .325) for t in np.linspace(0, math.pi, 15)] + [at(r, .74, .325)], zone, c, 1.35, .026, f)
    L.light(at(0, 1.2, .75), (.7, .9), 130, (1, .42, .34), zone, dir=tuple(f))
def burger(L, x, z, r):
    """Bigger than anybody who ever ordered one. It is made of painted plaster and it is easy to climb."""
    k = lambda y, pr, m, sg=30, sf='wood': L.lathe((x, y, z), [(a * r, b * r) for a, b in pr], m, seg=sg, surf=sf, density=.7)
    k(0, [(.80, 0), (.96, .06), (1.0, .20), (.96, .28), (0, .30)], 'bun'); k(.34 * r, [(.0, -.04), (.97, -.06), (1.03, .04), (1.0, .15), (.0, .18)], 'patty', 34)
    for j in range(2): P = []; n = 46; [P.append((math.cos(2 * math.pi * i / n) * r * (1.02 + .07 * math.sin(i * 2.1 + j)), (.285 + .24 * j) * r + .035 * r * math.sin(i * 1.7 + 2 * j), math.sin(2 * math.pi * i / n) * r * (1.02 + .07 * math.sin(i * 2.1 + j)))) for i in range(n + 1)]; L.tube([A(x, 0, z) + A(*p) for p in P], .050 * r, 'toy_green' if j == 0 else 'toy_yellow', 'wood', seg=6, cseg=4, density=.5)
    k(.50 * r, [(0, 0), (.99, .0), (1.0, .07), (.97, .10), (0, .11)], 'toy_red'); k(.60 * r, [(.94, 0), (1.03, .06), (1.02, .20), (.90, .40), (.68, .56), (.36, .66), (0, .69)], 'bun', 34)
    g = np.random.default_rng(6)
    for _ in range(54): a, t = g.uniform(0, 6.283), g.uniform(.15, 1.35); q = A(x, .60 * r, z) + A(math.cos(a) * math.sin(t) * 1.0, .06 + .625 * math.cos(t), math.sin(a) * math.sin(t) * 1.0) * r; L.lathe(q, [(0, -.01), (.030 * r, .004), (0, .022)], 'cream', seg=6, density=.2)
    L.tube([(x, 1.27 * r, z), (x + .06, 1.27 * r + .95, z)], .018, 'plank', 'climb', seg=6, cseg=5, density=.4); L.patch('toy_red', [(x + .055, 1.27 * r + .92, z), (x + .035, 1.27 * r + .62, z), (x + .035, 1.27 * r + .77, z + .48)], [A(1, 0, 0)] * 3, [(0, 0), (0, .2), (.3, .1)], [(0, 0), (0, 1), (1, .5)], [0, 2, 1], (.3, .3), 1); L.patch('toy_red', [(x + .055, 1.27 * r + .92, z), (x + .035, 1.27 * r + .62, z), (x + .035, 1.27 * r + .77, z + .48)], [A(-1, 0, 0)] * 3, [(0, 0), (0, .2), (.3, .1)], [(0, 0), (0, 1), (1, .5)], [0, 1, 2], (.3, .3), 1)
def shake(L, x, z, h):
    """A milkshake you could drown in."""
    T = lambda pr, m, sg=28, sf='wood': L.lathe((x, 0, z), [(a * h, b * h) for a, b in pr], m, seg=sg, surf=sf, density=.7)
    T([(.21, 0), (.22, .02), (.20, .05), (.07, .08), (.06, .13)], 'enamel'); T([(.06, .13), (.15, .20), (.18, .30), (.215, .62), (.225, .66)], 'toy_pink'); T([(.225, .66), (.245, .665), (.245, .70), (.225, .705)], 'enamel')
    for k, (r, y) in enumerate(((.20, .70), (.165, .76), (.12, .81))): L.lathe((x + .01 * k, y * h, z), [(0, 0), (r * h, .0), (r * h * 1.06, .03 * h), (r * h * .86, .07 * h), (0, .085 * h)], 'cream', seg=22, surf='wood', density=.6)
    L.lathe((x, .875 * h, z), [(0, 0), (.034 * h, .012 * h), (.040 * h, .036 * h), (.030 * h, .062 * h), (0, .072 * h)], 'toy_red', seg=14, density=.5)
    a, b = A(x + .07 * h, .66 * h, z), A(x + .20 * h, 1.16 * h, z + .05 * h); [L.tube([a + (b - a) * (k / 6), a + (b - a) * ((k + 1) / 6)], .020 * h, 'toy_red' if k % 2 else 'cream', 'climb', seg=10, cseg=6, caps=k == 5, density=.4) for k in range(6)]
def night_shift(L, pr, rng):
    """After dark: neon along the ceiling and under the counters, two islands full of pie, and the things that stood on the roof once."""
    y = 4.34; h = [(2.35, 29.65), (29.65, 29.65), (29.65, 14.35)]
    for (a, b), n, c in ((((2.24, y, 14.5), (2.24, y, 29.7)), (1, 0, 0), NEON), (((2.3, y, 29.76), (29.7, y, 29.76)), (0, 0, -1), MINT), (((29.76, y, 29.7), (29.76, y, 14.5)), (-1, 0, 0), NEON), (((8.3, y, 10.24), (23.7, y, 10.24)), (0, 0, 1), MINT)):
        neon(L, [a, b], 1, c, 1.45, .034, n); neon(L, [A(*a) - A(0, .13, 0), A(*b) - A(0, .13, 0)], 1, c, 1.0, .016, n); d = A(*b) - A(*a); l = float(np.linalg.norm(d)); m = int(l / 2.6)
        for k in range(m): p = A(*a) + d * (k + .5) / m + A(*n) * .32; L.light(p, (.9, .25), 62, c, 1, dir=tuple(A(*n) + A(0, -.55, 0)))
    for x0, x1, z0, z1 in ((9.0, 9.9, 13.6, 18.4), (22.1, 23.0, 13.6, 18.4)):
        L.box((x0, 0, z0), (x1, .90, z1), 'pooltile_aqua', 'tile', bevel=.03); L.box((x0 - .10, .90, z0 - .10), (x1 + .10, .97, z1 + .10), 'enamel', 'tile', bevel=.02); [L.box((x0 - .115, .905, z0 - .115), (x0 - .095, .965, z1 + .115), 'brushed', None, density=.4), L.box((x1 + .095, .905, z0 - .115), (x1 + .115, .965, z1 + .115), 'brushed', None, density=.4)]; c = (x0 + x1) / 2
        for s, x in ((-1, x0), (1, x1)): neon(L, [(x + s * .025, .80, z0 + .1), (x + s * .025, .80, z1 - .1)], 1, NEON, 1.4, .022, (s, 0, 0)); [L.light((x + s * .22, .66, z), (.2, 1.2), 24, NEON, 1, dir=(s, -.5, 0)) for z in (z0 + 1.2, z1 - 1.2)]; [stool_(L, x + s * .62, z) for z in np.arange(z0 + .5, z1, .95)]
        for z in (z0 + 1.0, (z0 + z1) / 2, z1 - 1.0):       # pies under glass bells
            L.lathe((c, .97, z), [(.05, 0), (.05, .10), (.24, .115), (.25, .13), (0, .13)], 'brushed', seg=20, density=.5); m = ('toy_red', 'patty', 'toy_pink')[int(z * 7) % 3]; L.lathe((c, 1.10, z), [(.16, 0), (.215, .07), (.195, .085), (0, .088)], 'bun', seg=22, density=.6); L.lathe((c, 1.180, z), [(.185, 0), (.15, .020), (0, .026)], m, seg=20, density=.5)
            for k in range(7): a = k * .898; L.lathe((c + math.cos(a) * .125, 1.19, z + math.sin(a) * .125), [(0, 0), (.026, .008), (0, .040)], 'cream', seg=7, density=.2)
        pendants = [pendant(L, c, z, 2.45, 4.6, 1, TUNG, 150, 'toy_red', .24) for z in (z0 + 1.0, z1 - 1.0)]
    jukebox(L, 29.25, 15.3, -math.pi / 2, 1); burger(L, 9.1, 24.9, 1.05); shake(L, 22.9, 25.0, 2.35); L.light((9.1, 3.9, 24.9), (.5, .5), 190, (1, .82, .60), 1); L.light((22.9, 3.9, 25.0), (.5, .5), 190, (1, .70, .74), 1)
    for x in (8.0, 16.0, 24.0): L.box((x - .07, 4.36, 14.2 if x < 8.1 or x > 23.9 else 10.2), (x + .07, 4.60, 29.85), 'brushed', None, bevel=.02, density=.4)
def stool_(L, x, z): L.lathe((x, 0, z), [(.20, 0), (.20, .02), (.04, .06), (.04, .50), (.16, .52), (.195, .56), (.185, .62), (0, .64)], 'booth', seg=16, surf='metal', density=.5)
MATS.update(bun=dict(tex='plaster', tint=(1.05, .60, .24), rough=-.22), patty=dict(tex='plaster', tint=(.26, .13, .075), rough=-.05), navy=dict(tex='plaster', tint=(.085, .115, .165), rough=-.1)); UVS.update(bun=1.4, patty=1.0, navy=2.4)

def make():
    L = Level('kitchen', UVS); P = Plan(16, 16); rng = np.random.default_rng(17); pr = L.prop; DIN, KIT, PAN, CLD = 1, 2, 3, 4
    t = dict(wall='plaster_warm', wsurf='concrete', floor='checker', fsurf='tile', ceil='ceiltile_d', trim='brushed', base=(.12, 'gloss_black'), casing=True, fog=.012, fogColor=(.105, .062, .036), ambience='hum', reverb='hall')
    Z = {DIN: dict(t, name='The Hot Potato', h=4.6, ceil='navy', dado=(1.25, 'pooltile_aqua', 'brushed'), cap='brushed', panel='pooltile_aqua'), KIT: dict(t, name='The Kitchen', h=4.0, wall='pooltile', wsurf='tile', floor='terrazzo_dark', dado=(2.2, 'pooltile', 'metal_red'), base=None, reverb='metal', fog=.018, fogColor=(.12, .075, .045), ambience='machine'), PAN: dict(t, name='The Potato Store', h=3.4, wall='brick_cream', floor='plank', fsurf='wood', ceil='plank', trim='paint_brown', base=None, reverb='room', fog=.020, fogColor=(.075, .050, .028), ambience='dark'),
         CLD: dict(t, name='The Cold Room', h=3.2, wall='metal_cream', wsurf='metal', floor='poolfloor', ceil='metal_cream', base=None, trim='brushed', reverb='metal', fog=.030, fogColor=(.085, .130, .165), ambience='drip')}
    L.zdefs = Z; P.room(1, 7, 15, 15, DIN); P.z[5:7, 4:12] = DIN; P.room(4, 1, 12, 5, KIT); P.room(12, 1, 15, 7, PAN); P.room(1, 1, 4, 7, CLD); D = P.wall
    for z in (5, 6): D(4, z, 4, z + 1); D(12, z, 12, z + 1)
    for x in range(4, 12): D(x, 7, x + 1, 7, None); D(x, 5, x + 1, 5)
    D(4, 5, 5, 5, 'wide'); D(11, 5, 12, 5, 'wide')
    for x in (6, 7, 8, 9): D(x, 5, x + 1, 5, 'half')          # the hatch: food comes over it, and so can you
    D(4, 2, 4, 3, 'wide'); D(12, 2, 12, 3, 'wide'); D(2, 7, 3, 7, 'wide'); D(13, 7, 14, 7, 'wide')
    P.build(L, Z, t=.30); C = A(16, 0, 16)

    # ---------------------------------------------------------------- the middle of the diner
    L.lathe(C, [(3.72, 0), (3.72, .006), (3.60, .006), (3.60, 0)], 'metal_red', seg=64, density=.7); L.lathe(C, [(3.48, 0), (3.48, .006), (3.42, .006), (3.42, 0)], 'brass', seg=64, density=.7)
    # the big one, turning over everybody's head on a chain. It smiles
    q = A(16, 3.28, 16); spud(L, q, .60, 77, n=26, squash=(1.42, .92)); LX.chain(L, 16, 16, 3.72, 4.6, .05); f = A(0, 0, 1)
    for s in (-1, 1):
        for sg in (1, -1): e = q + A(s * .26, .13, sg * .54); L.lathe(e, [(0, -.085), (.07, -.05), (.085, 0), (.07, .05), (0, .085)], 'chalk', seg=14, density=.6); L.lathe(e + A(0, 0, sg * .062), [(0, -.035), (.03, -.02), (.035, 0), (.03, .02), (0, .035)], 'gloss_black', seg=10, density=.4); L.tube([e + A(-.13 * 1, .13 + .03 * s, sg * .02), e + A(.13, .13 - .03 * s, sg * .02)], .018, 'paint_brown', None, seg=6, density=.4)
    for sg in (1, -1): L.tube([q + A(x, -.10 - .16 * math.cos(x * 3.4) + .02, sg * (.60 - .42 * x * x)) for x in np.linspace(-.40, .40, 11)], .030, 'gloss_black', None, seg=7, density=.5); [L.box(q + A(x - .022, -.20 - .10 * math.cos(x * 3.4) + .06, sg * (.612 - .42 * x * x) - .012), q + A(x + .022, -.14 - .10 * math.cos(x * 3.4) + .06, sg * (.612 - .42 * x * x) + .012), 'chalk', None, bevel=.006, density=.4) for x in np.linspace(-.30, .30, 7)]
    L.lathe(q + A(0, .50, 0), [(.40, 0), (.40, .03), (.24, .04), (.22, .34), (0, .34)], 'gloss_black', seg=22, density=.7); L.lathe(q + A(0, .54, 0), [(.245, 0), (.245, .06)], 'metal_red', seg=22, density=.5)
    for a in range(8): d = A(math.cos(a * math.pi / 4), 0, math.sin(a * math.pi / 4)); L.emit(q + A(0, .92, 0) + d * .30 - A(-d[2], 0, d[0]) * .03, A(-d[2], 0, d[0]) * .06, A(0, .06, 0), 'plain', DIN, 4, TUNG) if np.cross(A(-d[2], 0, d[0]), A(0, 1, 0)) @ d > 0 else L.emit(q + A(0, .92, 0) + d * .30 + A(-d[2], 0, d[0]) * .03, -A(-d[2], 0, d[0]) * .06, A(0, .06, 0), 'plain', DIN, 4, TUNG)
    for a in range(6): u = a * math.pi / 3 + .3; pendant(L, 16 + math.cos(u) * 3.1, 16 + math.sin(u) * 3.1, 3.05, 4.6, DIN, TUNG, 210, 'metal_red', .28)
    for x, z in ((11.2, 11.4), (20.8, 11.4), (10.6, 20.6), (21.4, 20.6)):
        L.lathe((x, 0, z), [(.36, 0), (.36, .02), (.06, .07), (.06, .60)], 'brushed', seg=18, surf='metal', density=.6); L.lathe((x, .60, z), [(.60, 0), (.62, .02), (.60, .05), (0, .05)], 'enamel', seg=30, surf='wood'); [L.lathe((x + math.cos(a) * .98, 0, z + math.sin(a) * .98), [(.17, 0), (.17, .02), (.035, .05), (.035, .38), (.18, .40), (.20, .44), (.18, .50), (0, .52)], 'booth' if k_ % 2 else 'metal_red', seg=16, surf='fabric', density=.6) for k_, a in enumerate((.4, 2.0, 3.6, 5.2))]
        bottle(L, x + .1, .65, z, 'metal_red'); bottle(L, x - .05, .65, z + .1, 'paint_yellow'); pendant(L, x, z, 2.6, 4.6, DIN, TUNG, 95, 'metal_green', .22)

    # ---------------------------------------------------------------- booths along the windows, with a low wall behind them to jump over
    for z in (18.2, 21.2, 24.2): booth(L, 3.75, z, 'z', 2.9, DIN, rng); booth(L, 28.25, z, 'z', 2.9, DIN, rng)
    for x in (9.0, 12.5, 19.5, 23.0): booth(L, x, 28.3, 'x', 2.7, DIN, rng)
    for x in (5.7, 26.3): L.box((x - .10, 0, 16.7), (x + .10, 1.0, 25.7), 'pooltile_aqua', 'tile', bevel=.02); L.box((x - .14, 1.0, 16.66), (x + .14, 1.05, 25.74), 'brushed', 'metal', bevel=.012); [L.tube([(x, 1.05, z), (x, 4.6, z)], .045, 'brushed', 'climb', seg=10, cseg=6) for z in (16.8, 25.6)]
    def pane(o, u, n, h=1.75):
        """A shop window with the night outside, and rain that has dried on it."""
        o, u, n = A(*o), A(*u), A(*n); w = np.linalg.norm(u); ud = u / w; L.quad(o, u, (0, h, 0), 'night_glass', None, split=False, density=.8)
        for a in (0, .5, 1): c = o + u * a + n * .03; L.box(np.minimum(c - ud * .045 - n * .03, c + ud * .045 + n * .03), np.maximum(c - ud * .045 - n * .03, c + ud * .045 + n * .03) + A(0, h, 0), 'brushed', None, bevel=.01, density=.6)
        for y in (0, h): c = o + A(0, y, 0) + n * .03; L.box(np.minimum(c - n * .03, c + u + n * .03) - A(0, .045, 0), np.maximum(c - n * .03, c + u + n * .03) + A(0, .045, 0), 'brushed', None, bevel=.01, density=.6)
        L.light(o + u / 2 + A(0, h / 2, 0) + n * .3, (w * .8, h * .8), 26, (.40, .56, 1.0), DIN, dir=tuple(n))
    for z in (18.2, 21.2, 24.2): pane((2.17, 1.45, z + 1.25), (0, 0, -2.5), (1, 0, 0)); pane((29.83, 1.45, z - 1.25), (0, 0, 2.5), (-1, 0, 0))
    for x in (9.0, 12.5, 19.5, 23.0): pane((x + 1.25, 1.45, 29.83), (-2.5, 0, 0), (0, 0, -1)); pendant(L, x, 28.3, 1.75, 4.6, DIN, TUNG, 60, 'metal_red', .17)
    for z in (18.2, 21.2, 24.2): pendant(L, 3.75, z, 1.75, 4.6, DIN, TUNG, 60, 'metal_red', .17); pendant(L, 28.25, z, 1.75, 4.6, DIN, TUNG, 60, 'metal_red', .17)
    L.box((14.86, 0, 29.72), (17.14, 2.42, 29.85), 'brushed', 'metal', bevel=.02); [L.box((a, .03, 29.66), (b, 2.34, 29.75), 'metal_red', 'metal', bevel=.02) for a, b in ((14.95, 15.97), (16.03, 17.05))]; [L.quad((b, 1.05, 29.652), (a - b, 0, 0), (0, 1.1, 0), 'night_glass', None, split=False) for a, b in ((15.12, 15.80), (16.20, 16.88))]; [L.tube([(x, .75, 29.60), (x, 1.45, 29.60)], .02, 'brass', None, seg=8) for x in (15.88, 16.12)]
    sign(L, (16, 2.92, 29.85), (0, 0, -1), 3.6, 'hp_night', DIN, MINT, 40, 1.6)

    # ---------------------------------------------------------------- the counter and the name over it
    for x0, x1 in ((12.2, 19.8),): L.box((x0, 0, 10.95), (x1, .92, 11.45), 'pooltile_aqua', 'tile', bevel=.02); L.box((x0 - .08, .92, 10.85), (x1 + .08, .98, 11.62), 'enamel', 'tile', bevel=.02); L.box((x0 - .09, .925, 10.84), (x1 + .09, .965, 11.63), 'brushed', None, bevel=.01, density=.6); L.tube([(x0, .20, 11.68), (x1, .20, 11.68)], .025, 'brass', 'metal', seg=8)
    for x in np.arange(12.9, 19.6, 1.24): L.lathe((x, 0, 12.35), [(.21, 0), (.21, .02), (.04, .06), (.04, .52), (.17, .54), (.20, .58), (.19, .64), (0, .66)], 'booth', seg=18, surf='fabric', density=.7); L.lathe((x, .535, 12.35), [(.195, 0), (.21, .02), (.195, .04)], 'brushed', seg=18, density=.4)
    pr('CashRegister_01', (12.8, .98, 11.2), math.pi + .15); pr('Television_01', (19.2, .98, 11.2), .3, .7); sign(L, (16, 3.55, 10.15), (0, 0, 1), 6.4, 'hp_title', DIN, NEON, 150, 1.9)
    for x in (10.2, 21.8): screen(L, (x, 3.18, 10.15), (0, 0, 1), 'scoreboard', DIN, 2.3, 1.38, k=0 if x < 16 else 1)
    for x in (13.0, 14.5, 16.0, 17.5, 19.0): L.lathe((x, 2.30, 10.0), [(.15, 0), (.13, .06), (.05, .16), (0, .17)], 'brushed', seg=14); L.tube([(x, 2.46, 10.0), (x, 3.0, 10.0)], .010, 'brushed', None, seg=5); L.emit((x - .06, 2.31, 9.94), (.12, 0, 0), (0, 0, .12), 'plain', KIT, 6, HEAT); L.light((x, 2.28, 10.0), (.2, .2), 34, HEAT, KIT)
    for k, x in enumerate((12.7, 13.6, 14.6, 15.6, 16.8, 17.7, 18.9)): L.lathe((x, 1.08, 9.96), [(.12, 0), (.14, .012), (.10, .010), (0, .009)], 'chalk', seg=16, density=.4); [spud(L, (x + dx, 1.125, 9.96 + dz), .045, k * 5 + i, n=8, squash=(1.4, .9)) for i, (dx, dz) in enumerate(((0, 0), (.06, .05), (-.05, .06))[:1 + k % 3])]
    pr('ArmChair_01', (0, -9, 0)) if False else None
    # the one who greets you at the door
    mx, mz = 5.9, 28.4; L.lathe((mx, 0, mz), [(.62, 0), (.62, .10), (.54, .14), (0, .14)], 'metal_red', seg=28, surf='metal'); spud(L, (mx, 1.02, mz), .56, 5, n=24, squash=(.98, 1.42), surf='default'); yw = 2.6; R = roty(yw); at = lambda p: A(mx, 0, mz) + R @ A(*p)
    for s in (-1, 1): e = at((s * .19, 1.36, .43)); L.lathe(e, [(0, -.10), (.08, -.06), (.10, 0), (.08, .06), (0, .10)], 'chalk', seg=14); L.lathe(e + R @ A(0, 0, .075), [(0, -.045), (.04, -.025), (.045, 0), (.04, .025), (0, .045)], 'gloss_black', seg=10, density=.4); L.tube([at((s * .50, 1.12, .05)), at((s * .84, 1.16, .18)), at((s * .92, 1.50, .30))], .045, 'gloss_black', None, seg=8, bend=.15); L.lathe(at((s * .92, 1.49, .30)), [(0, 0), (.07, .02), (.09, .09), (.07, .16), (0, .19)], 'chalk', seg=12); L.lathe(at((s * .24, .10, .12)), [(.13, 0), (.16, .05), (.13, .14), (.07, .2), (.07, .36)], 'gloss_black', seg=12, density=.6)
    L.tube([at((x, 1.02 + .55 * x * x, .56 - .55 * x * x)) for x in np.linspace(-.30, .30, 9)], .028, 'gloss_black', None, seg=7); [L.box(at((x, 1.055 + .55 * x * x, .565 - .55 * x * x)) - A(.02, .028, .02), at((x, 1.055 + .55 * x * x, .565 - .55 * x * x)) + A(.02, .028, .02), 'chalk', None, bevel=.006, density=.3) for x in np.linspace(-.22, .22, 6)]
    L.lathe((mx, 1.74, mz), [(.42, 0), (.42, .03), (.25, .04), (.23, .40), (0, .40)], 'gloss_black', seg=22, surf='default'); L.lathe((mx, 1.78, mz), [(.255, 0), (.255, .07)], 'metal_red', seg=22, density=.5); L.light((mx + .8, 2.6, mz - 1.4), (.5, .5), 60, TUNG, DIN, dir=(-.4, -1, .6))

    # ---------------------------------------------------------------- the kitchen
    for x, on in ((10.2, True), (11.75, True), (13.3, True), (18.7, True), (20.25, False), (21.8, True)): range_(L, x, 2.17, KIT, on)
    counter(L, 14.1, 17.9, 2.17, 2.95, shelf=True); pr('CoffeeCart_01', (8.75, 0, 8.0), math.pi / 2, 1.0) if False else None
    for x, m in ((14.5, 'brushed'), (15.1, 'brushed'), (17.4, 'brushed')): pot(L, x, .88, 2.55, .19, .24, m)
    for x, z, r, h in ((9.8, 2.42, .15, .16), (11.35, 2.74, .17, .20), (12.15, 2.42, .13, .14), (13.7, 2.74, .19, .26), (18.3, 2.42, .16, .18), (22.2, 2.74, .19, .24)): pot(L, x, .926, z, r, h)
    for x0, x1 in ((9.4, 14.1), (17.9, 22.6)):      # hoods over the stoves, and what leads the steam away
        L.box((x0, 2.05, 2.16), (x1, 2.45, 3.25), 'brushed', 'metal', bevel=.02); L.box((x0 + .5, 2.45, 2.16), (x1 - .5, 3.2, 2.85), 'brushed', 'metal', bevel=.02); L.box((x0 + .08, 2.02, 2.24), (x1 - .08, 2.06, 3.17), 'gloss_black', None, skip='y+', density=.6)
        for x in np.arange(x0 + .8, x1 - .3, 1.5): L.emit((x - .25, 2.018, 2.65), (.5, 0, 0), (0, 0, .10), 'plain', KIT, 4, TUNG); L.light((x, 2.0, 2.7), (.6, .2), 34, TUNG, KIT)
        c = (x0 + x1) / 2; L.tube([(c, 3.15, 2.5), (c, 3.55, 2.5), (c, 3.55, 9.0)], .24, 'brushed', 'climb', seg=16, bend=.35, cseg=8); [L.tube([(c, 3.55, z), (c, 3.55, z + .05)], .265, 'brushed', None, seg=16, density=.4) for z in (4.0, 6.0, 8.0)]
    for x0, x1 in ((10.4, 14.4), (17.6, 21.6)):     # two islands to run around
        counter(L, x0, x1, 5.35, 6.65, .86); c = (x0 + x1) / 2
        for s in (-1, 1): L.tube([(x0 + .1, 1.98, 6.0 + s * .42), (x1 - .1, 1.98, 6.0 + s * .42)], .022, 'brushed', 'climb', seg=8, cseg=5)
        for x in (x0 + .1, x1 - .1): L.tube([(x, 1.98, 5.58), (x, 1.98, 6.42)], .022, 'brushed', None, seg=8); [L.tube([(x, 1.98, 6 + s * .42), (x, 4.0, 6 + s * .42)], .012, 'brushed', None, seg=5, density=.4) for s in (-1, 1)]
        for k, x in enumerate(np.arange(x0 + .5, x1 - .3, .52)): pan(L, x, 1.97, 6.0 + (.42 if k % 2 else -.42), (.13, .16, .11)[k % 3], .3 * (k % 3 - 1))
        for x, z, r, h in ((x0 + .5, 5.8, .20, .26), (x1 - .7, 6.2, .24, .34)): pot(L, x, .86, z, r, h, lid=x < c)
        L.box((c - .45, .86, 5.75), (c + .15, .89, 6.15), 'plank', 'wood', bevel=.01); [spud(L, (c - .35 + .13 * k, .935, 5.9 + .05 * (k % 2)), .05, 300 + k + int(x0), n=9, squash=(1.35, .9)) for k in range(4)]
        L.box((x0 + 1.1, 3.90, 5.7), (x1 - 1.1, 3.97, 6.3), 'metal_cream', None, bevel=.015); L.emit((x0 + 1.2, 3.895, 5.8), (x1 - x0 - 2.4, 0, 0), (0, 0, .4), 'plain', KIT, 2.4, (1, .93, .80)); L.light((c, 3.88, 6.0), (1.6, .4), 190, (1, .92, .78), KIT)
    for x in (9.2, 16.0, 22.8): L.box((x - .6, 3.90, 7.7), (x + .6, 3.97, 8.2), 'metal_cream', None, bevel=.015); L.emit((x - .5, 3.895, 7.78), (1.0, 0, 0), (0, 0, .34), 'plain', KIT, 2.4 if x != 16 else .5, (1, .93, .80)); L.light((x, 3.88, 8.0), (1.0, .34), 120 if x != 16 else 30, (1, .92, .78), KIT)
    for n_, p, a, s in (('steel_frame_shelves_01', (8.55, 0, 7.6), math.pi / 2, 1), ('metal_trash_can', (23.4, 0, 7.4), 0, 1), ('metal_trash_can', (16.0, 0, 3.7), 0, .9), ('korean_fire_extinguisher_01', (23.6, 0, 3.0), 0, 1), ('wall_clock', (16.0, 2.9, 2.17), 0, 1.5), ('fire_alarm', (17.2, 2.6, 2.17), 0, 1), ('WetFloorSign_01', (15.6, 0, 7.9), .5, 1), ('plastic_crate_01', (9.0, 0, 2.6), .1, 1)): pr(n_, p, a, s)
    for x in (15.2, 16.1, 17.0): L.box((x - .42, 1.55, 2.16), (x + .42, 1.58, 2.46), 'brushed', 'metal', bevel=.008); [L.lathe((x - .28 + .19 * i, 1.58, 2.31), [(.055, 0), (.06, .10), (.045, .15), (.045, .17), (0, .17)], ('metal_red', 'enamel', 'metal_green', 'paint_yellow')[(i + int(x * 3)) % 4], seg=10, density=.4) for i in range(4)]

    # ---------------------------------------------------------------- the potato store
    for i, (x, y, z, r) in enumerate(((28.9, 0, 3.0, .42), (28.0, 0, 2.9, .40), (29.1, 0, 3.95, .40), (28.5, .62, 3.35, .38), (25.0, 0, 9.4, .42), (24.9, 0, 10.3, .38), (25.8, 0, 9.9, .36), (29.2, 0, 8.4, .42), (29.1, 0, 9.4, .40), (29.2, .60, 8.9, .36), (25.0, 0, 2.9, .38))): sack(L, x, y, z, r, 500 + i)
    for i, (x, y, z, a) in enumerate(((26.4, 0, 2.7, .1), (26.45, .43, 2.72, .0), (29.0, 0, 11.4, 1.5), (29.05, .43, 11.35, 1.6), (29.0, 0, 12.5, 1.65), (25.0, 0, 7.4, 1.5), (25.02, .43, 7.42, 1.45), (25.0, .86, 7.4, 1.6))): crate(L, x, y, z, a, 40 + i, fill=(i not in (0, 2, 5, 6)))
    for i in range(16): a, d = rng.uniform(0, 6.28), rng.uniform(.2, 1.0); spud(L, (26.9 + math.cos(a) * d, .07, 5.9 + math.sin(a) * d * .8), rng.uniform(.065, .09), 600 + i, n=8, squash=(1.3, .9), density=.5)      # some got away
    for z in (4.2, 8.0, 11.6): pendant(L, 27.0, z, 2.55, 3.4, PAN, (1, .72, .38), 130, 'rust_paint', .20)
    L.tube([(24.2, 2.9, 5.6), (29.8, 2.9, 5.6)], .07, 'plank', 'climb', seg=8, cseg=6); L.tube([(24.2, 2.9, 9.8), (29.8, 2.9, 9.8)], .07, 'plank', 'climb', seg=8, cseg=6); pr('hand_truck', (25.0, 0, 12.4), .9); pr('wooden_ladder_02', (29.4, 0, 6.6), -math.pi / 2); pr('wooden_stool_01', (28.2, 0, 7.0), 0); pr('garden_gnome', (24.6, 0, 11.6), 1.4)

    # ---------------------------------------------------------------- the cold room
    for x in (3.6, 5.0, 6.4): L.tube([(x, 2.85, 2.3), (x, 2.85, 13.7)], .028, 'brushed', 'climb', seg=8, cseg=6); [L.tube([(x, 2.85, z), (x, 3.2, z)], .014, 'brushed', None, seg=5, density=.4) for z in (3.0, 8.0, 13.0)]
    for i, (x, z, dr) in enumerate(((3.6, 8.2, 1.0), (3.6, 10.6, .8), (6.4, 9.4, .9), (3.6, 3.4, .9), (6.4, 11.8, 1.1))): DR.wrapped(L, x, 2.82, z, dr, np.random.default_rng(80 + i), stain=False)
    for z in (4.0, 8.0, 12.0): L.box((4.4, 3.12, z - .10), (5.6, 3.18, z + .10), 'metal_cream', None, bevel=.01); L.emit((4.45, 3.115, z - .06), (1.1, 0, 0), (0, 0, .12), 'plain', CLD, 3.2, FROST); L.light((5, 3.1, z), (1.1, .15), 125 if z != 8 else 60, FROST, CLD)
    L.box((2.2, 2.2, 6.6), (2.8, 2.9, 9.0), 'brushed', 'metal', bevel=.03); [L.tube([(2.82, 2.55, z), (2.84, 2.55, z)], .24, 'gloss_black', None, seg=18, caps=True, density=.5) for z in (7.2, 8.4)]
    for i, (x, z, a) in enumerate(((2.8, 12.7, 1.5), (7.2, 3.0, .2), (7.3, 8.6, 1.6))): crate(L, x, 0, z, a, 90 + i, fill=i != 2)
    pr('steel_frame_shelves_01', (7.55, 0, 11.2), -math.pi / 2); pr('plastic_crate_01', (2.7, 0, 5.6), .2); sign(L, (5, 2.80, 14.15), (0, 0, 1), 2.4, 'sb_cold', DIN, FROST, 24, 1.4); sign(L, (27, 2.80, 14.15), (0, 0, 1), 2.4, 'hp_store', DIN, TUNG, 24, 1.2)

    night_shift(L, pr, rng)
    # ---------------------------------------------------------------- pipes to swing on, guests who never paid, and thirty years of grease
    for z in (13.6, 19.2, 24.8): L.tube([(2.15, 3.72, z), (29.85, 3.72, z)], .045, 'metal_red', 'climb', seg=8, cseg=6); [L.tube([(x, 3.72, z), (x, 4.6, z)], .016, 'steel_dark', None, seg=5, density=.4) for x in (6, 12, 20, 26)]
    pr('ClassicConsole_01', (25.2, 0, 29.2), math.pi, 1.0); pr('korean_public_payphone_01', (7.0, 0, 14.6), 0) if False else None; pr('boombox', (13.7, .98, 11.2), .2); pr('potted_plant_04', (27.6, 0, 29.0), 0); pr('potted_plant_04', (2.9, 0, 28.9), 1); pr('dartboard', (8.6, 1.9, 14.17), 0) if False else None
    for x, z in ((9.0, 13.0), (23.0, 13.0), (9.0, 23.4), (16.0, 23.6), (23.0, 23.4), (16.0, 27.0), (6.8, 26.6), (25.6, 15.2)): L.box((x - .62, 4.545, z - .32), (x + .62, 4.60, z + .32), 'metal_cream', None, bevel=.01); L.emit((x - .55, 4.54, z - .25), (1.1, 0, 0), (0, 0, .5), 'plain', DIN, .7, (1, .78, .52)); L.light((x, 4.52, z), (1.1, .5), 30, (1, .78, .52), DIN)
    W = Walls(L, ('plaster_warm', 'pooltile', 'brick_cream', 'metal_cream'), 6); DR.streaks(L, W, 16, (KIT, CLD, DIN))
    for c, w, zs in (('claw', .8, (CLD,)), ('tally', .7, (PAN,)), ('eye', .5, (DIN,)), ('poster1', .6, (DIN,)), ('claw', .7, (KIT,)), ('ape', .6, (PAN,)), ('t_real', 1.4, (CLD,))): W.decal(c, w, w if not c.startswith('t_') else w / 4, 1.8, zs)
    for _ in range(40): x, z = rng.uniform(2.6, 29.4), rng.uniform(2.6, 29.4); floor_decal(L, x, z, rng.uniform(.5, 1.5), str(rng.choice(['stain0', 'stain2', 'ring', 'scorch'])), rng.uniform(0, 6), .003, rng.uniform(.2, .5)) if P.zone(x, z) else None
    for x, z in ((14.2, 18.6), (18.4, 13.6), (12.6, 14.6)): floor_decal(L, x, z, 1.3, 'scorch', x, .004, .85)        # where it went off before
    DR.dying(L, rng, 3, (DIN, KIT), 8); spawns(L, (16, 16)); return done(L, P, Z, 'The Hot Potato', gain=.82, spp=30)
MATS['night_glass'] = dict(tex='paint_metal', tint=(.030, .042, .075), rough=-.6, metal=.1); UVS['night_glass'] = 1.6
if __name__ == '__main__': run(make)
