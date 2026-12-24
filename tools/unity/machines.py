"""The machines of the sandbox and the gate to it in the lobby: modelled here out of bevelled boxes and turned parts, in Unity's own space (metres, z away from the viewer)."""
import numpy as np
from PIL import Image
from ub import *
from levels import shader, tex3
import pieces as PC, textures as X
F = None
class Form:
    """One mesh, put together from simple parts. scale: how many metres one repeat of the surface covers."""
    def __init__(s, scale=1.1): s.P, s.N, s.U, s.I, s.k = [], [], [], [], scale
    def tri(s, p, n, u, T):
        o = len(s.P); p, n = np.asarray(p, 'f8'), np.asarray(n, 'f8'); s.P += p.tolist(); s.N += n.tolist(); s.U += np.asarray(u, 'f8').tolist()
        for a, b, c in T: q = np.cross(p[b] - p[a], p[c] - p[a]); s.I += [o + a, o + b, o + c] if q @ (n[a] + n[b] + n[c]) > 0 else [o + a, o + c, o + b]
    def box(s, c, size, bevel=.012, R=None, uv=None):
        """uv: 0 for the surface's own scale, or a number of repeats across the longest side."""
        c, h = np.asarray(c, 'f8'), np.asarray(size, 'f8') / 2; b = min(bevel, h.min() * .9); R = np.eye(3) if R is None else np.asarray(R); E = np.eye(3); at = lambda q: c + np.asarray(q) @ R.T; k = s.k if uv is None else 2 * h.max() / uv
        for a in range(3):
            i, j = (a + 1) % 3, (a + 2) % 3
            for sg in (-1, 1):
                q = [E[a] * sg * h[a] + E[i] * x * (h[i] - b) + E[j] * y * (h[j] - b) for x, y in ((-1, -1), (1, -1), (-1, 1), (1, 1))]; ax = (2, 1) if a == 0 else (0, 2) if a == 1 else (0, 1); s.tri([at(v) for v in q], [R @ E[a] * sg] * 4, [[(v[ax[0]] + c[ax[0]]) / k, (v[ax[1]] + c[ax[1]]) / k] for v in q], [(0, 1, 2), (1, 3, 2)])
            for x in (-1, 1):                       # the edges along this axis, rounded
                for y in (-1, 1): n1, n2 = E[i] * x, E[j] * y; q = [E[a] * t * (h[a] - b) + v for t in (-1, 1) for v in (n1 * h[i] + n2 * (h[j] - b), n1 * (h[i] - b) + n2 * h[j])]; s.tri([at(v) for v in q], [R @ n for n in (n1, n2, n1, n2)], [[(v[a] + c[a]) / k, w * b / k] for v, w in zip(q, (0, 1, 0, 1))], [(0, 1, 2), (1, 3, 2)])
        for x in (-1, 1):
            for y in (-1, 1):
                for z in (-1, 1): g = np.array([x, y, z]) * (h - b); s.tri([at(g + E[a] * [x, y, z][a] * b) for a in range(3)], [R @ E[a] * [x, y, z][a] for a in range(3)], [[0, 0], [b / k, 0], [0, b / k]], [(0, 1, 2)])
        return s
    def turn(s, base, axis, prof, seg=28, start=0, wide=None):
        """A profile of (radius, how far along) spun round an axis. Corners sharper than 35 degrees stay sharp."""
        base, w = np.asarray(base, 'f8'), np.asarray(axis, 'f8'); w = w / np.linalg.norm(w); u = np.cross(w, (0, 0, 1) if abs(w[2]) < .9 else (1, 0, 0)); u /= np.linalg.norm(u); v = np.cross(w, u); p = np.asarray(prof, 'f8'); d = np.diff(p, axis=0); l = np.maximum(np.hypot(*d.T), 1e-9); n = np.c_[d[:, 1], -d[:, 0]] / l[:, None]; L = np.r_[0, np.cumsum(l)]; a = np.linspace(0, 2 * np.pi, seg + 1); ring = np.cos(a)[:, None] * u + np.sin(a)[:, None] * v; rep = max(1, round(2 * np.pi * p[:, 0].max() / s.k)) if wide is None else wide
        for i in range(len(d)):
            n0 = n[i] + n[i - 1] if i and n[i] @ n[i - 1] > .82 else n[i]; n1 = n[i] + n[i + 1] if i + 1 < len(d) and n[i] @ n[i + 1] > .82 else n[i]; q, m, t = [], [], []
            for e, nn in ((i, n0), (i + 1, n1)): nn = nn / np.linalg.norm(nn); q.append(base + ring * p[e, 0] + w * p[e, 1]); m.append(ring * nn[0] + w * nn[1]); t.append(np.c_[a / (2 * np.pi) * rep, np.full(seg + 1, L[e] / s.k)])
            T = []
            for j in range(seg): T += ([(j, j + 1, seg + 1 + j)] if p[i, 0] > 1e-6 else []) + ([(j + 1, seg + 2 + j, seg + 1 + j)] if p[i + 1, 0] > 1e-6 else [])
            s.tri(np.concatenate(q), np.concatenate(m), np.concatenate(t), T)
        return s
    def ref(s, name): return PC.flat(F, name, s.P, s.N, s.U, s.I)
def rx(a): c, s = np.cos(a), np.sin(a); return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])

def hazard():
    n = 256; y, x = np.mgrid[0:n, 0:n]; s = np.clip(((x + y) % 128 - 32) * .5 + .5, 0, 1) * np.clip((96 - (x + y) % 128) * .5 + .5, 0, 1); r = np.random.default_rng(5); w = np.asarray(Image.fromarray((r.random((32, 32)) * 255).astype('u1')).resize((n, n), Image.BICUBIC), 'f8') / 255; c = s[..., None] * np.array([.93, .68, .08]) + (1 - s[..., None]) * np.array([.055, .055, .06]); c *= (.80 + .26 * w)[..., None]; return Image.fromarray((np.clip(c, 0, 1) * 255).astype('u1'))
def materials():
    T = X.T; c = lambda n, t, tint, rough=0, metal=0, glow=(0, 0, 0): material(f'{BASE}/Art/Materials/Machines/{n}.mat', shader('Character'), t, dict(_RoughnessOffset=rough, _MetallicOffset=metal, _Rim=.1), dict(_BaseColor=(*tint, 1), _EmissionColor=(*glow, 1)))
    paint = tex3(T + '/Surfaces/PaintMetal'); hz = dict(paint, _BaseMap=tex(PC.put(hazard(), f'{T}/Characters/Hazard', wrap=0, aniso=8, android=48)))
    m = dict(red=c('RedPaint', paint, (1.02, .13, .08), -.10, .05), dark=c('DarkSteel', paint, (.42, .44, .48), -.02, .35), grey=c('GreyPaint', paint, (.36, .38, .39), 0, .25), steel=c('BrightSteel', paint, (1.2, 1.24, 1.28), -.22, .55), hazard=c('Hazard', hz, (1, 1, 1), 0, 0), bore=c('Bore', paint, (.012, .012, .013), .3, 0),
        button=c('RedButton', paint, (1.7, .05, .03), -.34, 0, (.16, .004, .003)), amber=c('AmberGlow', {}, (.9, .6, .2), 0, 0, (2.6, 1.15, .18)), aqua=c('AquaGlow', {}, (.1, .6, .7), 0, 0, (.18, 1.5, 1.9)))
    m['stain'] = material(f'{BASE}/Art/Materials/Machines/PressStain.mat', shader('Character'), dict(_BaseMap=tex(X.find(T + '/Effects/Stains'))), dict(_RoughnessOffset=-.75, _MetallicOffset=-1, _AlphaBlend=1, _SrcBlend=5, _DstBlend=10, _ZWrite=0), dict(_BaseColor=(.36, .012, .010, 1), _EmissionColor=(0, 0, 0, 1)), keywords=['_ALPHABLEND'], queue=2960)
    m['sign'] = material(f'{BASE}/Art/Materials/Signs/Sandbox.mat', shader('Glow'), dict(_BaseMap=tex(f'{BASE}/Art/Textures/Signs/Sandbox.png')), dict(_Kind=0), {}, keywords=['_KIND_PLAIN']); return m
Q = None
def build():
    """Meshes and materials. Returns {name: mesh}."""
    global F, Q; F = MeshFile(f'{BASE}/Art/Meshes/Machines.asset'); Q = materials(); r = {}
    # ---- the press: a slab on a piston. Its lowest face is at 0.
    r['ram'] = Form(1.6).box((0, .20, 0), (3.70, .30, 3.70), .03).box((0, .60, 0), (3.1, .50, 3.1), .05).box((0, .93, 0), (1.7, .16, 1.7), .03).ref('Press Block'); r['ramface'] = Form(1.2).box((0, .035, 0), (3.62, .07, 3.62), .012).ref('Press Face')
    r['ramedge'] = Form(.6).box((0, .20, -1.862), (3.60, .20, .02), .004).box((0, .20, 1.862), (3.60, .20, .02), .004).box((-1.862, .20, 0), (.02, .20, 3.60), .004).box((1.862, .20, 0), (.02, .20, 3.60), .004).ref('Press Stripes')
    r['piston'] = Form(.9).turn((0, 1.0, 0), (0, 1, 0), [(.52, 0), (.52, .10), (.40, .14), (.36, .14), (.36, 5.4)], 32).ref('Press Piston'); g = Form(.5)
    for x in (-1, 1):
        for z in (-1, 1): g.turn((x * 1.25, .85, z * 1.25), (0, 1, 0), [(0, .12), (.10, .12), (.12, .10), (.12, 0)][::-1], 12)
    r['bolts'] = g.ref('Press Bolts')
    q = [[-1.7, -.002, -1.7], [1.7, -.002, -1.7], [-1.7, -.002, 1.7], [1.7, -.002, 1.7]]; r['stain'] = PC.flat(F, 'Press Stain', q, [[0, -1, 0]] * 4, [[.005, .755], [.245, .755], [.005, .995], [.245, .995]], [0, 1, 2, 1, 3, 2])
    r['siren'] = Form(.4).turn((0, 0, 0), (0, 1, 0), [(.11, 0), (.11, .03), (.085, .04), (.085, .13), (.06, .17), (0, .18)], 18).ref('Siren')
    # ---- the cannon: a closed carriage, and a barrel that lies along its own z, around the point it kicks back from
    c = Form(1.0).box((0, .46, -.10), (.86, .84, 1.36), .05)
    for x in (-.50, .50): c.box((x, .70, -.04), (.12, 1.40, .86), .04)
    r['carriage'] = c.ref('Cannon Carriage'); w = Form(.8)
    for x in (-1, 1): w.turn((x * .56, .52, -.10), (x, 0, 0), [(.50, 0), (.50, .13), (.44, .15), (.40, .08), (.16, .08), (.14, .17), (0, .18)], 28)
    for x in (-1, 1): w.turn((x * .54, 1.25, 0), (x, 0, 0), [(.17, 0), (.17, .07), (.12, .10), (0, .11)], 20)
    r['wheels'] = w.ref('Cannon Wheels'); r['cannonedge'] = Form(.5).box((0, .46, -.795), (.80, .22, .02), .004).box((0, .46, .592), (.80, .22, .02), .004).ref('Cannon Stripes')
    r['barrel'] = Form(1.0).turn((0, 0, 0), (0, 0, 1), [(0, -1.10), (.16, -1.08), (.18, -.98), (.12, -.92), (.30, -.86), (.47, -.74), (.52, -.58), (.52, -.50), (.55, -.49), (.55, -.40), (.52, -.39), (.49, .55), (.53, .56), (.53, .66), (.48, .67), (.47, 1.02), (.55, 1.06), (.58, 1.14), (.58, 1.27), (.54, 1.30), (.44, 1.30)], 40).ref('Cannon Barrel')
    r['bands'] = Form(.6).turn((0, 0, 0), (0, 0, 1), [(.528, -.30), (.538, -.29), (.533, -.10), (.522, -.09)], 40, wide=7).turn((0, 0, 0), (0, 0, 1), [(.583, 1.150), (.590, 1.155), (.590, 1.255), (.583, 1.260)], 40, wide=8).ref('Cannon Bands'); r['bore'] = Form().turn((0, 0, 0), (0, 0, 1), [(.44, 1.30), (.42, 1.0), (.42, -.2), (0, -.2)], 32).ref('Cannon Bore')
    r['fuse'] = Form(.3).turn((0, .50, -.66), (0, 1, -.25), [(.045, 0), (.045, .05), (.02, .06), (.018, .20), (0, .205)], 12).ref('Cannon Fuse')
    # ---- a launch pad: a plate on a spring, on the yellow ring that is part of the map
    r['plate'] = Form(.7).turn((0, .055, 0), (0, 1, 0), [(0, -.018), (.52, -.018), (.565, -.01), (.57, .006), (.55, .018), (.43, .018), (.425, .012), (.33, .012), (.325, .018), (0, .018)], 36).ref('Pad Plate'); r['ring'] = Form(.7).turn((0, .055, 0), (0, 1, 0), [(.425, .0125), (.425, .0165), (.33, .0165), (.33, .0125)], 36).ref('Pad Ring')
    pts = 7 * 14; g = Form(.3)
    for i in range(pts): a, b = 2 * np.pi * i / 14, 2 * np.pi * (i + 1) / 14; p, q = np.array([.24 * np.cos(a), -.19 + .22 * i / pts, .24 * np.sin(a)]), np.array([.24 * np.cos(b), -.19 + .22 * (i + 1) / pts, .24 * np.sin(b)]); g.turn(p, q - p, [(.016, 0), (.016, float(np.linalg.norm(q - p)))], 6)
    r['spring'] = g.ref('Pad Spring')
    # ---- the gate in the lobby. The wall is at z = 0, whoever looks at it stands at negative z.
    b = Form(1.3).box((0, 1.88, -.44), (2.14, 3.70, .86), .035).box((0, 3.76, -.47), (2.66, .16, .98), .03)
    for x in (-1.20, 1.20): b.box((x, 1.88, -.47), (.28, 3.74, .96), .03)
    b.box((0, .05, -.55), (2.72, .10, 1.16), .02); r['gate'] = b.ref('Gate Body'); r['gateframe'] = Form(.9).box((0, 3.30, -.885), (2.10, .52, .07), .02).box((0, 1.26, -.885), (2.02, .06, .06), .012).box((0, 2.86, -.885), (2.02, .06, .06), .012).box((-.985, 2.06, -.885), (.06, 1.60, .06), .012).box((.985, 2.06, -.885), (.06, 1.60, .06), .012).ref('Gate Frame')
    s = Form(.5)
    for x in (-1.20, 1.20): s.box((x, 1.88, -.957), (.20, 3.40, .016), .003)
    r['gateedge'] = s.box((0, .055, -1.136), (2.6, .07, .012), .003).ref('Gate Stripes'); r['desk'] = Form(.9).box((0, .19, -1.10), (.74, .22, .46), .03).box((0, .31, -1.10), (.84, .07, .56), .02).ref('Gate Desk'); r['collar'] = Form(.4).turn((0, .345, -1.10), (0, 1, 0), [(.225, 0), (.225, .022), (.205, .034), (.175, .034), (.170, .010)], 36).ref('Gate Collar')
    r['cap'] = Form(.4).turn((0, 0, 0), (0, 1, 0), [(.155, -.07), (.155, .045), (.148, .062), (.120, .078), (.07, .088), (0, .091)], 36).ref('Red Button')
    for x in (-1.20, 1.20): pass
    F.save(); return r
