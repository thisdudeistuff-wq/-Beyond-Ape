"""Sculpt the ape avatar and the three residents of the Backrooms. usage: characters.py [ape lank hark bather idol shard]"""
import sys
from sdf import *

def strands(q, dirs, f, stretch, seed=0, oct=3):
    """Noise combed along a direction field."""
    c = q - dirs * (q * dirs).sum(1, keepdims=True) * (1 - 1 / stretch); return fbm(c, f, oct, seed, .55)
def segdir(q, segs):
    """Smoothly blended bone directions."""
    D = np.zeros_like(q); W_ = np.zeros(len(q)) + 1e-9
    for a, b, d in segs:
        a, b = V(*a), V(*b); ab = b - a; h = np.clip(((q - a) @ ab) / max(ab @ ab, 1e-9), 0, 1); r = np.linalg.norm(q - a - h[:, None] * ab, axis=1); w = 1 / (r + .02) ** 5; D += w[:, None] * (norm_(d if d is not None else ab)); W_ += w
    return D / np.maximum(np.linalg.norm(D, axis=1, keepdims=True), 1e-9)
def norm_(v): v = np.asarray(v, 'f8'); return v / max(np.linalg.norm(v), 1e-12)
def ellm(q, c, r, e=.25): return ss(1 + e, 1 - e, np.linalg.norm((q - V(*c)) / V(*r), axis=1))
def capm(q, a, b, r, e=.012):
    a, b = V(*a), V(*b); ab = b - a; h = np.clip(((q - a) @ ab) / max(ab @ ab, 1e-9), 0, 1); return ss(r + e, r - e, np.linalg.norm(q - a - h[:, None] * ab, axis=1))
def eye_part(c, r, iris, pupil, bones, group, fwd=(0, 0, -1), glow=0, white='d9cfb8', isz=.62, slit=False):
    P, I = uv_sphere(V(*c), r, 22, 16); f = norm_(fwd)
    def sh(q, n, x):
        d = (q - V(*c)) / r; t = d @ f; a = np.arccos(np.clip(t, -1, 1)); w = np.tile(col(white), (len(q), 1)); vein = ss(.35, .75, fbm(d, 6, 3, 5)) * ss(.5, 1.3, a); w = lerp(w, w * V(.85, .30, .22), (vein * .7)[:, None])
        ir = col(iris) * (0.55 + .9 * ss(-.4, .7, fbm(np.c_[np.arctan2(d[:, 1], d[:, 0]) * 6, a * 3, a * 0], 2, 2, 3)))[:, None]; m = ss(isz + .05, isz - .02, a); w = lerp(w, ir, m[:, None]); w = lerp(w, w * .25, (ss(isz - .12, isz, a) * ss(isz + .08, isz, a))[:, None])
        pm = ss(pupil + .04, pupil - .02, a); w = lerp(w, np.zeros(3) + .004, pm[:, None]); return w, np.full(len(q), .08), np.zeros(len(q)), np.zeros(len(q)), None
    return Part(P, I, sh, bones=bones, group=group, uvscale=2.2)
def lid_part(c, r, bone, group, colr, sgn=1):
    P, I = uv_sphere(V(*c), r, 20, 14); k = ((P[I].mean(1) - V(*c)) @ norm_((0, .62 * sgn, .78))) > .10 * r; I = I[k]; P, I = _compact2(P, I); O = P.copy(); inn = V(*c) + (P - V(*c)) * .90; n = len(P); I2 = np.concatenate([I, I[:, ::-1] + n]); P2 = np.concatenate([O, inn])
    e = {}
    for t in I:
        for a, b in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])): e[(a, b)] = 1
    rim = [(a, b) for a, b in e if (b, a) not in e]; I2 = np.concatenate([I2, np.array([x for a, b in rim for x in ((b, a, a + n), (b, a + n, b + n))])])
    def sh(q, n, x): h = fbm(q, 300, 3, 9) * .0006; h = h if x.get('height') is None else h; return (h if x.get('height') else (np.tile(col(colr), (len(q), 1)) * (1 + .25 * fbm(q, 90, 3, 2))[:, None], np.full(len(q), .5), np.zeros(len(q)), np.zeros(len(q)), h))
    return Part(P2, I2, sh, bones=bone, group=group, uvscale=1.6)
def _compact2(P, I): u, inv = np.unique(I, return_inverse=True); return P[u], inv.reshape(-1, 3)

# ================================================================================================ the player
def ape(shape=False, mouth=None):
    """shape: hand back the sculpt and its bones instead of building the model (torn.py cuts along them). mouth: a Mouth (talker.py) that sculpts the lower face with the jaw down, so that there is an inside."""
    B = [['chest', -1, (0, -.24, .06)], ['belly', 0, (0, -.38, .06)], ['neck', 0, (0, -.13, .075)], ['head', 2, (0, -.05, .07)], ['jaw', 3, (0, -.045, .045)], ['eyeL', 3, (-.040, .010, -.0325)], ['eyeR', 3, (.040, .010, -.0325)], ['lidL', 3, (-.040, .010, -.0325)], ['lidR', 3, (.040, .010, -.0325)]]
    ID = {b[0]: i for i, b in enumerate(B)}
    def bone(n, p, at): ID[n] = len(B); B.append([n, ID[p], tuple(float(x) for x in at)]); return ID[n]
    S = Sculpt(); H, J, C, Y, N_ = (ID[k] for k in ('head', 'jaw', 'chest', 'belly', 'neck'))
    # skull and face
    S.ell((0, .040, .062), (.108, .106, .116), 0, H).cone((0, .118, .045), (0, .105, .125), .050, .058, .05, H)
    S.path([(-.074, .030, -.012), (-.040, .044, -.046), (0, .038, -.054), (.040, .044, -.046), (.074, .030, -.012)], [.020, .024, .021, .024, .020], .022, bone=H)
    for s in (-1, 1): S.ell((s * .070, -.030, .012), (.050, .056, .056), .035, H)
    S.ell((0, -.040, -.050), (.060, .036, .050), .030, H).ell((0, -.030, -.082), (.046, .028, .030), .022, H)
    S.ell((0, -.010, -.066), (.022, .026, .022), .02, H)
    for s in (-1, 1): S.ell((s * .019, -.017, -.093), (.018, .014, .015), .012, H)
    if mouth: mouth.carve(S, H, J)
    else: S.ell((0, -.077, -.044), (.052, .021, .050), .012, J).cone((-.060, -.062, .030), (-.020, -.086, -.060), .028, .020, .03, J).cone((.060, -.062, .030), (.020, -.086, -.060), .028, .020, .03, J).ell((0, -.082, -.074), (.030, .017, .020), .016, J)
    for s in (-1, 1):
        S.ell((s * .040, .010, -.048), (.0275, .0235, .024), .010, H, cut=True); S.ell((s * .017, -.018, -.107), (.0072, .0062, .009), .005, H, cut=True)
        S.path([(s * .112, .058, .058), (s * .136, .050, .068), (s * .141, .020, .072), (s * .126, -.010, .066), (s * .108, -.014, .055)], [.013, .012, .012, .012, .011], .012, bone=H); S.ell((s * .117, .022, .064), (.012, .030, .022), .014, H)
    for a, b in () if mouth else (((-.054, -.050, -.030), (-.024, -.0625, -.088)), ((-.024, -.0625, -.088), (.024, -.0625, -.088)), ((.024, -.0625, -.088), (.054, -.050, -.030))): S.cone(a, b, .0034, .0034, .004, H, cut=True)
    # body
    S.cone((0, -.055, .085), (0, -.170, .080), .088, .110, .05, N_)
    S.ell((0, -.245, .070), (.168, .120, .120), .06, C).ell((0, -.185, .130), (.135, .080, .070), .06, C)
    for s in (-1, 1): S.ell((s * .074, -.235, -.022), (.080, .060, .046), .035, C).cone((s * .060, -.140, .090), (s * .180, -.185, .072), .062, .072, .05, C).ell((s * .125, -.300, .085), (.052, .100, .075), .05, C)
    S.ell((0, -.395, .058), (.132, .115, .112), .06, Y).ell((0, -.370, .000), (.090, .085, .070), .05, Y).ell((0, -.465, .062), (.102, .092, .088), .06, Y)      # no legs: the body ends in a rounded base
    # arms in an A-pose; hand built in its own frame (f along the fingers, t thumb side, p out of the palm)
    hb = {}; hands = []
    for s, n in ((-1, 'L'), (1, 'R')):
        d = V(s * .7071, -.7071, 0); sh, el, wr = V(s * .190, -.190, .070), V(s * .190, -.190, .070) + d * .30, V(s * .190, -.190, .070) + d * .60
        u = bone('up' + n, 'chest', sh); fo = bone('fore' + n, 'up' + n, el); h = bone('hand' + n, 'fore' + n, wr); f, t, p = d, V(0, 0, -1), V(-s * .7071, -.7071, 0); hb[n] = [f.round(5).tolist(), t.tolist(), p.round(5).tolist()]
        S.ell(sh + d * .02 + V(0, .008, 0), (.078, .078, .082), .05, u).cone(sh, el, .064, .046, .03, u).ell(sh + d * .15 - p * .010, (.052, .058, .052), .03, u)
        S.cone(el, el + d * .10, .050, .054, .025, fo).cone(el + d * .10, wr, .054, .034, .03, fo)
        X = lambda a, b, c: wr + f * a + t * b + p * c; Rm = np.stack([f, t, p], 1)
        S.ell(X(.046, 0, .001), (.056, .047, .022), .022, h, R=Rm).ell(X(.020, .024, .010), (.030, .022, .018), .016, h, R=Rm).ell(X(.026, -.026, .009), (.030, .018, .016), .016, h, R=Rm).cone(X(-.01, 0, 0), X(.03, 0, 0), .034, .030, .02, h)
        for j, (nm, by, ln, r) in enumerate((('index', .036, .080, .0140), ('middle', .012, .088, .0145), ('ring', -.012, .083, .0140), ('pinky', -.035, .066, .0125))):
            a, m, e = X(.088 - abs(by) * .12, by, .002), X(.088 + ln * .52, by * 1.12, .006), X(.088 + ln, by * 1.18, .016); b1 = bone(nm + '1' + n, 'hand' + n, a); b2 = bone(nm + '2' + n, nm + '1' + n, m)
            S.cone(X(.066, by * .92, 0), a, r, r * 1.02, .009, h).cone(a, m, r, r * .94, .005, b1).cone(m, e, r * .98, r * .84, .004, b2); hands.append((m, e, r, p)); S.ell(e - p * r * .55 + f * .002, (r * .62, r * .62, r * .30), .002, b2, mat=1, R=Rm)
        a, m, e = X(.022, .040, .010), X(.052, .070, .016), X(.080, .084, .021); b1 = bone('thumb1' + n, 'hand' + n, a); b2 = bone('thumb2' + n, 'thumb1' + n, m); S.cone(X(.010, .020, .006), a, .020, .019, .014, h).cone(a, m, .0175, .0155, .008, b1).cone(m, e, .0158, .0132, .004, b2); hands.append((m, e, .0145, p))
        hands[-1] = hands[-1]
    fur_mask_c = [((0, .004, -.050), (.074, .040, .050)), ((0, -.045, -.070), (.068, .052, .062))]
    segs = [((0, .15, .0), (0, .11, .16), None), ((0, .05, -.03), (0, .08, .12), (0, .5, 1)), ((0, 0, .08), (0, -.2, .09), None), ((0, -.2, .08), (0, -.5, .07), (0, -1, .12))]
    for s in (-1, 1): d = V(s * .7071, -.7071, 0); sh = V(s * .19, -.19, .07); segs += [(sh, sh + d * .3, None), (sh + d * .32, sh + d * .62, None), ((s * .07, -.03, 0), (s * .10, -.05, .06), (s * .3, -.5, .8))]
    def masks(q, n):
        skin = np.maximum.reduce([ellm(q, *m) for m in fur_mask_c]); s = np.sign(q[:, 0]); ax = np.abs(q[:, 0])
        sk = np.maximum(skin * ss(.012, -.02, q[:, 2]), ellm(np.c_[ax, q[:, 1:]], (.124, .020, .055), (.030, .050, .030), .2) * ss(.112, .122, ax))
        chest = np.maximum(ellm(np.c_[ax, q[:, 1:]], (.062, -.245, -.055), (.078, .062, .055), .3), ellm(q, (0, -.36, -.065), (.082, .095, .05), .4)) * ss(.05, -.25, n[:, 2]); sk = np.maximum(sk, chest)
        f = (q - np.c_[s * (.19 + .60 * .7071), np.full(len(q), -.19 - .60 * .7071), np.full(len(q), .07)]); fa = f[:, 0] * s * .7071 - f[:, 1] * .7071; pn = -(n[:, 0] * s + n[:, 1]) * .7071; arm = ax > .48
        palm = arm * np.maximum(ss(.012, .03, fa) * ss(-.15, .35, pn), ss(.070, .098, fa)); return np.clip(np.maximum(sk, palm), 0, 1), chest, palm
    def shade(q, n, x):
        if mouth: q0, q = q, mouth.shut(q); wet = mouth.inside(q0, q)
        sk, chest, palm = masks(q, n); sk = np.maximum(sk, wet) if mouth else sk; D = segdir(q, segs); D = D - n * (D * n).sum(1, keepdims=True); D /= np.maximum(np.linalg.norm(D, axis=1, keepdims=True), 1e-6); D = D + .28 * np.stack([vnoise(q * 28 + i * 9, 40 + i) for i in range(3)], 1); D /= np.linalg.norm(D, axis=1, keepdims=True)
        lock = hairs(q, n, D, .024, .0062, 5, 11); hair = hairs(q, n, D, .015, .0017, 26, 77); fur_h = strands(q, D * 0 + V(0, 1, 0), 30, 3, 21, 2) * .003 + lock[:, 0] * .0032 + hair[:, 0] * .0011; w = worley(q * 260, 5); wr = np.minimum((w[:, 1] - w[:, 0]) * 2.2, 1); lines = np.abs(fbm(q * V(1, 2.2, 1), 85, 3, 8)); skin_h = wr * .0003 - ss(.10, 0, lines) * .0007 + fbm(q, 40, 3, 6) * .0008
        h = lerp(fur_h, skin_h, sk)
        if x.get('height'): return h
        tone = (.34 + .44 * lock[:, 0] + .42 * hair[:, 0]) * (.82 + .36 * (lock[:, 1] * .5 + hair[:, 1] * .5)) * (1 + .14 * fbm(q, 7, 3, 17)); back = ss(-.05, .12, q[:, 2]) * ss(-.10, -.30, q[:, 1]) * ss(-.45, -.33, q[:, 1]); tone = tone * (1 + .55 * back) * lerp(.72, 1.0, ss(-.62, -.10, q[:, 1])); fur = np.repeat(tone[:, None], 3, 1) * V(1.03, 1.0, .95)
        base = lerp(col('66504a'), col('96776a'), ss(-.5, .6, fbm(q, 22, 3, 12))[:, None]); base = lerp(base, col('a87a6c'), (ellm(q, (0, -.055, -.10), (.05, .02, .03), .6) * .6)[:, None]); base = lerp(base, col('a08478'), (palm * .6)[:, None]); base = base * (.62 + .42 * wr * .6 + .38 * ss(0, .15, lines))[:, None]
        nose = ellm(q, (0, -.018, -.098), (.034, .018, .018), .3); base = lerp(base, col('1f1815'), (nose * .6)[:, None]); m = ellm(q, (0, -.062, -.07), (.06, .006, .05), .5); base = lerp(base, col('2a1512'), (m * .8)[:, None]); hol = np.maximum(ellm(np.c_[np.abs(q[:, 0]), q[:, 1:]], (.017, -.018, -.104), (.0088, .0078, .012), .25), ss(.50, .28, x['ao']) * (1 - wet if mouth else 1)); base = mouth.paint(base, q, wet) if mouth else base; base = lerp(base, V(.004, .002, .002), (hol * .95)[:, None])
        nail = np.zeros(len(q))
        for a, e, r, p in hands: nail = np.maximum(nail, ss(r * .80, r * .62, np.linalg.norm((q - (e + (e - a) / np.linalg.norm(e - a) * .003 - p * r * .75)), axis=1)))
        base = lerp(base, col('2b2320'), nail[:, None]); a = lerp(fur, base, sk[:, None]); ro = lerp(.88 - .20 * hair[:, 0], .56 + .18 * (1 - wr) - .10 * nose, sk); ro = lerp(ro, .28, nail); ro = lerp(ro, 1.0, hol * sk); ro = lerp(ro, .26, wet) if mouth else ro; a *= (.45 + .55 * x['ao'])[:, None]; return a, ro, np.zeros(len(q)), 1 - sk, h * (1 - .9 * hol)
    def disp(P):
        n = S.grad(P); sk, _, _ = masks(mouth.shut(P) if mouth else P, n); D = segdir(P, segs); return (1 - sk) * ((1 - mouth.inside(P, mouth.shut(P))) if mouth else 1) * (.004 + .006 * fbm(P * V(1, .5, 1), 30, 2, 21))
    if shape: return S, B, ID, disp
    P, I = S.mesh(.0042, disp); P, I = simplify(P, I, 14600 if mouth else 12800); tri = P[I].mean(1); w = skin_from(S, tri, .01); hd = np.isin(w.argmax(1), [ID[k] for k in ('head', 'jaw')]) & ((mouth.shut(tri) if mouth else tri)[:, 1] > -.12)
    T = S; wf = lambda q: mouth.weigh(q, skin_from(S, q, .011)) if mouth else skin_from(S, q, .011); parts = [Part(P, I[~hd], shade, sculpt=T, weights=wf), Part(P, I[hd], shade, sculpt=T, weights=wf, group='head', uvscale=1.7)]
    for i, p in enumerate(parts): p.P, p.I = _compact2(p.P, p.I)
    for s, n in ((-1, 'L'), (1, 'R')): c = (s * .040, .010, -.0325); parts += [eye_part(c, .0235, 'c07a22', .27, [ID['eye' + n]], 'head', isz=.60, white='efe6d2'), lid_part(c, .0262, [ID['lid' + n]], 'head', '7a5f55')]
    if mouth: parts += mouth.teeth()
    build('ape', parts, B, dict(hands=hb, eye=.0235), 2048, (1, .36, .12), ao=.05)

# ================================================================================================ what a player turns into
def paw(S, wr, f, t, p, hb, b, big=1.0, claw=.0, curl=0.0, nails=None, long=1.0):
    """An ape's hand in its own frame: f along the fingers, t to the thumb, p out of the palm. b(name) gives the bone of a joint, and is told where it is. long: stretches the fingers alone."""
    X = lambda a, b_, c: wr + (f * a + t * b_ + p * c) * big; Rm = np.stack([f, t, p], 1); k = big; out = []
    S.ell(X(.046, 0, .001), (.056 * k, .047 * k, .022 * k), .022, hb, R=Rm).ell(X(.020, .024, .010), (.030 * k, .022 * k, .018 * k), .016, hb, R=Rm).ell(X(.026, -.026, .009), (.030 * k, .018 * k, .016 * k), .016, hb, R=Rm).cone(X(-.01, 0, 0), X(.03, 0, 0), .034 * k, .030 * k, .02, hb)
    for nm, by, ln, r in (('index', .036, .084, .0140), ('middle', .012, .094, .0145), ('ring', -.012, .088, .0140), ('pinky', -.035, .070, .0125)):
        ln *= long; r *= k; a, m, e = X(.088 - abs(by) * .12, by, .002), X(.088 + ln * .52, by * 1.14, .006 + curl * .030), X(.088 + ln * (1 - curl * .25), by * 1.24, .016 + curl * .070); b1, b2 = b(nm + '1', a), b(nm + '2', m)
        S.cone(X(.066, by * .92, 0), a, r, r * 1.04, .009, hb).ell(a - p * r * .35, (r * 1.08,) * 3, .006, b1).cone(a, m, r * .98, r * .84, .005, b1).ell(m - p * r * .25, (r * 1.02,) * 3, .005, b2).cone(m, e, r * .90, r * .74, .004, b2); out.append((m, e, r, p, b2))
    a, m, e = X(.022, .040, .010), X(.022 + .030 * long, .040 + .032 * long, .016), X(.022 + .060 * long, .040 + .048 * long, .023); b1, b2 = b('thumb1', a), b('thumb2', m); S.cone(X(.010, .020, .006), a, .020 * k, .019 * k, .014, hb).cone(a, m, .0175 * k, .0150 * k, .008, b1).cone(m, e, .0155 * k, .0125 * k, .004, b2); out.append((m, e, .0145 * k, p, b2)); return out
def talon(S, m, e, r, p, bone, ln):
    d = norm_(e - m); S.path([e - d * r * .5 - p * r * .15, e + d * ln * .40 - p * ln * .10, e + d * ln * .78 + p * ln * .04, e + d * ln + p * ln * .30], [r * .74, r * .62, r * .36, r * .07], .002, bone=bone)
def meat(q, n, seed=0):
    """Torn muscle: strands, wet, with fat at the edges. Returns (colour, roughness, height)."""
    st = np.abs(fbm(q * V(1, .22, 1), 150, 3, seed + 31)); w = fbm(q, 60, 3, seed + 5); c = lerp(col('2a0606'), col('7a1712'), ss(-.35, .55, w + st * .8)[:, None]); c = lerp(c, col('a9564a'), (ss(.32, .55, st) * .6)[:, None]); return c, .26 + .20 * ss(-.2, .5, w), st * .0016 + w * .0006
def beast():
    """The same ape, gone wrong: the skeleton is the player's, so every pose works, but nothing else is as it was. Modelled at an ape's size and scaled up."""
    B = [['chest', -1, (0, -.24, .06)], ['belly', 0, (0, -.38, .06)], ['neck', 0, (0, -.13, .075)], ['head', 2, (0, -.05, .07)], ['jaw', 3, (0, -.038, .038)], ['eyeL', 3, (-.041, .013, -.047)], ['eyeR', 3, (.041, .013, -.047)], ['lidL', 3, (-.041, .013, -.047)], ['lidR', 3, (.041, .013, -.047)]]; ID = {b[0]: i for i, b in enumerate(B)}
    def bone(n, p, at): ID[n] = len(B); B.append([n, ID[p], tuple(float(x) for x in at)]); return ID[n]
    S, T, K = Sculpt(), Sculpt(), Sculpt(); H, J, C, Y, N_ = (ID[k] for k in ('head', 'jaw', 'chest', 'belly', 'neck')); rng = np.random.default_rng(12)
    # skull: long, low, ridged, the brow driven down over the eyes
    S.ell((0, .034, .074), (.098, .092, .124), 0, H).cone((0, .104, .010), (0, .112, .140), .030, .040, .045, H).cone((0, .010, .150), (0, -.090, .130), .080, .085, .05, H)
    for s in (-1, 1): S.path([(s * .092, .060, .004), (s * .070, .050, -.034), (s * .040, .036, -.062), (s * .012, .016, -.076)], [.014, .017, .0165, .015], .014, bone=H)
    for s in (-1, 1): S.cone((s * .086, .004, -.012), (s * .050, -.030, -.062), .024, .018, .022, H).ell((s * .074, -.022, .022), (.040, .056, .056), .035, H)
    S.ell((0, -.024, -.066), (.056, .034, .058), .026, H).ell((0, -.020, -.112), (.042, .027, .026), .018, H).cone((0, .012, -.072), (0, -.002, -.116), .017, .020, .014, H)
    for s in (-1, 1): S.path([(s * .010, .008, -.124), (s * .017, -.006, -.134), (s * .013, -.018, -.137)], [.0045, .0070, .0045], .004, bone=H, cut=True); S.path([(s * .022, -.026, -.130), (s * .044, -.032, -.100), (s * .058, -.028, -.060)], [.006, .007, .006], .008, bone=H)   # the lip curled back
    # jaw: far too big, split at the chin
    S.ell((0, -.092, -.062), (.050, .018, .056), .010, J).cone((-.070, -.052, .034), (-.034, -.100, -.080), .026, .020, .022, J).cone((.070, -.052, .034), (.034, -.100, -.080), .026, .020, .022, J)
    for s in (-1, 1): S.ell((s * .020, -.102, -.108), (.022, .018, .020), .010, J)
    S.path([(0, -.088, -.140), (0, -.118, -.112), (0, -.124, -.070)], [.005, .007, .005], .006, bone=J, cut=True)
    S.ell((0, -.060, -.078), (.040, .013, .066), .008, H, cut=True)     # the open mouth
    for s in (-1, 1):
        S.ell((s * .041, .013, -.062), (.0235, .0175, .026), .010, H, cut=True)
        S.ell((s * .122, .030, .080), (.030, .040, .014), .016, H); S.path([(s * .126, .052, .082), (s * .142, .078, .092), (s * .150, .104, .106)], [.013, .009, .003], .014, bone=H); S.ell((s * .128, .032, .068), (.017, .025, .010), .008, H, cut=True); S.ell((s * .156, .016, .080), (.012, .011, .03), .004, H, cut=True); S.ell((s * .150, .050, .080), (.007, .007, .03), .003, H, cut=True)     # ears torn into points
    # teeth
    for s in (-1, 1):
        T.path([(s * .026, -.038, -.116), (s * .031, -.066, -.128), (s * .029, -.102, -.126)], [.0080, .0064, .0009], .002, bone=H).path([(s * .040, -.092, -.092), (s * .049, -.064, -.102), (s * .052, -.034, -.102)], [.0078, .0060, .0009], .002, bone=J)
        for i, (x, z, l) in enumerate(((.009, -.128, .020), (.018, -.123, .016), (.038, -.096, .024), (.045, -.080, .021), (.050, -.064, .018), (.053, -.048, .014))): T.cone((s * x, -.038, z), (s * (x + rng.normal() * .001), -.038 - l, z - .003), .0050, .0009, .002, H)
        for i, (x, z, l) in enumerate(((.008, -.118, .016), (.018, -.114, .020), (.044, -.086, .020), (.050, -.070, .018), (.053, -.054, .014))): T.cone((s * x, -.092, z), (s * (x + rng.normal() * .001), -.092 + l, z - .003), .0050, .0009, .002, J)
    # body: a hump of muscle, then almost nothing
    S.cone((0, -.055, .100), (0, -.170, .095), .098, .124, .05, N_).ell((0, -.240, .080), (.176, .118, .118), .06, C).ell((0, -.140, .160), (.150, .098, .086), .06, C).ell((0, -.215, .175), (.110, .110, .070), .06, C)
    for s in (-1, 1): S.ell((s * .078, -.225, -.026), (.084, .054, .040), .03, C).cone((s * .060, -.130, .105), (s * .196, -.168, .080), .074, .090, .05, C).ell((s * .110, -.310, .090), (.046, .092, .070), .04, C)
    S.ell((0, -.385, .078), (.094, .110, .080), .05, Y).ell((0, -.455, .080), (.070, .070, .064), .05, Y)
    for i in range(6):      # ribs
        y = -.262 - i * .027; w = .118 - i * .0085; b = C if i < 4 else Y
        for s in (-1, 1): S.path([(s * .012, y + .026, .160), (s * w * .92, y + .014, .118), (s * w * 1.02, y - .010, .050), (s * w * .76, y - .024, -.010), (s * .044, y - .012, -.034), (s * .012, y + .008, -.036)], [.009, .0100, .0098, .0088, .0072, .006], .012, bone=b)
    S.cone((0, -.235, -.040), (0, -.372, -.026), .013, .009, .014, C)
    # no legs: it is torn off below the ribs, and what is left of the spine drags behind
    tail = [(0, -.455, .118), (0, -.510, .124), (.004, -.562, .118), (.002, -.612, .100), (-.004, -.655, .072)]; S.path(tail, [.026, .022, .018, .014, .008], .016, bone=Y)
    for i in range(11): t = i / 10 * 3.999; j = int(t); q = lerp(V(*tail[j]), V(*tail[j + 1]), t - j); z = 1 - i * .065; S.ell(q, (.024 * z, .010, .020 * z), .006, Y).cone(q, q + V(0, -.004, .036 * z), .008 * z, .003, .006, Y)
    for i in range(12): a = i / 12 * 6.283 + rng.normal() * .15; r = V(math.sin(a) * .066, -.470, .080 + math.cos(a) * .056); l = .022 + rng.random() ** 2 * .110; S.path([r, r + V(math.sin(a) * .006, -l * .5, math.cos(a) * .006), r + V(math.sin(a + .9) * .014, -l, math.cos(a + .9) * .014)], [.019, .008 + .004 * rng.random(), .0018], .016, bone=Y)
    # spines through the skin of the back. on(): where the body's surface is, looking in from outside
    def on(c, d):
        d = norm_(d); q = V(*c) + d * .45
        for _ in range(60): h = float(S.f(q[None])[0]); q = q - d * h * .8
        return q
    for i in range(11):
        u = i / 10; y = .070 - u * .500; q = on((0, y, .10), (0, .25 * (1 - u) - .1, 1)); l = .036 + .074 * math.sin((u * .80 + .12) * math.pi); b = H if y > .0 else N_ if y > -.10 else C if y > -.33 else Y; x = rng.normal() * .005; K.path([q - V(0, 0, .022), q + V(x * .5, l * .20, l * .42), q + V(x, l * .62, l * .86)], [.0175, .0115, .0010], .003, bone=b)
    for s in (-1, 1):
        for i in range(4): u = i / 3; q = on((s * (.075 + u * .120), -.150 - u * .020, .090), (s * .15, .55, .85)); l = .066 - u * .020; K.path([q - V(0, .012, .014), q + V(s * l * .25, l * .32, l * .30), q + V(s * l * .45, l * .80, l * .62)], [.0130, .0088, .0010], .003, bone=C)
    # arms: an ape's bones in too much muscle, and talons
    hb = {}; hands = []
    for s, n in ((-1, 'L'), (1, 'R')):
        d = V(s * .7071, -.7071, 0); sh, el, wr = V(s * .190, -.190, .070), V(s * .190, -.190, .070) + d * .30, V(s * .190, -.190, .070) + d * .60; u = bone('up' + n, 'chest', sh); fo = bone('fore' + n, 'up' + n, el); h = bone('hand' + n, 'fore' + n, wr); f, t, p = d, V(0, 0, -1), V(-s * .7071, -.7071, 0); hb[n] = [f.round(5).tolist(), t.tolist(), p.round(5).tolist()]
        S.ell(sh + d * .02 + V(0, .014, 0), (.094, .092, .094), .05, u).cone(sh, el, .066, .042, .03, u).ell(sh + d * .14 - p * .018, (.050, .072, .050), .03, u).ell(sh + d * .17 + p * .024, (.036, .066, .040), .025, u).ell(el - p * .012 + V(0, 0, .010), (.040, .040, .040), .02, fo)
        S.cone(el, el + d * .11, .046, .058, .025, fo).cone(el + d * .11, wr, .058, .036, .03, fo)
        for k_ in range(3): z = (k_ - 1) * .022; S.path([el + d * .04 + V(0, 0, z) - p * .034, el + d * .15 + V(0, 0, z * 1.15) - p * .046, wr + V(0, 0, z * .9) - p * .024], [.011, .013, .008], .010, bone=fo)      # cords
        K.path([el - p * .010, el - p * .052 + d * -.028, el - p * .078 + d * -.070], [.016, .011, .0012], .003, bone=fo)
        hands += [(m, e, r, q, b2, n) for m, e, r, q, b2 in paw(S, wr, f, t, p, h, lambda nm, at, n=n: bone(nm + n, (nm[:-1] + '1' + n) if nm.endswith('2') else 'hand' + n, at), 1.10)]
    for m, e, r, q, b2, n in hands: talon(K, m, e, r, q, b2, .058 if 'thumb' not in B[b2][0] else .046)
    # matted locks that break up the outline
    seg0 = [((0, .15, .0), (0, .11, .16), None), ((0, .05, -.03), (0, .08, .12), (0, .5, 1)), ((0, 0, .08), (0, -.2, .09), None), ((0, -.2, .08), (0, -.5, .07), (0, -1, .12))]
    def lock(q, d, l, r, b): d = norm_(d); S.path([q - d * .020, q + d * l * .45, q + d * l + V(0, -l * .22, 0)], [r, r * .62, .0012], .012, bone=b)
    tufts = []
    for i in range(64): a = ((i * .61803) % 1 - .5) * 3.5; y = -.060 - (i * .7548 % 1) * .300; o = V(math.sin(a), .10, math.cos(a)); q = on((0, y, .085), o); tufts.append((q, o * .42 + V(0, -.95, .10) + rng.normal(size=3) * .16, .040 + rng.random() * .040, .013 + rng.random() * .007, N_ if y > -.13 else C if y > -.33 else Y))
    for s in (-1, 1):
        d = V(s * .7071, -.7071, 0); sh = V(s * .19, -.19, .07)
        for i in range(34): a = (i * .61803 % 1) * 4.4 - .7; u = .00 + (i + .5) / 34 * .54; o = V(s * .7071 * math.cos(a), .7071 * math.cos(a), math.sin(a)); q = on(sh + d * u, o); tufts.append((q, o * .38 + d * .85 + V(0, -.40, .05) + rng.normal(size=3) * .14, .034 + rng.random() * .036, .011 + rng.random() * .005, ID['upL' if s < 0 else 'upR'] if u < .29 else ID['foreL' if s < 0 else 'foreR']))
        for i in range(11): u = i / 10; q = on((0, .055 - u * .130, .050 + .030 * (i % 2)), (s, .1, .30)); tufts.append((q, V(s * .50, -.80, .45) + rng.normal(size=3) * .12, .036 + rng.random() * .024, .012, H))
    for q in tufts: lock(*q)
    segs = list(seg0)
    for s in (-1, 1): d = V(s * .7071, -.7071, 0); sh = V(s * .19, -.19, .07); segs += [(sh, sh + d * .3, None), (sh + d * .32, sh + d * .62, None), ((s * .07, -.03, 0), (s * .10, -.05, .06), (s * .3, -.5, .8))]
    scars = [((-.092, .078, -.030), (-.030, -.020, -.120)), ((-.070, .090, -.036), (-.010, .000, -.128)), ((.020, -.170, -.080), (.120, -.300, -.060)), ((-.010, -.180, -.080), (.090, -.320, -.050)), ((-.040, -.190, -.080), (.060, -.335, -.045))]
    def masks(q, n):
        s = np.sign(q[:, 0]); ax = np.abs(q[:, 0]); sq = np.c_[ax, q[:, 1:]]; edge = .22 * fbm(q, 34, 3, 9)
        face = np.maximum.reduce([ellm(q, (0, .004, -.070), (.084, .050, .060)), ellm(q, (0, -.050, -.080), (.078, .064, .080))]) * ss(.030, -.010, q[:, 2]); ear = ellm(sq, (.140, .050, .092), (.034, .050, .050), .2) * ss(.116, .128, ax)
        front = ellm(sq, (.050, -.330, -.030), (.095, .135, .075), .3) * ss(.25, -.25, n[:, 2]); cord = np.max([ss(.040, .012, np.abs(q[:, 1] + .30 + .10 * k)) * 0 for k in range(1)], 0); tail_ = ss(-.470, -.500, q[:, 1]) * (ax < .20)
        f = (q - np.c_[s * (.19 + .60 * .7071), np.full(len(q), -.19 - .60 * .7071), np.full(len(q), .07)]); fa = f[:, 0] * s * .7071 - f[:, 1] * .7071; pn = -(n[:, 0] * s + n[:, 1]) * .7071; arm = ax > .44
        hand = arm * np.maximum(ss(-.10, .04, fa + edge * .3) * ss(-.55, .15, pn + .3 * ss(.0, .06, fa)), ss(.02, .06, fa)); sk = np.clip(np.maximum.reduce([face, ear, front, hand, tail_]) + edge * .0, 0, 1); sk = ss(.30, .62, sk + edge)
        cut = np.max([capm(q, a, b, .0042, .004) * ss(-.3, .35, fbm(q, 22, 2, 5) + .35) for a, b in scars], 0); wound = np.maximum.reduce([cut, ss(.30, .62, ellm(sq, (.105, -.365, .020), (.044, .070, .052), .35) + edge * 1.2), ss(-.462, -.480, q[:, 1] + edge * .05) * (ax < .20)])
        bone_ = ss(-.505, -.525, q[:, 1]) * (ax < .05) * ss(-.02, .03, q[:, 2] - .07); mouth = np.maximum(ellm(q, (0, -.062, -.070), (.050, .020, .062), .35), 0); return sk, np.clip(wound, 0, 1), np.clip(bone_, 0, 1), mouth, hand
    def shade(q, n, x):
        sk, wd, bn, mo_, hand = masks(q, n); D = segdir(q, segs); D = D - n * (D * n).sum(1, keepdims=True); D /= np.maximum(np.linalg.norm(D, axis=1, keepdims=True), 1e-6); D = D + .45 * np.stack([vnoise(q * 24 + i * 9, 40 + i) for i in range(3)], 1); D /= np.linalg.norm(D, axis=1, keepdims=True)
        lock_ = hairs(q, n, D, .030, .0085, 5, 11); hair = hairs(q, n, D, .018, .0021, 22, 77); fur_h = lock_[:, 0] * .0048 + hair[:, 0] * .0013; w = worley(q * 170, 5); wr = np.minimum((w[:, 1] - w[:, 0]) * 2.0, 1); lines = np.abs(fbm(q * V(1, 1.8, 1), 62, 3, 8)); vein = ss(.045, .010, np.abs(fbm(q, 26, 3, 19))) * ss(-.1, .4, fbm(q, 9, 2, 4)); skin_h = wr * .0005 - ss(.10, 0, lines) * .0014 + fbm(q, 38, 3, 6) * .0012 + vein * .0010
        mc, mr, mh = meat(q, n); h = lerp(lerp(fur_h, skin_h, sk), mh - .0018, wd)
        if x.get('height'): return h
        tone = (.26 + .46 * lock_[:, 0] + .44 * hair[:, 0]) * (.78 + .44 * (lock_[:, 1] * .5 + hair[:, 1] * .5)) * (1 + .20 * fbm(q, 7, 3, 17)); fur = np.repeat(tone[:, None], 3, 1) * V(1.02, 1.0, .97)
        base = lerp(col('2b2426'), col('5a4648'), ss(-.5, .6, fbm(q, 20, 3, 12))[:, None]); base = lerp(base, col('6b2a2a'), (vein * .55)[:, None]); base = lerp(base, col('7a6a62'), (ss(.35, .75, fbm(q, 11, 3, 27)) * .5)[:, None]) * (.55 + .30 * wr + .38 * ss(0, .15, lines))[:, None]
        base = lerp(base, col('4a0d0c'), (mo_ * .9)[:, None]); a = lerp(fur * .16, base, sk[:, None]); wf_ = np.clip((1 - sk) * (1 - wd) * (1 - bn), 0, 1); ro = lerp(.80 - .20 * hair[:, 0], .46 + .20 * (1 - wr), sk); ro = lerp(ro, .22, mo_)
        gore = np.clip(ss(.10, .55, fbm(q, 13, 4, 41) + 1.5 * ellm(q, (0, -.075, -.095), (.085, .070, .070), .8) + 1.0 * ellm(q, (0, -.215, -.050), (.110, .110, .080), .8) + .85 * ss(.30, .9, hand) - .55), 0, 1); a = lerp(a, a * .25 + col('4a0604') * .75, (gore * .85)[:, None]); ro = lerp(ro, .30, gore * .8)
        a = lerp(a, mc, wd[:, None]); ro = lerp(ro, mr, wd); bc = lerp(col('b7a688'), col('6d4a34'), ss(-.2, .5, fbm(q, 40, 3, 3))[:, None]); a = lerp(a, bc, (bn * .9)[:, None]); ro = lerp(ro, .55, bn); a = a / (1 - wf_ + wf_ * .16)[:, None]; a *= (.36 + .64 * x['ao'])[:, None]; return a, ro, np.zeros(len(q)), wf_, h
    def horn(dark, tip, blood):
        def sh(q, n, x):
            r = fbm(q * V(1, 1, 1), 120, 3, 7); g = ss(.0, .5, fbm(q, 46, 3, 8) + .25); h = r * .0004
            if x.get('height'): return h
            a = lerp(col(dark), col(tip), g[:, None]); b = ss(.1, .5, fbm(q, 30, 3, 14) + blood); a = lerp(a, col('4a0806'), (b * .8)[:, None]); return a * (.4 + .6 * x['ao'])[:, None], lerp(.34, .22, b), np.zeros(len(q)), np.zeros(len(q)), h
        return sh
    def disp(P): n = S.grad(P); sk = masks(P, n)[0]; return (1 - sk) * (.004 + .009 * fbm(P * V(1, .5, 1), 26, 2, 21)) + sk * .0022 * fbm(P, 40, 2, 3)
    def rag(q, w): m = (np.abs(q[:, 0]) < .16) & (q[:, 1] < -.44); w = w.copy(); w[m] = 0; w[m, Y] = 1; return w   # what hangs below the ribs swings with the belly, not with an arm that happens to be near
    P, I = S.mesh(.0042, disp); P, I = simplify(P, I, 15500); tri = P[I].mean(1); w = skin_from(S, tri, .01); hd = np.isin(w.argmax(1), [H, J]) & (tri[:, 1] > -.13) & (np.abs(tri[:, 0]) < .20); wf = lambda q: rag(q, skin_from(S, q, .011)); parts = [Part(P, I[~hd], shade, sculpt=S, weights=wf), Part(P, I[hd], shade, sculpt=S, weights=wf, group='head', uvscale=1.6)]
    for p in parts: p.P, p.I = _compact2(p.P, p.I)
    P, I = T.mesh(.0017); P, I = simplify(P, I, 1500); parts.append(Part(P, I, horn('8a7a58', 'd8cba4', -.05), sculpt=T, group='head', uvscale=1.6)); P, I = K.mesh(.0026); P, I = simplify(P, I, 2600); parts.append(Part(P, I, horn('1c1613', '75654e', -.15), sculpt=K))
    for s, n in ((-1, 'L'), (1, 'R')): c = (s * .041, .013, -.047); parts += [eye_part(c, .0180, 'ff5a1c', .16, [ID['eye' + n]], 'eyes', isz=.74, white='1a0503'), lid_part(c, .0204, [ID['lid' + n]], 'head', '2c2022')]
    build('beast', parts, B, dict(hands=hb, eye=.018), 2048, (1, .34, .11), ao=.055, scale=1.62)

# ================================================================================================ what is left of one
def remains():
    """An ape after a monster has finished, lying where it fell. The floor is y = 0. Fur keeps its owner's colour."""
    S, O = Sculpt(), Sculpt(); rng = np.random.default_rng(5); joint = lambda nm, at: 0
    # torso on its back, opened from the collar to the belly
    S.ell((0, .070, .020), (.165, .080, .165), .04, 0).ell((-.010, .055, .190), (.120, .060, .110), .05, 0).ell((.010, .050, .285), (.080, .046, .060), .05, 0).ell((0, .080, -.110), (.110, .066, .070), .05, 0)
    for s in (-1, 1): S.ell((s * .135, .070, -.085), (.075, .066, .080), .04, 0)
    S.ell((.005, .148, .045), (.092, .076, .165), .018, 0, cut=True)
    for i in range(7): S.path([(.03 * math.sin(i * 2.1), .078 + .012 * math.sin(i), -.07 + i * .040), (.055 * math.cos(i * 1.3), .092, -.05 + i * .038), (.060 * math.sin(i * 1.7 + 1), .080, -.03 + i * .040)], [.019, .023, .017], .008, bone=0, mat=1)
    for i in range(14): a = i / 14 * 6.283; r = V(.010 + math.sin(a) * .075, .040, .315 + max(0, math.cos(a)) * .030); S.path([r, r + V(math.sin(a) * .035, -.012, .045 + rng.random() * .05), r + V(math.sin(a) * .06, -.030, .085 + rng.random() * .07)], [.019, .012, .003], .012, bone=0)
    # one arm flung out, reaching
    sh, el, wr = V(-.150, .070, -.110), V(-.385, .056, -.235), V(-.500, .036, -.485); d = norm_(wr - el); S.cone(sh, el, .058, .044, .03, 0).cone(el, el + d * .09, .046, .050, .02, 0).cone(el + d * .09, wr, .050, .032, .02, 0); up = V(0, 1, 0); t = norm_(np.cross(up, d)); pw = [(*q, 0) for q in paw(S, wr, d, t, -up, 0, joint, 1, curl=.35)]
    # the other lies by itself
    a0, a1, wr2 = V(.330, .050, .100), V(.470, .048, .235), V(.700, .034, .200); d2 = norm_(wr2 - a1); S.cone(a0, a1, .046, .042, .02, 0).cone(a1, a1 + d2 * .09, .044, .048, .02, 0).cone(a1 + d2 * .09, wr2, .048, .031, .02, 0); t2 = norm_(np.cross(d2, up)); pw += [(*q, 1) for q in paw(S, wr2, d2, t2, up, 0, joint, 1, curl=1.0)]
    for i in range(7): a = i / 7 * 6.283; r = a0 + V(math.sin(a) * .020, math.cos(a) * .026, 0); S.path([r, r + V(-.040 - rng.random() * .035, math.cos(a) * .012 - .010, -.045 - rng.random() * .03)], [.015, .003], .010, bone=0)
    S.path([(.180, .070, -.070), (.225, .062, -.050), (.262, .044, -.030)], [.044, .028, .006], .02, bone=0)
    # head on its side, half of the face gone down to the skull
    hc = V(.045, .098, -.275); Rh = np.array([[.35, -.88, .32], [.90, .42, .11], [-.23, .25, .94]]); Rh = np.linalg.qr(Rh)[0]; Rh = Rh * np.sign(np.diag(Rh))[None]; X = lambda *v: hc + Rh @ V(*v)
    S.ell(X(0, .030, .030), (.100, .096, .106), .02, 0, R=Rh).path([X(-.074, .030, -.044), X(-.040, .044, -.078), X(0, .038, -.086), X(.040, .044, -.078), X(.074, .030, -.044)], [.019, .023, .020, .023, .019], .02, bone=0).ell(X(0, -.030, -.082), (.056, .034, .048), .03, 0, R=Rh).ell(X(0, -.022, -.112), (.042, .026, .028), .02, 0, R=Rh)
    S.cone(X(-.058, -.052, -.002), X(-.020, -.118, -.080), .026, .018, .02, 0).cone(X(.058, -.052, -.002), X(.020, -.118, -.080), .026, .018, .02, 0).ell(X(0, -.120, -.086), (.032, .017, .024), .016, 0, R=Rh).ell(X(0, -.078, -.070), (.036, .028, .052), .010, 0, cut=True, R=Rh).cone(hc + V(0, -.020, .060), (0, .070, -.120), .064, .080, .04, 0)
    for s in (-1, 1): S.ell(X(s * .040, .010, -.086), (.0255, .0215, .026), .008, 0, cut=True, R=Rh).ell(X(s * .016, -.012, -.140), (.0075, .0070, .010), .005, 0, cut=True, R=Rh).path([X(s * .100, .054, .030), X(s * .128, .046, .040), X(s * .130, .012, .042), X(s * .104, -.014, .030)], [.012, .011, .011, .010], .012, bone=0)
    # bones
    for i in range(7):
        z = -.095 + i * .046; w = .088 + .030 * math.sin((i + 1.2) / 8 * math.pi)
        for s in (-1, 1): k = .72 + .28 * rng.random(); lean = rng.normal() * .012; O.path([(s * .028, .060, z), (s * w, .080, z + lean), (s * w * 1.16, .140, z + lean * 2), (s * w * (1.0 - .18 * k), .140 + .068 * k, z + lean * 3 - .01), (s * w * (.80 - .34 * k), .150 + .084 * k, z + lean * 3 - .016)], [.0085, .0080, .0072, .0062, .0030], .004)
    for i in range(9): z = .235 + i * .030; q = V(.004 + .030 * math.sin(i * .5), .040 - i * .0015, z + .06); m = 1 - i * .06; O.ell(q, (.019 * m, .016 * m, .0115), .003).cone(q, q + V(0, .026 * m, .004), .006 * m, .003, .003)
    def longbone(a, b, r): a, b = V(*a), V(*b); d = norm_(b - a); s = norm_(np.cross(d, up)); O.cone(a, b, r, r, .004); [O.ell(e + s * k * r * .9, (r * 1.45,) * 3, .006) for e in (a, b) for k in (-1, 1)]
    longbone((-.300, .022, .150), (-.440, .020, .310), .0105); longbone((.270, .020, -.250), (.420, .021, -.330), .0095)
    for i in range(9): a = rng.random() * 6.283; r = .30 + rng.random() * .28; q = V(math.cos(a) * r, .008, math.sin(a) * r); O.cone(q, q + V(rng.normal() * .035, .004, rng.normal() * .035), .0070, .0030, .003)
    for i in range(11): t = i / 10 * 2 - 1; q = X(t * .040, -.050, -.112 + abs(t) ** 2 * .040); O.cone(q, q + Rh @ V(0, -.016, -.002), .0052, .0034, .002); q = X(t * .032, -.104, -.106 + abs(t) ** 2 * .036); O.cone(q, q + Rh @ V(0, .015, -.002), .0048, .0032, .002)
    side = lambda q: (q - hc) @ Rh
    def masks(q, n):
        e = .30 * fbm(q, 26, 4, 3) + .10 * fbm(q, 90, 2, 4); inn = ellm(q, (.005, .120, .045), (.098, .090, .172), .16); inn = ss(.35, .60, inn + e * .8); stump = np.maximum.reduce([ss(.315, .345, q[:, 2] + e * .08), ss(.055, .030, np.linalg.norm(q - a0 + V(.030, 0, .035), axis=1) + e * .05), ss(.200, .232, q[:, 0] + e * .06) * (q[:, 0] < .285) * (q[:, 2] < .02)])
        k = side(q); inh = np.linalg.norm((q - hc) / .17, axis=1) < 1.0; skull = inh * ss(.02, .30, (k[:, 0] * 9 - k[:, 2] * 3.0 + e * 1.7)) * (k[:, 2] < .06); face = inh * np.maximum(ellm(k, (0, .004, -.080), (.080, .046, .056)), ellm(k, (0, -.055, -.095), (.074, .070, .070))); sock = inh * np.maximum(ellm(np.c_[np.abs(k[:, 0]), k[:, 1:]], (.040, .010, -.078), (.026, .022, .026), .3), ellm(k, (0, -.078, -.066), (.038, .030, .054), .3))
        fw = np.zeros(len(q))
        for w_, d_ in ((wr, d), (wr2, d2)): g = q - w_; fa = g @ d_; near = np.linalg.norm(g - d_ * .09, axis=1) < .15; fw = np.maximum(fw, near * np.maximum(ss(.075, .105, fa), ss(.012, .03, fa) * ss(-.15, .35, n @ (V(0, -1, 0) if w_ is wr else V(0, 1, 0)))))
        return np.clip(np.maximum(face, fw), 0, 1), np.clip(np.maximum(inn, stump), 0, 1), np.clip(skull, 0, 1), np.clip(sock, 0, 1), fw
    def shade(q, n, x):
        sk, wd, bn, so, fw = masks(q, n); D = np.tile(V(.25, -.3, .85), (len(q), 1)) + .5 * np.stack([vnoise(q * 18 + i * 9, 40 + i) for i in range(3)], 1); D = D - n * (D * n).sum(1, keepdims=True); D /= np.maximum(np.linalg.norm(D, axis=1, keepdims=True), 1e-6); lk = hairs(q, n, D, .026, .0072, 5, 11); hr = hairs(q, n, D, .016, .0019, 22, 77); mc, mr, mh = meat(q, n, 3); w = worley(q * 230, 5); wr_ = np.minimum((w[:, 1] - w[:, 0]) * 2.2, 1)
        crack = ss(.05, .0, np.abs(fbm(q, 30, 3, 22))); h = lerp(lk[:, 0] * .0040 + hr[:, 0] * .0012, wr_ * .0004 + fbm(q, 40, 3, 6) * .0009, sk); h = lerp(h, mh - .002, wd); h = lerp(h, -.0035 - crack * .0008, bn)
        if x.get('height'): return h
        fur = np.repeat(((.28 + .44 * lk[:, 0] + .42 * hr[:, 0]) * (.8 + .4 * hr[:, 1]))[:, None], 3, 1) * V(1.02, 1, .96); base = lerp(col('5a4a46'), col('7c6a62'), ss(-.5, .6, fbm(q, 22, 3, 12))[:, None]) * (.65 + .35 * wr_)[:, None]; a = lerp(fur * .28, base, sk[:, None]); wf_ = np.clip((1 - sk) * (1 - wd) * (1 - bn), 0, 1); ro = lerp(.84 - .2 * hr[:, 0], .60, sk); gore = np.clip(ss(.05, .50, fbm(q, 9, 4, 41) + .9 * ss(.10, .0, q[:, 1]) + 1.1 * ellm(q, (0, .09, .03), (.21, .14, .30), .7) - .55), 0, 1)
        a = lerp(a, a * .22 + col('4c0504') * .78, (gore * .9)[:, None]); ro = lerp(ro, .24, gore * .85); a = lerp(a, mc, wd[:, None]); ro = lerp(ro, mr, wd); bc = lerp(col('b8a888'), col('5a1712'), np.clip(ss(-.22, .34, fbm(q, 17, 4, 3)) + crack * .5, 0, 1)[:, None]); a = lerp(a, bc, bn[:, None]); ro = lerp(ro, .50, bn); a = lerp(a, V(.010, .002, .002), (so * .95)[:, None]); nail = np.zeros(len(q))
        for m, e, r, p_, _, _ in pw: nail = np.maximum(nail, ss(r * .80, r * .62, np.linalg.norm(q - (e + norm_(e - m) * .003 - p_ * r * .75), axis=1)))
        a = lerp(a, col('2b2320'), nail[:, None]); a = a / (1 - wf_ + wf_ * .28)[:, None]; a *= (.34 + .66 * x['ao'])[:, None]; return a, ro, np.zeros(len(q)), wf_, h
    def ivory(q, n, x):
        h = fbm(q, 90, 3, 7) * .0005; g = ss(-.15, .45, fbm(q, 22, 4, 8) + .9 * ss(.13, .03, q[:, 1]))
        if x.get('height'): return h
        return lerp(col('d6c8a8'), col('5a100b'), (g * .85)[:, None]) * (.45 + .55 * x['ao'])[:, None], lerp(.48, .24, g), np.zeros(len(q)), np.zeros(len(q)), h
    P, I = S.mesh(.0046); P, I = simplify(P, I, 9000); parts = [Part(P, I, shade, sculpt=S, bones=[0], uvscale=1.0)]; P, I = O.mesh(.0030); P, I = simplify(P, I, 3600); parts.append(Part(P, I, ivory, sculpt=O, bones=[0], uvscale=1.0)); build('remains', parts, [['root', -1, (0, 0, 0)]], {}, 2048, (1, .34, .10), ao=.06)

# ================================================================================================ The Lank: Yellow Halls
def lank():
    B = []; ID = {}
    def bone(n, p, at): ID[n] = len(B); B.append([n, ID[p] if p else -1, tuple(float(x) for x in at)]); return ID[n]
    S = Sculpt(); hip = bone('hips', None, (0, 1.36, .02)); sp = bone('spine', 'hips', (0, 1.52, .03)); ch = bone('chest', 'spine', (0, 1.74, .05)); n1 = bone('neck1', 'chest', (0, 2.02, .02)); n2 = bone('neck2', 'neck1', (0, 2.18, -.07)); hd = bone('head', 'neck2', (0, 2.31, -.14)); jw = bone('jaw', 'head', (0, 2.30, -.15))
    S.ell((0, 1.37, .02), (.125, .085, .080), 0, hip)
    for s in (-1, 1): S.cone((s * .10, 1.45, .0), (s * .04, 1.31, -.03), .034, .028, .03, hip)
    S.cone((0, 1.42, .035), (0, 1.60, .055), .062, .070, .05, sp).ell((0, 1.56, .005), (.080, .11, .058), .05, sp)
    S.ell((0, 1.82, .045), (.150, .185, .098), .06, ch).cone((-.17, 1.985, .05), (.17, 1.985, .05), .034, .034, .05, ch)
    for i in range(7):   # ribs
        y = 1.70 + i * .037; w = .128 + .032 * math.sin((i + 1) / 8 * math.pi)
        for s in (-1, 1): S.path([(s * .015, y + .055, .145), (s * w * .86, y + .035, .105), (s * w * 1.05, y, .03), (s * w * .72, y - .030, -.052), (s * .035, y - .020 + i * .003, -.074)], [.010, .012, .0125, .0115, .008], .011, bone=ch)
    for i in range(13): t = i / 12; y = 1.38 + t * .68; z = .085 + .075 * math.sin(t * math.pi * .95); b = hip if y < 1.45 else sp if y < 1.66 else ch; S.ell((0, y, z), (.013, .014, .024), .014, b)
    for s in (-1, 1): S.path([(0.01 * s, 1.975, -.052), (s * .10, 2.005, -.035), (s * .185, 1.995, .03)], [.013, .012, .015], .012, bone=ch).ell((s * .10, 1.90, .125), (.07, .10, .022), .03, ch)
    S.cone((0, 1.98, .04), (0, 2.18, -.07), .050, .040, .04, n1).cone((0, 2.18, -.07), (0, 2.32, -.13), .040, .044, .03, n2)
    for s in (-1, 1): S.cone((s * .045, 2.00, .0), (s * .030, 2.29, -.125), .011, .010, .014, n2)
    S.path([(0, 2.02, .085), (0, 2.17, .0), (0, 2.29, -.075)], [.015, .014, .012], .014, bone=n2)
    # head: a long smooth skull, sunken pits, a mouth that hangs far too low
    S.ell((0, 2.415, -.150), (.082, .128, .108), .03, hd).ell((0, 2.35, -.185), (.062, .085, .072), .03, hd)
    for s in (-1, 1): S.cone((s * .060, 2.385, -.195), (s * .064, 2.33, -.150), .020, .017, .02, hd).cone((s * .066, 2.425, -.200), (s * .018, 2.415, -.244), .015, .015, .016, hd); S.ell((s * .033, 2.392, -.248), (.023, .030, .040), .012, hd, cut=True); S.ell((s * .009, 2.352, -.262), (.006, .013, .012), .006, hd, cut=True)
    S.path([(-.056, 2.315, -.165), (-.044, 2.20, -.205), (0, 2.155, -.222), (.044, 2.20, -.205), (.056, 2.315, -.165)], [.016, .015, .018, .015, .016], .022, bone=jw)
    S.ell((0, 2.235, -.165), (.040, .072, .034), .014, jw); S.ell((0, 2.262, -.215), (.036, .072, .058), .010, hd, cut=True)
    for s, n in ((-1, 'L'), (1, 'R')):
        th = bone('thigh' + n, 'hips', (s * .085, 1.34, .02)); sn = bone('shin' + n, 'thigh' + n, (s * .10, .70, -.02)); ft = bone('foot' + n, 'shin' + n, (s * .105, .075, .035))
        a, k, f = V(s * .085, 1.34, .02), V(s * .10, .70, -.02), V(s * .105, .075, .035); S.cone(a, k, .056, .030, .04, th).ell((a * .7 + k * .3) + V(0, 0, .012), (.050, .16, .052), .04, th).ell(k + V(0, 0, -.012), (.036, .045, .036), .02, sn).cone(k, f, .031, .021, .02, sn).ell(k * .75 + f * .25 + V(0, 0, .022), (.034, .12, .034), .03, sn)
        S.cone(f, V(s * .11, .030, -.10), .028, .022, .02, ft).ell(f + V(0, -.045, .025), (.024, .026, .032), .018, ft)
        for j in range(4): S.path([V(s * (.088 + j * .017), .026, -.09), V(s * (.080 + j * .023), .034, -.145), V(s * (.077 + j * .026), .012, -.195)], [.0125, .0105, .0075], .006, bone=ft)
        d = norm_((s * .62, -.785, 0)); sh = V(s * .195, 1.985, .045); el = sh + d * .64; wr = el + d * .66; u = bone('up' + n, 'chest', sh); fo = bone('fore' + n, 'up' + n, el); h = bone('hand' + n, 'fore' + n, wr); f, t = d, V(0, 0, -1); p = np.cross(t, f) * s; p = p if p[1] < 0 else -p; X = lambda a, b, c: wr + f * a + t * b + p * c; Rm = np.stack([f, t, p], 1)
        S.ell(sh, (.050, .050, .048), .035, u).cone(sh, el, .036, .024, .03, u).ell(sh + d * .22, (.040, .055, .040), .03, u).ell(el - p * .008, (.030, .032, .030), .016, fo).cone(el, wr, .029, .018, .02, fo).ell(el + d * .15, (.036, .060, .034), .03, fo)
        S.ell(X(.052, 0, 0), (.060, .042, .015), .016, h, R=Rm).cone(X(0, 0, 0), X(.03, 0, 0), .021, .02, .012, h)
        for j, (nm, by, ln) in enumerate((('index', .032, .25), ('middle', .011, .28), ('ring', -.011, .27), ('pinky', -.032, .22))):
            a, m, m2, e = X(.095, by, 0), X(.095 + ln * .42, by * 1.35, -.012), X(.095 + ln * .72, by * 1.6, .004), X(.095 + ln, by * 1.7, .040); b1 = bone(nm + '1' + n, 'hand' + n, a); b2 = bone(nm + '2' + n, nm + '1' + n, m)
            S.cone(X(.05, by * .8, -.006), a, .009, .0115, .006, h).cone(a, m, .0112, .0092, .004, b1).ell(m, (.0125, .0125, .0125), .005, b2).cone(m, m2, .0092, .0082, .003, b2).cone(m2, e, .0085, .0032, .003, b2)
        a, m, e = X(.02, .035, .006), X(.075, .085, .012), X(.150, .115, .035); b1 = bone('thumb1' + n, 'hand' + n, a); b2 = bone('thumb2' + n, 'thumb1' + n, m); S.cone(a, m, .0135, .0105, .012, b1).cone(m, e, .0105, .0034, .004, b2)
    wall = load(f'{CACHE}/tex_lank.png') if False else None
    def shade(q, n, x):
        w = worley(q * V(70, 45, 70), 5); cell = np.minimum((w[:, 1] - w[:, 0]) * 2, 1); fold = np.abs(fbm(q * V(1, .35, 1), 34, 4, 8)); ten = fbm(q * V(1, .16, 1), 55, 3, 3); big = fbm(q, 5, 4, 14); peel = ss(.06, .12, fbm(q, 6.5, 4, 31) + .1 * ss(1.4, 2.1, q[:, 1]) - .02); pe = ss(.06, .075, fbm(q, 6.5, 4, 31) + .1 * ss(1.4, 2.1, q[:, 1]) - .02) * ss(.13, .09, fbm(q, 6.5, 4, 31) + .1 * ss(1.4, 2.1, q[:, 1]) - .02)
        h = cell * .0007 - ss(.09, 0, fold) * .0022 + ten * .0020 - peel * .0022 + pe * .0014
        if x.get('height'): return h
        a = lerp(col('a08a58'), col('c7b27c'), ss(-.5, .6, big)[:, None]); stripe = ss(.55, .75, np.abs(np.sin(np.arctan2(q[:, 2] - .03, q[:, 0]) * 9 + big * .8))) * ss(.35, .75, np.abs(np.sin(q[:, 1] * 46 + 1.2 * np.abs(np.sin(np.arctan2(q[:, 2] - .03, q[:, 0]) * 9))))); a = lerp(a, col('7a6432'), (stripe * .40 * (1 - peel))[:, None])
        raw = lerp(col('5e2c22'), col('8a5440'), ss(-.4, .6, fbm(q, 40, 3, 9))[:, None]); a = lerp(a, raw, (peel * .85)[:, None]); a = lerp(a, col('3c2c18'), (ss(.12, 0, fold) * .55)[:, None]); ext = np.maximum(ss(.55, .0, q[:, 1]), ss(.52, 1.05, np.abs(q[:, 0]))); a = lerp(a, a * V(.40, .34, .30), (ext * .75)[:, None]); face = ellm(q, (0, 2.40, -.24), (.07, .075, .06), .6); a = lerp(a, a * V(.50, .40, .36), (face * .5)[:, None])
        for s in (-1, 1): a = lerp(a, col('050302'), ellm(q, (s * .033, 2.390, -.235), (.030, .036, .040), .35)[:, None])
        m = ellm(q, (0, 2.255, -.20), (.042, .084, .050), .3); a = lerp(a, col('1a0504'), m[:, None]); drip = ellm(q * V(1, .4, 1), (0, 2.18 * .4, -.23), (.035, .06, .05), .5); a = lerp(a, a * V(.35, .16, .12), (drip * .7)[:, None])
        a *= (.32 + .68 * x['ao'] ** 1.3)[:, None]; ro = np.clip(.62 - .20 * peel + .12 * cell - .25 * m - .12 * ss(-.2, .5, big), .22, 1); return a, ro, np.zeros(len(q)), 1 - peel * 0, h
    P, I = S.mesh(.0058); P, I = simplify(P, I, 26000); parts = [Part(P, I, shade, sculpt=S)]
    TS, TI = [], []; rng = np.random.default_rng(2)   # teeth: a ragged ring of needles
    for i in range(38):
        up = i < 18; a = (i / 17 if up else (i - 18) / 19) * 2 - 1; x = a * .033; base = V(x, 2.322 - .012 * a * a, -.236 + .03 * a * a) if up else V(x * .95, 2.185 + .05 * a * a, -.226 + .022 * a * a); ln = rng.uniform(.018, .036); tip = base + V(rng.uniform(-.004, .004), -ln if up else ln, rng.uniform(-.004, .003)); r = .0036; k = len(TS) and sum(map(len, TS)); ring = [base + V(math.cos(t) * r, 0, math.sin(t) * r) for t in np.arange(5) * 2 * math.pi / 5]; TS.append(ring + [tip]); TI += [((k + (j + 1) % 5, k + j, k + 5) if up else (k + j, k + (j + 1) % 5, k + 5), up) for j in range(5)]
    TP = np.concatenate([np.array(t) for t in TS]); tI = np.array([t for t, _ in TI]); tu = np.array([u for _, u in TI]); tsh = lambda q, n, x: (np.tile(col('b7a26c'), (len(q), 1)) * (.35 + .8 * ss(-.5, .6, fbm(q, 120, 3, 2)))[:, None], np.full(len(q), .32), np.zeros(len(q)), np.ones(len(q)), None)
    for u, b in ((True, hd), (False, jw)): p_, i_ = _compact2(TP, tI[tu == u]); parts.append(Part(p_, i_, tsh, bones=[b], uvscale=.9))
    for s in (-1, 1): parts.append(eye_part((s * .033, 2.392, -.214), .0085, 'fff2c8', .30, [hd], 'eyes', white='fff0c0', isz=1.4))
    build('lank', parts, B, dict(height=2.55, legs=[.655, .63], arms=[.64, .66]), 2048, (1, .36, .12), tau=.02, ao=.09)

# ================================================================================================ The Hark: Pipeworks
def hark():
    B = []; ID = {}
    def bone(n, p, at): ID[n] = len(B); B.append([n, ID[p] if p else -1, tuple(float(x) for x in at)]); return ID[n]
    S = Sculpt(); hip = bone('hips', None, (0, .86, .62)); sp = bone('spine', 'hips', (0, .98, .30)); ch = bone('chest', 'spine', (0, 1.06, -.10)); n1 = bone('neck1', 'chest', (0, 1.10, -.42)); n2 = bone('neck2', 'neck1', (0, 1.08, -.66)); hd = bone('head', 'neck2', (0, 1.04, -.88))
    S.ell((0, .87, .60), (.150, .150, .185), 0, hip).ell((0, .97, .28), (.150, .150, .260), .12, sp).ell((0, 1.02, -.12), (.235, .225, .300), .14, ch).ell((0, 1.20, -.05), (.150, .100, .240), .10, ch).ell((0, .84, .10), (.12, .08, .25), .08, sp)
    for i in range(6):
        z = -.28 + i * .085
        for s in (-1, 1): S.path([(s * .05, 1.24 - i * .014, z + .03), (s * .20, 1.12 - i * .012, z + .01), (s * .222, .98, z), (s * .13, .845 + i * .008, z - .03)], [.012, .016, .016, .010], .016, bone=ch)
    S.cone((0, 1.10, -.36), (0, 1.09, -.66), .120, .088, .10, n1).cone((0, 1.09, -.66), (0, 1.04, -.90), .088, .100, .06, n2)
    for i in range(12): t = i / 11; z = .70 - t * 1.40; y = .985 + .28 * math.sin(min(t * 1.35, 1.35) * 1.25) - .07 * max(t - .75, 0) * 4; b = hip if z > .5 else sp if z > .12 else ch if z > -.42 else n1; S.ell((0, y, z), (.018, .036, .026), .03, b)
    for k in range(9): a = k * .698; S.path([(math.cos(a) * .10, 1.09 + math.sin(a) * .10, -.50), (math.cos(a + .3) * .082, 1.075 + math.sin(a + .3) * .082, -.72), (math.cos(a + .4) * .09, 1.04 + math.sin(a + .4) * .09, -.88)], [.013, .011, .012], .014, bone=n2)
    # the ear: a throat of ridges with six petals around it
    S.ell((0, 1.04, -.93), (.125, .125, .080), .04, hd); hc = V(0, 1.04, -.96)
    S.ell(hc + V(0, 0, -.04), (.072, .072, .115), .02, hd, cut=True)
    for i in range(6):
        a = i * math.pi / 3 + .52; o = V(math.cos(a), math.sin(a), 0); b = bone(f'petal{i}', 'head', hc + o * .088 + V(0, 0, .0)); tn = V(-math.sin(a), math.cos(a), 0)
        for u, w_ in ((-1, .034), (0, .040), (1, .034)): S.path([hc + o * .085 + tn * u * .030, hc + o * .150 + tn * u * .062 + V(0, 0, -.075), hc + o * .205 + tn * u * .056 + V(0, 0, -.165), hc + o * .222 + tn * u * .016 + V(0, 0, -.245)], [.020, .019, .015, .008], .030, bone=b)
        for rr in range(5): t = rr / 4; c = hc + o * (.080 + .10 * t) + V(0, 0, -.02 - .16 * t) - o * .004; S.path([c - tn * (.034 + .026 * math.sin(t * 2.6)), c - o * .008, c + tn * (.034 + .026 * math.sin(t * 2.6))], .0062, .006, bone=b)
    for k in range(4): rr = .078 - k * .010; pts = [hc + V(math.cos(t) * rr, math.sin(t) * rr, .0 + k * .020) for t in np.linspace(0, 2 * math.pi, 13)]; S.path(pts, .0085, .006, bone=hd)
    for s, n in ((-1, 'L'), (1, 'R')):
        # forelimb: long, knuckle-walking
        sh, el, wr = V(s * .215, 1.06, -.20), V(s * .335, .62, -.05), V(s * .300, .115, -.28); u, fo, h = bone('up' + n, 'chest', sh), bone('fore' + n, 'up' + n, el), bone('hand' + n, 'fore' + n, wr)
        S.ell(sh, (.095, .125, .110), .07, u).cone(sh, el, .080, .052, .05, u).ell(el + V(0, .0, .015), (.055, .060, .060), .03, fo).cone(el, wr, .056, .036, .03, fo).ell(el * .7 + wr * .3, (.062, .13, .066), .05, fo).ell(wr + V(0, -.045, -.03), (.062, .042, .070), .03, h)
        for j in range(4): x0 = s * (.300 + (j - 1.5) * .032); S.path([(x0, .085, -.33), (x0 * 1.02, .060, -.405), (x0 * 1.03, .030, -.455), (x0 * 1.03, .012, -.520)], [.020, .0185, .014, .0045], .010, bone=h)
        S.path([(s * .245, .080, -.28), (s * .205, .045, -.33), (s * .190, .012, -.385)], [.018, .015, .0045], .012, bone=h)
        th, kn, an = V(s * .120, .84, .64), V(s * .215, .50, .42), V(s * .195, .15, .72); t, k, f = bone('thigh' + n, 'hips', th), bone('shin' + n, 'thigh' + n, kn), bone('foot' + n, 'shin' + n, an)
        S.ell(th, (.090, .125, .120), .06, t).cone(th, kn, .082, .046, .05, t).ell(kn, (.050, .055, .050), .025, k).cone(kn, an, .046, .030, .03, k).ell(kn * .7 + an * .3 + V(0, 0, .02), (.045, .10, .055), .04, k).cone(an, (s * .205, .045, .62), .034, .034, .025, f)
        for j in range(3): x0 = s * (.205 + (j - 1) * .036); S.path([(x0, .045, .60), (x0 * 1.03, .040, .52), (x0 * 1.04, .012, .445)], [.021, .017, .0045], .010, bone=f)
    pipes = [((.105, 1.16, .02), (.16, 1.40, .10), .034, ch), ((-.095, 1.20, -.12), (-.13, 1.47, -.02), .040, ch), ((.055, 1.08, .32), (.10, 1.27, .42), .028, sp), ((-.11, 1.05, .22), (-.19, 1.20, .33), .025, sp)]
    for a, b, r, bn in pipes: S.cone(a, V(*a) * .72 + V(*b) * .28, r * 1.7, r * 1.25, .05, bn)
    M = Sculpt()
    for a, b, r, bn in pipes:
        a, b = V(*a), V(*b); d = norm_(b - a); M.cone(a - d * .05, b, r, r, 0, bn).cone(b - d * .012, b + d * .004, r * 1.35, r * 1.35, .004, bn).cone(b - d * .07, b + d * .08, r * .72, r * .72, .002, bn, cut=True); M.cone(a + d * .05, a + d * .066, r * 1.22, r * 1.22, .004, bn)
    def shade(q, n, x):
        w = worley(q * 34, 5); plate = np.minimum((w[:, 1] - w[:, 0]) * 1.7, 1); w2 = worley(q * 130, 6); pore = np.minimum((w2[:, 1] - w2[:, 0]) * 2, 1); fold = np.abs(fbm(q * V(1, 1, .45), 17, 4, 8)); scab = ss(.05, .22, fbm(q, 7, 4, 31) + .22 * ss(.95, 1.25, q[:, 1]))
        inner = ss(-.05, -.20, q[:, 2] + .85) * ss(.25, -.15, (n * norm_rows(q - (hc + V(0, 0, .02)))).sum(1)) if True else 0; rad = np.linalg.norm(q[:, :2] - hc[:2], axis=1); inner = np.maximum(inner, ss(.085, .06, rad) * ss(-.88, -.92, q[:, 2]))
        h = lerp(pore * .0010 - ss(.10, 0, fold) * .0050, plate * .0058 + fbm(q, 90, 3, 3) * .0018, scab); h = lerp(h, fbm(q * V(1, 1, .3), 60, 3, 4) * .0022, inner)
        if x.get('height'): return h
        big = fbm(q, 4, 4, 14); a = lerp(col('4a3a34'), col('7b6253'), ss(-.5, .6, big)[:, None]); a = lerp(a, col('84492e'), (ss(.0, .45, fbm(q, 11, 3, 19)) * .55)[:, None]); a = lerp(a, lerp(col('3a1c10'), col('8c4a20'), plate[:, None]), (scab * .85)[:, None]); a = lerp(a, col('1c100c'), (ss(.12, 0, fold) * .6 * (1 - scab))[:, None]); ins = lerp(col('7a1f1c'), col('d08070'), ss(-.4, .6, fbm(q * V(1, 1, .4), 24, 4, 9))[:, None]); ins = lerp(ins, col('1a0404'), ss(.10, .03, rad)[:, None]); a = lerp(a, ins, inner[:, None]); feet = ss(.22, .0, q[:, 1]); a = lerp(a, a * .35, (feet * .8)[:, None])
        a *= (.32 + .68 * x['ao'] ** 1.2)[:, None]; ro = np.clip(lerp(.50 - .16 * ss(-.2, .5, big), .82, scab) + .08 * (1 - pore), .2, 1); ro = lerp(ro, .20, inner); return a, ro, np.zeros(len(q)), 1 - 0 * scab, h
    norm_rows = lambda v: v / np.maximum(np.linalg.norm(v, axis=1, keepdims=True), 1e-9)
    def metal(q, n, x):
        r = ss(-.12, .28, fbm(q, 22, 4, 3)); h = r * fbm(q, 160, 3, 4) * .0016
        if x.get('height'): return h
        a = lerp(col('8b8a84'), lerp(col('5a2a12'), col('a8562a'), ss(-.4, .5, fbm(q, 60, 3, 7))[:, None]), r[:, None]); return a * (.4 + .6 * x['ao'])[:, None], lerp(.34, .86, r), lerp(.95, .1, r), np.ones(len(q)), h
    P, I = S.mesh(.0068); P, I = simplify(P, I, 25000); Pm, Im = M.mesh(.004); Pm, Im = simplify(Pm, Im, 2200); build('hark', [Part(P, I, shade, sculpt=S), Part(Pm, Im, metal, sculpt=M)], B, dict(height=1.3, arms=[.47, .56], legs=[.42, .47], vents=[[*b, bn] for a, b, r, bn in pipes]), 2048, (1, .36, .12), tau=.028, ao=.10)

# ================================================================================================ The Bather: Drowned Baths
def bather():
    B = []; ID = {}
    def bone(n, p, at): ID[n] = len(B); B.append([n, ID[p] if p else -1, tuple(float(x) for x in at)]); return ID[n]
    hip = bone('hips', None, (0, 1.05, 0)); sp = bone('spine', 'hips', (0, 1.18, .0)); ch = bone('chest', 'spine', (0, 1.36, .01)); nk = bone('neck', 'chest', (0, 1.62, .015)); hd = bone('head', 'neck', (0, 1.72, .0)); fl = bone('faceL', 'head', (-.082, 1.80, -.010)); fr = bone('faceR', 'head', (.082, 1.80, -.010))
    # body wears a long pleated robe and an old-fashioned collar; all glazed ceramic
    Bd = Sculpt(); Bd.cone((0, 1.06, 0), (0, 1.22, .0), .130, .108, 0, sp).ell((0, 1.40, .005), (.150, .155, .100), .08, ch).cone((-.150, 1.525, .012), (.150, 1.525, .012), .046, .046, .06, ch).cone((0, 1.52, .015), (0, 1.70, .005), .052, .046, .04, nk).ell((0, 1.44, -.050), (.115, .075, .062), .05, ch).path([(-.150, 1.55, .03), (-.085, 1.50, -.075), (0, 1.425, -.112), (.085, 1.50, -.075), (.150, 1.55, .03)], .020, .016, bone=ch).path([(-.125, 1.555, .07), (0, 1.575, .085), (.125, 1.555, .07)], .020, .016, bone=ch)
    Bd.path([(-.12, 1.10, -.03), (0, 1.085, -.125), (.12, 1.10, -.03), (.115, 1.105, .06), (0, 1.11, .118), (-.115, 1.105, .06), (-.12, 1.10, -.03)], .020, .012, bone=hip).ell((.0, 1.085, -.138), (.034, .026, .018), .01, hip).cone((.0, 1.07, -.135), (-.05, .93, -.175), .016, .022, .012, hip).cone((0, 1.07, -.135), (.045, .90, -.180), .016, .022, .012, hip)
    n = 96; ys = np.linspace(1.10, .0, 44); P, I = [], []
    for j, y in enumerate(ys):   # pleated skirt as a swept profile, pooled on the floor
        t = (1.10 - y) / 1.10; r = .118 + .175 * t ** .82 + .07 * ss(.92, 1.0, t)
        for i in range(n): a = 2 * math.pi * i / n; f = (math.sin(a * 11 + 1.2 * math.sin(t * 3.1 + a)) * .5 + .5) ** 1.4 * .042 * ss(.03, .5, t) + math.sin(a * 5 + t * 2) * .012 * t; P.append(V(math.cos(a) * (r + f), max(y, .002) , math.sin(a) * (r * .92 + f)))
    for j in range(len(ys) - 1):
        for i in range(n): a, b, c, d = j * n + i, j * n + (i + 1) % n, (j + 1) * n + i, (j + 1) * n + (i + 1) % n; I += [(a, b, c), (b, d, c)]
    SkP, SkI = np.array(P), np.array(I)
    for s, nm in ((-1, 'L'), (1, 'R')):
        d = norm_((s * .60, -.80, 0)); sh = V(s * .172, 1.515, .015); el = sh + d * .285; wr = el + d * .265; u, fo, h = bone('up' + nm, 'chest', sh), bone('fore' + nm, 'up' + nm, el), bone('hand' + nm, 'fore' + nm, wr); f, t = d, V(0, 0, -1); p = V(-s * .80, -.60, 0); X = lambda a, b, c: wr + f * a + t * b + p * c; Rm = np.stack([f, t, p], 1)
        Bd.ell(sh + d * .02, (.062, .060, .060), .04, u).cone(sh, sh + d * .16, .056, .062, .03, u).cone(sh + d * .15, sh + d * .165, .068, .068, .008, u).cone(sh + d * .12, el, .036, .031, .008, u).ell(el, (.033, .033, .033), .012, fo).cone(el, wr, .034, .022, .015, fo).ell(X(.042, 0, 0), (.046, .036, .0145), .014, h, R=Rm)
        for nm2, by, ln in (('index', .026, .078), ('middle', .009, .086), ('ring', -.009, .080), ('pinky', -.026, .062)): a, m, e = X(.080, by, 0), X(.080 + ln * .5, by * 1.08, .003), X(.080 + ln, by * 1.10, .012); b1 = bone(nm2 + '1' + nm, 'hand' + nm, a); b2 = bone(nm2 + '2' + nm, nm2 + '1' + nm, m); Bd.cone(X(.05, by * .9, 0), a, .0095, .0095, .006, h).cone(a, m, .0092, .0082, .003, b1).cone(m, e, .0082, .0062, .002, b2)
        a, m, e = X(.014, .030, .004), X(.040, .054, .010), X(.070, .064, .014); b1 = bone('thumb1' + nm, 'hand' + nm, a); b2 = bone('thumb2' + nm, 'thumb1' + nm, m); Bd.cone(a, m, .0125, .010, .01, b1).cone(m, e, .010, .0075, .003, b2)
    # head core (dark, wet, wrong) hidden behind a serene two-piece mask; petal bathing cap
    Hd = Sculpt(); Hd.ell((0, 1.825, .022), (.076, .098, .086), 0, hd)
    for i in range(7): a = i * .9; Hd.path([(math.cos(a) * .040, 1.815 + math.sin(a) * .050, -.050), (math.cos(a + .8) * .022, 1.815 + math.sin(a + .8) * .028, -.066), (0, 1.815, -.050)], [.013, .010, .006], .010, bone=hd)
    Hd.ell((0, 1.825, -.085), (.030, .042, .05), .015, hd, cut=True)
    Cap = Sculpt(); Cap.ell((0, 1.868, .034), (.101, .104, .110), 0, hd)
    for row, (y, r, m) in enumerate(((1.862, .100, 12), (1.905, .086, 10), (1.945, .058, 7))):
        for i in range(m): a = 2 * math.pi * (i + row * .5) / m; Cap.ell((math.cos(a) * r, y, .034 + math.sin(a) * r * 1.06), (.026, .022, .016), .006, hd, R=np.stack([V(-math.sin(a), 0, math.cos(a)), V(0, 1, 0), V(math.cos(a), 0, math.sin(a))], 1))
    Cap.ell((0, 1.80, -.075), (.115, .108, .075), .008, hd, cut=True).ell((0, 1.72, .03), (.14, .085, .15), .01, hd, cut=True); Cap.path([(-.096, 1.80, .02), (-.075, 1.885, -.060), (0, 1.918, -.082), (.075, 1.885, -.060), (.096, 1.80, .02)], .010, .006, bone=hd)
    Mk = Sculpt(); Mk.ell((0, 1.815, -.010), (.084, .110, .090), 0, hd).ell((0, 1.735, -.052), (.040, .034, .040), .03, hd).ell((0, 1.80, -.098), (.0125, .034, .016), .014, hd).ell((0, 1.782, -.108), (.015, .010, .010), .008, hd)
    for s in (-1, 1): Mk.ell((s * .044, 1.775, -.066), (.030, .030, .028), .022, hd).ell((s * .033, 1.818, -.086), (.019, .012, .012), .005, hd).path([(s * .012, 1.845, -.094), (s * .034, 1.853, -.090), (s * .056, 1.842, -.072)], [.005, .0052, .004], .008, bone=hd); Mk.path([(s * .017, 1.812, -.0985), (s * .033, 1.808, -.099), (s * .049, 1.814, -.089)], .0016, .002, bone=hd, cut=True); Mk.ell((s * .0065, 1.777, -.119), (.003, .0028, .005), .002, hd, cut=True)
    Mk.ell((0, 1.7545, -.095), (.018, .0062, .010), .004, hd).ell((0, 1.7455, -.093), (.015, .0066, .011), .004, hd).path([(-.018, 1.7515, -.0985), (0, 1.7495, -.1075), (.018, 1.7515, -.0985)], .0012, .0018, bone=hd, cut=True)
    Mk.ell((0, 1.815, .012), (.0765, .103, .0935), .004, hd, cut=True).box((0, 1.80, .10), (.2, .2, .095), .002, .003, hd, cut=True)
    def ceramic(dark=0, streak=1, tint='e9e7e0', gilt=None):
        def sh(q, n, x):
            w = worley(q * 17 + 1.7 * np.stack([vnoise(q * 30 + i * 5, i) for i in range(3)], 1) * .25, 5); cr = ss(.050, .012, w[:, 1] - w[:, 0]) * ss(-.25, .1, fbm(q, 3.5, 3, 41)); w2 = worley(q * 90, 8); fine = ss(.05, .01, w2[:, 1] - w2[:, 0]) * ss(.05, .4, fbm(q, 6, 3, 44)); h = -cr * .0022 - fine * .0002 + fbm(q, 9, 2, 2) * .0008
            if x.get('height'): return h
            a = np.tile(col(tint), (len(q), 1)) * (.93 + .1 * fbm(q, 5, 3, 1))[:, None]; g = ss(.0, .5, fbm(q * V(1, .22, 1), 9, 4, 12) + .30 * ss(.7, 0, q[:, 1]) + .5 * (1 - x['ao'])); a = lerp(a, a * V(.36, .46, .42), (g * .78)[:, None]); a = lerp(a, col('0b0e0d'), (np.maximum(cr, fine * .5) * .95)[:, None]); ro = .10 + .45 * g + .3 * cr
            if streak:
                for s in (-1, 1): m = ss(.0085, .003, np.abs(q[:, 0] - s * .034 + .004 * np.sin(q[:, 1] * 90) - s * .10 * np.maximum(1.80 - q[:, 1], 0) * .4)) * ss(1.815, 1.805, q[:, 1]) * ss(1.62, 1.74, q[:, 1]) * ss(-.03, -.05, q[:, 2]); a = lerp(a, col('060707'), (m * .95)[:, None]); ro = lerp(ro, .05, m)
            a *= (.45 + .55 * x['ao'])[:, None]; return a, np.clip(ro, .06, 1), np.zeros(len(q)), np.ones(len(q)), h
        return sh
    def flesh(q, n, x):
        h = fbm(q, 60, 3, 3) * .003
        if x.get('height'): return h
        return lerp(col('0a0606'), col('3a1412'), ss(-.3, .6, fbm(q, 30, 3, 9))[:, None]) * (.3 + .7 * x['ao'])[:, None], np.full(len(q), .12), np.zeros(len(q)), np.ones(len(q)), h
    g = ceramic(); P, I = Bd.mesh(.0048); P, I = simplify(P, I, 13000); parts = [Part(P, I, g, sculpt=Bd), Part(SkP, SkI, ceramic(streak=0), weights=lambda q: np.c_[ss(0, .5, 1.02 - q[:, 1]) * 0 + 1])]
    P, I = Hd.mesh(.0034); P, I = simplify(P, I, 1800); parts.append(Part(P, I, flesh, sculpt=Hd)); P, I = Cap.mesh(.0032); P, I = simplify(P, I, 4200); parts.append(Part(P, I, ceramic(streak=0, tint='7fa7a4'), sculpt=Cap)); P, I = Mk.mesh(.0021); P, I = simplify(P, I, 6500); c = P[I].mean(1); zig = .006 * np.sign(np.sin(c[:, 1] * 260)) * (np.abs(np.sin(c[:, 1] * 130)) > .3)
    for sd, b in ((c[:, 0] < zig, fl), (c[:, 0] >= zig, fr)): p_, i_ = _compact2(P, I[sd]); parts.append(Part(p_, i_, g, sculpt=Mk, bones=[b], uvscale=2.4))
    for s in (-1, 1): parts.append(eye_part((s * .030, 1.835, -.058), .013, 'f4fbff', .22, [hd], 'eyes', white='dfeaf0', isz=.7))
    build('bather', parts, B, dict(height=1.95, arms=[.285, .265]), 2048, (1, .36, .13), tau=.012, ao=.07)

# ================================================================================================ relics
def idol():
    S = Sculpt(); S.ell((0, .035, 0), (.052, .035, .052), 0).ell((0, .105, .004), (.046, .060, .040), .03).ell((0, .205, 0), (.044, .046, .044), .02).ell((0, .190, -.034), (.028, .022, .020), .012)
    for s in (-1, 1): S.ell((s * .044, .205, .004), (.010, .018, .015), .008).ell((s * .017, .216, -.036), (.009, .008, .010), .004, cut=True).path([(s * .046, .145, .0), (s * .058, .100, -.020), (s * .020, .085, -.046)], [.016, .014, .013], .010).path([(s * .030, .050, -.010), (s * .056, .062, -.040), (s * .034, .020, -.058)], [.022, .018, .014], .012)
    S.path([(-.018, .182, -.052), (0, .179, -.056), (.018, .182, -.052)], .002, .002, cut=True).cone((0, .092, -.050), (0, .092, -.058), .017, .015, .004)
    def sh(q, n, x):
        r = ss(-.1, .35, fbm(q, 28, 4, 3) + .4 * (1 - x['ao'])); h = fbm(q, 130, 3, 5) * .0008 * r
        if x.get('height'): return h
        a = lerp(col('d8a441'), col('2f7a6c'), (r * .85)[:, None]); return a * (.35 + .65 * x['ao'])[:, None], lerp(.24, .70, r), lerp(1, .15, r), np.ones(len(q)), h
    P, I = S.mesh(.0022); P, I = simplify(P, I, 5000); build('idol', [Part(P, I, sh, sculpt=S)], [['root', -1, (0, 0, 0)]], {}, 512, (1, .3), ao=.02)
def shard():
    S = Sculpt(); pts = [(-.045, .030, 0), (-.030, .008, 0), (0, -.002, 0), (.030, .008, 0), (.047, .032, 0)]; S.path(pts, [.007, .0155, .0175, .0150, .006], .012).cone(pts[-1], (.052, .044, 0), .0045, .0045, .003)
    def sh(q, n, x):
        w = worley(q * 60, 3); f = np.minimum((w[:, 1] - w[:, 0]) * 3, 1); h = -f * .0012
        if x.get('height'): return h
        return lerp(col('ff9d1e'), col('ffd76a'), f[:, None]), np.full(len(q), .10), np.full(len(q), .35), np.ones(len(q)), h
    P, I = S.mesh(.0014); P, I = simplify(P, I, 1400); build('shard', [Part(P, I, sh, sculpt=S)], [['root', -1, (0, 0, 0)]], {}, 256, (1, .3), ao=.01)
ALL = dict(ape=ape, beast=beast, remains=remains, lank=lank, hark=hark, bather=bather, idol=idol, shard=shard)
if __name__ == '__main__':
    for n in (sys.argv[1:] or ALL): t = time.time(); ALL[n](); print(f'  {n} {time.time() - t:.0f}s', flush=True)
