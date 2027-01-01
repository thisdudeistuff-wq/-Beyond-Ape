"""The finer things of the market: six pickaxes, padlocks and chains, the chess set, and what a checkmate needs. One picture holds every metal, so a whole tool is one draw call.

The picture has eight bands, each a different stuff; along a band it repeats for ever. Where its see-through part is 1 the colour of the owner comes in, and it glows with them.
"""
import numpy as np
from PIL import Image, ImageDraw
from uy import *
from levels import shader, tex3
import machines as MC, pieces as PC, stills as ST, textures as X
from machines import rx, rz
from arms import tube
FORGED, GROUND, BRASS, LEATHER, CRYSTAL, IRON, RUST, EMBER = range(8); BANDS = 8; KEPT = {}
V3 = lambda *a: np.array(a, 'f8')
def unit(v): v = np.asarray(v, 'f8'); return v / max(np.linalg.norm(v), 1e-9)
def ry(a): c, s = np.cos(a), np.sin(a); return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
class Form(MC.Form):
    """Every face lies inside the band that is set when it is made, its longer side along it."""
    zone, bands = FORGED, BANDS
    def to(s, z): s.zone = z; return s
    def tri(s, p, n, u, T):
        if s.zone is not None:
            u = np.array(u, 'f8'); e = np.ptp(u, axis=0); u = u[:, ::-1] if e[1] > e[0] * 1.02 else u; h = 1 / s.bands; m = h * .10; r = h - 2 * m; v = u[:, 1] - u[:, 1].min(); w = np.ptp(v); v = v * (r / w) if w > r else v + (r - w) / 2; u = np.c_[u[:, 0], s.zone * h + m + v]
        MC.Form.tri(s, p, n, u, T)
    def ref(s, name): KEPT[name] = (np.array(s.P), np.array(s.N), np.array(s.I), np.array(s.U)); return MC.Form.ref(s, name)

# ================================================================================================ the pictures
def noise(h, w, sy, sx, seed):
    """Soft noise that repeats, as rough as sy and sx pixels. From 0 to 1."""
    g = np.random.default_rng(seed).normal(size=(h, w)); fy, fx = np.fft.fftfreq(h)[:, None], np.fft.rfftfreq(w)[None]; r = np.fft.irfft2(np.fft.rfft2(g) * np.exp(-2 * np.pi ** 2 * ((fy * sy) ** 2 + (fx * sx) ** 2)), (h, w)); a, b = np.percentile(r, (1, 99)); return np.clip((r - a) / (b - a), 0, 1)
sm = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def bumps(H, k):
    gx = (np.roll(H, -1, 1) - np.roll(H, 1, 1)) * k; gy = np.gradient(H, axis=0) * k; n = np.dstack([-gx, gy, np.ones_like(H)]); n /= np.linalg.norm(n, axis=2)[..., None]; return pic(n * .5 + .5)
def pic(a): return Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('u1'))
def atlas():
    W, h = 1024, 128; C, A, H, R, M, O, E = (np.zeros((W, W, 3)), *(np.zeros((W, W)) for _ in range(6))); O[:] = 1; y, x = np.mgrid[0:h, 0:W]; row = lambda z: slice(W - (z + 1) * h, W - z * h); rgb = lambda g, c: g[..., None] * np.array(c)
    def lay(z, c, a, t, r, m, o=1, e=0): q = row(z); C[q], A[q], H[q], R[q], M[q], O[q], E[q] = c, a, t, r, m, o, e
    n = lambda sy, sx, s: noise(h, W, sy, sx, s)
    dents = np.zeros((h, W)); g = np.random.default_rng(3)                      # hammered: overlapping shallow dents, dark in the hollows, bright where it has been handled
    for _ in range(260): cx, cy, r = g.random() * W, g.random() * h, g.uniform(13, 26); d = np.hypot((x - cx + W / 2) % W - W / 2, (y - cy + h / 2) % h - h / 2) / r; dents = np.where(d < 1, np.maximum(dents * .55, (1 - d ** 2)), dents)
    f = n(1.1, 1.1, 1); g1 = n(9, 9, 2); wear = sm(.60, .86, n(3, 12, 4) * .6 + (1 - dents) * .4); lay(FORGED, rgb(.56 + .13 * f + .10 * g1 - .15 * dents + .28 * wear, (1, .99, .97)), 1 - .25 * wear, .5 * f * .25 - dents * .8, .50 + .16 * f - .20 * wear, .72 + .25 * wear, 1 - .35 * dents * (1 - wear), .35)
    s = n(1.0, 90, 5); t = n(.8, 26, 6); lay(GROUND, rgb(.66 + .20 * s + .09 * t, (.97, .985, 1)), .10, (s + .6 * t) * .7, .20 + .16 * t, 1.0, 1)
    k = (x % 64) / 64; v = y / h; zig = np.abs(((x + 0.) % 64) / 32 - 1); cut = np.exp(-((v - .30 - .40 * zig) / .030) ** 2) + np.exp(-((v - .16) / .022) ** 2) + np.exp(-((v - .84) / .022) ** 2) + np.exp(-(np.hypot((k - .5) * 64, (v - .36) * h) / 6) ** 2) + np.exp(-(np.hypot((k % 1 - 0) * 64, (v - .64) * h) / 6) ** 2); cut = np.clip(cut, 0, 1); b = n(1.2, 6, 7); lay(BRASS, rgb(1 - .74 * cut, (.90, .67, .30)) * (.80 + .24 * b)[..., None], 0, -cut * 1.6 + .12 * b, .26 + .18 * b + .25 * cut, 1 - .5 * cut, 1 - .6 * cut)
    p = (x % 85.333) / 85.333; seam = np.exp(-((p - .03) / .035) ** 2) + np.exp(-((p - 1.03) / .035) ** 2); st = ((np.abs(v - .5) < .36) & (np.abs(p - .14) < .018) & ((y // 8) % 2 == 0)).astype(float); cre = n(2.2, 1.4, 8); lay(LEATHER, rgb(.52 + .38 * cre - .36 * seam, (.47, .27, .155)) + rgb(st, (.42, .36, .24)), 0, .8 * np.sin(np.pi * p) ** .5 + .5 * cre + .5 * st, .62 + .18 * cre - .1 * st, 0, 1 - .6 * seam)
    V = np.minimum(np.abs(n(16, 30, 9) - .5), np.abs(n(10, 18, 10) - .5)) * 9; vein = np.exp(-V ** 2 * 3); cl = n(20, 44, 11); lay(CRYSTAL, rgb(.50 + .34 * cl + .5 * vein, (1, 1, 1)), 1 - .35 * vein, .3 * vein, .07 + .10 * (1 - cl), .12, 1, .45 + .55 * vein)
    i1 = n(1.3, 1.3, 12); i2 = n(14, 14, 13); w2 = sm(.72, .95, n(2, 20, 14)); lay(IRON, rgb(.13 + .07 * i1 + .06 * i2 + .24 * w2, (.97, .98, 1.02)), 0, .5 * i1, .46 + .2 * i1 - .16 * w2, .75, 1 - .2 * i2)
    ru = n(3, 3, 15); r2 = n(1, 1, 16); lay(RUST, rgb(.50 + .34 * r2 + .2 * ru, (.58, .29, .15)) * (.72 + .4 * ru)[..., None], .15, 1.3 * r2 * ru, .78 + .14 * r2, .15, .75 + .25 * r2)
    c1 = np.minimum(np.abs(n(9, 15, 17) - .5), np.abs(n(6, 10, 18) - .5) * 1.25) * 15; crack = np.exp(-c1 ** 2 * 2.4); halo = np.exp(-c1 ** 2 * .22); ob = n(8, 20, 19); lay(EMBER, rgb(.045 + .05 * ob, (1, .95, 1)) * (1 - crack)[..., None] + rgb(crack, (1, 1, 1)), np.maximum(crack, .0), -crack * 1.2, .12 + .22 * ob + .4 * crack, .25, 1 - .3 * halo * (1 - crack), np.clip(crack * 1.5 + halo * .16, 0, 1))
    T = X.T + '/Characters'; col = Image.fromarray((np.clip(np.dstack([C, A]), 0, 1) * 255 + .5).astype('u1'), 'RGBA'); q = [PC.put(col, f'{T}/ForgeColor', png=True, android=50), PC.put(bumps(H, 1.5), f'{T}/ForgeNormal', png=True, kind='normal', android=50), PC.put(pic(np.dstack([O, R, M])), f'{T}/ForgeMask', png=True, kind='data', android=60), PC.put(pic(np.dstack([E] * 3)).resize((512, 512), Image.LANCZOS), f'{T}/ForgeGlow', png=True, kind='data', android=60)]
    Form.look = (np.clip(C, 0, 1), np.clip(A, 0, 1), E); return dict(zip(('_BaseMap', '_BumpMap', '_MaskMap', '_EmissionMap'), map(tex, q)))
def board_art():
    """The top of the chess table: a walnut frame, a line of brass, and squares of polished stone."""
    from signs import font
    S = 1024; W = 1.22; px = S / W; c = .13 * px; o = (S - 8 * c) / 2; y, x = np.mgrid[0:S, 0:S]; gr = noise(S, S, 1.6, 120, 21); g2 = noise(S, S, 9, 260, 22); wood = np.dstack([.36 + .17 * gr + .08 * g2, .205 + .115 * gr + .05 * g2, .115 + .07 * gr + .03 * g2]); d = np.minimum(np.minimum(x, S - x), np.minimum(y, S - y)) * 1.; side = (np.minimum(x, S - x) < np.minimum(y, S - y)); wood = np.where(side[..., None], wood.transpose(1, 0, 2), wood); wood *= (1 - .4 * np.exp(-((np.abs(np.minimum(x, S - x) - np.minimum(y, S - y)) * 1.) / 2.2) ** 2) * (d < o))[..., None]
    i, j = np.floor((x - o) / c).astype(int), np.floor((y - o) / c).astype(int); inside = (i >= 0) & (i < 8) & (j >= 0) & (j < 8); dark = (i + j) % 2 == 1; u, v = (x - o) % c, (y - o) % c; C = wood; R = .30 + .14 * gr; M = np.zeros((S, S)); H = gr * .25
    def stone(seed, a, b, vein, k):
        out = np.zeros((S, S, 3)); big = [noise(S, S, 46, 46, seed + q) for q in range(2)]; fine = [noise(S, S, 7, 7, seed + 5 + q) for q in range(2)]; r = np.random.default_rng(seed); off = r.integers(0, S, (8, 8, 2)); ii, jj = np.clip(i, 0, 7), np.clip(j, 0, 7); yy, xx = (y + off[jj, ii, 0]) % S, (x + off[jj, ii, 1]) % S; l = big[0][yy, xx]; f = fine[0][yy, xx]; q = np.abs(l * .72 + f * .28 - .5) * 13; w = np.exp(-q ** 2 * 1.6) * (.35 + .65 * big[1][yy, xx]); base = np.array(a) * (1 - l[..., None]) + np.array(b) * l[..., None]; return base * (1 - w[..., None] * k) + np.array(vein) * w[..., None] * k
    L, D = stone(31, (.93, .88, .78), (.84, .76, .63), (.62, .48, .32), .55), stone(51, (.115, .215, .180), (.060, .135, .115), (.52, .66, .56), .50); sq = np.where(dark[..., None], D, L); C = np.where(inside[..., None], sq, C); R = np.where(inside, .10 + .05 * gr, R); H = np.where(inside, 0, H); e = np.minimum(np.minimum(u, c - u), np.minimum(v, c - v)); line = inside & (e < .9); C[line] *= .45; R[line] = .5; H[line] = -.8
    for a, b in ((o - 9, o - 2), (22, 26)): ring = (d >= a) & (d < b); C[ring] = np.array((.95, .74, .36)) * (.86 + .2 * gr[ring][:, None]); R[ring] = .22; M[ring] = 1; H[ring] = .9
    f = font(30)
    lay = Image.new('L', (S, S), 0)
    for q in range(8):
        m = o + (q + .5) * c; z = (26 + o - 9) / 2
        for txt, p, turn in ((chr(65 + q), (m, S - z), 0), (chr(65 + q), (m, z), 180), (str(8 - q), (z, m), 0), (str(8 - q), (S - z, m), 180)): t = Image.new('L', (64, 64), 0); ImageDraw.Draw(t).text((32, 32), txt, 255, f, 'mm'); t = t.rotate(turn); lay.paste(255, (int(p[0] - 32), int(p[1] - 32)), t)
    l = np.asarray(lay, 'f8') / 255; C = np.clip(C, 0, 1) * (1 - l[..., None]) + np.array((.93, .74, .38)) * l[..., None]; M = np.maximum(M, l); R = R * (1 - l) + .24 * l; H += l * .6; T = X.T + '/Surfaces'
    w2 = np.asarray(pic(np.dstack([.34 + .17 * (a := noise(512, 512, 1.6, 90, 23)) + .09 * (b := noise(512, 512, 8, 160, 24)), .19 + .115 * a + .05 * b, .105 + .07 * a + .03 * b])))
    return dict(board=dict(_BaseMap=tex(PC.put(pic(C), f'{T}/ChessBoardColor', wrap=1, aniso=8, android=48)), _BumpMap=tex(PC.put(bumps(H, .8), f'{T}/ChessBoardNormal', png=True, wrap=1, kind='normal', android=50)), _MaskMap=tex(PC.put(pic(np.dstack([np.ones_like(R), R, M])), f'{T}/ChessBoardMask', wrap=1, kind='data', android=60))), walnut=dict(_BaseMap=tex(PC.put(Image.fromarray(w2), f'{T}/WalnutColor', android=60)), _BumpMap=tex(PC.put(bumps(a * .5, .8), f'{T}/WalnutNormal', png=True, kind='normal', android=60)), _MaskMap=tex(PC.put(pic(np.dstack([np.ones_like(a), .28 + .16 * a, 0 * a])), f'{T}/WalnutMask', kind='data', android=60))))
def men_art():
    """Four bands: the piece itself in its own colour, brass, and the felt under its foot."""
    h = 128; S = 512; g = noise(h, S, 1.2, 40, 61); w = noise(h, S, 12, 30, 62); C, A, M = np.zeros((S, S, 3)), np.zeros((S, S)), np.zeros((S, S, 3)); M[..., 0] = 1
    for z, (c, a, r, m) in enumerate(((.86 + .10 * g + .04 * w, 1, .20 + .10 * g, 0), (None, 0, .22 + .1 * g, 1), (None, 0, .95 + 0 * g, 0), (.55 + .15 * g, 1, .30 + .1 * g, 0))):
        q = slice(S - (z + 1) * h, S - z * h); C[q] = c[..., None] if c is not None else (.90, .68, .32) * (.84 + .2 * g)[..., None] if z == 1 else (.05, .16, .09) * (.8 + .4 * noise(h, S, 1, 1, 63))[..., None]; A[q] = a; M[q, :, 1] = r; M[q, :, 2] = m
    T = X.T + '/Characters'; return dict(_BaseMap=tex(PC.put(Image.fromarray((np.clip(np.dstack([C, A]), 0, 1) * 255).astype('u1'), 'RGBA'), f'{T}/ChessMenColor', png=True, android=60)), _MaskMap=tex(PC.put(pic(M), f'{T}/ChessMenMask', png=True, kind='data', android=60)))

# ================================================================================================ forms
def facet(f, q):
    q = np.asarray(q, 'f8'); n = unit(np.cross(q[1] - q[0], q[2] - q[0])); u = unit(q[1] - q[0]); v = np.cross(n, u); c = q[0]; f.tri(q, [n] * len(q), np.c_[(q - c) @ u + q[0].sum(), (q - c) @ v] / f.k, [(0, i, i + 1) for i in range(1, len(q) - 1)])
def hull(f, rings, cap=(1, 1)):
    m = np.mean([p for r in rings for p in r], axis=0)
    def out(q, c): n = np.cross(q[1] - q[0], q[2] - q[0]); return q if n @ (np.mean(q, axis=0) - c) > 0 else q[::-1]
    for A_, B_ in zip(rings[:-1], rings[1:]):
        c = (np.mean(A_, axis=0) + np.mean(B_, axis=0)) / 2; k = len(A_)
        for i in range(k):
            j = (i + 1) % k; q = [A_[i], B_[i], B_[j], A_[j]]; q = [p for n, p in enumerate(q) if n == 0 or np.linalg.norm(p - q[n - 1]) > 1e-6]
            if len(q) > 2: facet(f, out(np.array(q), c))
    for r, on in ((rings[0], cap[0]), (rings[-1], cap[1])):
        if on: facet(f, out(np.array(r), m))
    return f
def bar(f, P, w, h, cut=.34, cap=(1, 1)):
    """A forged bar along a curve in the plane x = 0: w wide across, h thick, with its corners taken off."""
    P = np.asarray(P, 'f8'); T = np.gradient(P, axis=0); w, h = np.broadcast_to(w, len(P)), np.broadcast_to(h, len(P)); R = []
    for p, t, a, b in zip(P, T, w, h): n = unit(np.cross(t, (1, 0, 0))); c = min(a, b) * cut / 2; a, b = a / 2, b / 2; R.append([p + V3(1, 0, 0) * x + n * y for x, y in ((a - c, b), (a, b - c), (a, c - b), (a - c, -b), (c - a, -b), (-a, c - b), (-a, b - c), (c - a, b))])
    return hull(f, R, cap)
def ground(f, P, w, h, at, cut=.34, stuff=GROUND, body=FORGED):
    """A bar whose last part has been sharpened to bare metal."""
    n = len(P); k = int(n * at); w, h = np.broadcast_to(w, n), np.broadcast_to(h, n); f.to(body); bar(f, P[:k + 1], w[:k + 1], h[:k + 1], cut, (1, 0)); f.to(stuff); bar(f, P[k:], w[k:], h[k:], cut, (0, 1)); return f
def gem(f, base, way, l, r, seed, sides=6):
    g = np.random.default_rng(seed); base = np.asarray(base, 'f8'); w = unit(way); u = unit(np.cross(w, (0, 1, 0) if abs(w[1]) < .9 else (1, 0, 0))); v = np.cross(w, u); a0 = g.random() * 6; k = 1 + g.uniform(-.16, .16, sides); ring = lambda s, h: [base + (u * np.cos(q + a0) + v * np.sin(q + a0)) * r * s * k[i] + w * h for i, q in enumerate(np.arange(sides) * 2 * np.pi / sides)]
    tip = base + w * l + (u * g.normal() + v * g.normal()) * r * .2; return hull(f, [ring(.74, -r * .4), ring(1, l * .18), ring(.97, l * .62), [tip + (p - tip) * .10 for p in ring(1, l)]], (0, 1))
def bolt(f, c, way, r, h=.45, sides=6):
    w = unit(way); u = unit(np.cross(w, (0, 1, 0) if abs(w[1]) < .9 else (1, 0, 0))); v = np.cross(w, u); ring = lambda s, d: [np.asarray(c) + (u * np.cos(q) + v * np.sin(q)) * r * s + w * d for q in np.arange(sides) * 2 * np.pi / sides]; return hull(f, [ring(1, 0), ring(1, r * h * .7), ring(.78, r * h)], (0, 1))
def loft(f, rings, cap=(1, 1)):
    """Smooth skin over rings of points."""
    R = np.asarray(rings, 'f8'); n, m = R.shape[:2]; d1 = np.gradient(R, axis=0); d2 = np.roll(R, -1, 1) - np.roll(R, 1, 1); N = np.cross(d2, d1); c = R.mean(1, keepdims=True); N *= np.sign(np.sum(N * (R - c), axis=(1, 2), keepdims=True) + 1e-12); N /= np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-9); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c[:, 0], axis=0), axis=1))]; idx = list(range(m)) + [0]
    f.tri(R[:, idx].reshape(-1, 3), N[:, idx].reshape(-1, 3), np.array([(j / m * .3, L[i]) for i in range(n) for j in range(m + 1)]) / f.k, [t for i in range(n - 1) for j in range(m) for t in ((i * (m + 1) + j, i * (m + 1) + j + 1, (i + 1) * (m + 1) + j), (i * (m + 1) + j + 1, (i + 1) * (m + 1) + j + 1, (i + 1) * (m + 1) + j))])
    for r, s, on in ((R[0], -1, cap[0]), (R[-1], 1, cap[1])):
        if on: w = unit(R[1].mean(0) - R[0].mean(0)) if s < 0 else unit(R[-1].mean(0) - R[-2].mean(0)); f.tri(np.r_[r, [r.mean(0)]], [w * s] * (m + 1), np.r_[r, [r.mean(0)]][:, [0, 1]] / f.k, [(j, (j + 1) % m, m) for j in range(m)])
    return f

# ================================================================================================ six pickaxes: the handle along y, the fist at zero, the point towards +z
def picks():
    K = .42; r = {}; q = lambda n=15: np.linspace(0, 1, n); S = lambda a, b, k=1., n=15: a + (b - a) * q(n) ** k; E = .668
    arc = lambda z, d, s=1, k=1.9, z0=.03, y=.674, n=15: np.c_[0 * q(n), y - d * q(n) ** k, s * (z0 + (z - z0) * q(n))]
    def grip(f, pommel=BRASS, band=IRON, turns=13):
        f.to(LEATHER); ys = np.linspace(-.118, .122, turns + 1)
        for a, b in zip(ys[:-1], ys[1:]): f.turn((0, a, 0), (0, 1, 0), [(.0192, 0), (.0232, (b - a) * .28), (.0228, (b - a) * .72), (.0192, b - a)], 9)
        f.to(pommel); f.turn((0, -.190, 0), (0, 1, 0), [(0, 0), (.018, 0), (.027, .009), (.028, .020), (.021, .030)], 12); f.to(band)
        for y in (-.128, .122): f.turn((0, y, 0), (0, 1, 0), [(.020, 0), (.0245, .002), (.0245, .010), (.020, .012)], 12)
    def rivets(f, pts, r_=.0055):
        for p, w in pts: f.turn(p, w, [(r_, 0), (r_ * .85, .003), (0, .005)], 7)
    f = Form(K); f.to(FORGED).box((0, E, 0), (.060, .090, .082), .012); P = arc(.350, .088); P[-3:, 1] += (0, .004, .013); ground(f, P, S(.046, .009), S(.058, .012, 1.3), .80, stuff=RUST); ground(f, arc(.265, .060, -1), S(.046, .030, .8), S(.056, .016, .9), .84, stuff=RUST)          # 1: somebody mended it with wire, and a nail
    f.to(RUST)
    for i in range(5): y = .560 + i * .0092; f.turn((0, y, 0), (.10 * (-1) ** i, 1, .06), [(.0178, 0), (.0222, .0025), (.0222, .0055), (.0178, .008)], 9)
    tube(f, [(.021, .575, .010), (.030, .615, .030), (.034, .66, .052), (.02, .715, .045), (-.02, .718, -.03), (-.034, .67, -.052), (-.028, .61, -.02), (-.021, .58, .0)], .0032, 5, K); f.to(IRON); bolt(f, (.030, E + .012, .012), (1, .1, .1), .011); f.to(LEATHER).box((0, .5, 0), (.046, .050, .050), .014, rz(.06)).box((.014, .470, .014), (.014, .050, .020), .004, rz(.2)); grip(f, IRON, RUST, 11); r['head', 0] = f.ref('Pick Head Rusty')
    f = Form(K); f.to(FORGED).box((0, E, 0), (.066, .098, .090), .014); ground(f, arc(.352, .084), S(.048, .006), S(.060, .010, 1.25), .66); ground(f, arc(.250, .046, -1), S(.048, .104, 2.2), S(.056, .009, .8), .74)                                                     # 2: a smith's pick, with a wide blade at the back
    f.to(IRON); [f.box((s * .0225, .585, 0), (.008, .150, .030), .003) for s in (-1, 1)]; f.box((0, .718, 0), (.040, .014, .050), .004); rivets(f, [((s * .0265, y, 0), (s, 0, 0)) for s in (-1, 1) for y in (.530, .585, .625)]); f.to(GROUND).box((0, .726, 0), (.012, .016, .042), .003); [f.to(BRASS).box((s * .0338, E, 0), (.006, .052, .060), .002) for s in (-1, 1)]; grip(f, IRON, IRON); r['head', 1] = f.ref('Pick Head Silver')
    f = Form(K); f.to(FORGED); hull(f, [[V3(x * a, y, z * b) for x, z in ((1, .5), (.5, 1), (-.5, 1), (-1, .5), (-1, -.5), (-.5, -1), (.5, -1), (1, -.5))] for y, a, b in ((.606, .026, .030), (.628, .036, .050), (.708, .036, .050), (.730, .024, .032))]); ground(f, arc(.368, .108, k=2.1, n=19), S(.040, .0035, 1, 19), S(.066, .008, 1.15, 19), .52, .9); B = arc(.262, .030, -1, n=19); B[:, 1] += .060 * q(19) ** 3; ground(f, B, S(.040, .004, 1, 19), S(.060, .008, 1.05, 19), .55, .9)      # 3: a needle and a hook
    f.to(BRASS); [bar(f, arc(.225, .030, d, k=2.0, n=9) * (0, 1, 1) + (s * .0185, .0, 0), .006, S(.020, .006, 1, 9), .5) for s in (-1, 1) for d in (1, -1)]; f.turn((0, .594, 0), (0, 1, 0), [(.020, 0), (.031, .004), (.031, .018), (.026, .024)], 14); f.turn((0, .727, 0), (0, 1, 0), [(.026, 0), (.026, .006), (.016, .016), (.010, .034), (0, .040)], 12); f.turn((0, .30, 0), (0, 1, 0), [(.019, 0), (.0225, .003), (.0225, .030), (.019, .033)], 12); grip(f, BRASS, BRASS); r['head', 2] = f.ref('Pick Head Steel')
    f = Form(K); f.to(FORGED).box((0, E, .006), (.094, .104, .120), .018); ground(f, arc(.345, .070, z0=.05, k=1.7), S(.076, .010), S(.084, .014, 1.5), .70); f.to(FORGED).box((0, .664, -.098), (.070, .070, .10), .012).box((0, .664, -.172), (.110, .110, .064), .016); f.to(GROUND).box((0, .664, -.209), (.098, .098, .016), .007)                                       # 4: half pick, half sledgehammer
    f.to(IRON); [f.box((s * .050, E, .006), (.010, .078, .094), .004) for s in (-1, 1)]; [f.box((s * .024, .565, 0), (.010, .140, .036), .003) for s in (-1, 1)]; f.box((0, .664, -.140), (.084, .084, .012), .004); f.to(GROUND); [bolt(f, (s * .055, E + y, .006 + z), (s, 0, 0), .011, .8) for s in (-1, 1) for y in (-.024, .024) for z in (-.032, .032)]; [bolt(f, (s * .029, y, 0), (s, 0, 0), .009, .7) for s in (-1, 1) for y in (.515, .560)]; f.to(BRASS).box((0, .727, .006), (.060, .016, .080), .005); grip(f, IRON, IRON); r['head', 3] = f.ref('Pick Head Tungsten')
    f = Form(K); f.to(IRON).box((0, E, 0), (.064, .086, .084), .014); a = V3(0, .656, .085); w = V3(0, .588, .352) - a; gem(f.to(CRYSTAL), a, w, np.linalg.norm(w), .042, 3, 7); gem(f, a + V3(.020, .018, .0), (.17, .12, 1), .140, .022, 4); gem(f, a + V3(-.022, .012, .005), (-.22, .10, 1), .115, .020, 5); gem(f, a + V3(.0, .030, .0), (.02, .42, 1), .100, .017, 9); b = V3(0, .662, -.080); gem(f, b, (0, -.10, -1), .190, .039, 6, 7); gem(f, b + V3(.016, .014, 0), (.32, .36, -1), .110, .020, 7); gem(f, b + V3(-.016, .012, 0), (-.36, .18, -1), .098, .018, 8)        # 5: diamonds, held by claws
    for s, z0, l in ((1, .045, .105), (-1, .045, .085)):
        for i in range(4): t = i * np.pi / 2 + np.pi / 4; c, k = np.cos(t), np.sin(t); m = lambda u, rr: V3(c * rr, .664 + k * rr - .012 * u, s * (z0 + l * u)); f.to(IRON if i % 2 else BRASS); hull(f, [[m(u, rr) + V3(-k * e * ww, c * e * ww, 0) + V3(c, k, 0) * o for e, o in ((1, 0), (1, .009 * th), (-1, .009 * th), (-1, 0))] for u, rr, ww, th in ((0, .030, .015, 1), (.30, .047, .013, 1), (.70, .049, .010, .9), (1.05, .036, .003, .4))])
    gem(f.to(CRYSTAL), (0, .708, 0), (0, 1, 0), .038, .018, 21, 8); f.to(BRASS).turn((0, .706, 0), (0, 1, 0), [(.027, 0), (.027, .006), (.019, .012)], 12).turn((0, .598, 0), (0, 1, 0), [(.019, 0), (.028, .003), (.028, .020), (.022, .026)], 14); [f.to(CRYSTAL) and gem(f, (s * .030, E, 0), (s, 0, 0), .016, .014, 30 + s, 8) for s in (-1, 1)]; grip(f, BRASS, BRASS); gem(f.to(CRYSTAL), (0, -.186, 0), (0, -1, 0), .030, .015, 23, 8); r['head', 4] = f.ref('Pick Head Diamond')
    f = Form(K); n = 21; P = arc(.385, .135, k=2.2, n=n); P[:, 1] += .020 * np.sin(np.pi * q(n)); ground(f, P, S(.044, .004, 1, n), S(.074, .008, 1.1, n), .74, .8, CRYSTAL, EMBER)                                                                                            # 6: black glass with something burning in it, and a heart in a cage
    for i, (u, l) in enumerate(((.24, .034), (.38, .032), (.51, .028), (.63, .024), (.74, .018))): j = int(u * (n - 1)); t = unit(P[j + 1] - P[j - 1]); d = V3(0, -t[2], t[1]); d = d if d[1] < 0 else -d; c = P[j] + d * (.030 * (1 - u * .8)); hull(f.to(EMBER), [[c + V3(a_ * .010 * (1 - u * .5), 0, 0) + t * b_ * .016 for a_, b_ in ((1, 1), (-1, 1), (-1, -1), (1, -1))], [c + d * l - t * .016 + V3(a_ * .0012, 0, 0) + t * b_ * .0015 for a_, b_ in ((1, 1), (-1, 1), (-1, -1), (1, -1))]])
    for x0, z1, y1, w0 in ((0, .235, .050, .038), (.020, .185, .100, .026), (-.020, .185, .100, .026), (0, .150, -.050, .028)): B = np.c_[np.sign(x0) * (abs(x0) + .030 * q(11) ** 1.5) * (x0 != 0), .672 + (y1 * q(11) ** 1.6) - .018 * np.sin(np.pi * q(11)), -.030 - z1 * q(11)]; tube(f.to(EMBER), B, w0 / 2 * (1 - q(11) ** 1.4) + .0015, 7, K)
    gem(f.to(CRYSTAL), (0, .644, 0), (0, 1, 0), .060, .033, 41, 8); gem(f, (0, .668, 0), (0, -1, 0), .046, .033, 42, 8)
    for i in range(6): t = i * np.pi / 3 + .3; c, k = np.cos(t), np.sin(t); tube(f.to(IRON), [(c * .020, .596, k * .020), (c * .040, .622, k * .044), (c * .047, .664, k * .052), (c * .038, .708, k * .042), (c * .012, .734, k * .014)], [.0062, .0066, .0060, .0058, .004], 6, K)
    f.to(IRON).turn((0, .586, 0), (0, 1, 0), [(.019, 0), (.030, .004), (.030, .016), (.021, .022)], 12); gem(f.to(EMBER), (0, .722, 0), (0, 1, 0), .050, .014, 44, 6)
    for y in (.20, .30, .40, .50): gem(f.to(EMBER), (.012, y, .008), (.8, .5, .5), .030, .0095, int(y * 100), 5); gem(f, (-.012, y + .05, -.006), (-.8, .5, -.4), .026, .0085, int(y * 100) + 1, 5)
    grip(f, EMBER, IRON); gem(f.to(EMBER), (0, -.184, 0), (0, -1, .2), .045, .014, 45, 5); r['head', 5] = f.ref('Pick Head Heartbreaker')
    g = Form(.5); g.zone = None; y = np.array([-.175, -.170, -.150, -.10, .05, .30, .55, .68, .716]); tube(g, np.c_[0 * y, y, .004 * np.sin((y + .17) * 6)], [.012, .020, .0205, .0185, .0172, .0178, .0195, .021, .017], 12, .4, (1, 0, 0)); r['handle'] = g.ref('Pick Handle'); return r

# ================================================================================================ locked
def padlock(f, at, s=1.):
    """About .15 wide. Its face looks towards -z."""
    at = np.asarray(at, 'f8'); p = lambda *q: at + np.array(q) * s; B = lambda c, d, b: f.box(p(*c), np.array(d) * s, b * s)
    for i in range(5): f.to(GROUND if i % 2 else IRON); B((0, -.046 + i * .023, 0), (.150 - .006 * (i % 2), .0225, .056 - .004 * (i % 2)), .006)
    f.to(BRASS); B((0, 0, -.029), (.086, .088, .010), .004); f.to(IRON); f.turn(p(0, .006, -.033), (0, 0, -1), [(.024 * s, 0), (.024 * s, .005 * s), (.016 * s, .007 * s), (.016 * s, .001 * s), (0, .001 * s)], 16); B((0, -.016, -.0345), (.010, .030, .006), .002); [bolt(f, p(x, y, -.033), (0, 0, -1), .0055 * s, .7) for x in (-.034, .034) for y in (-.035, .035)]
    t = np.linspace(0, np.pi, 9); f.to(GROUND); tube(f, [p(.046, .050, 0), p(.046, .085, 0)] + [p(np.cos(a) * .046, .098 + np.sin(a) * .046, 0) for a in t] + [p(-.046, .085, 0), p(-.046, .050, 0)], .0115 * s, 9, f.k, (0, 0, 1)); f.to(IRON); [f.turn(p(x, .056, 0), (0, 1, 0), [(.019 * s, 0), (.019 * s, .006 * s), (.013 * s, .008 * s)], 12) for x in (-.046, .046)]
def chain(f, a, b, sag=0., r=.0062, l=.021, w=.0115, lift=None):
    a, b = np.asarray(a, 'f8'), np.asarray(b, 'f8'); n = int(np.ceil(np.linalg.norm(b - a) / (2 * l * .80))); d = unit(b - a); u = unit(np.cross(d, (0, 0, 1))); t = np.linspace(0, np.pi, 3); q = np.r_[np.c_[w * np.cos(t), l - w + w * np.sin(t)], np.c_[-w * np.cos(t), w - l - w * np.sin(t)]]; f.to(IRON)
    for i in range(n): k = (i + .5) / n; c = a + (b - a) * k + V3(0, -sag * np.sin(np.pi * k), 0) + (lift(k) if lift else 0); s = unit(u + V3(0, 0, .9)) if i % 2 else unit(u - V3(0, 0, .9)); tube(f, [c + s * x + d * y for x, y in q], r, 5, f.k, np.cross(s, d), closed=1)
def locks():
    r = {}; f = Form(.5)
    for s in (-1, 1): a, b = V3(-.285, s * .395, -.035), V3(.285, -s * .395, -.035); chain(f, a, b, .012, lift=lambda k, s=s: V3(0, 0, -(.105 + .016 * s) * np.sin(np.pi * k) ** .55)); [(f.to(IRON).turn(p * (1, 1, 0) + (0, 0, -.004), (0, 0, -1), [(.030, 0), (.030, .008), (.018, .012)], 12), bolt(f.to(GROUND), p * (1, 1, 0) + (0, 0, -.016), (0, 0, -1), .012, .8)) for p in (a, b)]
    padlock(f, (0, -.030, -.175), 1.06); r['stand'] = f.ref('Pick Lock'); f = Form(.8)
    for s in (-1, 1): a, b = V3(-.98, 1.20 + s * .66, -.075), V3(.98, 1.20 - s * .66, -.075); chain(f, a, b, .05, .0135, .046, .026, lambda k, s=s: V3(0, 0, -(.055 + .022 * s) * np.sin(np.pi * k) ** .5)); [(f.to(IRON).turn(p * (1, 1, 0) + (0, 0, -.050), (0, 0, -1), [(.062, 0), (.062, .016), (.036, .024)], 14), bolt(f.to(GROUND), p * (1, 1, 0) + (0, 0, -.072), (0, 0, -1), .026, .8)) for p in (a, b)]
    r['chain'] = f.ref('Gate Chains'); f = Form(.8); padlock(f, (0, 0, 0), 2.5); r['lock'] = f.ref('Gate Padlock'); f = Form(.8); f.to(IRON).box((0, 0, .020), (1.16, .47, .026), .008); [f.to(BRASS).box((0, s * .218, .004), (1.14, .022, .012), .004).box((s * .562, 0, .004), (.022, .43, .012), .004) for s in (-1, 1)]; [bolt(f.to(GROUND), (sx * .535, sy * .190, 0), (0, 0, -1), .015, .8) for sx in (-1, 1) for sy in (-1, 1)]; [chain(f, (s * .46, .235, .01), (s * .46, .43, .05), 0, .009, .032, .018) for s in (-1, 1)]; r['plate'] = f.ref('Gate Plate')
    f = Form(.5); f.to(IRON).box((0, 0, .012), (.345, .150, .016), .005); [f.to(BRASS).box((0, s * .070, .003), (.34, .010, .008), .003).box((s * .167, 0, .003), (.010, .136, .008), .003) for s in (-1, 1)]; [chain(f, (s * .13, .078, .006), (s * .13, .150, .020), 0, .0045, .017, .0095) for s in (-1, 1)]; r['tag'] = f.ref('Pick Plate'); return r

# ================================================================================================ chess: cells .13 wide, the board .34 up
CELL, TOP = .13, .34
def chess():
    r = {}; f = Form(.6); f.zone = None; W = 1.22; h = W / 2; T_ = MC.Form(1); T_.tri([(-h, TOP, -h), (h, TOP, -h), (-h, TOP, h), (h, TOP, h)], [(0, 1, 0)] * 4, [(0, 0), (1, 0), (0, 1), (1, 1)], [(0, 2, 1), (1, 2, 3)]); r['top'] = T_.ref('Chess Board Top')
    sq = lambda y, a, c=.05: [V3(x, y, z) for x, z in ((a, a - c), (a - c, a), (c - a, a), (-a, a - c), (-a, c - a), (c - a, -a), (a - c, -a), (a, c - a))]; ring = lambda y, a: sq(y, a, .0)
    hull(f, [[V3(x, y, z) for x, z in ((a, a), (-a, a), (-a, -a), (a, -a))] for y, a in ((TOP - .070, h - .050), (TOP - .056, h - .012), (TOP - .046, h + .012), (TOP - .010, h + .012), (TOP, h))], (1, 0)); hull(f, [sq(y, a, a * .586) for y, a in ((.262, .30), (.240, .30), (.225, .20), (.150, .125), (.085, .150), (.070, .21), (.050, .21))], (1, 1))      # the slab, then an eight-sided foot on four paws
    for i in range(4): t = i * np.pi / 2 + np.pi / 4; R = ry(t); q = np.linspace(0, 1, 8); P = np.c_[0 * q, .115 - .095 * q ** .8 + .035 * np.sin(np.pi * q), .10 + .27 * q] @ R.T; tube(f, P, .040 - .012 * np.sin(np.pi * q * .8), 9, .6, (0, 1, 0)); f.turn(R @ V3(0, 0, .375), (0, 1, 0), [(0, 0), (.050, 0), (.056, .012), (.050, .032), (.030, .046), (0, .050)], 14)
    r['table'] = f.ref('Chess Table'); f = Form(.5); f.to(BRASS); hull(f, [[V3(x, y, z) for x, z in ((a, a), (-a, a), (-a, -a), (a, -a))] for y, a in ((TOP - .041, h + .013), (TOP - .036, h + .017), (TOP - .020, h + .017), (TOP - .015, h + .013))], (0, 0)); hull(f, [sq(y, a, a * .586) for y, a in ((.064, .212), (.061, .219), (.055, .219), (.052, .212))], (0, 0)); f.turn((0, .146, 0), (0, 1, 0), [(.128, 0), (.142, .004), (.142, .014), (.128, .018)], 20); [f.turn(ry(i * np.pi / 2 + np.pi / 4) @ V3(0, .018, .375), (0, 1, 0), [(.054, 0), (.0585, .003), (.0585, .009), (.054, .012)], 14) for i in range(4)]; r['trim'] = f.ref('Chess Trim')
    f = Form(.6); f.zone = None; f.turn((0, 0, 0), (0, 1, 0), [(0, 0), (.185, 0), (.190, .012), (.170, .026), (.110, .050), (.085, .085), (.105, .112), (.180, .128), (.205, .136), (.205, .152), (0, .152)], 24); r['stool'] = f.ref('Chess Stool'); f = Form(.5); f.to(BRASS).turn((0, .1385, 0), (0, 1, 0), [(.205, 0), (.2085, .002), (.2085, .009), (.205, .011)], 24).turn((0, .078, 0), (0, 1, 0), [(.084, 0), (.093, .003), (.093, .011), (.084, .014)], 20); r['stooltrim'] = f.ref('Chess Stool Trim')
    f = Form(.6); f.zone = None; f.turn((0, .15, 0), (0, 1, 0), [(.190, 0), (.208, .014), (.210, .030), (.196, .050), (.150, .062), (.070, .060), (.016, .052)], 26).turn((0, .196, 0), (0, 1, 0), [(.020, 0), (.020, .008), (.013, .013), (0, .014)], 12); r['cushion'] = f.ref('Chess Cushion')
    for i, (n, h, P, C_) in enumerate(MEN):
        f = Form(.3); f.bands = 4; f.to(2).turn((0, 0, 0), (0, 1, 0), [(0, 0), (P[1][0] * h * .92, 0), (P[1][0] * h * .96, .003)], 18); f.to(0); seg = 18; k = next(j for j, p in enumerate(P) if p[1] >= C_[0] - 1e-6)
        f.turn((0, .002, 0), (0, 1, 0), [(a * h, b * h) for a, b in P], seg); [f.to(1).turn((0, .002 + y * h, 0), (0, 1, 0), [(a * h * .96, 0), (a * h * 1.10, .0012), (a * h * 1.10, .0046), (a * h * .96, .0058)], seg) for y, a in C_[1:]]; f.to(0)
        if n == 'King': f.to(1).box((0, h * .955, 0), (.0115, .034, .0095), .003).box((0, h * .958, 0), (.0300, .0110, .0095), .003); f.turn((0, h * .872, 0), (0, 1, 0), [(.016, 0), (.018, .002), (.014, .008), (0, .010)], 14)
        if n == 'Queen': [f.turn((np.cos(t) * h * .158, h * .875, np.sin(t) * h * .158), (np.cos(t) * .25, 1, np.sin(t) * .25), [(.0062, 0), (.0052, .007), (.0018, .013), (0, .014)], 6) for t in np.arange(9) * np.pi * 2 / 9]; f.to(1).turn((0, h * .945, 0), (0, 1, 0), [(.004, 0), (.0085, .004), (.0095, .009), (.0065, .014), (0, .016)], 12)
        if n == 'Rook':
            for t in np.arange(6) * np.pi / 3: u, w = V3(np.cos(t), 0, np.sin(t)), V3(-np.sin(t), 0, np.cos(t)); hull(f, [[u * a + w * b + V3(0, y, 0) for a, b in ((.0365, .0105), (.0250, .0078), (.0250, -.0078), (.0365, -.0105))] for y in (h * .895, h * .985)], (0, 1))
        if n == 'Bishop': hull(f.to(3), [[V3(.0008 * s0, h * .80 + y0 * .5, .004), V3(.0008 * s0, h * .865 + y0, .0335)] + [V3(.0008 * s0 - .0042, h * .865 + y0 + .004, .0335), V3(.0008 * s0 - .0042, h * .80 + y0 * .5 + .004, .004)] for s0, y0 in ((1, 0), (1, .0022))]); f.to(1).turn((0, h * .985, 0), (0, 1, 0), [(.003, 0), (.0058, .003), (.0058, .006), (0, .0095)], 10)
        if n == 'Knight': horse(f)
        r['man', i] = PC.flat(MC.F, f'Chess {n}', f.P, f.N, f.U, f.I, readable=1); KEPT[f'Chess {n}'] = (np.array(f.P), np.array(f.N), np.array(f.I), np.array(f.U))
    return r
MEN = [('Pawn', .136, [(.285, 0), (.300, .035), (.290, .095), (.235, .135), (.225, .175), (.150, .250), (.112, .360), (.098, .520), (.130, .565), (.190, .590), (.190, .615), (.120, .645), (.128, .670), (.186, .735), (.205, .815), (.186, .900), (.120, .970), (0, 1.0)], (.5, (.168, .218))),
    ('Knight', .172, [(.262, 0), (.275, .030), (.268, .085), (.212, .125), (.205, .160), (.190, .185), (0, .190)], (.1, (.140, .206))),
    ('Bishop', .194, [(.228, 0), (.240, .030), (.232, .080), (.180, .112), (.172, .145), (.118, .210), (.084, .320), (.074, .480), (.100, .530), (.150, .550), (.150, .572), (.096, .600), (.092, .630), (.128, .690), (.140, .755), (.122, .845), (.080, .920), (.035, .975), (0, .985)], (.5, (.138, .168), (.606, .092))),
    ('Rook', .156, [(.280, 0), (.295, .035), (.285, .095), (.228, .135), (.218, .175), (.170, .240), (.152, .360), (.148, .580), (.175, .640), (.225, .690), (.238, .730), (.238, .900), (.160, .900), (.155, .830), (0, .820)], (.5, (.168, .210), (.655, .186))),
    ('Queen', .230, [(.208, 0), (.220, .030), (.212, .075), (.165, .108), (.158, .138), (.108, .205), (.077, .330), (.066, .500), (.090, .550), (.138, .570), (.138, .592), (.090, .618), (.084, .650), (.108, .740), (.172, .870), (.165, .885), (.110, .895), (.085, .925), (.030, .950), (0, .955)], (.5, (.132, .154), (.624, .088))),
    ('King', .250, [(.200, 0), (.212, .030), (.204, .075), (.160, .108), (.153, .138), (.106, .205), (.077, .330), (.068, .500), (.090, .555), (.136, .575), (.136, .597), (.090, .622), (.085, .655), (.104, .740), (.156, .845), (.150, .862), (.100, .878), (0, .885)], (.5, (.132, .150), (.628, .088)))]
def horse(f):
    """The head of a horse, sculpted: a spine from the neck to the nose with an oval round every point of it, ears, mane, eyes and nostrils."""
    S = [(-.012, .030, .0290, .0330), (-.010, .044, .0255, .0315), (-.013, .062, .0210, .0295), (-.014, .082, .0185, .0285), (-.010, .102, .0178, .0275), (-.002, .120, .0178, .0250), (.010, .132, .0172, .0225), (.022, .134, .0160, .0205), (.034, .128, .0142, .0180), (.045, .119, .0120, .0145), (.054, .111, .0112, .0125), (.060, .106, .0096, .0098), (.063, .103, .0050, .0055)]; P = np.array([(0, y, z) for z, y, _, _ in S]); T = np.gradient(P, axis=0); a = np.arange(14) * 2 * np.pi / 14; R = []
    for p, t, (_, _, w, h) in zip(P, T, S): t = unit(t); n = np.cross(V3(1, 0, 0), t); s = np.sin(a); R.append(p + np.cos(a)[:, None] * V3(w, 0, 0) * (1 - .18 * np.abs(s))[:, None] + s[:, None] * n * h)
    f.to(0); loft(f, R, (0, 1)); m = len(S)
    for s in (-1, 1):
        hull(f, [[V3(s * .0095, .147, -.004) + V3(x, 0, z) for x, z in ((.0050, .004), (-.0050, .004), (-.0045, -.005), (.0045, -.005))], [V3(s * .0125, .160, -.006) + V3(x, 0, z) for x, z in ((.0042, .003), (-.0042, .003), (-.0036, -.004), (.0036, -.004))], [V3(s * .0120, .173, -.003) + V3(x, 0, z) for x, z in ((.0005, .0005), (-.0005, .0005), (-.0005, -.0005), (.0005, -.0005))]], (0, 1)); f.to(1).turn((s * .0138, .137, .021), (s, .15, .25), [(.0042, 0), (.0034, .0016), (0, .0026)], 9); f.to(3).turn((s * .0090, .111, .056), (s, .2, .5), [(.0026, 0), (0, .0010)], 7); f.to(0)
        loft(f, [V3(s * .0125, .113, .012) + np.array([(0, np.cos(q) * .0145 * k, np.sin(q) * .0160 * k) for q in a[::2]]) + V3(s * o, 0, 0) for k, o in ((1, -.002), (.86, .0035), (.45, .0060))], (0, 1))
    for i in range(8): k = i / 7; z, y = np.interp(k * 6, range(7), [q[0] for q in S[:7]]), np.interp(k * 6, range(7), [q[1] for q in S[:7]]); b = V3(0, y + .006, z - .0235 + .010 * k); back = V3(0, .25 + .75 * k, -1 + .55 * k); back = unit(back); hull(f, [[b + V3(x, 0, 0) + u * V3(0, .0115, .003) for x, u in ((.0052, -1), (.0052, 1), (-.0052, 1), (-.0052, -1))], [b + back * .0135 + V3(0, .006, 0) + V3(x, 0, 0) + u * V3(0, .0045, .001) for x, u in ((.0018, -1), (.0018, 1), (-.0018, 1), (-.0018, -1))]], (0, 1))

# ================================================================================================ what a checkmate needs
def mates():
    r = {}; f = Form(.3); f.to(IRON); q = np.linspace(0, 1, 15); y = .215 * np.sin(q * 1.52) / np.sin(1.52); z = .085 * (1 - np.cos(q * 1.9)) - .022 * np.sin(q * np.pi); k = .0205 - .0085 * q + .0045 * np.exp(-((q - .33) / .07) ** 2) + .0040 * np.exp(-((q - .66) / .06) ** 2); k = np.where(q > .78, k * (1 - (q - .78) / .22) ** .8 + .0006, k); tube(f, np.c_[0 * q, y - .005, z], k, 9, .3, (1, 0, 0))      # a finger that is too long, with two knuckles and a nail
    for i, t in enumerate((.33, .66)): j = int(t * 14); c = V3(0, y[j], z[j]); d = unit((0, .3, -1)); hull(f, [[c + d * .010 + V3(a * .0075, b * .012, 0) for a, b in ((1, 1), (-1, 1), (-1, -1), (1, -1))], [c + d * .030 + V3(a * .0008, b * .001 + .006, 0) for a, b in ((1, 1), (-1, 1), (-1, -1), (1, -1))]], (0, 1))
    r['talon'] = f.ref('Mate Talon'); f = Form(.3); f.to(BRASS).turn((0, 0, 0), (0, 1, 0), [(.040, 0), (.0445, .001), (.0445, .012), (.0425, .014), (.0425, .030), (.0395, .030), (.0395, .002)], 24)
    for i in range(8): t = i * np.pi / 4; u, w = V3(np.cos(t), 0, np.sin(t)), V3(-np.sin(t), 0, np.cos(t)); hull(f, [[u * a + w * b + V3(0, y0, 0) for a, b in ((.0425, wd), (.0395, wd), (.0395, -wd), (.0425, -wd))] for y0, wd in ((.028, .0160), (.040, .0100), (.058, .0010))]); f.turn(u * .0410 + V3(0, .0575, 0), (0, 1, 0), [(.002, 0), (.0042, .003), (.0042, .006), (0, .0095)], 8)
    for i in range(8): t = i * np.pi / 4; u = V3(np.cos(t), 0, np.sin(t)); gem(f.to(CRYSTAL), u * .0435 + V3(0, .0065, 0), u, .0055, .0048, i, 7)
    r['crown'] = f.ref('Mate Crown'); g = lambda *a: gem(Form(.3).to(CRYSTAL), *a); r['shard'] = g((0, 0, 0), (0, 1, 0), .200, .026, 7, 6).ref('Mate Ice'); r['chip'] = g((0, -.02, 0), (0, 1, 0), .046, .015, 8, 5).ref('Mate Chip')
    f = Form(.3); f.zone = None; f.turn((0, -.5, 0), (0, 1, 0), [(.5 * np.sin(a), .5 - .5 * np.cos(a)) for a in np.linspace(0, np.pi, 15)], 28); r['ball'] = f.ref('Mate Ball'); f = Form(.3); f.zone = None; f.turn((0, 0, 0), (0, 1, 0), [(.5, 0), (0, .0001)], 32); r['disc'] = f.ref('Mate Hole')
    from scipy.spatial import ConvexHull; f = Form(.12); f.to(EMBER); rng = np.random.default_rng(12); v = rng.normal(size=(20, 3)); v = v / np.linalg.norm(v, axis=1)[:, None] * rng.uniform(.040, .054, (20, 1))
    for t in ConvexHull(v).simplices: n = np.cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]); facet(f, v[t] if n @ v[t].mean(0) > 0 else v[t][::-1])
    r['stone'] = f.ref('Mate Meteor'); return r

# ================================================================================================ materials and pictures
def materials(wood):
    c = lambda n, t, rough=0, metal=0, tint=(1, 1, 1), glow=(0, 0, 0), kw=('_TINTMASK',), rim=.1: material(f'{BASE}/Art/Materials/Mining/{n}.mat', shader('Character'), t, dict(_RoughnessOffset=rough, _MetallicOffset=metal, _Rim=rim, **(dict(_TintMask=1) if kw else {})), dict(_BaseColor=(*tint, 1), _EmissionColor=(*glow, 1)), keywords=list(kw)); A, B, M = atlas(), board_art(), men_art(); velour = tex3(X.T + '/Surfaces/Velour')
    return dict(pick=c('PickHead', A), kit=c('ForgeKit', A), handle=c('PickHandle', wood, .05, -1, kw=()), table=c('ChessWood', B['walnut'], kw=()), board=c('ChessBoard', B['board'], kw=()), white=c('ChessWhite', M, tint=(1.02, .90, .70)), black=c('ChessBlack', M, .02, tint=(.085, .070, .068), rim=.35), cushion=c('ChessCushion', velour, 0, -1, (.62, .14, .13), kw=()),
        ice=c('MateIce', A, tint=(.55, .88, 1.05), glow=(.05, .16, .22), rim=.6), pit=c('MatePit', {}, .0, -1, (.006, .005, .008), kw=(), rim=.0), talon=c('MateTalon', A, tint=(.5, .3, .3), rim=.55), gold=c('MateGold', A, tint=(1, .16, .20), glow=(.25, .02, .03), rim=.3), meteor=c('MateMeteor', A, tint=(1, .55, .2), glow=(3.2, 1.0, .18), rim=.2))
def colored(name, tint=(1, 1, 1), glow=0., s=1., at=(0, 0, 0), R=None):
    """A mesh with the colours of the picture, for a still: one flat colour for every corner."""
    P, N, I, U = KEPT[name]; C, A, E = Form.look; n = C.shape[0]; R = np.eye(3) if R is None else R; t = np.asarray(I).reshape(-1, 3); u = U[t].mean(1); x, y = (u[:, 0] % 1 * n).astype(int) % n, ((1 - u[:, 1]) * n).astype(int).clip(0, n - 1); z = (u[:, 1] * BANDS).astype(int).clip(0, BANDS - 1); out = []
    avg = {k: (C[n - (k + 1) * n // BANDS:n - k * n // BANDS].reshape(-1, 3).mean(0), A[n - (k + 1) * n // BANDS:n - k * n // BANDS].mean()) for k in range(BANDS)}
    for k in range(BANDS):
        m = z == k
        if m.any(): c, a = avg[k]; w = np.asarray(tint, 'f8'); col = w * (.9 if k == CRYSTAL else .75) if k in (FORGED, CRYSTAL) else .018 + .16 * w * (glow > .5) + .02 * w if k == EMBER else np.maximum(c, 0) ** 2.0; out.append((P @ R.T * s + at, N @ R.T, t[m], col, {FORGED: .7, GROUND: .9, BRASS: .8, LEATHER: .15, CRYSTAL: .95, IRON: .5, RUST: .1, EMBER: .9}[k], glow if k == CRYSTAL else glow * .25 if k == EMBER else 0.))
    return out

def pictures(put, handle, h):
    """The pickaxes, their paints and the checkmates, as the shops show them."""
    axe = lambda k, a, b, g=0.: ST.still(colored(f'Pick Head {HEADS[k]}', h(a), g) + [(*handle, h(b), .25, 0.)], yaw=-64, pitch=10, roll=-32)
    for i, (a, b, g) in enumerate(((0x7a4a30, 0x4a3a2c, 0), (0xdfe4ea, 0x6b4428, 0), (0x9aa6b4, 0x2f4f86, 0), (0x59646e, 0xd9882b, 0), (0x7fe6ee, 0x354a63, .35), (0xff7a2c, 0x2a1410, .95))): put(f'Pick{i + 1}', axe(i, a, b, g))
    for i, (a, b, g) in enumerate(((0xe6dcc0, 0x8a7a5c, 0), (0x4f8a3a, 0x39492a, 0), (0xff4f7a, 0xfff1f4, .1), (0x35ff9a, 0x0b2a1a, .8), (0x7a3cff, 0x120a26, 1))): put(f'Paint{i + 1}', axe(1, a, b, g))
    man = lambda n, c, at=(0, 0, 0), R=None, shine=.6: (KEPT[f'Chess {n}'][0] @ (np.eye(3) if R is None else R).T + at, KEPT[f'Chess {n}'][1] @ (np.eye(3) if R is None else R).T, KEPT[f'Chess {n}'][2], h(c), shine, 0.); W, B = 0xefdcb4, 0x2c2524; g = np.random.default_rng(5)
    def light(pts, r, c, k=1.): f = Form(.3); f.zone = None; tube(f, pts, r, 6, .3, (.3, .2, 1)); return (np.array(f.P), np.array(f.N), np.array(f.I), h(c), 0., k)
    def hoop(r, w, c, y=.004, R=None, at=(0, 0, 0)): a = np.linspace(0, 2 * np.pi, 41); p, n, i, *q = light(np.c_[np.cos(a) * r, 0 * a + y, np.sin(a) * r], w, c); R = np.eye(3) if R is None else R; return (p @ R.T + at, n @ R.T, i, *q)
    def dot(p, r, c): f = Form(.3); f.zone = None; f.turn(np.asarray(p) - (0, r, 0), (0, 1, 0), [(r * np.sin(a), r - r * np.cos(a)) for a in np.linspace(0, np.pi, 6)], 8); return (np.array(f.P), np.array(f.N), np.array(f.I), h(c), 0., 1.)
    def zig(a, b, n, w, c, seed): q = np.random.default_rng(seed); a, b = np.array(a, 'f8'), np.array(b, 'f8'); P = a + (b - a) * np.linspace(0, 1, n)[:, None]; P[1:-1] += q.uniform(-.035, .035, (n - 2, 3)); return light(P, w, c)
    see = lambda parts, yaw=-20, pitch=-24, fill=.9: ST.still(parts, yaw=yaw, pitch=pitch, fill=fill); slab = (np.array(KEPT['Mate Hole'][0]) * .62, KEPT['Mate Hole'][1], KEPT['Mate Hole'][2], h(0x2a5346), .5, 0.)
    put('Mate1', see([slab, man('King', B, (-.05, .045, 0), rz(-1.22)), hoop(.24, .004, 0xffc46a), hoop(.29, .002, 0xffc46a)]))
    put('Mate2', see([slab, man('King', B), zig((.05, .42, .0), (.0, .25, 0), 6, .0055, 0xbfe0ff, 1), zig((-.10, .44, .05), (-.15, .0, .08), 9, .004, 0x8fc4ff, 2), zig((.14, .44, -.03), (.17, .0, -.08), 9, .004, 0x8fc4ff, 3), zig((.08, .3, 0), (.2, .2, .0), 5, .0022, 0xbfe0ff, 4), hoop(.16, .003, 0x8fc4ff)]))
    ice = lambda at, R, s: (KEPT['Mate Ice'][0] * s @ R.T + at, KEPT['Mate Ice'][1] @ R.T, KEPT['Mate Ice'][2], h(0x9fe6ff), .95, .35); put('Mate3', see([slab, man('King', 0x7fb9cf, shine=.9)] + [ice(V3(np.cos(a) * .075, 0, np.sin(a) * .075), ry(-a + np.pi / 2) @ rx(.34 + .1 * (i % 3)), np.array((1, .78 + .2 * (i % 3), 1))) for i, a in enumerate(np.arange(7) * .898)] + [hoop(.25, .003, 0x9fe6ff)]))
    put('Mate4', see([slab, man('King', W)] + colored('Mate Crown', h(0xff3040), .5, 1.15, (0, .196, 0)) + [dot(V3(x, y, z) + unit(d) * r, .0042, c) for (x, y, z, c, r) in ((-.15, .34, .05, 0xff6a3a, .065), (.15, .38, .0, 0x5fb4ff, .075), (.17, .20, .08, 0xe070ff, .045)) for d in g.normal(size=(22, 3))]))
    tal = lambda a: [(KEPT['Mate Talon'][0] @ (ry(-a - np.pi / 2) @ rx(.10)).T + V3(np.cos(a), 0, np.sin(a)) * .105, KEPT['Mate Talon'][1] @ (ry(-a - np.pi / 2) @ rx(.10)).T, KEPT['Mate Talon'][2], h(0x5a4038), .45, 0.)]; put('Mate5', see([(slab[0] * .5 + (0, .003, 0), slab[1], slab[2], h(0x080506), 0., 0.), slab, man('King', W, (0, -.02, 0)), hoop(.158, .0055, 0xff2a14)] + sum([tal(a) for a in np.arange(5) * 1.2566 + .4], []), pitch=-30))
    put('Mate6', see([slab, man('King', B, (-.06, 0, 0)), *[(p, n, i, c, s, max(q, .25)) for p, n, i, c, s, q in colored('Mate Meteor', h(0xff8a3a), 1, 1.25, (.055, .30, -.02))], *[light([(.055 + .03 * q[0], .30 + .03 * q[1], -.02 + .03 * q[2]), (.055 + .20 + .04 * q[0], .30 + .19 + .04 * q[1], .02)], (.016, .002), c) for q, c in (((1, 1, 0), 0xffb04a), ((.2, 1.6, 0), 0xff6a1f), ((1.6, .2, 0), 0xff6a1f))], hoop(.10, .003, 0xff7a2c), hoop(.15, .002, 0xff7a2c)]))
    b = KEPT['Mate Ball']; T = rz(.30) @ rx(.25); at = (0, .30, 0); put('Mate7', see([(b[0] * .16 + at, b[1], b[2], h(0x07050a), .2, 0.), *[hoop(r, w, c, 0, T, at) for r, w, c in ((.105, .0055, 0xffb27a), (.128, .0045, 0xc070ff), (.155, .0028, 0x8a4cff))], slab, man('King', B, (.02, .05, 0), rz(.45) @ rx(.2)), man('Pawn', B, (-.16, .16, .03), rz(1.1)), man('Rook', B, (.15, .11, .04), rz(-.9))]))
HEADS = ('Rusty', 'Silver', 'Steel', 'Tungsten', 'Diamond', 'Heartbreaker')
