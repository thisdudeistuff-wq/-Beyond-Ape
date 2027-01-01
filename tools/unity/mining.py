"""What stands in the mine and in the market: pickaxes, ore, gates, the machine that turns ore into amber, and the chess tables. Modelled here, in Unity's own space (metres, z away from the viewer)."""
import numpy as np
from ub import *
from levels import shader, tex3
import forge as FG, machines as MC, pieces as PC, stills as ST, textures as X
from machines import rx, rz
from arms import tube
F = None; KEPT = {}; CELL, TOP = FG.CELL, FG.TOP
class Form(MC.Form):
    def ref(s, name): KEPT[name] = (np.array(s.P), np.array(s.N), np.array(s.I)); return MC.Form.ref(s, name)
V3 = lambda *a: np.array(a, 'f8')
def unit(v): return v / max(np.linalg.norm(v), 1e-9)
def facet(f, q, uv=None):
    """One flat face with its corners in order round it, seen from the side the first three turn round."""
    q = np.asarray(q, 'f8'); n = unit(np.cross(q[1] - q[0], q[2] - q[0])); a = int(np.argmax(np.abs(n))); ax = [i for i in range(3) if i != a]; f.tri(q, [n] * len(q), uv if uv is not None else q[:, ax] / f.k, [(0, i, i + 1) for i in range(1, len(q) - 1)])
def solidhull(f, rings, cap=(1, 1)):
    """Flat faces between rings of points, each ring given counter-clockwise seen from the end of the row."""
    m = np.mean([p for r in rings for p in r], axis=0)
    def out(q): n = np.cross(q[1] - q[0], q[2] - q[0]); return q if n @ (np.mean(q, axis=0) - c) > 0 else q[::-1]
    for A_, B_ in zip(rings[:-1], rings[1:]):
        c = (np.mean(A_, axis=0) + np.mean(B_, axis=0)) / 2; k = len(A_)
        for i in range(k):
            j = (i + 1) % k; q = [A_[i], A_[j], B_[j], B_[i]]; q = [p for n, p in enumerate(q) if n == 0 or np.linalg.norm(p - q[n - 1]) > 1e-6]
            if len(q) > 2: facet(f, out(np.array(q)))
    for r, on in ((rings[0], cap[0]), (rings[-1], cap[1])):
        if on: c = m; facet(f, out(np.array(r)))
    return f
def bar(f, P, w, h, cut=.34):
    """A forged bar along a curve in the plane x = 0: w wide across, h thick, with its corners taken off."""
    P = np.asarray(P, 'f8'); T = np.gradient(P, axis=0); w, h = np.broadcast_to(w, len(P)), np.broadcast_to(h, len(P)); R = []
    for p, t, a, b in zip(P, T, w, h): n = unit(np.cross(t, (1, 0, 0))); c = min(a, b) * cut / 2; a, b = a / 2, b / 2; R.append([p + V3(1, 0, 0) * x + n * y for x, y in ((a - c, b), (a, b - c), (a, c - b), (a - c, -b), (c - a, -b), (-a, c - b), (-a, b - c), (c - a, b))])
    return solidhull(f, R)
def gem(f, base, way, l, r, seed, sides=6):
    g = np.random.default_rng(seed); w = unit(np.asarray(way, 'f8')); u = unit(np.cross(w, (0, 1, 0) if abs(w[1]) < .9 else (1, 0, 0))); v = np.cross(w, u); a0 = g.random() * 6; k = 1 + g.uniform(-.16, .16, sides); ring = lambda s, h: [base + (u * np.cos(q + a0) + v * np.sin(q + a0)) * r * s * k[i] + w * h for i, q in enumerate(np.arange(sides) * 2 * np.pi / sides)]
    tip = base + w * l + (u * g.normal() + v * g.normal()) * r * .2; return solidhull(f, [ring(.74, -r * .4), ring(1, l * .66), [tip + (p - tip) * .10 for p in ring(1, l)]], (0, 1))
PHI = (1 + 5 ** .5) / 2; ICO = np.array([(s * a, t * b, 0) for a, b in ((1, PHI),) for s in (-1, 1) for t in (-1, 1)] + [(0, s, t * PHI) for s in (-1, 1) for t in (-1, 1)] + [(s * PHI, 0, t) for s in (-1, 1) for t in (-1, 1)], 'f8') / np.hypot(1, PHI)
def lump(f, c, r, seed, squash=(1, 1, 1)):
    """A chunk of ore with broken faces."""
    from scipy.spatial import ConvexHull
    g = np.random.default_rng(seed); q = ICO * (1 + g.uniform(-.24, .20, (12, 1))) @ MC.rz(g.random() * 6).T @ rx(g.random() * 6).T * r * np.asarray(squash) + c
    for t in ConvexHull(q).simplices: n = np.cross(q[t[1]] - q[t[0]], q[t[2]] - q[t[0]]); facet(f, q[t] if n @ (q[t].mean(0) - c) > 0 else q[t][::-1])
    return f

def sack():
    """An open-topped miner's bag; its back is at z = 0, the wearer in front of it at +z."""
    r = {}; f = Form(.55); f.box((0, 0, -.085), (.30, .36, .17), .045).box((0, .165, -.092), (.318, .075, .188), .03).box((0, -.075, -.185), (.19, .16, .05), .022); [f.box((s * .165, -.06, -.085), (.05, .18, .11), .022) for s in (-1, 1)]; f.box((0, .10, -.178), (.24, .16, .02), .008); r['cloth'] = f.ref('Ore Sack')
    f = Form(.4)
    for s in (-1, 1): f.box((s * .075, .03, -.193), (.026, .27, .008), .003).box((s * .075, -.005, -.200), (.040, .030, .010), .003); tube(f, [(s * .11, .15, .0), (s * .13, .20, .07), (s * .14, .15, .15), (s * .145, .02, .17), (s * .14, -.10, .10), (s * .12, -.15, .0)], .013, 6, .4)
    r['straps'] = f.ref('Ore Sack Straps'); f = Form(.4)
    for s in (-1, 1): tube(f, [(s * .155, -.24, -.02), (s * .155, .10, -.015), (s * .15, .33, -.02), (s * .12, .37, -.02), (0, .375, -.02)], .011, 7, .4)
    [f.box((0, y, -.02), (.31, .018, .018), .005) for y in (-.22, .0, .24)]; tube(f, [(-.19, .285, -.09), (-.17, .285, -.09), (.17, .285, -.09), (.19, .285, -.09)], [.02, .062, .062, .02], 12, .4, (0, 1, 0)); f.box((0, -.225, -.09), (.29, .02, .15), .006); r['frame'] = f.ref('Ore Frame'); return r

# ================================================================================================ ore in the wall: seen from -z, the wall at zero
def ore():
    r = {}; g = np.random.default_rng(4); n, m = 9, 22; P, N, U, I = [], [], [], []; w = 1 + .13 * np.sin(np.arange(m) * 6 * np.pi / m + 1) + g.uniform(-.05, .05, m); d = lambda t, i: V3(np.cos(t) * .46 * w[i % m], np.sin(t) * .42 * w[i % m], 0)
    H = g.uniform(-.018, .018, (n + 1, m))
    for a in range(n + 1):
        k = a / n; z = .10 - .27 * (1 - k ** 2.2)
        for i in range(m + 1): p = d(2 * np.pi * i / m, i) * k * (1.04 if a == n else 1); z1 = z + (H[a, i % m] if 0 < a < n else 0); P.append((p[0], p[1], z1)); U.append((p[0] / 1.2, p[1] / 1.2))
    P = np.array(P); T = [t for a in range(n) for i in range(m) for t in ((a * (m + 1) + i, a * (m + 1) + i + 1, (a + 1) * (m + 1) + i), (a * (m + 1) + i + 1, (a + 1) * (m + 1) + i + 1, (a + 1) * (m + 1) + i))]
    f = Form(1.2)
    for t in T:
        q = P[list(t)]; c = np.cross(q[1] - q[0], q[2] - q[0])
        if np.linalg.norm(c) > 1e-7: q = q if c[2] < 0 else q[::-1]; facet(f, q, np.array(q)[:, :2] / 1.1)
    r['stone'] = f.ref('Ore Rock'); top = lambda x, y: .10 - .27 * (1 - min(1, np.hypot(x / .46, y / .42)) ** 2.2); g = np.random.default_rng(11); A_ = [V3(x, y, top(x, y)) for x, y in ((.02, .03), (-.15, .11), (.17, .10), (.07, -.16), (-.12, -.12), (.23, -.05), (-.25, -.02), (.02, .22), (-.05, -.26), (.20, .22), (-.21, .23))]; S_ = [.105, .092, .088, .090, .080, .066, .070, .068, .058, .050, .048]
    for k, keep in enumerate(((1, 5, 8, 10), (0, 1, 3, 5, 6, 8, 10), range(11))):
        f = Form(.25); h = Form(.25)
        for i in keep: p = A_[i]; lump(f, p + (0, 0, -.022), S_[i] * 1.06, 40 + i, (1, 1, .9)); out = V3(p[0] * 1.5, p[1] * 1.5 + .05, -.30); gem(h, p + (0, 0, .03), out, S_[i] * 2.5, S_[i] * .44, 60 + i)
        r['metal', k] = f.ref(f'Ore Lumps {k + 1}'); r['gems', k] = h.ref(f'Ore Crystals {k + 1}')
    f = Form(.25)
    for c, s, k in (((0, 0, 0), .078, 71), ((.055, .022, .012), .046, 72), ((-.046, .030, -.026), .050, 73), ((.006, -.034, .050), .044, 74), ((-.012, .056, .022), .036, 75)): lump(f, V3(*c), s, k, (1, .92, 1))
    r['loose'] = f.ref('Loose Ore'); f = lump(Form(.25), V3(0, -.012, 0), .060, 81, (1.1, .8, 1))
    for i, (w, l, q) in enumerate((((.1, 1, .05), .125, .030), ((.9, .55, .2), .105, .025), ((-.8, .6, .35), .110, .026), ((.2, .35, -1), .100, .023), ((-.25, .3, 1), .095, .024), ((-.7, -.35, -.6), .080, .020), ((.6, -.5, .7), .078, .019))): gem(f, V3(0, 0, 0) + unit(np.array(w)) * .018, w, l, q, 90 + i)
    r['loosegem'] = f.ref('Loose Crystals'); r['chip'] = lump(Form(.2), V3(0, 0, 0), .035, 5, (1, .8, .7)).ref('Ore Chip'); return r

# ================================================================================================ the gate: an opening 2.14 wide and 2.60 high
def gate():
    f = Form(.7); W, H = 2.14, 2.60
    for x in np.linspace(-W / 2 + .14, W / 2 - .14, 8): f.box((x, H / 2 + .06, 0), (.052, H - .06, .052), .010); solidhull(f, [[V3(x + a * .036, .10, b * .036) for a, b in ((1, 1), (-1, 1), (-1, -1), (1, -1))], [V3(x + a * .002, -.02, b * .002) for a, b in ((1, 1), (-1, 1), (-1, -1), (1, -1))]])
    for y in (.30, .95, 1.60, 2.25): f.box((0, y, -.034), (W - .06, .075, .018), .005).box((0, y, .034), (W - .06, .075, .018), .005)
    r = dict(bars=f.ref('Gate Bars')); f = Form(.4)
    for y in (.30, .95, 1.60, 2.25):
        for x in np.linspace(-W / 2 + .14, W / 2 - .14, 8): f.turn((x, y, -.043), (0, 0, -1), [(.017, 0), (.014, .010), (0, .013)], 7)
    r['rivets'] = f.ref('Gate Rivets')
    r['bulb'] = Form(.3).turn((0, 0, 0), (0, 0, -1), [(.030, 0), (.030, .010), (.022, .025), (0, .032)], 16).ref('Gate Lamp'); return r

# ================================================================================================ the Crusher: the wall behind it at z = .65, players in front of it at -z
def crusher():
    r = {}; f = Form(1.4)                                                                                     # painted iron
    for s in (-1, 1): f.box((s * 1.10, 1.30, .02), (.62, 2.10, 1.04), .035).box((s * 1.10, 2.38, .02), (.70, .10, 1.12), .02).box((s * 1.10, .30, -.08), (.70, .14, 1.28), .02)
    f.box((0, 1.30, .40), (1.62, 2.10, .26), .02).box((0, .78, -.38), (1.62, .16, .12), .02).box((0, 2.08, -.40), (1.62, .22, .14), .025); r['body'] = f.ref('Crusher Body')
    f = Form(1.0).box((0, .11, .02), (3.10, .22, 1.44), .03).box((0, .245, .02), (2.96, .06, 1.32), .015); q = lambda y, w, d: [V3(w, y, d), V3(-w, y, d), V3(-w, y, -d), V3(w, y, -d)]      # dark iron
    lo, hi = [p + (0, 0, .02) for p in q(2.16, .62, .30)], [p + (0, 0, .02) for p in q(2.86, 1.04, .60)]; li, hj = [p * (.93, 1, .88) for p in lo], [p * (.95, 1, .92) for p in hi]
    for i in range(4): j = (i + 1) % 4; a = np.array([lo[i], lo[j], hi[j], hi[i]]); c = np.mean(a, 0) - V3(0, 2.5, .02); n = np.cross(a[1] - a[0], a[2] - a[0]); facet(f, a if n @ (c * (1, 0, 1)) > 0 else a[::-1]); b = np.array([li[i], li[j], hj[j], hj[i]]); n = np.cross(b[1] - b[0], b[2] - b[0]); facet(f, b if n @ (c * (1, 0, 1)) < 0 else b[::-1])
    for s in (-1, 1): f.box((s * 1.04, 2.87, .02), (.09, .10, 1.30), .015)
    for z in (-.60, .64): f.box((0, 2.87, z), (2.17, .10, .09), .015)
    for s in (-1, 1): f.box((s * .775, 1.45, -.02), (.05, .95, .80), .01)
    r['iron'] = f.ref('Crusher Iron'); f = Form(.6)                                                                # bright: pipes, bolts, dials
    tube(f, [(1.18, 2.40, .20), (1.18, 2.72, .20), (1.22, 2.95, .22), (1.40, 3.06, .30), (1.62, 3.08, .42), (1.85, 3.08, .60)], .085, 14, .5, (0, 0, 1)); tube(f, [(-1.18, 2.40, .22), (-1.18, 3.30, .22), (-1.18, 3.32, .22)], [.11, .11, .13], 16, .5); f.turn((-1.18, 3.30, .22), (0, 1, 0), [(.13, 0), (.15, .02), (.15, .07), (.12, .09), (.11, .02)], 18)
    tube(f, [(-1.43, .55, -.30), (-1.52, .55, -.30), (-1.55, .62, -.30), (-1.55, 1.70, -.30), (-1.52, 1.78, -.30), (-1.43, 1.78, -.30)], .032, 10, .4, (0, 0, 1)); tube(f, [(1.43, .75, -.25), (1.50, .75, -.25), (1.54, .80, -.25), (1.54, 1.95, -.25), (1.43, 2.02, -.25)], .040, 10, .4, (0, 0, 1))
    for y in (.95, 1.9): f.turn((1.10, y, -.50), (0, 0, -1), [(.115, 0), (.115, .035), (.098, .045), (.098, .020), (0, .020)] if y < 1 else [(.090, 0), (.090, .035), (.074, .045), (.074, .020), (0, .020)], 22)
    f.turn((1.10, 1.42, -.50), (0, 0, -1), [(.215, 0), (.215, .05), (.180, .065), (.165, .02)], 28)
    for s in (-1, 1):
        for y in (.46, 1.0, 1.55, 2.12):
            for x in (-.26, .26): f.turn((s * 1.10 + x, y, -.50), (0, 0, -1), [(.022, 0), (.020, .010), (0, .014)], 8)
    r['bright'] = f.ref('Crusher Fittings'); r['stripes'] = Form(.6).box((0, .11, -.705), (3.06, .16, .012), .003).box((0, 2.08, -.474), (1.58, .16, .012), .003).ref('Crusher Stripes'); r['fire'] = Form(.4).turn((1.10, 1.42, -.515), (0, 0, -1), [(.172, 0), (.150, .012), (0, .022)], 24).ref('Crusher Window'); r['dials'] = Form(.4).turn((1.10, .95, -.522), (0, 0, -1), [(.098, 0), (0, .001)], 20).turn((1.10, 1.9, -.522), (0, 0, -1), [(.074, 0), (0, .001)], 20).ref('Crusher Dials')
    f = Form(.5); L = .72; k = 8                                                                                # a roll with teeth
    f.turn((-L, 0, 0), (1, 0, 0), [(0, 0), (.150, 0), (.150, 2 * L), (0, 2 * L)], 18)
    for a in range(9):
        for i in range(k): t = 2 * np.pi * (i + .5 * (a % 2)) / k; x = -L + .08 + a * .16; u, v = V3(0, np.cos(t), np.sin(t)), V3(0, -np.sin(t), np.cos(t)); c = V3(x, 0, 0) + u * .143; solidhull(f, [[c + V3(a1 * .050, 0, 0) + v * b1 * .040 for a1, b1 in ((1, 1), (-1, 1), (-1, -1), (1, -1))], [c + u * .072 + V3(a1 * .018, 0, 0) + v * (b1 * .012 + .012) for a1, b1 in ((1, 1), (-1, 1), (-1, -1), (1, -1))]], (0, 1))
    r['roll'] = f.ref('Crusher Roll'); f = Form(.7)
    f.box((0, .62, -.42), (1.30, .03, .62), .008, rx(-.55))
    for s in (-1, 1): f.box((s * .66, .66, -.42), (.04, .16, .66), .01, rx(-.55))
    f.box((0, .345, -.92), (1.42, .04, .50), .01)
    for z in (-1.17, -.67): f.box((0, .42, z), (1.42, .19, .035), .01)
    for s in (-1, 1): f.box((s * .71, .42, -.92), (.035, .19, .53), .01)
    r['tray'] = f.ref('Crusher Tray'); f = Form(.3); g = np.random.default_rng(3)
    for i in range(46): a, d = g.random() * 6.28, g.random() ** .6; p = V3(np.cos(a) * d * .52, .02 + .17 * (1 - d ** 1.6) + g.uniform(-.02, .02), np.sin(a) * d * .16); lump(f, p, g.uniform(.035, .068), 200 + i)
    r['heap'] = f.ref('Amber Heap'); r['lever'] = Form(.4).box((0, .02, 0), (.07, .10, .07), .012).turn((0, .04, 0), (0, 1, 0), [(.020, 0), (.017, .34), (.017, .36)], 12).turn((0, .36, 0), (0, 1, 0), [(.018, 0), (.040, .012), (.052, .040), (.048, .070), (.028, .092), (0, .098)], 16).ref('Crusher Lever'); r['bracket'] = Form(.4).box((0, -.06, .02), (.20, .14, .16), .018).box((-.075, .02, -.01), (.03, .12, .11), .01).box((.075, .02, -.01), (.03, .12, .11), .01).ref('Lever Bracket'); return r

def stands():
    r = {}; r['post'] = Form(.4).turn((0, 0, 0), (0, 1, 0), [(0, 0), (.16, 0), (.16, .012), (.05, .02), (.024, .035), (.024, 1), (0, 1)], 16).ref('Screen Post'); f = Form(.4).box((0, .27, 0), (.14, .54, .12), .014).box((0, .015, 0), (.30, .03, .30), .008); [f.turn((x, .03, z), (0, 1, 0), [(.018, 0), (.016, .010), (0, .013)], 8) for x in (-.11, .11) for z in (-.11, .11)]; r['pillar'] = f.ref('Lever Post')
    for k, w, h in (('chess', 1.20, .89), ('crusher', 1.38, .99)): f = Form(.6).box((0, 0, .032), (w, h, .036), .012); [f.box((x * w * .3, 0, .056), (.05, h - .10, .016), .005) for x in (-1, 1)]; r['back', k] = f.ref(f'{k.title()} Screen Back')
    f = Form(.7).box((0, 0, -.018), (.62, .86, .036), .010); r['board'] = f.ref('Pick Board'); f = Form(.4); [f.turn((x, y, -.03), (0, -.25, -1), [(.017, 0), (.015, .10), (.022, .115), (.020, .13), (0, .134)], 10) for x, y in ((.13, .26), (.24, .16), (-.20, -.27))]; r['pegs'] = f.ref('Pick Pegs'); return r
def step():
    f = Form(.5).turn((0, 0, 0), (0, 1, 0), [(0, -.03), (.20, -.03), (.235, -.012), (.235, .012), (.20, .03), (0, .03)], 6); return f.ref('Air Step')

def pictures():
    """What the shops show: every pickaxe, backpack, gallery and paint, and Coins."""
    h = lambda v: [((v >> 16 - 8 * i & 255) / 255) ** 2.2 for i in range(3)]; put = lambda n, im: PC.put(im, f'{PC.UI}/Pictures/{n}', png=True, wrap=1, aniso=2, android=49, sprite=True); G = lambda n, c, s=.3, g=0.: (*KEPT[n], c, s, g)
    FG.pictures(put, FG.KEPT['Pick Handle'][:3], h)
    for i, c in enumerate((0x8a7350, 0x6f7a46, 0x4a6680, 0x7a4650, 0x45484e)): put(f'Pack{i + 1}', ST.still([G('Ore Sack', h(c), .1), G('Ore Sack Straps', h(0x4a3020), .2)] + ([G('Ore Frame', h(0x9a9ea4), .6)] if i > 1 else []), yaw=-28, pitch=14, fill=(.66, .72, .84, .88, .92)[i]))
    for i, (c, s, g) in enumerate(((0x2c2c33, .25, 0), (0xc56a34, .5, 0), (0x9a8478, .5, 0), (0xc9d2dc, .8, .05), (0xf2b630, .8, .08), (0x5b39d8, .7, .45), (0xff5a1f, .6, .8))): put(f'Ore{i + 1}', ST.still([G('Loose Crystals' if i > 4 else 'Loose Ore', h(c), s, g)], yaw=-24, pitch=16, fill=.86))
    rock = ('Ore Rock', h(0x6a5f54), .05)
    for i, (m, c, s, g) in enumerate((('Lumps', 0xc56a34, .5, 0), ('Lumps', 0xd9e0ea, .8, .05), ('Crystals', 0xff5a1f, .6, .8))): put(f'Gallery{i + 1}', ST.still([G(*rock), G(f'Ore {m} 3', h(c), s, g)], yaw=-24, pitch=16))
    gold = h(0xf2b630); one = Form().turn((0, 0, 0), (0, 0, 1), [(0, .012), (.70, .012), (.74, -.03), (.92, -.03), (.98, .02), (1, .08), (.98, .14), (.92, .19), (.74, .19), (.70, .148), (0, .148)], 30).box((0, 0, .01), (.52, .52, .07), .03, rz(np.pi / 4)); coin = (np.array(one.P), np.array(one.N), np.array(one.I)); put('Coin', ST.still([(*coin, gold, .8, .05)], yaw=-24, pitch=10, size=128)); g = np.random.default_rng(2)
    for i, stacks in enumerate((((0, 0, 3),), ((-1.05, .2, 4), (1.05, .4, 2), (.1, -1.5, 1)), ((-1.1, 1.0, 7), (1.1, 1.1, 5), (0, -.8, 3), (2.2, -.7, 2), (-2.1, -.9, 1)), ((-2.2, 1.6, 9), (0, 1.8, 12), (2.2, 1.5, 8), (-1.1, -.2, 6), (1.1, -.1, 7), (-3.1, -.4, 3), (3.2, -.3, 4), (.1, -2.0, 2)))):
        A = []
        for x, z, n in stacks:
            for k in range(n): a = rx(np.pi / 2) @ rz(g.random() * 6); A.append((coin[0] @ a.T + V3(x + g.uniform(-.05, .05), .20 * k + .19, z + g.uniform(-.05, .05)), coin[1] @ a.T, coin[2], gold, .8, .05))
        put(f'Coins{i + 1}', ST.still(A, yaw=18, pitch=30, over=2))
def materials(made):
    T = X.T; c = lambda n, t, tint, rough=0, metal=0, glow=(0, 0, 0): material(f'{BASE}/Art/Materials/Mining/{n}.mat', shader('Character'), t, dict(_RoughnessOffset=rough, _MetallicOffset=metal, _Rim=.1), dict(_BaseColor=(*tint, 1), _EmissionColor=(*glow, 1)))
    paint, wood, rock, rust, cloth = (tex3(f'{T}/Surfaces/{n}') for n in ('PaintMetal', 'Woodslat', 'Rock', 'Rust', 'Cloth')); bare = {k: v for k, v in rock.items() if k != '_BaseMap'}      # ore has its own colour, only the grain comes from the stone
    return dict(**made, sack=c('OreSack', cloth, (1, 1, 1), .08, -1), straps=c('Straps', cloth, (.30, .20, .13), 0, -1), frame=c('PackFrame', paint, (.62, .64, .66), -.1, .4), rock=c('OreRock', rock, (.86, .78, .70), 0, -1), ore=c('Ore', bare, (.77, .42, .20), -.25, .2), teal=c('CrusherPaint', tex3(T + '/Surfaces/RustPaint'), (.50, .86, .80), -.06, 0), iron=c('CrusherIron', rust, (.50, .47, .46), 0, 0), bright=c('CrusherBright', paint, (1.05, .92, .66), -.2, .5), fire=c('CrusherFire', {}, (.9, .5, .15), 0, 0, (3.0, 1.15, .16)), dial=c('Dial', {}, (.86, .80, .64), -.3, -1), amber=c('AmberLumps', {}, (1.0, .50, .08), -.45, -1, (.55, .19, .015)),
        step=c('AirStep', {}, (.2, .5, .6), 0, 0, (.35, 1.6, 1.9)), heart=c('CoinGold', paint, (1.5, 1.05, .30), -.3, .7), **{f'ore{i}': c(f'Ore{n}', bare, rgb, -.2, .2) for i, (n, rgb) in enumerate((('Coal', (.14, .14, .165)), ('Copper', (.77, .42, .20)), ('Iron', (.60, .52, .47)), ('Silver', (.79, .82, .86)), ('Gold', (.95, .71, .19)), ('Nightglass', (.36, .22, .85)), ('Heartstone', (1, .35, .12))))})
def build():
    """Returns meshes and materials: {name: mesh}, {name: material}."""
    global F; keep = MC.F; F = MC.F = MeshFile(f'{BASE}/Art/Meshes/Mining.asset'); made = FG.materials(tex3(f'{X.T}/Surfaces/Woodslat')); r = {}; [r.update({(p, *k) if isinstance(k, tuple) else (p, k): v for k, v in d().items()}) for p, d in (('pick', FG.picks), ('lock', FG.locks), ('sack', sack), ('ore', ore), ('gate', gate), ('crusher', crusher), ('chess', FG.chess), ('mate', FG.mates), ('stand', stands))]; r['step'] = step(); pictures(); F.save(); MC.F = keep; return r, materials(made)
