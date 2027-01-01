"""Sculpt the Husk: a scarecrow that has pulled itself off its post and brought the crossbar along. usage: husk.py"""
from characters import *
from characters import _compact2

def straws(roots, rng, n, l, r=.0021, spread=.5, bend=.3, droop=.25):
    """Loose straws that burst out of a seam. roots: (centre, direction, radius of the hole)."""
    P, I = [], []
    for c, d, R in roots:
        d = norm_(d); u = norm_(np.cross(d, (.3, .9, .2))); v = np.cross(d, u)
        for _ in range(n):
            a = rng.uniform(0, 6.283); q = R * math.sqrt(rng.uniform(.1, 1)); o = V(*c) + (u * math.cos(a) + v * math.sin(a)) * q; e = norm_(d + (u * math.cos(a) + v * math.sin(a)) * spread * rng.uniform(.2, 1.2) + rng.normal(0, .14, 3)); L = l * rng.uniform(.45, 1.15); w = norm_(rng.normal(0, 1, 3)) * bend * L * .3; pts = [o - e * .02, o + e * L * .5 + w, o + e * L + V(0, -droop * L * rng.uniform(0, 1), 0)]; s = norm_(np.cross(e, rng.normal(0, 1, 3))); t = np.cross(e, s); k = len(P)
            for p, w_ in zip(pts, (1, .9, .35)): P += [p + (s * math.cos(b) + t * math.sin(b)) * r * w_ for b in (0, 2.094, 4.189)]
            for j in (0, 3):
                for b in range(3): a0, a1 = k + j + b, k + j + (b + 1) % 3; I += [(a0, a1, a1 + 3), (a0, a1 + 3, a0 + 3)]
    return np.array(P), np.array(I)
def rag(pts, w, rng, n=7, tatter=.05):
    """A strip of torn cloth, both sides, hanging along pts."""
    P = [V(*p) for p in pts]; m = len(P); O, I = [], []
    for i, p in enumerate(P):
        t = norm_(P[min(i + 1, m - 1)] - P[max(i - 1, 0)]); s = norm_(np.cross(t, norm_(V(p[0], 0, p[2] - .03)))); f = i / (m - 1); k = w * (1 - .35 * f) * (1 + rng.normal(0, .08)); O += [p - s * k / 2 + t * rng.normal(0, tatter) * f, p + s * k / 2 + t * rng.normal(0, tatter) * f]
    for i in range(m - 1): a, b, c, d = 2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2; I += [(a, b, c), (a, c, d)]
    n_ = len(O); I = np.array(I); return np.array(O + O), np.concatenate([I, I[:, ::-1] + n_])

def husk():
    B = []; ID = {}; rng = np.random.default_rng(6)
    def bone(n, p, at): ID[n] = len(B); B.append([n, ID[p] if p else -1, tuple(float(x) for x in at)]); return ID[n]
    S = Sculpt(); W = Sculpt()       # S: sacking and coat. W: everything of wood
    hip = bone('hips', None, (0, 1.30, .02)); sp = bone('spine', 'hips', (0, 1.46, .03)); ch = bone('chest', 'spine', (0, 1.70, .04)); n1 = bone('neck1', 'chest', (0, 2.00, .01)); n2 = bone('neck2', 'neck1', (0, 2.13, -.05)); hd = bone('head', 'neck2', (0, 2.24, -.09)); jw = bone('jaw', 'head', (0, 2.27, -.12))
    # the coat: stuffed tight with straw at the chest, drawn in with rope at the waist, hanging open below
    S.ell((0, 1.84, .03), (.172, .175, .112), .06, ch).cone((-.20, 1.955, .03), (.20, 1.955, .03), .064, .064, .06, ch).cone((0, 1.80, .025), (0, 1.47, .025), .138, .112, .07, ch).ell((.03, 1.60, .015), (.118, .12, .098), .07, sp)
    for s in (-1, 1): [S.cone((s * .050, 1.865 - i * .060, -.082), (s * .150, 1.895 - i * .062, -.010), .016, .012, .022, ch) for i in range(5)]      # whatever it was stuffed around had ribs
    S.cone((0, 1.42, .025), (0, 1.16, .03), .118, .150, .05, hip)
    for i in range(9): a = i * .698; S.cone((math.cos(a) * .10, 1.38, .03 + math.sin(a) * .08), (math.cos(a) * .165, 1.02, .03 + math.sin(a) * .135), .030, .022, .05, hip)
    for k in range(3): y = 1.425 + k * .016; [S.cone((math.cos(a) * .120, y + .004 * math.sin(3 * a), .025 + math.sin(a) * .096), (math.cos(a + .42) * .120, y + .004 * math.sin(3 * a + 1.2), .025 + math.sin(a + .42) * .096), .0085, .0085, .003, sp) for a in np.arange(0, 6.28, .42)]
    for s in (-1, 1): S.path([(s * .03, 1.97, -.105), (s * .055, 1.80, -.118), (s * .07, 1.62, -.098), (s * .05, 1.46, -.078)], [.014, .013, .012, .010], .014, bone=ch)        # lapels
    S.ell((0, 1.80, -.118), (.030, .145, .035), .012, ch, cut=True)            # the tear down the front
    for i in range(5): y = 1.69 + i * .055; S.cone((-.045, y + .012, -.118), (.045, y - .012, -.120), .0042, .0042, .003, ch)      # laced shut with wire
    # the head: a sack, tied off at the neck, too heavy for it
    S.cone((0, 1.98, .01), (0, 2.16, -.05), .052, .046, .04, n1).ell((0, 2.17, -.055), (.082, .035, .078), .02, n2).ell((0, 2.235, -.07), (.072, .05, .07), .03, hd)
    S.ell((0, 2.395, -.095), (.120, .158, .132), .03, hd).ell((.030, 2.475, -.07), (.100, .085, .10), .05, hd).cone((0, 2.34, -.120), (.004, 2.245, -.150), .092, .062, .05, hd); [S.ell((s * .082, 2.345, -.165), (.034, .026, .040), .03, hd) for s in (-1, 1)]; S.cone((-.095, 2.455, -.175), (-.016, 2.420, -.232), .020, .017, .022, hd).cone((.095, 2.440, -.175), (.016, 2.416, -.232), .018, .016, .022, hd)
    for k in range(3): y = 2.185 + k * .014; [S.cone((math.cos(a) * .064, y, -.058 + math.sin(a) * .062), (math.cos(a + .5) * .064, y + .003, -.058 + math.sin(a + .5) * .062), .0078, .0078, .003, n2) for a in np.arange(0, 6.28, .5)]
    for i in range(7): a = i * .9; S.cone((math.cos(a) * .055, 2.17, -.055 + math.sin(a) * .052), (math.cos(a) * .088, 2.115, -.05 + math.sin(a) * .085), .016, .010, .016, n2)
    for s in (-1, 1):       # eyes: one torn round, one a slit that droops
        big = s < 0; S.ell((s * .052, 2.388 + .006 * s, -.214), (.039 if big else .036, .037 if big else .027, .066), .012, hd, cut=True)
    S.ell((0, 2.345, -.236), (.010, .018, .020), .008, hd, cut=True)
    # the mouth: a long rip from cheek to cheek, whose lower half hangs on the jaw
    S.path([(-.094, 2.302, -.176), (-.050, 2.262, -.220), (0, 2.250, -.234), (.052, 2.266, -.218), (.098, 2.312, -.170)], [.018, .021, .022, .021, .018], .016, bone=jw)
    S.path([(-.104, 2.342, -.150), (-.054, 2.298, -.214), (0, 2.286, -.240), (.056, 2.302, -.212), (.108, 2.352, -.145)], [.008, .018, .022, .018, .008], .006, bone=hd, cut=True); S.ell((0, 2.290, -.165), (.074, .036, .066), .012, hd, cut=True)
    for i in range(13):      # splinters where teeth would be
        a = -1.15 + i * .1917; up = i % 2 == 0; c = V(math.sin(a) * .088, (2.318 if up else 2.262) + .030 * math.sin(a) ** 2, -.126 - math.cos(a) * .096); l = rng.uniform(.030, .050); W.cone(c, c + V(rng.normal(0, .005), -l if up else l * .9, -.006), .0068, .0012, .003, hd if up else jw)
    # a felt hat that has been out in every kind of weather
    H = Sculpt(); hx = V(.022, 2.475, -.075); R = np.array([[.985, .17, 0], [-.17, .975, .14], [.02, -.14, .99]]); hp = lambda a, r, y: hx + R @ V(math.cos(a) * r, y, math.sin(a) * r)
    H.ell(hx + R @ V(0, .075, 0), (.118, .115, .128), .03, hd, R=R).ell(hx + R @ V(.02, .205, .03), (.072, .075, .078), .05, hd, R=R).ell(hx + R @ V(.065, .275, .065), (.030, .040, .032), .04, hd, R=R)
    for i in range(26): a = i * .2417; w = .262 + .020 * math.sin(a * 3 + 1) + (.0 if i not in (5, 6, 15) else -.085); d = -.018 - .030 * math.sin(a * 2 + .6) - .020 * math.sin(a * 5); H.cone(hp(a, .11, .010), hp(a, w, d), .016, .0075, .030, hd)
    for i in range(16): a = i * .3927; H.cone(hp(a, .121, .035), hp(a + .40, .121, .035), .010, .010, .004, hd, mat=1)
    # the crossbar it still carries, lashed across its shoulders
    W.path([(-.66, 1.985, .125), (-.30, 1.955, .135), (.05, 1.960, .130), (.40, 1.975, .135), (.70, 1.945, .120)], [.024, .030, .031, .029, .023], .01, bone=ch); W.cone((0, 2.12, .135), (.01, 1.44, .130), .026, .024, .01, ch)
    for s in (-1, 1):
        for k in range(4): x = s * (.055 + k * .020); S.cone((x, 1.995, .060), (x - s * .004, 1.990, .168), .008, .008, .004, ch); S.cone((x - s * .004, 1.990, .168), (x, 1.915, .150), .008, .008, .004, ch)
    roots = [((0, 1.80, -.105), (0, .05, -1), .045), ((0, 2.02, -.03), (0, .9, -.5), .050)]; cloth = []
    for s, n in ((-1, 'L'), (1, 'R')):
        th = bone('thigh' + n, 'hips', (s * .080, 1.27, .02)); sn = bone('shin' + n, 'thigh' + n, (s * .095, .68, -.03)); ft = bone('foot' + n, 'shin' + n, (s * .10, .080, .030)); a, k, f = V(s * .080, 1.27, .02), V(s * .095, .68, -.03), V(s * .10, .080, .030)
        S.cone(a, a * .45 + k * .55, .070, .052, .05, th).ell(a * .6 + k * .4 + V(s * .012, 0, .01), (.060, .12, .060), .04, th); roots.append((a * .42 + k * .58, k - a, .040))      # short trousers, full of straw
        W.path([a * .7 + k * .3, k + V(s * .010, .03, -.006), k], [.022, .026, .030], .01, bone=th).path([k, k * .6 + f * .4 + V(s * .012, 0, .016), f], [.030, .022, .021], .012, bone=sn).ell(k, (.036, .042, .038), .012, sn)
        for j, (dx, dz, l) in enumerate(((-.040, -.135, 1), (.012, -.165, 1), (.056, -.120, 1), (.018, .085, .8))): W.path([f, f + V(dx * .5, -.040, dz * .5), f + V(dx, -.070, dz)], [.017, .012, .0045], .010, bone=ft)
        W.path([k * .7 + f * .3, k * .62 + f * .38 + V(s * .045, .030, .03)], [.010, .003], .006, bone=sn)
        d = norm_((s * .70, -.71, 0)); sh = V(s * .205, 1.955, .03); el = sh + d * .56; wr = el + d * .66; u = bone('up' + n, 'chest', sh); fo = bone('fore' + n, 'up' + n, el); h = bone('hand' + n, 'fore' + n, wr); f_, t = d, V(0, 0, -1); p = np.cross(t, f_) * s; p = p if p[1] < 0 else -p; X = lambda a, b, c: wr + f_ * a + t * b + p * c
        S.ell(sh, (.085, .082, .082), .045, u).cone(sh, el, .068, .056, .04, u).ell(sh + d * .30, (.066, .07, .066), .04, u).cone(el, el + d * .20, .056, .066, .03, fo); S.ell(el + d * .215, (.050, .050, .050), .01, fo, cut=True); roots.append((el + d * .18, d, .046))        # the sleeve ends below the elbow
        for q in range(2): [S.cone(el + d * (.145 + q * .016) + (t * math.cos(a) + p * math.sin(a)) * .064, el + d * (.145 + q * .016) + (t * math.cos(a + .6) + p * math.sin(a + .6)) * .064, .0065, .0065, .003, fo) for a in np.arange(0, 6.28, .6)]
        W.path([el - d * .02, el + d * .22 + p * .010, el + d * .42 - p * .012, wr], [.024, .023, .018, .019], .012, bone=fo).path([el + d * .34, el + d * .40 + t * .060 + p * .02], [.012, .003], .008, bone=fo).path([el + d * .47, el + d * .55 - t * .050 - p * .01], [.010, .003], .008, bone=fo)
        W.ell(X(.045, 0, 0), (.046, .034, .020), .016, h, R=np.stack([f_, t, p], 1)).cone(X(0, 0, 0), X(.03, 0, 0), .019, .020, .012, h)
        for j, (nm, by, ln) in enumerate((('index', .030, .30), ('middle', .010, .34), ('ring', -.012, .31), ('pinky', -.033, .25))):       # fingers of twig, each with a knot and a fork
            a_, m, m2, e = X(.080, by, 0), X(.080 + ln * .40, by * 1.5, -.014), X(.080 + ln * .72, by * 1.8, .006), X(.080 + ln, by * 2.0, .046); b1 = bone(nm + '1' + n, 'hand' + n, a_); b2 = bone(nm + '2' + n, nm + '1' + n, m)
            W.cone(X(.045, by * .8, 0), a_, .0105, .0115, .008, h).cone(a_, m, .0112, .0088, .004, b1).ell(m, (.0135, .0135, .0135), .005, b2).cone(m, m2, .0088, .0072, .003, b2).cone(m2, e, .0072, .0022, .003, b2).cone(m2, m2 + (e - m2) * .55 + t * .022 * (1 if j % 2 else -1), .0060, .0018, .003, b2)
        a_, m, e = X(.015, .030, .006), X(.085, .090, .014), X(.170, .125, .042); b1 = bone('thumb1' + n, 'hand' + n, a_); b2 = bone('thumb2' + n, 'thumb1' + n, m); W.cone(a_, m, .0135, .0105, .010, b1).ell(m, (.0135,) * 3, .005, b2).cone(m, e, .0100, .0025, .004, b2)
        for z, l in ((-.10, .30), (.05, .36), (.14, .28)): x = s * rng.uniform(.10, .155); cloth.append(rag([(x, 1.08, .03 + z), (x * 1.10, 1.08 - l * .4, .03 + z * 1.15), (x * 1.06 + rng.normal(0, .015), 1.08 - l * .75, .03 + z * 1.2), (x * 1.12, 1.08 - l, .03 + z * 1.1)], .085, rng))
    for z, x, l in ((-.115, .02, .22), (.165, -.03, .44), (.165, .05, .34)): cloth.append(rag([(x, 1.08, .03 + z), (x * 1.2, 1.08 - l * .5, .03 + z * 1.2), (x, 1.08 - l, .03 + z * 1.1)], .10, rng))
    weave = lambda q, f: np.sin(q[:, 1] * f) * .5 + np.sin((q[:, 0] * .8 + q[:, 2] * .6) * f) * .5
    def sack(q, n, x):
        big = fbm(q, 6, 4, 14); fold = np.abs(fbm(q * V(1, .45, 1), 20, 4, 8)); w = weave(q, 1150); fuzz = fbm(q, 160, 2, 4); head = ss(2.10, 2.16, q[:, 1]) * ss(.22, .18, np.abs(q[:, 0])); stitch = ss(.012, .004, np.abs(q[:, 1] - 2.285 - .55 * q[:, 0] ** 2 * 8)) * ss(.13, .11, np.abs(q[:, 0])) * ss(-.12, -.16, q[:, 2]); patch = ss(.03, .05, fbm(q, 5.2, 2, 77) - .18)
        seam = ss(.006, .002, np.abs(fbm(q, 5.2, 2, 77) - .20)) * (1 - head); h = w * (.0006 + .0005 * head) + fuzz * .0006 - ss(.10, 0, fold) * .0030 + seam * .0020
        if x.get('height'): return h
        coat = lerp(col('2b2a22'), col('4d4838'), ss(-.5, .6, big)[:, None]); coat = lerp(coat, col('4b2d22'), (patch * .7)[:, None]); burl = lerp(col('7d6540'), col('ab9160'), ss(-.5, .6, big)[:, None]); a = lerp(coat, burl, head[:, None]); a = a * (1 + .18 * w + .25 * fuzz)[:, None]; a = lerp(a, a * V(.42, .36, .30), (ss(.10, 0, fold) * .7)[:, None])
        rope = np.maximum.reduce([ss(.022, .016, np.abs(q[:, 1] - 1.441)) * ss(.114, .118, np.hypot(q[:, 0], (q[:, 2] - .025) * 1.25)), ss(.022, .016, np.abs(q[:, 1] - 2.199)) * ss(.058, .064, np.hypot(q[:, 0], q[:, 2] + .058)), ss(.155, .150, np.abs(q[:, 0])) * ss(1.90, 1.92, q[:, 1]) * ss(.085, .10, q[:, 2])]); a = lerp(a, col('8f7a4e') * (1 + .4 * np.sin((q[:, 0] + q[:, 1] * 1.3 + q[:, 2]) * 700))[:, None], rope[:, None])
        a = lerp(a, a * V(.30, .24, .20), (ss(1.25, .95, q[:, 1]) * .75)[:, None]); wet = ss(.05, .35, fbm(q * V(1, .30, 1), 11, 4, 23)) * ss(2.46, 2.25, q[:, 1]); a = lerp(a, a * V(.45, .38, .34), (wet * .6)[:, None])
        for s in (-1, 1): a = lerp(a, col('040302'), ellm(q, (s * .052, 2.388 + .006 * s, -.205), (.036, .038 if s < 0 else .024, .050), .30)[:, None]); run = ellm(q * V(1, .30, 1), (s * .054, 2.325 * .30, -.205), (.016, .024, .06), .5); a = lerp(a, a * V(.18, .10, .08), (run * .85)[:, None])
        m = ellm(q, (0, 2.290, -.190), (.096, .034, .066), .35); a = lerp(a, col('120403'), m[:, None]); gore = ellm(q * V(1, .5, 1), (0, 2.20 * .5, -.20), (.080, .045, .07), .6) * ss(-.3, .3, fbm(q * V(1, .25, 1), 40, 3, 5)); a = lerp(a, col('2a0a07'), (gore * .75)[:, None])
        a *= (.28 + .72 * x['ao'] ** 1.3)[:, None]; return a, np.clip(.90 - .22 * wet - .35 * m - .25 * gore, .3, 1), np.zeros(len(q)), np.ones(len(q)), h
    def wood(q, n, x):
        D = segdir(q, WS); g = strands(q, D, 70, 9, 3, 4); big = fbm(q, 9, 3, 2); crack = ss(.07, 0, np.abs(strands(q, D, 30, 14, 9, 3))); knot = ss(.12, .03, worley(q * 16, 3)[:, 0]); h = g * .0022 - crack * .0030 + knot * .0012
        if x.get('height'): return h
        a = lerp(col('2e2419'), col('6a5a45'), ss(-.5, .6, g)[:, None]); a = lerp(a, col('7c7566'), (ss(.0, .6, big) * .45)[:, None]); a = lerp(a, col('0e0a07'), (crack * .8)[:, None]); far = np.maximum(ss(.62, .95, np.abs(q[:, 0])) * ss(1.7, 1.5, q[:, 1]), ss(.25, .05, q[:, 1])); a = lerp(a, a * V(.42, .26, .20), (far * .8)[:, None]); tip = ss(.80, .98, np.abs(q[:, 0])) * ss(1.5, 1.3, q[:, 1]); a = lerp(a, col('3a0f09'), (tip * .55)[:, None])
        a *= (.35 + .65 * x['ao'] ** 1.2)[:, None]; return a, np.clip(.82 - .2 * tip, .4, 1), np.zeros(len(q)), np.ones(len(q)), h
    def felt(q, n, x):
        big = fbm(q, 9, 4, 5); fu = fbm(q, 210, 2, 6); cr = ss(.08, 0, np.abs(fbm(q, 16, 3, 9))); h = fu * .0007 - cr * .0022
        if x.get('height'): return h
        a = lerp(col('19140f'), col('3d3226'), ss(-.5, .6, big)[:, None]) * (1 + .3 * fu)[:, None]; a = lerp(a, col('5d5546'), (ss(.2, .6, big) * .5)[:, None]); l = (q - hx) @ R; band = ss(.016, .011, np.abs(l[:, 1] - .035)) * ss(.120, .124, np.hypot(l[:, 0], l[:, 2])); a = lerp(a, col('3c1410'), (band * .9)[:, None]); a *= (.35 + .65 * x['ao'] ** 1.2)[:, None]; return a, np.full(len(q), .93), np.zeros(len(q)), np.ones(len(q)), h
    def hay(q, n, x): r = fbm(q, 60, 2, 3); a = lerp(col('6b5426'), col('c9ac62'), ss(-.5, .6, r)[:, None]); a = lerp(a, a * V(.45, .32, .22), (ss(.1, .5, fbm(q, 7, 3, 8)) * .7)[:, None]); return a, np.full(len(q), .72), np.zeros(len(q)), np.ones(len(q)), None
    def torn_(q, n, x):
        w = weave(q, 1000); h = w * .0005
        if x.get('height'): return h
        a = lerp(col('24231c'), col('45402f'), ss(-.5, .6, fbm(q, 8, 3, 3))[:, None]) * (1 + .2 * w)[:, None]; a = lerp(a, a * V(.35, .28, .24), ss(1.0, .7, q[:, 1])[:, None]); return a, np.full(len(q), .92), np.zeros(len(q)), np.ones(len(q)), h
    WQ = W.Q(); WS = [(tuple(r[5:8]), tuple(r[8:11]), None) for r in WQ if r[0] == CONE]
    def mesh(sc, st, n): P, I = sc.mesh(st); return simplify(P, I, n)
    parts = []
    for sc, st, n, sh_ in ((S, .0062, 15000, sack), (W, .0052, 10500, wood), (H, .0062, 2600, felt)): P, I = mesh(sc, st, n); parts.append(Part(P, I, sh_, sculpt=sc))
    tau = .02; seg = {}
    for (c, d, r), (n, l, b) in zip(roots, ((26, .13, [ch]), (26, .15, [n1]), (34, .22, [ID['thighL']]), (34, .24, [ID['foreL']]), (34, .22, [ID['thighR']]), (34, .24, [ID['foreR']]))): P, I = straws([(c, d, r)], rng, n, l); parts.append(Part(P, I, hay, bones=b, uvscale=.35))
    hr = [(hp(a, .125, .0) - V(0, .02, 0), R @ V(math.cos(a), -.75, math.sin(a)), .018) for a in np.arange(.3, 6.2, .52) if math.sin(a) > -.75]; P, I = straws(hr, rng, 7, .15, bend=.5, droop=.5); parts.append(Part(P, I, hay, bones=[hd], uvscale=.35))
    for P, I in cloth: parts.append(Part(P, I, torn_, bones=[hip], uvscale=.6))
    # nails for teeth, above and below
    N_, T_ = [], []
    for i in range(22):
        up = i < 11; t = ((i % 11) / 10) * 2 - 1; x = t * .078; z = -.226 + .055 * t * t; y = (2.302 + .030 * t * t) if up else (2.262 + .034 * t * t); ln = rng.uniform(.022, .040); b = V(x, y, z); e = b + V(rng.normal(0, .005), -ln if up else ln, rng.normal(0, .004) - .004); s1 = V(.0034, 0, 0); s2 = V(0, 0, .0034); k = sum(map(len, N_)); N_.append([b + s1, b + s2, b - s1, b - s2, e]); T_ += [((k + (j + 1) % 4, k + j, k + 4) if up else (k + j, k + (j + 1) % 4, k + 4), up) for j in range(4)]
    NP = np.concatenate([np.array(a) for a in N_]); tI = np.array([a for a, _ in T_]); tu = np.array([u for _, u in T_]); iron = lambda q, n, x: (lerp(col('2c2622'), col('7a4a2a'), ss(-.3, .5, fbm(q, 90, 3, 2))[:, None]), np.full(len(q), .5), np.zeros(len(q)), np.ones(len(q)), None)
    for u_, b in ((True, hd), (False, jw)): p_, i_ = _compact2(NP, tI[tu == u_]); parts.append(Part(p_, i_, iron, bones=[b], uvscale=.8))
    for s in (-1, 1): parts.append(eye_part((s * .052, 2.388 + .006 * s, -.168), .0135 if s < 0 else .0105, 'ffb45a', .22, [hd], 'eyes', white='ff8a2c', isz=1.4))
    build('husk', parts, B, dict(height=2.75, legs=[.59, .60], arms=[.56, .66]), 2048, (1, .38, .14), tau=.02, ao=.09)
if __name__ == '__main__':
    import sdf; from fiends import Pictures; sdf.OUT, sdf.Encoder = os.path.join(ROOT, 'tools', 'unity'), Pictures      # only the Unity game has it
    husk()
