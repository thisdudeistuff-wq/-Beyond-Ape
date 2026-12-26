"""Build the game's tiling PBR materials. usage: materials.py [name ...]   (env ART_CACHE = Poly Haven cache)

Each material yields <name>_c (albedo), <name>_n (GL normal), <name>_r (R=AO, G=roughness, B=metalness).
"""
import sys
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
