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
def ape():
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
    S.ell((0, -.077, -.044), (.052, .021, .050), .012, J).cone((-.060, -.062, .030), (-.020, -.086, -.060), .028, .020, .03, J).cone((.060, -.062, .030), (.020, -.086, -.060), .028, .020, .03, J).ell((0, -.082, -.074), (.030, .017, .020), .016, J)
    for s in (-1, 1):
        S.ell((s * .040, .010, -.048), (.0275, .0235, .024), .010, H, cut=True); S.ell((s * .017, -.018, -.107), (.0072, .0062, .009), .005, H, cut=True)
        S.path([(s * .112, .058, .058), (s * .136, .050, .068), (s * .141, .020, .072), (s * .126, -.010, .066), (s * .108, -.014, .055)], [.013, .012, .012, .012, .011], .012, bone=H); S.ell((s * .117, .022, .064), (.012, .030, .022), .014, H)
    for a, b in (((-.054, -.050, -.030), (-.024, -.0625, -.088)), ((-.024, -.0625, -.088), (.024, -.0625, -.088)), ((.024, -.0625, -.088), (.054, -.050, -.030))): S.cone(a, b, .0034, .0034, .004, H, cut=True)
    # body
    S.cone((0, -.055, .085), (0, -.170, .080), .088, .110, .05, N_)
    S.ell((0, -.245, .070), (.168, .120, .120), .06, C).ell((0, -.185, .130), (.135, .080, .070), .06, C)
    for s in (-1, 1): S.ell((s * .074, -.235, -.022), (.080, .060, .046), .035, C).cone((s * .060, -.140, .090), (s * .180, -.185, .072), .062, .072, .05, C).ell((s * .125, -.300, .085), (.052, .100, .075), .05, C)
    S.ell((0, -.395, .058), (.132, .115, .112), .06, Y).ell((0, -.370, .000), (.090, .085, .070), .05, Y).ell((0, -.480, .066), (.112, .060, .094), .05, Y)
    for s, n in ((-1, 'L'), (1, 'R')):
        t = bone('thigh' + n, 'belly', (s * .070, -.480, .050)); k = bone('shin' + n, 'thigh' + n, (s * .098, -.520, -.040))
        S.cone((s * .070, -.480, .050), (s * .098, -.520, -.040), .060, .046, .035, t).cone((s * .098, -.522, -.040), (s * .100, -.582, -.022), .042, .030, .025, k).ell((s * .102, -.594, -.050), (.032, .018, .050), .018, k)
        for q in range(4): S.cone((s * (.084 + q * .0125), -.597, -.088), (s * (.083 + q * .0135), -.600, -.104), .0095, .008, .006, k)
        S.cone((s * .078, -.594, -.040), (s * .058, -.598, -.062), .012, .0095, .008, k)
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
    for s in (-1, 1): d = V(s * .7071, -.7071, 0); sh = V(s * .19, -.19, .07); segs += [(sh, sh + d * .3, None), (sh + d * .32, sh + d * .62, None), ((s * .07, -.48, .05), (s * .10, -.52, -.04), None), ((s * .10, -.52, -.04), (s * .10, -.6, -.03), None), ((s * .07, -.03, 0), (s * .10, -.05, .06), (s * .3, -.5, .8))]
    def masks(q, n):
        skin = np.maximum.reduce([ellm(q, *m) for m in fur_mask_c]); s = np.sign(q[:, 0]); ax = np.abs(q[:, 0])
        sk = np.maximum(skin * ss(.012, -.02, q[:, 2]), ellm(np.c_[ax, q[:, 1:]], (.124, .020, .055), (.030, .050, .030), .2) * ss(.112, .122, ax))
        chest = np.maximum(ellm(np.c_[ax, q[:, 1:]], (.062, -.245, -.055), (.078, .062, .055), .3), ellm(q, (0, -.36, -.065), (.082, .095, .05), .4)) * ss(.05, -.25, n[:, 2]); sk = np.maximum(sk, chest)
        f = (q - np.c_[s * (.19 + .60 * .7071), np.full(len(q), -.19 - .60 * .7071), np.full(len(q), .07)]); fa = f[:, 0] * s * .7071 - f[:, 1] * .7071; pn = -(n[:, 0] * s + n[:, 1]) * .7071; arm = ax > .48
        palm = arm * np.maximum(ss(.012, .03, fa) * ss(-.15, .35, pn), ss(.070, .098, fa)); foot = ss(-.572, -.590, q[:, 1]) * (ax < .16) * np.maximum(ss(.1, -.4, n[:, 1]), ss(-.075, -.09, q[:, 2])); return np.clip(np.maximum.reduce([sk, palm, foot]), 0, 1), chest, palm
    def shade(q, n, x):
        sk, chest, palm = masks(q, n); D = segdir(q, segs); D = D - n * (D * n).sum(1, keepdims=True); D /= np.maximum(np.linalg.norm(D, axis=1, keepdims=True), 1e-6); D = D + .28 * np.stack([vnoise(q * 28 + i * 9, 40 + i) for i in range(3)], 1); D /= np.linalg.norm(D, axis=1, keepdims=True)
        lock = hairs(q, n, D, .024, .0062, 5, 11); hair = hairs(q, n, D, .015, .0017, 26, 77); fur_h = strands(q, D * 0 + V(0, 1, 0), 30, 3, 21, 2) * .003 + lock[:, 0] * .0032 + hair[:, 0] * .0011; w = worley(q * 260, 5); wr = np.minimum((w[:, 1] - w[:, 0]) * 2.2, 1); lines = np.abs(fbm(q * V(1, 2.2, 1), 85, 3, 8)); skin_h = wr * .0003 - ss(.10, 0, lines) * .0007 + fbm(q, 40, 3, 6) * .0008
        h = lerp(fur_h, skin_h, sk)
        if x.get('height'): return h
        tone = (.34 + .44 * lock[:, 0] + .42 * hair[:, 0]) * (.82 + .36 * (lock[:, 1] * .5 + hair[:, 1] * .5)) * (1 + .14 * fbm(q, 7, 3, 17)); back = ss(-.05, .12, q[:, 2]) * ss(-.10, -.30, q[:, 1]) * ss(-.45, -.33, q[:, 1]); tone = tone * (1 + .55 * back) * lerp(.72, 1.0, ss(-.62, -.10, q[:, 1])); fur = np.repeat(tone[:, None], 3, 1) * V(1.03, 1.0, .95)
        base = lerp(col('66504a'), col('96776a'), ss(-.5, .6, fbm(q, 22, 3, 12))[:, None]); base = lerp(base, col('a87a6c'), (ellm(q, (0, -.055, -.10), (.05, .02, .03), .6) * .6)[:, None]); base = lerp(base, col('a08478'), (palm * .6)[:, None]); base = base * (.62 + .42 * wr * .6 + .38 * ss(0, .15, lines))[:, None]
        nose = ellm(q, (0, -.018, -.098), (.034, .018, .018), .3); base = lerp(base, col('1f1815'), (nose * .6)[:, None]); m = ellm(q, (0, -.062, -.07), (.06, .006, .05), .5); base = lerp(base, col('2a1512'), (m * .8)[:, None]); hol = np.maximum(ellm(np.c_[np.abs(q[:, 0]), q[:, 1:]], (.017, -.018, -.104), (.0088, .0078, .012), .25), ss(.50, .28, x['ao'])); base = lerp(base, V(.004, .002, .002), (hol * .95)[:, None])
        nail = np.zeros(len(q))
        for a, e, r, p in hands: nail = np.maximum(nail, ss(r * .80, r * .62, np.linalg.norm((q - (e + (e - a) / np.linalg.norm(e - a) * .003 - p * r * .75)), axis=1)))
        base = lerp(base, col('2b2320'), nail[:, None]); a = lerp(fur, base, sk[:, None]); ro = lerp(.88 - .20 * hair[:, 0], .56 + .18 * (1 - wr) - .10 * nose, sk); ro = lerp(ro, .28, nail); ro = lerp(ro, 1.0, hol * sk); a *= (.45 + .55 * x['ao'])[:, None]; return a, ro, np.zeros(len(q)), 1 - sk, h * (1 - .9 * hol)
    def disp(P):
        n = S.grad(P); sk, _, _ = masks(P, n); D = segdir(P, segs); return (1 - sk) * (.004 + .006 * fbm(P * V(1, .5, 1), 30, 2, 21))
    P, I = S.mesh(.0042, disp); P, I = simplify(P, I, 13500); tri = P[I].mean(1); w = skin_from(S, tri, .01); hd = np.isin(w.argmax(1), [ID[k] for k in ('head', 'jaw')]) & (tri[:, 1] > -.12)
    T = S; wf = lambda q: skin_from(S, q, .011); parts = [Part(P, I[~hd], shade, sculpt=T, weights=wf), Part(P, I[hd], shade, sculpt=T, weights=wf, group='head', uvscale=1.7)]
    for i, p in enumerate(parts): p.P, p.I = _compact2(p.P, p.I)
    for s, n in ((-1, 'L'), (1, 'R')): c = (s * .040, .010, -.0325); parts += [eye_part(c, .0235, 'c07a22', .27, [ID['eye' + n]], 'head', isz=.60, white='efe6d2'), lid_part(c, .0262, [ID['lid' + n]], 'head', '7a5f55')]
    build('ape', parts, B, dict(hands=hb, eye=.0235), 2048, (1, .36, .12), ao=.05)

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
ALL = dict(ape=ape, lank=lank, hark=hark, bather=bather, idol=idol, shard=shard)
if __name__ == '__main__':
    for n in (sys.argv[1:] or ALL): t = time.time(); ALL[n](); print(f'  {n} {time.time() - t:.0f}s', flush=True)
