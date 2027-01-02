"""Build the game's tiling PBR materials. usage: materials.py [name ...]   (env ART_CACHE = Poly Haven cache)

Each material yields <name>_c (albedo), <name>_n (GL normal), <name>_r (R=AO, G=roughness, B=metalness).
"""
import math, sys
import numpy as np
from common import *
N = 1024
M = {}
def mat(f): M[f.__name__] = f; return f
def orm(ao, rough, metal=0.0):
    z = np.zeros((N, N), 'f4'); return np.stack([z + ao, z + rough, z + metal], -1)
def scan(name, target=None, keep=0.35, contrast=1.0, rough=0.0, tone=1.0):
    c = tex(name, 'diff'); 
    if target is not None: c = recolor(c, target, keep, contrast)
    a = tex(name, 'arm'); a[..., 1] = np.clip(a[..., 1] * tone + rough, 0.04, 1)
    return c, tex(name, 'nor'), a
def grid(period): return (np.arange(N) % period)[None, :].repeat(N, 0).astype('f4'), (np.arange(N) % period)[:, None].repeat(N, 1).astype('f4')
def rgb(*c): return np.asarray(c, 'f4')
def mix(a, b, t): return a * (1 - t[..., None]) + b * t[..., None]

@mat
def wallpaper():
    # 1.6 m repeat, eight 20 cm drops: twin pinstripes, stacked chevrons and a small lozenge between them.
    P = 128; x, _ = grid(P); y = np.arange(N, dtype='f4')[:, None].repeat(N, 1)
    d = np.abs(x - P / 2 + 0.5)
    stripe = smooth(2.2, 1.0, np.abs(d - 50)) + 0.7 * smooth(1.6, .6, np.abs(d - 56))
    yy = (y + d * 0.9) % 64
    chev = smooth(4.2, 2.6, np.abs(yy - 32)) * (d < 34) * smooth(35, 31, d)
    ly = (y + 26) % 64 - 32
    loz = smooth(1.2, 0.2, np.abs(np.abs(x - P / 2 + .5) + np.abs(ly) * 0.8 - 9)) + (np.abs(x - P / 2 + .5) + np.abs(ly) * .8 < 4)
    ink = np.clip(stripe + chev * 0.85 + loz * 0.8, 0, 1) * (0.72 + 0.28 * noise(N, 90, 3, 2))
    paper = noise(N, 256, 5, 2); fib = blur(noise(N, 512, 6), (0.3)); big = noise(N, 5, 7, 4)
    c = rgb(.800, .705, .400) * (0.95 + 0.08 * paper + 0.05 * (fib - .5) + .10 * (big - .5))[..., None]
    c = mix(c, rgb(.640, .520, .235) * (0.95 + .1 * paper)[..., None], ink * 0.62)
    dc = tex('decrepit_wallpaper', 'diff') @ rgb(.3, .59, .11); dc = dc / dc.mean() - 1
    c = np.clip(c * (1 + dc[..., None] * rgb(.20, .24, .30)), 0, 1)
    seam = smooth(1.4, 0.3, np.abs((np.arange(N) % 512) - 1.0))[None, :].repeat(N, 0)
    c = c * (1 - 0.30 * seam)[..., None]
    h = ink * 0.7 + paper * 0.7 + fib * 0.5 - seam * 2.2
    n = blend_normals(height_to_normal(h, 0.55), tex('decrepit_wallpaper', 'nor'), 0.35)
    return c, n, orm(1 - .25 * seam, 0.80 - ink * 0.10 + 0.08 * (paper - .5))

@mat
def carpet():
    c0 = tex('dirty_carpet', 'diff'); l = c0 @ rgb(.3, .59, .11); l = l / blur(l, 40)
    fine = noise(N, 340, 11, 2); mid = noise(N, 36, 12, 3); big = noise(N, 6, 13, 3)
    c = rgb(.640, .540, .320) * (0.62 + 0.30 * l + 0.22 * (fine - .5) + 0.22 * (mid - .5) + .22 * (big - .5))[..., None]
    damp = smooth(.56, .72, big * .7 + mid * .3)
    c = mix(c, c * rgb(.86, .84, .80), damp)
    n = blend_normals(tex('dirty_carpet', 'nor'), height_to_normal(fine * 2 + noise(N, 180, 14, 1), .9), 0.8)
    return c, n, orm(0.80 + .2 * np.clip(l, .5, 1.2) / 1.2, 0.96 - 0.22 * damp)

@mat
def ceiltile():
    # Two 60 cm lay-in tiles per repeat (1.0 m = 2 x 0.5 m): fissured mineral fibre in a white T-bar grid.
    P = 512; x, y = grid(P); e = np.minimum(np.minimum(x, P - 1 - x), np.minimum(y, P - 1 - y))
    bar = smooth(13, 11.5, e); reveal = smooth(24, 16, e) * (1 - bar)
    pores = smooth(.70, .80, noise(N, 200, 21)) ; fis = smooth(.045, .0, np.abs(noise(N, 60, 22, 2) - .5)) * smooth(.52, .62, noise(N, 40, 23))
    pit = np.clip(pores * .9 + fis, 0, 1) * (1 - bar) * smooth(20, 30, e)
    big = noise(N, 4, 24, 4)
    c = rgb(.800, .775, .690) * (1 - .36 * pit - .30 * reveal + .07 * (noise(N, 128, 25, 2) - .5) + .10 * (big - .5))[..., None]
    c = mix(c, rgb(.86, .85, .80) * (.96 + .06 * noise(N, 20, 26, 3))[..., None], bar)
    h = -pit * 3.0 - reveal * 3.5 + bar * 2.0 + noise(N, 256, 27) * .5
    return c, height_to_normal(blur(h, .7), .8), orm(1 - .45 * reveal - .35 * pit, .90 - .45 * bar)

def _tile(P, gap, base, grout, seed, var, rough, hue=0.02, chip=0.0, bevel=5.0):
    x, y = grid(P); ix = (np.arange(N) // P); k = N // P
    rng = np.random.default_rng(seed); v = rng.random((k, k)).astype('f4')[ix[:, None], ix[None, :]]
    tx = (rng.random((k, k)).astype('f4') - .5)[ix[:, None], ix[None, :]]; ty = (rng.random((k, k)).astype('f4') - .5)[ix[:, None], ix[None, :]]
    r = 7.0; hx = np.maximum(np.abs(x - P / 2 + .5) - (P / 2 - gap - r), 0); hy = np.maximum(np.abs(y - P / 2 + .5) - (P / 2 - gap - r), 0)
    sd = np.hypot(hx, hy) - r + np.minimum(0, np.maximum(np.abs(x - P / 2 + .5), np.abs(y - P / 2 + .5)) - (P / 2 - gap - r)) * 0
    sd = np.where((hx == 0) & (hy == 0), -r - np.minimum(P / 2 - gap - r - np.abs(x - P / 2 + .5), P / 2 - gap - r - np.abs(y - P / 2 + .5)), sd)
    g = smooth(-1.2, .8, sd); n1 = noise(N, 300, seed + 1, 2); big = noise(N, 6, seed + 2, 4)
    c = np.asarray(base, 'f4') * (1 + var * (v - .5) + .03 * (n1 - .5) + .06 * (big - .5))[..., None] * (1 + hue * np.stack([tx, -tx * .2, -tx], -1))
    dirt = smooth(.35, .75, big)
    gr = np.asarray(grout, 'f4') * (.72 + .3 * n1 - .28 * dirt)[..., None]
    if chip:
        cp = smooth(.80, .84, noise(N, 60, seed + 5, 2)) * smooth(-14, -3, sd); g = np.clip(g + cp * chip, 0, 1)
    c = mix(c, gr, g)
    h = smooth(1.0, -bevel, sd) * 5 + (tx * (x - P / 2) + ty * (y - P / 2)) * .018 + noise(N, 24, seed + 7) * .8 - g * n1 * .8
    return c, height_to_normal(h, .75), orm(1 - .45 * g, rough + g * .62 + .05 * (n1 - .5) + .12 * dirt * (1 - g))

@mat
def pooltile(): return _tile(128, 3.4, (.885, .905, .885), (.55, .60, .56), 31, .05, .13)
@mat
def pooltile_aqua(): return _tile(128, 3.4, (.300, .620, .610), (.62, .68, .64), 37, .24, .12, hue=.18)
@mat
def poolfloor(): return _tile(256, 4.0, (.760, .800, .770), (.40, .44, .41), 41, .07, .24, chip=.7)
@mat
def concrete(): return scan('concrete_wall_008', (.50, .49, .46), .3, 1.5)
@mat
def concrete_rough(): return scan('concrete_wall_006', (.44, .43, .40), .4, 1.2)
@mat
def concrete_floor():
    c, n, a = scan('concrete_floor_worn_001', (.38, .37, .345), .4, 1.15)
    wet = smooth(.55, .68, noise(N, 4, 51, 4)); a[..., 1] = a[..., 1] * (1 - .72 * wet); c = c * (1 - .38 * wet)[..., None]
    n = n * (1 - .6 * wet[..., None]) + rgb(.5, .5, 1) * .6 * wet[..., None]
    return c, n, a
@mat
def brick(): return scan('painted_brick', (.52, .55, .46), .12, 1.0)
@mat
def rust(): return scan('rusty_metal_04', (.33, .20, .125), .8, 1.1)
@mat
def rust_paint(): return scan('rusty_painted_metal', (.45, .155, .095), .8, 1.0)
@mat
def paint_metal(): return scan('green_metal_rust', (.56, .56, .54), .55, 1.6, -.08)
@mat
def steel():
    c, n, a = scan('metal_plate', (.52, .52, .51), .2, 1.0); a[..., 2] = np.clip(a[..., 2] + .6, 0, 1); return c, n, a
@mat
def grate(): return scan('metal_grate_rusty', (.30, .235, .19), .5, 1.2)
@mat
def plaster(): return scan('plastered_wall_04', (.80, .775, .72), .3, 1.3)
def spread(maps, seed, layers=5):
    """Twice the size with no visible repeat: shifted and mirrored copies of the scan, joined along ragged borders."""
    c, n, a = (np.tile(m, (2, 2, 1)) for m in maps); rng = np.random.default_rng(seed); K = c.shape[0]; l = maps[0].mean(2); l = np.tile((l - l.mean()) / l.std(), (2, 2))
    for k in range(layers):
        dy, dx = rng.integers(0, N, 2); flip = k % 2 == 0
        def var(m, nx=False):
            m = np.roll(np.tile(m, (2, 2, 1)), (int(dy), int(dx)), (0, 1))
            if flip:
                m = m[:, ::-1].copy()
                if nx: m[..., 0] = 1 - m[..., 0]
            return m
        t = smooth(.555, .585, noise(K, 4, seed + 10 + k, 4) + l * .012)[..., None]; c, n, a = c * (1 - t) + var(maps[0]) * t, n * (1 - t) + var(maps[1], True) * t, a * (1 - t) + var(maps[2]) * t
    return c, n, a
@mat
def plaster_worn(): return spread(scan('worn_plaster_wall', (.66, .62, .53), .5, 1.0), 71)
@mat
def terrazzo():
    c, n, a = scan('terrazzo_tiles', (.70, .655, .585), .75, .6); a[..., 1] = np.clip(a[..., 1] * .42, .1, 1); return c, n, a
@mat
def parquet(): return scan('herringbone_parquet', (.42, .275, .155), .8, 1.15, 0, .72)
@mat
def linoleum(): return scan('old_linoleum_flooring_01', (.56, .45, .29), .5, .9, 0, .6)
@mat
def checker():
    """Black and cream floor tiles, half a metre each, two by two to a repeat. Walked on for forty years."""
    c0, n, a = _tile(256, 2.2, (.80, .76, .66), (.20, .18, .15), 71, .06, .26, chip=.55); x, y = (np.arange(N) // 256)[None, :], (np.arange(N) // 256)[:, None]; k = ((x + y) % 2).astype('f4').repeat(1, 0); k = np.broadcast_to(k, (N, N)); v = noise(N, 200, 72, 2); worn = smooth(.55, .78, noise(N, 9, 73, 4)); c = mix(c0, c0 * rgb(.075, .080, .085) * (1 + .5 * (v - .5))[..., None] + rgb(.012, .012, .013), k); c = c * (1 - .30 * worn)[..., None] + (rgb(.12, .10, .075) * .30) * worn[..., None]; a = a.copy(); a[..., 1] = np.clip(a[..., 1] + .26 * worn, 0, 1); return c, n, a
@mat
def woodslat():
    w = tex('wood_cabinet_worn_long', 'diff'); c = recolor(w, (.40, .245, .135), .5, 1.0); P = 64; x, _ = grid(P)
    e = np.minimum(x, P - 1 - x); gap = smooth(9, 6, e); rng = np.random.default_rng(5).random(N // P)[np.arange(N) // P][None, :].repeat(N, 0)
    c = c * (0.82 + .36 * rng)[..., None] * (1 - .93 * gap)[..., None]; a = tex('wood_cabinet_worn_long', 'arm')
    h = smooth(5, 14, e) * 9; n = blend_normals(height_to_normal(h, .9), tex('wood_cabinet_worn_long', 'nor'), .5)
    return c, n, orm(1 - .8 * gap, .52 * a[..., 1] / a[..., 1].mean())
def _damask():
    """One drop of old damask, 0 to 1: a crowned pomegranate between two leaves that curl away from each other, half of it drawn and mirrored."""
    from PIL import Image, ImageDraw
    K = 3; W_, H_ = 256 * K, 512 * K; im = Image.new('L', (W_, H_), 0); d = ImageDraw.Draw(im)
    def leaf(pts, w0, w1, v=255):      # a stroke that swells and tapers along a curve
        p = np.array(pts, 'f8') * K; t = np.linspace(0, 1, 70); n = len(p) - 1; c = sum(math.comb(n, i) * (1 - t)[:, None] ** (n - i) * t[:, None] ** i * p[i] for i in range(n + 1))
        for q, u in zip(c, t): r = (w0 + (w1 - w0) * u) * math.sin(math.pi * min(1, .12 + u * .95)) ** .6 * K; d.ellipse((q[0] - r, q[1] - r, q[0] + r, q[1] + r), fill=v)
    leaf([(0, 250), (70, 220), (96, 150), (40, 96)], 11, 3); leaf([(40, 96), (20, 60), (64, 40), (70, 74)], 6, 3); leaf([(0, 300), (110, 300), (150, 220), (112, 158)], 13, 3); leaf([(112, 158), (86, 120), (140, 96), (148, 140)], 7, 3)
    leaf([(0, 340), (90, 372), (190, 340), (196, 256)], 14, 4); leaf([(196, 256), (196, 206), (240, 210), (226, 250)], 7, 3); leaf([(0, 400), (60, 420), (130, 430), (168, 388)], 9, 2); leaf([(0, 180), (34, 160), (44, 120), (22, 92)], 7, 2)
    for k in range(6): a = -1.5 + k * .34; leaf([(0, 250), (math.cos(a) * 30, 250 + math.sin(a) * 40), (math.cos(a) * 62, 244 + math.sin(a) * 74)], 7, 2)
    d.ellipse((-44 * K, 200 * K, 44 * K, 306 * K), fill=0); d.ellipse((-36 * K, 210 * K, 36 * K, 298 * K), fill=255)
    for i in range(4):
        for j in range(5): x, y = (i - (j % 2) * .5) * 15, 222 + j * 16; d.ellipse(((x - 4.6) * K, (y - 4.6) * K, (x + 4.6) * K, (y + 4.6) * K), fill=0)
    leaf([(0, 60), (0, 40), (0, 20)], 8, 2); leaf([(0, 90), (26, 70), (30, 40)], 6, 2); leaf([(0, 470), (22, 450), (26, 424)], 6, 2)
    a = np.asarray(im.resize((256, 512), Image.LANCZOS), 'f4') / 255; m = np.concatenate([a[:, ::-1], a], 1); m = np.maximum(m, np.roll(np.roll(m, 256, 1), 256, 0) * 1.0); return np.tile(m, (2, 2))[:N, :N]
@mat
def damask():
    """Wallpaper that somebody was once proud of: dark green on green, browned by seventy winters, torn off in strips where the wet got behind it."""
    k = _damask(); a = noise(N, 200, 301, 3); big = noise(N, 3, 302, 5); mid = noise(N, 9, 303, 5); fib = noise(N, 420, 304, 2); ground = rgb(.205, .190, .120); ink = rgb(.088, .098, .066)
    c = mix(ground * (1 + .22 * (a - .5) + .12 * (fib - .5))[..., None], ink * (1 + .3 * (fib - .5))[..., None], np.clip(k * (.84 + .3 * (mid - .5)), 0, 1)); dc = tex('decrepit_wallpaper', 'diff') @ rgb(.3, .59, .11); dc = dc / dc.mean() - 1; c = c * (1 + dc[..., None] * 1.1).clip(.2, 1.8)
    brown = smooth(.50, .68, big * .65 + mid * .35); ring = smooth(.03, .0, np.abs(big * .65 + mid * .35 - .515)); c = mix(c, c * rgb(1.05, .66, .38) * .72, brown * .85); c = c * (1 - .42 * ring)[..., None]
    x = np.arange(N); run = blur(np.tile(noise(N, 60, 305, 3)[:1], (N, 1)), 2); run = smooth(.56, .74, run * .7 + noise(N, 5, 306, 3) * .3); c = c * (1 - .38 * run)[..., None]
    strip = (np.floor(x / 256)[None, :] * 37 % 11) / 11; edge = noise(N, 26, 307, 4) * .13 + noise(N, 4, 308, 4) * .87 + (np.broadcast_to(strip, (N, N)) - .5) * .05; gone = smooth(.655, .662, edge); curl = smooth(.630, .655, edge) * (1 - gone); dark = smooth(.690, .662, edge) * gone
    wall = tex('worn_plaster_wall', 'diff') @ rgb(.3, .59, .11); wall = (wall / wall.mean())[..., None] * rgb(.235, .195, .140) * (1 + .5 * (mid - .5))[..., None]; c = mix(c, wall, gone); c = mix(c, c * 1.5 + rgb(.05, .045, .032), curl * .6); c = c * (1 - .75 * dark)[..., None]
    h = k * .5 + a * .5 + fib * .3 + curl * 5.5 - gone * 4 + (noise(N, 14, 309, 3) - .5) * 3 * (1 - gone); n = blend_normals(height_to_normal(blur(h, .6), .7), tex('decrepit_wallpaper', 'nor'), .7); return c, n, orm(1 - .35 * dark - .2 * brown, .78 - .12 * k * (1 - gone) + .12 * gone - .22 * run)
@mat
def boards(): c, n, a = scan('old_wooden_floor_02', (.150, .098, .062), .45, 1.25); return c * (1 - .3 * smooth(.5, .7, noise(N, 4, 311, 4)))[..., None], n, a
@mat
def panelling(): return scan('dark_paneled_wood', (.125, .074, .043), .4, 1.2, 0, .8)
@mat
def peelpaint(): return scan('peeling_painted_wall', (.40, .43, .36), .5, 1.25)
PAINTS = ((.52, .47, .38), (.30, .018, .016), (.055, .075, .19), (.46, .27, .055), (.016, .016, .019), (.085, .13, .095), (.20, .05, .10), (.40, .11, .045), (.018, .012, .012), (.33, .31, .29))
@mat
def melt():
    """A wall that has been painted over so often that it has started to run: thick ropes of colour on top of each other, and every one of them ends in a drop."""
    rng = np.random.default_rng(321); H = np.zeros((N, N), 'f4'); C = np.zeros((N, N, 3), 'f4') + rgb(.10, .085, .07); wob = (noise(N, 7, 322, 3) - .5) * 26; X = (np.arange(N)[None, :] + wob) % N; Y = np.arange(N)[:, None] * np.ones((1, N))
    for k in range(430):
        w = rng.uniform(5, 15) if k > 120 else rng.uniform(16, 46); x0, y0, l = rng.uniform(0, N), rng.uniform(0, N), rng.uniform(.25, .92) * N; dx = np.abs((X - x0 + N / 2) % N - N / 2); dy = (Y - y0) % N; r = w * (.62 + .38 * smooth(0, 90, dy)) * (1 - .30 * smooth(l - 120, l - 40, dy)); drop = np.sqrt(np.maximum(0, 1 - ((dy - l) / (w * 1.5)) ** 2)) * w * 1.02; r = np.where(dy < l, np.maximum(r, drop), drop) * (dy < l + w * 1.5); r = np.where(dy < 26, r * np.sqrt(dy / 26), r)
        q = np.sqrt(np.maximum(0, 1 - (dx / np.maximum(r, .01)) ** 2)) * (r > .5); h = q * w * .55 + k * .010; on = (q > 0) & (h > H - w * .25); col = rgb(*PAINTS[int(rng.choice(len(PAINTS), p=(.15, .15, .09, .09, .16, .08, .06, .06, .09, .07)))]) * rng.uniform(.75, 1.2); m = (on * smooth(0, .30, q))[..., None]; C = C * (1 - m) + col * (.80 + .25 * q[..., None]) * m; H = np.where(on, np.maximum(h, H * .55 + h * .45), H)
    v = noise(N, 120, 323, 3); C = C * (.90 + .20 * v)[..., None]; low = blur(H, 7) - H; ao = np.clip(1 - np.maximum(0, low) * .10, .25, 1); return np.clip(C * (.55 + .45 * ao)[..., None], 0, 1), height_to_normal(blur(H, .9), .42), orm(ao, .19 + .16 * v)
@mat
def paintfloor():
    """What ran down the walls: pools of colour that were stirred once, and skinned over."""
    wx = (noise(N, 3, 331, 4) - .5) * 300; wy = (noise(N, 3, 332, 4) - .5) * 300; f = noise(N, 4, 333, 5); yy, xx = np.mgrid[0:N, 0:N]; f = f[((yy + wy) % N).astype(int), ((xx + wx) % N).astype(int)]; f = blur(f, 1.2); g = f * 26; i = np.floor(g).astype(int); t = g - i; P_ = np.array(PAINTS, 'f4'); c = P_[i * 7 % len(P_)]; d = P_[(i + 1) * 7 % len(P_)]; c = mix(c, d, smooth(.86, 1, t)); rim = np.sin(t * math.pi) ** .5; v = noise(N, 90, 334, 3); wood = tex('herringbone_parquet', 'diff') @ rgb(.3, .59, .11); dry = smooth(.60, .66, noise(N, 4, 335, 4)); c = mix(c * (.8 + .25 * v)[..., None], (wood / wood.mean())[..., None] * rgb(.13, .085, .05), dry)
    h = rim * 3.4 * (1 - dry) + v * .5; return np.clip(c, 0, 1), blend_normals(height_to_normal(blur(h, 1), .8), tex('herringbone_parquet', 'nor'), .15), orm(.88 + .12 * rim, mix(np.full((N, N, 1), .13) + .08 * v[..., None], np.full((N, N, 1), .55), dry)[..., 0])
@mat
def velour(): return scan('velour_velvet', (.36, .055, .065), .2, 1.1)
@mat
def bark(): return scan('bark_brown_02', (.33, .235, .16), .7, 1.1)
@mat
def moss(): return scan('forest_floor', (.20, .215, .095), .8, 1.2)
@mat
def grass(): return scan('forrest_ground_01', (.185, .215, .105), .75, 1.15)
@mat
def mud(): return scan('brown_mud_leaves_01', (.205, .165, .115), .7, 1.1)
@mat
def gravel(): return scan('gravel_ground_01', (.37, .345, .30), .5, 1.1)
@mat
def rock(): return scan('rock_face_03', (.34, .33, .31), .45, 1.2)
@mat
def cobble(): return scan('cobblestone_floor_08', (.33, .32, .30), .5, 1.2)
@mat
def asphalt(): return scan('asphalt_02', (.20, .20, .20), .4, 1.2)
@mat
def corrugated(): return scan('corrugated_iron', (.42, .40, .37), .8, 1.1)
@mat
def rooftile(): return scan('grey_roof_tiles', (.24, .205, .185), .6, 1.15)
@mat
def oldstone(): return scan('old_stone_wall_02', (.40, .375, .33), .55, 1.15)
@mat
def caverock(): return scan('rock_wall_08', (.30, .26, .22), .6, 1.2)
@mat
def cavefloor(): return scan('rocks_ground_04', (.27, .23, .19), .6, 1.1)
@mat
def hedge():
    """A wall of small leaves, seen from close by: thousands of them, each with its own shade, darker the deeper it sits."""
    r = np.random.default_rng(88); h = np.zeros((N, N), 'f4'); c = np.zeros((N, N, 3), 'f4') + rgb(.020, .026, .012); yy, xx = np.mgrid[-26:27, -26:27].astype('f4'); nx = np.zeros((N, N), 'f4'); ny = nx.copy()
    for k in range(5200):
        z = k / 5200; a = r.uniform(0, 6.283); s = r.uniform(11, 19); u, v = (xx * np.cos(a) + yy * np.sin(a)) / s, (-xx * np.sin(a) + yy * np.cos(a)) / (s * .52); m = u * u + v * v * (1 + .35 * u) < 1; X, Y = r.integers(0, N, 2); iy, ix = (Y + yy[m].astype(int)) % N, (X + xx[m].astype(int)) % N
        tone = rgb(.085, .135, .045) * r.uniform(.6, 1.5) * (.22 + .78 * z) + rgb(r.uniform(0, .045) * z, 0, 0); c[iy, ix] = tone * (1 - .25 * np.exp(-(v[m] * 6) ** 2))[:, None]; tx, ty = r.normal(0, .42, 2); h[iy, ix] = z; nx[iy, ix] = tx + (-np.sin(a)) * v[m] * .5; ny[iy, ix] = ty + np.cos(a) * v[m] * .5
    n = np.stack([nx, -ny, np.ones_like(nx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); return c, n * .5 + .5, orm(np.clip(.35 + .65 * h, 0, 1), .62)
def strip(c, h, n, x, y, a, l, w, bend, tone, z, rib=.5, droop=0.0, cut=None, tip=.0, keel=.55):
    """One long leaf or stalk, bent along its way, drawn over what is there. c colour, h height, n slope, all N x N and tiling (cut: a mask to draw into instead)."""
    k = max(8, int(l / .7)); t = np.linspace(0, 1, k); da = a + bend * t + droop * t ** 2; X = x + np.cumsum(np.cos(da)) * l / k; Y = y + np.cumsum(np.sin(da)) * l / k; ww = w * (1 - np.clip(t, 0, 1) ** 2.4 * (1 - tip)) * (.55 + .45 * np.minimum(1, t * 7)); v = np.linspace(-1, 1, max(3, int(w * 2 / .7)))
    PX = X[:, None] - np.sin(da)[:, None] * ww[:, None] * v; PY = Y[:, None] + np.cos(da)[:, None] * ww[:, None] * v; S_ = c.shape[0]; iy, ix = np.round(PY).astype(int), np.round(PX).astype(int)
    if cut is None: ok = np.ones_like(iy, bool); iy, ix = iy % S_, ix % S_
    else: ok = (iy >= 0) & (iy < S_) & (ix >= 0) & (ix < S_)
    shade = (1 - rib * np.exp(-(v * 7) ** 2)) * (1 - .22 * np.abs(v) ** 3) * (1 + .10 * np.sin(v * 23)); q = (np.asarray(tone, 'f4') * ((.72 + .28 * np.sin(t * 2.6 + .4))[:, None, None] * shade[None, :, None])).astype('f4'); iy, ix, V = iy[ok], ix[ok], np.broadcast_to(v, PX.shape)[ok]; D = np.broadcast_to(da[:, None], PX.shape)[ok]
    c[iy, ix] = q[ok]
    if h is not None: h[iy, ix] = z; n[iy, ix, 0] = -np.sin(D) * V * keel; n[iy, ix, 1] = np.cos(D) * V * keel
    if cut is not None: cut[iy, ix] = 1
def husks(r):
    """The colour of a corn leaf in November."""
    g = r.random(); return (rgb(.36, .29, .15) if g < .55 else rgb(.25, .25, .10) if g < .85 else rgb(.20, .13, .07)) * r.uniform(.75, 1.25)
@mat
def corn():
    """Corn that nobody came to harvest, seen from a row away: stalks, and leaves hanging over each other, black between them."""
    r = np.random.default_rng(90); c = np.zeros((N, N, 3), 'f4') + rgb(.012, .011, .007); h = np.zeros((N, N), 'f4'); n = np.zeros((N, N, 2), 'f4')
    for lay in range(4):
        z = (lay + 1) / 4; dim = .16 + .84 * z ** 1.6; xs = (np.arange(13) + .5 + r.uniform(-.36, .36, 13)) * N / 13
        for x in xs: strip(c, h, n, x, N + 2, -math.pi / 2, N + 4, r.uniform(6.5, 9.5), 0, rgb(.27, .25, .12) * r.uniform(.7, 1.15) * dim, z - .12, 0, tip=1, keel=.8); [strip(c, h, n, x - 11, y, 0, 22, 4, 0, rgb(.34, .27, .15) * dim, z - .1, 0, tip=1) for y in np.arange(r.uniform(0, 150), N, 150)]
        for x in xs:
            for y in np.arange(r.uniform(0, 120), N, 118): s = r.choice([-1, 1]); strip(c, h, n, x, y, -math.pi / 2 + s * r.uniform(.25, .7), r.uniform(250, 430), r.uniform(10, 17), s * r.uniform(.5, 1.1), husks(r) * dim, z, droop=s * r.uniform(.6, 1.9))
    g = np.dstack([n[..., 0] + .12 * (noise(N, 30, 91, 3) - .5), -n[..., 1], np.ones((N, N), 'f4')]); g /= np.linalg.norm(g, axis=-1, keepdims=True); return np.clip(c * (.8 + .4 * noise(N, 9, 92, 3))[..., None], 0, 1), g * .5 + .5, orm(np.clip(.25 + .75 * h, 0, 1), .78)
@mat
def hay():
    """Straw pressed into a bale and tied twice."""
    r = np.random.default_rng(93); c = np.zeros((N, N, 3), 'f4') + rgb(.055, .042, .020); h = np.zeros((N, N), 'f4'); n = np.zeros((N, N, 2), 'f4')
    for k in range(9000): z = k / 9000; strip(c, h, n, *r.uniform(0, N, 2), r.normal(0, .38) + (math.pi if r.random() < .5 else 0), r.uniform(70, 190), r.uniform(1.6, 3.4), r.normal(0, .25), rgb(.50, .40, .19) * r.uniform(.55, 1.25) * (.25 + .75 * z), z, .15, tip=.6)
    for y in (N * .27, N * .73): strip(c, h, n, 0, y, 0, N + 2, 5, 0, rgb(.19, .13, .07), 1, .3, tip=1)
    g = np.dstack([n[..., 0], -n[..., 1], np.ones((N, N), 'f4')]); g /= np.linalg.norm(g, axis=-1, keepdims=True); return np.clip(c, 0, 1), g * .5 + .5, orm(np.clip(.35 + .65 * h, 0, 1), .88)
@mat
def sand(): return scan('playground_sand', (.47, .375, .25), .5, 1.1)
def _flaked(c, seed, amount, under=(.42, .40, .37)):
    """Old wall paint: fine cracks, and places where it has come off and the plaster looks out."""
    w, n, a = scan('plastered_wall_04'); f = noise(N, 7, seed, 6, .58); hole = smooth(1 - amount, 1 - amount + .012, f); edge = smooth(1 - amount - .018, 1 - amount, f) * (1 - hole); hair = smooth(.0055, .0015, np.abs(noise(N, 9, seed + 1, 5, .6) - .5)) * smooth(.45, .62, noise(N, 3, seed + 2, 3))
    bare = rgb(*under) * (.75 + .5 * noise(N, 40, seed + 3, 4))[..., None]; c = mix(c, c * 1.18 + .02, edge * .6); c = mix(c, bare, hole); c = c * (1 - .55 * hair * (1 - hole))[..., None]; h = -hole * 2.2 - hair * 1.2; gy, gx = np.gradient(ndi.gaussian_filter(h, .8, mode='wrap')); q = (n * 2 - 1).copy(); q[..., 0] -= gx * 1.3; q[..., 1] += gy * 1.3; q /= np.linalg.norm(q, axis=-1, keepdims=True)
    return np.clip(c, 0, 1), q * .5 + .5, orm(np.clip(1 - .35 * hair - .25 * edge, 0, 1), np.clip(.66 + .24 * hole, 0, 1))
@mat
def mural_sky():
    """A summer sky, painted on a wall with a broad brush. 12.5 m from the floor to the top of the picture."""
    y = (1 - (np.arange(N) + .5) / N)[:, None].repeat(N, 1).astype('f4'); brush = ndi.uniform_filter1d(noise(N, 90, 301, 2), 60, axis=1, mode='wrap') - .5; c = mix(rgb(.70, .80, .80)[None, None] + 0 * y[..., None], rgb(.23, .47, .68)[None, None] + 0 * y[..., None], smooth(.26, 1.0, y)); c = c * (1 + .22 * brush)[..., None]
    r = np.random.default_rng(302); X, Y = np.meshgrid(np.arange(N, dtype='f4'), np.arange(N, dtype='f4')); cl = np.zeros((N, N), 'f4'); sh = np.zeros((N, N), 'f4')
    for cx, cy, w in ((150, 330, 150), (560, 170, 210), (880, 430, 120), (330, 560, 95), (760, 620, 70)):       # heaps of round puffs on a flat base
        for k in range(26):
            a = r.normal(0, .42); px, pr = cx + a * w * 1.25, w * r.uniform(.22, .44) * (1 - .55 * abs(a)); py = cy - pr * r.uniform(.1, 1.0) * (1 - abs(a)); d = np.hypot((X - px + N / 2) % N - N / 2, (Y - py) * 1.15) / pr; m = smooth(1.0, .86, d + .10 * brush) * smooth(5, -5, Y - cy - 4 * np.sin(X / 41.0)); light = np.clip(.62 + .42 * -((Y - py) / pr) - .10 * ((X - px + N / 2) % N - N / 2) / pr, 0, 1); sh = sh * (1 - m) + light * m; cl = np.maximum(cl, m)
    white = mix(rgb(.55, .62, .70)[None, None] + 0 * y[..., None], rgb(.93, .90, .82)[None, None] + 0 * y[..., None], np.clip(sh, 0, 1)); c = mix(c, white * (1 + .16 * brush)[..., None], cl * .96); return _flaked(c, 310, .37)
@mat
def mural_field():
    """A field of wheat with hills behind it, painted by somebody who remembered one. The same pale sky over it that the picture above begins with. 5 m high."""
    y = (1 - (np.arange(N) + .5) / N)[:, None].repeat(N, 1).astype('f4') * 5; x = (np.arange(N) / N)[None, :].repeat(N, 0).astype('f4') * 6.2832; brush = ndi.uniform_filter1d(noise(N, 90, 321, 2), 40, axis=1, mode='wrap') - .5; c = np.zeros((N, N, 3), 'f4') + rgb(.70, .80, .80); c = c * (1 + .14 * brush)[..., None]
    for top, k, a, tone in ((3.42, 1, .16, (.45, .56, .56)), (3.10, 2, .11, (.34, .44, .30)), (2.86, 1, .07, (.40, .41, .16))): c = mix(c, rgb(*tone)[None, None] * (1 + .35 * brush)[..., None], smooth(.012, -.012, y - top - a * np.sin(x * k + top * 9) - .03 * np.sin(x * 5 + top)))
    r = np.random.default_rng(322); gold = lambda: rgb(.66, .47, .15) * r.uniform(.62, 1.22) + rgb(0, .03, 0) * r.random()
    for lay in range(7):        # row behind row, each a little lower and brighter than the one before
        f = lay / 6; top = 2.82 - 1.45 * f; dim = .62 + .42 * f; c = mix(c, rgb(.33, .22, .06)[None, None] * dim * (1 + .4 * brush)[..., None], smooth(.02, -.10, y - top + .22))
        for _ in range(150 + 14 * lay):
            px = r.uniform(0, N); h = (top + r.normal(0, .07)) * N / 5; l = r.uniform(.35, .75) * N / 5; lean = r.normal(0, .10); w = 1.0 + 1.1 * f; strip(c, None, None, px, N - h + l, -math.pi / 2 + lean, l, w, lean, gold() * dim * .85, 0, .1, tip=1); ex, ey = px + math.sin(lean * 1.5) * l, N - h
            for s in range(5): strip(c, None, None, ex + lean * 4 * s, ey + 5.5 * s * (1 + f * .6), -math.pi / 2 + (-1) ** s * .55 + lean, 9 + 8 * f, 2.0 + 1.8 * f, -(-1) ** s * .5, gold() * dim, 0, .2)
    return _flaked(c, 330, .36)
@mat
def mural_jungle():
    """The forest outside, the way the troop remembers it: a low sun, hills in the haze, and leaf behind leaf behind leaf. Painted straight on to the wall, 11 m high and 11 m round."""
    from PIL import Image as _I, ImageDraw as _D, ImageFilter as _F
    K, H = 2 * N, 11.0; r = np.random.default_rng(911); u = K / H; Y = lambda y: K - y * u; y = (np.linspace(H, 0, K))[:, None].repeat(K, 1).astype('f4'); x = np.linspace(0, H, K)[None, :].repeat(K, 0).astype('f4')
    stops = ((0, (.98, .60, .30)), (4.2, (.99, .58, .30)), (5.6, (.96, .44, .34)), (7.4, (.80, .36, .46)), (9.2, (.50, .34, .60)), (11, (.24, .30, .56))); c = np.stack([np.interp(y, [q[0] for q in stops], [q[1][i] for q in stops]) for i in range(3)], -1); d = np.hypot(x - 7.6, y - 7.3); c = c + np.clip(1.5 - d, 0, 1.5)[..., None] ** 2 * np.array((.16, .15, .08)); c = np.where(d[..., None] < .78, np.array((1.0, .84, .52)), c)
    for k, (t, a, b, tone) in enumerate(((5.3, .55, .22, (.74, .36, .40)), (4.8, .45, .30, (.44, .30, .42)), (4.3, .40, .25, (.20, .29, .38)))): h = t + a * np.sin(x * 2 * np.pi / H * (1 + k) + k * 2.1) + b * np.sin(x * 2 * np.pi / H * (3 + k) + k); c = np.where((y < h)[..., None], np.array(tone) * (.90 + .16 * np.clip((h - y) / 1.5, 0, 1)[..., None]), c)
    im = _I.fromarray((np.clip(c, 0, 1) * 255).astype('u1')); g = _D.Draw(im)
    def poly(P, col):
        for o in (-K, 0, K): g.polygon([(float(a) + o, float(b)) for a, b in P], fill=tuple(int(255 * min(1, max(0, v))) for v in col))
    def line(P, w, col):
        for o in (-K, 0, K): g.line([(float(a) + o, float(b)) for a, b in P], fill=tuple(int(255 * min(1, max(0, v))) for v in col), width=max(1, int(w)), joint='curve')
    def spine(px, py, ang, l, bend, n=16):
        P = [(px * u, Y(py))]; a = ang
        for i in range(n): a += bend / n; P.append((P[-1][0] + math.cos(a) * l * u / n, P[-1][1] - math.sin(a) * l * u / n))
        return np.array(P)
    def frond(px, py, ang, l, bend, col, k=1.0):          # a palm leaf
        P = spine(px, py, ang, l, bend, 20); T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]
        for i in range(2, 21):
            for s in (-1, 1): L = l * u * .34 * math.sin(math.pi * min(1, i / 20 * .86 + .12)) ** .7; t = T[i]; m = np.array((-t[1], t[0])) * s; v = t * .62 + m * .80; v = v / np.linalg.norm(v); e = P[i] + v * L + np.array((0, .10 * L)); w = np.array((-v[1], v[0])) * L * .075; poly([P[i] - w, P[i] + v * L * .45 - w * 1.3, e, P[i] + v * L * .45 + w * 1.3, P[i] + w], np.array(col) * (1.0 if s > 0 else .80) * r.uniform(.90, 1.10))
        line(P, 4 * k, np.array(col) * 1.25)
    def blade(px, py, ang, l, bend, col, wide=.17):       # a banana leaf
        P = spine(px, py, ang, l, bend); T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]; M = np.stack([-T[:, 1], T[:, 0]], 1); q = np.linspace(0, 1, len(P)); w = (l * u * wide * np.sin(np.pi * np.clip(q * .94 + .05, 0, 1)) ** .62)[:, None]
        poly(list(P + M * w) + list((P)[::-1]), np.array(col)); poly(list(P - M * w) + list((P)[::-1]), np.array(col) * .80)
        for i in range(2, len(P) - 1):
            for s in (-1, 1): line([P[i], P[min(i + 2, len(P) - 1)] + M[i] * w[i] * s * .92], 2, np.array(col) * (1.16 if s < 0 else .88))
        line(P, 6, np.array(col) * 1.32)
    def monstera(px, py, ang, l, col):                     # the one with the holes
        a0 = ang; c0 = np.array((px * u, Y(py))); R = l * u * .5; n = 72; P = []
        for i in range(n + 1): t = -math.pi + 2 * math.pi * i / n; rr = R * (1.02 - .42 * abs(t) / math.pi) * (1 - .24 * math.exp(-((abs(t) - math.pi) / .28) ** 2)); cut = .50 if (abs(t) > .40 and abs(t) < 2.5 and i % 9 in (4,)) else 1; q = t + a0; P.append(c0 + np.array((math.cos(q), -math.sin(q))) * rr * cut)
        poly(P, col); tip = c0 + np.array((math.cos(a0), -math.sin(a0))) * R * .95; line([c0 - (tip - c0) * .5, tip], 6, np.array(col) * 1.3)
        for k in range(1, 6):
            for s in (-1, 1): b = c0 + (tip - c0) * (k / 6 * 1.1 - .35); q = a0 + s * (.95 - .06 * k); line([b, b + np.array((math.cos(q), -math.sin(q))) * R * (.80 - .07 * k)], 3, np.array(col) * 1.18)
    greens = ((.25, .40, .42), (.14, .38, .36), (.10, .40, .27), (.13, .46, .24), (.07, .30, .20), (.04, .19, .15))
    for lay, (col, top, n) in enumerate(zip(greens, (7.0, 6.5, 5.9, 5.1, 3.9, 2.6), (12, 13, 14, 15, 16, 18))):
        poly([(-K, K), (-K, Y(top - 2.0))] + [(i * K / 24, Y(top - 2.0 + .3 * math.sin(i * 1.7 + lay))) for i in range(-24, 49)] + [(2 * K, K)], np.array(col) * .80)
        for i in range(n):
            px = (i + r.uniform(-.35, .35)) * H / n; py = top - r.uniform(1.6, 2.5); v = np.array(col) * r.uniform(.84, 1.20) + np.array((r.uniform(0, .05), 0, r.uniform(-.02, .04))); k = r.integers(3); a = math.pi / 2 + r.normal(0, .45)
            if k == 0: frond(px, py, a, r.uniform(2.0, 3.1), -np.sign(math.cos(a) * -1 + 1e-3) * -r.uniform(.4, 1.1) * (-1 if math.cos(a) > 0 else 1) * -1, v)
            elif k == 1: blade(px, py, a, r.uniform(1.9, 2.9), (1 if math.cos(a) < 0 else -1) * r.uniform(.2, .8), v, r.uniform(.13, .19))
            else: line([(px * u, Y(py)), ((px + .1) * u, Y(py + .7))], 7, v * .8); monstera(px + .1, py + 1.1, a, r.uniform(1.0, 1.6), v)
    for i in range(13):        # and what hangs down from above
        px = (i + r.uniform(-.3, .3)) * H / 13; v = np.array((.08, .30, .26)) * r.uniform(.8, 1.5); (frond if i % 2 else blade)(px, 11.3, -math.pi / 2 + r.normal(0, .5), r.uniform(1.3, 2.3), r.normal(0, .5), v)
    for px, py, s in ((2.4, 7.6, .30), (3.2, 8.0, .22), (1.9, 8.1, .18), (9.6, 7.9, .20)): q = lambda a, b: ((px + a * s) * u, Y(py + b * s)); line([q(-1, .25), q(-.5, .55), q(0, 0), q(.5, .55), q(1, .25)], 7 * s / .3, (.12, .12, .22))
    c = np.asarray(im.resize((N, N), _I.LANCZOS), 'f4') / 255; brush = ndi.uniform_filter1d(noise(N, 80, 912, 2), 30, axis=1, mode='wrap') - .5; return _flaked(np.clip(c ** 1.9 * (1 + .22 * brush[..., None]), 0, 1), 914, .20)
@mat
def cloth(): return scan('denim_fabric', (.30, .37, .37), .45, .9)
@mat
def acoustic_red():
    c, n, a = wallpaper(); return recolor(c, (.42, .055, .045), .3, 1.5), n, a

@mat
def macro():
    """Large-scale breakup shared by every surface: R=grime, G=streaks, B=soft variation."""
    r = smooth(.42, .80, noise(N, 5, 61, 6, .55)); g0 = noise(N, 60, 62, 1); st = ndi.uniform_filter1d(g0, 160, axis=0, mode='wrap')
    st = smooth(.52, .70, st) * smooth(.35, .7, noise(N, 6, 63, 3)); return np.stack([r, st, noise(N, 3, 64, 4)], -1), None, None

if __name__ == '__main__':
    names = sys.argv[1:] or list(M); enc = Encoder(); prev = []
    for k in names:
        c, n, r = M[k](); d = f'{OUT}/tex'
        enc.add(f'{d}/{k}_c.ktx2', c, srgb=n is not None, quality=200)
        if n is not None:
            enc.add(f'{d}/{k}_n.ktx2', n, mode='uastc', srgb=False, normal=True, rdo=2)
            enc.add(f'{d}/{k}_r.ktx2', r, srgb=False, quality=150)
        lit = np.clip(c if n is None else lin2srgb(srgb2lin(c) * (np.clip((n * 2 - 1) @ rgb(-.45, .5, .74), 0, 1) ** 1.2)[..., None] * 1.5 * (r[..., :1])), 0, 1)
        prev.append(lit[:512, :512])
    if os.environ.get('PREVIEW'):
        w = 6; prev += [np.zeros((512, 512, 3), 'f4')] * (-len(prev) % w)
        save_png(os.environ['PREVIEW'], np.vstack([np.hstack(prev[i:i + w]) for i in range(0, len(prev), w)])[::1, ::1])
    if not os.environ.get('NOENC'): enc.run()
