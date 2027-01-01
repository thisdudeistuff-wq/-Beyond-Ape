"""The Canopy as a place to play in: a tree house with rope bridges to the galleries, a raised deck round it with a way through to every side, signs that say what is where, an entrance with a sky, and a market with stalls."""
import math
import numpy as np
from dress import *
from lobby_extra import curve, PR_box, TUNG
WARM = (1.0, .66, .34); CORAL = (1.0, .24, .16); TEAL = (.10, .86, .80); LEAF = (.40, 1.0, .22); GOLD = (1.0, .60, .10); PINK = (1.0, .16, .46); SKYB = (.24, .56, 1.0); VIO = (.56, .24, 1.0)
PAPER = (CORAL, GOLD, TEAL, PINK, LEAF, SKYB)
MATS.update(mural_jungle=dict(tex='mural_jungle'), lounge_teal=dict(tex='plaster', tint=(.13, .34, .35)), hub_teal=dict(tex='plaster', tint=(.07, .40, .40)), hub_coral=dict(tex='plaster', tint=(.80, .20, .13)), hub_gold=dict(tex='plaster', tint=(.86, .52, .10)), hub_leaf=dict(tex='plaster', tint=(.20, .44, .13)), hub_ink=dict(tex='plaster', tint=(.055, .060, .095), rough=-.3), hub_green=dict(tex='carpet', tint=(.16, .40, .50)), brick_warm=dict(tex='brick', tint=(1.22, .54, .36)))
UVS.update(brick_warm=2.0, mural_jungle=11.0, lounge_teal=2.0, hub_teal=1.2, hub_coral=1.2, hub_gold=1.2, hub_leaf=1.2, hub_ink=1.2, hub_green=1.7)
CX, CZ, TOP = 23.0, 20.0, 4.3
pol = lambda a, r, y=0.0, c=(CX, CZ): A(c[0] + math.cos(a) * r, y, c[1] + math.sin(a) * r)
deg = math.radians

def ring(L, r0, r1, a0, a1, y0, y1, mat, edge, surf='wood', c=(CX, CZ), step=.11, under=False):
    """A piece of a ring with a top, its two round sides and its two ends. Boards run outwards."""
    n = max(2, int(abs(a1 - a0) / step)); T = np.linspace(a0, a1, n + 1); rm = (r0 + r1) / 2; l = rm * abs(a1 - a0); z = L.zone_at(*pol((a0 + a1) / 2, rm, 0, c)[[0, 2]], y1 + .2)
    def strip(P, N, uv, size, m, s):
        P, N, uv = np.array(P), np.array(N), np.array(uv); I = []; q = np.array([[i / n, j] for i in range(n + 1) for j in (0, 1)])
        for i in range(n): k = 2 * i; t = [k, k + 1, k + 3, k, k + 3, k + 2]; I += t if np.cross(P[k + 1] - P[k], P[k + 3] - P[k]) @ N[k] > 0 else t[::-1]
        L.patch(m, P, N, uv, q, I, size, z, s)
    u = L.uvscale.get(mat, 1.0); strip([pol(t, r, y1, c) for t in T for r in (r0, r1)], [A(0, 1, 0)] * (2 * n + 2), [(r / u, t * rm / u) for t in T for r in (r0, r1)], (l, r1 - r0), mat, surf); e = L.uvscale.get(edge, 1.0)
    for r, s in ((r0, -1), (r1, 1)): strip([pol(t, r, y, c) for t in T for y in (y0, y1)], [pol(t, s, 0, (0, 0)) for t in T for _ in (0, 1)], [(t * r / e, y / e) for t in T for y in (y0, y1)], (l, y1 - y0), edge, surf)
    if under: strip([pol(t, r, y0, c) for t in T for r in (r0, r1)], [A(0, -1, 0)] * (2 * n + 2), [(r / u, t * rm / u) for t in T for r in (r0, r1)], (l, r1 - r0), mat, surf)
    if abs(a1 - a0) < 6.2:
        for t, s in ((a0, -1), (a1, 1)): d = pol(t, 1, 0, (0, 0)); m = A(-d[2], 0, d[0]) * s; o, v = pol(t, r0, y0, c), d * (r1 - r0); w = A(0, y1 - y0, 0); (L.quad(o, v, w, edge, surf, zone=z, split=False) if np.cross(v, w) @ m > 0 else L.quad(o + v, -v, w, edge, surf, zone=z, split=False))

def strand(L, a, b, sag, zone, n=12, cols=PAPER, k=0, bulb=.046, power=0.0):
    """A string of coloured lamps between two points."""
    a, b = A(*a), A(*b); T = np.linspace(0, 1, n * 2 + 1); P = [a + (b - a) * t - A(0, 4 * sag * t * (1 - t), 0) for t in T]; L.tube(P, .009, 'rubber', None, seg=4, density=.25)
    for i, p in enumerate(P[1::2]):
        c = cols[(i + k) % len(cols)]; L.lathe(p - A(0, .05, 0), [(.018, 0), (.022, .03), (.012, .05)], 'brass', seg=5, density=.2)
        for u in (A(1, 0, 0), A(0, 0, 1)):
            for s in (1, -1): q = [p + u * bulb * s - A(0, .095, 0), p - A(0, .165, 0), p - u * bulb * s - A(0, .095, 0), p - A(0, .045, 0)]; L.emissive.append(dict(P=q, N=norm(np.cross(q[1] - q[0], q[3] - q[0])), tex='plain', zone=zone, strength=1.5, color=c))
    if power: m = (a + b) / 2 - A(0, sag + .2, 0); L.light(m, (.5, .3), power, WARM, zone, 'point')

def paper(L, p, r, zone, col, power=40, cord=.6):
    """A paper lantern on a cord: round, ribbed and lit from inside."""
    c = A(*p); seg, rows = 12, 7; w = lambda i: math.sin(math.pi * (i + .55) / (rows + .1)); q = lambda i, j: c + A(math.cos(2 * math.pi * j / seg) * w(i), math.cos(math.pi * (i + .55) / (rows + .1)) * .92, math.sin(2 * math.pi * j / seg) * w(i)) * r
    for i in range(rows - 1):
        for j in range(seg): P = [q(i + 1, j + 1), q(i + 1, j), q(i, j), q(i, j + 1)]; n = norm(sum(P) / 4 - c); L.emissive.append(dict(P=P, N=n, tex='plain', zone=zone, strength=(.62 if i % 2 else .78) * (1.12 - .07 * i), color=col))
    for y in (.90, -.94): L.lathe(c + A(0, y * r, 0), [(0, -.012), (r * .30, -.012), (r * .30, .012), (0, .012)], 'brass', seg=10, density=.3)
    L.tube([c + A(0, r * .9, 0), c + A(0, r * .9 + cord, 0)], .007, 'rubber', None, seg=4, density=.2); L.light(c, (r,), power, tuple(.45 * v + .55 * w_ for v, w_ in zip(col, WARM)), zone, 'point')

def puff(L, x, z, r, mat, y=0.0):
    """Something soft to drop on to."""
    L.lathe((x, y, z), [(r * .86, 0), (r, r * .20), (r * .96, r * .48), (r * .70, r * .74), (r * .32, r * .84), (0, r * .82)], mat, seg=22, surf='fabric', density=.7)

def board(L, key, p, n, w, zone, col, strength=1.5, glow=0, back=None, h=None):
    """A lit name on a dark board; back: another name on its far side."""
    p, u, n = on_wall(L, p, n); h = h or w / 6; t = .045; lo, hi = -A(w / 2 + .05, h / 2 + .05, t), A(w / 2 + .05, h / 2 + .05, t); L.box(p + lo, p + hi, 'hub_ink', None, bevel=.015, zone=zone, R=roty(math.atan2(n[0], n[2])), at=p, density=.5, collide=False)
    for s, k in ((1, key), (-1, back)):
        if k: L.emit(p - u * s * w / 2 - A(0, h / 2, 0) + n * s * (t + .006), u * s * w, A(0, h, 0), 'sign_' + k, zone, strength)
    if glow: L.light(p + n * .5 - A(0, h * .4, 0), (w * .8, .2), glow, col, zone, dir=tuple(n * .6 + A(0, -1, 0)))

# ================================================================================================ the tree house
def bridge(L, a, b, zone, w=1.30, sag=.26):
    """Planks on two ropes, with ropes to hold on to."""
    a, b = A(*a), A(*b); l = float(np.linalg.norm(b - a)); n = int(l / .30); d = norm(b - a); s = A(-d[2], 0, d[0]); yaw = math.atan2(d[0], d[2]); at = lambda t: a + (b - a) * t - A(0, 4 * sag * t * (1 - t), 0); g = np.random.default_rng(5)
    for i in range(n): c = at((i + .5) / n); k = g.uniform(-.025, .025); L.box(c - A(w / 2 + k, .055, .125), c + A(w / 2 - k, 0, .125), 'plank', 'wood', bevel=.012, zone=zone, R=roty(yaw + g.normal() * .012), at=c, density=.6)
    T = np.linspace(0, 1, 13)
    for e in (-1, 1):
        o = s * e * w / 2; L.tube([at(t) + o * .86 - A(0, .07, 0) for t in T], .026, 'bark', None, seg=6, density=.4); hi = lambda t: at(t) + o * 1.06 + A(0, .86 + .05 * math.cos(t * 6.28), 0); L.tube([hi(t) for t in T], .034, 'bark', 'climb', seg=8, cseg=5, density=.5); L.tube([at(t) + o * 1.02 + A(0, .46, 0) for t in T], .018, 'bark', 'climb', seg=6, cseg=4, density=.4)
        for t in T[1:-1]: L.tube([at(t) + o * .98 - A(0, .05, 0), hi(t)], .013, 'bark', None, seg=5, density=.3)
    for p in (a, b):
        for e in (-1, 1): q = p + s * e * w * .55; L.tube([q - A(0, .30, 0), q + A(0, 1.02, 0)], .055, 'plank', 'climb', seg=8, cseg=5, caps=True, density=.5)
def treehouse(L, zone):
    """Round the trunk at the height of the galleries. Posts to hop up, ropes to climb, a bridge to either side."""
    ring(L, .70, 3.0, 0, 2 * math.pi, TOP - .12, TOP, 'woodslat', 'paint_brown', c=(CX, CZ), step=.16, under=True); L.lathe((CX, TOP - .16, CZ), [(3.06, 0), (3.06, .19), (2.98, .19)], 'plank', seg=44, surf='climb', density=.5)
    for k in range(8): a = k * math.pi / 4 + .39; L.tube([pol(a, .62, 2.75), pol(a, 1.6, 3.62), pol(a, 2.75, TOP - .14)], .085, 'bark', 'climb', seg=8, cseg=5, density=.5)
    gate = lambda q: min(abs((q - v + 180) % 360 - 180) for v in (0, 180, 262)) < 15
    R = [q for q in range(0, 360, 15)]
    for q in R:
        if gate(q): continue
        p = pol(deg(q), 2.90); L.tube([p + A(0, TOP, 0), p + A(0, TOP + .84, 0)], .042, 'plank', 'climb', seg=7, cseg=4, caps=True, density=.4)
        if not gate(q + 15): [L.tube([pol(deg(q + 15 * t), 2.90, TOP + y - .03 * math.sin(math.pi * t)) for t in (0, .5, 1)], r, 'bark', 'climb', seg=6, cseg=4, density=.4) for y, r in ((.78, .026), (.46, .018))]
    for i in range(11):        # posts to hop up on, each a little higher than the last
        a = deg(74 - 17.2 * i); y = .44 + .365 * i; p = pol(a, 3.95); L.tube([p, p + A(0, y - .05, 0)], .10, 'bark', 'climb', seg=10, cseg=6, density=.5); L.lathe(p + A(0, y - .09, 0), [(.12, 0), (.44, .02), (.46, .06), (.44, .09), (0, .09)], 'woodslat', seg=18, surf='wood', density=.6); L.lathe(p + A(0, y - .09, 0), [(.455, .015), (.475, .045), (.455, .078)], ('hub_coral', 'hub_gold', 'hub_teal', 'hub_leaf')[i % 4], seg=18, density=.3)
    bridge(L, (CX - 2.95, TOP, CZ), (14.40, TOP, CZ), zone); bridge(L, (CX + 2.95, TOP, CZ), (31.60, TOP, CZ), zone)
    for q, m in ((40, 'hub_coral'), (75, 'hub_gold'), (122, 'hub_teal')): p = pol(deg(q), 2.05); puff(L, p[0], p[2], .46, m, TOP)
    p = pol(deg(310), 2.1, TOP); L.prop('wooden_crate_01', p, .6, .8); L.prop('binoculars', p + A(0, .40, 0), 2.2, 1.0); p = pol(deg(215), 2.0, TOP); L.prop('potted_plant_04', p, 1, 1.0)
    for i, q in enumerate((30, 105, 150, 225, 300)): p = pol(deg(q), 3.25, TOP - .62); paper(L, p, .22, zone, PAPER[i], 95, .28)
    for a, y1 in ((deg(140), 1.0), (deg(232), .8), (deg(20), 1.3)):        # ropes down from the edge, with knots
        x, _, z = pol(a, 3.12); L.tube([(x + .05 * math.sin(k), y1 + (TOP + .1 - y1) * k / 8, z + .05 * math.cos(k * 1.3)) for k in range(9)], .034, 'bark', 'climb', seg=8, cseg=5); [L.lathe((x, y, z), [(0, -.06), (.07, -.02), (.07, .03), (0, .07)], 'bark', seg=8, surf='climb', density=.3) for y in np.arange(y1, TOP - .3, .62)]
def crown(L, rng, tips, zone):
    """Leaves, and a lot of them."""
    for i, (e, a) in enumerate(tips): L.prop('fern_far', e - A(0, .18, 0), a + rng.uniform(-1, 1), rng.uniform(2.3, 3.1)); (i % 2 == 0) and L.prop('calathea_orbifolia_01', e - A(0, .30, 0), a + rng.uniform(-1, 1), rng.uniform(2.0, 2.8))
    for i in range(16): a = i * 2.4; r = .5 + (i % 4) * .55; y = 8.2 + (i % 5) * .36; L.prop('fern_far', (CX + math.cos(a) * r, y, CZ + math.sin(a) * r), a, rng.uniform(2.5, 3.3))
    for k in range(6): p = pol(k * 1.047 + .5, 2.3 + .5 * (k % 2), 6.0 + .8 * (k % 3)); paper(L, p, .17, zone, PAPER[(k * 2 + 1) % 6], 105, .5)
    for k in range(4): L.light(pol(k * 1.571 + .2, 4.6, 7.4), (.7, .7), 120, (1.0, .90, .72), zone, dir=tuple(-pol(k * 1.571 + .2, 1, .25, (0, 0))))
    for i in range(9): a = i * .698 + .2; r = 2.2 + (i % 3) * .7; y = 8.8 - (i % 3) * .5; n = 7; l = 1.3 + (i % 4) * .45; L.tube([pol(a, r + .04 * math.sin(k), y - l * k / n) for k in range(n + 1)], .014, 'hub_leaf', None, seg=5, density=.3)

# ================================================================================================ the floor of the hall
def deck(L, zone):
    """Four pieces of terrace round the tree, one colour each, with a broad way between them to every side."""
    pr = L.prop
    for i, (m, c, glowc) in enumerate((('hub_coral', 45, CORAL), ('hub_leaf', 135, LEAF), ('hub_teal', 225, TEAL), ('hub_gold', 315, GOLD))):
        a0, a1 = deg(c - 29), deg(c + 29); ring(L, 5.35, 7.75, a0, a1, 0, .30, 'woodslat', 'paint_brown'); ring(L, 7.20, 7.66, a0 + .05, a1 - .05, .30, .68, m, m, 'fabric'); ring(L, 7.56, 7.72, a0 + .05, a1 - .05, .68, 1.04, m, m, 'fabric')
        n = 14
        for k in range(n):      # light under the edge
            t0, t1 = a0 + (a1 - a0) * k / n, a0 + (a1 - a0) * (k + 1) / n; P = [pol(t0, 5.34, .20), pol(t1, 5.34, .20), pol(t1, 5.34, .245), pol(t0, 5.34, .245)]; N = -pol((t0 + t1) / 2, 1, 0, (0, 0)); P = P if np.cross(P[1] - P[0], P[3] - P[0]) @ N > 0 else P[::-1]; L.emissive.append(dict(P=P, N=N, tex='plain', zone=zone, strength=1.3, color=glowc))
            if k % 3 == 1: L.light(pol((t0 + t1) / 2, 5.20, .16), (.5, .06), 10, glowc, zone, dir=tuple(N + A(0, -.5, 0)))
        p = pol(deg(c), 6.35, .30); (pr('outdoor_table_chair_set_01', p, c * .1) if i % 2 else pr('coffee_table_round_01', p, c * .1, .9))
        if i % 2 == 0: [puff(L, *pol(deg(c + s), 6.25, 0)[[0, 2]], .44, ('hub_gold', 'hub_leaf', 'hub_coral')[(i // 2 + j) % 3], .30) for j, s in enumerate((-12, 12))]
        for s in (-1, 1):
            x, _, z = pol(deg(c + s * 25), 5.85); L.lathe((x, .30, z), [(.34, 0), (.40, .05), (.34, .42), (.42, .52), (.36, .52), (.33, .42)], m, seg=20, surf='concrete'); L.disc((x, .74, z), (0, 1, 0), .35, 'moss', 14); pr('pachira_aquatica_01', (x, .70, z), x + z, .92)
            x, _, z = pol(deg(c + s * 27.2), 7.45); L.tube([(x, .3, z), (x, 3.55, z)], .05, 'plank', 'climb', seg=8, cseg=5, caps=True, density=.5); L.lathe((x, 3.5, z), [(.05, 0), (.085, .03), (.05, .12), (0, .15)], 'brass', seg=10)
def ways(L, zone):
    """A gate on each of the four ways. Going out it names what is there; coming in, it says The Canopy."""
    for c, signs in ((270, (('wy_dep', GOLD), ('wy_hunt', CORAL))), (0, (('wy_shop', PINK), ('wy_mirror', GOLD))), (90, (('wy_market', CORAL), ('wy_mine', GOLD))), (180, (('wy_lounge', TEAL), ('wy_gym', LEAF)))):
        d = pol(deg(c), 1, 0, (0, 0)); s = A(-d[2], 0, d[0]); o = pol(deg(c), 7.45); P = [o + s * 3.30 * k for k in (-1, 1)]; H = 3.52        # the lamp posts of the two decks carry the board
        L.tube([P[0] + A(0, H - .1, 0), P[1] + A(0, H - .1, 0)], .045, 'plank', 'climb', seg=8, cseg=5, density=.5); right = np.cross(A(0, 1, 0), -d)      # to the right of somebody who walks out
        for j, (k, col) in enumerate(signs): e = -1 if j == 0 else 1; q = o + right * e * 1.42 + A(0, H - .52, 0); board(L, k, q, -d, 2.56, zone, col, 1.25, 16, 'canopy_in' if j == 0 else {270: 'wy_market', 0: 'wy_lounge', 90: 'wy_dep', 180: 'wy_shop'}[c]); [L.tube([q + right * v + A(0, .25, 0), q + right * v + A(0, .44, 0)], .010, 'steel_dark', None, seg=5, density=.3) for v in (-1.0, 1.0)]
def strings(L, zone):
    for i, (x, z) in enumerate(((14.5, 12.0), (14.5, 17.4), (14.5, 23.6), (14.5, 29.0), (31.5, 12.0), (31.5, 16.8), (31.5, 25.2), (31.5, 29.0))): s = 1 if x < CX else -1; strand(L, (x, 5.5, z), (CX - s * .6, 8.3, CZ + (z - CZ) * .08), 1.0, zone, 13, k=i, power=34)
    for i, a in enumerate((45, 135, 225, 315)): p, q = pol(deg(a - 27.2), 7.45, 3.5), pol(deg(a + 27.2), 7.45, 3.5); strand(L, p, q, .45, zone, 8, k=i)
def finger(L, x, z, zone, rows, away):
    """A post with a pointing board for everything there is. rows: (sign, height, side it points to, colour)."""
    L.tube([(x, 0, z), (x, 2.72, z)], .065, 'plank', 'climb', seg=9, cseg=5, caps=True, density=.5); L.lathe((x, 0, z), [(.26, 0), (.24, .06), (.10, .10), (.07, .20)], 'steel_dark', seg=14); L.lathe((x, 2.72, z), [(.07, 0), (.10, .03), (.06, .12), (0, .15)], 'brass', seg=10); g = np.random.default_rng(int(x * 7))
    for k, y, s, col in rows:
        w, h, t = 1.44, .25, .028; yaw = g.normal() * .05; R = roty(yaw); o = A(x, y, z); f = lambda a, b, c: o + R @ A(a, b, c); x0, x1 = (-.16, w - .16) if s >= 0 else (-w + .16, .16); m = f((x0 + x1) / 2, 0, .09); L.box(m - A((x1 - x0) / 2, h / 2, t), m + A((x1 - x0) / 2, h / 2, t), 'plank', 'wood', bevel=.008, zone=zone, R=R, at=m, density=.7)
        L.emit(f(x0 + .01, -h / 2 + .006, .09 + t + .004), R @ A(x1 - x0 - .02, 0, 0), A(0, h - .012, 0), 'sign_' + k, zone, .95)
        if s: e = x1 if s > 0 else x0; P = [f(e, -h / 2 - .05, .09 + t), f(e + s * .22, 0, .09 + t), f(e, h / 2 + .05, .09 + t)]; L.patch('plank', P if s > 0 else P[::-1], [R @ A(0, 0, 1)] * 3, [(0, 0), (.2, .1), (0, .2)], [(0, 0), (1, .5), (0, 1)], [0, 1, 2], (.3, .3), zone); Q = [p - R @ A(0, 0, 2 * t) for p in P]; L.patch('plank', Q[::-1] if s > 0 else Q, [R @ A(0, 0, -1)] * 3, [(0, 0), (.2, .1), (0, .2)], [(0, 0), (1, .5), (0, 1)], [0, 1, 2], (.3, .3), zone)
    L.light((x, 2.9, z + .9), (.5, .1), 40, WARM, zone, dir=(0, -1, -.55))

# ================================================================================================ the rooms round it
def arrivals(L, ENT):
    """Where everybody lands: seven metres high, the forest painted on every wall, and the whole hall in front of you."""
    for x in (18.4, 23.0, 27.6):
        for z in (32.4, 35.6): L.emit((x - 1.5, 6.97, z - 1.0), (3.0, 0, 0), (0, 0, 2.0), 'plain', ENT, .55, (.62, .74, 1.0)); L.light((x, 6.9, z), (3.0, 2.0), 105, (.78, .84, 1.0), ENT); [L.box((x + e * 1.62 - .12, 6.55, z - 1.24), (x + e * 1.62 + .12, 7.0, z + 1.24), 'paint_brown', skip='y+', bevel=.02, density=.5) for e in (-1, 1)]; [L.box((x - 1.5, 6.55, z + e * 1.12 - .12), (x + 1.5, 7.0, z + e * 1.12 + .12), 'paint_brown', skip='y+', bevel=.02, density=.5) for e in (-1, 1)]
    for i, (x, y, z, r) in enumerate(((18.0, 4.9, 33.4, .36), (20.0, 5.5, 36.2, .28), (21.0, 5.0, 31.6, .25), (25.4, 5.4, 31.9, .30), (26.3, 4.8, 36.0, .36), (28.3, 5.3, 33.6, .28), (23.1, 5.9, 34.2, .42))): paper(L, (x, y, z), r, ENT, PAPER[i % 6], 62, 6.9 - y - r)
    for x in (18.15, 27.85): L.box((x - .17, 0, 29.84), (x + .17, 6.5, 30.16), 'plank', 'climb', bevel=.03, density=.7); L.tube([(x, 5.2, 30), (x + (.9 if x < 23 else -.9), 6.35, 30)], .07, 'plank', None, seg=7, density=.5)
    L.box((17.9, 6.36, 29.80), (28.1, 7.05, 30.20), 'plank', 'climb', bevel=.03, density=.7); board(L, 'title', (23, 5.72, 29.98), (0, 0, 1), 5.4, ENT, GOLD, 1.5, 60, 'wy_hang', .90); [L.tube([(x, 6.18, 29.98), (x, 6.40, 29.98)], .014, 'steel_dark', None, seg=5) for x in (20.9, 25.1)]
    finger(L, 19.9, 31.7, ENT, (('wy_lounge', 2.34, -1, TEAL), ('wy_gym', 2.02, -1, LEAF), ('wy_dep', 1.70, 0, GOLD), ('wy_behind', 1.38, 0, CORAL)), 1); finger(L, 26.1, 31.7, ENT, (('wy_shop', 2.34, 1, PINK), ('wy_mirror', 2.02, 1, GOLD), ('wy_hunt', 1.70, 1, CORAL), ('wy_behind', 1.38, 0, CORAL)), 1)
    for x, z, a in ((16.9, 36.3, 0), (29.1, 31.1, 2)): L.prop('fern_02', (x, 0, z), a, 1.5)
def lounge(L, LNG):
    """Cabinets to play at, something soft to lie on, plants, and the fire."""
    for i, (x, m, c) in enumerate(((7.0, 'hub_coral', CORAL), (8.05, 'hub_gold', GOLD), (9.10, 'hub_teal', TEAL))):
        z = 20.16; B = lambda a, b, mt, sf='wood', bv=.012: L.box(A(x, 0, z) + A(*a), A(x, 0, z) + A(*b), mt, sf, bevel=bv, density=.8)
        B((-.36, 0, 0), (.36, .74, .60), 'hub_ink'); [B((s * .36 - .025, 0, 0), (s * .36 + .025, 1.72, .46), m) for s in (-1, 1)]; [B((s * .36 - .025, .0, .40), (s * .36 + .025, .86, .78), m) for s in (-1, 1)]; B((-.34, .70, .36), (.34, .78, .78), 'hub_ink'); B((-.34, .78, 0), (.34, 1.66, .16), 'hub_ink'); B((-.36, 1.46, .0), (.36, 1.74, .44), m)
        R = rotx(-.20); q = A(x, .80, z + .30); L.emit(q - A(.31, 0, 0), (.62, 0, 0), R @ A(0, .62, 0), f'sign_arcade{i + 1}', LNG, .95); L.emit(A(x - .33, 1.49, z + .446), (.66, 0, 0), (0, .22, 0), 'plain', LNG, 1.0, c); L.light((x, 1.15, z + .55), (.5, .4), 16, c, LNG, dir=(0, -.2, 1))
        L.tube([(x - .15, .78, z + .60), (x - .15, .88, z + .60)], .010, 'steel', None, seg=6); L.lathe((x - .15, .88, z + .60), [(0, 0), (.026, .012), (.026, .034), (0, .05)], 'metal_red', seg=10); [L.lathe((x + .04 + .09 * k, .78, z + .58 + .05 * (k % 2)), [(.026, 0), (.026, .014), (0, .018)], ('metal_red', 'paint_yellow', 'metal_blue')[k], seg=10) for k in range(3)]
        puff(L, x, z + 1.35, .34, m)
    for x, z, m in ((8.6, 25.6, 'hub_coral'), (10.0, 24.3, 'hub_gold'), (10.2, 26.2, 'hub_teal')): puff(L, x, z, .58, m)
    for i, (x, z) in enumerate(((3.6, 27.4), (10.6, 22.9), (10.9, 27.6))): paper(L, (x, 2.9, z), .27, LNG, PAPER[(i * 2 + 1) % 6], 54, .75)
    for k, (x, z) in enumerate(((2.6, 21.0), (11.3, 21.0), (11.3, 29.3))): L.lathe((x, 0, z), [(.36, 0), (.42, .05), (.36, .44), (.44, .54), (.38, .54), (.35, .44)], ('hub_gold', 'hub_coral', 'hub_leaf')[k], seg=20, surf='concrete'); L.disc((x, .46, z), (0, 1, 0), .37, 'moss', 14); L.prop('pachira_aquatica_01', (x, .44, z), x, .95)
def departures(L, DEP, xs, looks):
    """Every door has its own piece of wall, up to the roof, made of the place behind it."""
    for x, (wall, col) in zip(xs, looks):
        L.box((x - 2.46, 4.38, 2.02), (x + 2.46, 6.05, 2.44), wall, None, bevel=.02, density=.7, skip='y-'); L.emit((x - 2.2, 4.44, 2.452), (4.4, 0, 0), (0, .05, 0), 'plain', DEP, 1.25, col); L.light((x, 4.6, 2.8), (3.6, .2), 60, col, DEP, dir=(0, .7, -.5)); L.light((x, 5.5, 4.6), (1.6, .5), 120, WARM, DEP, dir=(0, -1, -.35))
    for s in (-1, 1): L.box((23 + s * 9.9 - .9, 0, 9.0), (23 + s * 9.9 + .9, .02, 9.9), 'rubber', None, skip='y-', bevel=.005)
def stall(L, x, z, s, zone, mats, goods, seed):
    """A market stall that looks at the aisle. s: which way it faces along x."""
    g = np.random.default_rng(seed); w, d = 2.5, 1.15; B = lambda a, b, m, sf='wood', bv=.015: L.box(np.minimum(A(x, 0, z) + A(a[0] * s, a[1], a[2]), A(x, 0, z) + A(b[0] * s, b[1], b[2])), np.maximum(A(x, 0, z) + A(a[0] * s, a[1], a[2]), A(x, 0, z) + A(b[0] * s, b[1], b[2])), m, sf, bevel=bv, density=.7)
    for a in (-1, 1): B((d / 2 - .06, 0, a * w / 2 - .05), (d / 2 + .04, 2.35, a * w / 2 + .05), 'plank', 'climb'); B((-d / 2 - .04, 0, a * w / 2 - .05), (-d / 2 + .06, 2.95, a * w / 2 + .05), 'plank', 'climb')
    B((-.10, 0, -w / 2), (d / 2, .62, w / 2), 'plank'); B((-.16, .62, -w / 2 - .06), (d / 2 + .10, .68, w / 2 + .06), 'woodslat'); B((-d / 2, 1.32, -w / 2), (-d / 2 + .34, 1.36, w / 2), 'woodslat'); B((-d / 2 - .03, 0, -w / 2), (-d / 2 + .02, 2.2, w / 2), 'woodslat'); k = 7
    for i in range(k):      # the cloth, in stripes, in front and behind the ridge
        z0, e = z - w / 2 - .12 + (w + .24) * i / k, A(0, 0, (w + .24) / k); a = A(x - s * (d / 2 + .12), 2.98, z0); f = A(s * (d + .55), -.62, 0); m = mats[i % 2]
        for v in (1, -1): o = a if v * s < 0 else a + e; u = e if v * s < 0 else -e; n_ = np.cross(u, f); L.quad(o, u, f, m, None, zone=zone, density=.5, split=False) if (n_[1] > 0) == (v > 0) else L.quad(o + f, u, -f, m, None, zone=zone, density=.5, split=False)
        b = a + f; L.quad(*((b + e, -e, A(0, -.18, 0)) if s < 0 else (b, e, A(0, -.18, 0))), m, None, zone=zone, density=.4, split=False) if False else [L.quad(b + (e if v > 0 else 0 * e), -e * v, A(0, -.18, 0), m, None, zone=zone, density=.4, split=False) for v in (1, -1)]
    L.tube([(x + s * (d / 2 + .0), 2.36, z - w / 2 - .1), (x + s * (d / 2 + .0), 2.36, z + w / 2 + .1)], .03, 'plank', 'climb', seg=7, cseg=5)
    for i in range(7): n, k_ = goods[g.integers(len(goods))]; b = PR_box(n); L.prop(n, (x + s * (.22 + g.uniform(-.14, .16)), .68 - b[0][1] * k_, z - w / 2 + .25 + i * (w - .5) / 6), g.uniform(0, 6), k_); L.props[-1]['fixed'] = True
    for i in range(6): n, k_ = goods[g.integers(len(goods))]; b = PR_box(n); k_ *= .8; L.prop(n, (x - s * (d / 2 - .18), 1.36 - b[0][1] * k_, z - w / 2 + .3 + i * (w - .6) / 5), g.uniform(0, 6), k_); L.props[-1]['fixed'] = True
    paper(L, (x + s * .15, 2.22, z), .15, zone, PAPER[seed % 6], 44, .28)
def bazaar(L, MKT):
    """Four stalls along the aisle and lanterns over all of it."""
    G = ([('brass_vase_01', .55), ('vintage_oil_lamp', .8), ('brass_vase_01', .4)], [('bananas', 1.0), ('bananas', .8), ('wicker_basket_01', .30)], [('rubber_duck_toy', .8), ('binoculars', .9), ('vintage_flashlight', 1.0), ('Megaphone_01', .7)], [('garden_gnome', .55), ('concrete_cat_statue', .8), ('potted_plant_04', .45)])
    for i, (x, z, s, m) in enumerate(((19.0, 45.5, 1, ('hub_coral', 'awning_pale')), (19.0, 50.5, 1, ('hub_teal', 'awning_pale')), (27.0, 45.5, -1, ('hub_gold', 'awning_pale')), (27.0, 50.5, -1, ('hub_leaf', 'awning_pale')))): stall(L, x, z, s, MKT, m, G[i], 20 + i)
    for i in range(18): x, z = 12.0 + (i % 6) * 4.4 + (.8 if i // 6 % 2 else -.6), 41.6 + (i // 6) * 6.4 + .9 * math.sin(i * 2.2); y = 5.5 + .5 * math.sin(i * 1.7); paper(L, (x, y, z), .26 + .05 * (i % 3), MKT, PAPER[(i * 5 + i // 6) % 6], 58, 7.4 - y)
