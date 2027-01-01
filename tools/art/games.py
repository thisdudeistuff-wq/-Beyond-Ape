"""What the four maps of the party games share: framed screens, lit names, traffic lights, spotlights and the like."""
from build import *
from dress import *
from place import tidy
import dread as DR, lobby_extra as LX
TUNG = (1.0, .74, .42); COOL = (.80, .90, 1.0); RED = (1.0, .10, .05); GRN = (.16, 1.0, .34); AMB = (1.0, .58, .12); BLU = (.16, .42, 1.0); MAG = (1.0, .16, .52); CYA = (.18, .82, 1.0); YEL = (1.0, .78, .14)
MATS.update(toy_red=dict(tex='paint_metal', tint=(.95, .14, .12), rough=-.24), toy_yellow=dict(tex='paint_metal', tint=(1.50, 1.02, .22), rough=-.24), toy_blue=dict(tex='paint_metal', tint=(.22, .58, 1.20), rough=-.24), toy_green=dict(tex='paint_metal', tint=(.28, .86, .42), rough=-.24), toy_pink=dict(tex='paint_metal', tint=(1.35, .42, .62), rough=-.24), cream=dict(tex='plaster', tint=(1.05, .98, .82), rough=-.2))
UVS.update(toy_red=1.6, toy_yellow=1.6, toy_blue=1.6, toy_green=1.6, toy_pink=1.6, cream=1.6)
MATS.update(night_floor=dict(tex='plaster', tint=(.105, .105, .125), rough=-.42), drape=dict(tex='velour', tint=(.20, .22, .52)), foam=dict(tex='acoustic_red', tint=(.42, .50, 1.15)), gloss_black=dict(tex='paint_metal', tint=(.10, .10, .115), rough=-.42, metal=.2), brushed=dict(tex='paint_metal', tint=(.60, .62, .64), rough=-.30, metal=.55), signal=dict(tex='paint_metal', tint=(.17, .20, .19), rough=-.12, metal=.15), chalk=dict(tex='plaster', tint=(.93, .92, .86), rough=.05),
            basalt=dict(tex='rock', tint=(.40, .375, .385), rough=-.08), crust=dict(tex='cavefloor', tint=(.40, .345, .33), rough=-.05), checker=dict(tex='checker'), potato=dict(tex='plaster', tint=(.66, .43, .22), rough=.05), sack=dict(tex='cloth', tint=(1.15, .86, .55)), booth=dict(tex='velour', tint=(1.05, .62, .52)), enamel=dict(tex='plaster', tint=(.86, .93, .87), rough=-.45), stucco=dict(tex='plaster_worn', tint=(.92, .80, .64)), stucco_b=dict(tex='plaster_worn', tint=(.56, .68, .72)), door_red=dict(tex='plaster', tint=(.52, .11, .09), rough=-.38), door_green=dict(tex='plaster', tint=(.12, .30, .22), rough=-.38), door_blue=dict(tex='plaster', tint=(.13, .24, .42), rough=-.38))
UVS.update(night_floor=3.0, drape=1.0, foam=1.6, gloss_black=1.2, signal=1.2, brushed=1.6, chalk=1.6, basalt=2.6, crust=2.8, checker=1.0, potato=.9, sack=.8, booth=1.0, enamel=1.4, stucco=4.8, stucco_b=4.8, door_red=1.2, door_green=1.2, door_blue=1.2)

def facing(L, mat, P, N, UV, LM, I, size, zone=None, surf=None):
    """A patch whose triangles are turned the way its normals point."""
    P, N = np.asarray(P, 'f8'), np.asarray(N, 'f8'); I = np.array(I).reshape(-1, 3); f = np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]]); k = (f * N[I].sum(1)).sum(1) < 0; I[k] = I[k][:, ::-1]; L.patch(mat, P, N, UV, LM, I.ravel(), size, zone, surf)
def wall(p, n, w, h, L, mat='steel_dark', d=.10, bevel=.02):
    """A flat box on a wall: p is its middle, n points into the room."""
    n = A(*n); u = A(n[2], 0, -n[0]); q = A(*p); a, b = q - u * w / 2 - A(0, h / 2, 0), q + u * w / 2 + A(0, h / 2, 0) + n * d; L.box(np.minimum(a, b), np.maximum(a, b), mat, 'metal', bevel=bevel); return q, u, n
def sign(L, p, n, w, name, zone, col, pw=18, strength=1.7):
    """A name in lights, w metres wide."""
    h = w / 6; q, u, n = wall(p, n, w + .12, h + .10, L); L.emit(q - u * w / 2 - A(0, h / 2, 0) + n * .104, u * w, A(0, h, 0), 'sign_' + name, zone, strength); L.light(q + n * .34, (w * .8, .2), pw, col, zone, dir=(n[0], -.4, n[2]))
def screen(L, p, n, kind, zone, w=2.6, h=1.56, k=0):
    """A steel frame on a wall that one of the game's own screens goes into."""
    q, u, n = wall(p, n, w + .20, h + .20, L, bevel=.03); L.mark(kind, q + n * .112, math.atan2(n[0], n[2]), w=w, h=h, slot=k); L.light(q + n * .34, (w * .8, h * .8), 16, (.75, .9, 1), zone, dir=tuple(n))
def can(L, p, to, col, pw, zone, angle=.62, r=.15, shaft=0.0, floor=0.0):
    """A stage lamp that points at something. shaft: how well its beam shows in the air."""
    p, to = A(*p), A(*to); d = norm(to - p); L.tube([p - d * .26, p - d * .20, p + d * .22, p + d * .24], r, 'gloss_black', None, seg=12, radii=[r * .55, r * .92, r, r * 1.04], caps=True, density=.4); L.disc(p + d * .246, d, r * .88, 'paint_white', 12, density=.3); u = norm(np.cross(d, A(0, 1, 0) if abs(d[1]) < .9 else A(1, 0, 0))); v = np.cross(d, u); s = r * .62; L.emit(p + d * .25 - u * s + v * s, u * 2 * s, -v * 2 * s, 'plain', zone, 5, col)
    L.tube([p + A(0, .02, 0), p + A(0, .34, 0)], .014, 'steel_dark', None, seg=5, density=.3); L.light(p + d * .30, (.07,), pw, col, zone, 'spot', dir=tuple(d), angle=angle)
    if shaft: L.mark('shaft', p + d * .3, 0, w=.20, d=.20, drop=round(float(p[1] - floor), 3), spread=1.35, color=[round(float(c), 3) for c in col], power=shaft, zone=L.zone_at(p[0], p[2]) if zone is None else zone)
def truss(L, a, b, s=.17, mat='steel', surf='climb'):
    """Two pipes over one, laced together. You can swing along it."""
    a, b = A(*a), A(*b); d = norm(b - a); l = float(np.linalg.norm(b - a)); u = norm(np.cross(d, A(0, 1, 0))); up = np.cross(u, d); C = [u * s + up * s * .6, -u * s + up * s * .6, -up * s * .9]
    for k, c in enumerate(C): L.tube([a + c, b + c], .028, mat, surf if k == 2 else None, seg=7, cseg=5, density=.5)
    n = max(2, int(l / .55))
    for i, j in ((0, 2), (1, 2)): L.tube([a + d * l * k / n + C[i if k % 2 else j] for k in range(n + 1)], .012, mat, None, seg=4, density=.3)
def rope(L, x, z, y0, y1, r=.036, knots=3): L.tube([(x, y1, z), (x, y0, z)], r, 'bark', 'climb', seg=8, cseg=5); [L.lathe((x, y0 + k * (y1 - y0) / knots - .12, z), [(r, 0), (r * 2.3, .05), (r * 2.4, .10), (r, .16)], 'bark', seg=9, density=.5) for k in range(knots)]; L.lathe((x, y0 - .15, z), [(0, 0), (.08, .02), (.1, .09), (.05, .16)], 'bark', seg=10)
def signal(L, x, y, z, yaw, r, zone, pole=None, plate=True):
    """Red over amber over green, r the size of one glass. The game lights them: see SignalLights."""
    R = roty(yaw); at = lambda q: A(x, y, z) + R @ A(*q); w = r * 1.42; h = r * 3.95; B = lambda lo, hi, m, b=.02, s='metal': (lambda c, e: L.box(c - e, c + e, m, s, bevel=b, R=R, at=c, density=.8))(at((A(*lo) + A(*hi)) / 2), (A(*hi) - A(*lo)) / 2)
    B((-w, -h, -r * .75), (w, h, 0), 'signal', r * .16)
    if plate: B((-w * 1.32, -h * 1.09, -r * .42), (w * 1.32, h * 1.09, -r * .34), 'gloss_black', .01); [B(a, b, 'chalk', .004, None) for a, b in (((-w * 1.32, -h * 1.09, -r * .335), (-w * 1.24, h * 1.09, -r * .32)), ((w * 1.24, -h * 1.09, -r * .335), (w * 1.32, h * 1.09, -r * .32)), ((-w * 1.24, h * 1.05, -r * .335), (w * 1.24, h * 1.09, -r * .32)), ((-w * 1.24, -h * 1.09, -r * .335), (w * 1.24, -h * 1.05, -r * .32)))]
    for k, c in enumerate((RED, AMB, GRN)):
        o = (0, (1 - k) * r * 2.55, 0); q = at(o); f = R @ A(0, 0, 1); u = R @ A(1, 0, 0)
        L.tube([q - f * .01, q + f * r * .10], r * 1.09, 'gloss_black', None, seg=22, density=.5); n = 14; a = np.linspace(-.18 * math.pi, 1.18 * math.pi, n + 1); up = A(0, 1, 0)
        for sgn, rr in ((1, 1.10), (-1, 1.05)):       # the hood over it
            rad = [u * math.cos(t) + up * math.sin(t) for t in a]; P = [q + d * r * rr for d in rad] + [q + d * r * rr + f * r * (.22 + 1.0 * max(0, math.sin(t))) for d, t in zip(rad, a)]; I = []
            for j in range(n): I += [j, j + 1, n + 1 + j, j + 1, n + 2 + j, n + 1 + j]
            facing(L, 'gloss_black', P, [d * sgn for d in rad] * 2, [(t * r, e) for e in (0, 1) for t in a], [(j / n, e) for e in (0, 1) for j in range(n + 1)], I, (r * 4, r), zone)
        m = 20
        L.disc(q + f * r * .03, f, r * .98, 'gloss_black', m, density=.6); L.mark('signal', q + f * r * .06, yaw, r=round(r * .96, 3), lamp=k)
    if pole is not None: L.tube([at((0, -h, -r * .4)), A(x, pole, z) + R @ A(0, 0, -r * .4)], max(.07, r * .24), 'signal', 'climb', seg=12, cseg=6); L.lathe(A(x, pole, z) + R @ A(0, 0, -r * .4), [(max(.16, r * .55), 0), (max(.16, r * .55), .10), (max(.10, r * .34), .22), (max(.07, r * .24), .26)], 'signal', seg=14, surf='metal')
def spawns(L, mid, r=3.05, look=None):
    """Twelve places in a circle, the same ones the rules use."""
    for k in range(12): a = k * math.pi / 6; x, z = mid[0] + math.sin(a) * r, mid[1] - math.cos(a) * r; t = look or mid; L.mark('spawn', (x, 0, z), math.atan2(x - t[0], z - t[1]))
def done(L, P, Z, title, gain=1.0, **kw):
    """The last touches every map gets, and what the light bake wants to know. gain: how much brighter than drawn all the lamps are."""
    tidy(L)
    for l in L.lights: l['power'] *= gain
    return finish(L, P, Z, title, **kw)
def finish(L, P, Z, title, **kw): return L, P, Z, dict(dict(title=title, materials=mats_for(L), sky=(0, 0, 0), ground_markers=('spawn',), probe_y=[.5, 1.6, 3.2, 5.6], spp=32), **kw)
def run(make): L, P, Z, meta = make(); Builder(L, P, Z, None, meta).run()
