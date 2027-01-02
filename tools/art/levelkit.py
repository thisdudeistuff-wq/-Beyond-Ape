"""Level construction kit.

A Level collects geometry in game space (metres, Y up) grouped by material. Pieces are either lightmapped
(architecture) or vertex-lit (props). It also collects collision, lights, zones and gameplay markers, and can
derive a navigation grid and a potentially-visible-set from the finished collision mesh.
"""
import math, os
from collections import defaultdict
import numpy as np
from shapely.geometry import box as sbox, Polygon
from shapely.ops import unary_union

SURF = dict(default=0, carpet=1, wallpaper=2, concrete=3, metal=4, tile=5, wood=6, water=7, wet=8, climb=9, bouncy=10, fabric=11, glass=12, foliage=13)
CHUNK = 8.0
A = lambda *v: np.array(v, 'f8')
def norm(v): v = np.asarray(v, 'f8'); return v / max(np.linalg.norm(v), 1e-12)
def roty(a): c, s = math.cos(a), math.sin(a); return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
def rotx(a): c, s = math.cos(a), math.sin(a); return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
def rotz(a): c, s = math.cos(a), math.sin(a); return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])

class Patch:
    """A connected bit of surface that gets one rectangular lightmap chart."""
    __slots__ = ('mat', 'P', 'N', 'UV', 'L', 'I', 'size', 'zone', 'lm', 'C')
    def __init__(s, mat, P, N, UV, L, I, size, zone, C=None): s.C = C; s.mat, s.P, s.N, s.UV, s.L, s.I, s.size, s.zone = mat, np.asarray(P, 'f8'), np.asarray(N, 'f8'), np.asarray(UV, 'f8'), np.asarray(L, 'f8'), np.asarray(I, 'i4'), size, zone

class Level:
    def __init__(s, name, uvscale):
        s.name = name; s.uvscale = uvscale        # material -> metres covered by one texture repeat
        s.patches = []; s.props = []; s.col = []; s.lights = []; s.zones = []; s.markers = defaultdict(list)
        s.zone_at = lambda x, z, y=0: 0
        s.occluders_only = []; s.emissive = []; s.decals = []; s.water = []; s.opaque = []
        s.lm_density = 14.0
    # ---- low level -------------------------------------------------------------------------------------------
    def collide(s, P, I, surf, opaque=True):
        s.col.append((np.asarray(P, 'f8'), np.asarray(I, 'i4').reshape(-1, 3), SURF.get(surf, 0))); s.opaque.append(opaque)
    def patch(s, mat, P, N, UV, L, I, size, zone=None, surf=None):
        c = np.mean(P, 0)
        z = s.zone_at(c[0] + N[0][0] * .3, c[2] + N[0][2] * .3, c[1]) if zone is None else zone
        s.patches.append(Patch(mat, P, N, UV, L, I, size, z))
        if surf: s.collide(P, I, surf)

    def quad(s, o, u, v, mat, surf=None, zone=None, uv0=None, density=1.0, uvrot=False, split=True, uvs=None):
        """Rectangle from corner o along edge vectors u, v; normal = u x v. UVs follow world metres."""
        o, u, v = np.asarray(o, 'f8'), np.asarray(u, 'f8'), np.asarray(v, 'f8'); lu, lv = np.linalg.norm(u), np.linalg.norm(v)
        if lu < 1e-6 or lv < 1e-6: return
        # Long quads are split at chunk borders so visibility culling stays effective.
        if split:
            for e, l, w in ((u, lu, 0), (v, lv, 1)):
                for ax in (0, 2):
                    if abs(e[ax]) > CHUNK * .5 and abs(e[ax]) > .99 * l:
                        a, b = o[ax], o[ax] + e[ax]; lo, hi = min(a, b), max(a, b)
                        k = math.floor(lo / CHUNK + 1e-6) * CHUNK + CHUNK
                        if k < hi - .05:
                            t = (k - a) / (b - a)
                            uu = uv0 if uv0 is not None else None
                            args = dict(mat=mat, surf=surf, zone=zone, density=density, uvrot=uvrot)
                            if w == 0: s.quad(o, u * t, v, uv0=uu, **args); s.quad(o + u * t, u * (1 - t), v, uv0=(uu[0] + lu * t, uu[1]) if uu else None, **args)
                            else: s.quad(o, u, v * t, uv0=uu, **args); s.quad(o + v * t, u, v * (1 - t), uv0=(uu[0], uu[1] + lv * t) if uu else None, **args)
                            return
        n = norm(np.cross(u, v)); m = s.uvscale.get(mat, 1.0); P = [o, o + u, o + u + v, o + v]
        if uvs is not None: UV = np.asarray(uvs, 'f8')
        else:
            if uv0 is None:
                uh, vh = u / lu, v / lv; uv0 = (float(o @ uh), float(o @ vh))
            a, b = uv0; UV = np.array([(a, b), (a + lu, b), (a + lu, b + lv), (a, b + lv)]) / m
            if uvrot: UV = UV[:, ::-1] * A(1, -1)
        s.patch(mat, P, [n] * 4, UV, [(0, 0), (1, 0), (1, 1), (0, 1)], [0, 1, 2, 0, 2, 3], (lu * density, lv * density), zone, surf)

    def box(s, lo, hi, mat, surf=None, skip='', bevel=0.0, zone=None, density=1.0, R=None, at=None, collide=True, uvrot=False):
        """Axis-aligned box, optionally chamfered with smooth-shaded edges, optionally rotated by R about `at`."""
        lo, hi = np.minimum(lo, hi).astype('f8'), np.maximum(lo, hi).astype('f8'); b = min(bevel, *((hi - lo) / 2.05)); c = (lo + hi) / 2 if at is None else np.asarray(at, 'f8')
        X = (lambda p: p) if R is None else (lambda p: (np.asarray(p) - c) @ R.T + c); Rn = np.eye(3) if R is None else R
        faces = {'x-': (0, -1), 'x+': (0, 1), 'y-': (1, -1), 'y+': (1, 1), 'z-': (2, -1), 'z+': (2, 1)}
        for k, (ax, sg) in faces.items():
            if k in skip.split(','): continue
            i, j = [(2, 1), (0, 2), (0, 1)][ax]; i, j = (i, j)
            u, v = np.zeros(3), np.zeros(3); u[i] = 1; v[j] = 1
            if np.cross(u, v)[ax] * sg < 0: u = -u
            o = np.zeros(3); o[ax] = hi[ax] if sg > 0 else lo[ax]
            o[i] = (lo[i] + b) if u[i] > 0 else (hi[i] - b); o[j] = lo[j] + b
            lu, lv = hi[i] - lo[i] - 2 * b, hi[j] - lo[j] - 2 * b
            if lu < 1e-6 or lv < 1e-6: continue
            wo = X(o); s.quad(wo, (u * lu) @ Rn.T, (v * lv) @ Rn.T, mat, zone=zone, density=density, split=R is None, uvrot=uvrot, uv0=(float(o[i] * u[i]), float(o[j])))
            if b > 0:   # one chamfer strip along each edge of this face, half owned by each neighbour
                n0 = np.zeros(3); n0[ax] = sg
                for e, w, le in ((u, v, (lu, lv)), (v, u, (lv, lu))):
                    for side in (0, 1):
                        oo = (o + w * le[1]) if side else o; d = w if side else -w
                        n1 = d; mid = norm(n0 + n1)
                        p0, p1 = oo, oo + e * le[0]; q = d * b * .5 - n0 * b * .5
                        P = [p0, p1, p1 + q, p0 + q]; nn = [n0, n0, mid, mid]
                        if np.cross(P[1] - P[0], P[3] - P[0]) @ (n0 + n1) < 0: P = [P[1], P[0], P[3], P[2]]
                        m = s.uvscale.get(mat, 1.0); UV = np.array([(0, 0), (le[0], 0), (le[0], b * .7), (0, b * .7)]) / m + (float(oo[i]) / m, float(oo[j]) / m)
                        s.patch(mat, [X(p) for p in P], [Rn @ n for n in nn], UV, [(0, 0), (1, 0), (1, 1), (0, 1)], [0, 1, 2, 0, 2, 3], (le[0] * density * .7, max(b, .04) * density), zone)
        if collide and surf:
            P = [X(A(x, y, z)) for z in (lo[2], hi[2]) for y in (lo[1], hi[1]) for x in (lo[0], hi[0])]
            s.collide(P, [0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5], surf)

    def tube(s, path, r, mat, surf=None, seg=10, bend=0.0, caps=False, density=1.0, radii=None, cseg=6, zone=None, turn=.35):
        """Sweep a circle along a polyline; corners are rounded with radius `bend`."""
        path = [np.asarray(p, 'f8') for p in path]
        if bend > 0 and len(path) > 2:
            out = [path[0]]
            for a, p, c in zip(path, path[1:], path[2:]):
                d0, d1 = norm(p - a), norm(c - p); ang = math.acos(np.clip(d0 @ d1, -1, 1))
                if ang < .05: out.append(p); continue
                t = min(bend * math.tan(ang / 2), np.linalg.norm(p - a) * .45, np.linalg.norm(c - p) * .45); n = max(2, int(ang / turn))
                for k in range(n + 1): w = k / n; out.append((1 - w) ** 2 * (p - d0 * t) + 2 * w * (1 - w) * p + w * w * (p + d1 * t))
            path = out + [path[-1]]
        n = len(path); radii = [r] * n if radii is None else radii
        T = [norm(path[min(i + 1, n - 1)] - path[max(i - 1, 0)]) for i in range(n)]
        up = A(0, 1, 0) if abs(T[0][1]) < .9 else A(1, 0, 0); B = norm(np.cross(T[0], up)); rings = []; dist = 0; D = [0]
        for i in range(n):
            B = norm(B - T[i] * (B @ T[i])); C = np.cross(T[i], B); rings.append((B.copy(), C))
            if i: dist += np.linalg.norm(path[i] - path[i - 1]); D.append(dist)
        m = s.uvscale.get(mat, 1.0); reps = max(1, round(2 * math.pi * max(radii) / m * 2) / 2)
        start = 0
        while start < n - 1:     # split long runs for culling
            end = start + 1
            while end < n - 1 and D[end + 1] - D[start] < CHUNK: end += 1
            P, N, UV, L, I = [], [], [], [], []; k = end - start + 1
            for i in range(start, end + 1):
                B, C = rings[i]
                for j in range(seg + 1):
                    a = 2 * math.pi * j / seg; d = B * math.cos(a) + C * math.sin(a)
                    P.append(path[i] + d * radii[i]); N.append(d); UV.append((j / seg * reps, D[i] / m)); L.append((j / seg, (D[i] - D[start]) / max(D[end] - D[start], 1e-6)))
            for i in range(k - 1):
                for j in range(seg):
                    a = i * (seg + 1) + j; b = a + seg + 1; I += [a, a + 1, b, a + 1, b + 1, b]
            P = np.array(P); f = np.cross(P[I[1]] - P[I[0]], P[I[2]] - P[I[0]])
            if f @ N[0] < 0: I = np.array(I).reshape(-1, 3)[:, ::-1].ravel()
            s.patch(mat, P, N, UV, L, I, (2 * math.pi * max(radii) * density, (D[end] - D[start]) * density), zone)
            start = end
        if caps:
            for i, sg in ((0, -1), (n - 1, 1)): s.disc(path[i], T[i] * sg, radii[i], mat, seg, density=density, zone=zone)
        if surf:
            P, I = [], []
            for i in range(n):
                B, C = rings[i]
                for j in range(cseg): a = 2 * math.pi * j / cseg; P.append(path[i] + (B * math.cos(a) + C * math.sin(a)) * radii[i])
            for i in range(n - 1):
                for j in range(cseg): a, b = i * cseg + j, i * cseg + (j + 1) % cseg; I += [a, b, a + cseg, b, b + cseg, a + cseg]
            for i in (0, n - 1):
                for j in range(1, cseg - 1): I += [i * cseg, i * cseg + j, i * cseg + j + 1]
            s.collide(P, I, surf, opaque=max(radii) > .3)

    def disc(s, c, n, r, mat, seg=16, surf=None, density=1.0, zone=None, r0=0.0):
        c, n = np.asarray(c, 'f8'), norm(n); up = A(0, 1, 0) if abs(n[1]) < .9 else A(1, 0, 0); u = norm(np.cross(up, n)); v = np.cross(n, u)
        m = s.uvscale.get(mat, 1.0); P, UV, L, I = [], [], [], []
        for j in range(seg): a = 2 * math.pi * j / seg; q = (math.cos(a), math.sin(a)); P.append(c + (u * q[0] + v * q[1]) * r); UV.append((q[0] * r / m, q[1] * r / m)); L.append((q[0] * .5 + .5, q[1] * .5 + .5))
        if r0 > 0:
            for j in range(seg): a = 2 * math.pi * j / seg; q = (math.cos(a), math.sin(a)); P.append(c + (u * q[0] + v * q[1]) * r0); UV.append((q[0] * r0 / m, q[1] * r0 / m)); L.append((q[0] * r0 / r * .5 + .5, q[1] * r0 / r * .5 + .5))
            for j in range(seg): k = (j + 1) % seg; I += [j, k, seg + k, j, seg + k, seg + j]
        else:
            for j in range(1, seg - 1): I += [0, j, j + 1]
        s.patch(mat, P, [n] * len(P), UV, L, I, (2 * r * density, 2 * r * density), zone, surf)

    def lathe(s, base, profile, mat, seg=20, surf=None, density=1.0, zone=None):
        """Revolve (radius, height) points about the Y axis through `base`."""
        base = np.asarray(base, 'f8'); m = s.uvscale.get(mat, 1.0); P, N, UV, L, I = [], [], [], [], []; n = len(profile); D = [0]
        for i in range(1, n): D.append(D[-1] + math.dist(profile[i], profile[i - 1]))
        R = max(p[0] for p in profile); reps = max(1, round(2 * math.pi * R / m))
        def nrm(i): a, b = profile[i], profile[i + 1]; l = math.dist(a, b) or 1; return np.array([(b[1] - a[1]) / l, -(b[0] - a[0]) / l])
        rows = []  # one ring per smooth point, two where the silhouette turns sharply
        for i in range(n - 1):
            k, flat = nrm(i), abs(profile[i][1] - profile[i + 1][1]) < 1e-6
            for e in (0, 1):
                o = i - 1 if e == 0 else i + 1; q = nrm(o) if 0 <= o < n - 1 else k; nn = k + q if q @ k > .76 else k; rows.append((i + e, nn / np.linalg.norm(nn), flat))
        for i, (nr, nh), flat in rows:
            r, h = profile[i]
            for j in range(seg + 1): q = 2 * math.pi * j / seg; c, d = math.cos(q), math.sin(q); P.append(base + (c * r, h, d * r)); N.append((c * nr, nh, d * nr)); UV.append((c * r / m + .5, d * r / m + .5) if flat else (j / seg * reps, D[i] / m)); L.append((j / seg, D[i] / D[-1]))
        for i in range(0, len(rows), 2):
            for j in range(seg): a = i * (seg + 1) + j; b = a + seg + 1; I += [a, b, a + 1, a + 1, b, b + 1]
        s.patch(mat, P, N, UV, L, I, (2 * math.pi * R * density * .8, D[-1] * density), zone, surf)

    def profile(s, path, prof, mat, closed=False, density=.7, zone=None, surf=None):
        """Extrude a 2D profile (out, up) along a horizontal path; `out` points to the left of travel."""
        path = [np.asarray(p, 'f8') for p in path]; n = len(path)
        for i in range(n if closed else n - 1):
            a, b = path[i], path[(i + 1) % n]; d = norm(b - a); o = A(d[2], 0, -d[0])
            for (o0, u0), (o1, u1) in zip(prof, prof[1:]):
                s.quad(a + o * o0 + A(0, u0, 0), b - a, o * (o1 - o0) + A(0, u1 - u0, 0), mat, surf=surf, zone=zone, density=density)

    def light(s, pos, size, power, color=(1, .95, .85), zone=None, kind='rect', dir=(0, -1, 0), angle=None):
        s.lights.append(dict(pos=[float(x) for x in pos], size=size, power=power, color=color, zone=s.zone_at(pos[0], pos[2], pos[1]) if zone is None else zone, kind=kind, dir=dir, angle=angle))
    def emit(s, o, u, v, tex, zone=None, strength=1.0, color=(1, 1, 1)):
        o, u, v = (np.asarray(x, 'f8') for x in (o, u, v)); n = norm(np.cross(u, v)); c = o + u / 2 + v / 2
        s.emissive.append(dict(P=[o, o + u, o + u + v, o + v], N=n, tex=tex, zone=s.zone_at(c[0] + n[0] * .2, c[2] + n[2] * .2, c[1]) if zone is None else zone, strength=strength, color=color))
    def decal(s, o, u, v, cell, zone=None, tint=(1, 1, 1), alpha=1.0):
        o, u, v = (np.asarray(x, 'f8') for x in (o, u, v)); s.decals.append(dict(o=o, u=u, v=v, cell=cell, zone=zone, tint=tint, alpha=alpha))
    def prop(s, name, pos, yaw=0.0, scale=1.0, col='mesh', surf=None, R=None, tint=(1, 1, 1)):
        M = (roty(yaw) if R is None else R) * scale; s.props.append(dict(name=name, pos=np.asarray(pos, 'f8'), M=M, col=col, surf=surf, tint=tint))
    def mark(s, kind, pos, yaw=0.0, **kw): s.markers[kind].append(dict(pos=[round(float(x), 3) for x in pos], yaw=round(yaw, 4), **kw))

# ---------------------------------------------------------------------------------------------------------------
class Plan:
    """Grid floor plan: cells carry a zone id, walls live on cell edges."""
    def __init__(s, nx, nz, cell=2.0): s.nx, s.nz, s.c = nx, nz, cell; s.z = np.zeros((nz, nx), int); s.V, s.H = {}, {}; s.solid = []; s.holes = []
    def room(s, x0, z0, x1, z1, zone, walls=True, kind='wall'):
        s.z[z0:z1, x0:x1] = zone
        if walls:
            for z in range(z0, z1): s.V[(x0, z)] = kind; s.V[(x1, z)] = kind
            for x in range(x0, x1): s.H[(x, z0)] = kind; s.H[(x, z1)] = kind
    def wall(s, x0, z0, x1, z1, kind='wall'):
        if x0 == x1:
            for z in range(min(z0, z1), max(z0, z1)): s.V[(x0, z)] = kind
        else:
            for x in range(min(x0, x1), max(x0, x1)): s.H[(x, z0)] = kind
    def open(s, x0, z0, x1, z1): s.wall(x0, z0, x1, z1, None)
    def zone(s, x, z):
        i, j = int(math.floor(x / s.c)), int(math.floor(z / s.c))
        return int(s.z[j, i]) if 0 <= i < s.nx and 0 <= j < s.nz else 0
    def edges(s):
        """Yield (axis, i, j, kind) for every edge that needs structure, adding walls against the void."""
        for j in range(s.nz):
            for i in range(s.nx + 1):
                a = s.z[j, i - 1] if i > 0 else 0; b = s.z[j, i] if i < s.nx else 0
                k = s.V.get((i, j)); k = k if (a and b) else ('wall' if (a or b) else None)
                if k: yield 'V', i, j, k
        for j in range(s.nz + 1):
            for i in range(s.nx):
                a = s.z[j - 1, i] if j > 0 else 0; b = s.z[j, i] if j < s.nz else 0
                k = s.H.get((i, j)); k = k if (a and b) else ('wall' if (a or b) else None)
                if k: yield 'H', i, j, k

    @staticmethod
    def look(zones, z, behind):
        """How a wall looks from room z. Out of doors that depends on the building it belongs to: `facade` maps what is behind the wall to other values."""
        Z = zones.get(z); F = Z and Z.get('facade'); return {**Z, **F.get(behind, F.get(0, {}))} if F else Z
    def build(s, L, zones, t=.22, ceil=True):
        """zones: id -> dict(h, wall, floor, ceil, wsurf, fsurf, base, floor_y)."""
        s.t = t; c = s.c; L.zone_at = lambda x, z, y=0: s.zone(x, z); solids = []; openings = []; s.jambs = {}
        for ax, i, j, k in s.edges():
            p = A(i * c, 0, j * c); d = A(0, 0, c) if ax == 'V' else A(c, 0, 0)
            def seg(a, b): q0, q1 = p + d * a, p + d * b; return sbox(min(q0[0], q1[0]) - t / 2, min(q0[2], q1[2]) - t / 2, max(q0[0], q1[0]) + t / 2, max(q0[2], q1[2]) + t / 2)
            if k == 'wall': solids.append(seg(0, 1))
            else:
                w, top, sill = dict(door=(1.3, 2.25, 0), wide=(1.72, 2.5, 0), arch=(1.7, 2.6, 0), low=(1.3, 1.15, 0), window=(1.4, 2.2, 1.0), half=(2.0, 9, 1.05), slot=(1.2, 9, .0), vent=(.8, .95, .2))[k]
                g = (1 - w / c) / 2
                if g > .02: solids += [seg(0, g - t / 2 / c), seg(1 - g + t / 2 / c, 1)]
                openings.append((ax, p, d, g, top, sill, k))
                for r in (g, 1 - g): m = p + d * r; s.jambs[(round(m[0], 2), round(m[2], 2))] = (ax, sill, top)
        for poly in s.solid: solids.append(poly)
        U = unary_union(solids).simplify(.001); s.union = U; polys = list(U.geoms) if U.geom_type == 'MultiPolygon' else [U]
        for P in polys:
            for hole, ring in [(False, P.exterior)] + [(True, r) for r in P.interiors]:
                pts = np.array(ring.coords)[:-1]
                if ring.is_ccw == hole: pts = pts[::-1]     # keep the solid on the left
                for a, b in zip(pts, np.roll(pts, -1, 0)):
                    # The side of an opening stops where the wall above (and below) it starts: hidden behind that wall, its edge would flicker through.
                    m = (np.asarray(a) + b) / 2; j = s.jambs.get((round(m[0], 2), round(m[1], 2))) if np.linalg.norm(np.asarray(b) - a) < t * 1.05 else None
                    s._face(L, zones, a, b, j[1] if j else 0, j[2] if j else None)
        for ax, p, d, g, top, sill, k in openings: s._opening(L, zones, ax, p, d, g, top, sill, k, t)
        for zid, Z in zones.items(): s._slab(L, zid, Z, ceil)

    def _face(s, L, zones, a, b, y0, y1, trims=True):
        """One wall face from a to b (solid on the left), split where the room it faces changes."""
        a, b = np.asarray(a, 'f8'), np.asarray(b, 'f8'); d = b - a; l = np.linalg.norm(d)
        if l < 1e-3: return
        d /= l; out = A(d[1], -d[0]); cuts = [0.0]; n = max(1, int(l / .1)); prev = None
        for k in range(n):
            q = a + d * l * (k + .5) / n + out * .15; z = s.zone(q[0], q[1]); w = q - out * (.3 + s.t); z = (z, s.zone(w[0], w[1]) if (zones.get(z) or {}).get('facade') else 0)
            if prev is not None and z != prev[0]: cuts.append(l * k / n)
            if prev is None or z != prev[0]: prev = (z,); cuts.append(('z', z))
        spans = []; cur = None; start = 0.0
        for e in cuts[1:]:
            if isinstance(e, tuple): cur = e[1]
            else: spans.append((start, e, cur)); start = e
        spans.append((start, l, cur))
        for s0, s1, z in spans:
            z, bh = z or (0, 0); Z = s.look(zones, z, bh)
            if not Z or s1 - s0 < .02: continue
            h = Z['h'] if y1 is None else min(y1, Z['h']); lo = max(y0, 0) + (Z.get('floor_y', 0) if y0 == 0 else 0)
            if h <= lo: continue
            p = a + d * s0; q = a + d * s1; P = A(q[0], lo, q[1]); u = A(p[0] - q[0], 0, p[1] - q[1])   # wound so the face looks into the room
            dado = Z.get('dado')
            if dado and lo < dado[0] < h:
                L.quad(P, u, A(0, dado[0] - lo, 0), dado[1], Z['wsurf'], z); L.quad(P + A(0, dado[0] - lo, 0), u, A(0, h - dado[0], 0), Z['wall'], Z['wsurf'], z)
                L.profile([P + u + A(0, dado[0] - lo, 0), P + A(0, dado[0] - lo, 0)], [(0, .03), (.018, .03), (.022, 0), (.018, -.03), (0, -.03)], dado[2], zone=z)
            else: L.quad(P, u, A(0, h - lo, 0), dado[1] if dado and h <= dado[0] else Z['wall'], Z['wsurf'], z)
            if trims and y0 == 0 and Z.get('base') and s1 - s0 > .06:
                bh, bm = Z['base']; L.profile([P + u, P], [(0, bh), (.010, bh), (.018, bh * .86), (.018, .012), (.026, 0)], bm, zone=z)
            if trims and y1 is None and Z.get('crown') and s1 - s0 > .06:
                ch, cm = Z['crown']; C = A(0, h - lo, 0); L.profile([P + u + C, P + C], [(ch, 0), (ch * .8, -ch * .25), (ch * .3, -ch * .75), (0, -ch)], cm, zone=z)

    def _opening(s, L, zones, ax, p, d, g, top, sill, k, t):
        o = A(1, 0, 0) if ax == 'V' else A(0, 0, 1); dn = norm(d); a = p + d * g; b = p + d * (1 - g)
        for sg in (-1, 1):
            q = (a + b) / 2 + o * sg * .3; w = (a + b) / 2 - o * sg * .3; z = s.zone(q[0], q[2]); Z = s.look(zones, z, s.zone(w[0], w[2]))
            if not Z: continue
            e = [a, b] if (np.cross(b - a, A(0, 1, 0)) @ (o * sg)) > 0 else [b, a]; off = o * sg * t / 2; trim = Z.get('trim', 'paint_white')
            fy = Z.get('floor_y', 0); low = Z.get('panel', Z['wall']) if k == 'half' else Z['wall']
            if top < Z['h']:
                L.quad(e[0] + off + A(0, top, 0), e[1] - e[0], A(0, Z['h'] - top, 0), Z['wall'], Z['wsurf'], z)
                if Z.get('crown'): ch, cm = Z['crown']; C = off + A(0, Z['h'], 0); L.profile([e[1] + C, e[0] + C], [(ch, 0), (ch * .8, -ch * .25), (ch * .3, -ch * .75), (0, -ch)], cm, zone=z)
            if sill > 0:
                L.quad(e[0] + off, e[1] - e[0], A(0, sill, 0), low, Z['wsurf'], z)
                if fy >= 0 and Z.get('base') and k in ('half', 'window'): bh, bm = Z['base']; L.profile([e[1] + off, e[0] + off], [(0, bh), (.010, bh), (.018, bh * .86), (.018, .012), (.026, 0)], bm, zone=z)
            if k in ('door', 'window', 'wide') and Z.get('casing', True):
                w = .085
                for r in (-1, 1): m = (a if r < 0 else b) + dn * r * w / 2 + off; L.box(m - np.abs(dn) * w / 2 - np.abs(o) * .014 + A(0, sill, 0), m + np.abs(dn) * w / 2 + np.abs(o) * .014 + A(0, top, 0), trim, bevel=.006, zone=z, density=.7)
                m = (a + b) / 2 + off; ln = np.linalg.norm(b - a) / 2 + w; L.box(m - np.abs(dn) * ln - np.abs(o) * .014 + A(0, top, 0), m + np.abs(dn) * ln + np.abs(o) * .014 + A(0, top + w, 0), trim, bevel=.006, zone=z, density=.7)
        Z = zones.get(s.zone(*((a + b) / 2 + o * .3)[[0, 2]])) or next(iter(zones.values())); m0, m1 = np.minimum(a, b) - np.abs(o) * t / 2, np.maximum(a, b) + np.abs(o) * t / 2
        rm = Z.get('trim', Z['wall']) if k in ('door', 'window', 'wide') else Z['wall']; ex = m1 - m0
        if top < 8:
            if ax == 'V': L.quad(A(m0[0], top, m0[2]), A(ex[0], 0, 0), A(0, 0, ex[2]), rm, Z['wsurf'])
            else: L.quad(A(m0[0], top, m0[2]), A(ex[0], 0, 0), A(0, 0, ex[2]), rm, Z['wsurf'])
        if k == 'half':     # a capped partition, with a post at each end so it reads as built and not as a slab
            cap = Z.get('cap', Z.get('trim', 'paint_white')); w2 = np.abs(o) * (t / 2 + .012); L.box(m0 * [1, 0, 1] - w2 + np.abs(o) * t / 2 + A(0, sill - .012, 0), m1 * [1, 0, 1] + w2 - np.abs(o) * t / 2 + A(0, sill + .028, 0), cap, Z['wsurf'], bevel=.008, density=.8)
            for r in (a, b): L.box(r - np.abs(dn) * .03 - np.abs(o) * (t / 2 + .014), r + np.abs(dn) * .03 + np.abs(o) * (t / 2 + .014) + A(0, sill + .05, 0), cap, Z['wsurf'], bevel=.008, density=.7)
        elif sill > 0: L.quad(A(m0[0], sill, m1[2]), A(ex[0], 0, 0), A(0, 0, -ex[2]), Z.get('trim', Z['wall']), Z['wsurf'])

    def rects(s, zid):
        """Greedy rectangles covering a zone, never crossing a culling chunk."""
        left = (s.z == zid).copy(); k = int(CHUNK / s.c)
        for h in s.holes: left[h[1]:h[3], h[0]:h[2]] = False
        for j in range(s.nz):
            for i in range(s.nx):
                if not left[j, i]: continue
                i1 = i
                while i1 < s.nx and left[j, i1] and i1 // k == i // k: i1 += 1
                j1 = j
                while j1 < s.nz and left[j1, i:i1].all() and j1 // k == j // k: j1 += 1
                left[j:j1, i:i1] = False; yield i, j, i1, j1

    def _slab(s, L, zid, Z, ceil):
        c = s.c
        for i, j, i1, j1 in s.rects(zid):
            x0, z0, x1, z1 = i * c, j * c, i1 * c, j1 * c; y = Z.get('floor_y', 0)
            if Z.get('floor'): L.quad(A(x0, y, z1), A(x1 - x0, 0, 0), A(0, 0, z0 - z1), Z['floor'], Z['fsurf'], zid)
            if ceil and Z.get('ceil'): L.quad(A(x0, Z['h'], z0), A(x1 - x0, 0, 0), A(0, 0, z1 - z0), Z['ceil'], Z.get('csurf', 'default'), zid)
        # Steps between neighbouring zones that have no wall between them.
        for (di, dj) in ((1, 0), (0, 1)):
            for j in range(s.nz - dj):
                for i in range(s.nx - di):
                    a, b = int(s.z[j, i]), int(s.z[j + dj, i + di])
                    if not a or not b or a == b or zid != a: continue
                    ZA, ZB = L.zdefs[a], L.zdefs[b]
                    if ZA.get('facade') or ZB.get('facade'): continue      # out of doors: whoever leaves such a gap frames it too
                    key = (i + 1, j) if di else (i, j + 1)
                    if (s.V if di else s.H).get(key) in ('wall',): continue
                    p = A(key[0] * c, 0, key[1] * c); e = A(0, 0, c) if di else A(c, 0, 0); o = A(1, 0, 0) if di else A(0, 0, 1)
                    lo, hi, tall, sg = (ZA['h'], ZB['h'], b, 1) if ZA['h'] < ZB['h'] else (ZB['h'], ZA['h'], a, -1)
                    if hi - lo > .01:
                        q, u = (p, e) if np.cross(e, A(0, 1, 0)) @ (o * sg) > 0 else (p + e, -e); L.quad(q + A(0, lo, 0), u, A(0, hi - lo, 0), L.zdefs[tall]['wall'], L.zdefs[tall]['wsurf'], tall)
                    fa, fb = ZA.get('floor_y', 0), ZB.get('floor_y', 0)
                    if abs(fa - fb) > .01:
                        low, sg = (a, -1) if fa < fb else (b, 1); q, u = (p, e) if np.cross(e, A(0, 1, 0)) @ (o * sg) > 0 else (p + e, -e)
                        L.quad(q + A(0, min(fa, fb), 0), u, A(0, abs(fa - fb), 0), L.zdefs[low].get('riser', L.zdefs[low]['wall']), L.zdefs[low]['wsurf'], low)
