"""Plants that are painted instead of scanned: grass, reeds, ivy, bare twigs and hedge leaves, as small cut-out models next to the Poly Haven ones.

Each one is written as an ordinary glTF model into the art cache, so everything after that treats it like any other prop.
"""
import json, math, os, struct
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi
from common import CACHE
S = 1024

def _canvas(): return Image.new('L', (S, S)), np.zeros((S, S, 3), 'f4')
def _save(name, a, c, px=512):
    """Colour spreads out under the transparent parts, so edges never pick up a dark fringe."""
    a = np.asarray(a, 'f4') / 255; k = a > .5; i = ndi.distance_transform_edt(~k, return_distances=False, return_indices=True); c = c[tuple(i)]; d = f'{CACHE}/models/{name}/textures'; os.makedirs(d, exist_ok=True)
    Image.fromarray((np.dstack([np.clip(c, 0, 1), a]) * 255 + .5).astype('u1')).resize((px, px), Image.LANCZOS).save(f'{d}/{name}_diff.png')
def _blade(d, col, C, x, y, a, l, w, bend, tone, n=14, mid=True):
    """One tapering, bending leaf of grass."""
    L, R = [], []
    for k in range(n + 1):
        t = k / n; ww = w * (1 - t) ** .7 * (.65 + .35 * min(1, t * 5)); nx, ny = -math.sin(a), math.cos(a); L.append((x + nx * ww, y + ny * ww)); R.append((x - nx * ww, y - ny * ww)); x += math.cos(a) * l / n; y += math.sin(a) * l / n; a += bend / n
    poly = L + R[::-1]; d.polygon(poly, 255); m = Image.new('L', (S, S)); ImageDraw.Draw(m).polygon(poly, 255); k = np.asarray(m) > 0; yy = np.where(k)[0]
    if len(yy): g = (S - np.where(k)[0]) / S; C[k] = np.asarray(tone) * (.45 + .75 * g[:, None])
def _model(name, quads, rough=.9):
    """quads: list of (P 4x3, UV 4x2, up normal weight)."""
    P, N, U, I = [], [], [], []
    for q, uv, n in quads: k = len(P) * 1; k = sum(len(x) for x in P); P.append(np.asarray(q, 'f4')); U.append(np.asarray(uv, 'f4')); N.append(np.tile(np.asarray(n, 'f4') / np.linalg.norm(n), (len(q), 1)).astype('f4')); m = len(q) // 2 - 1; I += [np.array([(k + 2 * i, k + 2 * i + 1, k + 2 * i + 3, k + 2 * i, k + 2 * i + 3, k + 2 * i + 2) for i in range(m)]).ravel()]
    P, N, U, I = np.concatenate(P), np.concatenate(N), np.concatenate(U), np.concatenate(I).astype('u4'); b = P.tobytes() + N.tobytes() + U.tobytes() + I.tobytes(); o = np.cumsum([0, P.nbytes, N.nbytes, U.nbytes]).tolist(); d = f'{CACHE}/models/{name}'; os.makedirs(d, exist_ok=True); open(f'{d}/{name}.bin', 'wb').write(b)
    json.dump(dict(asset=dict(version='2.0'), scene=0, scenes=[dict(nodes=[0])], nodes=[dict(mesh=0, name=name)], meshes=[dict(name=name, primitives=[dict(attributes=dict(POSITION=0, NORMAL=1, TEXCOORD_0=2), indices=3, material=0)])],
        materials=[dict(name=name, alphaMode='MASK', alphaCutoff=.45, doubleSided=True, pbrMetallicRoughness=dict(baseColorTexture=dict(index=0), metallicFactor=0, roughnessFactor=rough))], textures=[dict(source=0)], images=[dict(uri=f'textures/{name}_diff.png')], buffers=[dict(uri=f'{name}.bin', byteLength=len(b))],
        bufferViews=[dict(buffer=0, byteOffset=o[i], byteLength=n) for i, n in enumerate((P.nbytes, N.nbytes, U.nbytes, I.nbytes))],
        accessors=[dict(bufferView=0, componentType=5126, count=len(P), type='VEC3', min=P.min(0).tolist(), max=P.max(0).tolist()), dict(bufferView=1, componentType=5126, count=len(P), type='VEC3'), dict(bufferView=2, componentType=5126, count=len(P), type='VEC2'), dict(bufferView=3, componentType=5125, count=len(I), type='SCALAR')]), open(f'{d}/{name}.gltf', 'w'))
def _cards(n, w, h, lean=.25, base=0.0, off=.0, bow=.0):
    """Crossed upright cards in three rows, so they can bow outwards."""
    out = []
    for k in range(n):
        a = math.pi * k / n + .3; u = np.array([math.cos(a), 0, math.sin(a)]); o = np.array([-u[2], 0, u[0]]) * (1 if k % 2 else -1); rows, uv = [], []
        for t in (0, .5, 1): y = base + h * t; c = o * (off + lean * t * t * h) + np.array([0, y - bow * t * t, 0]); rows += [c - u * w / 2, c + u * w / 2]; uv += [(0, 1 - t), (1, 1 - t)]
        out.append((rows, uv, (0, 1, 0)))
    return out

def grass(name='grass_tuft', share=.25, straw=(.36, .31, .17)):
    r = np.random.default_rng(5); im, C = _canvas(); d = ImageDraw.Draw(im)
    for _ in range(120): x = r.uniform(120, 904); g = r.uniform(.75, 1.2); dry = r.random() < share; _blade(d, None, C, x, S + 4, -math.pi / 2 + (x - 512) / 900 + r.normal(0, .12), r.uniform(360, 900), r.uniform(5, 11), r.normal(0, .8), (np.array(straw) if dry else np.array((.20, .27, .10))) * g)
    _save(name, im, C); _model(name, _cards(3, .62, .46, .22))
def reeds():
    r = np.random.default_rng(6); im, C = _canvas(); d = ImageDraw.Draw(im)
    for _ in range(46): x = r.uniform(200, 824); _blade(d, None, C, x, S + 4, -math.pi / 2 + (x - 512) / 2200 + r.normal(0, .05), r.uniform(620, 1010), r.uniform(5, 9), r.normal(0, .35), np.array((.33, .32, .16)) * r.uniform(.7, 1.2))
    for _ in range(9):
        x = r.uniform(280, 744); top = r.uniform(60, 260); d.line((x, S, x + 6, top), 255, 5); C[int(top):, int(x) - 4:int(x) + 12] = (.30, .27, .14); d.ellipse((x - 9, top - 10, x + 17, top + 130), 255); yy, xx = np.mgrid[0:S, 0:S]; C[(np.abs(xx - x - 4) < 16) & (yy > top - 14) & (yy < top + 134)] = (.17, .09, .045)
    _save('reed_clump', im, C); _model('reed_clump', _cards(3, .9, 1.55, .06))
def twigs():
    """The outermost, leafless twigs of a dead tree: one flat fan, used many times over."""
    r = np.random.default_rng(7); im, C = _canvas(); d = ImageDraw.Draw(im); C[:] = (.115, .092, .072)
    def grow(x, y, a, w, l, dep):
        n = int(l / 26)
        for k in range(n):
            nx, ny = x + math.cos(a) * 26, y + math.sin(a) * 26; d.line((x, y, nx, ny), 255, max(3, int(w))); x, y = nx, ny; a += r.normal(0, .13); w *= .955
            if dep and r.random() < .40: grow(x, y, a + r.choice([-1, 1]) * r.uniform(.4, .95), w * .72, l * r.uniform(.35, .62), dep - 1)
    grow(512, S + 6, -math.pi / 2, 17, 980, 3); grow(500, S - 120, -math.pi / 2 - .75, 11, 620, 2); grow(524, S - 220, -math.pi / 2 + .8, 11, 600, 2); _save('twig_fan', im, C)
    q = []
    for k in range(2): a = math.pi / 2 * k + .2; u = np.array([math.cos(a), 0, math.sin(a)]); q.append(([-u * .62, u * .62, -u * .66 + [0, .7, 0], u * .66 + [0, .7, 0], -u * .6 + [0, 1.35, 0], u * .6 + [0, 1.35, 0]], [(0, 1), (1, 1), (0, .5), (1, .5), (0, 0), (1, 0)], (0, 1, 0)))
    _model('twig_fan', q)
def ivy():
    r = np.random.default_rng(8); im, C = _canvas(); d = ImageDraw.Draw(im)
    def leaf(x, y, s, a, tone):
        p = [(x + math.cos(a + t) * s * k, y + math.sin(a + t) * s * k) for t, k in ((0, 1.1), (.5, .55), (1.15, .85), (1.9, .5), (2.7, .62), (3.58, .62), (4.38, .5), (5.13, .85), (5.78, .55))]; d.polygon(p, 255); m = Image.new('L', (S, S)); ImageDraw.Draw(m).polygon(p, 255); C[np.asarray(m) > 0] = tone
        ImageDraw.Draw(m)
    for _ in range(15):
        x = r.uniform(60, 964); y = 0; l = r.uniform(420, 1010); a = math.pi / 2
        while y < l: nx, ny = x + r.normal(0, 7), y + 20; d.line((x, y, nx, ny), 255, 5); C[int(y):int(ny) + 1, max(0, int(x) - 6):int(x) + 7] = (.13, .10, .06); x, y = nx, ny; [leaf(x + r.normal(0, 26), y + r.normal(0, 10), r.uniform(15, 31), r.uniform(0, 6.28), np.array((.11, .19, .065)) * r.uniform(.55, 1.45) + (r.uniform(0, .06), 0, 0)) for _ in range(2)]
    _save('ivy_hang', im, C); _model('ivy_hang', [([(-.6, -1.3, .02), (.6, -1.3, .02), (-.6, -.6, .07), (.6, -.6, .07), (-.6, 0, 0), (.6, 0, 0)], [(0, 1), (1, 1), (0, .46), (1, .46), (0, 0), (1, 0)], (0, .5, 1))])
def fringe():
    """Shoots that stick out of a hedge nobody has cut for years."""
    r = np.random.default_rng(9); im, C = _canvas(); d = ImageDraw.Draw(im)
    for _ in range(30):
        x = r.uniform(60, 964); y = S; a = -math.pi / 2 + r.normal(0, .25)
        for k in range(int(r.uniform(12, 34))):
            nx, ny = x + math.cos(a) * 26, y + math.sin(a) * 26; d.line((x, y, nx, ny), 255, 6); C[max(0, int(ny)):int(y) + 1, max(0, int(min(x, nx)) - 6):int(max(x, nx)) + 7] = (.12, .10, .055); x, y = nx, ny; a += r.normal(0, .12)
            for sd in (-1, 1): q = a + sd * 1.0; s = r.uniform(15, 25); cx, cy = x + math.cos(q) * s, y + math.sin(q) * s; p = [(cx + math.cos(q + t) * s * m, cy + math.sin(q + t) * s * m) for t, m in ((0, 1), (.8, .55), (2.34, .55), (3.14, 1), (3.94, .55), (5.48, .55))]; d.polygon(p, 255); m = Image.new('L', (S, S)); ImageDraw.Draw(m).polygon(p, 255); C[np.asarray(m) > 0] = np.array((.10, .165, .055)) * r.uniform(.55, 1.5)
    _save('hedge_shoots', im, C); _model('hedge_shoots', _cards(2, 1.1, .42, .3, -.06))
def _corn(name, px, plants, top, seed):
    """Corn stalks as cut-outs. top: only the upper end of the plants, for the edge of a wall of corn."""
    from materials import strip, husks
    r = np.random.default_rng(seed); C = np.zeros((S, S, 3), 'f4'); cut = np.zeros((S, S), 'f4'); k = 1.0 if top else .62
    for x in np.linspace(S * (.12 if top else .40), S * (.88 if top else .60), plants) + r.uniform(-26, 26, plants):
        y0, y1 = S + 4, r.uniform(200, 380) if top else r.uniform(120, 210); lean = r.normal(0, .03); tone = np.array((.27, .24, .12)) * r.uniform(.75, 1.15); strip(C, None, None, x, y0, -math.pi / 2 + lean, y0 - y1, 8.5 * k, 0, tone, 0, 0, cut=cut, tip=.6)
        for y in np.arange(y1 + 30, S - 20, 92 if top else 74): s_ = r.choice([-1, 1]); strip(C, None, None, x + (y0 - y) * lean, y, -math.pi / 2 + s_ * r.uniform(.3, .75), r.uniform(230, 400) * k * (1 if top else 1.25), r.uniform(10, 16) * k, s_ * r.uniform(.4, 1.0), husks(r) * (.5 + .6 * (1 - y / S)), 0, droop=s_ * r.uniform(.7, 2.0), cut=cut)
        xt = x + (y0 - y1) * lean
        for _ in range(9): strip(C, None, None, xt, y1 + 8, -math.pi / 2 + r.normal(0, .34), r.uniform(90, 190) * (1 if top else .7), 3.6 * (1 if top else .8), r.normal(0, .5), np.array((.34, .25, .13)) * r.uniform(.7, 1.15), 0, 0, cut=cut, tip=.5)
    _save(name, cut * 255, C, px)
def corn_top(): _corn('corn_top', 512, 6, True, 11); _model('corn_top', _cards(1, 1.55, 1.25, .10) + _cards(1, 1.5, 1.1, -.16))
def corn_stand(): _corn('corn_stand', 1024, 3, False, 12); _model('corn_stand', _cards(3, 1.5, 2.75, .05))
PLANTS = dict(corn_top=corn_top, corn_stand=corn_stand, grass_tuft=grass, grass_dry=lambda: grass('grass_dry', .94, (.66, .53, .28)), reed_clump=reeds, twig_fan=twigs, ivy_hang=ivy, hedge_shoots=fringe)
def ensure():
    for n, f in PLANTS.items():
        if not os.path.exists(f'{CACHE}/models/{n}/{n}.gltf'): print('painting', n, flush=True); f()
if __name__ == '__main__': [f() for f in PLANTS.values()]
