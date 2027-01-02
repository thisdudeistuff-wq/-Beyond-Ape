"""Surface, level and character textures -> Unity textures with import settings. Source: PNGs written by the art scripts (ART_PNG)."""
import os, sys, concurrent.futures as cf
import numpy as np
from PIL import Image
from uy import *
Image.MAX_IMAGE_PIXELS = None
SRC = os.environ.get('ART_PNG', os.path.join(ROOT, 'tools', 'art', 'out')); T = BASE + '/Art/Textures'
HERE = os.path.dirname(os.path.abspath(__file__)); NICE = dict(c='Color', n='Normal', r='Mask')
def pascal(s): return ''.join(w[:1].upper() + w[1:] for w in s.split('_'))
def tpath(folder, name, k, ext): return f'{T}/{folder}/{pascal(name)}{NICE[k]}.{ext}'
def has_alpha(im): return im.mode == 'RGBA' and np.asarray(im.getchannel('A')).min() < 250
def put(src, dst, kind, jpg=True, **k):
    im = Image.open(src); a = has_alpha(im); jpg = jpg and not a; dst = dst + ('.jpg' if jpg else '.png'); p = full(dst); os.makedirs(os.path.dirname(p), exist_ok=True)
    if not os.path.exists(p) or os.path.getmtime(p) < os.path.getmtime(src):
        if jpg: im.convert('RGB').save(p, quality=95, subsampling=0, optimize=True)
        else: im.convert('RGBA' if a else 'RGB').save(p, optimize=True)
    written.add(dst); meta_tex(dst, kind, size=max(2048, 2 ** int(np.ceil(np.log2(max(im.size))))), **k); return dst
KIND = dict(c='color', n='normal', r='data'); ASTC = dict(c=50, n=49, r=51)
def jobs():
    j = []
    for f in sorted(os.listdir(SRC + '/tex')):
        b = f[:-4]
        if b == 'decals': j.append((f'{SRC}/tex/{f}', f'{T}/Surfaces/Decals', 'color', dict(wrap=1, android=50))); continue
        if b == 'macro_c': j.append((f'{SRC}/tex/{f}', f'{T}/Surfaces/Macro', 'data', dict(android=51))); continue
        n, k = b.rsplit('_', 1); j.append((f'{SRC}/tex/{f}', f'{T}/Surfaces/{pascal(n)}{NICE[k]}', KIND[k], dict(android=ASTC[k], aniso=6 if k != 'r' else 2, coverage=(n == 'grate' and k == 'c'))))
    for k, e in zip('cnr', ('png', 'jpg', 'jpg')): j.append((f'{HERE}/pictures/blood_{k}.{e}', f'{T}/Surfaces/Blood{NICE[k]}', KIND[k], dict(android=ASTC[k] if k != 'r' else 51, wrap=1, aniso=6 if k == 'c' else 2)))      # bloodsheet.py painted it
    for f in sorted(os.listdir(SRC + '/chars')):
        if f.endswith('.png'): n, k = f[:-4].rsplit('_', 1); j.append((f'{SRC}/chars/{f}', f'{T}/Characters/{pascal(n)}{NICE[k]}', KIND[k], dict(android=ASTC[k], wrap=1)))
    for l in ('lobby', 'yellow', 'pipes', 'baths', 'sandbox', 'sanctuary', 'party', 'simon', 'street', 'lava', 'kitchen', 'lair', 'harvest'):
        j.append((f'{SRC}/levels/{l}_lm.png', f'{T}/Levels/{pascal(l)}Light', 'color', dict(android=48, wrap=1, mips=0, aniso=1, jpg=False)))
        j.append((f'{SRC}/levels/{l}_dir.png', f'{T}/Levels/{pascal(l)}Direction', 'data', dict(android=50, wrap=1, mips=0, aniso=1, jpg=True)))
        for k in 'cnr': j.append((f'{SRC}/levels/{l}_props_{k}.png', f'{T}/Levels/{pascal(l)}Props{NICE[k]}', KIND[k], dict(android=ASTC[k], wrap=1, coverage=k == 'c')))
    return j
def find(stem):
    """Path of a texture whatever its extension."""
    for e in ('.jpg', '.png'):
        if os.path.exists(full(stem + e)): return stem + e
    raise FileNotFoundError(stem)
def run():
    with cf.ThreadPoolExecutor(8) as ex: list(ex.map(lambda q: put(q[0], q[1], q[2], **q[3]), jobs()))
if __name__ == '__main__': run()
