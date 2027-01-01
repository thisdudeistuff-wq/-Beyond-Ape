"""The solid shape of a prop, as close to what is seen as a hand can feel.
A convex hull is right for a box or a barrel, and wrong for anything with a seat: it fills the air between the armrests, and whoever reaches for the cushion floats above it.
Here the prop is turned into a solid instead: every gap too narrow for a hand is closed, so nothing gets caught between spokes or slats, and everything wider stays open."""
import os, sys, numpy as np
VERSION = 1
GAP = .045          # half the width of the widest gap that is filled. A hand is a ball with a radius of 5 cm.
NEAR = .014         # a hull that is nowhere further off than this is kept, because it is the cheapest shape there is
def sample(P, I, n, rng):
    a, b, c = P[I[:, 0]], P[I[:, 1]], P[I[:, 2]]; A = np.linalg.norm(np.cross(b - a, c - a), axis=1); k = rng.choice(len(I), n, p=A / A.sum()); r = np.sqrt(rng.random((n, 1))); s = rng.random((n, 1)); return a[k] * (1 - r) + b[k] * r * (1 - s) + c[k] * r * s
def off(P, I, cp, ci, deep=None):
    """How far 90 of 100 points on the solid are from what is seen, and how far 95 of 100 that are seen are from the solid. What is deep inside, like the back of a drawer, does not count."""
    from scipy.spatial import cKDTree
    rng = np.random.default_rng(1); V = sample(P, I, 60000, rng); C = sample(cp, ci, 5000, rng); W = V[:8000]; W = W[~deep(W)] if deep else W; return float(np.percentile(cKDTree(V).query(C)[0], 90)), float(np.percentile(cKDTree(sample(cp, ci, 40000, rng)).query(W)[0], 95))
def solid(P, I, gap=GAP):
    """-> (points, triangles) of the closed surface, before it is simplified, and a test for what is well inside it."""
    from scipy.ndimage import distance_transform_edt as edt, binary_fill_holes as fill, gaussian_filter
    from skimage.measure import marching_cubes
    lo, hi = P.min(0), P.max(0); size = (hi - lo).max(); h = float(np.clip(size / 110, .009, .03)); pad = int(np.ceil(gap / h)) + 3; org = lo - pad * h; n = np.ceil((hi - lo) / h).astype(int) + 2 * pad + 1; g = np.zeros(n, bool)
    A = np.linalg.norm(np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]]), axis=1).sum() / 2; q = sample(P, I, int(min(4e6, max(2e5, 14 * A / h ** 2))), np.random.default_rng(2)); k = np.floor((q - org) / h + .5).astype(int); g[tuple(k.T)] = True
    d = edt(~g) * h; near = fill(d <= gap); d = edt(near) * h - gap                  # everything within reach of the surface, and then back again by as much
    full = fill(g); d = np.where(full, np.maximum(d, edt(full) * h), d); d = gaussian_filter(d, .7); v, f, _, _ = marching_cubes(d, .35 * h, spacing=(h, h, h)); return v + org, f[:, ::-1], lambda q: d[tuple(np.clip(np.round((q - org) / h).astype(int), 0, n - 1).T)] > .02
def simpler(v, f, n):
    import bpy
    me = bpy.data.meshes.new('f'); me.from_pydata(v.tolist(), [], f.tolist()); me.validate(); o = bpy.data.objects.new('f', me); bpy.context.scene.collection.objects.link(o); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, n / max(len(me.polygons), 1)); e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); e.calc_loop_triangles()
    p, i = np.array([w.co for w in e.vertices]), np.array([t.vertices for t in e.loop_triangles]); bpy.data.objects.remove(o); return p, i
def parts(f, n):
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    return connected_components(coo_matrix((np.ones(len(f) * 2), (np.r_[f[:, 0], f[:, 1]], np.r_[f[:, 1], f[:, 2]])), shape=(n, n)), directed=False)[1]
def fit(P, I, cp=None, ci=None, most=600, skin=False):
    """-> (points, triangles, how far off, how much is missing). Starts from the hull, if there is one and it is good enough."""
    P = P.astype('f8')
    if cp is not None and len(ci):
        a, b = off(P, I, cp.astype('f8'), ci)
        if a < NEAR and b < .05: return cp, ci, a, b
    best = None
    for gap in () if skin else (GAP, .07, .10):                                                           # buttons and folds make a shape that cannot be simplified: then everything a little wider is closed as well
        v, f, deep = solid(P, I, gap); w = parts(f, len(v)); keep = np.zeros(w.max() + 1, bool)
        for k in range(w.max() + 1): q = v[w == k]; keep[k] = np.linalg.norm(q.max(0) - q.min(0)) > .10      # no crumbs
        f = f[keep[w[f[:, 0]]]]
        for n in (120, 180, 260, 360, 480, most):
            p, i = simpler(v, f, n)
            if len(i) > 1.3 * n: continue
            a, b = off(P, I, p, i, deep); q = (p, i, a, b)
            if best is None or max(a, b) < max(best[2], best[3]) * .9: best = q
            if a < .016 and b < .022: return q
        if best is not None and best[2] < .03 and best[3] < .05: break
    if best is None:            # a skin without an inside, like a rock face or a cluster of roots: the skin itself, with fewer triangles
        v, k = np.unique(np.round(P, 3), axis=0, return_inverse=True); f = k.reshape(-1)[I]; p, i = simpler(v, f[(f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2])], most); best = (p, i, *off(P, I, p, i))
    return best
