"""What makes the horror maps horrible: dead and dying lamps, holes in ceilings, wrapped things on ropes, doors somebody nailed shut, and pale dummies that sit and wait.
Everything here is added after a map has been laid out, with its own random numbers, so the rooms themselves stay where they were."""
from levelkit import *
from dress import *
from place import verts

MATS.update(shroud=dict(tex='cloth', tint=(1.75, 1.32, 1.02)), rope=dict(tex='cloth', tint=(1.05, .66, .40)), wax=dict(tex='plaster', tint=(1.0, .90, .70), rough=-.35), hide=dict(tex='bark', tint=(.42, .36, .34)), void=dict(tex='paint_metal', tint=(.03, .03, .03), rough=.4))
UVS.update(shroud=.8, rope=.3, wax=1.0, hide=.7, void=1.0)
UP = A(0, 1, 0)

def stamp(L, c, n, up, w, cell, alpha=1.0, tint=(1, 1, 1), h=None):
    """A stain on any surface. up: which way its top points."""
    n = norm(n); v = np.asarray(up, 'f8'); v = norm(v - n * (v @ n)); u = np.cross(v, n); h = h or w; L.decal(np.asarray(c, 'f8') - u * w / 2 - v * h / 2, u * w, v * h, cell, alpha=alpha, tint=tint)
def cable(L, a, b, sag=.3, r=.009, mat='rubber', k=9):
    a, b = A(*a), A(*b); L.tube([a + (b - a) * t - UP * sag * 4 * t * (1 - t) for t in np.linspace(0, 1, k)], r, mat, None, seg=5, density=.4)
def loose(L, p, l, rng, r=.008, mat='rubber'):
    """A cut wire hanging from p."""
    q = rng.uniform(-1, 1, 2) * l * .22; L.tube([A(*p) + A(q[0] * t * t, -l * t, q[1] * t * t) for t in np.linspace(0, 1, 6)], r, mat, None, seg=5, density=.4)
def lay(L, name, x, z, R, y=0.0, scale=1.0, col='mesh'):
    """Put a thing down in any position, with its lowest point at height y."""
    q = dict(name=name, pos=A(x, 0, z), M=R * scale, col=col, surf=None, tint=(1, 1, 1), fixed=True); w = verts(q); q['pos'] = A(x, y - w[:, 1].min(), z); m = verts(q); q['pos'][[0, 2]] += A(x, z) - (m.min(0) + m.max(0))[[0, 2]] / 2; L.props.append(q); return q

def hole(L, x, z, h, rng, w=1.0, d=.5, mess=True, wires=3):
    """A ceiling tile is gone. There is nothing above it but the dark."""
    zone = L.zone_at(x, z); L.emit((x - w / 2, h - .005, z - d / 2), (w, 0, 0), (0, 0, d), 'plain', zone, 0, (0, 0, 0)); f = .028
    for a, b in (((x - w / 2 - f, z - d / 2 - f), (x + w / 2 + f, z - d / 2)), ((x - w / 2 - f, z + d / 2), (x + w / 2 + f, z + d / 2 + f)), ((x - w / 2 - f, z - d / 2), (x - w / 2, z + d / 2)), ((x + w / 2, z - d / 2), (x + w / 2 + f, z + d / 2))): L.box((a[0], h - .024, a[1]), (b[0], h + .01, b[1]), 'paint_white', skip='y+', bevel=.005, density=.5)
    for _ in range(wires): loose(L, (x + rng.uniform(-.4, .4) * w, h, z + rng.uniform(-.4, .4) * d), rng.uniform(.18, .75), rng)
    if not mess: return
    y = L.zdefs[zone].get('floor_y', 0); a = rng.uniform(0, 6)
    for sx, sz, dx, dz, da in ((.46, .44, 0, 0, 0), (.34, .40, .52, .10, .35), (.13, .10, .20, .46, 1.1), (.09, .12, -.36, .30, .6), (.07, .06, .74, -.28, 2)): c = A(x + math.cos(a) * dx + math.sin(a) * dz, y + .011, z - math.sin(a) * dx + math.cos(a) * dz); L.box(c - A(sx / 2, .011, sz / 2), c + A(sx / 2, .011, sz / 2), 'ceiltile_d', R=roty(a + da), at=c, density=.8, skip='y-')
    floor_decal(L, x, z, 1.7, 'stain1', a, y, .5, tint=(1.6, 1.5, 1.3))
def fallen(L, x, z, h, rng, rot=False):
    """A light fitting that let go at one end."""
    hole(L, x, z, h, rng, *((1.2, .6) if not rot else (.6, 1.2)), mess=False, wires=1); t = rng.uniform(.34, .54) if h < 3 else rng.uniform(.5, .95); sg = rng.choice([-1, 1]); R = (roty(math.pi / 2) if rot else np.eye(3)) @ rotz(-t * sg); at = A(x, h - .03, z) - (roty(math.pi / 2) if rot else np.eye(3)) @ A(sg * .60, 0, 0)
    e = lambda a, b, c: at + R @ A(a * sg, b, c); L.box(at + A(*((0, -.075, -.29) if sg > 0 else (-1.2, -.075, -.29))), at + A(*((1.2, 0, .29) if sg > 0 else (0, 0, .29))), 'paint_white', 'metal', R=R, at=at, bevel=.012, density=.7)
    q = [e(.04, -.078, -.25), e(1.16, -.078, -.25), e(1.16, -.078, .25), e(.04, -.078, .25)]; u, v = q[1] - q[0], q[3] - q[0]
    if np.cross(u, v) @ (R @ A(0, -1, 0)) < 0: q[0], u = q[1], -u
    L.emit(q[0], u, v, 'fluoro_off', None, .05, (.8, .8, .7)); a = e(1.05, 0, .1); cable(L, (a[0], h, a[2] + .12), a, .02); cable(L, (x, h, z), e(.7, 0, -.15), .10)

def prints_up(L, foot, n, h, to, rng, tint=OLD):
    """Handprints from the floor up a wall and across the ceiling to a hole. Something left that way, or came in."""
    foot, n = A(*foot), norm(n); side = np.cross(UP, n); k = 0
    for y in np.arange(.22, h - .15, .36): stamp(L, foot + UP * y + side * (.17 if k % 2 else -.17) + side * rng.normal(0, .03), n, UP + side * rng.normal(0, .25), .25, f'hand{k % 2}', .95 - .25 * y / h, tint); k += 1
    a, b = foot + UP * h, A(to[0], h, to[1]); d = b - a; l = np.linalg.norm(d); d /= max(l, 1e-6); s = np.cross(d, UP)
    for t in np.arange(.25, l - .3, .38): stamp(L, a + d * t + s * (.17 if k % 2 else -.17), -UP, d + s * rng.normal(0, .2), .25, f'hand{k % 2}', .72, tint); k += 1

def wrapped(L, x, top, z, drop, rng, s=1.0, arms=True, stain=True, sway=.03):
    """Something ape-sized in a sheet, hung by its lower end. Its arms have come loose and point at the floor."""
    q = rng.normal(0, sway, 2); a0 = rng.uniform(0, 6.28); y0 = top - drop; P = lambda t: A(x + q[0] * t, y0 - 1.12 * s * t, z + q[1] * t); L.tube([(x, top, z), (x + q[0] * .1, y0 + .06, z + q[1] * .1)], .016, 'rope', 'climb', seg=6, cseg=4); L.lathe((x, top - .02, z), [(.05, 0), (.05, .02)], 'steel_dark', seg=8, density=.4)
    ts = [0, .05, .12, .24, .40, .54, .64, .72, .80, .90, .97, 1.0]; rs = [.03, .085, .13, .19, .225, .245, .235, .17, .155, .150, .10, .02]; L.tube([P(t) for t in ts], .2, 'shroud', 'fabric', seg=14, cseg=7, radii=[r * s * (1 + rng.normal(0, .04)) for r in rs], density=1.2)
    for t, r in ((.03, .075), (.27, .205), (.45, .240), (.58, .248), (.725, .172)):
        t0 = rng.normal(0, .035); c = P(t); L.tube([c + A(math.cos(b) * r * s * 1.02, math.sin(b + t0 * 40) * .03, math.sin(b) * r * s * 1.02) for b in np.linspace(0, 2 * math.pi, 15)], .011, 'rope', None, seg=5, density=.4)
    if arms:
        for sg in (-1, 1):
            e = roty(a0) @ A(sg, 0, 0); f = roty(a0) @ A(0, 0, 1); w = rng.uniform(.9, 1.08); sh = P(.60) + e * .20 * s; pts = [sh, sh + e * .07 * s - UP * .20 * s, sh + e * (.09 + rng.normal(0, .02)) * s - UP * .52 * s * w + f * .03, sh + e * (.05 + rng.normal(0, .03)) * s - UP * .86 * s * w]
            L.tube(pts, .06, 'hide', None, seg=8, bend=.12, radii=None if False else None, density=.7) if False else L.tube(pts, .06, 'hide', None, seg=9, radii=[.062 * s, .064 * s, .050 * s, .036 * s], density=.8); h = pts[-1]; L.tube([h + UP * .02, h - UP * .045 * s, h - UP * .085 * s], .04, 'hide', None, seg=8, radii=[.036 * s, .052 * s, .034 * s], density=.8)
            for k in range(4): d = e * (k - 1.5) * .020 * s; L.tube([h + d - UP * .07 * s, h + d * 1.5 - UP * .125 * s + f * .012, h + d * 1.6 - UP * .165 * s + f * .03], .011 * s, 'hide', None, seg=5, density=.4)
    if stain: fl = L.zdefs[L.zone_at(x, z)].get('floor_y', 0); floor_decal(L, x, z, rng.uniform(.8, 1.2), 'stain0', rng.uniform(0, 6), fl, .92, tint=OLD)
def bundle(L, x, y, z, yaw, rng, s=1.0):
    """The same, lying down."""
    d = A(math.sin(yaw), 0, math.cos(yaw)); P = lambda t: A(x, y + .15 * s, z) + d * (t - .5) * 1.25 * s; ts = [0, .05, .14, .30, .48, .60, .69, .78, .90, .97, 1.0]; rs = [.03, .08, .13, .19, .22, .215, .15, .145, .14, .10, .02]; L.tube([P(t) for t in ts], .2, 'shroud', 'fabric', seg=14, cseg=6, radii=[r * s for r in rs], density=1.2); e = np.cross(UP, d)
    for t, r in ((.08, .10), (.33, .200), (.50, .224), (.685, .152)): c = P(t); L.tube([c + (e * math.cos(b) + UP * math.sin(b)) * r * s * 1.03 + d * math.sin(b) * .03 for b in np.linspace(0, 2 * math.pi, 15)], .011, 'rope', None, seg=5, density=.4)

def chain(L, x, z, top, l, hook=True):
    n = int(l / .045); L.tube([(x, top - l * i / n, z) for i in range(n + 1)], .012, 'steel_dark', 'climb', seg=6, cseg=4, radii=[.019 if i % 2 else .008 for i in range(n + 1)], density=.4)
    if hook: c = A(x, top - l - .10, z); L.tube([(x, top - l, z)] + [c + A(math.sin(a) * .075, math.cos(a) * .075, 0) for a in np.linspace(0, 4.1, 11)], .013, 'steel_dark', None, seg=7, radii=[.013] * 9 + [.010, .007, .002], density=.4)

def candles(L, pts, rng, zone=None, col=(1, .56, .20), pw=9.0, light=True):
    """pts: (x, y, z). One soft light for the whole group."""
    for x, y, z in pts:
        h, r = rng.uniform(.05, .24), rng.uniform(.020, .038); L.lathe((x, y, z), [(r * 1.9, 0), (r * 1.7, .008), (r * 1.08, .016), (r, h * .7), (r * .96, h), (r * .5, h - .006), (0, h - .008)], 'wax', seg=9, density=.6); L.tube([(x, y + h - .01, z), (x, y + h + .014, z)], .0025, 'void', None, seg=4, density=.3)
        c = A(x, y + h + .036, z); Z_ = zone if zone is not None else L.zone_at(x, z)
        for k in range(3): a = k * math.pi / 3; u = A(math.cos(a), 0, math.sin(a)) * .011; n = np.cross(u, UP); [L.emissive.append(dict(P=[c - u * sg - UP * .020, c + u * sg - UP * .020, c + u * sg * .25 + UP * .030, c - u * sg * .25 + UP * .030], N=norm(n * sg), tex='plain', zone=Z_, strength=7.0, color=(1, .62, .22))) for sg in (1, -1)]
    if light: c = np.mean(np.array(pts), 0); L.light(c + A(0, .42, 0), (.16,), pw, col, zone, 'point')

def shut_door(L, c, n, rng, h=2.05, w=.96, mat='paint_brown', boards=4, frame='paint_brown', glow=True, scratch=True):
    """A door that is not going to open, nailed over from this side. c: the middle of its foot, on the wall. Knocking comes from here."""
    c, u, n = on_wall(L, c, n); B = lambda a, b, y0, y1, d0, d1, m, sf=None, bv=.008: (lambda p, q: L.box(np.minimum(p, q), np.maximum(p, q), m, sf, bevel=bv, density=.9))(c + u * a + UP * y0 + n * d0, c + u * b + UP * y1 + n * d1)
    B(-w / 2 - .10, -w / 2, 0, h + .10, 0, .055, frame, 'wood'); B(w / 2, w / 2 + .10, 0, h + .10, 0, .055, frame, 'wood'); B(-w / 2, w / 2, h, h + .10, 0, .055, frame, 'wood'); B(-w / 2 + .006, w / 2 - .006, .022, h - .006, 0, .028, mat, 'wood')
    for y0, y1 in ((.24, .92), (1.10, h - .20)): B(-w / 2 + .13, w / 2 - .13, y0, y1, .026, .036, mat)
    L.tube([c + u * (w / 2 - .09) + UP * 1.0 + n * .028, c + u * (w / 2 - .09) + UP * 1.0 + n * .085], .012, 'brass', None, seg=8, density=.4); k = c + u * (w / 2 - .09) + UP * 1.0 + n * .10; L.tube([k - n * .02, k, k + n * .02], .03, 'brass', None, seg=10, radii=[.018, .032, .016], caps=True, density=.4)
    if glow: L.emit(c - u * (w / 2 - .02) + UP * .003 + n * .012, u * (w - .04), UP * .017, 'plain', None, 1.6, (1, .32, .10)); L.light(c + UP * .02 + n * .12, (w * .8, .05), 2.2, (1, .36, .12), None, dir=tuple(n + UP * .3))
    for i in range(boards):
        y = h * (i + .55) / boards + rng.normal(0, .05); a = rng.choice([-1, 1]) * rng.uniform(.05, .30); m = c + UP * y + n * (.075 + .004 * i); l = w / 2 + rng.uniform(.14, .26); lo, hi = m - np.abs(u) * l - UP * .062 - np.abs(n) * .012, m + np.abs(u) * l + UP * .062 + np.abs(n) * .012; K = np.array([[0, -n[2], n[1]], [n[2], 0, -n[0]], [-n[1], n[0], 0]]); R = np.eye(3) + math.sin(a) * K + (1 - math.cos(a)) * K @ K
        L.box(lo, hi, 'woodslat', 'wood', bevel=.006, R=R, at=m, density=.9, uvrot=abs(u[2]) > .5)
        for sg in (-1, 1):
            for v in (-.03, .03): q = m + R @ (u * sg * (l - .07) + UP * v) + n * .013; L.disc(q, n, .006, 'steel_dark', 6, density=.3)
    if scratch:
        for sg in (-1, 1): stamp(L, c + u * sg * (w / 2 + .42) + UP * rng.uniform(.8, 1.3), n, UP, .6, 'claw', .9, h=.8)
    L.mark('knock', c + UP * 1.1 + n * .05, math.atan2(n[0], n[2]))

def barricade(L, c, n, w, rng):
    """Everything heavy that was in the room, against this wall. n points away from it."""
    c, u, n = on_wall(L, c, n); yaw = math.atan2(n[0], n[2]); at = lambda a, d: (c + u * a + n * d)[[0, 2]]; top = {}
    def put(name, a, d, R, y=0.0, s=1.0): return lay(L, name, *at(a, d), roty(yaw) @ R, y, s)
    q = put('metal_office_desk', -.28 * w, .48, rotx(-math.pi / 2)); t0 = verts(q)[:, 1].max(); q = put('drawer_cabinet', .26 * w, .42, rotz(.06)); t1 = verts(q)[:, 1].max(); put('SchoolChair_01', -.34 * w, .45, rotx(math.pi) @ roty(.5), t0); put('SchoolChair_01', -.05 * w, .74, rotz(1.45) @ roty(.9)); put('cardboard_box_01', .26 * w, .42, roty(.4), t1, .9); put('cardboard_box_01', .02 * w, .34, roty(.2)); put('SchoolChair_01', .5 * w, .62, rotx(1.5) @ roty(2.2)); put('cardboard_box_01', -.02 * w, .36, roty(1.0) @ rotx(.12), .60, .8); put('trashbag', .44 * w, .95, roty(rng.uniform(0, 6)))

def papers(L, x, z, n, r, rng):
    y = L.zdefs[L.zone_at(x, z)].get('floor_y', 0)
    for _ in range(n): a, d = rng.uniform(0, 6.28), r * math.sqrt(rng.random()); floor_decal(L, x + math.cos(a) * d, z + math.sin(a) * d, .21, ('poster0', 'poster1', 'poster2')[rng.integers(3)], rng.uniform(0, 6.28), y, .95, .29, (.92, .90, .82))
def dummy(L, p, yaw, sit=0, look=1):
    """A pale ape made of plaster. sit: it is on a chair. look: it turns its head when nobody is watching."""
    L.mark('dummy', p, yaw, sit=sit, look=look); c, R = A(*p), roty(yaw); lo, hi = (-.24, 0, -.20), (.24, .80 if sit else .84, .20)
    L.collide([c + R @ A(x, y, z) for z in (lo[2], hi[2]) for y in (lo[1], hi[1]) for x in (lo[0], hi[0])], [0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5], 'fabric', opaque=False)

def dying(L, rng, n, zones=None, gap=9.0, least=20):
    """Some of the lamps that still burn are not going to for much longer."""
    k = [l for l in L.lights if l['kind'] == 'rect' and l['dir'][1] < -.9 and l['power'] >= least and (zones is None or l['zone'] in zones)]; rng.shuffle(k); got = []
    for l in k:
        if len(got) < n and all(math.dist(l['pos'], g['pos']) > gap for g in got): l['flick'] = 1; got.append(l)
    return got
def shafts(L, lamps, k=1.0, spread=1.5):
    """Light you can see in the air under a lamp."""
    for l in lamps: x, y, z = l['pos']; zd = L.zdefs[l['zone']]; w, d = l['size']; L.mark('shaft', (x, y, z), 0, w=round(w, 3), d=round(d, 3), drop=round(y - zd.get('floor_y', 0), 3), spread=spread, color=[round(float(c), 3) for c in l['color']], power=round(k * min(1.4, l['power'] / 55), 3), zone=int(l['zone']))
def streaks(L, W, n, zones, cells=('drip0', 'drip1', 'rust0'), tint=(.5, .42, .34), lo=.35, hi=.85):
    """Years of water coming down the walls from the ceiling."""
    for _ in range(n):
        w = W.rng.uniform(.7, 2.0); r = W.pick(w, .9, None, zones, .05)
        if r: h = L.zdefs[r[3]]['h']; hh = min(W.rng.uniform(1.0, 2.6), h * .8); c = r[0].copy(); c[1] = h - hh / 2 - .003; L.decal(c - r[1] * w / 2 - A(0, hh / 2, 0), r[1] * w, A(0, hh, 0), str(W.rng.choice(cells)), zone=r[3], alpha=W.rng.uniform(lo, hi), tint=tint)
