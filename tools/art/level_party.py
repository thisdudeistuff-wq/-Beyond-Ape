"""The Party Room: where the party games are voted on. Somebody booked it for a birthday a long time ago, and nobody ever came to clear it away."""
from build import *
from dress import *
from place import tidy
import dread as DR, lobby_extra as LX
TUNG = (1.0, .74, .42); PINK = (1.0, .22, .46); AQU = (.22, .86, 1.0); AMB = (1.0, .60, .22); VIO = (.56, .30, 1.0); LIM = (.52, 1.0, .30); CANDLE = (1, .56, .20)
PAINTS = ('metal_red', 'paint_yellow', 'metal_blue', 'metal_green', 'metal_cream')
CLOTH = dict(tex='plaster', tint=[1.06, 1.02, .94], rough=.05, uv=1.6); GLOSS = dict(tex='steel', tint=[1.0, 1.0, 1.04], rough=-.12, metal=.4, uv=1.0)

def balloon(L, x, y, z, r, mat, drop=None, lean=(0, 0)):
    """Round at the top, drawn in towards the knot. `drop`: how far its string hangs."""
    q = np.linspace(-math.pi / 2, math.pi / 2, 9); L.lathe((x, y, z), [(0 if abs(a) > 1.57 else r * math.cos(a) * (1 + .10 * math.sin(a)), r * 1.18 * math.sin(a) + (.0 if a > 0 else -.10 * r * math.sin(a) ** 2)) for a in q], mat, seg=14, density=.5); L.lathe((x, y - r * 1.34, z), [(.022, 0), (.006, .03)], mat, seg=6, density=.3)
    if drop: L.tube([(x, y - r * 1.32, z), (x + lean[0] * .5 + .02, y - r * 1.32 - drop * .5, z + lean[1] * .5), (x + lean[0], y - r * 1.32 - drop, z + lean[1])], .003, 'screen', None, seg=3, density=.2)
def bunch(L, x, y, z, n, rng, drop=1.3, r=.17):
    for k in range(n): a = k * 2.4 + rng.uniform(0, 1); d = .13 + .10 * math.sqrt(k); balloon(L, x + math.cos(a) * d, y + rng.uniform(-.16, .26), z + math.sin(a) * d, r * rng.uniform(.85, 1.15), PAINTS[(k + int(x * 3)) % 5], drop, (-math.cos(a) * d, -math.sin(a) * d))
def hat(L, x, y, z, k, s=1.0): L.lathe((x, y, z), [(.078 * s, 0), (.004, .19 * s)], PAINTS[k % 5], seg=14, density=.5); L.lathe((x, y + .185 * s, z), [(0, 0), (.020 * s, .008), (.020 * s, .026), (0, .034)], 'paint_white', seg=8, density=.3)
def gift(L, x, z, w, h, k, yaw=0.0, y=0.0):
    R = roty(yaw); c = A(x, y + h / 2, z); L.box((-w / 2, -h / 2, -w / 2), (w / 2, h / 2, w / 2), PAINTS[k % 5], 'default', bevel=.012, R=R, at=c); m = PAINTS[(k + 1) % 5]; e = .006
    for a, b in (((w / 2 + e, h / 2 + e, w * .09), 0), ((w * .09, h / 2 + e, w / 2 + e), 0)): L.box(-A(*a), A(*a), m, None, R=R, at=c, density=.5, collide=False)
    for s in (-1, 1): L.box((-w * .16, 0, -w * .05), (w * .16, .03, w * .05), m, None, bevel=.01, R=R @ roty(s * .6) @ rotz(s * .5), at=c + A(0, h / 2 + .012, 0) + R @ A(s * w * .12, 0, 0), density=.3, collide=False)
def flags(L, a, b, sag, rng, n=13, zone=None):
    """A string of paper pennants. Some have dropped off."""
    a, b = A(*a), A(*b); at = lambda t: a + (b - a) * t - A(0, sag * 4 * t * (1 - t), 0); L.tube([at(t) for t in np.linspace(0, 1, 9)], .005, 'screen', None, seg=3, density=.3)
    for k in range(n):
        if rng.random() < .16: continue
        p, q = at((k + .12) / n), at((k + .88) / n); tip = (p + q) / 2 - A(0, .30, 0) + A(rng.uniform(-.03, .03), 0, rng.uniform(-.03, .03)); m = PAINTS[k % 5]; w = float(np.linalg.norm(q - p)); nn = norm(np.cross(q - p, tip - p)); UV = [(0, 0), (w / 1.4, 0), (w / 2.8, .22)]
        for s, I in ((1, [0, 1, 2]), (-1, [0, 2, 1])): L.patch(m, [p, q, tip], [nn * s] * 3, UV, [(0, 0), (1, 0), (.5, 1)], I, (w * .5, .15), zone)
def bulbs(L, a, b, sag, n, zone, cols=(TUNG,), power=2.4, r=.032):
    """A string of small lamps with the light they give."""
    a, b = A(*a), A(*b); at = lambda t: a + (b - a) * t - A(0, sag * 4 * t * (1 - t), 0); L.tube([at(t) for t in np.linspace(0, 1, 13)], .007, 'rubber', None, seg=4, density=.3); u = norm(np.cross(b - a, (0, 1, 0)))
    for k in range(n):
        p = at((k + .5) / n) - A(0, .05, 0); c = cols[k % len(cols)]; L.lathe(p + A(0, .015, 0), [(.013, 0), (.013, .04)], 'rubber', seg=6, density=.2); w = norm(b - a)
        for d in (u, w): L.emit(p - d * r - A(0, r * 1.5, 0), d * 2 * r, A(0, 2.2 * r, 0), 'plain', zone, 4.2, c); L.emit(p + d * r - A(0, r * 1.5, 0), -d * 2 * r, A(0, 2.2 * r, 0), 'plain', zone, 4.2, c)
        if k % 3 == 1: L.light(p - A(0, .06, 0), (.06,), power * 3, c, zone, 'point')

def tent(L, zone):
    """Strips of cloth from the mirror ball out to the walls, red and cream in turn: the whole hall is a circus tent."""
    X0, X1, Z0, Z1 = 2.17, 25.83, 2.17, 15.82; cx, cz = 14.0, 10.1; n = 44; cs = sorted(math.atan2(z - cz, x - cx) % (2 * math.pi) for x in (X0, X1) for z in (Z0, Z1)); T = sorted([2 * math.pi * k / n for k in range(n)]); [T.__setitem__(min(range(n), key=lambda i: abs(T[i] - c)), c) for c in cs]; T = sorted(T) + [T[0] + 2 * math.pi]; T = sorted(T)
    def edge(a): d = (math.cos(a), math.sin(a)); return min(((X1 - cx) / d[0] if d[0] > 1e-6 else (X0 - cx) / d[0] if d[0] < -1e-6 else 99), ((Z1 - cz) / d[1] if d[1] > 1e-6 else (Z0 - cz) / d[1] if d[1] < -1e-6 else 99))
    for k, (a, b) in enumerate(zip(T, T[1:])):
        P, UV, LM, I = [], [], [], []; m = 7
        for j in range(m):
            t = .035 + .965 * j / (m - 1); y = 5.97 - .40 * t - .30 * 4 * t * (1 - t) * .28
            for i, (a_, dy) in enumerate(((a, .0), ((a + b) / 2, -.05 * min(1, t * 3)), (b, .0))): e = edge(a) if i == 0 else edge(b) if i == 2 else .5 * (edge(a) + edge(b)) * math.cos((b - a) / 2) if abs(edge(a) - edge(b)) > .0 else edge(a); q = A(cx + math.cos(a) * edge(a) * t, 0, cz + math.sin(a) * edge(a) * t); r = A(cx + math.cos(b) * edge(b) * t, 0, cz + math.sin(b) * edge(b) * t); p = (q, (q + r) / 2, r)[i] + A(0, y + dy, 0); P.append(p); UV.append((i * .5, t * 6)); LM.append((i / 2, j / (m - 1)))
        for j in range(m - 1): I += [v for i in range(2) for v in (j * 3 + i, (j + 1) * 3 + i, j * 3 + i + 1, j * 3 + i + 1, (j + 1) * 3 + i, (j + 1) * 3 + i + 1)]
        P = np.array(P); f = np.cross(P[I[1]] - P[I[0]], P[I[2]] - P[I[0]]); I = I if f[1] < 0 else [v for i in range(0, len(I), 3) for v in (I[i], I[i + 2], I[i + 1])]; w = .5 * (b - a) * edge(a); L.patch('toy_red' if k % 2 else 'cream', P, [norm(A(math.cos(a) * .06, -1, math.sin(a) * .06))] * len(P), UV, LM, I, (max(w, .6), edge(a) * .6), zone)
def puff(L, x, y, z, r, mat):
    q = np.linspace(-math.pi / 2, math.pi / 2, 7); L.lathe((x, y, z), [(0 if abs(a) > 1.57 else r * math.cos(a) * (1 + .08 * math.sin(a)), r * 1.12 * math.sin(a)) for a in q], mat, seg=10, density=.4)
def cake(L, x, z, zone):
    """Three floors of it, as tall as a monster, and strong enough to sit on. The top candle has never gone out."""
    y = 0
    for k, (r, h, m, tr) in enumerate(((1.20, .62, 'toy_pink', 'cream'), (.84, .56, 'cream', 'toy_red'), (.50, .48, 'toy_pink', 'cream'))):
        L.lathe((x, y, z), [(r, 0), (r, h - .05)], m, seg=36, surf='wood', density=.8); L.lathe((x, y, z), [(r, h - .05), (r - .05, h), (0, h)], tr, seg=36, surf='wood', density=.8); n = int(r * 20)
        for i in range(n): a = 2 * math.pi * i / n; d = A(math.cos(a), 0, math.sin(a)); L.lathe(A(x, y, z) + d * (r + .01), [(0, -.005), (.078, .01), (.070, .07), (0, .11)], tr, seg=8, density=.25); hh = .10 + .09 * abs(math.sin(i * 1.7)); L.tube([A(x, y + h - .04, z) + d * (r + .005), A(x, y + h - .04 - hh, z) + d * (r + .012)], .052, tr, None, seg=7, caps=True, density=.25)
        y += h
        if k < 2:
            r2 = (r + (.84, .50)[k]) / 2
            for i in range((10, 7)[k]): a = 2 * math.pi * (i + .5 * k) / (10, 7)[k]; L.lathe((x + math.cos(a) * r2, y - .02, z + math.sin(a) * r2), [(0, 0), (.060, .02), (.066, .07), (0, .125)], 'toy_red', seg=10, density=.3)
    for i in range(6):
        a = i * math.pi / 3 if i else 0; q = A(x + (math.cos(a) * .30 if i else 0), y, z + (math.sin(a) * .30 if i else 0)); h = .42 if i else .62; [L.tube([q + A(0, h * j / 5, 0), q + A(0, h * (j + 1) / 5, 0)], .034, PAINTS[(i + j) % 5], 'climb', seg=8, cseg=5, caps=j == 4, density=.3) for j in range(5)]; f = q + A(0, h + .07, 0)
        for j in range(3): u = A(math.cos(j * 1.05), 0, math.sin(j * 1.05)) * .030; nn = norm(np.cross(u, (0, 1, 0))); [L.emissive.append(dict(P=[f - u * g - A(0, .05, 0), f + u * g - A(0, .05, 0), f + u * g * .15 + A(0, .10, 0), f - u * g * .15 + A(0, .10, 0)], N=nn * g, tex='plain', zone=zone, strength=6.5, color=(1, .62, .22))) for g in (1, -1)]
    L.light((x, y + .85, z), (.2,), 150, CANDLE, zone, 'point')
def big_gift(L, x, z, w, h, a, m, rb, y=0.0):
    R = roty(a); c = A(x, y + h / 2, z); L.box((-w / 2, -h / 2, -w / 2), (w / 2, h / 2 - .14, w / 2), m, 'wood', bevel=.02, R=R, at=c); L.box((-w / 2 - .04, h / 2 - .16, -w / 2 - .04), (w / 2 + .04, h / 2, w / 2 + .04), m, 'wood', bevel=.025, R=R, at=c)
    for q in ((w / 2 + .05, h / 2 + .008, w * .08), (w * .08, h / 2 + .008, w / 2 + .05)): L.box(-A(*q), A(*q), rb, None, R=R, at=c, density=.5)
    for s in (-1, 1): L.tube([c + R @ A(0, h / 2, 0), c + R @ A(s * w * .20, h / 2 + w * .20, .02), c + R @ A(s * w * .34, h / 2 + w * .12, .0), c + R @ A(s * w * .20, h / 2 + .03, -.02), c + R @ A(0, h / 2 + .02, 0)], .045 * w + .012, rb, 'climb', seg=8, cseg=5, bend=.05, density=.4)
    L.lathe(c + A(0, h / 2, 0), [(0, 0), (.09 * w, .02), (.09 * w, .10 * w), (0, .13 * w)], rb, seg=12, density=.4)
def birthday(L, rng, zone):
    tent(L, zone); cake(L, 5.3, 11.9, zone)
    big_gift(L, 22.9, 12.1, 1.35, 1.20, .25, 'toy_blue', 'toy_yellow'); big_gift(L, 21.5, 12.9, .85, .78, .9, 'toy_green', 'cream'); big_gift(L, 23.05, 12.05, .72, .60, .8, 'toy_red', 'cream', 1.20)
    M = ('toy_red', 'cream', 'toy_yellow', 'toy_blue', 'toy_pink')
    for x0 in (8.85, 19.15):      # two pillars of balloons beside the stage
        for j in range(13):
            for i in range(4): a = i * math.pi / 2 + j * .42; r = .195 + .02 * math.sin(j * 2.3 + i); puff(L, x0 + math.cos(a) * .20, .24 + j * .335, 5.15 + math.sin(a) * .20, r, M[(i + j) % 5])
        puff(L, x0, 4.80, 5.15, .40, 'toy_red')
    for (x, z, tx, tz), c in (((3.4, 6.2, 9.5, 11.0), PINK), ((24.6, 6.2, 18.5, 11.0), AQU), ((3.4, 14.6, 10.0, 8.0), VIO), ((24.6, 14.6, 18.0, 8.0), AMB)):      # coloured lamps in the corners
        p = A(x, 5.05, z); d = norm(A(tx, 0, tz) - p); L.tube([p - d * .18, p + d * .16], .11, 'steel_dark', None, seg=12, caps=True, density=.4); L.tube([p, (x, 5.6, z)], .014, 'steel_dark', None, seg=5, density=.3); u = norm(np.cross(d, (0, 1, 0))); v = np.cross(d, u); L.emit(p + d * .165 - u * .07 + v * .07, u * .14, -v * .14, 'plain', zone, 5, c); L.light(p + d * .22, (.08,), 620, c, zone, 'spot', dir=tuple(d), angle=.66)
    for _ in range(150): x, z = rng.uniform(3, 25), rng.uniform(5.2, 15.4); a = rng.uniform(0, 6.28); w = .045 if 8.8 < x < 19.2 and 6.4 < z < 13.8 else .014; u = A(math.cos(a), 0, math.sin(a)) * rng.uniform(.05, .09); v = A(-math.sin(a), 0, math.cos(a)) * .035; L.quad(A(x, w, z), v, u, M[rng.integers(5)], None, zone, density=.25, split=False)
TOYS = dict(toy_red=dict(tex='paint_metal', tint=(.95, .14, .12), rough=-.24), toy_yellow=dict(tex='paint_metal', tint=(1.50, 1.02, .22), rough=-.24), toy_blue=dict(tex='paint_metal', tint=(.22, .58, 1.20), rough=-.24), toy_green=dict(tex='paint_metal', tint=(.28, .86, .42), rough=-.24), toy_pink=dict(tex='paint_metal', tint=(1.35, .42, .62), rough=-.24), cream=dict(tex='plaster', tint=(1.05, .98, .82), rough=-.2)); MATS.update(TOYS); UVS.update({k: 1.6 for k in TOYS})

def make():
    L = Level('party', {**UVS, 'cloth': 1.6, 'gloss': 1.0}); P = Plan(14, 13); rng = np.random.default_rng(31); pr = L.prop; HAL, PLY, CKE, CLK = 1, 2, 3, 4
    t = dict(wall='red_paper', wsurf='wallpaper', floor='carpet', fsurf='carpet', ceil='ceiltile_d', trim='paint_brown', dado=(1.25, 'woodslat', 'brass'), base=(.12, 'paint_brown'), fog=.010, fogColor=(.10, .045, .05), ambience='party', reverb='hall', casing=False)
    Z = {HAL: dict(t, name='The Party Room', h=6.0), PLY: dict(t, name='The Soft Room', h=6.0, wall='brick_cream', wsurf='concrete', dado=(1.6, 'metal_blue', 'paint_yellow'), floor='rubber', fsurf='fabric', ceil='concrete_dark'), CKE: dict(t, name='The Table', h=3.0, floor='parquet', fsurf='wood', fog=.030, fogColor=(.075, .028, .014), reverb='room', ambience='partydark'), CLK: dict(t, name='The Cloakroom', h=3.6, floor='parquet', fsurf='wood', wall='wallpaper', reverb='room', ambience='partyquiet')}
    L.zdefs = Z; P.room(1, 1, 13, 8, HAL); P.room(1, 8, 6, 12, PLY); P.room(6, 8, 8, 12, CKE); P.room(8, 8, 13, 12, CLK); D = P.wall
    for x in (2, 3, 4, 6, 7, 9, 10, 11): D(x, 8, x + 1, 8, None)
    D(6, 10, 6, 11, 'low'); D(8, 10, 8, 11, 'wide'); P.build(L, Z, t=.30)
    def lintel(x0, x1, z, h, top=6.0): L.box((x0, h - .30, z - .20), (x1, h + .10, z + .20), 'paint_brown', 'wood', bevel=.02); L.box((x0, h - .26, z - .215), (x1, h - .22, z + .215), 'brass', None, density=.6)
    lintel(12, 16, 16, 3.0); lintel(18, 24, 16, 3.6); L.box((4, 5.5, 15.8), (10, 6.0, 16.2), 'paint_brown', 'wood', bevel=.02)
    for x, z in ((4, 16), (10, 16), (12, 16), (16, 16), (18, 16), (24, 16)): L.box((x - .24, 0, z - .24), (x + .24, 6.0 if x < 11 else 3.4, z + .24), 'woodslat', 'wood', bevel=.03); L.box((x - .27, 0, z - .27), (x + .27, .16, z + .27), 'brass', 'metal', bevel=.012)

    # ---------------------------------------------------------------- the stage, in the middle of the long wall, with the board that counts the votes
    L.box((9.4, 0, 2.15), (18.6, .46, 4.7), 'woodslat', 'wood', bevel=.03); L.box((9.34, .40, 4.62), (18.66, .47, 4.76), 'brass', 'metal', bevel=.012)
    for k in range(15): x = 9.75 + k * .607; L.lathe((x, .20, 4.70), [(.05, -.05), (.05, .05)], 'brass', seg=10, density=.3); L.emit((x - .034, .166, 4.756), (.068, 0, 0), (0, .068, 0), 'plain', HAL, 4, TUNG)
    L.light((14, .22, 4.95), (8.6, .1), 46, TUNG, HAL, dir=(0, -.3, 1))
    for s, x0, x1 in ((-1, 9.5, 10.9), (1, 17.1, 18.5)): LX.curtain(L, (x0, 0, 2.45), (x1, 0, 2.45), 4.55, .46, 'velour', .11); L.lathe((x1 - .1 if s < 0 else x0 + .1, 2.0, 2.52), [(.0, 0), (.05, .01), (.07, .05), (.05, .10), (0, .12)], 'brass', seg=10, density=.4)
    LX.curtain(L, (9.4, 0, 2.62), (18.6, 0, 2.62), .62, 4.50, 'velour', .07); L.box((9.3, 5.06, 2.18), (18.7, 5.22, 2.78), 'paint_brown', 'wood', bevel=.03); L.box((9.28, 5.09, 2.76), (18.72, 5.13, 2.80), 'brass', None, density=.5)
    L.box((11.1, 1.20, 2.15), (16.9, 4.32, 2.30), 'steel_dark', 'metal', bevel=.03); L.mark('voteboard', (14.0, 2.76, 2.312), 0, w=5.4, h=2.85); L.light((14, 2.8, 2.75), (5.0, 2.4), 74, (1, .80, .56), HAL, dir=(0, -.15, 1))
    L.box((11.7, 5.34, 2.15), (16.3, 5.92, 2.32), 'steel_dark', 'metal', bevel=.02); L.emit((12.5, 5.38, 2.33), (3.0, 0, 0), (0, .50, 0), 'sign_pr_title', HAL, 1.8); L.light((14, 5.6, 2.65), (3.2, .3), 40, PINK, HAL, dir=(0, -.4, 1))
    pr('ArmChair_01', (10.35, .46, 3.45), .5, .95); hat(L, 10.42, .94, 3.56, 0); pr('Megaphone_01', (17.4, .46, 3.9), -.7, .8); pr('boombox', (17.75, .46, 3.15), -.5, 1.0); L.mark('radio', (17.75, .70, 3.2), -.5); bunch(L, 9.75, 2.6, 4.1, 5, rng, 1.6); bunch(L, 18.25, 2.75, 4.1, 5, rng, 1.75)

    # ---------------------------------------------------------------- the four machines you vote at
    for k, (x, c) in enumerate(((4.15, AMB), (7.35, LIM), (20.65, (1, .34, .10)), (23.85, PINK))):
        L.mark('gamestand', (x, 0, 2.15), 0, slot=k); L.light((x, 1.5, 3.1), (1.8, 1.6), 30, c, HAL, dir=(0, -.35, 1)); L.light((x, 5.2, 4.6), (.12,), 260, (1, .84, .62), HAL, 'spot', dir=(0, -1, -.32), angle=.66); L.lathe((x, 5.72, 4.6), [(.09, 0), (.10, .02), (.10, .22), (0, .24)], 'steel_dark', seg=12); L.disc((x, 5.725, 4.6), (0, -1, 0), .075, 'paint_white', 10)
        for a in (.0,): L.lathe((x, .0, 4.35), [(.78, 0), (.78, .008), (.70, .008), (.70, 0)], 'brass', seg=40, surf=None)

    # ---------------------------------------------------------------- the dance floor: panes of glass over old lamps. A few have gone out
    fx0, fz0, nx, nz = 9.0, 6.6, 10, 7; cols = (PINK, AQU, AMB, VIO); L.box((fx0 - .14, 0, fz0 - .14), (fx0 + nx + .14, .030, fz0 + nz + .14), 'steel_dark', 'metal', bevel=.012)
    for i in range(nx):
        for j in range(nz):
            c = cols[(i + 2 * j) % 4]; dead = rng.random() < .13; s = .05 if dead else (.30 + .16 * rng.random()); L.emit((fx0 + i + .035, .034, fz0 + j + .965), (.93, 0, 0), (0, 0, -.93), 'sign_pr_tile', HAL, s * 1.35, c)
    for i in range(0, nx, 2):
        for j in range(0, nz, 2): c = cols[(i + 2 * j) % 4]; L.light((fx0 + i + 1, .05, fz0 + j + 1), (1.7, 1.7), 9, c, HAL, dir=(0, 1, 0))
    L.lathe((14, 4.55, 10.1), [(0 if abs(a) > 1.57 else .46 * math.cos(a), .46 * math.sin(a)) for a in np.linspace(-math.pi / 2, math.pi / 2, 13)], 'gloss', seg=26, surf='glass'); L.tube([(14, 5.0, 10.1), (14, 6.0, 10.1)], .016, 'steel_dark', None, seg=6)     # the mirror ball
    for k in range(120):    # and what it throws at the walls
        a, y = rng.uniform(0, 2 * math.pi), rng.uniform(1.5, 5.6); d = A(math.cos(a), 0, math.sin(a)); e = min((25.84 - 14) / d[0] if d[0] > 0 else (14 - 2.16) / -d[0] if d[0] < 0 else 99, (15.6 - 10.1) / d[2] if d[2] > .02 else 99, (10.1 - 2.16) / -d[2] if d[2] < 0 else 99); p = A(14, y, 10.1) + d * e
        if abs(p[2] - 15.6) < .05 or 9 < p[0] < 19 and p[2] < 2.5 or p[2] < 2.5 and y < 3.4: continue
        n = A(-math.copysign(1, d[0]), 0, 0) if abs(abs(p[0] - 14) - 11.84) < .02 else A(0, 0, 1); u = np.cross((0, 1, 0), n); w = rng.uniform(.05, .10); L.emit(p + n * .012 - u * w / 2 - A(0, w / 2, 0), u * w, A(0, w * 1.15, 0), 'plain', HAL, .5, cols[k % 4] if k % 3 else (1, .9, .8))
    for a, b, sg in (((2.2, 5.4, 5.6), (25.8, 5.4, 6.2), 1.0), ((2.2, 5.5, 14.6), (25.8, 5.5, 13.4), 1.1)): bulbs(L, a, b, sg, 30, HAL)
    for a, b in (((2.2, 5.1, 3.6), (14, 5.7, 9.9)), ((25.8, 5.1, 3.6), (14, 5.7, 9.9)), ((2.2, 5.1, 14.9), (14, 5.7, 10.3)), ((25.8, 5.1, 14.9), (14, 5.7, 10.3))): flags(L, a, b, .55, rng, 17, HAL)
    for x, z, c in ((5.0, 9.5, TUNG), (23.0, 9.5, TUNG), (5.2, 13.2, PINK), (22.8, 13.2, AQU)): L.lathe((x, 4.35, z), [(.34, 0), (.30, .10), (.12, .30), (0, .36)], 'brass', seg=22); L.tube([(x, 4.7, z), (x, 6.0, z)], .010, 'steel_dark', None, seg=5); L.emit((x - .15, 4.37, z - .15), (.30, 0, 0), (0, 0, .30), 'plain', HAL, 4, c); L.light((x, 4.33, z), (.5, .5), 300, c, HAL)
    for x in (9.0, 14.0, 19.0): L.light((x, 5.1, 10.2), (1.4, 1.4), 74, (1, .66, .48), HAL); L.light((x, 4.2, 10.2), (3.0, 3.0), 60, (1, .58, .40), HAL, dir=(0, 1, 0))

    # ---------------------------------------------------------------- the walls to the sides: who is here, and chairs nobody sat on
    L.box((25.72, .75, 7.0), (25.85, 3.35, 11.0), 'steel_dark', 'metal', bevel=.03); L.mark('leaderboard', (25.71, 2.05, 9.0), -math.pi / 2, w=3.7, h=2.42); L.light((25.3, 2.1, 9.0), (2.2, 3.2), 26, (.8, .88, 1), HAL, dir=(-1, -.2, 0))
    L.box((2.15, 1.2, 7.4), (2.28, 3.36, 10.6), 'paint_brown', 'wood', bevel=.03); L.emit((2.292, 1.32, 10.48), (0, 0, -2.96), (0, 1.92, 0), 'sign_pr_banner', HAL, .85); L.light((2.7, 2.2, 9.0), (1.8, 2.8), 26, TUNG, HAL, dir=(1, -.2, 0))
    for k, z in enumerate((5.4, 6.2, 11.6, 12.4, 13.2)): pr('plastic_monobloc_chair_01', (2.62, 0, z), math.pi / 2 + rng.uniform(-.2, .2)); pr('plastic_monobloc_chair_01', (25.38, 0, z), -math.pi / 2 + rng.uniform(-.2, .2))
    DR.lay(L, 'plastic_monobloc_chair_01', 7.4, 13.0, roty(.6) @ rotx(-1.5)); hat(L, 2.62, .46, 6.2, 1); hat(L, 25.40, .46, 12.4, 2); hat(L, 7.0, 0, 6.3, 3); hat(L, 20.6, 0, 11.9, 4)
    for x, z, h in ((8.2, 5.4, .8), (19.8, 5.4, .8)): pr('coffee_table_round_01', (x, 0, z), h, .7)
    for x, z, w, h, k, a in ((8.05, 5.3, .22, .18, 1, .4), (8.38, 5.55, .15, .13, 3, 1.1), (19.7, 5.45, .24, .20, 0, .2), (20.02, 5.25, .14, .16, 2, .9)): gift(L, x, z, w, h, k, a, .325)
    for x, z, w, h, k, a in ((24.9, 4.9, .42, .36, 1, .2), (25.2, 5.6, .30, .5, 4, .6), (24.5, 5.45, .28, .24, 2, 1.0), (3.2, 4.7, .40, .44, 0, .3), (2.8, 13.9, .5, .38, 2, .5), (3.4, 14.2, .3, .3, 3, 1.2)): gift(L, x, z, w, h, k, a)
    bunch(L, 25.2, 2.6, 13.9, 6, rng, 1.9); bunch(L, 2.8, 2.7, 11.1, 5, rng, 1.9)
    for _ in range(11): balloon(L, rng.uniform(3, 25), 5.34 - .19, rng.uniform(5.5, 14.8), rng.uniform(.14, .19), PAINTS[rng.integers(5)], rng.uniform(.7, 1.5))        # the ones that got away
    for x, z, r in ((6.4, 12.9, .16), (21.5, 14.4, .15), (8.3, 9.0, .17), (19.9, 8.1, .14)): balloon(L, x, r * 1.3, z, r, PAINTS[int(x) % 5])
    for x, z in ((3.0, 15.2), (25.0, 15.2)): L.lathe((x, 0, z), [(.42, 0), (.48, .06), (.42, .5), (.5, .62), (.44, .62), (.4, .5)], 'concrete', seg=22, surf='concrete'); L.disc((x, .52, z), (0, 1, 0), .42, 'moss', 16); pr('pachira_aquatica_01', (x, .5, z), x, .95)

    # ---------------------------------------------------------------- the table. They have been waiting a long time
    L.box((13.25, .50, 18.3), (14.75, .56, 22.7), 'cloth', 'wood', bevel=.012); [L.box((x0, .20, z0), (x1, .50, z1), 'cloth', None, density=.8, collide=False) for x0, z0, x1, z1 in ((13.24, 18.29, 13.26, 22.71), (14.74, 18.29, 14.76, 22.71), (13.24, 18.28, 14.76, 18.30), (13.24, 22.70, 14.76, 22.72))]; [L.box((x - .04, 0, z - .04), (x + .04, .5, z + .04), 'paint_brown', 'wood', density=.4) for x in (13.5, 14.5) for z in (18.7, 22.3)]
    L.lathe((14, .56, 20.4), [(.33, 0), (.33, .02), (.27, .025), (.27, .16), (.255, .175), (.19, .175), (.19, .29), (.175, .305), (0, .305)], 'cloth', seg=30); L.lathe((14, .575, 20.4), [(.275, 0), (.285, .012), (.275, .03)], 'velour', seg=30, density=.5); L.lathe((14, .735, 20.4), [(.195, 0), (.205, .010), (.195, .026)], 'velour', seg=26, density=.5)
    for k in range(7): a = k * math.pi * 2 / 7; x, z = 14 + math.cos(a) * .125, 20.4 + math.sin(a) * .125; L.lathe((x, .863, z), [(.008, 0), (.008, .07), (0, .072)], PAINTS[k % 5], seg=6, density=.3); LX.flame(L, (x, .935, z), .035, CKE, 6)
    L.light((14, 1.15, 20.4), (.10,), 46, CANDLE, CKE, 'point'); LX.candles(L, 14.0, .56, 19.0, CKE, 3, 5, .12, 7); LX.candles(L, 14.0, .56, 21.8, CKE, 3, 8, .12, 7)
    for k, (x, z, a) in enumerate(((12.86, 19.0, math.pi / 2), (12.86, 20.4, math.pi / 2), (12.86, 21.8, math.pi / 2), (15.14, 19.0, -math.pi / 2), (15.14, 21.8, -math.pi / 2), (14.0, 23.15, math.pi))): pr('SchoolChair_01', (x, 0, z), a, .9); L.mark('partyhat', (x, 0, z), a, slot=k)
    pr('SchoolChair_01', (15.2, 0, 20.4), -math.pi / 2 + .5, .9); L.lathe((14.62, .561, 20.4), [(.10, 0), (.11, .008), (.07, .010), (0, .009)], 'paint_white', seg=18, density=.4); hat(L, 14.60, .57, 20.72, 1)       # the seat that is still free
    for x, z in ((13.38, 19.0), (13.38, 20.4), (13.38, 21.8), (14.62, 19.0), (14.62, 21.8), (14.0, 22.5)): L.lathe((x, .561, z), [(.10, 0), (.11, .008), (.07, .010), (0, .009)], 'paint_white', seg=18, density=.4)
    L.box((12.7, 1.62, 23.72), (15.3, 2.08, 23.85), 'paint_brown', 'wood', bevel=.02); L.emit((15.2, 1.65, 23.71), (-2.4, 0, 0), (0, .40, 0), 'sign_pr_late', CKE, .9); flags(L, (12.2, 2.75, 17.2), (15.8, 2.75, 17.2), .22, rng, 7, CKE); flags(L, (12.2, 2.75, 22.9), (15.8, 2.75, 22.9), .22, rng, 7, CKE); bunch(L, 12.5, 2.25, 17.0, 3, rng, 1.6, .15); hang(L, 'art_guest', (12.17, 1.75, 18.0), math.pi / 2, .9)
    for x, z, w, h, k, a in ((12.5, 23.3, .34, .3, 0, .3), (12.85, 23.5, .22, .22, 3, 1.0), (15.5, 23.4, .3, .4, 1, .4)): gift(L, x, z, w, h, k, a)

    # ---------------------------------------------------------------- the soft room: somewhere to swing about until everybody is here
    L.box((2.2, 0, 19.2), (6.8, .55, 23.8), 'velour', 'bouncy', bevel=.06); L.mark('bouncy', (4.5, .55, 21.5))
    for x, z in ((2.5, 19.5), (6.5, 19.5), (6.5, 23.5), (2.5, 23.5)): L.lathe((x, .5, z), [(.24, 0), (.27, .2), (.24, .5), (.27, .8), (.24, 1.1), (.27, 1.4), (.20, 1.62), (0, 1.7)], PAINTS[int(x + z) % 5], seg=16, surf='climb')
    for z in (18.0, 19.6, 21.2, 22.8): L.tube([(2.15, 4.3, z), (11.85, 4.3, z)], .045, 'paint_yellow', 'climb', seg=8, cseg=6)
    for x, z in ((8.2, 18.6), (10.4, 20.8)): L.tube([(x, 6.0, z), (x, 1.0, z)], .036, 'bark', 'climb', seg=8, cseg=5); L.lathe((x, .85, z), [(0, 0), (.08, .02), (.1, .09), (.05, .16)], 'bark', seg=10)
    for x, z, h, m in ((8.0, 23.1, .8, 'metal_red'), (9.3, 23.1, 1.6, 'metal_blue'), (10.6, 23.1, 2.4, 'metal_green'), (11.2, 18.0, 1.1, 'paint_yellow')): L.box((x - .58, 0, z - .58), (x + .58, h, z + .58), m, 'default', bevel=.07)
    L.box((2.15, 2.70, 16.6), (4.2, 2.90, 19.0), 'woodslat', 'wood', bevel=.04); shaft_ladder(L, (2.16, 0, 17.2), 2.9, (1, 0, 0), mat='metal_red'); L.box((2.4, 2.90, 16.9), (3.4, 3.12, 18.6), 'velour', 'fabric', bevel=.08); hat(L, 3.8, 2.90, 17.4, 2)
    for x, z, c in ((5.0, 18.6, TUNG), (9.0, 21.4, AMB)): L.lathe((x, 5.35, z), [(.30, 0), (.27, .09), (.11, .27), (0, .33)], 'metal_red', seg=18); L.tube([(x, 5.66, z), (x, 6.0, z)], .010, 'steel_dark', None, seg=5); L.emit((x - .12, 5.37, z - .12), (.24, 0, 0), (0, 0, .24), 'plain', PLY, 4, c); L.light((x, 5.33, z), (.5, .5), 360, c, PLY)
    for x, z in ((7.6, 17.2), (10.6, 22.0)): balloon(L, x, .2, z, .16, PAINTS[int(z) % 5])
    hold = Walls(L, ('brick_cream',), 3); hold.f = [f for f in hold.f if f[4] == PLY]; hold.w = np.ones(len(hold.f)) / max(len(hold.f), 1)
    for _ in range(30):
        r = hold.pick(.2, .2, rng.uniform(.8, 4.8), None, .5)
        if r: L.lathe(r[0] - A(0, .05, 0) + r[2] * .05, [(0, 0), (.08, .02), (.10, .06), (.06, .11), (0, .12)], PAINTS[rng.integers(5)], seg=9, surf='climb')

    # ---------------------------------------------------------------- the cloakroom: the computer, the way home, and the coats that were never picked up
    L.mark('computer', (20.6, 0, 23.30), math.pi); L.box((19.9, 1.55, 23.72), (21.3, 1.80, 23.85), 'steel_dark', 'metal', bevel=.015); L.emit((21.25, 1.57, 23.71), (-1.3, 0, 0), (0, .217, 0), 'sign_pr_desk', CLK, 1.5); L.light((20.6, 1.7, 23.3), (1.2, .2), 14, AMB, CLK, dir=(0, -.6, -1))
    L.mark('wayhome', (25.84, 0, 19.2), -math.pi / 2); L.light((24.9, 1.6, 19.6), (1.6, 1.8), 22, (.60, 1.0, .70), CLK, dir=(-1, -.3, 0)); GRN = (.46, 1.0, .60)
    for a, b in ((20.34, 20.46), (21.94, 22.06)): L.box((25.66, 0, a), (25.85, 2.42, b), 'steel_dark', 'metal', bevel=.012)
    L.box((25.66, 2.30, 20.34), (25.85, 2.42, 22.06), 'steel_dark', 'metal', bevel=.012); L.mark('exitdoor', (25.62, 1.02, 21.2), -math.pi / 2)
    for a, b, s in ((20.47, 21.19, 1), (21.21, 21.93, -1)):    # two leaves with a bar to push and a small window, and somewhere green behind it
        L.box((25.74, .012, a), (25.84, 2.29, b), 'metal_green', 'metal', bevel=.008); m = (a + b) / 2; L.tube([(25.66, 1.02, a + .08), (25.66, 1.02, b - .08)], .021, 'brass', 'metal', seg=10); [L.box((25.65, .98, z - .03), (25.75, 1.06, z + .03), 'steel_dark', 'metal', bevel=.006) for z in (a + .08, b - .08)]
        L.box((25.715, 1.42, m - .19), (25.75, 1.98, m + .19), 'steel_dark', 'metal', bevel=.008); L.emit((25.713, 1.46, m - .15), (0, 0, .30), (0, .48, 0), 'plain', CLK, .55, GRN); L.box((25.728, .05, a + .05), (25.745, .32, b - .05), 'brass', 'metal', bevel=.004)
    L.box((25.70, 2.50, 20.46), (25.85, 2.80, 21.94), 'steel_dark', 'metal', bevel=.015); L.emit((25.695, 2.535, 20.51), (0, 0, 1.38), (0, .23, 0), 'sign_pr_out', CLK, 1.6); L.light((25.55, 2.62, 21.2), (.24, 1.4), 20, GRN, CLK, dir=(-1, -.8, 0))
    L.box((16.15, .72, 19.98), (16.28, 3.26, 23.22), 'steel_dark', 'metal', bevel=.03); L.mark('partyboard', (16.29, 1.99, 21.6), math.pi / 2); L.light((16.75, 2.0, 21.6), (2.2, 2.6), 24, (.8, .88, 1), CLK, dir=(1, -.2, 0))
    L.tube([(16.55, 1.5, 17.0), (16.55, 1.5, 19.4)], .022, 'brass', 'climb', seg=8); L.tube([(16.55, 0, 17.0), (16.55, 1.5, 17.0)], .022, 'brass', 'metal', seg=8); L.tube([(16.55, 0, 19.4), (16.55, 1.5, 19.4)], .022, 'brass', 'metal', seg=8)
    for k in range(6): z = 17.3 + k * .36; m = ('velour', 'screen', 'rubber', 'acoustic', 'screen', 'velour')[k].replace('acoustic', 'red_paper'); L.lathe((16.55, .52 + .06 * (k % 3), z), [(.17, 0), (.15, .3), (.17, .72), (.07, .86), (.0, .88)], m, seg=10, surf='fabric', density=.7)
    pr('rubber_boots', (16.9, 0, 19.9), 1.2); pr('Ottoman_01', (18.7, 0, 23.1), .4, .9); pr('vintage_grandfather_clock_01', (24.9, 0, 23.45), math.pi); pr('wooden_display_shelves_01', (23.2, 0, 23.6), math.pi)
    q = next(q for q in L.props if q['name'] == 'wooden_display_shelves_01'); LX.stock(L, q, [('rubber_duck_toy', .9), ('vintage_flashlight', 1.0), ('Megaphone_01', .7), ('brass_vase_01', .6), ('rubber_duck_toy', .8), ('medical_box', .6)], 10, rng, 1.9)
    for x, z in ((19.0, 18.2), (23.2, 18.2), (19.0, 21.4), (23.2, 21.4)): L.box((x - .5, 3.54, z - .5), (x + .5, 3.60, z + .5), 'brass', skip='y+', bevel=.01); L.emit((x - .44, 3.538, z - .44), (.88, 0, 0), (0, 0, .88), 'plain', CLK, 1.6, TUNG); L.light((x, 3.52, z), (.9, .9), 96, TUNG, CLK)
    bunch(L, 25.3, 2.4, 17.0, 4, rng, 1.7); gift(L, 25.3, 17.6, .32, .3, 2, .4)

    birthday(L, rng, HAL)

    # ---------------------------------------------------------------- where everybody appears, and the marks the years have left
    for k in (2, 3, 1, 4, 8, 9, 7, 10, 0, 5, 6, 11): x, z = 9.0 + (k % 6) * 2.0, 13.9 + (k // 6) * 1.1; L.mark('spawn', (x, 0, z), math.atan2(-(14 - x), z - 3))
    W = Walls(L, ('red_paper', 'wallpaper'), 6)
    for c, w, zs in (('tally', .8, (CKE,)), ('eye', .5, (HAL,)), ('t_real', 1.5, (CLK,)), ('ape', .7, (CLK,)), ('claw', .8, (CKE,)), ('poster1', .6, (CLK,))): W.decal(c, w, w if not c.startswith('t_') else w / 4, 1.7, zs)
    for _ in range(34): x, z = rng.uniform(2.6, 25.4), rng.uniform(5.2, 23.4); (floor_decal(L, x, z, rng.uniform(.5, 1.3), str(rng.choice(['stain0', 'stain2', 'ring', 'scorch'])), rng.uniform(0, 6), .001, rng.uniform(.15, .4)) if P.zone(x, z) and not (8.6 < x < 19.4 and 6.2 < z < 13.9) else None)
    DR.papers(L, 21.6, 7.2, 6, 1.6, rng); DR.dying(L, rng, 2, (HAL,), 6)
    tidy(L); return L, P, Z, dict(title='The Party Room', materials={**{k: v for k, v in mats_all(L).items()}}, sky=(0, 0, 0), ground_markers=('spawn',), probe_y=[.5, 1.6, 3.2, 5.2], spp=32)
def mats_all(L):
    used = sorted({p.mat for p in L.patches}); own = dict(cloth=CLOTH, gloss=GLOSS); return {k: own[k] if k in own else dict(MATS[k], uv=UVS[k]) for k in used}
if __name__ == '__main__':
    L, P, Z, meta = make(); Builder(L, P, Z, None, meta).run()
