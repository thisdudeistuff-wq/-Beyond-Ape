"""The Crater: a chimney in the rock with fire at the bottom of it. The stone grew in six-sided pillars, like stairs, and every so often the floor comes up."""
from games import *
from outdoor import fbm
import cavern as CV, scipy.ndimage as ndi
EMB = (1.0, .30, .05); HOT = (1.0, .46, .10); SKY = (.50, .66, 1.0)
MID = (16.0, 16.0); CLEAR, OUT, SIZE = 5.3, 12.7, .95      # metres from the middle: where pillars start and end, and how big they are

def pillars():
    """Three flights of six-sided stairs that wind up the wall, one behind the other: {cell: (x, z, height)}."""
    r = np.random.default_rng(5); w, h = SIZE * math.sqrt(3), SIZE * 1.5; out = {}
    for j in range(-10, 11):
        for i in range(-10, 11):
            x, z = (i + .5 * (j % 2)) * w, j * h; d = math.hypot(x, z)
            if not CLEAR < d < OUT: continue
            t = (math.degrees(math.atan2(z, x)) % 120) / 120; n = r.random()
            y = .50 + 6.4 * t ** 1.12 if d < 10.6 else .9 + 7.6 * t ** .9; inner = np.clip((d - CLEAR) / 2.6, 0, 1); y = y * (.42 + .58 * inner) + n * .16
            if d < 8.4 and n > .84 and t < .55 or d > 10.6 and .02 < t < .10: continue      # gaps, where the heat comes through
            out[(i, j)] = (MID[0] + x, MID[1] + z, round(float(y), 3))
    return out
def beside(i, j): o = j % 2; return ((i + 1, j), (i + o, j + 1), (i - 1 + o, j + 1), (i - 1, j), (i - 1 + o, j - 1), (i + o, j - 1))
def pillar(L, x, z, y, low, mat, seed, base=-.5):
    """One of them. low: how high its six neighbours are, so that nothing is built where nobody can look."""
    g = np.random.default_rng(seed); r = SIZE * .985; q = [math.radians(-30 + 60 * k) for k in range(6)]; R = [A(x + math.cos(a) * r, 0, z + math.sin(a) * r) for a in q]; S = [A(x + math.cos(a) * (r - .07), 0, z + math.sin(a) * (r - .07)) for a in q]; k0 = UVS[mat]; tilt = g.normal(0, .012, 2); top = lambda p, d: A(p[0], y - d + (p[0] - x) * tilt[0] + (p[2] - z) * tilt[1], p[2])
    P = [top(p, 0) for p in S] + [top(p, .07) for p in R]; N = [(0, 1, 0)] * 6 + [norm((p[0] - x, 1.0, p[2] - z)) for p in R]; I = [i for k in range(1, 5) for i in (0, k + 1, k)] + [i for k in range(6) for j in [(k + 1) % 6] for i in (k, j, 6 + j, k, 6 + j, 6 + k)]
    facing(L, mat, P, N, [((p[0] + g.random()) / k0, p[2] / k0) for p in P], [((p[0] - x) / (2 * r) + .5, (p[2] - z) / (2 * r) + .5) for p in P], I, (1.9, 1.9))
    for k in range(6):       # side k faces the neighbour between corner k and k + 1
        j = (k + 1) % 6; a, b = R[k], R[j]; lo = max(base, low[k] - .10)
        if y - .07 - lo < .02: continue
        n = norm((a + b) / 2 - A(x, 0, z)); u = k * r / k0; hy = y - .07 - lo; facing(L, mat, [A(a[0], lo, a[2]), A(b[0], lo, b[2]), top(b, .07), top(a, .07)], [n] * 4, [(u, lo / k0), (u + r / k0, lo / k0), (u + r / k0, y / k0), (u, y / k0)], [(0, 0), (1, 0), (1, 1), (0, 1)], [0, 1, 2, 0, 2, 3], (r, hy))
    P = [A(p[0], base, p[2]) for p in R] + [top(p, .0) for p in R]; I = [i for k in range(6) for j in [(k + 1) % 6] for i in (k, 6 + k, j, j, 6 + k, 6 + j)] + [i for k in range(1, 5) for i in (6, 6 + k + 1, 6 + k)]; L.collide(P, I, 'concrete')

class Chimney(CV.Rock):
    """The hollow the pillars stand in: a round shaft that narrows towards the sky."""
    st = .5; lo = A(.25, -1.25, .25); n = (64, 34, 64)
    def __init__(s):
        g = [s.lo[i] + np.arange(s.n[i]) * s.st for i in range(3)]; X = s.X = np.meshgrid(*g, indexing='ij'); d = np.hypot(X[0] - MID[0], X[2] - MID[1]); a = np.arctan2(X[2] - MID[1], X[0] - MID[0]); y = X[1]
        wide = 13.3 - 1.1 * CV.S01(4.5, 9.5, y) - 6.6 * CV.S01(8.5, 13.6, y) + .45 * np.sin(a * 3 + 1.0) + .30 * np.sin(a * 7 + y * .5); f = d - wide
        for t in range(3): q = math.radians(120 * t + 5); c = (MID[0] + math.cos(q) * 13.0, MID[1] + math.sin(q) * 13.0); f = CV.smin(f, np.hypot(np.hypot(X[0] - c[0], X[2] - c[1]) - 0, (y - 5.4) * .24) - 1.75, .8)       # three clefts, where the fire comes down
        r = np.random.default_rng(3); w = lambda k: (lambda v: (v - v.mean()) / v.std())(ndi.gaussian_filter(r.random(s.n), k)); f = f + (w(3.0) * .30 + w(1.2) * .13 + np.sin((y + .3 * w(4)) * 2.9) * .12) * CV.S01(4.8, 7.5, d)
        for i in (0, 2): f = CV.smax(f, X[i] - (X[i].max() - .7), .5); f = CV.smax(f, (X[i].min() + .7) - X[i], .5)
        h = fbm(X[0], X[2], 5, 5.0) * .16 * CV.S01(5.0, 7.5, d); s.f = CV.smax(f, h - y, .10); s.f = CV.smax(s.f, y - (X[1].max() - .7), .3); s.g = np.gradient(s.f, s.st)

def make():
    L = Level('lava', UVS); P = Plan(16, 16); rng = np.random.default_rng(21); pr = L.prop; CRA = 13; L.lm_density = 10.0     # 13: a zone of the rock
    Z = {CRA: dict(name='The Crater', h=14.6, wall='basalt', wsurf='concrete', floor=None, ceil=None, base=None, casing=False, fog=.021, fogColor=(.115, .042, .020), ambience='crater', reverb='shaft', ground=lambda x, z: 0.0)}
    L.zdefs = Z; P.z[0:16, 0:16] = CRA; L.zone_at = lambda x, z, y=0: P.zone(x, z)
    R = Chimney(); R.surface(L)
    for p in L.patches: p.mat = {'cavefloor': 'crust', 'cavestone': 'basalt'}.get(p.mat, p.mat)

    # ---------------------------------------------------------------- the pillars
    H = pillars(); get = lambda k: H[k][2] if k in H else -.4
    for n, (k, (x, z, y)) in enumerate(sorted(H.items())): pillar(L, x, z, y, [get(b) for b in beside(*k)], 'basalt', 40 + n)

    # ---------------------------------------------------------------- the ring: a circle of copper let into the crust, for whoever is brave enough to come down
    L.lathe((16, 0, 16), [(4.34, 0), (4.34, .012), (3.92, .012), (3.92, 0)], 'brass', seg=72, density=.7); L.lathe((16, .004, 16), [(1.3, 0), (1.3, .010), (1.12, .010), (1.12, 0)], 'brass', seg=40, density=.7); L.disc((16, .004, 16), (0, 1, 0), 3.93, 'crust', 64, density=1.2); floor_decal(L, 16, 16, 2.0, 'ape', 0, .006, .9)
    for k in range(12): a = k * math.pi / 6 + .26; d = A(math.cos(a), 0, math.sin(a)); e = A(-d[2], 0, d[0]); c = A(16, .012, 16) + d * 2.6; L.quad(c - d * .9 + e * .05, d * 1.8, -e * .10, 'brass', None, density=.5, split=False)
    # cracks with fire under them
    def crack(x, z, a, l, w, seed):
        g = np.random.default_rng(seed); p = A(x, 0, z); n = int(l / .34); pts = [p]
        for _ in range(n): a += g.normal(0, .42); p = p + A(math.cos(a), 0, math.sin(a)) * l / n; pts.append(p)
        W = [w * math.sin(math.pi * (i + .35) / (n + .7)) * g.uniform(.6, 1.2) for i in range(n + 1)]
        for i in range(n):
            d = norm(pts[i + 1] - pts[i]); s = A(-d[2], 0, d[0]); y = [float(max(0, fbm(q[0], q[2], 5, 5.0) * .16 * CV.S01(5.0, 7.5, math.hypot(q[0] - 16, q[2] - 16)))) + .014 for q in (pts[i], pts[i + 1])]
            q = [pts[i] - s * W[i] + A(0, y[0], 0), pts[i] + s * W[i] + A(0, y[0], 0), pts[i + 1] + s * W[i + 1] + A(0, y[1], 0), pts[i + 1] - s * W[i + 1] + A(0, y[1], 0)]; q = q if np.cross(q[1] - q[0], q[3] - q[0])[1] > 0 else q[::-1]; L.emissive.append(dict(P=q, N=A(0, 1, 0), tex='plain', zone=CRA, strength=g.uniform(1.3, 2.6), color=EMB))
        m = pts[n // 2]; L.light((m[0], .20, m[2]), (.5, .5), 15 * l, EMB, CRA, dir=(0, 1, 0))
    for k in range(16): a = k * 2 * math.pi / 16 + rng.uniform(-.1, .1); r0 = rng.uniform(4.5, 5.0); crack(16 + math.cos(a) * r0, 16 + math.sin(a) * r0, a + rng.choice([-1.35, 1.35]), rng.uniform(1.2, 2.1), .035, 60 + k)
    for x, z, a, l in ((14.7, 13.6, .4, 1.6), (18.4, 17.6, 2.2, 1.5), (13.5, 17.9, -.9, 1.4)): crack(x, z, a, l, .020, int(x * 9))
    for (i, j) in [(i, j) for j in range(-6, 7) for i in range(-6, 7) if (i, j) not in H]:       # the gaps between the pillars glow
        x, z = 16 + (i + .5 * (j % 2)) * SIZE * math.sqrt(3), 16 + j * SIZE * 1.5; d = math.hypot(x - 16, z - 16)
        if 5.4 < d < 10.2: crack(x - .6, z - .1, .1 + d, 1.3, .06, int(x * 31 + z * 7)); L.light((x, .25, z), (.9, .9), 60, EMB, CRA, dir=(0, 1, 0))

    # ---------------------------------------------------------------- fire that never stops coming down, in the three clefts
    for t in range(3):
        q = math.radians(120 * t + 5); d = A(math.cos(q), 0, math.sin(q)); c = A(16, 0, 16) + d * 13.55; yaw = math.atan2(-d[0], -d[2]); L.mark('lavafall', (c[0], 4.75, c[2]), yaw, w=2.1, h=10.2); L.light(c - d * .55 + A(0, 4.6, 0), (1.9, 8.0), 900, HOT, CRA, dir=tuple(-d)); L.light(c - d * 1.0 + A(0, .4, 0), (1.8, 1.8), 260, EMB, CRA, dir=tuple(-d * .4 + A(0, 1, 0)))
        L.lathe(c - d * .75 + A(0, -.1, 0), [(1.55, 0), (1.5, .25), (1.28, .34), (1.18, .20), (0, .18)], 'basalt', seg=14, surf='concrete'); L.disc(c - d * .75 + A(0, .16, 0), (0, 1, 0), 1.12, 'crust', 16)
        u = A(-d[2], 0, d[0]); o = c - d * .75 + A(0, .17, 0); L.emit(o - u * .8 + d * .8 if np.cross(u, -d)[1] > 0 else o + u * .8 + d * .8, u * 1.6 * (1 if np.cross(u, -d)[1] > 0 else -1), -d * 1.6, 'plain', CRA, 2.4, HOT)

    # ---------------------------------------------------------------- the sky at the top, and a cage that miners used to ride in
    L.emit((8.0, 14.45, 8.0), (16, 0, 0), (0, 0, 16), 'sign_lv_sky', CRA, 1.0); L.light((16, 14.3, 16), (7, 7), 1500, SKY, CRA)
    y = 4.55; L.box((14.7, y - .10, 14.7), (17.3, y, 17.3), 'plank', 'wood', bevel=.02)
    for s in (-1, 1): L.box((14.62, y - .26, 16 + s * .9 - .09), (17.38, y - .10, 16 + s * .9 + .09), 'steel_dark', 'metal', bevel=.012)
    for sx in (-1, 1):
        for sz in (-1, 1): x, z = 16 + sx * 1.24, 16 + sz * 1.24; L.tube([(x, y - .1, z), (x, y + .95, z)], .035, 'steel_dark', 'climb', seg=7, cseg=5); LX.chain(L, x, z, y + .9, 13.6, .085); L.collide([(x + a, h, z + b) for h in (y, 13.6) for a, b in ((-.05, -.05), (.05, -.05), (.05, .05), (-.05, .05))], [0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7], 'climb', opaque=False)
    for a, b in (((14.76, 14.76), (17.24, 14.76)), ((14.76, 17.24), (17.24, 17.24))): L.tube([(a[0], y + .9, a[1]), (b[0], y + .9, b[1])], .03, 'steel_dark', 'climb', seg=7, cseg=5)
    for x, z in ((14.9, 16.0), (17.1, 16.0)): rope(L, x, z, 1.15, y - .1)
    pr('wooden_crate_01', (16.8, y, 16.8), .2, .7); CV.lantern(L, (15.2, y + .02, 15.1), CRA, 16, drop=0) if False else pr('lantern_far', (15.1, y, 15.2), .5, 1.2); L.light((15.1, y + .25, 15.2), (.05,), 60, TUNG, CRA, 'point')
    # ropes and iron rungs up to the high pillars
    tall = sorted(H.items(), key=lambda q: -q[1][2]); used = []
    for k, (x, z, yy) in tall:
        d = math.hypot(x - 16, z - 16)
        if d > 10.6 or yy < 4.6 or any(math.hypot(x - a, z - b) < 3.0 for a, b in used): continue
        for s, b in enumerate(beside(*k)):
            q = math.radians(60 * s); lo = get(b)
            if yy - lo > 2.2:
                n = A(math.cos(q), 0, math.sin(q)); c = A(x, 0, z) + n * SIZE * .855; u = A(-n[2], 0, n[0]); used.append((x, z))
                for h in np.arange(max(lo, 0) + .55, yy - .1, .52): L.tube([c + A(0, h, 0) - u * .26, c + n * .11 + A(0, h, 0) - u * .26, c + n * .11 + A(0, h, 0) + u * .26, c + A(0, h, 0) + u * .26], .022, 'rust', 'climb', seg=6, cseg=5, density=.5)
                break
        if len(used) >= 9: break

    # ---------------------------------------------------------------- those who came before
    cells = sorted(H.items(), key=lambda q: q[1][2])
    full = set()
    def use(q): full.update((round(float(v[0]), 2), round(float(v[1]), 2)) for v in q); return q
    def on(lo, hi, rmin=0, rmax=99): return [v for _, v in cells if lo < v[2] < hi and rmin < math.hypot(v[0] - 16, v[1] - 16) < rmax]
    for (x, z, y0), n_, s in zip(use(rng.permutation(on(.6, 5.0, 10.7))[:7]), ('wooden_crate_02', 'Barrel_01', 'metal_toolbox', 'vintage_oil_lamp', 'old_gas_mask', 'metal_jerrycan', 'wooden_bucket_01'), (.9, .9, 1, 1, 1, 1, 1)): pr(n_, (x, y0, z), rng.uniform(0, 6), s)
    for x, z, y0 in use(rng.permutation(on(1.0, 7.0, 10.7))[7:12]): DR.dummy(L, (x, y0, z), math.atan2(16 - x, 16 - z), 0, 1)
    for s, (x, z, y0) in enumerate(use(rng.permutation(on(1.0, 6.0, 10.7))[12:17])): LX.candles(L, x + .3, y0, z - .2, CRA, 4, 20 + s, .20, 26)
    for x, z, yy, a in ((22.6, 24.0, 0, 0),): pass
    for s, z0 in ((1, 0), (-1, 1)):       # two boards on posts, across from each other, over the heads of everybody in the ring
        a = math.radians(-90 if s > 0 else 90) + .02; d = A(math.cos(a), 0, math.sin(a)); c = A(16, 0, 16) + d * 10.9; L.box(c + A(-1.44, 7.0, -.06), c + A(1.44, 8.85, .06), 'steel_dark', 'metal', bevel=.03); [L.tube([c + A(x, 8.8, 0), c + A(x, 12.5, 0)], .03, 'steel_dark', 'climb', seg=7, cseg=5) for x in (-1.2, 1.2)]; L.mark('scoreboard', c - d * .075 + A(0, 7.92, 0), math.atan2(-d[0], -d[2]), w=2.6, h=1.56, slot=z0); L.light(c - d * .5 + A(0, 7.9, 0), (2.0, 1.2), 14, (.75, .9, 1), CRA, dir=tuple(-d))
    c = A(16, 0, 16) + A(math.cos(1.0), 0, math.sin(1.0)) * 5.0
    L.box((12.1, 0, 10.42), (12.26, 1.9, 10.58), 'plank', 'climb', bevel=.02); L.box((13.9, 0, 10.42), (14.06, 1.9, 10.58), 'plank', 'climb', bevel=.02); L.box((11.9, 1.25, 10.56), (14.26, 1.70, 10.64), 'plank', 'wood', bevel=.012); L.emit((12.0, 1.29, 10.652), (2.16, 0, 0), (0, .36, 0), 'sign_lv_warn', CRA, .8)
    for _ in range(16): a, r = rng.uniform(0, 6.283), rng.uniform(0, 3.2); floor_decal(L, 16 + math.cos(a) * r, 16 + math.sin(a) * r, rng.uniform(.7, 1.6), str(rng.choice(['scorch', 'scorch', 'ring', 'stain2'])), rng.uniform(0, 6), .012, rng.uniform(.3, .7))
    for x, z, y in sorted(H.values(), key=lambda v: v[2]):       # tops with room for somebody: nothing on them, and not half inside the wall
        if (round(x, 2), round(z, 2)) not in full and math.hypot(x - 16, z - 16) < 11.6: L.mark('perch', (round(x, 2), y, round(z, 2)), 0)
    spawns(L, MID); return done(L, P, Z, 'The Crater', gain=1.6, sky=(0, 0, 0), probe_y=[.5, 2.0, 4.2, 7.0, 10.5], spp=30)
if __name__ == '__main__': run(make)
