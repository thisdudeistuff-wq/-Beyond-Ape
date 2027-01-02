"""Moving pieces modelled by tools/art/things.py: what hangs on the hook line of the Pipeworks, and the burning heart every pipe there leads to."""
import os
import numpy as np
from PIL import Image
from ub import *
from levels import shader, tex3
import pieces as PC, textures as X
HERE = os.path.dirname(os.path.abspath(__file__))
def cracks(n=512):
    """Where the heart glows: wandering cracks between dark crust. Repeats at its edges."""
    r = np.random.default_rng(3); y, x = np.mgrid[0:n, 0:n] / n
    def noise(k):
        g = r.random((k, k)); a, b = y * k, x * k; i, j = a.astype(int), b.astype(int); f, h = a - i, b - j; f = f * f * (3 - 2 * f); h = h * h * (3 - 2 * h); q = lambda u, v: g[u % k, v % k]; return (q(i, j) * (1 - h) + q(i, j + 1) * h) * (1 - f) + (q(i + 1, j) * (1 - h) + q(i + 1, j + 1) * h) * f
    a = noise(5) * .6 + noise(11) * .3 + noise(23) * .1; b = noise(7) * .6 + noise(17) * .4; deep = noise(4); c = np.maximum(np.clip(1 - abs(a - .5) * 13, 0, 1), .8 * np.clip(1 - abs(b - .5) * 17, 0, 1)) * (.35 + .9 * deep); c = np.clip(c + .16 * noise(9) + .05 * noise(60), 0, 1) ** 1.3
    return Image.fromarray((np.stack([c, c ** 1.7 * .9, c ** 2.6 * .8], -1).clip(0, 1) * 255).astype('u1'))
def build():
    """Returns (meshes, materials)."""
    D = np.load(f'{HERE}/things.npz'); F = MeshFile(f'{BASE}/Art/Meshes/Things.asset'); r = {}; T = X.T
    def add(key, name, parts):
        P, N, U, I, n = [], [], [], [], 0
        for p in parts: q = lambda k: D[f'{p}/{k}']; P.append(q('P') * [1, 1, -1]); N.append(q('N') * [1, 1, -1]); U.append(q('U')); I.append(q('I')[:, ::-1] + n); n += len(P[-1])
        r[key] = PC.flat(F, name, np.concatenate(P), np.concatenate(N), np.concatenate(U), np.concatenate(I).reshape(-1))
    for v in range(3): add(('hung', v), f'Hung {v + 1}', [f'hung{v}/{m}' for m in ('shroud', 'rope', 'hide')]); add(('hook', v), f'Hook {v + 1}', [f'hung{v}/steel_dark'])
    add('ember', 'Heart Ember', ['heart/ember']); add('gut', 'Heart Flesh', ['heart/gut']); F.save(); S = lambda n: tex3(f'{T}/Surfaces/{n}'); c = lambda n, t, tint, rough=0, metal=0, glow=(0, 0, 0), **k: material(f'{BASE}/Art/Materials/Props/{n}.mat', shader('Character'), {**t, **k}, dict(_RoughnessOffset=rough, _MetallicOffset=metal, _Rim=.25), dict(_BaseColor=(*tint, 1), _EmissionColor=(*glow, 1)))
    hot = tex(PC.put(cracks(), f'{T}/Props/HeartGlow', wrap=0, aniso=2, android=50)); return r, dict(hung=c('Hung Cloth', S('Cloth'), (.78, .40, .30), -.12), hook=c('Hook Iron', S('Rust'), (.42, .38, .36), -.1, .4), gut=c('Heart Flesh', S('Bark'), (1.10, .13, .09), -.42), ember=c('Heart Ember', S('Rust'), (.30, .12, .08), -.1, 0, (1.5, .42, .06), _EmissionMap=hot))
