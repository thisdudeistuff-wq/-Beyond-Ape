"""Sculpt Mother: a wind-up toy as tall as a house, who stands at the far end of the field and turns her head. usage: toy.py"""
from characters import *
from characters import _compact2
def _turn(i, j): return lambda a: (lambda M: (M.__setitem__((i, i), math.cos(a)), M.__setitem__((j, j), math.cos(a)), M.__setitem__((i, j), -math.sin(a)), M.__setitem__((j, i), math.sin(a)), M)[-1])(np.eye(3))
rotx, rotz, roty = _turn(1, 2), _turn(0, 1), _turn(2, 0)
SC = 3.0        # drawn 2.5 m tall, built three times that

def knob(S, c, d, r, b=None, k=.01):
    """A turned wooden ball with a ring on either side of it."""
    d = norm_(V(*d)); c = V(*c); S.ell(c, (r, r, r), k); S.cone(c + d * r * .86, c + d * r * 1.06, r * .62, r * .62, .006).cone(c - d * r * 1.06, c - d * r * .86, r * .62, r * .62, .006)
def mother():
    B = [['root', -1, (0., 0., 0.)], ['head', 0, (0., 1.66, .01)], ['key', 0, (0., 1.16, .30)]]
    rng = np.random.default_rng(12); D = Sculpt(); W = Sculpt(); H = Sculpt(); K = Sculpt(); R = Sculpt()        # dress, turned wood, head, key, ribbon
    # ---- the dress: a bell with pleats, a round collar, puffed sleeves and an apron
    for y0, r0, y1, r1 in ((1.50, .205, 1.28, .235), (1.28, .235, 1.06, .270), (1.06, .270, .74, .400), (.74, .400, .46, .520)): D.cone((0, y0, .01), (0, y1, .01), r0, r1, .05)
    for i in range(22): a = i * 2 * math.pi / 22; D.cone((math.sin(a) * .262, 1.02, .01 + math.cos(a) * .262), (math.sin(a) * .585, .42, .01 + math.cos(a) * .585), .030, .052, .045)
    D.box((0, -.06, 0), (1.2, .48, 1.2), .004, .012, cut=True)      # the hem is cut straight
    D.path([(math.sin(a) * .575, .435, .01 + math.cos(a) * .575) for a in np.linspace(0, 2 * math.pi, 40)], .018, .012)
    for y, q in ((1.075, .285),): D.path([(math.sin(a) * q, y, .01 + math.cos(a) * q) for a in np.linspace(0, 2 * math.pi, 26)], .020, .010)
    D.ell((0, 1.535, .0), (.235, .030, .205), .02)
    for s in (-1, 1): D.ell((s * .085, 1.520, -.150), (.110, .026, .088), .010); D.ell((s * .255, 1.435, .01), (.118, .125, .118), .03).ell((s * .335, 1.345, -.005), (.085, .038, .085), .015)
    D.box((0, .865, -.345), (.190, .240, .016), .03, .02, R=rotx(.40)); D.path([(-.19, .635, -.440), (-.095, .612, -.462), (0, .625, -.455), (.095, .612, -.462), (.19, .635, -.440)], .022, .02)
    # ---- arms, legs and the stand: turned on a lathe, hung on balls
    for s in (-1, 1):
        sh, el, wr = V(s * .345, 1.31, -.01), V(s * .435, 1.00, -.045), V(s * .470, .715, -.150); knob(W, el, el - sh, .062); knob(W, wr, wr - el, .046)
        W.cone(sh, el, .056, .046, .01).ell((sh + el) / 2, (.066, .070, .066), .02).cone(el, wr, .046, .037, .01).ell(el * .55 + wr * .45, (.056, .075, .056), .02); f = norm_(V(s * .05, -.95, -.30)); h = wr + f * .115; W.ell(h, (.040, .085, .062), .02)
        for j in range(4): q = h + V(s * .004, 0, -.045 + j * .030); W.path([q, q + f * .085, q + f * .140 + V(-s * .020, 0, .004)], [.0175, .0165, .0135], .006)
        W.path([h + V(-s * .012, .035, -.048), h + V(-s * .028, -.010, -.098), h + V(-s * .036, -.055, -.112)], [.0185, .0175, .0140], .008)
        W.cone((s * .185, .52, .01), (s * .185, .20, .01), .058, .050, .01); knob(W, (s * .185, .345, .01), (0, 1, 0), .068); W.ell((s * .190, .135, -.050), (.088, .068, .158), .03)
    R.ell((0, .020, 0), (.640, .085, .640), .008).path([(math.sin(a) * .60, .040, math.cos(a) * .60) for a in np.linspace(0, 2 * math.pi, 40)], .034, .01)
    W.cone((0, 1.50, .01), (0, 1.66, .01), .075, .070, .01)
    # ---- the head: an ape's, smooth as a nursery toy, much too big for her
    H.cone((0, 1.620, .01), (0, 1.655, .01), .105, .112, .008).ell((0, 2.005, .010), (.365, .350, .330), .03).ell((0, 1.870, -.120), (.250, .165, .225), .09).ell((0, 2.060, -.235), (.190, .090, .100), .06)
    for s in (-1, 1): H.ell((s * .382, 1.985, .030), (.040, .098, .084), .018).ell((s * .408, 1.985, .010), (.030, .062, .052), .012, cut=True).ell((s * .124, 2.020, -.325), (.082, .088, .070), .012, cut=True); H.ell((s * .036, 1.925, -.348), (.014, .010, .020), .006, cut=True)
    H.path([(-.158, 1.872, -.292), (-.090, 1.822, -.338), (0, 1.806, -.352), (.090, 1.822, -.338), (.158, 1.872, -.292)], .0105, .006, cut=True)
    for s in (-1, 1): H.cone((s * .070, 1.818, -.300), (s * .070, 1.655, -.235), .0055, .0055, .003, cut=True)      # the jaw is a separate piece of wood, like a puppet's
    # a fringe and short hair, carved
    for i in range(15): a = -1.20 + i * .1714; c = V(math.sin(a) * .350, 2.150 + .045 * math.cos(a), .010 - math.cos(a) * .318); H.ell(c, (.044, .072, .034), .014, R=roty(-a), mat=1)
    H.ell((0, 2.120, .045), (.382, .262, .334), .02, mat=1)
    # ---- the ribbon on top, and the key in her back
    for s in (-1, 1): R.ell((s * .165, 2.415, .02), (.150, .096, .050), .03, R=rotz(s * .30)).ell((s * .185, 2.415, -.030), (.080, .050, .045), .02, cut=True, R=rotz(s * .30)).path([(s * .03, 2.37, .03), (s * .11, 2.30, .18), (s * .15, 2.16, .30)], [.040, .046, .030], .02)
    R.ell((0, 2.405, .01), (.054, .054, .054), .015)
    K.cone((0, 1.16, .20), (0, 1.16, .46), .034, .034, .006).cone((0, 1.16, .255), (0, 1.16, .285), .072, .072, .006); q = [(.0, 0), (.10, .085), (.20, .118), (.285, .075), (.285, -.075), (.20, -.118), (.10, -.085), (.0, 0)]
    for s in (-1, 1): K.path([(s * (x + .012), 1.16 + y, .455) for x, y in q], .030, .012)
    # ---- paint: once bright, now crazed, chipped and rubbed off where many hands have been
    def wear(q, n, x, seed):
        f = fbm(q, 5.5, 5, seed); cr = np.abs(fbm(q, 9, 4, seed + 1)); chip = ss(.27, .31, f + .18 * fbm(q, 34, 2, seed + 2)); craze = ss(.020, .004, cr) * ss(-.15, .25, fbm(q, 3, 2, seed + 3)); return chip, craze, fbm(q, 30, 3, seed + 4)
    def finish_(a, chip, craze, fu, x, rough, wood='8a6a42', h0=0.0):
        g = lerp(col('3a2a18'), col(wood), ss(-.6, .6, fu)[:, None]); a = lerp(a * (1 + .10 * fu)[:, None], g, chip[:, None]); a = lerp(a, a * V(.22, .18, .15), (craze * .85)[:, None]); a = a * (.30 + .70 * x['ao'] ** 1.25)[:, None]; return a, np.clip(rough + .45 * chip, .05, 1), np.zeros(len(a)), np.ones(len(a)), h0 - chip * .0016 - craze * .0012
    def dress(q, n, x):
        chip, craze, fu = wear(q, n, x, 40); 
        if x.get('height'): return -chip * .0016 - craze * .0012
        a = np.tile(col('5f9c94'), (len(q), 1)); an = np.arctan2(q[:, 0], q[:, 2] - .01); r = np.hypot(q[:, 0], q[:, 2] - .01); row = np.round((q[:, 1] - .46) / .115); off = (row % 2) * .5; n_ = np.maximum(6, np.round(2 * math.pi * r / .135)); u = an / (2 * math.pi) * 22 + off; du = (u - np.round(u)) * 2 * math.pi * r / 22; dv = q[:, 1] - .46 - row * .115; a = lerp(a, col('e9dfc4'), (ss(.026, .021, np.hypot(du, dv)) * ss(1.03, 1.0, q[:, 1]) * ss(.49, .52, q[:, 1]))[:, None])
        a = lerp(a, col('e9dfc4'), (ss(.520, .505, q[:, 1]) * ss(.45, .47, r))[:, None]); ap = ss(.205, .198, np.abs(q[:, 0])) * ss(-.02, -.06, q[:, 2] + .24) * ss(1.06, 1.05, q[:, 1]) * ss(.585, .60, q[:, 1]) * ss(.0, .25, -n[:, 2]); a = lerp(a, col('ddd2b4'), ap[:, None]); hem = ap * ss(.014, .008, np.abs(np.abs(q[:, 0]) - .165)); a = lerp(a, col('a8323a'), (hem * .9)[:, None])
        a = lerp(a, col('ece3cb'), ss(1.500, 1.508, q[:, 1])[:, None]); a = lerp(a, col('ece3cb'), (ss(.235, .25, np.abs(q[:, 0])) * ss(1.375, 1.365, q[:, 1]))[:, None]); a = lerp(a, col('a8323a'), (ss(.030, .024, np.abs(q[:, 1] - 1.075)) * ss(.262, .272, r))[:, None])
        drip = ss(.05, .35, fbm(q * V(1, .22, 1), 9, 4, 71)) * ss(1.5, .9, q[:, 1]); a = lerp(a, a * V(.50, .42, .34), (drip * .62)[:, None]); return finish_(a, chip, craze, fu, x, .34)
    def wood(q, n, x):
        chip, craze, fu = wear(q, n, x, 50)
        if x.get('height'): return -chip * .0016 - craze * .0012
        a = np.tile(col('c89b6c'), (len(q), 1)); shoe = ss(.215, .205, q[:, 1]) * ss(.5, .3, np.abs(q[:, 0])); a = lerp(a, col('7c1f26'), shoe[:, None]); sock = ss(.300, .292, q[:, 1]) * (1 - shoe) * ss(.5, .3, np.abs(q[:, 0])); a = lerp(a, col('e6dcc2'), sock[:, None]); hand = ss(.64, .56, q[:, 1]) * ss(.36, .40, np.abs(q[:, 0])); a = lerp(a, col('4a120e'), (hand * .75 * ss(-.5, .4, fbm(q, 14, 3, 9)))[:, None]); return finish_(a, chip, craze, fu, x, .30)
    def face(q, n, x):
        chip, craze, fu = wear(q, n, x, 60); hair = ss(.0, .01, H_(q)); g = np.sin(np.arctan2(q[:, 0], q[:, 2] - .05) * 46 + 2 * fu) * .5
        if x.get('height'): return -chip * .0016 - craze * .0012 + hair * g * .0022
        fur = lerp(col('5a3626'), col('7b4c33'), ss(-.5, .5, fu)[:, None]); skin = np.tile(col('e2b98c'), (len(q), 1)); m = np.maximum(ellm(q, (0, 1.850, -.24), (.262, .178, .24), .12), np.maximum(ellm(q, (-.125, 2.030, -.28), (.150, .158, .16), .12), ellm(q, (.125, 2.030, -.28), (.150, .158, .16), .12))); a = lerp(fur, skin, m[:, None])
        for s in (-1, 1): a = lerp(a, col('c8434a'), (ellm(q, (s * .232, 1.880, -.255), (.066, .062, .10), .35) * .80)[:, None]); a = lerp(a, col('0a0605'), ellm(q, (s * .124, 2.020, -.325), (.086, .092, .080), .10)[:, None]); lash = ellm(q, (s * .124, 2.118, -.315), (.098, .012, .09), .3); a = lerp(a, col('140c0a'), lash[:, None]); a = lerp(a, skin * .9, (ellm(q, (s * .392, 1.985, .005), (.05, .070, .062), .2) * .9)[:, None]); run = ellm(q * V(1, .35, 1), (s * .130, 1.900 * .35, -.335), (.022, .034, .09), .5); a = lerp(a, a * V(.20, .10, .09), (run * .85)[:, None])
        lips = ss(.034, .024, np.abs(q[:, 1] - (1.806 + 2.5 * q[:, 0] ** 2))) * ss(.165, .150, np.abs(q[:, 0])) * ss(-.24, -.27, q[:, 2]); a = lerp(a, col('9a1f2a'), (lips * .9)[:, None]); slit = ss(.013, .008, np.abs(q[:, 1] - (1.806 + 2.6 * q[:, 0] ** 2))) * ss(.172, .165, np.abs(q[:, 0])) * ss(-.24, -.27, q[:, 2]); a = lerp(a, col('080303'), slit[:, None]); a = lerp(a, lerp(col('1c110c'), col('3b2418'), ss(-.5, .5, g)[:, None]), hair[:, None]); return finish_(a, chip * (1 - .5 * hair), craze, fu, x, .24)
    def H_(q):      # inside the cap of hair, or in the fringe
        cap = (np.sqrt((((q - V(0, 2.120, .045)) / V(.382, .262, .334)) ** 2).sum(1)) < 1.035) & ~((np.abs(q[:, 0]) < .33) & (q[:, 1] < 2.105) & (q[:, 2] < -.10)) & (q[:, 1] > 1.93) & ~((np.abs(q[:, 0]) > .345) & (q[:, 1] < 2.10)); fr = np.zeros(len(q), bool)
        for i in range(15): a = -1.20 + i * .1714; c = V(math.sin(a) * .350, 2.150 + .045 * math.cos(a), .010 - math.cos(a) * .318); fr |= (np.sqrt((((q - c) @ roty(-a)) / V(.044, .072, .034)) ** 2).sum(1) < 1.0 + .08) if False else (np.linalg.norm(((q - c) @ roty(-a)) / V(.044, .072, .034), axis=1) < 1.08)
        return (cap | fr).astype('f8')
    def ribbon(q, n, x):
        chip, craze, fu = wear(q, n, x, 70)
        if x.get('height'): return -chip * .0016 - craze * .0012
        a = np.tile(col('b02631'), (len(q), 1)); st = ss(.5, .6, q[:, 1]) * 0; stand = ss(.13, .12, q[:, 1]); a = lerp(a, col('c9a24a'), stand[:, None]); ring = stand * ss(.030, .022, np.abs(np.hypot(q[:, 0], q[:, 2]) - .44)); a = lerp(a, col('5f1b20'), ring[:, None]); return finish_(a, chip, craze, fu, x, .36)
    def brass(q, n, x):
        fu = fbm(q, 22, 4, 81); pit = ss(.1, .5, fbm(q, 9, 4, 82))
        if x.get('height'): return -pit * .0012 + fu * .0004
        a = lerp(col('b98f45'), col('3f4a38'), pit[:, None]) * (1 + .25 * fu)[:, None]; a = a * (.35 + .65 * x['ao'] ** 1.2)[:, None]; return a, .32 + .45 * pit, .9 * (1 - pit), np.ones(len(q)), -pit * .0012 + fu * .0004
    parts = []
    for sc, st, n, sh, g, b in ((D, .0085, 11000, dress, 'body', 0), (W, .0062, 8600, wood, 'body', 0), (R, .0078, 3600, ribbon, 'body', 0), (H, .0075, 9000, face, 'head', 1), (K, .0062, 1900, brass, 'key', 2)):
        P, I = sc.mesh(st); P, I = simplify(P, I, n)
        if sc is R:      # the ribbon goes with the head, the stand does not
            up = P[I].mean(1)[:, 1] > 1
            for k, gg, bb in ((up, 'head', 1), (~up, 'body', 0)): p_, i_ = _compact2(P, I[k]); parts.append(Part(p_, i_, sh, sculpt=sc, group=gg, bones=[bb]))
            continue
        parts.append(Part(P, I, sh, sculpt=sc, group=g, bones=[b]))
    for s in (-1, 1): parts.append(eye_part((s * .124, 2.020, -.262), .070, 'e9b23a', .30, [1], 'eyes', white='efe6cf', isz=.66))
    build('mother', parts, B, dict(height=2.5), 2048, (1, .36, .12), tau=.01, ao=.14, scale=SC)
if __name__ == '__main__':
    import sdf; from fiends import Pictures; sdf.OUT, sdf.Encoder = os.path.join(ROOT, 'tools', 'unity'), Pictures      # only the Unity game has it
    mother()
