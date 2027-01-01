"""The other thing a player can turn into: the Skulk. It has the ape's joints, so every pose and every takedown works on it, but the proportions,
the skin and the face are its own, and its right arm ends in a blade. usage: fiends.py [skulk hark]"""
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

# ================================================================================================ the Hark, as the Unity game has it
def hark():
    """Something that burned in the boiler and did not stop. No eyes: skin has grown over where they were. The face is six flaps that open into teeth all the way down,
    and behind the ribs the fire is still going. Same joints as the browser version, so it walks and listens the same way, but it is a third bigger."""
    B = []; ID = {}; cs = lambda a: math.cos(a); sn = lambda a: math.sin(a)
    def bone(n, p, at): ID[n] = len(B); B.append([n, ID[p] if p else -1, tuple(float(x) for x in at)]); return ID[n]
    S = Sculpt(); hip = bone('hips', None, (0, .84, .66)); sp = bone('spine', 'hips', (0, .98, .32)); ch = bone('chest', 'spine', (0, 1.14, -.10)); n1 = bone('neck1', 'chest', (0, 1.16, -.44)); n2 = bone('neck2', 'neck1', (0, 1.11, -.66)); hd = bone('head', 'neck2', (0, 1.04, -.88))
    # a starved back half behind a chest like a cage
    S.ell((0, .86, .64), (.120, .110, .150), 0, hip).cone((0, .88, .58), (0, .99, .24), .070, .078, .07, sp).ell((0, .93, .40), (.085, .090, .17), .06, sp)
    for s in (-1, 1): S.cone((s * .05, .90, .60), (s * .145, .90, .70), .045, .050, .04, hip).ell((s * .125, .955, .66), (.050, .070, .085), .035, hip)
    S.ell((0, 1.275, -.06), (.205, .095, .300), .09, ch).ell((0, 1.18, .17), (.130, .085, .140), .08, ch).ell((0, 1.19, -.33), (.150, .120, .100), .08, ch)
    for s in (-1, 1): S.ell((s * .165, 1.24, -.17), (.125, .105, .155), .07, ch).ell((s * .13, 1.24, .03), (.10, .07, .14), .06, ch)
    for i in range(8):
        z = -.26 + i * .066
        for s in (-1, 1):
            if (i, s) in ((3, 1), (5, -1)): S.path([(s * .05, 1.27 - i * .012, z + .02), (s * .215, 1.17 - i * .012, z + .01), (s * .250, 1.06, z)], [.016, .018, .007], .020, bone=ch); continue       # broken off
            w = .245 - .012 * max(i - 3, 0); S.path([(s * .05, 1.27 - i * .012, z + .02), (s * .215, 1.17 - i * .012, z + .01), (s * w, 1.03 - i * .004, z), (s * (w - .05), .905 + i * .010, z - .03), (s * .045, .855 + i * .014, z - .05)], [.016, .019, .018, .015, .012], .016, bone=ch)
    S.path([(0, .85, -.33), (0, .835, -.20), (0, .865, .02), (0, .93, .18)], [.030, .024, .020, .012], .030, bone=ch)
    for s, z, d in ((-1, -.14, .17), (1, -.02, .13), (-1, .10, .10), (1, .17, .15), (1, -.24, .12)): S.path([(s * .10, .88, z), (s * .115, .83, z + .01), (s * .105, .83 - d, z + .025)], [.016, .008, .0035], .014, bone=ch)      # what hangs off it
    for i in range(15):
        t = i / 14; z = .74 - t * 1.24; y = float(np.interp(-z, [-.74, -.58, -.40, -.24, -.10, .06, .24, .40, .50], [.945, .950, 1.005, 1.085, 1.235, 1.355, 1.345, 1.260, 1.205])); b = hip if z > .5 else sp if z > .12 else ch if z > -.40 else n1; k = .035 + .085 * sn(t * 2.9) ** 2; S.cone((0, y - .02, z), (0, y + k, z + .030 + k * .35), .026, .0045, .024, b).ell((0, y, z), (.030, .026, .026), .02, b)
    # the neck: cords
    S.cone((0, 1.17, -.36), (0, 1.12, -.66), .110, .078, .09, n1).cone((0, 1.12, -.66), (0, 1.05, -.90), .078, .088, .05, n2)
    for k in range(10): a = k * .628; S.path([(cs(a) * .125, 1.18 + sn(a) * .115, -.40), (cs(a + .35) * .088, 1.13 + sn(a + .35) * .088, -.62), (cs(a + .5) * .088, 1.05 + sn(a + .5) * .088, -.87)], [.022, .013, .014], .013, bone=n2 if k % 2 else n1)
    # the head: a skull with nothing to look out of, and a face that is only a lid
    hc = V(0, 1.04, -.98); S.ell((0, 1.05, -.93), (.118, .128, .105), .04, hd).ell((0, 1.13, -.90), (.088, .070, .110), .04, hd).ell(hc + V(0, 0, -.05), (.076, .076, .15), .016, hd, cut=True)
    for s in (-1, 1): S.ell((s * .070, 1.135, -.965), (.034, .030, .030), .016, hd)
    teeth = Sculpt(); glow = Sculpt()
    for i in range(6):
        a = i * math.pi / 3 + .52; o = V(cs(a), sn(a), 0); b = bone(f'petal{i}', 'head', hc + o * .088); tn = V(-sn(a), cs(a), 0); L = (1.0, 1.12, .92, 1.08, .96, 1.15)[i]
        at = lambda u, t: hc + o * (.085 + .155 * t ** .8 * L) + tn * u * (.036 + .034 * sn(t * 2.7)) + V(0, 0, -.30 * t ** 1.15 * L)
        for u, w_ in ((-1, .026), (-.35, .030), (.35, .030), (1, .026)): S.path([at(u, 0), at(u, .36), at(u * .86, .72), at(u * .12, 1)], [w_, w_ * .86, w_ * .62, .007], .030, bone=b)
        S.path([at(0, .05) + o * .020, at(0, .5) + o * .026, at(0, 1) + o * .004], [.016, .014, .006], .018, bone=b)       # a ridge down the outside
        for u in (-1, 1):
            for j in range(6): t = .12 + j * .145; q = at(u * (.98 - .1 * t), t) - o * .012; ln = .052 - .020 * abs(t - .5) + (.016 if j % 2 else 0); teeth.cone(q + o * .010, q - o * ln - tn * u * ln * .18 + V(0, 0, .012), .0082, .0012, .002, b)
        for j in range(4): t = .22 + j * .19; q = at(0, t) - o * .020; teeth.cone(q, q - o * .034 + V(0, 0, .016), .0070, .0010, .002, b)
        q = at(0, 1); teeth.cone(q - V(0, 0, -.03), q - o * .050 + V(0, 0, -.030), .012, .0016, .004, b)
    for k in range(5):
        rr = .083 - k * .009; z = .0 + k * .024; S.path([hc + V(cs(t) * rr, sn(t) * rr, z) for t in np.linspace(0, 2 * math.pi, 15)], .0095, .007, bone=hd)
        for j in range(15 - k): t = (j + k * .5) * 2 * math.pi / (15 - k); teeth.cone(hc + V(cs(t) * rr, sn(t) * rr, z), hc + V(cs(t) * rr * .46, sn(t) * rr * .46, z - .012), .0062, .0010, .002, hd)
    glow.ell(hc + V(0, 0, .095), (.046, .046, .024), 0, hd)
    for c, r in (((0, 1.075, -.11), (.118, .100, .150)), ((.045, 1.11, .05), (.085, .070, .090)), ((-.05, 1.03, -.20), (.075, .075, .080)), ((-.03, 1.02, .06), (.070, .060, .085))): glow.ell(c, r, .045, ch)
    for s, n in ((-1, 'L'), (1, 'R')):
        # arms it walks on, longer than anything that should stand up
        sh, el, wr = V(s * .245, 1.17, -.20), V(s * .395, .66, -.02), V(s * .335, .120, -.30); u, fo, h = bone('up' + n, 'chest', sh), bone('fore' + n, 'up' + n, el), bone('hand' + n, 'fore' + n, wr)
        S.ell(sh, (.118, .150, .140), .07, u).cone(sh, el, .088, .050, .05, u).ell(sh * .62 + el * .38 + V(s * .018, 0, .01), (.070, .135, .078), .05, u).ell(el + V(0, 0, .018), (.056, .066, .064), .03, fo).cone(el + V(0, -.01, .02), el + V(s * .020, .085, .135), .036, .004, .022, fo).cone(el, wr, .054, .037, .03, fo).ell(el * .72 + wr * .28, (.068, .145, .072), .05, fo).ell(wr + V(0, -.045, -.03), (.066, .040, .076), .03, h)
        for k in range(3): S.path([el * (1 - k * .06) + V(s * .01, 0, -.05 + .05 * k), el * .45 + wr * .55 + V(s * .035 * (k - 1), 0, -.045 + .030 * k), wr + V(s * .020 * (k - 1), .02, -.02)], [.014, .012, .010], .014, bone=fo)
        for j in range(4):
            x0 = s * (.335 + (j - 1.5) * .040); S.path([(x0, .085, -.35), (x0 * 1.03, .085, -.445), (x0 * 1.05, .050, -.515)], [.021, .0185, .0155], .010, bone=h); teeth.path([(x0 * 1.05, .052, -.508), (x0 * 1.06, .040, -.575), (x0 * 1.06, .006, -.640)], [.0135, .0095, .0012], .004, bone=h)
        S.path([(s * .270, .080, -.30), (s * .222, .060, -.36), (s * .205, .035, -.405)], [.020, .016, .013], .012, bone=h); teeth.cone((s * .206, .037, -.400), (s * .196, .006, -.462), .0125, .0012, .003, h)
        th, kn, an = V(s * .125, .84, .68), V(s * .225, .50, .44), V(s * .205, .16, .76); t, k, f = bone('thigh' + n, 'hips', th), bone('shin' + n, 'thigh' + n, kn), bone('foot' + n, 'shin' + n, an)
        S.ell(th, (.075, .105, .100), .05, t).cone(th, kn, .068, .040, .05, t).ell(kn, (.048, .054, .050), .022, k).cone(kn, an, .040, .026, .03, k).ell(kn * .7 + an * .3 + V(0, 0, .02), (.038, .09, .048), .04, k).cone(an, (s * .212, .045, .66), .032, .034, .025, f).cone(an, an + V(0, .05, .05), .022, .006, .02, f)
        for j in range(3): x0 = s * (.212 + (j - 1) * .040); S.path([(x0, .045, .64), (x0 * 1.03, .042, .55), (x0 * 1.05, .028, .49)], [.022, .018, .013], .010, bone=f); teeth.cone((x0 * 1.05, .029, .495), (x0 * 1.06, .005, .425), .0125, .0012, .003, f)
    pipes = [((.120, 1.27, .03), (.19, 1.62, .15), .042, ch), ((-.110, 1.30, -.11), (-.17, 1.74, .02), .050, ch), ((.055, 1.10, .32), (.11, 1.33, .45), .033, sp), ((-.10, 1.08, .24), (-.20, 1.28, .38), .030, sp), ((.215, 1.27, -.20), (.32, 1.50, -.15), .028, ch)]
    for a, b, r, bn in pipes: S.cone(a, V(*a) * .76 + V(*b) * .24, r * 1.8, r * 1.3, .05, bn)
    M = Sculpt()
    for a, b, r, bn in pipes:
        a, b = V(*a), V(*b); d = norm_(b - a); M.cone(a - d * .06, b, r, r, 0, bn).cone(b - d * .016, b + d * .006, r * 1.35, r * 1.35, .004, bn).cone(b - d * .09, b + d * .08, r * .72, r * .72, .002, bn, cut=True); t1 = norm_(np.cross(d, (1, 0, 0))); M.box(b + d * (r * .55 + .10), (r * 3, r * 3, .10), .002, .002, bn, cut=True, R=np.stack([t1, np.cross(d, t1), d], 1))
        for q in (.10, .55): c = a + (b - a) * q; M.cone(c, c + d * .020, r * 1.24, r * 1.24, .004, bn)
    for k in range(13):       # an iron collar that somebody once put on it, and what is left of the chain
        a = k * math.pi / 6; c = V(cs(a) * .118, 1.145 + sn(a) * .118, -.555 - sn(a) * .016); d = V(cs(a + math.pi / 6) * .118, 1.145 + sn(a + math.pi / 6) * .118, -.555 - sn(a + math.pi / 6) * .016); M.cone(c, d, .019, .019, .003, n1)
    for k in range(5): c = V(.020 * (k % 2), 1.015 - k * .052, -.560 - .010 * k); M.path([c + V(cs(t) * (.018 if k % 2 else .005), sn(t) * .030, cs(t) * (.005 if k % 2 else .018)) for t in np.linspace(0, 2 * math.pi, 9)], .0062, .002, bone=n1)
    unit = lambda v: v / np.maximum(np.linalg.norm(v, axis=1, keepdims=True), 1e-9)
    def skin(q, n, x):
        w = worley(q * V(26, 26, 20), 5); crust = np.minimum((w[:, 1] - w[:, 0]) * 1.9, 1); w2 = worley(q * 120, 6); pore = np.minimum((w2[:, 1] - w2[:, 0]) * 2, 1); fold = np.abs(fbm(q * V(1, 1, .5), 15, 4, 8)); cord = np.abs(fbm(q * V(1.6, .5, .5), 34, 3, 12))
        burnt = ss(-.10, .22, fbm(q, 5.5, 4, 31) + .40 * ss(1.05, 1.32, q[:, 1]) + .18 * ss(-.5, .4, q[:, 2]) - .50 * ss(-.74, -.90, q[:, 2]) - .35 * ss(.34, .10, q[:, 1]))
        rad = np.linalg.norm(q[:, :2] - hc[:2], axis=1); face = ss(-.90, -.97, q[:, 2]); inner = face * ss(.22, -.18, (n * unit(np.c_[q[:, :2] - hc[:2], q[:, 2] * 0])).sum(1)); inner = np.maximum(inner, ss(.095, .07, rad) * ss(-.86, -.92, q[:, 2])); cage = ss(.20, .05, x['ao'] if 'ao' in x else inner * 0 + 1) * ss(.35, .25, np.abs(q[:, 2] + .05)) * ss(1.30, 1.2, q[:, 1]) * ss(.80, .88, q[:, 1])
        h = lerp(pore * .0010 - ss(.11, 0, fold) * .0062 - ss(.10, 0, cord) * .0030, crust * .0075 + fbm(q, 80, 3, 3) * .0022, burnt); h = lerp(h, fbm(q * V(1, 1, .3), 55, 3, 4) * .0030, inner)
        if x.get('height'): return h
        big = fbm(q, 4, 4, 14); a = lerp(col('3c2c26'), col('84705f'), ss(-.55, .5, big + .5 * ss(-.80, -.95, q[:, 2]))[:, None]); a = lerp(a, col('6b211a'), (ss(-.10, .36, fbm(q, 9, 3, 19)) * .78)[:, None]); em = ss(.17, .03, crust) * ss(-.15, .45, fbm(q, 6, 3, 77)); a = lerp(a, lerp(lerp(col('17110f'), col('2e2420'), ss(.3, 1, crust)[:, None]), col('b8380c'), em[:, None]), burnt[:, None]); a = lerp(a, col('240d0a'), (ss(.13, 0, fold) * .75 * (1 - burnt))[:, None])
        v = ss(.045, .010, np.abs(fbm(q, 13, 3, 52))) * (1 - burnt) * (1 - inner); a = lerp(a, col('3a1a24'), (v * .7)[:, None]); ins = lerp(col('4a0a0a'), col('c0503e'), ss(-.4, .6, fbm(q * V(1, 1, .4), 22, 4, 9))[:, None]); ins = lerp(ins, col('120404'), ss(-.96, -.90, q[:, 2])[:, None] * .8); a = lerp(a, ins, inner[:, None]); a = lerp(a, col('ff7a2a') * .55, (cage * .55)[:, None])
        a *= (.26 + .74 * x['ao'] ** 1.25)[:, None]; ro = lerp(.46 - .18 * ss(-.2, .5, big), .80 - .30 * ss(.4, .1, crust), burnt); ro = lerp(ro, .14, inner); return a, np.clip(ro + .08 * (1 - pore), .12, 1), np.zeros(len(q)), np.ones(len(q)), h
    def bonework(q, n, x):
        h = fbm(q, 130, 3, 3) * .0008
        if x.get('height'): return h
        a = lerp(col('5a4630'), col('d8c69c'), ss(-.5, .5, fbm(q, 40, 3, 5))[:, None]); a = lerp(a, col('3a0e0a'), (ss(.0, .5, fbm(q, 18, 3, 6)) * .7)[:, None]); return a * (.35 + .65 * x['ao'])[:, None], np.full(len(q), .26), np.zeros(len(q)), np.ones(len(q)), h
    def fire(q, n, x):
        w = worley(q * 30, 9); c = w[:, 1] - w[:, 0]; w3 = worley(q * 75, 4); c2 = w3[:, 1] - w3[:, 0]; hot = np.maximum(ss(.20, .02, c), .6 * ss(.16, .02, c2)); throat = ss(-.80, -.86, q[:, 2]); hot = np.maximum(hot, throat * .9); h = np.minimum(c, .25) * .012
        if x.get('height'): return h
        return lerp(col('0a0403'), lerp(col('c82a04'), col('ffb040'), hot[:, None] ** 2), hot[:, None]), np.full(len(q), .7), np.zeros(len(q)), np.ones(len(q)), h
    def metal(q, n, x):
        r = ss(-.18, .22, fbm(q, 20, 4, 3)); h = r * fbm(q, 150, 3, 4) * .0020
        if x.get('height'): return h
        a = lerp(col('6e6c68'), lerp(col('3a1a0c'), col('97481f'), ss(-.4, .5, fbm(q, 55, 3, 7))[:, None]), r[:, None]); a = lerp(a, col('0c0a09'), (ss(1.35, 1.65, q[:, 1]) * .8)[:, None]); return a * (.35 + .65 * x['ao'])[:, None], lerp(.34, .88, r), lerp(.95, .08, r), np.ones(len(q)), h
    parts = []
    for U, st, tris, sh, g, uv in ((S, .0064, 23500, skin, 'body', 1), (M, .0040, 3600, metal, 'body', .9), (teeth, .0030, 7800, bonework, 'body', .8), (glow, .0075, 900, fire, 'eyes', .7)): P, I = U.mesh(st); P, I = simplify(P, I, tris); parts.append(Part(P, I, sh, sculpt=U, group=g, uvscale=uv))
    build('hark', parts, B, dict(height=1.62, vents=[[*b, bn] for a, b, r, bn in pipes]), 2048, (1, .36, .12), tau=.026, ao=.11, scale=1.3)

class Pictures:
    """It exists only in the Unity game, which wants plain pictures and not the browser's compressed ones."""
    def add(s, out, a, **_):
        from PIL import Image
        d = os.path.join(os.environ.get('ART_PNG', os.path.join(HERE, 'out')), 'chars'); os.makedirs(d, exist_ok=True); Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('u1')).save(f'{d}/{os.path.basename(out)[:-5]}.png')
    def run(s): pass
ALL = dict(skulk=skulk, hark=hark)
if __name__ == '__main__':
    import sdf; sdf.OUT, sdf.Encoder = os.path.join(ROOT, 'tools', 'unity'), Pictures
    for n in sys.argv[1:] or ALL: ALL[n]()
