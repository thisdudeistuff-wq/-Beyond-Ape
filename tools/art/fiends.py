"""The other two things a player can turn into: the Skulk and the Goliath. They have the ape's joints, so every pose and every takedown works on them,
but the proportions, the skin and the face are their own. usage: fiends.py [skulk goliath]"""
from characters import *
from characters import _compact2

def joints(eye, chest=(0, -.24, .06), belly=(0, -.38, .06), jaw=(0, -.038, .038)):
    B = [['chest', -1, chest], ['belly', 0, belly], ['neck', 0, (0, -.13, .075)], ['head', 2, (0, -.05, .07)], ['jaw', 3, jaw]] + [[k + n, 3, (s * eye[0], eye[1], eye[2])] for k in ('eye', 'lid') for s, n in ((-1, 'L'), (1, 'R'))]
    ID = {b[0]: i for i, b in enumerate(B)}
    def bone(n, p, at): ID[n] = len(B); B.append([n, ID[p], tuple(float(x) for x in at)]); return ID[n]
    return B, ID, bone
def limbs(S, bone, shoulder, up, fore, draw, big, long=1.0):
    """Both arms in the A-pose every ape is modelled in. draw(side, along, palm, shoulder, elbow, wrist, bones) adds the flesh."""
    hb, tips = {}, []
    for s, n in ((-1, 'L'), (1, 'R')):
        d = V(s * .7071, -.7071, 0); sh = V(s * shoulder[0], shoulder[1], shoulder[2]); el = sh + d * up; wr = el + d * fore; f, t, p = d, V(0, 0, -1), V(-s * .7071, -.7071, 0); hb[n] = [f.round(5).tolist(), t.tolist(), p.round(5).tolist()]
        b = [bone('up' + n, 'chest', sh), bone('fore' + n, 'up' + n, el), bone('hand' + n, 'fore' + n, wr)]; draw(s, d, p, sh, el, wr, b)
        tips += [(m, e, r, q, b2, n) for m, e, r, q, b2 in paw(S, wr, f, t, p, b[2], lambda nm, at, n=n: bone(nm + n, (nm[:-1] + '1' + n) if nm.endswith('2') else 'hand' + n, at), big, long=long)]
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
    SH = V(.150, -.195, .070); UP, FO = .335, .365; hb, hands = limbs(S, bone, SH, UP, FO, draw, 1.02, 1.38)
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
        ax = np.abs(q[:, 0]); fa = armlike(q, SH, UP + FO); arm = (ax > .30) & (q[:, 1] < -.10); ink = arm * ss(-.30, .02, fa + .07 * fbm(q, 16, 3, 5)); mouth = np.maximum(ellm(q, (0, -.080, -.010), (.036, .058, .058), .35), ellm(q, (0, -.078, .050), (.044, .054, .040), .30) * ss(.02, -.02, n[:, 2])); eye = np.maximum(ellm(np.c_[ax, q[:, 1:]], (.0335, .006, -.046), (.028, .032, .034), .35), .75 * ellm(np.c_[ax + .004 * fbm(q * V(1, .1, 1), 60, 2, 3), q[:, 1:]], (.034, -.030, -.040), (.013, .058, .040), .5)); tail = ss(-.44, -.62, q[:, 1]) * (ax < .16); return ink, mouth, eye, tail
    def skin(q, n, x):
        ink, mouth, eye, tail = zones(q, n); w = worley(q * 210, 5); wr = np.minimum((w[:, 1] - w[:, 0]) * 2.1, 1); fold = np.abs(fbm(q * V(1, 2.6, 1), 48, 3, 8)); vein = ss(.040, .006, np.abs(fbm(q, 19, 3, 19))) * ss(-.25, .30, fbm(q, 7, 2, 4)); fine = ss(.05, .01, np.abs(fbm(q, 46, 3, 23))); h = wr * .00030 - ss(.09, 0, fold) * .0011 + fbm(q, 36, 3, 6) * .0009 + vein * .0012
        if x.get('height'): return h
        blot = ss(-.35, .50, fbm(q, 9, 4, 12)); a = lerp(col('b4aca2'), col('857a80'), blot[:, None]); a = lerp(a, col('665866'), (ss(.15, .65, fbm(q, 5, 3, 27)) * .55)[:, None]); a = lerp(a, col('4c4a62'), (vein * .42)[:, None]); a = lerp(a, col('7a3a40'), (fine * .28)[:, None]); a = a * (.62 + .26 * wr + .24 * ss(0, .16, fold))[:, None]
        a = lerp(a, col('17141a'), (np.clip(ink * 1.05, 0, 1) * .92)[:, None]); a = lerp(a, col('150f14'), (eye * .95)[:, None]); a = lerp(a, col('1c0507'), (mouth * .96)[:, None]); a = lerp(a, col('2a2228'), (tail * .80)[:, None])
        run = ss(.10, .50, fbm(q * V(1, .18, 1), 60, 3, 41) + 1.3 * ellm(q, (0, -.150, -.040), (.046, .060, .050), .9) - .88); a = lerp(a, col('3a0504'), (run * .85)[:, None]); ro = .50 + .14 * (1 - wr) - .16 * blot; ro = lerp(ro, .24, np.maximum(mouth, run)); ro = lerp(ro, .34, ink); ro = lerp(ro, .30, tail); return a * (.24 + .76 * x['ao'])[:, None], ro, np.zeros(len(q)), np.zeros(len(q)), h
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

# ================================================================================================ the huge one
def goliath():
    """A silverback made of too much of everything, with horns, a jaw like a drawer and a fire where its heart was."""
    B, ID, bone = joints((.041, .008, -.050), jaw=(0, -.040, .046)); S, T, KH, KB, M = (Sculpt() for _ in range(5)); H, J, C, Y, N_ = (ID[k] for k in ('head', 'jaw', 'chest', 'belly', 'neck')); rng = np.random.default_rng(7)
    S.ell((0, .030, .080), (.108, .094, .118), 0, H).cone((0, .092, .020), (0, .088, .150), .040, .050, .05, H).cone((0, .000, .150), (0, -.080, .140), .092, .100, .05, H)
    S.path([(-.098, .036, .006), (-.066, .042, -.044), (0, .034, -.066), (.066, .042, -.044), (.098, .036, .006)], [.024, .027, .024, .027, .024], .020, bone=H)
    for s in (-1, 1): S.ell((s * .080, -.022, .018), (.046, .058, .060), .035, H).cone((s * .088, -.004, -.010), (s * .052, -.032, -.066), .026, .022, .022, H).ell((s * .112, .014, .072), (.014, .026, .020), .012, H)
    S.ell((0, -.030, -.074), (.066, .038, .056), .026, H).ell((0, -.018, -.120), (.050, .026, .022), .016, H)
    for s in (-1, 1): S.ell((s * .022, -.016, -.140), (.0125, .0100, .016), .006, H, cut=True).ell((s * .041, .008, -.064), (.0215, .0145, .026), .009, H, cut=True).path([(s * .024, -.036, -.136), (s * .052, -.042, -.110), (s * .070, -.036, -.064)], [.008, .009, .008], .010, bone=H)
    S.ell((0, -.098, -.066), (.064, .024, .064), .012, J).cone((-.086, -.050, .040), (-.044, -.106, -.090), .034, .028, .024, J).cone((.086, -.050, .040), (.044, -.106, -.090), .034, .028, .024, J).ell((0, -.110, -.122), (.046, .026, .024), .014, J)
    S.ell((0, -.066, -.084), (.054, .012, .066), .008, H, cut=True)
    for s in (-1, 1):
        T.path([(s * .046, -.098, -.128), (s * .064, -.066, -.146), (s * .070, -.024, -.140), (s * .064, .010, -.124)], [.0150, .0135, .0090, .0010], .003, bone=J)      # tusks, from below
        for i, (x, z, l) in enumerate(((.010, -.132, .014), (.026, -.126, .015), (.056, -.090, .019), (.062, -.070, .016), (.066, -.050, .013))): T.cone((s * x, -.050, z), (s * x, -.050 - l, z), .0074, .0036, .003, H)
        for i, (x, z, l) in enumerate(((.010, -.134, .015), (.026, -.130, .016), (.058, -.086, .016), (.064, -.066, .014))): T.cone((s * x, -.092, z), (s * x, -.092 + l, z), .0074, .0040, .003, J)
        # horns: out, forward, and up at the point
        horns = [V(s * .066, .066, .044), V(s * .132, .092, .058), V(s * .196, .112, .034), V(s * .240, .150, -.018), V(s * .252, .206, -.066), V(s * .228, .264, -.094)]; KH.path(horns, [.037, .0385, .0330, .0260, .0165, .0012], .006, bone=H)
        for i, u in enumerate(np.linspace(.12, .62, 8)): j = min(2, int(u * 3)); q = lerp(horns[j], horns[j + 1], u * 3 - j); KH.ell(q, (.0428 - u * .0135,) * 3, .004, H)
        KH.path([(s * .058, .062, -.044), (s * .072, .086, -.056), (s * .074, .112, -.058)], [.015, .010, .0010], .004, bone=H)
    KH.ell((0, .054, -.066), (.044, .030, .018), .010, H).ell((0, .024, -.084), (.022, .034, .016), .012, H).path([(0, .076, -.050), (0, .112, -.040), (0, .140, -.014)], [.018, .012, .0012], .008, bone=H)      # the plate over its brow
    # a wall of a body
    S.cone((0, -.045, .115), (0, -.165, .115), .116, .160, .06, N_).ell((0, -.130, .180), (.190, .110, .096), .07, C).ell((0, -.250, .085), (.214, .142, .142), .07, C)
    for s in (-1, 1): S.ell((s * .104, -.232, -.040), (.100, .078, .052), .03, C).cone((s * .070, -.120, .120), (s * .230, -.180, .090), .096, .112, .06, C).ell((s * .150, -.330, .090), (.070, .110, .092), .05, C)
    S.ell((0, -.400, .072), (.160, .116, .126), .07, Y).ell((0, -.480, .074), (.128, .084, .104), .06, Y)
    S.ell((0, -.292, -.076), (.060, .084, .066), .014, C, cut=True)      # broken open
    for i in range(4):
        y = -.236 - i * .038; w = .074 - abs(i - 1.3) * .008
        for s in (-1, 1): KB.path([(s * (w + .018), y + .014, -.052), (s * w * .74, y + .004, -.088), (s * w * (.24 if (i + (s > 0)) % 3 else .42), y - .010, -.100)], [.0110, .0112, .0040], .005, bone=C)
    on = onto(S)
    def draw(s, d, p, a, e, w, b):
        u, fo, h = b; z = V(0, 0, 1); S.ell(a + d * .010 + V(0, .004, 0), (.118, .112, .118), .06, u).cone(a, e, .088, .064, .04, u).ell(a + d * .15 + p * .024, (.056, .094, .060), .03, u, R=np.stack([p, d, z], 1)).ell(a + d * .16 - p * .026, (.050, .100, .062), .03, u, R=np.stack([p, d, z], 1)).ell(e - p * .012, (.062, .060, .062), .03, fo)
        S.cone(e, e + d * .13, .070, .092, .03, fo).cone(e + d * .13, w, .092, .062, .04, fo).ell(e + d * .11 - p * .020, (.066, .100, .080), .03, fo, R=np.stack([p, d, z], 1))
        for k in range(4): v = k / 3; c = e + d * (.035 + v * .215); l = .056 - abs(v - .35) * .030; KB.path([c - p * .062, c - p * (.092 + l * .3) - d * .008, c - p * (.092 + l) - d * (.030 + l * .3)], [.030 - v * .006, .020, .0016], .006, bone=fo)      # plates down the forearm
        for k in range(3): o = V(s * (.35 + .32 * k), 1.0 - .20 * k, .34 - .30 * k); q = on(a + d * (.02 + .035 * k), o); l = .088 - .016 * k; o = norm_(o); KB.path([q - o * .026, q + o * l * .45, q + o * l + V(s * .014, .010, .012)], [.034 - .004 * k, .021, .0016], .006, bone=u)
        X = lambda f_, t_, c: w + (d * f_ + V(0, 0, -1) * t_ + p * c) * 1.36
        for t_ in (.034, .012, -.012, -.034): KB.ell(X(.084, t_, -.017), (.0165, .0165, .0155), .004, h)
    SH = V(.236, -.196, .080); UP, FO = .30, .31; hb, hands = limbs(S, bone, SH, UP, FO, draw, 1.36, .84)
    for m, e, r, q, b2, n in hands: talon(KB, m, e, r * 1.02, q, b2, .036)
    for i in range(7):      # two rows of slabs down its back
        u = i / 6; y = -.020 - u * .380
        for s in (-1, 1): q = on((s * (.050 + .030 * math.sin(u * 3)), y, .10), (s * .32, .30 * (1 - u), 1)); l = .050 + .048 * math.sin((u * .8 + .15) * math.pi); o = norm_(V(s * .35, .45, .85)); KB.path([q - o * .022, q + o * l * .5, q + o * l + V(0, .014, 0)], [.030, .0185, .0018], .006, bone=N_ if y > -.12 else C if y > -.33 else Y)
    # an iron cuff it once tore out of a wall
    d = V(-.7071, -.7071, 0); w_ = V(-SH[0], SH[1], SH[2]) + d * (UP + FO); c = w_ - d * .046; a1, a2 = V(0, 0, 1), V(.7071, -.7071, 0); fb = ID['foreL']; ring = [c + (a1 * math.cos(t) + a2 * math.sin(t)) * .080 for t in np.linspace(0, 6.2832, 25)]
    for o in (-.013, 0, .013): M.path([q + d * o for q in ring], .0085 if o else .0105, .004, bone=fb)
    c = ring[6] + a2 * .010; dirn = norm_(a2 * .55 + V(0, -.8, 0) + d * -.2)
    for i in range(4):
        side = a1 if i % 2 else norm_(np.cross(dirn, a1)); t0 = c + dirn * (.012 + i * .030); loop = [t0 + dirn * (.0200 * math.cos(t)) + side * (.0125 * math.sin(t)) for t in np.linspace(0, 6.2832, 13)]; M.path(loop, .0046, .001, bone=fb)
    # shag
    def lock(q, d, l, r, b): d = norm_(d); S.path([q - d * .024, q + d * l * .45, q + d * l + V(0, -l * .25, 0)], [r, r * .66, .0014], .014, bone=b)
    tufts = []
    for i in range(86): a = ((i * .61803) % 1 - .5) * 4.0; y = -.040 - (i * .7548 % 1) * .420; o = V(math.sin(a), .10, math.cos(a)); q = on((0, y, .085), o); tufts.append((q, o * .42 + V(0, -.95, .06) + rng.normal(size=3) * .16, .052 + rng.random() * .052, .017 + rng.random() * .008, N_ if y > -.12 else C if y > -.33 else Y))
    for i in range(16): a = i / 16 * 6.283; q = on((0, -.470, .074), (math.sin(a), -.25, math.cos(a))); tufts.append((q, V(math.sin(a) * .35, -1, math.cos(a) * .35), .075 + rng.random() * .060, .020, Y))
    for s in (-1, 1):
        d = V(s * .7071, -.7071, 0); sh = V(s * SH[0], SH[1], SH[2])
        for i in range(34): a = (i * .61803 % 1) * 4.6 - .8; u = (i + .5) / 34 * .50; o = V(s * .7071 * math.cos(a), .7071 * math.cos(a), math.sin(a)); q = on(sh + d * u, o); tufts.append((q, o * .36 + d * .85 + V(0, -.42, .05) + rng.normal(size=3) * .14, .046 + rng.random() * .042, .015 + rng.random() * .006, ID['upL' if s < 0 else 'upR'] if u < .28 else ID['foreL' if s < 0 else 'foreR']))
        for i in range(10): u = i / 9; q = on((0, .030 - u * .130, .070 + .030 * (i % 2)), (s, -.1, .30)); tufts.append((q, V(s * .45, -.85, .35) + rng.normal(size=3) * .12, .046 + rng.random() * .030, .015, H))
    for i in range(9): q = on((0, -.104, -.050 + .010 * (i % 3)), (((i / 8) - .5) * 1.6, -1, -.30)); tufts.append((q, V((i / 8 - .5) * .4, -1, -.05), .034 + rng.random() * .026, .010, J))      # a beard
    trunk = (N_, C, Y); tufts = [q for q in tufts if not (q[4] in trunk and abs(q[0][0]) > .29)]      # a lock of the body that found an arm in its way would be left behind when the arm moves
    for q in tufts: lock(*q)
    segs = [((0, .15, .0), (0, .11, .16), None), ((0, .05, -.03), (0, .08, .12), (0, .5, 1)), ((0, 0, .08), (0, -.2, .09), None), ((0, -.2, .08), (0, -.5, .07), (0, -1, .12))]
    for s in (-1, 1): d = V(s * .7071, -.7071, 0); sh = V(s * SH[0], SH[1], SH[2]); segs += [(sh, sh + d * .3, None), (sh + d * .32, sh + d * .62, None), ((s * .07, -.03, 0), (s * .10, -.05, .06), (s * .3, -.5, .8))]
    def zones(q, n):
        ax = np.abs(q[:, 0]); sq = np.c_[ax, q[:, 1:]]; edge = .22 * fbm(q, 30, 3, 9); face = np.maximum(ellm(q, (0, .004, -.076), (.090, .052, .062)), ellm(q, (0, -.052, -.090), (.092, .062, .078))) * ss(.030, -.010, q[:, 2]); front = np.maximum(ellm(sq, (.090, -.245, -.070), (.120, .090, .060), .3), ellm(q, (0, -.380, -.050), (.110, .110, .050), .4)) * ss(.25, -.25, n[:, 2])
        fa = armlike(q, SH, UP + FO); arm = (ax > .50) & (q[:, 1] < -.30); hand = arm * np.maximum(ss(-.09, .04, fa + edge * .3) * ss(-.55, .15, palmward(q, n) + .3 * ss(.0, .06, fa)), ss(.02, .07, fa)); sk = ss(.30, .62, np.clip(np.maximum.reduce([face, front, hand]), 0, 1) + edge); hole = ellm(q, (0, -.292, -.080), (.070, .096, .080), .30) * (ax < .10); mouth = ellm(q, (0, -.068, -.080), (.062, .018, .070), .35); return sk, hole, mouth, hand
    def hide(q, n, x):
        sk, hole, mouth, hand = zones(q, n); D = combed(segdir(q, segs), n) + .42 * np.stack([vnoise(q * 20 + i * 9, 40 + i) for i in range(3)], 1); D /= np.linalg.norm(D, axis=1, keepdims=True); lk = hairs(q, n, D, .036, .0105, 5, 11); hr = hairs(q, n, D, .021, .0024, 20, 77); fur_h = lk[:, 0] * .0056 + hr[:, 0] * .0015
        w = worley(q * 74, 5); gap = ss(.16, .02, w[:, 1] - w[:, 0]); w2 = worley(q * 230, 9); pore = np.minimum((w2[:, 1] - w2[:, 0]) * 2.0, 1); skin_h = pore * .0004 - gap * .0019 + fbm(q, 30, 3, 6) * .0016; h = lerp(fur_h, skin_h, sk)      # hide like dried mud
        if x.get('height'): return h
        tone = (.24 + .46 * lk[:, 0] + .44 * hr[:, 0]) * (.78 + .44 * (lk[:, 1] * .5 + hr[:, 1] * .5)) * (1 + .20 * fbm(q, 6, 3, 17)); silver = ss(-.02, .14, q[:, 2]) * ss(-.12, -.24, q[:, 1]) * ss(-.47, -.38, q[:, 1]) * (np.abs(q[:, 0]) < .30); tone = tone * (1 + .75 * silver); fur = np.repeat(tone[:, None], 3, 1) * V(1.02, 1.0, .97)
        a = lerp(col('2c2624'), col('5c504a'), ss(-.5, .6, fbm(q, 16, 3, 12))[:, None]); a = lerp(a, col('86796c'), (ss(.25, .75, fbm(q, 9, 3, 27)) * .5)[:, None]) * (.60 + .40 * pore)[:, None]; a = lerp(a, col('140c0a'), (gap * .85)[:, None]); near = ellm(q, (0, -.292, -.060), (.150, .165, .110), .7); a = lerp(a, col('d2541a'), (gap * near ** 2 * .95)[:, None]); a = lerp(a, col('4a0d0c'), (mouth * .9)[:, None])
        a = lerp(fur * .16, a, sk[:, None]); wf_ = np.clip((1 - sk) * (1 - hole), 0, 1); ro = lerp(.82 - .20 * hr[:, 0], .60 + .16 * (1 - pore), sk); ro = lerp(ro, .24, mouth); mc, mr, mh = meat(q, n); a = lerp(a, lerp(mc * .5, col('b83c10'), (ellm(q, (0, -.292, -.020), (.060, .080, .050), .8) * .7)[:, None]), hole[:, None]); ro = lerp(ro, mr, hole)
        grime = np.clip(ss(.10, .55, fbm(q, 12, 4, 41) + 1.2 * ellm(q, (0, -.090, -.110), (.090, .060, .060), .8) + .8 * ss(.30, .9, hand) - .60), 0, 1); a = lerp(a, a * .25 + col('4a0604') * .75, (grime * .8)[:, None]); ro = lerp(ro, .32, grime * .8); a = a / (1 - wf_ + wf_ * .16)[:, None]; return a * (.36 + .64 * x['ao'])[:, None], ro, np.zeros(len(q)), wf_, h
    def iron(q, n, x):
        r = fbm(q, 60, 4, 3); h = r * .0010
        if x.get('height'): return h
        k = ss(-.15, .45, r); return lerp(col('3b3a3a'), col('6a3a1e'), k[:, None]) * (.4 + .6 * x['ao'])[:, None], lerp(.42, .86, k), lerp(.9, .1, k), np.zeros(len(q)), h
    def fire(q, n, x):
        f = fbm(q, 34, 4, 5); g = ss(-.35, .55, f)
        if x.get('height'): return f * .001
        return lerp(col('5a0c02'), lerp(col('ff5a10'), col('ffd27a'), ss(.45, .95, g)[:, None]), ss(.10, .60, g)[:, None]), np.full(len(q), .5), np.zeros(len(q)), np.zeros(len(q)), f * .001
    def disp(P): n = S.grad(P); sk = zones(P, n)[0]; return (1 - sk) * (.005 + .010 * fbm(P * V(1, .5, 1), 22, 2, 21)) + sk * .0026 * fbm(P, 30, 2, 3)
    def wf(q):
        w = skin_from(S, q, .011); m = (np.abs(q[:, 0]) < .18) & (q[:, 1] < -.50); w[m] = 0; w[m, Y] = 1; return w
    parts = split(S, disp, .0046, 15000, hide, wf, [H, J], y=-.12, wide=.19); parts += [extra(T, .0019, 1500, horn('8c7c58', 'd9cda6', -.10), group='head', uvscale=1.5), extra(KH, .0028, 2400, horn('241d17', '85745b', -.55, 60, (.46, .30), 1, lambda q: ss(.10, .24, np.abs(q[:, 0])) * ss(.08, .22, q[:, 1])), group='head', uvscale=1.4), extra(KB, .0030, 4300, horn('241d17', '8c7b60', -.40, 60, (.46, .30), 1)), extra(M, .0021, 1500, iron)]
    P, I = uv_sphere(V(0, -.292, .006), .058, 18, 12); parts.append(Part(P * V(1, 1.25, 1) + V(0, .25 * .292, 0), I, fire, bones=[C], group='eyes', uvscale=1.3))
    for s, n in ((-1, 'L'), (1, 'R')): c = (s * .041, .008, -.050); parts += [eye_part(c, .0165, 'ffa028', .12, [ID['eye' + n]], 'eyes', isz=.80, white='1a0702'), lid_part(c, .0190, [ID['lid' + n]], 'head', '2a211e')]
    build('goliath', parts, B, dict(hands=hb, eye=.0165), 2048, (1, .34, .11), ao=.06, scale=1.86)

class Pictures:
    """These two exist only in the Unity game, which wants plain pictures and not the browser's compressed ones."""
    def add(s, out, a, **_):
        from PIL import Image
        d = os.path.join(os.environ.get('ART_PNG', os.path.join(HERE, 'out')), 'chars'); os.makedirs(d, exist_ok=True); Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('u1')).save(f'{d}/{os.path.basename(out)[:-5]}.png')
    def run(s): pass
ALL = dict(skulk=skulk, goliath=goliath)
if __name__ == '__main__':
    import sdf; sdf.OUT, sdf.Encoder = os.path.join(ROOT, 'tools', 'unity'), Pictures
    for n in sys.argv[1:] or ALL: ALL[n]()
