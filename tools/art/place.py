"""Putting things where they belong: resting on what is under them, out of the walls, out of each other, and on the boards of a shelf."""
import math, numpy as np, bpy
from mathutils.bvhtree import BVHTree
from mathutils import Vector
import props as PR
from levelkit import A, norm, roty

V = lambda p: Vector((float(p[0]), float(p[1]), float(p[2])))
# Hung on a wall or from a ceiling: these are held by their back, never by the floor.
HUNG = {'industrial_wall_lamp', 'industrial_caged_sconce', 'caged_hanging_light', 'hanging_industrial_lamp', 'security_camera_01', 'fire_alarm', 'wall_clock', 'lifebuoy', 'life_jacket', 'dartboard', 'Chandelier_03', 'modern_ceiling_lamp_01', 'mounted_fluorescent_lights', 'power_box_01', 'ladder_sectioned_01', 'Lantern_01', 'lantern_far'}
SOFT = {'fern_far', 'calathea_orbifolia_01', 'calathea_solo', 'fern_02', 'pachira_aquatica_01', 'potted_plant_01', 'potted_plant_02', 'potted_plant_04'}     # leaves may touch things
FLOAT = {'rubber_duck_toy'}

def hung(q): return q['name'] in HUNG or q['name'].startswith(('art_', 'print_'))
def verts(q): return np.asarray(PR.load_prop(q['name'])['P'], 'f8') @ q['M'].T + q['pos']
def faces(q): return np.asarray(PR.load_prop(q['name'])['I']).reshape(-1, 3)
def tree(q, up=0.0): return BVHTree.FromPolygons((verts(q) + [0, up, 0]).tolist(), faces(q).tolist())

class Room:
    """The building and everything standing in it, for asking what is under or inside what."""
    def __init__(s, L):
        P, I, n = [], [], 0
        for p in L.patches: P.append(p.P); I.append(p.I.reshape(-1, 3) + n); n += len(p.P)
        s.L = L; s.arch = BVHTree.FromPolygons(np.concatenate(P).tolist(), np.concatenate(I).tolist()); s.box = {}; s.bvh = {}
    def of(s, q):
        k = id(q)
        if k not in s.bvh: w = verts(q); s.box[k] = (w.min(0), w.max(0)); s.bvh[k] = tree(q)
        return s.box[k], s.bvh[k]
    def moved(s, q): s.bvh.pop(id(q), None); s.box.pop(id(q), None)
    def near(s, q, lo, hi):
        for o in s.L.props:
            if o is q or o['name'] in SOFT: continue
            (a, b), t = s.of(o)
            if (a < hi).all() and (b > lo).all(): yield o, t
    def rest(s, q, reach=3.0):
        """Lower or raise q until it just touches what is below it."""
        w = verts(q); lo, hi = w.min(0), w.max(0); base = w[w[:, 1] < lo[1] + .02] + [.0013, 0, .0017]
        if len(base) > 90: base = base[np.random.default_rng(3).choice(len(base), 90, replace=False)]
        T = [s.arch] + [t for _, t in s.near(q, lo - [0, reach, 0], hi)]; best = None
        for p in base:
            for t in T:
                h = t.ray_cast(V(p + [0, .22, 0]), V((0, -1, 0)), reach + .22)
                if h[0] is not None and h[1][1] > .3: d = h[3] - .22 + (lo[1] - p[1]); best = d if best is None else min(best, d)
        if best is not None and abs(best) > .002: q['pos'] = q['pos'] - A(0, best, 0); s.moved(q)
        return best
    def clash(s, q):
        """Is any of q inside a wall or another object? Lifted a hair so standing on something is not a clash."""
        w = verts(q) + [0, .012, 0]; lo, hi = w.min(0), w.max(0); t = tree(q, .012)
        if t.overlap(s.arch): return 'the building'
        c = (lo + hi) / 2
        for p in w[::max(1, len(w) // 40)]:      # past a wall without touching it
            d = p - c; l = np.linalg.norm(d)
            if l > .05:
                h = s.arch.ray_cast(V(c), V(d / l), l - .01)
                if h[0] is not None: return 'the building'
        for o, u in s.near(q, lo, hi):
            if len(t.overlap(u)) > 3: return o['name']
        return None

def tidy(L, log=print, far=1.6):
    """Every free-standing thing: resting, clear of the walls and clear of its neighbours. Wall things: pulled out until only their back plate touches.
    Lowest and largest first, each against what has already been settled; whatever stands on a thing moves with it."""
    R = Room(L); n = 0; every = list(L.props); done = []; ends = {id(q): (verts(q).min(0), verts(q).max(0)) for q in every}
    def riders(q): lo, hi = ends[id(q)]; return [o for o in every if o is not q and not hung(o) and ends[id(o)][0][1] > lo[1] + .1 and (((ends[id(o)][0] + ends[id(o)][1]) / 2)[[0, 2]] > lo[[0, 2]]).all() and (((ends[id(o)][0] + ends[id(o)][1]) / 2)[[0, 2]] < hi[[0, 2]]).all() and ends[id(o)][0][1] < hi[1] + .15]
    order = sorted(every, key=lambda q: (round(float(ends[id(q)][0][1]), 1), -float(np.prod(ends[id(q)][1] - ends[id(q)][0])))); L.props = done
    for q in order:
        if hung(q):
            done.append(q)
            if q.get('fixed') or q['name'] in ('Lantern_01', 'lantern_far', 'Chandelier_03', 'hanging_industrial_lamp', 'caged_hanging_light', 'modern_ceiling_lamp_01', 'mounted_fluorescent_lights'): continue
            f = norm(q['M'] @ A(0, 0, 1)); w = verts(q); c = w.mean(0); h = R.arch.ray_cast(V(c + f * .6), V(-f), 1.6)
            if h[0] is None or abs(np.array(h[1]) @ f) < .9: h = R.arch.ray_cast(V(q['pos'] + f * .7), V(-f), 1.6)
            if h[0] is None: log('no wall behind', q['name'], q['pos'].round(2)); continue
            d = .001 - ((w - np.array(h[0])) @ f).min()
            if abs(d) > .012: q['pos'] = q['pos'] + f * d; R.moved(q); n += 1; log(f"wall     {q['name']} {d * 100:+.0f} cm at {q['pos'].round(2).tolist()}")
            continue
        if q.get('fixed') or q['name'] in SOFT or q['name'] in FLOAT: done.append(q); continue
        L.props = done + [q]; p0 = q['pos'].copy(); d = R.rest(q)
        if d is None: log('OUTSIDE  nothing under', q['name'], q['pos'].round(2))
        elif abs(d) > .02: n += 1; log(f"rest     {q['name']} {-d * 100:+.0f} cm at {q['pos'].round(2).tolist()}")
        c = R.clash(q)
        if c:
            p1 = q['pos'].copy(); ok = False
            for r in np.arange(.08, far, .08):
                for a in np.arange(0, 2 * math.pi, math.pi / 8):
                    q['pos'] = p1 + A(math.cos(a) * r, 0, math.sin(a) * r); R.moved(q)
                    if L.zone_at(q['pos'][0], q['pos'][2]) != L.zone_at(p1[0], p1[2]): continue
                    b = R.rest(q, .4)
                    if b is not None and abs(q['pos'][1] - p1[1]) < .06 and not R.clash(q): ok = True; break
                if ok: break
            if ok: n += 1; log(f"clear    {q['name']} was in {c}, moved {r * 100:.0f} cm to {q['pos'].round(2).tolist()}")
            else: q['pos'] = p1; R.moved(q); log(f"STUCK    {q['name']} in {c} at {p1.round(2).tolist()}")
        m = q['pos'] - p0
        if abs(m).max() > .002:
            for o in riders(q): o['pos'] = o['pos'] + m; R.moved(o); ends[id(o)] = tuple(e + m for e in ends[id(o)])
        done.append(q)
    L.props = done; log(f'{L.name}: {n} things put right'); return R

_boards = {}
def boards(name):
    """Triangles of a shelf unit that face up and are wide enough to stand something on."""
    if name not in _boards:
        d = PR.load_prop(name); P = np.asarray(d['P'], 'f8'); T = P[np.asarray(d['I']).reshape(-1, 3)]; e = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); a = np.linalg.norm(e, axis=1) / 2; k = (e[:, 1] / np.maximum(a * 2, 1e-12) > .95) & (a > .02); _boards[name] = (T[k], a[k])
    return _boards[name]

def stock(L, shelf, items, n, rng, top=2.0, tries=500):
    """Stand up to n things on the boards of a shelf unit already in L.props."""
    T, a = boards(shelf['name']); T = T @ shelf['M'].T + shelf['pos']; k = T[:, 0, 1] < shelf['pos'][1] + top; T, a = T[k], a[k]; S = tree(shelf); w = verts(shelf); lo, hi = w.min(0), w.max(0); got = []
    yaw0 = math.atan2(shelf['M'][0, 2], shelf['M'][2, 2])
    for _ in range(tries):
        if len(got) >= n: break
        name, sc = items[rng.integers(len(items))]; t = T[rng.choice(len(T), p=a / a.sum())]; u, v = rng.random(2); u, v = (1 - u, 1 - v) if u + v > 1 else (u, v); p = t[0] + (t[1] - t[0]) * u + (t[2] - t[0]) * v
        q = dict(name=name, pos=p, M=roty(yaw0 + rng.integers(4) * math.pi / 2 + rng.normal(0, .12)) * sc, col='none', surf=None, tint=(1, 1, 1), fixed=True)
        W = verts(q); q['pos'] = q['pos'] - A(0, W[:, 1].min() - p[1] - .002, 0); W = verts(q); a0, a1 = W.min(0), W.max(0)
        if (a0[[0, 2]] < lo[[0, 2]] - .02).any() or (a1[[0, 2]] > hi[[0, 2]] + .02).any(): continue
        B = W[W[:, 1] < a0[1] + .02]; B = B[::max(1, len(B) // 40)]; hit = [S.ray_cast(V(b + [0, .05, 0]), V((0, -1, 0)), .09)[0] is not None for b in B]
        if np.mean(hit) < .97: continue
        t = tree(q, .006)
        if t.overlap(S) or any(t.overlap(g) for g, _, _ in got) or any((a0 < g1).all() and (a1 > g0).all() for _, g0, g1 in got): continue
        got.append((t, a0, a1)); L.props.append(q)
    return len(got)

_glass = None
def television(L, pos, yaw, zone, color=(.7, .85, 1), strength=1.0, power=0, R=None, lit=True):
    """The old set, with its picture fitted to the glass: the same place and the same turn as the set itself, however it stands."""
    global _glass
    M = roty(yaw) if R is None else R; pos = A(*pos); L.prop('Television_01', pos, yaw, R=R)
    if _glass is None:
        q = dict(name='Television_01', pos=A(0, 0, 0), M=np.eye(3)); t = tree(q); z = [h[0][2] for x in np.linspace(-.22, .11, 7) for y in np.linspace(.09, .30, 5) for h in [t.ray_cast(V((x, y, 1)), V((0, 0, -1)), 2)] if h[0] is not None]; _glass = max(z) + .004
    if not lit: return
    L.emit(pos + M @ A(-.243, .070, _glass), M @ A(.374, 0, 0), M @ A(0, .252, 0), 'crt', zone, strength, color)
    if power: L.light(pos + M @ A(-.055, .20, _glass + .22), (.3, .24), power, color, zone, dir=tuple(M @ A(0, -.1, 1)))
