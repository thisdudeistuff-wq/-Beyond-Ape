"""Signed-distance sculpting: blend primitives, extract, simplify, unwrap, bake detail, skin, and write .msh files."""
import json, math, os, struct
import numpy as np
from numba import njit, prange
from scipy import ndimage as ndi
from skimage import measure
from common import *
import meshoptimizer as mo, xatlas

V = lambda *a: np.array(a, 'f8')
ELL, CONE, BOX = 0, 1, 2
# primitive row: type, op(0 add,1 cut), k, bone, mat, ax ay az, bx by bz, r1 r2 r3, R(9)
W = 27   # last four: bounding sphere

@njit(fastmath=True)
def _prim(q, x, y, z):
    t = q[0]
    if t == CONE:
        bx, by, bz = q[8] - q[5], q[9] - q[6], q[10] - q[7]; px, py, pz = x - q[5], y - q[6], z - q[7]
        l2 = bx * bx + by * by + bz * bz; h = (px * bx + py * by + pz * bz) / max(l2, 1e-12); h = min(1.0, max(0.0, h)); h = h
        dx, dy, dz = px - bx * h, py - by * h, pz - bz * h
        return math.sqrt(dx * dx + dy * dy + dz * dz) - (q[11] + (q[12] - q[11]) * h)
    px, py, pz = x - q[5], y - q[6], z - q[7]
    a = q[14] * px + q[17] * py + q[20] * pz; b = q[15] * px + q[18] * py + q[21] * pz; c = q[16] * px + q[19] * py + q[22] * pz
    if t == ELL:
        ux, uy, uz = a / q[11], b / q[12], c / q[13]; k0 = math.sqrt(ux * ux + uy * uy + uz * uz); vx, vy, vz = ux / q[11], uy / q[12], uz / q[13]; k1 = math.sqrt(vx * vx + vy * vy + vz * vz)
        if k1 < 1e-9: return -min(q[11], q[12], q[13])
        return k0 * (k0 - 1.0) / k1
    r = q[8]; dx, dy, dz = abs(a) - q[11] + r, abs(b) - q[12] + r, abs(c) - q[13] + r
    return math.sqrt(max(dx, 0) ** 2 + max(dy, 0) ** 2 + max(dz, 0) ** 2) + min(max(dx, dy, dz), 0.0) - r

@njit(fastmath=True)
def _eval(Q, x, y, z):
    d = 1e3
    for i in range(len(Q)):
        q = Q[i]; k = q[2]; dx, dy, dz = x - q[23], y - q[24], z - q[25]; far = (d + k if q[1] == 0 else k - d) + q[26]
        if far <= 0 or dx * dx + dy * dy + dz * dz > far * far: continue
        e = _prim(q, x, y, z)
        if q[1] == 0:
            if k > 0: h = max(k - abs(d - e), 0.0) / k; d = min(d, e) - h * h * k * 0.25
            else: d = min(d, e)
        else:
            e = -e
            if k > 0: h = max(k - abs(d - e), 0.0) / k; d = max(d, e) + h * h * k * 0.25
            else: d = max(d, e)
    return d

@njit(parallel=True, fastmath=True)
def field(Q, P):
    o = np.empty(len(P))
    for i in prange(len(P)): o[i] = _eval(Q, P[i, 0], P[i, 1], P[i, 2])
    return o
@njit(parallel=True, fastmath=True)
def grid(Q, lo, st, nx, ny, nz):
    o = np.empty((nx, ny, nz), np.float32)
    for i in prange(nx):
        for j in range(ny):
            for k in range(nz): o[i, j, k] = _eval(Q, lo[0] + i * st, lo[1] + j * st, lo[2] + k * st)
    return o
@njit(parallel=True, fastmath=True)
def prims(Q, P):
    o = np.empty((len(P), len(Q)), np.float32)
    for i in prange(len(P)):
        for j in range(len(Q)): o[i, j] = _prim(Q[j], P[i, 0], P[i, 1], P[i, 2])
    return o
@njit(fastmath=True)
def _h(x, y, z, s):
    n = (x * 374761393 + y * 668265263 + z * 2147483647 + s * 1274126177) & 0xffffffff
    n = ((n ^ (n >> 13)) * 1274126177) & 0xffffffff; n = ((n ^ (n >> 16)) * 1911520717) & 0xffffffff; return ((n ^ (n >> 15)) & 0xffffff) / 16777215.0
@njit(parallel=True, fastmath=True)
def vnoise(P, seed=0):
    """Smooth value noise in -1..1 at unit frequency."""
    o = np.empty(len(P))
    for i in prange(len(P)):
        x, y, z = P[i]; a, b, c = math.floor(x), math.floor(y), math.floor(z); f, g, h = x - a, y - b, z - c; a, b, c = int(a), int(b), int(c)
        f = f * f * f * (f * (f * 6 - 15) + 10); g = g * g * g * (g * (g * 6 - 15) + 10); h = h * h * h * (h * (h * 6 - 15) + 10); s = 0.0
        for u in range(2):
            for v in range(2):
                for w in range(2): s += _h(a + u, b + v, c + w, seed) * (f if u else 1 - f) * (g if v else 1 - g) * (h if w else 1 - h)
        o[i] = s * 2 - 1
    return o
def fbm(P, f, oct=4, seed=0, gain=.5):
    s = 0; a = 1; t = 0
    for o in range(oct): s = s + a * vnoise(P * f * 2 ** o + o * 17.3, seed + o); t += a; a *= gain
    return s / t
@njit(parallel=True, fastmath=True)
def worley(P, seed=0):
    """Distances to the nearest and second nearest feature point at unit frequency."""
    o = np.empty((len(P), 2))
    for i in prange(len(P)):
        x, y, z = P[i]; a, b, c = int(math.floor(x)), int(math.floor(y)), int(math.floor(z)); d1 = d2 = 9.0
        for u in range(-1, 2):
            for v in range(-1, 2):
                for w in range(-1, 2):
                    m, n, k = a + u, b + v, c + w; dx, dy, dz = m + _h(m, n, k, seed) - x, n + _h(m, n, k, seed + 7) - y, k + _h(m, n, k, seed + 13) - z; d = math.sqrt(dx * dx + dy * dy + dz * dz)
                    if d < d1: d2 = d1; d1 = d
                    elif d < d2: d2 = d
        o[i, 0] = d1; o[i, 1] = d2
    return o
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def lerp(a, b, t): return a + (b - a) * t
def col(h): return srgb2lin(np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]))

class Sculpt:
    """One watertight blended shape."""
    def __init__(s): s.q = []; s.bone = 0; s.mat = 0; s.k = .02
    def _add(s, t, a, b, r, k, bone, mat, cut, R):
        r = list(r) + [0] * (3 - len(r)); R = np.eye(3) if R is None else R
        s.q.append([t, 1 if cut else 0, s.k if k is None else k, s.bone if bone is None else bone, s.mat if mat is None else mat, *a, *b, *r, *np.asarray(R).ravel()]); return s
    def ell(s, c, r, k=None, bone=None, mat=None, cut=False, R=None): return s._add(ELL, c, (0, 0, 0), r if hasattr(r, '__len__') else (r,) * 3, k, bone, mat, cut, R)
    def cone(s, a, b, r1, r2=None, k=None, bone=None, mat=None, cut=False): return s._add(CONE, a, b, (r1, r1 if r2 is None else r2), k, bone, mat, cut, None)
    def box(s, c, r, rd=.005, k=None, bone=None, mat=None, cut=False, R=None): return s._add(BOX, c, (rd, 0, 0), r, k, bone, mat, cut, R)
    def path(s, pts, r, k=None, **kw):
        r = r if hasattr(r, '__len__') else [r] * len(pts)
        for i in range(len(pts) - 1): s.cone(pts[i], pts[i + 1], r[i], r[i + 1], k, **kw)
        return s
    def Q(s):
        if getattr(s, '_n', -1) != len(s.q):
            q = np.array(s.q, 'f8'); c = np.where(q[:, :1] == CONE, (q[:, 5:8] + q[:, 8:11]) / 2, q[:, 5:8]); r = np.where(q[:, 0] == CONE, np.linalg.norm(q[:, 8:11] - q[:, 5:8], axis=1) / 2 + np.maximum(q[:, 11], q[:, 12]), np.where(q[:, 0] == BOX, np.linalg.norm(q[:, 11:14], axis=1), q[:, 11:14].max(1) * 1.3)); s._q = np.c_[q, c, r]; s._n = len(s.q)
        return s._q
    def f(s, P): return field(s.Q(), np.asarray(P, 'f8'))
    def grad(s, P, e=6e-4):
        Q = s.Q(); g = np.stack([field(Q, P + d) - field(Q, P - d) for d in np.eye(3) * e], 1); return g / np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9)
    def mesh(s, st, disp=None):
        Q = s.Q(); add = Q[Q[:, 1] == 0]; ext = np.where(add[:, :1] == CONE, np.maximum(add[:, 11:12], add[:, 12:13]), add[:, 11:14].max(1, keepdims=True) * 1.02); A_, B_ = add[:, 5:8], np.where(add[:, :1] == CONE, add[:, 8:11], add[:, 5:8])
        lo = np.minimum(A_ - ext, B_ - ext).min(0) - st * 4; hi = np.maximum(A_ + ext, B_ + ext).max(0) + st * 4; n = np.ceil((hi - lo) / st).astype(int) + 1; G = grid(Q, lo, st, *n)
        P, I, _, _ = measure.marching_cubes(G, 0.0, spacing=(st,) * 3); P = P + lo; I = I[:, ::-1] if _wind(P, I) < 0 else I
        lab = _components(len(P), I); big = np.bincount(lab[I[:, 0]]); keep = np.isin(lab[I[:, 0]], np.where(big > 60)[0]); I = I[keep]; P, I = _compact(P, I)
        if disp is not None: P = P + s.grad(P) * disp(P)[:, None]
        return P, I
def _wind(P, I): a, b, c = P[I[:, 0]], P[I[:, 1]], P[I[:, 2]]; return np.einsum('ij,ij->i', a, np.cross(b, c)).sum()
def _components(n, I):
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    e = np.concatenate([I[:, :2], I[:, 1:]]); return connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (n, n)), directed=False)[1]
def _compact(P, I): u, inv = np.unique(I, return_inverse=True); return P[u], inv.reshape(-1, 3)
def normals(P, I):
    n = np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]]); N = np.zeros_like(P)
    for k in range(3): np.add.at(N, I[:, k], n)
    return N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-12)
def simplify(P, I, tris):
    idx = I.astype('u4').ravel().copy(); out = np.empty_like(idx); n = mo.simplify(out, idx, P.astype('f4').copy(), target_index_count=int(tris) * 3, target_error=.08); return _compact(P, out[:n].reshape(-1, 3).astype('i8'))
def uv_sphere(c, r, nu=20, nv=14):
    P = [V(0, 1, 0)] + [V(math.sin(t) * math.cos(a), math.cos(t), math.sin(t) * math.sin(a)) for t in np.linspace(0, math.pi, nv + 1)[1:-1] for a in np.arange(nu) * 2 * math.pi / nu] + [V(0, -1, 0)]; I = []
    R = lambda i, j: 1 + i * nu + j % nu
    for j in range(nu): I += [(0, R(0, j + 1), R(0, j)), (len(P) - 1, R(nv - 2, j), R(nv - 2, j + 1))]
    for i in range(nv - 2):
        for j in range(nu): I += [(R(i, j), R(i, j + 1), R(i + 1, j)), (R(i, j + 1), R(i + 1, j + 1), R(i + 1, j))]
    return np.array(P) * r + c, np.array(I)

@njit(parallel=True, fastmath=True)
def _raster(uv, I, S, fid, bar):
    for t in prange(len(I)):
        a, b, c = uv[I[t, 0]] * S - .5, uv[I[t, 1]] * S - .5, uv[I[t, 2]] * S - .5; d = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(d) < 1e-12: continue
        x0, x1 = max(0, int(min(a[0], b[0], c[0]) - 1)), min(S - 1, int(max(a[0], b[0], c[0]) + 2)); y0, y1 = max(0, int(min(a[1], b[1], c[1]) - 1)), min(S - 1, int(max(a[1], b[1], c[1]) + 2))
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                v = ((x - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (y - a[1])) / d; w = ((b[0] - a[0]) * (y - a[1]) - (x - a[0]) * (b[1] - a[1])) / d; u = 1 - v - w
                if u >= -1e-4 and v >= -1e-4 and w >= -1e-4: fid[y, x] = t; bar[y, x, 0] = u; bar[y, x, 1] = v; bar[y, x, 2] = w

class Part:
    """A mesh piece of a character. `shade(P,N,ctx)` returns (albedo linear, roughness, metal/mask, alpha, height metres)."""
    def __init__(s, P, I, shade, bones=None, sculpt=None, group='body', weights=None, uvscale=1.0): s.P, s.I, s.shade, s.bones, s.sculpt, s.group, s.weights, s.uvscale = np.asarray(P, 'f8'), np.asarray(I), shade, bones, sculpt, group, weights, uvscale

def skin_from(sc, P, tau):
    Q = sc.Q(); Q = Q[Q[:, 1] == 0]; D = np.maximum(prims(Q, P), -1e9); nb = int(Q[:, 3].max()) + 1; B = np.full((len(P), nb), 1e3)
    for j in range(len(Q)): b = int(Q[j, 3]); B[:, b] = np.minimum(B[:, b], D[:, j])
    m = B.min(1, keepdims=True); w = np.exp(-(B - m) / tau); w[w < .02] = 0; return w
def ao_sdf(sc, P, N, scale):
    Q = sc.Q(); o = np.zeros(len(P)); rng = np.random.default_rng(4); K = 9; tot = 0
    for k in range(K):
        d = rng.normal(size=3); d /= np.linalg.norm(d); dirs = N + d * .85; dirs /= np.linalg.norm(dirs, axis=1, keepdims=True)
        for h in (.18, .5, 1.0): r = scale * h; o += np.clip(field(Q, P + dirs * r + N * .001) / r, 0, 1); tot += 1
    return np.clip(o / tot * 1.25, 0, 1)

def build(name, parts, bones, extras, size=2048, lods=(1, .38, .13), tau=.012, ao=.05, enc=None, out='chars', heights=True, scale=1.0):
    """Pack parts into one atlas, bake textures, skin and write <out>/<name>.msh + textures."""
    ns = [normals(p.P, p.I) for p in parts]
    co = xatlas.ChartOptions(); co.max_cost = 5.0; co.normal_deviation_weight = 1.4
    def pack(tpu):
        a = xatlas.Atlas(); po = xatlas.PackOptions(); po.resolution = size; po.padding = max(4, size // 256); po.bilinear = True; po.texels_per_unit = tpu
        for p, N in zip(parts, ns): a.add_mesh((p.P * p.uvscale).astype('f4'), p.I.astype('u4'), N.astype('f4'))
        a.generate(co, po); return a
    # How well the charts fit depends on luck, so try a range of scales and keep the one that leaves the sharpest texture.
    at = pack(0); t0 = at.texels_per_unit; best = t0 * size / max(at.width, at.height)
    for q in np.arange(.66, 1.06, .035):
        a = pack(t0 * q)
        if a.atlas_count == 1 and t0 * q * size / max(a.width, a.height) > best * 1.01: at, best = a, t0 * q * size / max(a.width, a.height)
    P, N, UV, WG, I, G, own = [], [], [], [], [], [], []; n0 = 0; nb = len(bones); wh = np.array([at.width, at.height], 'f8'); assert at.atlas_count == 1 or True
    for i, p in enumerate(parts):
        vm, idx, uv = at[i]; q = p.P[vm]; P.append(q); N.append(ns[i][vm]); UV.append(uv * wh / max(wh)); idx = idx.astype('i8')
        w = np.zeros((len(q), nb)); 
        if p.weights is not None: ww = p.weights(q); w[:, :ww.shape[1]] = ww
        elif p.bones is not None: w[:, p.bones] = 1
        else: ww = skin_from(p.sculpt, q, tau); w[:, :ww.shape[1]] = ww
        WG.append(w); I.append(idx + n0); G += [p.group] * len(idx); own += [i] * len(idx); n0 += len(q)
    P, N, UV, WG, I = map(np.concatenate, (P, N, UV, WG, I)); G, own = np.array(G), np.array(own); N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)
    # ---- textures
    S = size; fid = np.full((S, S), -1, 'i4'); bar = np.zeros((S, S, 3)); _raster(UV, I, S, fid, bar); m = fid >= 0; f = fid[m]; b = bar[m]; T3 = I[f]
    p = (P[T3] * b[..., None]).sum(1); n = (N[T3] * b[..., None]).sum(1); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    e1, e2 = P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]]; d1, d2 = UV[I[:, 1]] - UV[I[:, 0]], UV[I[:, 2]] - UV[I[:, 0]]; det = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]; det = np.where(np.abs(det) < 1e-14, 1e-14, det)
    Tt = (e1 * d2[:, 1:] - e2 * d1[:, 1:]) / det[:, None]; Bb = -(e2 * d1[:, :1] - e1 * d2[:, :1]) / det[:, None]
    C = np.zeros((S, S, 4), 'f4'); Nm = np.zeros((S, S, 3), 'f4') + (.5, .5, 1); R = np.zeros((S, S, 3), 'f4') + (1, .8, 0); cc, rr, nn = np.zeros((len(p), 4)), np.zeros((len(p), 3)), np.zeros((len(p), 3)); o = own[f]
    for i, pt in enumerate(parts):
        k = np.where(o == i)[0]
        if not len(k): continue
        q, qn = p[k], n[k]
        if pt.sculpt is not None:   # project onto the true surface
            sg = pt.sculpt
            for _ in range(5): q = q - qn * np.clip(sg.f(q), -.012, .012)[:, None]
            g = sg.grad(q, .0012); g = np.where((g * qn).sum(1, keepdims=True) > .2, g, qn)
            yy, xx = np.nonzero(m); yy, xx = yy[k], xx[k]; hf = np.where((yy % 2 == 0) & (xx % 2 == 0))[0]; lo_ = np.full((S // 2 + 1, S // 2 + 1), np.nan, 'f4'); lo_[yy[hf] // 2, xx[hf] // 2] = ao_sdf(sg, q[hf], g[hf], ao); hole = np.isnan(lo_); fx = ndi.distance_transform_edt(hole, return_distances=False, return_indices=True); aoo = ndi.gaussian_filter(lo_[fx[0], fx[1]], .7)[yy // 2, xx // 2].astype('f8')
        else: g = qn; aoo = np.ones(len(k))
        ctx = dict(ao=aoo); a, ro, me, al, h = pt.shade(q, g, ctx)
        if h is not None and heights:   # detail normal from the 3D height function
            e = .0007; hs = [pt.shade(q + d * e, g, dict(ao=aoo, height=True)) for d in np.eye(3)]; gr = np.stack([(x - h) / e for x in hs], 1); gr -= g * (gr * g).sum(1, keepdims=True); l = np.linalg.norm(gr, axis=1, keepdims=True); gr *= np.minimum(1, 1.3 / np.maximum(l, 1e-6)); g = g - gr; g /= np.linalg.norm(g, axis=1, keepdims=True)
        t, u = Tt[f[k]], Bb[f[k]]; nv = n[k]; t = t - nv * (t * nv).sum(1, keepdims=True); u = u - nv * (u * nv).sum(1, keepdims=True); t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-12); u /= np.maximum(np.linalg.norm(u, axis=1, keepdims=True), 1e-12)
        M = np.stack([t, u, nv], 2); dt = np.abs(np.linalg.det(M)); M[dt < .05] = np.eye(3); loc = np.linalg.solve(M, g[..., None])[..., 0]; loc[dt < .05] = (0, 0, 1); loc[:, 2] = np.maximum(loc[:, 2], .15); loc /= np.linalg.norm(loc, axis=1, keepdims=True)
        cc[k, :3] = a; cc[k, 3] = al; rr[k, 0] = aoo; rr[k, 1] = ro; rr[k, 2] = me; nn[k] = loc * .5 + .5
    C[m] = cc; R[m] = rr; Nm[m] = nn; ix = ndi.distance_transform_edt(~m, return_distances=False, return_indices=True); C, R, Nm = C[ix[0], ix[1]], R[ix[0], ix[1]], Nm[ix[0], ix[1]]; C[..., :3] = lin2srgb(C[..., :3])
    d = f'{OUT}/{out}'; os.makedirs(d, exist_ok=True); own_enc = enc is None; enc = enc or Encoder(); enc.add(f'{d}/{name}_c.ktx2', C, quality=235); enc.add(f'{d}/{name}_n.ktx2', Nm, mode='uastc', srgb=False, normal=True, rdo=1.5); enc.add(f'{d}/{name}_r.ktx2', R, srgb=False, quality=170)
    # ---- skin + LODs share one vertex buffer
    top = np.argsort(-WG, 1)[:, :4]; w4 = np.take_along_axis(WG, top, 1); w4 /= w4.sum(1, keepdims=True); q8 = np.round(w4 * 255).astype(int); q8[:, 0] += 255 - q8.sum(1)
    order = {g: k for k, g in enumerate(sorted(set(G), key=lambda g: (g != 'body', g)))}; ranges = []; allI = []; at0 = 0
    for L in lods:
        rg = {}
        for g in order:
            i = I[G == g].astype('u4').ravel()
            if L < 1:
                out_ = np.empty_like(i); att = np.c_[N, UV * 2].astype('f4').copy(); c = mo.simplify(out_, i.copy(), P.astype('f4').copy(), target_index_count=max(int(len(i) * L) // 3 * 3, 36), target_error=.12); i = out_[:c]
            o2 = np.empty_like(i); mo.optimize_vertex_cache(o2, i.copy(), vertex_count=len(P)); rg[g] = [at0, len(o2)]; at0 += len(o2); allI.append(o2)
        ranges.append(rg)
    idx = np.concatenate(allI); blob = bytearray()
    def put(a):
        while len(blob) % 4: blob.append(0)
        o = len(blob); blob.extend(np.ascontiguousarray(a).tobytes()); return o
    tr = [int(sum(v[1] for v in r.values()) // 3) for r in ranges]
    if scale != 1: P = P * scale; bones = [[b[0], b[1], tuple(np.asarray(b[2], 'f8') * scale)] for b in bones]; extras = {**extras, **{k: v * scale for k, v in extras.items() if isinstance(v, float)}}
    head = dict(name=name, n=len(P), bones=[dict(n=b[0], p=b[1], at=[round(float(x), 5) for x in b[2]]) for b in bones], lods=ranges, tris=tr, box=[*P.min(0).round(4).tolist(), *P.max(0).round(4).tolist()], p=put(P.astype('f4')), nr=put(np.c_[np.round(N * 127), np.zeros(len(N))].astype('i1')), uv=put(np.round(UV * 65535).clip(0, 65535).astype('u2')), si=put(top.astype('u1')), sw=put(q8.astype('u1')), idx=put(idx.astype('u4' if len(P) > 65535 else 'u2')), wide=len(P) > 65535, i=len(idx), **extras)
    js = json.dumps(head, separators=(',', ':')).encode(); js += b' ' * (-len(js) % 4)
    with open(f'{d}/{name}.msh', 'wb') as fh: fh.write(struct.pack('<4sI', b'BAM1', len(js)) + js + bytes(blob))
    print(f'{name}: {len(P)} verts, tris {tr}, {len(bones)} bones, atlas fill {m.mean():.2f}, {os.path.getsize(f"{d}/{name}.msh") / 1e6:.2f} MB', flush=True)
    if own_enc: enc.run()
    return C, Nm, R

@njit(parallel=True, fastmath=True)
def _fur(P, N, D, cell, per, L, w, seed):
    o = np.empty((len(P), 2))
    for i in prange(len(P)):
        x, y, z = P[i]; a, b, c = int(math.floor(x / cell)), int(math.floor(y / cell)), int(math.floor(z / cell)); best = 0.0; tone = .5; nx, ny, nz = N[i]; dx, dy, dz = D[i]
        for u in range(-1, 2):
            for v in range(-1, 2):
                for t in range(-1, 2):
                    m, n, k = a + u, b + v, c + t
                    for s in range(per):
                        q = seed + s * 101; rx, ry, rz = x - (m + _h(m, n, k, q)) * cell, y - (n + _h(m, n, k, q + 7)) * cell, z - (k + _h(m, n, k, q + 13)) * cell
                        e = rx * nx + ry * ny + rz * nz; rx -= e * nx; ry -= e * ny; rz -= e * nz; al = rx * dx + ry * dy + rz * dz
                        if al < -L or al > L: continue
                        f = (al + L) / (2 * L); px, py, pz = rx - al * dx, ry - al * dy, rz - al * dz; ww = w * (1.0 - .75 * f); g = 1.0 - (px * px + py * py + pz * pz) / (ww * ww)
                        if g <= 0: continue
                        g = math.sqrt(g) * (.35 + .65 * f) * min(1.0, (1.0 - f) * 7.0) * (.6 + .4 * _h(m, n, k, q + 29))
                        if g > best: best = g; tone = _h(m, n, k, q + 31)
        o[i, 0] = best; o[i, 1] = tone
    return o
def hairs(P, N, D, L, w, per, seed=0): return _fur(P, N, D, L * 1.05, per, L, w, seed)
