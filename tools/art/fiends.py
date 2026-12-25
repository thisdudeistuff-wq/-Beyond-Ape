"""The other thing a player can turn into: the Skulk. It has the ape's joints, so every pose and every takedown works on it, but the proportions,
the skin and the face are its own, and its right arm ends in a blade. usage: fiends.py [skulk]"""
from characters import *
from characters import _compact2

def joints(eye, chest=(0, -.24, .06), belly=(0, -.38, .06), jaw=(0, -.038, .038)):
    B = [['chest', -1, chest], ['belly', 0, belly], ['neck', 0, (0, -.13, .075)], ['head', 2, (0, -.05, .07)], ['jaw', 3, jaw]] + [[k + n, 3, (s * eye[0], eye[1], eye[2])] for k in ('eye', 'lid') for s, n in ((-1, 'L'), (1, 'R'))]
    ID = {b[0]: i for i, b in enumerate(B)}
    def bone(n, p, at): ID[n] = len(B); B.append([n, ID[p], tuple(float(x) for x in at)]); return ID[n]
    return B, ID, bone
def limbs(S, bone, shoulder, up, fore, draw, big, long=1.0, stump=None):
    """Both arms in the A-pose every ape is modelled in. draw(side, along, palm, shoulder, elbow, wrist, bones) adds the flesh. stump(wrist, along, thumb, palm, bone) makes something else of the right hand; its fingers are still there as bones, so that every pose works."""
    hb, tips = {}, []
    for s, n in ((-1, 'L'), (1, 'R')):
        d = V(s * .7071, -.7071, 0); sh = V(s * shoulder[0], shoulder[1], shoulder[2]); el = sh + d * up; wr = el + d * fore; f, t, p = d, V(0, 0, -1), V(-s * .7071, -.7071, 0); hb[n] = [f.round(5).tolist(), t.tolist(), p.round(5).tolist()]
        b = [bone('up' + n, 'chest', sh), bone('fore' + n, 'up' + n, el), bone('hand' + n, 'fore' + n, wr)]; draw(s, d, p, sh, el, wr, b)
        own = stump is not None and s > 0; got = paw(Sculpt() if own else S, wr, f, t, p, b[2], lambda nm, at, n=n: bone(nm + n, (nm[:-1] + '1' + n) if nm.endswith('2') else 'hand' + n, at), big, long=long)
        if own: stump(wr, f, t, p, b[2])
        else: tips += [(m, e, r, q, b2, n) for m, e, r, q, b2 in got]
    return hb, tips
def onto(S):
    def on(c, d):
        """Where the body's surface is, looking in from outside."""
        d = norm_(d); q = V(*c) + d * .55
        for _ in range(70): q = q - d * float(S.f(q[None])[0]) * .8
        return q
    return on
def split(S, disp, st, tris, shade, wf, headish, y=-.13, wide=.20):
    """The skin as a body and a head: a player's own head is not drawn for them."""
    P, I = S.mesh(st, disp); P, I = simplify(P, I, tris); tri = P[I].mean(1); w = skin_from(S, tri, .01); hd = np.isin(w.argmax(1), headish) & (tri[:, 1] > y) & (np.abs(tri[:, 0]) < wide); r = [Part(P, I[~hd], shade, sculpt=S, weights=wf), Part(P, I[hd], shade, sculpt=S, weights=wf, group='head', uvscale=1.6)]
    for p in r: p.P, p.I = _compact2(p.P, p.I)
    return r
def extra(S, st, tris, shade, **k): P, I = S.mesh(st); P, I = simplify(P, I, tris); return Part(P, I, shade, sculpt=S, **k)
def horn(dark, tip, blood, grain=120, rough=(.34, .22), soft=0, tips=None):
    """soft: 0 is blotched, 1 is an even wash. tips(q): how close to the point, if it should darken towards it."""
    def sh(q, n, x):
        r = fbm(q, grain, 3, 7); g = lerp(ss(.0, .5, fbm(q, 46, 3, 8) + .25), .45 + .45 * fbm(q * V(1, .5, 1), 38, 4, 8), soft); g = g if tips is None else np.clip(g * (1 - .85 * tips(q)), 0, 1); h = r * .0004
        if x.get('height'): return h
        a = lerp(col(dark), col(tip), g[:, None]); b = ss(.1, .5, fbm(q, 30, 3, 14) + blood); a = lerp(a, col('4a0806'), (b * .8)[:, None]); return a * (.4 + .6 * x['ao'])[:, None], lerp(rough[0], rough[1], b), np.zeros(len(q)), np.zeros(len(q)), h
    return sh
def combed(D, n): D = D - n * (D * n).sum(1, keepdims=True); return D / np.maximum(np.linalg.norm(D, axis=1, keepdims=True), 1e-6)
def armlike(q, shoulder, length):
    """How far along an arm, measured from the wrist, and which way out of the palm."""
    s = np.sign(q[:, 0]); w = shoulder + V(.7071, -.7071, 0) * length; f = q - np.c_[s * w[0], np.full(len(q), w[1]), np.full(len(q), w[2])]; return f[:, 0] * s * .7071 - f[:, 1] * .7071
def palmward(q, n): return -(n[:, 0] * np.sign(q[:, 0]) + n[:, 1]) * .7071

# ================================================================================================ the thin one
def skulk():
    """Starved, hairless, nearly silent. Its arms are a third too long, and what should be its hips is a wet tail of skin."""
    B, ID, bone = joints((.0335, .008, -.030), chest=(0, -.26, .07), belly=(0, -.40, .075), jaw=(0, -.024, .040)); S, T, K, L = Sculpt(), Sculpt(), Sculpt(), Sculpt(); H, J, C, Y, N_ = (ID[k] for k in ('head', 'jaw', 'chest', 'belly', 'neck')); rng = np.random.default_rng(31)
    # a skull with the skin shrunk onto it
    S.ell((0, .046, .070), (.074, .090, .108), 0, H).cone((0, .084, .070), (0, .070, .170), .056, .036, .05, H).ell((0, .066, .006), (.056, .056, .048), .03, H)
    for s in (-1, 1):
        S.path([(s * .066, .040, .000), (s * .040, .044, -.038), (s * .012, .030, -.054)], [.0095, .0105, .0095], .016, bone=H).path([(s * .072, .006, .034), (s * .062, -.018, -.008), (s * .030, -.028, -.044)], [.010, .0125, .010], .014, bone=H)
        S.ell((s * .080, .010, .064), (.010, .021, .014), .010, H).ell((s * .087, .010, .060), (.006, .011, .008), .004, H, cut=True)      # ears worn down to nothing
    S.ell((0, -.014, -.034), (.036, .034, .036), .020, H).cone((0, .026, -.050), (0, .008, -.064), .0070, .0065, .014, H)
    for s in (-1, 1): S.path([(s * .0050, .002, -.066), (s * .0100, -.010, -.074), (s * .0070, -.018, -.074)], [.0040, .0062, .0036], .003, bone=H, cut=True)      # where a nose was
    # a jaw that has come loose and never closed again, with the cheeks stretched down to it
    S.path([(-.058, -.030, .036), (-.050, -.092, .010), (-.030, -.134, -.030), (0, -.146, -.044), (.030, -.134, -.030), (.050, -.092, .010), (.058, -.030, .036)], [.013, .0115, .0115, .0125, .0115, .0115, .013], .012, bone=J)
    for s in (-1, 1): S.path([(s * .046, -.024, -.006), (s * .048, -.066, -.004), (s * .046, -.108, -.004)], [.0125, .0095, .0110], .012, bone=J).ell((s * .046, -.070, .024), (.012, .048, .026), .014, J)
    S.ell((0, -.078, -.026), (.0335, .050, .052), .007, H, cut=True).ell((0, -.078, .020), (.034, .046, .034), .010, H, cut=True)
    for s in (-1, 1): S.ell((s * .0335, .008, -.056), (.0230, .0250, .032), .010, H, cut=True)
    for x, r in ((-.024, .0022), (-.013, .0015), (.019, .0024), (.029, .0017)): S.path([(x, -.030, -.050 + abs(x) * .5), (x * .90, -.078, -.050 + abs(x) * .5), (x * 1.02, -.130, -.042 + abs(x) * .5)], [r * 1.9, r, r * 1.9], .004, bone=J)      # skin that has not quite let go
    for s in (-1, 1):
        for i, u in enumerate(np.linspace(0, 1, 11)):      # needles, too many of them
            x, z = math.sin(u * 1.5) * .034 + .002, -.063 + (1 - math.cos(u * 1.5)) * .062; l = .017 + .011 * math.sin(i * 2.3 + s) - u * .004; T.cone((s * x, -.036, z), (s * (x * .94 + rng.normal() * .0022), -.036 - l, z + .003 + rng.normal() * .003), .0025, .0004, .001, H)
            x, z = math.sin(u * 1.5) * .034 + .003, -.047 + (1 - math.cos(u * 1.5)) * .052; l = .018 + .010 * math.cos(i * 1.9 + s) - u * .004; T.cone((s * x, -.131 + u * .020, z), (s * (x * .92 + rng.normal() * .0022), -.131 + u * .020 + l, z + .004 + rng.normal() * .003), .0025, .0004, .001, J)
    # neck: a pipe and four cords
    S.path([(0, -.030, .092), (0, -.115, .102), (0, -.200, .092)], [.040, .036, .050], .03, bone=N_)
    for s in (-1, 1): S.path([(s * .036, -.040, .058), (s * .030, -.110, .062), (s * .012, -.188, .020)], [.0085, .0080, .0085], .008, bone=N_).path([(s * .040, -.030, .100), (s * .046, -.110, .112), (s * .078, -.180, .112)], [.010, .010, .012], .012, bone=N_)
    # a rib cage with nothing on it
    S.ell((0, -.272, .078), (.102, .114, .082), .04, C).ell((0, -.338, .080), (.082, .078, .070), .03, C).ell((0, -.200, .100), (.080, .050, .060), .04, C)
    for s in (-1, 1): S.path([(s * .010, -.190, .014), (s * .078, -.176, .018), (s * .146, -.190, .066)], [.0115, .0105, .013], .010, bone=C); S.path([(s * .040, -.176, .158), (s * .092, -.200, .160), (s * .080, -.262, .164), (s * .048, -.290, .160)], [.012, .017, .014, .008], .020, bone=C)
    for i in range(8):
        y = -.216 - i * .0245; w = .108 - abs(i - 2.5) * .0075; b = C if i < 6 else Y
        for s in (-1, 1): S.path([(s * .010, y + .030, .164), (s * w * .82, y + .020, .136), (s * w * 1.04, y - .004, .070), (s * w * .86, y - .022, .020), (s * .044, y - .016, .002), (s * .008, y - .002, -.003)], [.0075, .0082, .0080, .0074, .0064, .005], .0075, bone=b)
    S.cone((0, -.200, .000), (0, -.352, .002), .0100, .0070, .010, C)
    S.ell((0, -.410, .096), (.050, .100, .042), .035, Y)
    # what trails behind: one long wet tail, and rags
    S.path([(0, -.440, .100), (.002, -.520, .106), (.008, -.590, .098), (-.002, -.645, .078), (.006, -.690, .048)], [.046, .034, .022, .013, .003], .03, bone=Y)
    for i in range(13): a = i / 13 * 6.283 + rng.normal() * .2; u = rng.random(); o = V(math.sin(a) * (.052 - u * .012), -.430 - u * .070, .098 + math.cos(a) * (.044 - u * .010)); l = .070 + rng.random() * .110; S.path([o, o + V(math.sin(a) * .016, -l * .5, math.cos(a) * .016), o + V(math.sin(a + .7) * .024, -l, math.cos(a + .7) * .020 - .012)], [.013, .0075, .0016], .012, bone=Y)
    on = onto(S)
    for i in range(15):     # the spine stands out of the back like knuckles
        u = i / 14; y = -.055 - u * .420; q = on((0, y, .10), (0, .1, 1)); r = .0125 - .004 * abs(u - .45); S.ell(q - V(0, 0, .002), (r * .9, r * .72, r * 1.15), .006, N_ if y > -.17 else C if y > -.36 else Y)
        if 2 < i < 12: K.path([q - V(0, 0, .010), q + V(rng.normal() * .003, .006, .013), q + V(rng.normal() * .004, .016 + .010 * math.sin(u * 3), .024 + .012 * math.sin(u * 3))], [.0065, .0044, .0006], .002, bone=N_ if y > -.17 else C)
    def draw(s, d, p, a, e, w, b):
        u, fo, h = b; z = V(0, 0, 1); S.ell(a, (.040, .040, .042), .020, u).path([a, a + d * .12 - p * .006, a + d * .24, e], [.027, .0265, .0205, .0225], .016, bone=u).path([a + d * .05 + p * .012, a + d * .17 + p * .016, e - d * .03], [.012, .0135, .008], .010, bone=u)
        S.ell(e - p * .006, (.029, .027, .030), .012, fo); K.path([e - p * .020, e - p * .042 - d * .012, e - p * .056 - d * .036], [.0105, .0072, .0008], .003, bone=fo)
        for k in (-1, 1): S.path([e + z * (k * .010), e + d * .13 + z * (k * .0190), w - d * .11 + z * (k * .0165), w + z * (k * .012)], [.0165, .0150, .0125, .0150], .0045, bone=fo)      # two bones, and light between them
        S.ell(e + d * .075 - p * .004, (.021, .040, .025), .014, fo, R=np.stack([p, d, z], 1))
    def grown(w, f, t, p, h):
        """There is no right hand any more. The arm has closed round the root of a blade, and what were fingers lie along the steel as bone."""
        X = lambda a, b, c: w + f * a + t * b + p * c; R = np.stack([f, t, p], 1)
        S.cone(X(-.030, 0, 0), X(.030, 0, 0), .024, .034, .016, h).ell(X(.030, 0, 0), (.050, .050, .034), .018, h, R=R).ell(X(.066, -.018, 0), (.034, .034, .027), .016, h, R=R).ell(X(.058, .026, 0), (.030, .028, .026), .014, h, R=R)
        for k in (-1, 1):      # skin that has crept up both flats of it, like roots
            for y, l, wob in ((-.030, .150, .010), (-.012, .235, -.012), (.010, .185, .010), (.027, .120, -.006)):
                q = [X(.050 + l * u, y * (1 - .15 * u) + wob * math.sin(u * 5 + k), k * (.024 - .0135 * float(ss(0, .45, u)))) for u in np.linspace(0, 1, 6)]; S.path(q, [.0120, .0098, .0076, .0058, .0040, .0016], .008, bone=h)
            for y, l, e in ((-.038, .150, -.030), (-.006, .205, -.004), (.030, .165, .024)):      # the bones of its fingers, clamped on the steel
                K.path([X(.034, y, k * .030), X(.034 + l * .30, y * 1.12, k * .040), X(.034 + l * .68, (y + e) / 2, k * .029), X(.034 + l, e, k * .0105)], [.0120, .0122, .0092, .0014], .003, bone=h).ell(X(.034 + l * .30, y * 1.12, k * .040), (.0138,) * 3, .004, h)
        for y, a in ((-1, .040), (1, .034)): K.path([X(.012, y * .034, 0), X(.026, y * .070, 0), X(.062, y * .098, 0), X(.108, y * (.098 + a * .2), 0)], [.0150, .0135, .0090, .0010], .003, bone=h)      # and a guard of its own making
        for i in range(5): a = i / 5 * 6.283; o = X(-.012 - .014 * (i % 2), .024 * math.cos(a), .022 * math.sin(a)); K.path([o, o + (t * math.cos(a) + p * math.sin(a)) * .020 - f * .012, o + (t * math.cos(a) + p * math.sin(a)) * .030 - f * .036], [.0070, .0050, .0006], .002, bone=h)
    SH = V(.150, -.195, .070); UP, FO = .335, .365; hb, hands = limbs(S, bone, SH, UP, FO, draw, 1.02, 1.38, grown)
    for m, e, r, q, b2, n in hands: talon(K, m, e, r * .92, q, b2, .066 if 'thumb' not in B[b2][0] else .050)
    # hair: long, wet, and in its face. Every strand slides down over the skull and hangs from where it leaves it
    def strand(q, d, l, r, b, steps=7):
        d = norm_(d); q = V(*q) + d * r * .3; pts = [q - d * .008]
        for k in range(steps):
            d = norm_(d * .62 + V(rng.normal() * .10, -.85, rng.normal() * .06)); q = q + d * l / steps
            for _ in range(3):
                h = float(S.f(q[None])[0])
                if h < r * .75: q = q + S.grad(q[None])[0] * (r * .75 - h)
            pts.append(q.copy())
        L.path(pts, [r * .8, r, r * 1.05, r, r * .9, r * .75, r * .5, .0006][:len(pts)], .003, bone=b)
    for i in range(88):
        a = ((i * .61803) % 1 - .5) * 6.0; e = .62 + (i * .7548 % 1) * .85; o = V(math.sin(a) * math.cos(e), math.sin(e), math.cos(a) * math.cos(e)); face = math.cos(a) < -.35; q = on((0, .040, .085 - .027 * float(ss(.35, -.65, math.cos(a)))), o)
        if face and abs(q[0]) < .016 and i % 2: continue      # a gap to look out of
        strand(q, o * V(1, .1, 1), (.115 + rng.random() * .120) if face else .150 + rng.random() * .150, .0044 + rng.random() * .0022, H, 7)
    for i in range(18): a = ((i * .61803) % 1 - .5) * 2.6; q = on((math.sin(a) * .060, -.165 - (i % 4) * .016, .10), (math.sin(a), .35, math.cos(a))); strand(q, V(math.sin(a) * .5, -.35, .75), .090 + rng.random() * .080, .0044, C)
    def zones(q, n):
        ax = np.abs(q[:, 0]); fa = armlike(q, SH, UP + FO); arm = (ax > .30) & (q[:, 1] < -.10); ink = arm * ss(-.30, .02, fa + .07 * fbm(q, 16, 3, 5)); mouth = np.maximum(ellm(q, (0, -.080, -.010), (.036, .058, .058), .35), ellm(q, (0, -.078, .050), (.044, .054, .040), .30) * ss(.02, -.02, n[:, 2])); raw = (q[:, 0] > .30) * ss(-.055, .035, fa + .05 * fbm(q, 24, 3, 9)); eye = np.maximum(ellm(np.c_[ax, q[:, 1:]], (.0335, .006, -.046), (.028, .032, .034), .35), .75 * ellm(np.c_[ax + .004 * fbm(q * V(1, .1, 1), 60, 2, 3), q[:, 1:]], (.034, -.030, -.040), (.013, .058, .040), .5)); tail = ss(-.44, -.62, q[:, 1]) * (ax < .16); return ink, mouth, eye, tail, raw
    def skin(q, n, x):
        ink, mouth, eye, tail, raw = zones(q, n); flesh, wet, cord = meat(q, n, 4); w = worley(q * 210, 5); wr = np.minimum((w[:, 1] - w[:, 0]) * 2.1, 1); fold = np.abs(fbm(q * V(1, 2.6, 1), 48, 3, 8)); vein = ss(.040, .006, np.abs(fbm(q, 19, 3, 19))) * ss(-.25, .30, fbm(q, 7, 2, 4)); fine = ss(.05, .01, np.abs(fbm(q, 46, 3, 23))); h = wr * .00030 - ss(.09, 0, fold) * .0011 + fbm(q, 36, 3, 6) * .0009 + vein * .0012; h = lerp(h, cord, raw)
        if x.get('height'): return h
        blot = ss(-.35, .50, fbm(q, 9, 4, 12)); a = lerp(col('b4aca2'), col('857a80'), blot[:, None]); a = lerp(a, col('665866'), (ss(.15, .65, fbm(q, 5, 3, 27)) * .55)[:, None]); a = lerp(a, col('4c4a62'), (vein * .42)[:, None]); a = lerp(a, col('7a3a40'), (fine * .28)[:, None]); a = a * (.62 + .26 * wr + .24 * ss(0, .16, fold))[:, None]
        a = lerp(a, col('17141a'), (np.clip(ink * 1.05, 0, 1) * .92)[:, None]); a = lerp(a, col('150f14'), (eye * .95)[:, None]); a = lerp(a, col('1c0507'), (mouth * .96)[:, None]); a = lerp(a, col('2a2228'), (tail * .80)[:, None])
        run = ss(.10, .50, fbm(q * V(1, .18, 1), 60, 3, 41) + 1.3 * ellm(q, (0, -.150, -.040), (.046, .060, .050), .9) - .88); a = lerp(a, col('3a0504'), (run * .85)[:, None]); ro = .50 + .14 * (1 - wr) - .16 * blot; ro = lerp(ro, .24, np.maximum(mouth, run)); ro = lerp(ro, .34, ink); ro = lerp(ro, .30, tail); a = lerp(a, flesh, (raw * .94)[:, None]); ro = lerp(ro, wet, raw); return a * (.24 + .76 * x['ao'])[:, None], ro, np.zeros(len(q)), np.zeros(len(q)), h
    def mane(q, n, x):
        r = fbm(q * V(1, .10, 1), 240, 3, 7); h = r * .0005
        if x.get('height'): return h
        t = (.16 + .16 * ss(-.4, .5, r)) * (.45 + .55 * x['ao']); return np.repeat(t[:, None], 3, 1) * V(1.0, .98, 1.02), .42 + .10 * r, np.zeros(len(q)), np.ones(len(q)), h
    def disp(P): return .0016 * fbm(P, 42, 2, 3)
    def wf(q):
        w = skin_from(S, q, .009); m = (np.abs(q[:, 0]) < .16) & (q[:, 1] < -.43); w[m] = 0; w[m, Y] = 1; return w
    parts = split(S, disp, .0036, 14500, skin, wf, [H, J], y=-.165, wide=.075); parts += [extra(T, .0011, 1900, horn('6a5a3c', 'b9aa80', .02), group='head', uvscale=1.5), extra(K, .0021, 2300, horn('0d0b0e', '3c343a', -.25))]
    P, I = L.mesh(.0024); P, I = simplify(P, I, 5600); hd = P[I].mean(1)[:, 1] > -.10; own = skin_from(L, P[I].mean(1), .01).argmax(1) == H
    for g, k in (('head', own), ('body', ~own)):
        q = Part(P, I[k], mane, sculpt=L, group=g, uvscale=.75); q.P, q.I = _compact2(q.P, q.I); parts.append(q)
    for s, n in ((-1, 'L'), (1, 'R')): c = (s * .0335, .008, -.030); parts += [eye_part(c, .0150, 'e4f1ff', .06, [ID['eye' + n]], 'eyes', isz=.27, white='030304'), lid_part(c, .0174, [ID['lid' + n]], 'head', '6f6468')]
    build('skulk', parts, B, dict(hands=hb, eye=.016), 2048, (1, .36, .12), ao=.05, scale=1.42)

class Pictures:
    """It exists only in the Unity game, which wants plain pictures and not the browser's compressed ones."""
    def add(s, out, a, **_):
        from PIL import Image
        d = os.path.join(os.environ.get('ART_PNG', os.path.join(HERE, 'out')), 'chars'); os.makedirs(d, exist_ok=True); Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('u1')).save(f'{d}/{os.path.basename(out)[:-5]}.png')
    def run(s): pass
ALL = dict(skulk=skulk)
if __name__ == '__main__':
    import sdf; sdf.OUT, sdf.Encoder = os.path.join(ROOT, 'tools', 'unity'), Pictures
    for n in sys.argv[1:] or ALL: ALL[n]()
