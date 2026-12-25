"""The ape that comes apart. Cuts the finished ape model (ape.msh) along torn edges, so every piece keeps the exact shape, fur and skinning of the living one,
and sculpts what shows at each cut: a tidy, anatomical-model look with layers, bones and a few simple shapes. usage: torn.py [out folder]
Groups: head arml armr torso | upper lower | left right (three ways to divide the trunk) and one cap for each side of each cut."""
import sys
from characters import *
from characters import _compact2
SRC = next(p for p in (f'{ROOT}/tools/unity/chars/ape.msh', f'{ROOT}/client/public/assets/chars/ape.msh') if os.path.exists(p))      # the one that can talk, if it has been made
U = .7071
# ---- the cuts: f(p) > 0 is the piece that comes away. Wavy, so that the edge looks torn.
def ragged(q, seed, a): return a * (fbm(q, 24, 2, seed, .6) * 1.5 + fbm(q, 70, 2, seed + 5, .5) * .6)
def f_neck(q, w=1): return q[:, 1] - (-.081 + .285 * (q[:, 2] - .08)) + w * ragged(q, 3, .010)
def f_arm(q, s, w=1): return np.minimum((q[:, 0] * s - .19) * U - (q[:, 1] + .19) * U - .090 + w * ragged(q, 11 + s, .008), (q[:, 0] * s - .19) + (q[:, 1] + .297) * .35)
def f_waist(q, w=1): return -(q[:, 1] + .335 - .10 * (q[:, 2] - .06)) + w * ragged(q, 21, .011)
def f_split(q, w=1): return np.minimum((-.085 - .2156 * (q[:, 1] + .10) - q[:, 0]) * .977, (-.128 + (-.085 - q[:, 0]) * 1.1 - q[:, 1]) * .673) + w * ragged(q, 31, .010)      # leaves the neck to the other side
def f_open(q, w=1):      # the front of the chest and the top of the belly, as deep as the middle of the body
    r = ((np.abs(q[:, 0]) / .092) ** 2.5 + (np.abs(q[:, 1] + .262) / .152) ** 2.5) ** .4; return np.minimum((1 - r) * .088 + w * ragged(q, 41, .008), .050 - q[:, 2])
def f_seam(q, w=1): return q[:, 0] - .004 * np.sin(q[:, 1] * 34) + w * ragged(q, 47, .006)
CUTS = dict(open=f_open, neck=f_neck, arml=lambda q, w=1: f_arm(q, -1, w), armr=lambda q, w=1: f_arm(q, 1, w), waist=f_waist, split=f_split)

# ---- the outside: triangles of the real ape, split where a cut passes
def load():
    b = open(SRC, 'rb').read(); n = struct.unpack('<I', b[4:8])[0]; h = json.loads(b[8:8 + n]); a = lambda o, t, c: np.frombuffer(b, t, c * h['n'], 8 + n + o).reshape(-1, c); P, N, uv, si, sw = a(h['p'], '<f4', 3).astype('f8'), a(h['nr'], 'i1', 4)[:, :3] / 127., a(h['uv'], '<u2', 2) / 65535., a(h['si'], 'u1', 4), a(h['sw'], 'u1', 4) / 255.
    W_ = np.zeros((h['n'], len(h['bones']))); [np.add.at(W_, (np.arange(h['n']), si[:, k]), sw[:, k]) for k in range(4)]; I = np.frombuffer(b, '<u2', h['i'], 8 + n + h['idx']).astype('i8'); return h, dict(P=P, N=N, uv=uv, W=W_), [np.concatenate([I[o:o + c] for o, c in r.values()]).reshape(-1, 3) for r in h['lods']]
def cut(M, I, fn):
    """Returns (M with new vertices on the edge, triangles where f > 0, triangles where f < 0)."""
    f = fn(M['P']); f = np.where(np.abs(f) < 1e-5, 1e-5, f); s = f[I] > 0; c = s.sum(1); pos, neg = [I[c == 3]], [I[c == 0]]; mix = I[(c == 1) | (c == 2)]; new, at = [], {}; n0 = len(M['P'])
    def mid(i, j):
        k = (min(i, j), max(i, j))
        if k not in at: at[k] = n0 + len(new); new.append((k[0], k[1], f[k[0]] / (f[k[0]] - f[k[1]])))
        return at[k]
    P_, N_ = [], []
    for t in mix:
        g = f[t] > 0; o = int(np.argmax(g)) if g.sum() == 1 else int(np.argmin(g)); a, b, c_ = t[o], t[(o + 1) % 3], t[(o + 2) % 3]; x, y = mid(a, b), mid(a, c_); one, two = [(a, x, y)], [(x, b, c_), (x, c_, y)]; (P_ if g.sum() == 1 else N_).extend(one); (N_ if g.sum() == 1 else P_).extend(two)
    if new:
        q = np.array(new); i, j, t = q[:, 0].astype(int), q[:, 1].astype(int), q[:, 2:]; M = {k: np.concatenate([v, v[i] * (1 - t) + v[j] * t]) for k, v in M.items()}; pos.append(np.array(P_, 'i8').reshape(-1, 3)); neg.append(np.array(N_, 'i8').reshape(-1, 3))
    return M, np.concatenate(pos), np.concatenate(neg)

# ---- the inside
BONE, DISC, LUNG, HEART, PLUM, OCHRE, PIPE, RED, BLUE, GUT, MARROW, MEAT = range(1, 13)
PAINT = {BONE: ('e9dcc0', .42), DISC: ('9fb3b8', .40), LUNG: ('c98a8e', .46), HEART: ('8e1f26', .30), PLUM: ('6b3a4a', .38), OCHRE: ('b9854c', .42), PIPE: ('d9b9a8', .40), RED: ('b3202a', .34), BLUE: ('4c5f8c', .36), GUT: ('d08e80', .30), MARROW: ('7d2320', .44), MEAT: ('8e2c2a', .40)}
def spine(A, y0, y1, n, z=None, r=.024):
    """Rounded blocks with pale discs between them and a stub at the back of each."""
    for i in range(n):
        t = (i + .5) / n; y = y0 + (y1 - y0) * t; zz = .128 + .020 * math.sin((y + .5) * 7) if z is None else z; h = abs(y1 - y0) / n; A.ell((0, y, zz), (r, h * .40, r * .82), .003, 0, BONE).ell((0, y, zz + r * 1.1), (r * .32, h * .28, r * .8), .008, 0, BONE).ell((0, y + h * .5 * np.sign(y1 - y0), zz), (r * .86, h * .20, r * .70), .001, 0, DISC)
        for s in (-1, 1): A.ell((s * r * 1.05, y, zz + r * .45), (r * .62, h * .24, r * .30), .007, 0, BONE)
_front = {}
def front(x, y):
    """How far forward the skin is at a point of the chest."""
    k = (round(float(x), 5), round(float(y), 5))
    if k not in _front: z = np.arange(-.12, .10, .001); f = S.f(np.c_[np.full(len(z), k[0]), np.full(len(z), k[1]), z]); _front[k] = float(z[int(np.argmax(f < 0))])
    return _front[k]
def round_(s, y, a):
    """A point on the inside of the chest wall at one height: a goes from the back (0) round the side to the front (pi)."""
    r = np.arange(.02, .125, .001); d = V(s * math.sin(a), 0, math.cos(a)); f = S.f(V(0, y, .050) + r[:, None] * d); k = np.where(f > -.0135)[0]; return tuple(V(0, y, .050) + d * min(r[k[0]] if len(k) else .125, .112))
def inside(k):
    """Shapes set into the cut, and shapes scooped out of it."""
    A, D, K = Sculpt(), Sculpt(), Sculpt()
    if k in ('neck+', 'neck-'):
        s = 1 if k == 'neck-' else -1; y = -.070; spine(A, y - .024 + s * .006, y + .024 + s * .006, 1, .128, .026); A.path([(0, y - .03, .040), (0, y + s * .016 + .0, .040)], .0165, .002, bone=0, mat=PIPE); K.path([(0, y - .03, .040), (0, y + .04, .040)], .0105, .003, bone=0); K.path([(0, y - .04, .147), (0, y + .05, .147)], .006, .002, bone=0)
        for x in (-1, 1): A.path([(x * .036, y - .03, .058), (x * .036, y + s * .010, .058)], .0080, .002, bone=0, mat=RED).path([(x * .055, y - .03, .068), (x * .055, y + s * .006, .068)], .0075, .002, bone=0, mat=BLUE); K.path([(x * .036, y - .03, .058), (x * .036, y + .05, .058)], .0042, .001, bone=0).path([(x * .055, y - .03, .068), (x * .055, y + .05, .068)], .0040, .001, bone=0)
    elif k[:3] == 'arm':
        s = -1 if k[3] == 'l' else 1; d = V(s * U, -U, 0); sh = V(s * .19, -.19, .07); c = sh + d * .090
        if k[4] == '+': A.cone(c + d * .05, c - d * .010, .0150, .0165, .004, 0, BONE).ell(c - d * .030, (.0255,) * 3, .010, 0, BONE).ell(c - d * .053, (.0100, .0100, .0100), .002, 0, MARROW)
        else: A.ell(c - d * .014, (.034,) * 3, .003, 0, BONE); D.ell(c + d * .010, (.0285,) * 3, .003, 0)
        t = V(0, 0, 1); p = np.cross(d, t); q = c + p * .030 + t * .012; A.path([q - d * .03, q + d * (.014 if k[4] == '-' else -.012)], .0072, .002, bone=0, mat=RED); K.path([q - d * .04, q + d * .04], .0036, .001, bone=0); q = c + p * .026 - t * .016; A.path([q - d * .03, q + d * (.010 if k[4] == '-' else -.010)], .0064, .002, bone=0, mat=BLUE); K.path([q - d * .04, q + d * .04], .0032, .001, bone=0)
    elif k == 'open-':      # the open chest: ribs broken back to both sides, and everything they were there to protect
        D.ell((0, -.235, .030), (.113, .128, .070), .012, 0).ell((0, -.372, .026), (.094, .062, .062), .020, 0)
        for s in (-1, 1):
            for i in range(7):      # each one comes round from the spine, and its broken end stands out of the wound, bent outwards
                y = -.142 - i * .0285; out = (.010, .020, .026, .022, .027, .017, .008)[i] + (.005 if s * (i % 2 * 2 - 1) > 0 else 0); T = [(s * .030, y, .118)] + [round_(s, y - .018 * (a / 2.75) ** 1.6, a) for a in np.linspace(.75, 2.60, 9)]; e = np.array(T[-1]); T += [tuple(e + (s * .004, -.001, -.35 * out - .004)), tuple(e + (s * .012, -.003, -out - .004))]
                A.path(T, [.0074] * (len(T) - 2) + [.0070, .0056], .003, bone=0, mat=BONE); A.ell(tuple(np.array(T[-1]) + (s * .0012, -.0003, -.0034)), (.0036, .0036, .0034), .001, 0, MARROW)
            A.ell((s * .054, -.186, .040), (.031, .050, .040), .004, 0, LUNG).ell((s * .062, -.236, .034), (.036, .048, .046), .0025, 0, LUNG).ell((s * .064, -.282, .044), (.035, .034, .044), .0025, 0, LUNG)
        A.path([(0, -.095, .030), (0, -.170, .026)], .0125, .003, bone=0, mat=PIPE)
        for i in range(5): A.ell((0, -.112 - i * .013, .027), (.0142, .0036, .0142), .0015, 0, PIPE)
        A.path([(.006, -.205, .010), (.002, -.184, -.002), (-.010, -.172, .004), (-.022, -.180, .020)], [.0105, .0108, .0100, .0090], .004, bone=0, mat=RED).path([(.004, -.180, -.002), (.010, -.150, .006)], .0062, .003, bone=0, mat=RED).path([(-.012, -.205, .004), (-.016, -.178, -.004), (-.018, -.140, .006)], [.0085, .0080, .0070], .003, bone=0, mat=BLUE).path([(.024, -.208, .008), (.040, -.200, .020)], .0066, .003, bone=0, mat=BLUE)
        A.ell((0, -.330, .052), (.098, .024, .060), .006, 0, MEAT).ell((-.034, -.337, .008), (.058, .026, .040), .003, 0, PLUM).ell((.018, -.343, .000), (.030, .018, .030), .010, 0, PLUM).ell((.050, -.340, .016), (.034, .029, .036), .003, 0, OCHRE).path([(.040, -.358, .004), (.020, -.368, -.004)], .012, .010, bone=0, mat=OCHRE).ell((-.012, -.360, -.012), (.010, .014, .010), .002, 0, BLUE)
        g = np.linspace(0, 1, 46); row = g * 3; e = np.sin(row * np.pi + .4); G_ = np.stack([.054 * np.sign(e) * np.abs(e) ** .55 * (1 - .16 * g), -.366 - .054 * g + .004 * np.sin(g * 40), -.014 + .010 * np.cos(row * np.pi * 2) + .012 * g], 1); A.path([tuple(p) for p in G_], .0098, .0006, bone=0, mat=GUT)
        for x, y in ((-.058, -.392), (.060, -.384), (.0, -.420)): A.ell((x, y, .012), (.022, .024, .028), .003, 0, GUT)
    elif k[:4] == 'flap':      # half of what was in front of it, seen from inside: a strip of breastbone and the front ends of the ribs
        s = -1 if k[4] == 'l' else 1; A.path([(s * .0085, y, front(s * .0085, y) + .0185) for y in np.linspace(-.150, -.312, 8)], [.0085, .0098, .0092, .0090, .0090, .0092, .0084, .0056], .003, bone=0, mat=BONE)
        for i in range(6):
            y = -.160 - i * .0270; x1 = (.058, .070, .074, .075, .070, .056)[i] - (.007 if i % 2 else 0); xs = np.linspace(.010, x1, 5); P_ = [(s * x, y + .010 * (x / .08) ** 2, front(s * x, y + .010 * (x / .08) ** 2) + .0180) for x in xs]; A.path(P_, [.0066, .0066, .0068, .0070, .0066], .003, bone=0, mat=BONE); A.path(P_[:2], .0072, .002, bone=0, mat=DISC); A.ell(tuple(np.array(P_[-1]) + (s * .0060, 0, 0)), (.0034, .0040, .0040), .001, 0, MARROW)
    elif k == 'heart+':
        A.ell((.008, -.226, -.002), (.030, .032, .027), .010, 0, HEART).ell((.016, -.252, -.006), (.022, .028, .021), .014, 0, HEART).ell((-.010, -.214, .000), (.016, .015, .015), .005, 0, HEART).ell((.026, -.212, .002), (.014, .013, .013), .005, 0, HEART)
        A.path([(.006, -.206, -.022), (.012, -.228, -.030), (.018, -.250, -.027), (.021, -.268, -.020)], [.0030, .0028, .0024, .0014], .0015, bone=0, mat=RED).path([(.012, -.228, -.030), (-.004, -.242, -.026), (-.010, -.252, -.018)], [.0024, .0020, .0012], .0015, bone=0, mat=RED).path([(.020, -.214, -.024), (.027, -.236, -.022), (.028, -.254, -.016)], [.0026, .0022, .0012], .0015, bone=0, mat=BLUE)
        A.path([(.006, -.204, .000), (.004, -.194, .000)], .0110, .004, bone=0, mat=RED)
    elif k == 'gash+':      # what a blade leaves: a slit with raised edges, facing -Z
        a = np.linspace(0, 2 * np.pi, 25); A.path([(.0098 * np.sin(x) * np.abs(np.sin(x)) ** .35, .0285 * np.cos(x), 0) for x in a], .0034, .002, bone=0, mat=MEAT); A.ell((0, 0, .0010), (.0095, .0270, .0022), .001, 0, MARROW)
    elif k == 'waist-':      # the upper half, seen from below
        D.ell((0, -.345, .040), (.098, .052, .070), .010, 0); spine(A, -.290, -.392, 3); A.ell((.040, -.300, .035), (.056, .030, .046), .006, 0, PLUM).ell((-.036, -.298, .030), (.042, .026, .038), .006, 0, OCHRE)
        for i in range(9): a = (i - 4) * .36; A.ell((.118 * math.sin(a), -.333, .052 - .094 * math.cos(a)), (.0105, .012, .0065), .002, 0, BONE, R=np.array([[math.cos(a), 0, -math.sin(a)], [0, 1, 0], [math.sin(a), 0, math.cos(a)]]).T)
    elif k == 'waist+':      # the lower half, seen from above
        D.ell((0, -.325, .040), (.100, .050, .072), .010, 0); spine(A, -.392, -.322, 2)
        for x, z, r in ((-.050, .035, .032), (.004, .010, .034), (.052, .040, .031), (.012, .064, .028), (-.030, .076, .022)): A.ell((x, -.372, z), (r, .024, r * .92), .007, 0, OCHRE if x < .03 else PLUM)
    else:      # down the middle: rib ends front and back, half a lung, the heart, and simple shapes below
        X = lambda y: -.085 - .2156 * (y + .10); s = 1 if k == 'split-' else -1; D.ell((X(-.245), -.245, .045), (.050, .098, .078), .012, 0); D.ell((X(-.42), -.42, .045), (.044, .070, .072), .012, 0)
        for i in range(6):
            y = -.150 - i * .033; A.path([(X(y) + s * .05, y + .010, .140), (X(y) + s * .001, y + .004, .142)], .0088, .003, bone=0, mat=BONE); A.path([(X(y) + s * .05, y - .012, -.034 + i * .004), (X(y) + s * .001, y - .016, -.030 + i * .005)], .0074, .003, bone=0, mat=BONE)
        A.ell((X(-.235) + s * .030, -.232, .066), (.036, .088, .062), .006, 0, LUNG); A.ell((X(-.42) + s * .024, -.392, .030), (.032, .034, .048), .006, 0, PLUM).ell((X(-.42) + s * .026, -.440, .052), (.034, .036, .046), .006, 0, OCHRE).ell((X(-.42) + s * .024, -.466, .016), (.028, .026, .032), .006, 0, OCHRE)
        if s > 0: A.ell((X(-.255) + .022, -.262, .012), (.036, .040, .034), .004, 0, HEART).path([(X(-.22) + .02, -.232, .020), (X(-.19) + .02, -.196, .030)], .011, .006, bone=0, mat=RED).path([(X(-.22) + .008, -.236, .036), (X(-.2) + .008, -.200, .046)], .009, .006, bone=0, mat=BLUE); spine(A, -.115, -.480, 9)
    return A, D, K
S, BN, ID, disp = ape(True)
def cap(name, tris):
    """The face of one side of one cut, plus a little of the way in behind the edge."""
    k, side = name[:-1], 1 if name[-1] == '+' else -1; key = 'open' if k[:4] == 'flap' else k; fn = CUTS.get(key, lambda q, w=1: np.full(len(q), 1.)); A, D, K = inside(name); st = .0021 if k not in ('heart', 'gash') else .0012; opened, flap, lone = k == 'open', k[:4] == 'flap', k in ('heart', 'gash'); hs = -1 if k == 'flapl' else 1
    box = dict(neck=((-.13, -.15, -.06), (.13, .0, .20)), arml=((-.32, -.32, -.03), (-.13, -.14, .17)), armr=((.13, -.32, -.03), (.32, -.14, .17)), waist=((-.18, -.42, -.09), (.18, -.26, .21)), split=((-.17, -.60, -.13), (.09, -.02, .24)), open=((-.16, -.47, -.115), (.16, -.075, .165)), heart=((-.05, -.30, -.06), (.06, -.17, .05)), gash=((-.03, -.045, -.012), (.03, .045, .012)))[key]; lo, hi = map(np.array, box); n = np.ceil((hi - lo) / st).astype(int) + 1; far = .115 if opened else .07
    G = lo + np.stack(np.meshgrid(*[np.arange(m) for m in n], indexing='ij'), -1).reshape(-1, 3) * st; b = S.f(G); f = fn(G) * side; near = np.ones(len(G), bool) if lone else (b < (.05 if opened else .02)) & (np.abs(f) < far); g = np.full(len(G), 1.); q = G[near]; bq, fq = b[near], f[near]
    def solid(q, bq, fq, fine=0):
        if lone: return A.f(q)
        deep = ss(.002, .020, -bq); w = worley(q * V(21, 21, 21), 9); lump = (1 - np.minimum(w[:, 0] * 1.25, 1)) * .0045 * deep; body = np.maximum(bq + .0022, -(fq + (lump - .003) * deep * (1 if side < 0 else .5)))     # bundles of muscle, a little below the torn edge
        if flap: body = np.maximum(body, np.maximum(-(bq + .0165 + lump * .5), -f_seam(q) * hs))
        if len(D.q): d = D.f(q); body = np.maximum(body, np.minimum(-d, .02))
        if len(A.q): a = A.f(q) if opened else np.maximum(A.f(q), bq + .0045); body = np.minimum(body, np.maximum(a, -(fq + far + .005)))
        if len(K.q): body = np.maximum(body, np.minimum(-K.f(q), .02))
        return body
    g[near] = solid(q, bq, fq); g = g.reshape(n); P, I, _, _ = measure.marching_cubes(g.astype('f4'), 0., spacing=(st,) * 3); P = P + lo; I = I[:, ::-1] if _wind_(P, I, g, lo, st) < 0 else I
    lab = _comp(len(P), I); c = np.bincount(lab[I[:, 0]]); I = I[np.isin(lab[I[:, 0]], np.where(c > 200)[0])]; t = P[I].mean(1); dp = fn(t) * side; sf = S.f(t)
    keep = np.ones(len(I), bool) if lone else (dp < .030) & (sf < .06) & ((sf < -.004) | (dp < .012)) & (t[:, 1] < -.100) | (sf < -.008) & (dp < far - .009) if opened else (sf < -.0045) | (dp < .010) | (np.abs(f_seam(t)) < .010) if flap else (dp < .034) | (sf < -.010) & (dp < .064); I = I[keep]; P, I = _compact2(P, I); P, I = simplify(P, I, tris)
    # colours: a dark edge, a pale layer, then muscle; and whatever is set into it
    AO = lambda q: solid(q, S.f(q), fn(q) * side)
    pale = lambda q, k_: np.minimum((lambda z: z[:, 1] - z[:, 0])(worley(q * k_, 6)) * 3, 1)
    def shade(q, nn, x):
        bq = S.f(q); fq = fn(q) * side; w = worley(q * 21, 9); st_ = np.abs(fbm(q * V(1, 1, 1), 120, 2, 31)); edge = np.minimum((w[:, 1] - w[:, 0]) * 3.0, 1); a_ = A.f(q) if len(A.q) else np.ones(len(q)); d_ = D.f(q) if len(D.q) else np.ones(len(q)); bore = ss(.0008, -.0016, K.f(q)) if len(K.q) else np.zeros(len(q)); on = ss(.0030, .0005, a_); mat = np.zeros(len(q), int)
        if len(A.q): Q = A.Q(); mat = Q[np.argmin(prims(Q, q), 1), 4].astype(int)
        grain = worley(q * 92, 15)[:, 0]; h = -ss(.30, .0, edge) * .0007 * (1 - on) - grain * .0005 * (1 - on) + fbm(q, 60, 2, 7) * .00012 - (ss(.5, .0, pale(q, 70)) * .0005 * on * np.isin(mat, (LUNG, GUT, OCHRE)))
        if x.get('height'): return h
        if k == 'gash': return lerp(lerp(col('8f2a28'), col('5a1214'), (mat == MARROW).astype(float)[:, None]), col('1c0406'), (ss(.0085, .004, np.hypot(q[:, 0], q[:, 1] * .36))[:, None])), np.full(len(q), .3), np.zeros(len(q)), np.zeros(len(q)), h
        # muscle the way a good model shows it: bundles with fine fibres in them and a thin pale skin around each; then a clean band of fat; then the hide
        m = lerp(col('7f2426'), col('a93a36'), ss(-.35, .55, fbm(q, 14, 2, 5) + (w[:, 0] - .4) * -.9)[:, None]); m = lerp(m, col('c4574c'), (ss(.55, .10, grain) * .34)[:, None]); m = lerp(m, col('dba091'), (ss(.13, .03, edge) * .62)[:, None]); ro = .42 + .06 * st_
        hollow = ss(.004, -.002, d_) * (1 - on); m = lerp(m, col('5b181b' if opened else '3a0b10'), (hollow * .75)[:, None]); m = lerp(m, col('b98078'), (hollow * ss(.10, .02, edge) * .4)[:, None]); skin = -bq + .0016 * fbm(q, 60, 2, 12); fat = ss(.0145, .0128, skin) * (fq < .02) * (1 - hollow) * (1 - on) * (not lone) * (ss(-.0155, -.0135, bq) if flap else 1)
        m = lerp(m, lerp(col('eec798'), col('d9a566'), ss(.1, .7, worley(q * 130, 8)[:, 0])[:, None]), fat[:, None]); ro = lerp(ro, .40, fat); rim = ss(.0054, .0044, -bq + .0006 * fbm(q, 90, 2, 13)) * (1 - on) * (not lone); m = lerp(m, col('4a1a14'), rim[:, None]); ro = lerp(ro, .55, rim)
        for i, (c_, r_) in PAINT.items():
            k_ = on * (mat == i); 
            if k_.max() <= 0: continue
            cc = col(c_) * (.90 + .16 * fbm(q, 40, 2, 40 + i))[:, None]
            if i == BONE: cc = lerp(cc, col('b5472f'), (ss(.012, -.004, a_ + .010 * (1 - ss(-.2, .5, fbm(q, 30, 3, 44)))) * .0)[:, None]); cc = lerp(cc, col('a4553f'), (ss(.15, .55, fbm(q, 24, 3, 45)) * .35)[:, None])
            if i == LUNG: cc = cc * (.74 + .26 * pale(q, 70))[:, None]; cc = lerp(cc, col('8d4a55'), (ss(.1, .6, fbm(q, 22, 2, 61)) * .4)[:, None])
            if i == GUT: cc = lerp(cc, col('a8404a'), (ss(.16, .03, pale(q, 34)) * .55)[:, None])      # fine veins
            if i == HEART: cc = lerp(cc, col('d9b36e'), (ss(.25, .6, fbm(q, 26, 2, 63)) * .30)[:, None])
            if i in (PLUM, OCHRE): cc = cc * (.86 + .14 * pale(q, 46))[:, None]
            m = lerp(m, cc, k_[:, None]); ro = lerp(ro, r_, k_)
        m = lerp(m, col('26070b'), (bore * .9)[:, None]); return m * (.42 + .58 * x['ao'])[:, None], ro, np.zeros(len(q)), np.zeros(len(q)), h
    class Inner:      # what the texture baker asks for: distance, slope and shadow of the real cut surface
        f = staticmethod(AO)
        def grad(s, P, e=9e-4): g = np.stack([AO(P + d) - AO(P - d) for d in np.eye(3) * e], 1); return g / np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9)
    inner = Inner(); inner.reach = .040 if opened else .022
    return Part(P, I, shade, sculpt=inner, weights=lambda q: skin_from(S, q, .011), group='c_' + name)
def _wind_(P, I, g, lo, st):
    """+1 when triangles face away from the inside of the field."""
    a, b, c = P[I[:, 0]], P[I[:, 1]], P[I[:, 2]]; n = np.cross(b - a, c - a); l = np.linalg.norm(n, axis=1); k = l > 1e-9; m, n = ((a + b + c) / 3)[k], (n / np.maximum(l, 1e-12)[:, None])[k]; s = lambda p: ndi.map_coordinates(g, ((p - lo) / st).T, order=1, mode='nearest'); return float(np.sign((s(m + n * st) - s(m - n * st)).sum()))
import sdf as _s
_comp = _s._components
def ao_any(sc, P, N, scale):
    """Shadow in the hollows of a cut, from its own distance field."""
    if not hasattr(sc, 'q'):
        o = np.zeros(len(P)); rng = np.random.default_rng(4); tot = 0
        for k in range(6):
            d = rng.normal(size=3); d /= np.linalg.norm(d); D = N + d * .85; D /= np.linalg.norm(D, axis=1, keepdims=True)
            for h in (.35, 1.): r = getattr(sc, 'reach', .022) * h; o += np.clip(sc.f(P + D * r + N * .001) / r, 0, 1); tot += 1
        return np.clip(o / tot * 1.3, 0, 1)
    return _ao(sc, P, N, scale)
_ao, _s.ao_sdf = _s.ao_sdf, ao_any
CAPS = {'open-': 6200, 'flapl+': 1500, 'flapr+': 1500, 'heart+': 700, 'gash+': 260, 'neck+': 1500, 'neck-': 1500, 'arml+': 900, 'arml-': 900, 'armr+': 900, 'armr-': 900, 'waist-': 1900, 'waist+': 1900, 'split+': 2300, 'split-': 2700}

def shells():
    h, M, L = load(); out = []
    for lod, I in enumerate(L):
        m, hd, rest = cut(M, I, CUTS['neck']); G = dict(head=hd)
        for a in ('arml', 'armr'): m, G[a], rest = cut(m, rest, CUTS[a])
        G['torso'] = rest; m, G['lower'], G['upper'] = cut(m, rest, CUTS['waist']); m, G['left'], G['right'] = cut(m, rest, CUTS['split']); m, front_, G['gaped'] = cut(m, rest, CUTS['open']); m, G['flapr'], G['flapl'] = cut(m, front_, f_seam); out.append((m, G)); print('shell', lod, {k: len(v) for k, v in G.items()}, flush=True)
    return h, out
if __name__ == '__main__':
    dst = sys.argv[1]; made = os.path.exists(os.path.join(OUT, dst, 'innards.msh'))      # what is inside does not depend on the outside; delete innards.msh to sculpt it again
    if not made: parts = [cap(n, t) for n, t in CAPS.items()]; print({p.group: len(p.I) for p in parts}, flush=True); build('innards', parts, BN, {}, 2048, (1, .40, .14), ao=.02, out=dst if dst[0] != '/' else os.path.relpath(dst, OUT))
    h, L = shells(); d = dst if dst[0] == '/' else f'{OUT}/{dst}'; Z = {}
    for l, (m, G) in enumerate(L):
        W_ = m['W']; top = np.argsort(-W_, 1)[:, :4]; w4 = np.take_along_axis(W_, top, 1); w4 /= w4.sum(1, keepdims=True); q8 = np.round(w4 * 255).astype(int); q8[:, 0] += 255 - q8.sum(1); near = lambda f: np.clip(1 - np.abs(f) / .060, 0, 1); P = m['P']
        below = np.clip(.5 - f_neck(P) / .03, 0, 1); soak = np.stack([near(f_neck(P)) * np.clip((.145 - np.abs(P[:, 0])) / .035, 0, 1), np.maximum(near(f_arm(P, -1)), near(f_arm(P, 1))), near(f_waist(P)) * (np.abs(P[:, 0]) < .22), np.maximum(near(f_split(P)) * (np.abs(P[:, 0]) < .3) * below, near(f_open(P)) * (P[:, 2] < .05))], 1)
        Z.update({f'p{l}': P.astype('f4'), f'n{l}': (m['N'] / np.maximum(np.linalg.norm(m['N'], axis=1, keepdims=True), 1e-9)).astype('f4'), f'u{l}': m['uv'].astype('f4'), f'bi{l}': top.astype('u1'), f'bw{l}': q8.astype('u1'), f'c{l}': np.round(soak * 255).astype('u1')}); Z.update({f'i{l}_{k}': v.astype('u2') for k, v in G.items()})
    np.savez_compressed(f'{d}/torn.npz', **Z); print('torn.npz', os.path.getsize(f'{d}/torn.npz') // 1000, 'kB')
