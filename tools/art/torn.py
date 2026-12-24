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
CUTS = dict(neck=f_neck, arml=lambda q, w=1: f_arm(q, -1, w), armr=lambda q, w=1: f_arm(q, 1, w), waist=f_waist, split=f_split)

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
BONE, DISC, LUNG, HEART, PLUM, OCHRE, PIPE, RED, BLUE = range(1, 10)
PAINT = {BONE: ('e9dcc0', .42), DISC: ('9fb3b8', .40), LUNG: ('c98a8e', .46), HEART: ('8e1f26', .30), PLUM: ('6b3a4a', .38), OCHRE: ('b9854c', .42), PIPE: ('d9b9a8', .40), RED: ('b3202a', .34), BLUE: ('4c5f8c', .36)}
def spine(A, y0, y1, n, z=None, r=.024):
    """Rounded blocks with pale discs between them and a stub at the back of each."""
    for i in range(n):
        t = (i + .5) / n; y = y0 + (y1 - y0) * t; zz = .128 + .020 * math.sin((y + .5) * 7) if z is None else z; h = abs(y1 - y0) / n; A.ell((0, y, zz), (r, h * .40, r * .82), .003, 0, BONE).ell((0, y, zz + r * 1.1), (r * .32, h * .28, r * .8), .008, 0, BONE).ell((0, y + h * .5 * np.sign(y1 - y0), zz), (r * .86, h * .20, r * .70), .001, 0, DISC)
        for s in (-1, 1): A.ell((s * r * 1.05, y, zz + r * .45), (r * .62, h * .24, r * .30), .007, 0, BONE)
def inside(k):
    """Shapes set into the cut, and shapes scooped out of it."""
    A, D, K = Sculpt(), Sculpt(), Sculpt()
    if k in ('neck+', 'neck-'):
        s = 1 if k == 'neck-' else -1; y = -.070; spine(A, y - .024 + s * .006, y + .024 + s * .006, 1, .128, .026); A.path([(0, y - .03, .040), (0, y + s * .016 + .0, .040)], .0165, .002, bone=0, mat=PIPE); K.path([(0, y - .03, .040), (0, y + .04, .040)], .0105, .003, bone=0); K.path([(0, y - .04, .147), (0, y + .05, .147)], .006, .002, bone=0)
        for x in (-1, 1): A.path([(x * .036, y - .03, .058), (x * .036, y + s * .010, .058)], .0080, .002, bone=0, mat=RED).path([(x * .055, y - .03, .068), (x * .055, y + s * .006, .068)], .0075, .002, bone=0, mat=BLUE); K.path([(x * .036, y - .03, .058), (x * .036, y + .05, .058)], .0042, .001, bone=0).path([(x * .055, y - .03, .068), (x * .055, y + .05, .068)], .0040, .001, bone=0)
    elif k[:3] == 'arm':
        s = -1 if k[3] == 'l' else 1; d = V(s * U, -U, 0); sh = V(s * .19, -.19, .07); c = sh + d * .090
        if k[4] == '+': A.cone(c + d * .05, c - d * .010, .0150, .0165, .004, 0, BONE).ell(c - d * .030, (.0255,) * 3, .010, 0, BONE)
        else: A.ell(c - d * .014, (.034,) * 3, .003, 0, BONE); D.ell(c + d * .010, (.0285,) * 3, .003, 0)
        t = V(0, 0, 1); p = np.cross(d, t); q = c + p * .030 + t * .012; A.path([q - d * .03, q + d * (.014 if k[4] == '-' else -.012)], .0072, .002, bone=0, mat=RED); K.path([q - d * .04, q + d * .04], .0036, .001, bone=0); q = c + p * .026 - t * .016; A.path([q - d * .03, q + d * (.010 if k[4] == '-' else -.010)], .0064, .002, bone=0, mat=BLUE); K.path([q - d * .04, q + d * .04], .0032, .001, bone=0)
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
    k, side = name[:-1], 1 if name[-1] == '+' else -1; key = {'neck': 'neck', 'arml': 'arml', 'armr': 'armr', 'waist': 'waist', 'split': 'split'}[k]; fn = CUTS[key]; A, D, K = inside(name); st = .0021
    box = dict(neck=((-.13, -.15, -.06), (.13, .0, .20)), arml=((-.32, -.32, -.03), (-.13, -.14, .17)), armr=((.13, -.32, -.03), (.32, -.14, .17)), waist=((-.18, -.42, -.09), (.18, -.26, .21)), split=((-.17, -.60, -.13), (.09, -.02, .24)))[key]; lo, hi = map(np.array, box); n = np.ceil((hi - lo) / st).astype(int) + 1
    G = lo + np.stack(np.meshgrid(*[np.arange(m) for m in n], indexing='ij'), -1).reshape(-1, 3) * st; b = S.f(G); f = fn(G) * side; near = (b < .02) & (np.abs(f) < .07); g = np.full(len(G), 1.); q = G[near]; bq, fq = b[near], f[near]
    def solid(q, bq, fq, fine=0):
        deep = ss(.002, .020, -bq); w = worley(q * V(21, 21, 21), 9); lump = (1 - np.minimum(w[:, 0] * 1.25, 1)) * .011 * deep; body = np.maximum(bq + .0022, -(fq + (lump - .006) * deep * (1 if side < 0 else .5)))     # bundles of muscle, a little below the torn edge
        if len(D.q): d = D.f(q); body = np.maximum(body, np.minimum(-d, .02))
        if len(A.q): a = np.maximum(A.f(q), bq + .0045); body = np.minimum(body, np.maximum(a, -(fq + .075)))
        if len(K.q): body = np.maximum(body, np.minimum(-K.f(q), .02))
        return body
    g[near] = solid(q, bq, fq); g = g.reshape(n); P, I, _, _ = measure.marching_cubes(g.astype('f4'), 0., spacing=(st,) * 3); P = P + lo; I = I[:, ::-1] if _wind_(P, I, g, lo, st) < 0 else I
    lab = _comp(len(P), I); c = np.bincount(lab[I[:, 0]]); I = I[np.isin(lab[I[:, 0]], np.where(c > 200)[0])]; t = P[I].mean(1); dp = fn(t) * side; I = I[(dp < .034) | (S.f(t) < -.010) & (dp < .064)]; P, I = _compact2(P, I); P, I = simplify(P, I, tris)
    # colours: a dark edge, a pale layer, then muscle; and whatever is set into it
    AO = lambda q: solid(q, S.f(q), fn(q) * side)
    def shade(q, nn, x):
        bq = S.f(q); fq = fn(q) * side; w = worley(q * 21, 9); st_ = np.abs(fbm(q * V(1, 1, 1), 120, 2, 31)); edge = np.minimum((w[:, 1] - w[:, 0]) * 3.0, 1); a_ = A.f(q) if len(A.q) else np.ones(len(q)); d_ = D.f(q) if len(D.q) else np.ones(len(q)); bore = ss(.0008, -.0016, K.f(q)) if len(K.q) else np.zeros(len(q)); on = ss(.0030, .0005, a_); mat = np.zeros(len(q), int)
        if len(A.q): Q = A.Q(); mat = Q[np.argmin(prims(Q, q), 1), 4].astype(int)
        h = -ss(.45, .0, edge) * .0011 * (1 - on) + fbm(q, 60, 2, 7) * .00014
        if x.get('height'): return h
        m = lerp(col('862a2c'), col('a83c3a'), ss(-.35, .55, fbm(q, 14, 2, 5) + (w[:, 0] - .4) * -.9)[:, None]); m = lerp(m, col('b85650'), (ss(.18, .42, st_) * .14)[:, None]); m = lerp(m, col('5c191d'), (ss(.34, .02, edge) * .70)[:, None]); ro = .46 + .06 * st_
        hollow = ss(.004, -.002, d_) * (1 - on); m = lerp(m, col('3a0b10'), (hollow * .75)[:, None]); fat = ss(.0165, .0125, -bq + .0025 * fbm(q, 60, 2, 12)) * (fq < .02) * (1 - hollow); m = lerp(m, col('e6b98a'), fat[:, None]); ro = lerp(ro, .46, fat); rim = ss(.0056, .0040, -bq + .0010 * fbm(q, 90, 2, 13)); m = lerp(m, col('34100d'), rim[:, None]); ro = lerp(ro, .55, rim)
        for i, (c_, r_) in PAINT.items():
            k_ = on * (mat == i); 
            if k_.max() <= 0: continue
            cc = col(c_) * (.90 + .16 * fbm(q, 40, 2, 40 + i))[:, None]
            if i == BONE: cc = lerp(cc, col('b5472f'), (ss(.012, -.004, a_ + .010 * (1 - ss(-.2, .5, fbm(q, 30, 3, 44)))) * .0)[:, None]); cc = lerp(cc, col('a4553f'), (ss(.15, .55, fbm(q, 24, 3, 45)) * .35)[:, None])
            if i == LUNG: v = np.minimum((lambda z: z[:, 1] - z[:, 0])(worley(q * 70, 6)) * 3, 1); cc = cc * (.78 + .22 * v)[:, None]
            m = lerp(m, cc, k_[:, None]); ro = lerp(ro, r_, k_)
        m = lerp(m, col('26070b'), (bore * .9)[:, None]); return m * (.42 + .58 * x['ao'])[:, None], ro, np.zeros(len(q)), np.zeros(len(q)), h
    class Inner:      # what the texture baker asks for: distance, slope and shadow of the real cut surface
        f = staticmethod(AO)
        def grad(s, P, e=9e-4): g = np.stack([AO(P + d) - AO(P - d) for d in np.eye(3) * e], 1); return g / np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9)
    return Part(P, I, shade, sculpt=Inner(), weights=lambda q: skin_from(S, q, .011), group='c_' + name)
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
            for h in (.35, 1.): r = .022 * h; o += np.clip(sc.f(P + D * r + N * .001) / r, 0, 1); tot += 1
        return np.clip(o / tot * 1.3, 0, 1)
    return _ao(sc, P, N, scale)
_ao, _s.ao_sdf = _s.ao_sdf, ao_any
CAPS = {'neck+': 1500, 'neck-': 1500, 'arml+': 900, 'arml-': 900, 'armr+': 900, 'armr-': 900, 'waist-': 1900, 'waist+': 1900, 'split+': 2300, 'split-': 2700}

def shells():
    h, M, L = load(); out = []
    for lod, I in enumerate(L):
        m, hd, rest = cut(M, I, CUTS['neck']); G = dict(head=hd)
        for a in ('arml', 'armr'): m, G[a], rest = cut(m, rest, CUTS[a])
        G['torso'] = rest; m, G['lower'], G['upper'] = cut(m, rest, CUTS['waist']); m, G['left'], G['right'] = cut(m, rest, CUTS['split']); out.append((m, G)); print('shell', lod, {k: len(v) for k, v in G.items()}, flush=True)
    return h, out
if __name__ == '__main__':
    dst = sys.argv[1]; made = os.path.exists(os.path.join(OUT, dst, 'innards.msh'))      # what is inside does not depend on the outside; delete innards.msh to sculpt it again
    if not made: parts = [cap(n, t) for n, t in CAPS.items()]; print({p.group: len(p.I) for p in parts}, flush=True); build('innards', parts, BN, {}, 1024, (1, .40, .14), ao=.02, out=dst if dst[0] != '/' else os.path.relpath(dst, OUT))
    h, L = shells(); d = dst if dst[0] == '/' else f'{OUT}/{dst}'; Z = {}
    for l, (m, G) in enumerate(L):
        W_ = m['W']; top = np.argsort(-W_, 1)[:, :4]; w4 = np.take_along_axis(W_, top, 1); w4 /= w4.sum(1, keepdims=True); q8 = np.round(w4 * 255).astype(int); q8[:, 0] += 255 - q8.sum(1); near = lambda f: np.clip(1 - np.abs(f) / .060, 0, 1); P = m['P']
        below = np.clip(.5 - f_neck(P) / .03, 0, 1); soak = np.stack([near(f_neck(P)) * np.clip((.145 - np.abs(P[:, 0])) / .035, 0, 1), np.maximum(near(f_arm(P, -1)), near(f_arm(P, 1))), near(f_waist(P)) * (np.abs(P[:, 0]) < .22), near(f_split(P)) * (np.abs(P[:, 0]) < .3) * below], 1)
        Z.update({f'p{l}': P.astype('f4'), f'n{l}': (m['N'] / np.maximum(np.linalg.norm(m['N'], axis=1, keepdims=True), 1e-9)).astype('f4'), f'u{l}': m['uv'].astype('f4'), f'bi{l}': top.astype('u1'), f'bw{l}': q8.astype('u1'), f'c{l}': np.round(soak * 255).astype('u1')}); Z.update({f'i{l}_{k}': v.astype('u2') for k, v in G.items()})
    np.savez_compressed(f'{d}/torn.npz', **Z); print('torn.npz', os.path.getsize(f'{d}/torn.npz') // 1000, 'kB')
