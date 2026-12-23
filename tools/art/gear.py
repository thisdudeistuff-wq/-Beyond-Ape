"""Hard-surface kits: interactive machinery and pick-ups (gear), and everything the shop sells (wear). usage: gear.py [gear wear computer]"""
import sys
from sdf import *
from characters import _compact2, norm_, uv_sphere
ONE = lambda q: np.ones(len(q))

def finish(sc, base, ro=.5, me=0.0, wear=.5, wcol='9a9286', wro=.32, wme=1.0, dirt=.5, dcol='2c2118', rust=0.0, bump=0.0, bf=90, spot=0.0, extra=None, edge=.0022, seed=0, vary=.12):
    """Painted or bare surface with worn convex edges, grime in the recesses and optional rust."""
    B = base if callable(base) else (lambda q, n: np.tile(col(base), (len(q), 1)))
    def sh(q, n, x):
        h = fbm(q, bf, 3, seed + 3) * bump + fbm(q, 26, 2, seed + 4) * .0002
        if extra and x.get('height'):
            r = extra(q, n, None); h = h + (r if r is not None else 0)
        if x.get('height'): return h
        a = B(q, n) * (1 + vary * fbm(q, 14, 4, seed + 1))[:, None]; R = np.full(len(q), ro) + .10 * fbm(q, 40, 3, seed + 2); M_ = np.full(len(q), me)
        cv = np.clip((sc.f(q - n * edge * 2) / edge + 2) * 1.6, 0, 1) if sc is not None else np.zeros(len(q)); nz = fbm(q, 70, 4, seed + 5); w = ss(.35, .75, cv + nz * .55) * wear; w = np.maximum(w, spot * ss(.45, .62, fbm(q, 48, 4, seed + 6)))
        a = lerp(a, col(wcol) * (1 + .2 * nz)[:, None], w[:, None]); R = lerp(R, wro, w); M_ = lerp(M_, wme, w)
        if rust: r = ss(.10, .55, fbm(q, 24, 5, seed + 7) + .5 * (1 - x['ao']) - .2) * rust; a = lerp(a, lerp(col('5a2a10'), col('8d4a1c'), ss(-.4, .5, fbm(q, 120, 3, seed + 8))[:, None]), r[:, None]); R = lerp(R, .9, r); M_ = lerp(M_, 0, r)
        d = np.clip((1 - x['ao']) * 1.1 + .35 * ss(.0, .6, fbm(q, 18, 4, seed + 9)), 0, 1) * dirt; a = lerp(a, col(dcol) * .8, (d * .75)[:, None]); R = lerp(R, .85, d * .6)
        if extra: a, R, M_ = extra(q, n, (a, R, M_, x))
        return a * (.40 + .60 * x['ao'])[:, None], np.clip(R, .05, 1), M_, ONE(q), h
    return sh
def part(sc, st, tris, sh, group, uv=1.0, disp=None): P, I = sc.mesh(st, disp); P, I = simplify(P, I, tris); return Part(P, I, sh, sculpt=sc, bones=[0], group=group, uvscale=uv)
def tube(paths, r, seg=8):
    """Clean swept tubes (bars, wires). `paths` is a list of polylines."""
    PP, II, n0 = [], [], 0
    for pts in paths:
        p = np.asarray(pts, 'f8'); t = np.gradient(p, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True); up = V(0, 0, 1) if abs(t[0, 2]) < .9 else V(1, 0, 0); a = np.cross(t, up); a /= np.maximum(np.linalg.norm(a, axis=1, keepdims=True), 1e-9); b = np.cross(t, a); q = np.arange(seg) * 2 * math.pi / seg; R = r if np.ndim(r) else np.full(len(p), r)
        ring = p[:, None] + R[:, None, None] * (np.cos(q)[None, :, None] * a[:, None] + np.sin(q)[None, :, None] * b[:, None]); m = len(p); PP.append(ring.reshape(-1, 3))
        for i in range(m - 1):
            for j in range(seg): k = (j + 1) % seg; A, B_, C, D = n0 + i * seg + j, n0 + i * seg + k, n0 + (i + 1) * seg + j, n0 + (i + 1) * seg + k; II += [(A, B_, C), (B_, D, C)]
        n0 += m * seg
    P, I = np.concatenate(PP), np.array(II); c = P[I].mean(1); N = np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]])
    k = I[0]; mid = np.asarray(paths[0], 'f8')[:2].mean(0); return P, (I if (N[0] @ (c[0] - mid)) > 0 else I[:, ::-1])
def rot(ax, a): c, s = math.cos(a), math.sin(a); return np.array(dict(x=[[1, 0, 0], [0, c, -s], [0, s, c]], y=[[c, 0, s], [0, 1, 0], [-s, 0, c]], z=[[c, -s, 0], [s, c, 0], [0, 0, 1]])[ax])
def stripes(q, u, f, a='d9a514', b='16140f'): return np.where((np.sin((u) * f) > 0)[:, None], col(a), col(b))
def torus(S, c, R, r, n=18, ax='z', a0=0, a1=2 * math.pi, k=.002, **kw):
    f = dict(z=lambda t: (math.cos(t) * R, math.sin(t) * R, 0), y=lambda t: (math.cos(t) * R, 0, math.sin(t) * R), x=lambda t: (0, math.cos(t) * R, math.sin(t) * R))[ax]; return S.path([tuple(V(*c) + V(*f(a0 + (a1 - a0) * i / n))) for i in range(n + 1)], r, k, **kw)

def gear():
    P = []; add = lambda *a, **k: P.append(part(*a, **k))
    # ---- cartridge fuse, axis Y
    S = Sculpt().cone((0, -.050, 0), (0, .050, 0), .0245, .0245, 0); S.box((0, 0, 0), (.03, .060, .03), .001, .001, cut=False) if False else None
    lab = lambda q, n, c: None if c is None else (lerp(c[0], np.where((np.abs(((q[:, 1] * 150) % 1) - .5) < .22)[:, None] & (np.abs(q[:, 1]) < .017)[:, None], col('30343a'), col('d6cfae')), (ss(.028, .026, np.abs(q[:, 1])) * (q[:, 2] > -.012) * .9)[:, None]), lerp(c[1], .7, ss(.028, .026, np.abs(q[:, 1]))), c[2])
    add(S, .0022, 420, finish(S, 'cfc9ba', .28, 0, .0, dirt=.55, extra=lab), 'fuse', 1.5)
    S = Sculpt()
    for s in (-1, 1): S.cone((0, s * .058, 0), (0, s * .074, 0), .0285, .0285, .001).cone((0, s * .050, 0), (0, s * .054, 0), .0300, .0300, .002).box((0, s * .110, 0), (.0035, .020, .011), .002, .003)
    add(S, .0019, 900, finish(S, 'a87c34', .30, 1, .5, 'e0b55a', .2, dirt=.6, rust=.15), 'fuse', 1.4)
    # ---- fuel canister, base at y=0
    S = Sculpt().box((0, .135, 0), (.092, .128, .048), .024, 0).box((0, .272, 0), (.074, .012, .030), .010, .012)
    for z in (-1, 1):
        for d in (-1, 1): S.path([(-.056, .135 - d * .070, z * .0505), (.056, .135 + d * .070, z * .0505)], .0065, .006, cut=True)
        S.box((0, .135, z * .050), (.066, .088, .004), .003, .004) if False else None
    S.path([(-.052, .275, 0), (-.052, .312, 0), (.026, .312, 0), (.026, .275, 0)], .0085, .008); S.cone((.060, .272, 0), (.074, .306, 0), .015, .014, .004)
    warn = lambda q, n, c: None if c is None else (np.where(((np.abs(q[:, 1] - .058) < .015) & (np.abs(q[:, 2]) > .03))[:, None], lerp(c[0], stripes(q, q[:, 0] + q[:, 1], 190), .85), c[0]), c[1], c[2])
    add(S, .0042, 2300, finish(S, 'a3270f', .42, 0, .85, 'a8a29a', .3, dirt=.65, rust=.55, spot=.25, extra=warn), 'canister')
    S = Sculpt().cone((.0745, .307, 0), (.080, .322, 0), .0185, .0175, .001); add(S, .0026, 260, finish(S, 'c9a227', .4, .2, .6), 'canister')
    # ---- bottle, base at y=0
    S = Sculpt().cone((0, .016, 0), (0, .130, 0), .0335, .0335, 0).cone((0, .135, 0), (0, .172, 0), .030, .0145, .012).cone((0, .172, 0), (0, .232, 0), .0135, .0120, .006); torus(S, (0, .226, 0), .0125, .0035, 12, 'y'); S.cone((0, .200, 0), (0, .26, 0), .0085, .0085, .002, cut=True).ell((0, -.012, 0), (.026, .016, .026), .004, cut=True)
    def glass(q, n, x):
        lb = (np.abs(q[:, 1] - .078) < .028) & (q[:, 2] > -.018) & (q[:, 1] > 0) & (np.hypot(q[:, 0], q[:, 2]) > .025); h = fbm(q, 60, 2, 3) * .0003 + lb * .0004
        if x.get('height'): return h
        a = lerp(col('0b2a17'), col('1f5a30'), ss(-.5, .5, fbm(q, 20, 3, 1))[:, None]); p = col('c9b98a') * (1 + .15 * fbm(q, 60, 3, 2))[:, None]; p = np.where((np.abs(q[:, 1] - .086) < .006)[:, None] | ((np.abs(q[:, 1] - .068) < .003) & (np.sin(q[:, 0] * 900) > -.2))[:, None], col('6b1c14'), p); a = np.where(lb[:, None], p, a); return a * (.5 + .5 * x['ao'])[:, None], np.where(lb, .8, .06), np.zeros(len(q)), ONE(q), h
    add(S, .0026, 900, glass, 'bottle', 1.4)
    # ---- cassette, stands on its long edge, base y=0
    S = Sculpt().box((0, .0325, 0), (.051, .0325, .006), .003, 0).box((0, .007, 0), (.036, .0065, .0074), .002, .001)
    for s in (-1, 1): S.cone((s * .0215, .036, -.02), (s * .0215, .036, .02), .0060, .0060, .001, cut=True)
    def cas(q, n, c):
        if c is None: return None
        f = np.abs(n[:, 2]) > .6; lb = f & (np.abs(q[:, 0]) < .044) & (np.abs(q[:, 1] - .040) < .018); win = f & (np.abs(q[:, 0]) < .013) & (np.abs(q[:, 1] - .036) < .0065); a = np.where(lb[:, None], col('d9cda6') * (1 + .1 * fbm(q, 80, 3, 4))[:, None], c[0]); a = np.where((lb & (np.abs(q[:, 1] - .053) < .0022))[:, None], col('b1361e'), a); wr = lb & (np.abs((q[:, 1] * 420) % 1 - .5) < .16) & (np.abs(q[:, 1] - .024) < .0035); a = np.where(wr[:, None], col('39435c'), a); a = np.where(win[:, None], col('120d0a'), a); return a, np.where(win, .08, np.where(lb, .75, c[1])), c[2]
    add(S, .0021, 900, finish(S, '1d1b1a', .38, 0, .25, '77716a', dirt=.35, extra=cas), 'tape', 1.6)
    # ---- chest lamp, clipped on; lens towards -Z
    S = Sculpt().cone((0, 0, .020), (0, 0, -.020), .0235, .0235, 0).cone((0, 0, -.018), (0, 0, -.034), .026, .030, .004).box((0, 0, .030), (.020, .030, .010), .005, .006).cone((0, .0225, .004), (0, .030, .004), .007, .007, .001).cone((0, 0, -.022), (0, 0, -.07), .0235, .0265, .001, cut=True)
    for i in range(5): torus(S, (0, 0, .014 - i * .007), .0245, .0016, 14, 'z')
    add(S, .0017, 1600, finish(S, 'c7a11c', .42, 0, .6, '3a3833', .4, 0, dirt=.55), 'lamp', 1.8)
    def lens(q, n, x):
        r = np.hypot(q[:, 0], q[:, 1]); h = np.sin(r * 1900) * .0002
        if x.get('height'): return h
        return np.repeat((.75 + .25 * np.sin(r * 1900))[:, None], 3, 1) * V(1, .95, .85), np.full(len(q), .1), np.zeros(len(q)), ONE(q), h
    S = Sculpt().ell((0, 0, -.0245), (.0235, .0235, .0050), 0); add(S, .0018, 260, lens, 'lamp_lens', 1.6)
    # ---- wrist unit: x along the forearm towards the hand, z out of the wrist; the forearm axis runs at z = -.060
    S = Sculpt().box((0, 0, -.0100), (.0625, .0345, .0090), .0060, 0).box((0, 0, -.0190), (.050, .030, .0050), .004, .004)
    for s in (-1, 1): S.box((s * .036, 0, -.0165), (.0125, .0400, .0050), .003, .003).box((s * .020, .0352, -.0085), (.0080, .0022, .0032), .0012, .0008)
    S.cone((.0600, -.018, -.0095), (.0665, -.018, -.0095), .0050, .0046, .0008); S.box((0, 0, .0030), (.0560, .0287, .0050), .0030, .0006, cut=True)
    for sx in (-1, 1):
        for sy in (-1, 1): S.cone((sx * .0592, sy * .0312, -.004), (sx * .0592, sy * .0312, .0002), .0021, .0019, .0003)
    add(S, .0013, 2200, finish(S, '5c6152', .46, .15, .7, 'b59a5a', .3, dirt=.45, bump=.0001), 'watch', 1.7)
    S = Sculpt()
    for s in (-1, 1):
        for k in range(4): torus(S, (s * .036 + (k - 1.5) * .0052, 0, -.060), .0492, .0031, 20, 'x', k=.0022)
        S.box((s * .036, .004, -.1105), (.0125, .0100, .0026), .0012, .0008)
    add(S, .0022, 2400, finish(S, lambda q, n: np.where((q[:, 2] < -.1085)[:, None] & (np.abs(q[:, 1] - .004) < .0105)[:, None], col('b8a878'), col('4a4238')), .72, 0, .2, '4a463f', .6, 0, dirt=.5), 'watch', 1.1)
    # ---- breaker cabinet, back at z=0, opens towards +Z
    S = Sculpt().box((0, 0, .055), (.300, .400, .055), .010, 0).box((0, 0, .075), (.272, .372, .050), .006, .003, cut=True).box((0, .02, .030), (.262, .30, .006), .003, .002).cone((-.18, .40, .055), (-.18, .56, .055), .028, .028, .006).cone((.12, .40, .055), (.12, .56, .055), .020, .020, .006)
    for i in range(3):
        x = (i - 1) * .160
        for s in (-1, 1): S.box((x, .130 + s * .088, .046), (.036, .020, .012), .003, .002).box((x - .0125, .130 + s * .088, .064), (.0045, .014, .012), .002, .002).box((x + .0125, .130 + s * .088, .064), (.0045, .014, .012), .002, .002)
    S.box((.0, -.17, .046), (.095, .125, .014), .004, .002).box((0, -.17, .062), (.014, .100, .02), .003, .001, cut=True)
    for i in range(5): S.box((-.19 + i * 0, -.10 - i * .045, .044), (.040, .014, .010), .003, .002)
    for i in range(4): S.cone((.19, -.08 - i * .06, .040), (.19, -.08 - i * .06, .056), .014, .012, .002)
    def cab(q, n, c):
        if c is None: return None
        a, r, m, x = c; inn = (np.abs(q[:, 0]) < .268) & (np.abs(q[:, 1]) < .368) & (q[:, 2] > .02); a = np.where((inn & (q[:, 2] < .0375))[:, None], lerp(a, col('b7ab8c'), .75), a); cop = inn & (q[:, 2] > .050) & (q[:, 1] > .02) & (q[:, 1] < .235); a = np.where(cop[:, None], col('b1693a') * (.7 + .3 * x['ao'])[:, None], a); m = np.where(cop, 1, m); r = np.where(cop, .3, r); sw = inn & (q[:, 0] < -.14) & (q[:, 1] < -.07) & (q[:, 2] > .0385); a = np.where(sw[:, None], col('17171a'), a); lamp = inn & (q[:, 0] > .17) & (q[:, 1] < -.05) & (q[:, 2] > .0385); a = np.where(lamp[:, None], np.where((np.floor((q[:, 1] + .11) / .06) % 2 == 0)[:, None], col('7a1510'), col('174f22')), a)
        hz = inn & (q[:, 1] > .27) & (q[:, 1] < .318) & (q[:, 2] < .040); a = np.where(hz[:, None], stripes(q, q[:, 0] + q[:, 1], 130), a); return a, r, m
    add(S, .0062, 5200, finish(S, '5d6a62', .45, .1, .8, 'a29c92', .35, dirt=.7, rust=.35, spot=.2, extra=cab), 'breaker', .62)
    # door swung open to the left
    S = Sculpt().box((-.300, 0, .30), (.008, .392, .190), .004, 0); S.box((-.292, 0, .30), (.004, .30, .13), .003, .002, cut=True); S.cone((-.312, -.03, .44), (-.312, .06, .44), .010, .010, .004)
    for y in (-.28, .28): S.cone((-.300, y - .04, .108), (-.300, y + .04, .108), .010, .010, .003)
    add(S, .0062, 800, finish(S, '5d6a62', .45, .1, .9, 'a29c92', .35, dirt=.7, rust=.35, spot=.25), 'breaker', .6)
    S = Sculpt().cone((0, 0, 0), (0, .115, .055), .0085, .0085, 0).cone((-.022, 0, 0), (.022, 0, 0), .012, .012, .003).ell((0, .128, .061), (.022, .026, .022), .006); add(S, .0030, 700, finish(S, lambda q, n: np.where((q[:, 1] > .095)[:, None], col('a3180d'), col('8b8880')), .35, .5, .5, dirt=.4), 'breaker_arm', 1.4)
    # ---- keypad housing; keys sit on the +Z face, display area above
    S = Sculpt().box((0, 0, .020), (.110, .160, .020), .008, 0).box((0, .110, .040), (.090, .030, .006), .003, .002, cut=True).box((0, -.040, .040), (.090, .100, .004), .003, .002, cut=True).path([(-.085, -.16, .014), (-.085, -.30, .010), (-.085, -.42, .004)], .008, .004)
    for sx in (-1, 1):
        for sy in (-1, 1): S.cone((sx * .099, sy * .149, .036), (sx * .099, sy * .149, .043), .005, .004, .001)
    add(S, .0036, 1500, finish(S, '6b6f6d', .38, .7, .7, 'c4c0b8', .25, dirt=.6, rust=.12), 'keypad', 1.2)
    S = Sculpt().box((0, 0, .004), (.0235, .0195, .006), .004, 0); add(S, .0020, 220, finish(S, 'c9c4b4', .45, 0, .35, '8f8a80', .5, 0, dirt=.4), 'key', 1.8)
    # ---- valve wheel: hub at origin facing +Z; rim is painted (tint mask in alpha)
    S = Sculpt(); torus(S, (0, 0, .050), .150, .0135, 28, 'z'); S.cone((0, 0, .006), (0, 0, .066), .026, .024, .004).cone((0, 0, .060), (0, 0, .076), .015, .012, .002)
    for i in range(5): a = i * 2 * math.pi / 5; S.path([(math.cos(a) * .02, math.sin(a) * .02, .044), (math.cos(a) * .08, math.sin(a) * .08, .036), (math.cos(a) * .15, math.sin(a) * .15, .050)], [.013, .0095, .011], .008)
    base = finish(S, 'e8e4da', .40, 0, .85, '8f8a80', .35, dirt=.6, rust=.35, spot=.22, vary=.06)
    def wheel(q, n, x):
        r = base(q, n, x)
        if x.get('height'): return r
        g = r[2] < .5; return r[0], r[1], r[2], np.where(g, 1.0, 0.0) * (r[0].mean(1) > .10), r[4]
    add(S, .0036, 2600, wheel, 'valve', 1.1)
    S = Sculpt().box((0, 0, .006), (.095, .095, .008), .004, 0).cone((0, 0, 0), (0, 0, .034), .046, .036, .006)
    for i in range(4): a = math.pi / 4 + i * math.pi / 2; S.cone((math.cos(a) * .108, math.sin(a) * .108, .010), (math.cos(a) * .108, math.sin(a) * .108, .022), .011, .010, .001)
    add(S, .0040, 900, finish(S, '4a4d4e', .5, .8, .7, 'a19b90', .3, dirt=.7, rust=.6), 'valve_mount', .9)
    # ---- throw lever
    S = Sculpt().box((0, 0, .030), (.115, .200, .030), .010, 0).box((0, 0, .056), (.018, .160, .03), .004, .002, cut=True).box((0, .172, .060), (.080, .014, .004), .002, .001)
    hz = lambda q, n, c: None if c is None else (np.where(((np.abs(q[:, 0]) > .055) & (np.abs(q[:, 0]) < .095) & (q[:, 2] > .055) & (np.abs(q[:, 1]) < .16))[:, None], lerp(c[0], stripes(q, q[:, 0] + q[:, 1], 110), .8), c[0]), c[1], c[2])
    add(S, .0052, 1500, finish(S, '3e4649', .45, .3, .8, 'a29c92', .32, dirt=.7, rust=.4, extra=hz), 'lever', .9)
    S = Sculpt().cone((0, 0, 0), (0, 0, .240), .0115, .0105, 0).cone((-.030, 0, 0), (.030, 0, 0), .016, .016, .003).cone((-.052, 0, .246), (.052, 0, .246), .0165, .0165, .006); add(S, .0034, 900, finish(S, lambda q, n: np.where((q[:, 2] > .226)[:, None], col('a3180d'), col('8b8880')), .36, .6, .6, dirt=.45), 'lever_arm', 1.2)
    # ---- canister cradle for the generators, base y=0
    S = Sculpt().box((0, .010, 0), (.135, .010, .090), .005, 0).box((0, .060, -.068), (.120, .060, .010), .005, .006).box((0, .13, -.105), (.05, .13, .03), .01, .01).cone((.074, .33, -.10), (.074, .30, -.02), .014, .012, .006).path([(0, .25, -.105), (.05, .335, -.105), (.074, .33, -.09)], .013, .008)
    for s in (-1, 1): S.box((s * .116, .045, 0), (.008, .045, .060), .004, .005)
    add(S, .0052, 1500, finish(S, 'b5891a', .5, .2, .85, '8d877c', .38, dirt=.75, rust=.5, spot=.25), 'cradle', .9)
    # ---- the cage: a gibbet big enough for one ape
    R, H, nb = .62, 1.45, 14; bars = []
    door = lambda a: abs((a - math.pi / 2 + math.pi) % (2 * math.pi) - math.pi) < .50
    for i in range(nb):
        a = 2 * math.pi * (i + .5) / nb; c, s = math.cos(a), math.sin(a); top = [(c * R * math.cos(t), H + .34 * math.sin(t), s * R * math.cos(t)) for t in np.linspace(0, 1.45, 7)]; (bars.append([(c * R, .04, s * R), (c * R, .7, s * R)] + top) if not door(a) else bars.append(top))
    rust_ = dict(rust=.8, dirt=.6, spot=.2); PT, IT = tube(bars, .0125, 7); P.append(Part(PT, IT, finish(None, '3b3836', .55, .9, 0, **rust_), bones=[0], group='cage', uvscale=.55))
    S = Sculpt()
    for y, r in ((.04, .022), (.76, .016), (H, .018)):
        if y == .76: torus(S, (0, y, 0), R, r, 30, 'y', math.pi / 2 + .5, math.pi / 2 + 2 * math.pi - .5)
        else: torus(S, (0, y, 0), R, r, 36, 'y')
    S.cone((0, .015, 0), (0, .035, 0), R * .99, R * .99, .006) if False else S.ell((0, .02, 0), (R, .028, R), .01); torus(S, (0, H + .40, 0), .055, .013, 14, 'z')
    add(S, .010, 2600, finish(S, '3b3836', .55, .9, .4, **rust_), 'cage', .42)
    dbars = [[(math.cos(a) * R, .08, math.sin(a) * R), (math.cos(a) * R, .7, math.sin(a) * R), (math.cos(a) * R, H - .03, math.sin(a) * R)] for a in np.linspace(math.pi / 2 - .44, math.pi / 2 + .44, 5)]
    for y in (.08, .76, H - .03): dbars.append([(math.cos(a) * R, y, math.sin(a) * R) for a in np.linspace(math.pi / 2 - .46, math.pi / 2 + .46, 8)])
    PT, IT = tube(dbars, .0125, 7); P.append(Part(PT, IT, finish(None, '3b3836', .55, .9, 0, **rust_), bones=[0], group='cage_door', uvscale=.55))
    zc = R * math.sin(math.pi / 2 - .30); xc = R * math.cos(math.pi / 2 - .30); S = Sculpt().box((xc, .76, zc + .03), (.055, .075, .022), .008, 0).cone((xc - .02, .76, zc + .05), (xc - .10, .76, zc + .062), .011, .011, .004).ell((xc - .108, .76, zc + .062), (.020, .020, .020), .004); add(S, .0040, 800, finish(S, lambda q, n: np.where((q[:, 0] < xc - .085)[:, None], col('c4470e'), col('6b665c')), .4, .7, .7, dirt=.5, rust=.3), 'cage_door', 1.0)
    # ---- wooden step so short arms can reach the machinery
    S = Sculpt()
    for i in range(5): S.box((-.36 + i * .18, .40, 0), (.082, .014, .26), .004, 0)
    for z in (-1, 1): S.box((0, .345, z * .235), (.43, .036, .012), .003, .001).box((0, .10, z * .235), (.43, .036, .012), .003, .001); [S.box((s * .40, .20, z * .215), (.022, .20, .022), .003, .001) for s in (-1, 1)]; S.box((0, .22, z * .235), (.045, .215, .010), .003, .001, R=rot('z', 1.12))
    for s in (-1, 1): S.box((s * .432, .345, 0), (.010, .036, .24), .003, .001)
    def wood(q, n, x):
        v = np.floor((q[:, 0] + .45) / .18); g = fbm(np.c_[q[:, 0] * 9 + v * 7, q[:, 1] * 9, q[:, 2] * .8] if False else np.c_[q[:, 0] * 60 + v * 7, q[:, 1] * 60, q[:, 2] * 5], 1, 4, 3); h = g * .0010
        if x.get('height'): return h
        a = lerp(col('4a3420'), col('8a6a44'), ss(-.6, .7, g)[:, None]) * (.85 + .3 * _hh(v))[:, None]; d = ss(.0, .7, fbm(q, 9, 4, 8)); a = lerp(a, col('2a2119'), (d * .5)[:, None]); return a * (.35 + .65 * x['ao'])[:, None], np.full(len(q), .78), np.zeros(len(q)), ONE(q), h
    add(S, .0075, 1500, wood, 'step', .55)
    build('gear', P, [['root', -1, (0, 0, 0)]], dict(kit=1), 2048, (1, .30), ao=.05)
_hh = lambda v: np.mod(np.sin(v * 12.9898 + 4.1) * 43758.5453, 1)

def wear():
    """Everything is modelled around the ape's bind pose, so a cosmetic hangs from its bone at minus the bone position."""
    P = []; add = lambda *a, **k: P.append(part(*a, **k)); HC = V(0, .040, .062)
    knit = lambda f=520, d=.0010: (lambda q: np.abs(np.sin(q[:, 1] * f)) * d + np.abs(np.sin(np.arctan2(q[:, 2] - .06, q[:, 0]) * 60 + np.sin(q[:, 1] * f) * .8)) * d)
    def cloth(a, b=None, f=900, hf=None, ro=.9, pat=None):
        def sh(q, n, x):
            h = hf(q) if hf else (np.sin(q[:, 0] * f) * np.sin(q[:, 1] * f) + np.sin(q[:, 2] * f) * np.sin(q[:, 1] * f)) * .00022; h = h + fbm(q, 30, 3, 2) * .0012
            if x.get('height'): return h
            c = np.tile(col(a), (len(q), 1)); c = np.where(pat(q)[:, None], col(b), c) if pat else c; c = c * (1 + .28 * fbm(q, 16, 4, 5) + 90 * (hf(q) if hf else 0 * q[:, 0]) - (.05 if hf else 0))[:, None]; return np.clip(c, 0, 1) * (.35 + .65 * x['ao'])[:, None], np.full(len(q), ro), np.zeros(len(q)), ONE(q), h
        return sh
    # hats sit on a dome that clears the skull
    dome = lambda S, y=.086, r=(.120, .100, .128), k=0: S.ell((0, y, .070), r, k)
    hollow = lambda S, y=.080, r=(.111, .096, .119): S.ell((0, y, .070), r, .002, cut=True)
    S = Sculpt(); dome(S, .092, (.128, .104, .138)); arc = lambda x, lift, a0, a1: [(x, .092 + (.104 * math.sqrt(1 - (x / .128) ** 2) + lift) * math.sin(t), .070 - (.138 * math.sqrt(1 - (x / .128) ** 2) + lift) * math.cos(t)) for t in np.linspace(a0, a1, 14)]
    S.path(arc(0, .001, .42, math.pi - .30), .0115, .012); [S.path(arc(s * .050, .000, .46, math.pi - .34), .0075, .010) for s in (-1, 1)]
    S.ell((0, .083, .070), (.147, .0085, .157), .012).ell((0, .080, -.052), (.094, .0085, .072), .014); hollow(S, .078, (.119, .097, .129)); S.box((0, .018, .07), (.2, .054, .3), .002, .004, cut=True); S.box((0, .121, -.066), (.030, .015, .010), .004, .004)
    add(S, .0032, 3400, finish(S, 'e0a010', .34, 0, .35, 'f0d48a', .5, 0, dirt=.7, dcol='3a2c18', extra=lambda q, n, c: None if c is None else (np.where(((q[:, 2] < -.066) & (np.abs(q[:, 0]) < .027) & (q[:, 1] > .105) & (q[:, 1] < .131))[:, None], col('e8e4da'), c[0]), c[1], c[2])), 'hardhat')
    S = Sculpt(); dome(S, .100, (.119, .092, .127)); S.ell((0, .200, .07), (.09, .03, .10), .012, cut=True).ell((0, .076, .070), (.205, .012, .213), .020).ell((0, .062, .07), (.24, .012, .25), .02, cut=True) if False else S.ell((0, .072, .070), (.196, .014, .204), .022); hollow(S, .066, (.111, .108, .119)); S.box((0, -.005, .07), (.3, .060, .3), .002, .004, cut=True)
    lure = lambda q: (np.abs(q[:, 1] - .098) < .012) & (np.hypot(q[:, 0] / .121, (q[:, 2] - .07) / .129) > .93)
    add(S, .0042, 2200, cloth('6f6a48', '3d3a26', 700, pat=lure), 'fisher')
    S = Sculpt()
    for x, z, c in ((-.075, -.035, 0), (.055, -.050, 0), (.10, .0, 0)): S.path([(x, .100, z), (x * 1.06, .080, z - .012), (x * 1.02, .070, z - .002)], .0022, .001).ell((x * 1.02, .104, z - .006), (.008, .012, .006), .003)
    add(S, .0018, 500, finish(S, lambda q, n: np.where((q[:, 1] > .096)[:, None], lerp(col('c8321a'), col('2c74b8'), ss(-.02, .02, q[:, 0])[:, None]), col('d0ccc0')), .3, .3, .2, dirt=.2), 'fisher', 1.6)
    S = Sculpt(); dome(S, .086, (.124, .112, .132)); torus(S, (0, .068, .070), .117, .017, 26, 'y', k=.006); hollow(S, .066, (.112, .112, .120)); S.box((0, -.005, .07), (.3, .052, .3), .002, .004, cut=True)
    add(S, .0038, 2100, cloth('9b2f24', 'd9cfae', hf=knit(), pat=lambda q: (np.abs(q[:, 1] - .125) < .008) | (np.abs(q[:, 1] - .150) < .004)), 'beanie'); S = Sculpt().ell((0, .206, .070), (.028, .026, .028), 0); add(S, .0030, 420, cloth('d9cfae', hf=lambda q: worley(q * 170, 3)[:, 0] * .004), 'beanie', 1.4)
    S = Sculpt().cone((0, .090, .07), (0, .092, .07), .001, .001, 0); S.q.clear(); S._n = -1
    for i in range(9): t = i / 8; S.ell((0, .096 + t * .150, .070), (.108 + .012 * (2 * t - 1) ** 2, .022, .114 + .012 * (2 * t - 1) ** 2), .012)
    S.box((0, .272, .07), (.13, .014, .14), .004, .004, cut=True).ell((0, .086, .070), (.176, .010, .172), .010); hollow(S, .070, (.106, .110, .114)); S.box((0, .012, .07), (.3, .060, .3), .002, .004, cut=True)
    add(S, .0040, 2300, cloth('15141a', '5c1420', 1300, ro=.62, pat=lambda q: np.abs(q[:, 1] - .110) < .013), 'tophat')
    S = Sculpt(); torus(S, (0, .100, .070), .114, .0065, 30, 'y'); torus(S, (0, .126, .070), .115, .0045, 30, 'y'); [S.box((math.cos(a) * .1145, .113, .07 + math.sin(a) * .1145), (.0132, .013, .0022), .001, .002, R=rot('y', -a + math.pi / 2)) for a in np.arange(28) * 2 * math.pi / 28]
    for i in range(7): a = i * 2 * math.pi / 7 - math.pi / 2; c, s = math.cos(a), math.sin(a); S.cone((c * .115, .126, .07 + s * .115), (c * .123, .176, .07 + s * .123), .013, .0035, .004).ell((c * .124, .184, .07 + s * .124), (.008,) * 3, .002)
    add(S, .0030, 3200, finish(S, 'd8a02a', .18, 1, .5, 'ffe39a', .12, dirt=.45, dcol='3a2408'), 'crown'); S = Sculpt(); [S.ell((math.cos(a) * .119, .113, .07 + math.sin(a) * .119), (.0085, .0085, .0085), 0) for a in np.arange(7) * 2 * math.pi / 7 - math.pi / 2]
    add(S, .0022, 700, finish(None, 'a0101c', .06, 0, 0, dirt=.05, vary=.4), 'crown', 1.5)
    S = Sculpt(); dome(S, .090, (.120, .098, .128)); S.ell((0, .078, -.085), (.086, .010, .082), .016).ell((0, .190, .07), (.010, .006, .010), .003); hollow(S, .070, (.111, .104, .119)); S.box((0, .000, .07), (.3, .062, .3), .002, .004, cut=True)
    logo = lambda q: (q[:, 2] < -.02) & (np.hypot(q[:, 0], (q[:, 1] - .128)) < .024) & (np.hypot(q[:, 0], (q[:, 1] - .128)) > .016) | ((q[:, 2] < -.02) & (np.abs(q[:, 0]) < .003) & (q[:, 1] > .118) & (q[:, 1] < .138))
    add(S, .0036, 1900, cloth('1f2f52', 'e2c65a', 900, pat=logo), 'cap')
    # ---- faces
    S = Sculpt().ell((0, -.022, -.030), (.088, .078, .088), 0).cone((0, -.050, -.100), (0, -.058, -.150), .032, .030, .014).ell((0, -.005, .060), (.115, .112, .095), .004, cut=True).ell((0, -.02, -.015), (.076, .068, .080), .004, cut=True)
    for s in (-1, 1): S.cone((s * .040, .012, -.080), (s * .046, .014, -.108), .038, .034, .010).cone((s * .043, .013, -.10), (s * .049, .015, -.14), .029, .029, .002, cut=True); S.path([(s * .080, .010, -.040), (s * .118, .018, .04), (s * .104, .030, .13), (s * .02, .034, .180)], .0065, .006)
    add(S, .0032, 3600, finish(S, '23252a', .52, 0, .35, '5d5a52', .6, 0, dirt=.6, bump=.0002), 'gasmask'); S = Sculpt().cone((0, -.058, -.148), (0, -.061, -.176), .034, .033, 0)
    for i in range(8): a = i * math.pi / 4; S.cone((math.cos(a) * .020, -.061 + math.sin(a) * .020, -.170), (math.cos(a) * .020, -.061 + math.sin(a) * .020, -.19), .0055, .0055, .001, cut=True)
    add(S, .0026, 900, finish(S, '55603c', .5, .3, .7, 'a29c8c', .35, dirt=.5, rust=.15), 'gasmask', 1.2); S = Sculpt(); [S.ell((s * .046, .0135, -.103), (.0305, .0305, .0060), 0, R=rot('y', -s * .2)) for s in (-1, 1)]; add(S, .0024, 500, finish(None, '1a2a26', .05, 0, 0, dirt=.12, vary=.3), 'gasmask', 1.2)
    S = Sculpt()
    for s in (-1, 1): torus(S, (s * .043, .010, -.080), .0315, .0028, 26, 'z'); S.path([(s * .074, .016, -.079), (s * .108, .026, -.03), (s * .119, .030, .050)], .0024, .001).path([(s * .119, .030, .050), (s * .122, .010, .072)], .0030, .001)
    S.path([(-.013, .018, -.080), (0, .024, -.085), (.013, .018, -.080)], .0026, .001); add(S, .0014, 2400, finish(S, 'a87c34', .25, 1, .4, 'e0b55a', .15, dirt=.25), 'specs', 1.4); S = Sculpt(); [S.ell((s * .043, .010, -.0795), (.0300, .0300, .0022), 0) for s in (-1, 1)]; add(S, .0013, 420, finish(None, '6f8588', .04, .2, 0, dirt=.05), 'specs', .8)
    S = Sculpt().path([(math.cos(a) * .148, .045 + math.sin(a) * .128, .062) for a in np.linspace(.05, math.pi - .05, 18)], .0095, .003); S.box((0, .172, .062), (.052, .010, .016), .008, .008)
    for s in (-1, 1): S.cone((s * .122, .018, .064), (s * .158, .018, .064), .044, .040, .004).cone((s * .158, .018, .064), (s * .164, .018, .064), .028, .024, .003)
    add(S, .0036, 2400, finish(S, '2b2d33', .34, 0, .35, '8b8880', .4, .4, dirt=.35, extra=lambda q, n, c: None if c is None else (np.where((np.abs(np.abs(q[:, 0]) - .1655) < .008)[:, None] & (np.hypot(q[:, 1] - .018, q[:, 2] - .064) < .026)[:, None], col('c3511c'), c[0]), c[1], c[2])), 'phones'); S = Sculpt(); [torus(S, (s * .121, .018, .064), .031, .012, 22, 'x') for s in (-1, 1)]; add(S, .0034, 1000, finish(S, '191415', .7, 0, 0, dirt=.2, bump=.0004), 'phones')
    # ---- necks
    S = Sculpt(); [S.cone((s * .010, -.150, -.070), (s * .062, -.150, -.076), .012, .034, .010) for s in (-1, 1)]; [S.path([(s * .02, -.150, -.092), (s * .055, -.150 + .012 * k, -.106)], .004, .006, cut=True) for s in (-1, 1) for k in (-1, 1)]; S.ell((0, -.150, -.076), (.015, .018, .017), .004); torus(S, (0, -.140, .070), .116, .0065, 26, 'y'); add(S, .0030, 1900, cloth('7a1222', hf=lambda q: fbm(q, 420, 2, 3) * .0006, ro=.72), 'bowtie')
    S = Sculpt(); torus(S, (0, -.112, .078), .113, .026, 26, 'y', k=.02); torus(S, (0, -.140, .075), .118, .022, 26, 'y', k=.02); S.path([(.045, -.130, -.045), (.064, -.215, -.082), (.078, -.33, -.092), (.074, -.44, -.066)], [.028, .026, .026, .030], .02); S.ell((.050, -.135, -.050), (.040, .030, .030), .015)
    for i in range(6): x = .050 + i * .010; S.cone((x, -.455, -.066), (x + .001, -.490, -.066), .0045, .0035, .003)
    add(S, .0042, 3000, cloth('a3161a', '6d0d12', hf=knit(420, .0014), pat=lambda q: np.sin(q[:, 1] * 95) > .75), 'scarf')
    S = Sculpt(); [S.path([(s * .085, -.105, -.01), (s * .060, -.180, -.075), (s * .008, -.262, -.092)], [.008, .0085, .0085], .004) for s in (-1, 1)]; torus(S, (0, -.110, .075), .112, .008, 24, 'y', math.pi * 1.0, math.pi * 2.0) if False else torus(S, (0, -.105, .078), .110, .0075, 26, 'y'); add(S, .0032, 1300, cloth('7a1a1f', 'd9cfae', 1100, pat=lambda q: np.abs(np.mod(q[:, 1] * 40 + q[:, 0] * 20, 1) - .5) < .12), 'medal')
    S = Sculpt().cone((0, -.288, -.092), (0, -.288, -.101), .030, .030, 0); [S.cone((0, -.288, -.0965), (math.cos(a) * .040, -.288 + math.sin(a) * .040, -.0965), .008, .0030, .003) for a in np.arange(8) * math.pi / 4]; S.path([(-.010, -.300, -.103), (0, -.274, -.104), (.010, -.300, -.103)], .0026, .002).ell((0, -.262, -.095), (.006, .008, .005), .002); add(S, .0020, 1300, finish(S, 'c9962a', .24, 1, .6, 'ffe39a', .15, dirt=.6, dcol='2a1a06'), 'medal', 1.4)
    # ---- backs
    S = Sculpt().box((0, -.285, .245), (.125, .150, .062), .034, 0).box((0, -.335, .305), (.090, .070, .030), .020, .012).ell((0, -.150, .245), (.120, .034, .072), .02).cone((-.115, -.115, .245), (.115, -.115, .245), .036, .036, .010)
    for s in (-1, 1): S.box((s * .125, -.345, .235), (.028, .062, .045), .018, .010); S.path([(s * .085, -.165, .205), (s * .105, -.120, .130), (s * .098, -.130, .02), (s * .108, -.215, -.045), (s * .150, -.330, .000), (s * .140, -.400, .120), (s * .100, -.420, .205)], .0125, .008).box((s * .050, -.245, .300), (.009, .080, .016), .004, .004)
    def pack(q): return (np.hypot(q[:, 1] + .115, q[:, 2] - .245) < .040) | (np.abs(np.abs(q[:, 0]) - .050) < .010) & (q[:, 2] > .28)
    add(S, .0060, 3400, cloth('5a5a34', '7b4a26', 800, pat=pack), 'backpack', .8)
    S = Sculpt(); torus(S, (0, -.285, .245), .175, .048, 34, 'z', k=.004); [torus(S, (math.cos(a) * .175, -.285 + math.sin(a) * .175, .245), .050, .0050, 16, 'x' if abs(math.cos(a)) < .5 else 'y') for a in (math.pi / 4 * 0, math.pi / 2, math.pi, 3 * math.pi / 2)]; [S.path([(s * .080, -.150, .200), (s * .105, -.110, .110), (s * .100, -.140, .00), (s * .110, -.230, -.045), (s * .150, -.340, .010), (s * .130, -.410, .190)], .0085, .004) for s in (-1, 1)]
    ang = lambda q: np.mod(np.arctan2(q[:, 1] + .285, q[:, 0]) + math.pi / 4, math.pi / 2)
    def buoy(q, n): r = np.hypot(q[:, 0], q[:, 1] + .285); b = (np.abs(r - .175) < .049) & (np.hypot(r - .175, q[:, 2] - .245) < .0497); return np.where((b & (np.abs(ang(q) - math.pi / 4) < .40))[:, None], col('c8301a'), np.where(b[:, None], col('e6dfcd'), col('c9bfa2')))
    add(S, .0052, 3200, finish(S, buoy, .45, 0, .25, 'bdb39a', .6, 0, dirt=.6, dcol='4a4a30', bump=.0002), 'lifebuoy', .8)
    build('wear', P, [['root', -1, (0, 0, 0)]], dict(kit=1), 2048, (1, .34, .12), ao=.03)
def computer():
    """The lobby's terminal: a one-piece kiosk with a picture tube and a sloped key deck. Floor at y=0, the player stands at +z."""
    P = []; add = lambda *a, **k: P.append(part(*a, **k)); T = rot('x', math.radians(32)); M = rot('x', math.radians(-5)); D = V(0, .305, .150); H = V(0, .640, -.135); dk = lambda x, y, z: tuple(D + T @ V(x, y, z)); mo_ = lambda x, y, z: tuple(H + M @ V(x, y, z)); inv = lambda q, C, R: (q - C) @ R
    # ---- shell: foot, column, deck and housing flow into each other
    S = Sculpt().box((0, .030, -.050), (.300, .030, .235), .022, 0).box((0, .140, -.075), (.200, .125, .130), .045, .055).box((0, .260, -.060), (.330, .075, .135), .050, .050)
    S.box(dk(0, -.030, 0), (.492, .038, .188), .026, .030, R=T).box(mo_(0, 0, 0), (.372, .262, .165), .050, .030, R=M).box(mo_(0, .010, -.190), (.270, .200, .075), .050, .060, R=M)
    S.box(dk(0, .016, .004), (.458, .012, .156), .010, .003, cut=True, R=T)                                     # key well
    S.box(mo_(-.030, .012, .172), (.292, .214, .030), .030, .006, cut=True, R=M).box(mo_(-.030, .012, .120), (.272, .196, .060), .024, .004, cut=True, R=M)      # stepped screen recess
    for i in range(9): S.box(mo_(-.24 + i * .060, .262, -.040), (.016, .014, .085), .006, .003, cut=True, R=M)      # vents
    for s in (-1, 1):
        for i in range(6): S.box(mo_(s * .372, .090 - i * .030, -.030), (.010, .006, .080), .004, .002, cut=True, R=M)
        S.box((s * .200, .125, -.075), (.012, .055, .080), .010, .004, cut=True)
    S.path([mo_(-.372, -.215, .166), mo_(.372, -.215, .166)], .0032, .002, cut=True).box(mo_(.318, .012, .168), (.030, .205, .008), .012, .004, cut=True, R=M)
    def shell(q, n, c):
        if c is None: return None
        a, r, m, x = c; d, h = inv(q, D, T), inv(q, H, M); brown = col('3b2a1d'); w = (d[:, 1] > -.006) & (np.abs(d[:, 0]) < .462) & (np.abs(d[:, 2]) < .160) & (h[:, 2] > .02); b = (h[:, 2] > .100) & (np.abs(h[:, 0] + .030) < .296) & (np.abs(h[:, 1] - .012) < .218) | (h[:, 2] > .155) & (np.abs(h[:, 0] - .318) < .031) & (np.abs(h[:, 1] - .012) < .206); f = (q[:, 1] < .064) | (h[:, 1] < -.217) & (h[:, 2] > -.2) & (np.abs(h[:, 0]) < .40) & (q[:, 1] > .34)
        k = (w | b | f)[:, None]; g = (.55 + .45 * x['ao'])[:, None]; a = np.where(k, np.where(b[:, None], col('17140f'), brown) * g * (1 + .2 * fbm(q, 60, 3, 9))[:, None], a); return a, np.where(k[:, 0], .62, r), m
    add(S, .0056, 9000, finish(S, 'cdbd97', .46, 0, .30, 'efe3c4', .5, 0, dirt=.62, dcol='4a3a22', bump=.00022, bf=420, extra=shell, vary=.10), 'body', .8)
    # ---- brass trim, knobs, cable
    S = Sculpt(); hw, hh, z = .300, .222, .163; c = [(-.030 + sx * hw, .012 + sy * hh, z) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1), (-1, -1))]; S.path([mo_(*p) for p in c], .0052, .002)
    for i, y in enumerate((.150, .085)): S.cone(mo_(.318, y, .150), mo_(.318, y, .186), .0195, .0170, .001).cone(mo_(.318, y, .186), mo_(.318, y, .189), .0150, .0140, .002).box(mo_(.318, y + .010, .189), (.0022, .008, .002), .001, .001, R=M)
    add(S, .0030, 2600, finish(S, 'a87c34', .28, 1, .4, 'e0b55a', .18, dirt=.45), 'body', 1.5)
    S = Sculpt().path([(.10, .30, -.17), (.115, .18, -.225), (.125, .08, -.245), (.150, .012, -.275), (.24, .009, -.330)], .0095, .004); add(S, .0034, 500, finish(S, '1a1816', .7, 0, 0, dirt=.5), 'body')
    S = Sculpt(); [S.box(mo_(.318, -.020 - i * .022, .158), (.018, .0050, .006), .002, 0, R=M) for i in range(8)]; add(S, .0024, 700, finish(S, '0d0c0a', .8, 0, 0, dirt=.2), 'body')
    S = Sculpt().ell(mo_(.318, .200, .160), (.0085, .0085, .0060), 0); add(S, .0018, 160, finish(None, 'ff5a1e', .2, 0, 0, dirt=0), 'lamp', .6)
    build('computer', P, [['root', -1, (0, 0, 0)]], dict(deck=[*D.tolist(), 32], face=[*mo_(-.030, .012, .078), -5]), 2048, (1, .40, .15), ao=.07)
KITS = dict(gear=gear, wear=wear, computer=computer)
if __name__ == '__main__':
    for n in (sys.argv[1:] or KITS): t = time.time(); KITS[n](); print(f'  {n} {time.time() - t:.0f}s', flush=True)
