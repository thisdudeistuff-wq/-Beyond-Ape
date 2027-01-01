"""What the party games bring along: the machine in the lobby they start from, the lava, the thing that ticks, and the ring that lights up."""
import numpy as np
from PIL import Image, ImageFilter
from ub import *
from levels import shader, tex3
import machines as MC, pieces as PC, textures as X
def skin():
    """Baked potato: rough brown skin with darker eyes and a few burnt places."""
    n = 256; r = np.random.default_rng(8); soft = lambda k: np.asarray(Image.fromarray((r.random((k, k)) * 255).astype('u1')).resize((n, n), Image.BICUBIC), 'f8') / 255
    a = soft(9) * .5 + soft(40) * .3 + soft(128) * .2; c = np.array((.56, .37, .20)) * (.62 + .70 * a)[..., None]; e = np.zeros((n, n)); y, x = np.mgrid[0:n, 0:n]
    for _ in range(16): u, v, s = r.integers(n), r.integers(30, n - 30), r.uniform(4, 9); dx = np.minimum(np.abs(x - u), n - np.abs(x - u)); e = np.maximum(e, np.exp(-((dx / s) ** 2 + ((y - v) / (s * .55)) ** 2)))
    burnt = np.clip((soft(6) - .62) * 5, 0, 1)[..., None]; c = c * (1 - .62 * e[..., None]) * (1 - .70 * burnt); return Image.fromarray((np.clip(c, 0, 1) * 255).astype('u1'))
def lumpy(P): q = P / np.array((.150, .118, .118)); return P * (1 + .07 * np.sin(q[..., 0:1] * 4.1 + 1) * np.cos(q[..., 1:2] * 3.3) + .05 * np.sin(q[..., 2:3] * 5.2 + 2))
def build():
    F = MeshFile(f'{BASE}/Art/Meshes/Contest.asset'); Q = MC.Q; Form = MC.Form; T = X.T; ref = lambda f, n: PC.flat(F, n, f.P, f.N, f.U, f.I); r = {}
    c = lambda n, m, tint, rough=0, metal=0, glow=(0, 0, 0): material(f'{BASE}/Art/Materials/Contest/{n}.mat', shader('Character'), m, dict(_RoughnessOffset=rough, _MetallicOffset=metal, _Rim=.1), dict(_BaseColor=(*tint, 1), _EmissionColor=(*glow, 1)))
    glass = lambda n: material(f'{BASE}/Art/Materials/Signs/{X.pascal(n)}.mat', shader('Glow'), dict(_BaseMap=tex(f'{T}/Signs/{X.pascal(n)}.png')), dict(_Kind=0), {}, keywords=['_KIND_PLAIN']); coat = lambda n, k: c(n, tex3(T + '/Surfaces/PaintMetal'), k, -.12, .05)
    q = dict(cream=c('Cream Paint', tex3(T + '/Surfaces/PaintMetal'), (1.25, 1.02, .70), -.22, 0), trim=c('Bright Trim', tex3(T + '/Surfaces/PaintMetal'), (1.10, .74, .30), -.34, .85), bulb=c('Bulbs', {}, (.9, .6, .3), 0, 0, (3.4, 1.7, .55)), ring=c('Lit Ring', {}, (.8, .5, .1), 0, 0, (2.6, 1.25, .16)), potato=c('Potato', dict(_BaseMap=tex(PC.put(skin(), f'{T}/Props/Potato', wrap=0, aniso=2, android=50))), (1, 1, 1), .10, -1), spark=c('Spark', {}, (1, .8, .4), 0, 0, (6, 3.6, 1.2)),
        sign=material(f'{BASE}/Art/Materials/Signs/Partygames.mat', shader('Glow'), dict(_BaseMap=tex(f'{T}/Signs/Partygames.png')), dict(_Kind=0), {}, keywords=['_KIND_PLAIN']), lava=material(f'{BASE}/Art/Materials/Water/Lava.mat', shader('Lava'), {}, dict(_Speed=1), dict(_Crust=(.030, .012, .009, 1), _Hot=(1.9, .34, .028, 1), _White=(3.0, 1.55, .36, 1))))
    # ---- the machine: a round-shouldered cabinet, like something from a seaside arcade. The wall is at z = 0 and whoever plays stands at negative z.
    f = Form(1.1).box((0, 1.56, -.21), (2.62, 2.66, .42), .05).box((0, .12, -.27), (2.78, .24, .54), .03).box((0, 3.06, -.23), (2.78, .50, .46), .07)
    r['body'] = ref(f, 'Party Cabinet'); f = Form(1.0)
    for s in (-1, 1): f.turn((s * 1.31, .24, -.30), (0, 1, 0), [(0, 0), (.115, 0), (.115, .05), (.085, .08), (.085, 2.46), (.115, 2.49), (.115, 2.56), (0, 2.56)], 22)
    f.box((0, .34, -.45), (2.30, .08, .07), .015); r['pillars'] = ref(f, 'Party Pillars'); f = Form(.8)
    for y, h in ((.565, .05), (2.485, .05)): f.box((0, y, -.435), (2.42, h, .06), .014)
    for s in (-1, 1): f.box((s * 1.20, 1.525, -.435), (.05, 1.92, .06), .014)
    for y in (2.85, 3.27): f.box((0, y, -.475), (2.62, .035, .045), .01)
    for s in (-1, 1): f.turn((s * 1.39, 3.06, -.23), (s, 0, 0), [(0, 0), (.13, 0), (.13, .02), (.10, .035), (.05, .04), (.05, .055), (0, .06)], 22)
    r['trim'] = ref(f, 'Party Trim'); B = [Form(.3), Form(.3)]; k = 0
    dome = lambda f, p: f.turn(p, (0, 0, -1), [(.026, 0), (.024, .012), (.015, .021), (0, .025)], 10)
    for i in range(21): dome(B[i % 2], (-1.23 + i * .123, 3.27, -.497)); dome(B[(i + 1) % 2], (-1.23 + i * .123, 2.85, -.497))
    for i in range(17):
        for s in (-1, 1): dome(B[(i + (s > 0)) % 2], (s * 1.20, .64 + i * .1107, -.465))
    for i, b in enumerate(B): r['bulbs', i] = ref(b, f'Party Bulbs {i + 1}')
    q['stand'] = [(coat('Mustard Paint', (.98, .56, .06)), glass('pg_simon')), (coat('Green Paint', (.07, .50, .16)), glass('pg_light')), (coat('Orange Paint', (1.15, .27, .03)), glass('pg_lava')), (coat('Plum Paint', (.52, .08, .26)), glass('pg_potato'))]
    q['lair'] = [(coat(n, k), glass(g)) for n, k, g in (('Burnt Iron', (.150, .062, .034), 'lh_one'), ('Dried Red Paint', (.185, .022, .020), 'lh_two'), ('Sick Green Paint', (.060, .105, .030), 'lh_inf'), ('Bruise Paint', (.070, .040, .125), 'lh_shape'))]
    # ---- a paper hat, for guests who have been sitting there for a while. Its rim is at y = 0.
    A = [Form(.12), Form(.12)]; k = 14; top = .205
    for i in range(k):
        for j in range(8):
            a0, a1, h0, h1 = 2 * np.pi * i / k, 2 * np.pi * (i + 1) / k, j / 8, (j + 1) / 8; P = np.array([(np.sin(a) * .074 * (1 - h) + 0., top * h, np.cos(a) * .074 * (1 - h)) for a, h in ((a0, h0), (a1, h0), (a1, h1), (a0, h1))]); N = np.array([(np.sin(a), .36, np.cos(a)) for a in (a0, a1, a1, a0)]); N /= np.linalg.norm(N, axis=1, keepdims=True)
            A[(j + (i * 2 // k)) % 2].tri(P, N, np.array([(a0, h0), (a1, h0), (a1, h1), (a0, h1)]) * .3, [(0, 1, 2), (0, 2, 3)] if h1 < 1 else [(0, 1, 2)])
    b = ball((.022, .022, .022), 12, 8, None); r['hat'] = [ref(A[0], 'Party Hat Stripes 1'), ref(A[1], 'Party Hat Stripes 2'), ref(b, 'Party Hat Tuft')]; q['hat'] = [c('Paper Red', {}, (.62, .06, .10), .5, -1), c('Paper Cream', {}, (.80, .72, .52), .5, -1)]
    # ---- the potato: strapped to a clock, with a fuse out of the top
    r['potato'] = ref(ball((.150, .118, .118), 24, 15), 'Potato'); f = Form(.25)
    for x in (-.055, .055): f.turn((x - .011, 0, 0), (1, 0, 0), [(.110, 0), (.127, 0), (.127, .022), (.110, .022)], 26)
    f.box((0, .010, -.122), (.150, .080, .040), .010); r['strap'] = ref(f, 'Potato Straps'); f = Form(.2).turn((-.040, .012, -.140), (0, 0, -1), [(.028, 0), (.028, .009), (.024, .012), (0, .012)], 18); r['dial'] = ref(f, 'Potato Dial'); f = Form(.2); p = [np.array((.012 * np.sin(u * 5), .108 + .085 * u, .020 * np.sin(u * 4 + 1) - .016)) for u in np.linspace(0, 1, 8)]
    for a, b in zip(p, p[1:]): f.turn(a, b - a, [(.0075, -.002), (.0075, float(np.linalg.norm(b - a)) + .002)], 8)
    r['fuse'] = ref(f, 'Potato Fuse'); r['tip'] = tuple(float(v) for v in p[-1]); r['spark'] = ref(ball((.017, .017, .017), 12, 8, None), 'Fuse Spark')
    # ---- the ring: a thin line of light just over the painted one
    a = np.linspace(0, 2 * np.pi, 97); P = np.concatenate([np.stack([np.sin(a) * R, np.full(97, .016), np.cos(a) * R], -1) for R in (4.00, 4.16)]); r['ring'] = PC.flat(F, 'Lit Ring', P, np.tile([0, 1., 0], (len(P), 1)), np.stack([np.tile(a, 2), np.repeat([0, 1.], 97)], -1), [v for i in range(96) for v in (i, i + 97, i + 1, i + 1, i + 97, i + 98)])
    # ---- the lava: a sheet that can move, and four sides, so that it looks full from the next room
    w, d, n, m = 28., 28., 44, 44; x, z = np.meshgrid(np.linspace(-w / 2, w / 2, n + 1), np.linspace(-d / 2, d / 2, m + 1)); P = np.stack([x, 0 * x, z], -1).reshape(-1, 3); N = np.tile([0, 1., 0], (len(P), 1)); I = [v for j in range(m) for i in range(n) for a_ in (j * (n + 1) + i,) for v in (a_, a_ + n + 1, a_ + 1, a_ + 1, a_ + n + 1, a_ + n + 2)]; P, N = P.tolist(), N.tolist()
    for (x0, z0), (x1, z1) in (((-w / 2, -d / 2), (w / 2, -d / 2)), ((w / 2, -d / 2), (w / 2, d / 2)), ((w / 2, d / 2), (-w / 2, d / 2)), ((-w / 2, d / 2), (-w / 2, -d / 2))): o = len(P); g = np.array((z1 - z0, 0, x0 - x1)); g = g / np.linalg.norm(g); P += [[x0, 0, z0], [x1, 0, z1], [x0, -6.2, z0], [x1, -6.2, z1]]; N += [g.tolist()] * 4; I += [o, o + 1, o + 2, o + 1, o + 3, o + 2]
    r['lava'] = PC.flat(F, 'Lava', P, N, np.array(P)[:, [0, 2]], I); 
    # ---- it also comes down the walls of the crater, without end
    n = 12; P = [[(k % 2 - .5), .5 - k // 2 / n, -.045 * np.cos((k // 2) * 1.3)] for k in range(2 * n + 2)]; P = [[x_ * (1 + .10 * np.sin(y_ * 17)), y_, z_] for x_, y_, z_ in P]; r['fall'] = PC.flat(F, 'Lava Fall', P, [[0, 0, -1.]] * len(P), [[p[0], p[1]] for p in P], [v for k in range(n) for v in (2 * k, 2 * k + 1, 2 * k + 2, 2 * k + 1, 2 * k + 3, 2 * k + 2)])
    # ---- one glass of Simon's wheel, a bit in front of the one that is painted into the map
    def pane(a0, a1, r0, r1): a = np.linspace(a0, a1, 15); P = [[-np.cos(t) * R_, np.sin(t) * R_, -.057] for R_ in (r0, r1) for t in a]; return P, [v for i in range(14) for v in (i, i + 15, i + 1, i + 1, i + 15, i + 16)]
    from levels import Lvl; S = Lvl('simon'); m = S.h['markers']; W = np.array(S.pos(m['wheel'][0]['pos'])); PANE = ((.10, 1.0, .22), (1.0, .06, .04), (1.0, .72, .06), (.10, .30, 1.0)); r['wheel'] = tuple(W)
    for v in m['pane']: P, I = pane(v['a0'], v['a1'], v['r0'], v['r1']); k = v['slot']; r['pane', k] = PC.flat(F, f'Wheel Glass {k + 1}', P, [[0, 0, -1.]] * len(P), [[0, 0]] * len(P), I); q['pane', k] = c(f'Wheel Glass {k + 1}', {}, tuple(.6 * u for u in PANE[k]), 0, 0, tuple(1.5 * u for u in PANE[k]))
    # ---- all the red glasses of the street in one piece, and the amber ones, and the green ones
    S = Lvl('street')
    for k, (n_, col) in enumerate((('Red', (1.0, .035, .02)), ('Amber', (1.0, .46, .03)), ('Green', (.06, 1.0, .30)))):
        P, N, U, I = [], [], [], []
        for v in S.h['markers']['signal']:
            if v['lamp'] != k: continue
            o = np.array(S.pos(v['pos'])); t = -v.get('yaw', 0); R_ = np.array([qrot(yaw(t), e) for e in ((1, 0, 0), (0, 1, 0), (0, 0, 1))]); a = np.linspace(0, 2 * np.pi, 19)[:-1]; b = len(P); ring_ = [o + (R_[0] * np.cos(u) + R_[1] * np.sin(u)) * v['r'] for u in a]; P += [o - R_[2] * v['r'] * .22] + [p.tolist() for p in ring_]; N += [(-R_[2]).tolist()] * 19; U += [[0, 0]] * 19; I += [w_ for i in range(18) for w_ in (b, b + 1 + (i + 1) % 18, b + 1 + i)]
        r['lamp', k] = PC.flat(F, f'{n_} Glasses', P, N, U, I); q['lamp', k] = c(f'{n_} Glass', {}, tuple(.6 * u for u in col), 0, 0, tuple(1.15 * u for u in col))
    F.save(); return r, q
def ball(rad, n, m, squeeze=lumpy):
    """A round thing with one whole picture wrapped around it."""
    f = MC.Form(1.); a, b = np.meshgrid(np.linspace(0, 2 * np.pi, n + 1), np.linspace(0, np.pi, m + 1)); s = np.stack([np.sin(b) * np.cos(a), -np.cos(b), np.sin(b) * np.sin(a)], -1); P = s * np.asarray(rad); P = squeeze(P) if squeeze else P
    du, dv = np.gradient(P, axis=1), np.gradient(P, axis=0); du[:, 0] = du[:, -1] = (P[:, 1] - P[:, -2]) / 2; N = np.cross(du, dv); l = np.linalg.norm(N, axis=-1, keepdims=True); N = np.where(l > 1e-9, N / np.maximum(l, 1e-9), s); N = np.where((N * s).sum(-1, keepdims=True) < 0, -N, N); N[0], N[-1] = s[0], s[-1]
    f.tri(P.reshape(-1, 3), N.reshape(-1, 3), np.stack([a / (2 * np.pi), b / np.pi], -1).reshape(-1, 2), [(j * (n + 1) + i + u, j * (n + 1) + i + v, j * (n + 1) + i + w) for j in range(m) for i in range(n) for u, v, w in ((0, 1, n + 1), (1, n + 2, n + 1))]); return f
