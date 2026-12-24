"""What flies off when something comes apart: six small lumps, as tidy and simple as the insides of the ape, in one little atlas. usage: chunks.py [out folder]"""
import sys
from sdf import *
from common import *
RED, BONE, PIPE, PLUM = range(1, 5)
def lump(name):
    S = Sculpt(); rng = np.random.default_rng(sum(map(ord, name)))
    if name == 'lump':
        S.ell((0, 0, 0), (.030, .022, .026), .010, 0, RED)
        for i in range(5): a = i * 1.26 + rng.random(); S.ell((math.sin(a) * .020, rng.uniform(-.010, .010), math.cos(a) * .017), rng.uniform(.010, .017), .009, 0, RED)
    elif name == 'slab':      # skin on one side, meat on the other
        S.box((0, 0, 0), (.040, .011, .028), .010, .006, 0, RED); S.ell((.020, .006, .010), (.020, .012, .015), .010, 0, RED); S.ell((-.026, -.004, -.016), (.016, .012, .014), .010, 0, RED)
    elif name == 'bone': S.cone((-.036, 0, 0), (.036, 0, 0), .0085, .0085, .004, 0, BONE); [S.ell((x * .040, .006 * y, 0), .0125, .005, 0, BONE) for x in (-1, 1) for y in (-1, 1)]; S.ell((.004, 0, 0), (.022, .0135, .0135), .006, 0, RED)
    elif name == 'rib': S.path([(-.052, -.006, 0), (-.028, .012, .002), (.004, .018, .002), (.034, .010, 0), (.052, -.010, -.002)], [.0068, .0078, .0082, .0074, .0050], .003, bone=0, mat=BONE); S.ell((-.046, -.004, 0), (.016, .012, .013), .007, 0, RED)
    elif name == 'tube': S.path([(-.050, 0, .008), (-.026, .008, -.012), (.002, -.002, -.004), (.026, .002, .014), (.050, .006, -.004)], [.0095, .0115, .0100, .0115, .0090], .004, bone=0, mat=PIPE)
    else: S.ell((0, 0, 0), (.024, .019, .021), .006, 0, PLUM); S.ell((.016, .006, .004), (.015, .013, .014), .008, 0, PLUM); S.path([(-.010, .012, 0), (-.022, .024, .004)], [.006, .004], .005, bone=0, mat=PIPE)
    return S
TINT = {RED: ('a02a2c', .36), BONE: ('e9dcc0', .42), PIPE: ('cf9a8c', .32), PLUM: ('7a2c3c', .32)}
def part(name, st=.0016):
    S = lump(name); P, I = S.mesh(st); P, I = simplify(P, I, 420)
    def shade(q, nn, x):
        w = worley(q * 46, 9); edge = np.minimum((w[:, 1] - w[:, 0]) * 3, 1); n = fbm(q, 60, 3, 7)
        if x.get('height'): return -ss(.45, 0, edge) * .0008 + n * .0004
        Q = S.Q(); mat = Q[np.argmin(prims(Q, q), 1), 4].astype(int); m = np.zeros((len(q), 3)); ro = np.zeros(len(q))
        for k, (c, r) in TINT.items():
            i = mat == k; c = col(c) * (.86 + .3 * n)[:, None]
            if k == RED: c = lerp(c, col('5c191d'), (ss(.34, .02, edge) * .65)[:, None]); c = lerp(c, col('c26a58'), (ss(.25, .6, fbm(q, 34, 2, 12)) * .55)[:, None])
            if k in (BONE, PIPE): c = lerp(c, col('8e2420'), (ss(.05, .5, fbm(q, 40, 3, 45)) * .6)[:, None])
            m[i] = c[i]; ro[i] = r
        if name == 'slab': u = ss(.0085, .0115, q[:, 1] + .001 * n); f = ss(.0035, .0055, q[:, 1]) * (1 - u); m = lerp(m, col('e6b98a'), f[:, None]); m = lerp(m, col('3c2418'), u[:, None]); ro = lerp(ro, .75, u)
        return m * (.45 + .55 * x['ao'])[:, None], ro, np.zeros(len(q)), np.zeros(len(q)), -ss(.45, 0, edge) * .0008 + n * .0004
    return Part(P, I, shade, sculpt=S, bones=0, group=name)
if __name__ == '__main__': build('chunks', [part(n) for n in ('lump', 'slab', 'bone', 'rib', 'tube', 'plum')], [['chunk', -1, (0, 0, 0)]], {}, 512, (1, .45), ao=.012, out=sys.argv[1] if len(sys.argv) > 1 else 'chars')
