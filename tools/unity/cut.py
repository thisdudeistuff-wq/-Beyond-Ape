"""The ape as plain numbers, for cutting it anywhere while the game runs: the model in parts, and the scan of what is inside. Read by Core/Anatomy.cs. usage: cut.py"""
import struct
import torn as TN
from uy import *
import characters as CH
OUT = f'{BASE}/Art/Meshes/Characters/Cut.bytes'; MARK = 0x54554342
def weld(P): _, inv = np.unique(np.round(P * 2e5).astype('i8'), axis=0, return_inverse=True); return inv.reshape(-1)
def closed(I, w):
    """Which triangles belong to something without a hole in it. Only those tell what is inside."""
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    t = w[I]; e = np.concatenate([t[:, [0, 1]], t[:, [1, 2]], t[:, [2, 0]]]); lab = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (w.max() + 1,) * 2), directed=False)[1]; n = int(w.max()) + 1; k = e[:, 0].astype('i8') * n + e[:, 1]; r = e[:, 1].astype('i8') * n + e[:, 0]
    u, c = np.unique(np.concatenate([k, r]), return_counts=True); f = dict(zip(*np.unique(k, return_counts=True))); g = dict(zip(*np.unique(r, return_counts=True))); bad = np.bincount(lab[e[:, 0]], weights=[f.get(x, 0) != g.get(x, 0) for x in k], minlength=lab.max() + 1); size = np.bincount(lab[e[:, 0]], minlength=lab.max() + 1); ok = bad <= size * .01
    return ok[lab[t[:, 0]]], [(int(size[i] / 3), int(bad[i])) for i in np.argsort(-size) if size[i]]
def opened(s, l):
    """A chest that was torn open, as it hangs: what is seen of it, in the space of the whole model, and which bones it follows."""
    import math
    d = s.h['lods'][l]; out = []; chest = 0; at = np.array(s.bones[0][2])
    def put(P, N, C, U, W, I, inner): out.append((P, N, C, U, W, I, inner))
    z = lambda k: TN.Z[f'{k}{l}']
    for g in ('gaped', 'flapl', 'flapr'):
        I = TN.Z[f'i{l}_{g}'].reshape(-1, 3)[:, ::-1]; use, inv = np.unique(I, return_inverse=True); P = z('p')[use] * [1, 1, -1]; N = z('n')[use] * [1, 1, -1]; W = (z('bi')[use], z('bw')[use]); uv = z('u')[use]
        if g != 'gaped': a = math.radians(118) * (-1 if g == 'flapl' else 1); R = np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]]); h = TN.HINGE[g]; P = (P - h) @ R.T + h; N = N @ R.T; W = (np.zeros((len(use), 4), 'u1'), np.tile(np.array([255, 0, 0, 0], 'u1'), (len(use), 1)))
        put(P, N, z('c')[use], np.c_[uv[:, 0], 1 - uv[:, 1]], W, inv.reshape(-1, 3), 0)
    caps = ['c_' + c for c in TN.PIECES['Opened'][1]] + ['c_flapl+', 'c_flapr+', 'c_heart+']
    for g in caps:
        o, c = d[g]; I = s.I[o:o + c].reshape(-1, 3); k = g[2:-1]; hinge = k in ('flapl', 'flapr'); I = I[:, ::-1]; use, inv = np.unique(I, return_inverse=True); P = s.P[use].astype('f8'); N = s.N[use].astype('f8'); W = (s.si[use], np.round(s.sw[use] * 255).astype('u1'))
        if hinge: a = math.radians(118) * (-1 if k == 'flapl' else 1); R = np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]]); h = TN.HINGE[k]; P = (P - h) @ R.T + h; N = N @ R.T
        if k in TN.HINGE: W = (np.zeros((len(use), 4), 'u1'), np.tile(np.array([255, 0, 0, 0], 'u1'), (len(use), 1)))
        put(P, N, np.zeros((len(use), 4), 'u1'), s.uv[use], W, inv.reshape(-1, 3), 1)
    return out
JOIN = .0905; U_ = 2 ** -.5                                                 # where an arm begins, along it from the shoulder. The same number is in Core/Slice.cs
def part(V, W, I, F, s, lat=.105):
    """Cut triangles exactly where an arm begins. Returns what is on the body's side and what is on the arm's."""
    A = np.array([s * U_, -U_, 0]); q = V[0] - [s * .19, -.19, -.07]; t = q @ A - JOIN; far = np.linalg.norm(q - (q @ A)[:, None] * A, axis=1) > lat; t = np.where(far, -1, t); t = np.where(np.abs(t) < 1e-6, 1e-6, t); up = t[I] > 0; n = up.sum(1); body = [I[n == 0]]; arm = [I[n == 3]]; fb = [F[n == 0]]; fa = [F[n == 3]]; new = {}; add = [[] for _ in V]; ids = []; base = len(V[0]); weldnew = {}
    def mid(a, b):
        if a > b: a, b = b, a
        if (a, b) not in new:
            k = t[a] / (t[a] - t[b]); new[a, b] = base + len(ids); i = tuple(sorted((int(W[a]), int(W[b])))); ids.append(weldnew.setdefault(i, W.max() + 1 + len(weldnew)))
            for j, v in enumerate(V[:4]): add[j].append(v[a] * (1 - k) + v[b] * k)
            w = np.zeros(64); np.add.at(w, V[4][a].astype(int), V[5][a] / max(1, V[5][a].astype(float).sum()) * (1 - k)); np.add.at(w, V[4][b].astype(int), V[5][b] / max(1, V[5][b].astype(float).sum()) * k); o = np.argsort(-w, kind='stable')[:4]; add[4].append(o); add[5].append(np.round(w[o] * 255))
        return new[a, b]
    B, A_, FB, FA = [], [], [], []
    for k in np.where((n == 1) | (n == 2))[0]:
        i = list(map(int, I[k])); one = n[k] == 1; r = next(j for j in range(3) if up[k, j] == one); a, b, c = i[r], i[(r + 1) % 3], i[(r + 2) % 3]; x, y = mid(a, b), mid(a, c); T1 = [(a, x, y)]; T2 = [(x, b, c), (x, c, y)]; (A_ if one else B).extend(T1); (B if one else A_).extend(T2); (FA if one else FB).extend([F[k]]); (FB if one else FA).extend([F[k]] * 2)
    if ids:
        V[:] = [np.concatenate([v, np.array(a).astype(v.dtype) if a else v[:0]]) for v, a in zip(V, add)]; W = np.concatenate([W, ids]); body.append(np.array(B)); arm.append(np.array(A_)); fb.append(np.array(FB)); fa.append(np.array(FA))
    return np.concatenate(body), np.concatenate(fb), np.concatenate(arm), np.concatenate(fa), W
def data():
    b = [struct.pack('<Ii', MARK, 2)]; s = CH.Msh('innards')
    for l in range(3):
        z = lambda k: TN.Z[f'{k}{l}']; P = z('p').astype('f8') * [1, 1, -1]; w = weld(P); I = {g: TN.Z[f'i{l}_{g}'].reshape(-1, 3)[:, ::-1] for g in ('torso', 'head', 'arml', 'armr')}; A = np.concatenate(list(I.values())); ok, info = closed(A, w); print('lod', l, len(A), 'triangles; parts (size, open edges):', info[:14]); k = 0
        V = [P, z('n') * [1, 1, -1], np.c_[z('u')[:, 0], 1 - z('u')[:, 1]], z('c'), z('bi'), z('bw')]; T = []
        for g, i in I.items(): T.append([i, ok[k:k + len(i)]]); k += len(i)
        for i in (0, 1):
            J = []; base = len(V[0])
            for q in opened(s, l):
                if q[6] != i: continue
                J.append(q[5] + base); base += len(q[0]); V = [np.concatenate(x) for x in zip(V, (q[0], q[1], q[3], q[2], q[4][0], q[4][1]))]
            w = np.concatenate([w, weld(V[0][len(w):]) + w.max() + 1]); T.append([np.concatenate(J), np.zeros(sum(map(len, J)), bool)])
        for k, side in ((2, -1), (3, 1)):                                   # T: body, head, left arm, right arm, open body, what is in it
            body, fb, more, fm, w = part(V, w, *T[0], side); less, fl, arm, fa, w = part(V, w, *T[k], side); gap, fg, _, _, w = part(V, w, *T[4], side); T[0] = [np.concatenate([body, less]), np.concatenate([fb, fl])]; T[k] = [np.concatenate([arm, more]), np.concatenate([fa, fm])]; T[4] = [np.concatenate([gap, less]), np.concatenate([fg, fl * 0])]
        from scipy.spatial import cKDTree; from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
        q = cKDTree(V[0]).query_pairs(4e-6, output_type='ndarray'); w = connected_components(coo_matrix((np.ones(len(q)), (q[:, 0], q[:, 1])), (len(V[0]),) * 2), directed=False)[1]      # the same place is the same place, whichever side it was worked out from
        T = [(np.concatenate([i[o > 0], i[~(o > 0)]]), int((o > 0).sum())) for i, o in T]; A = np.concatenate([i[:n] for i, n in T[:4]]); assert not any(b for _, b in closed(A, w)[1]); e = [i[:n] for i, n in T[:4]]; print('   joined', [closed(x, w)[1][:1] for x in e])
        used = np.unique(np.concatenate([t.reshape(-1) for t, _ in T])); to = np.zeros(len(V[0]), 'i8'); to[used] = np.arange(len(used)); V = [v[used] for v in V]; W = np.unique(w[used], return_inverse=True)[1].reshape(-1); assert len(used) < 65536; print('   points', len(used), 'tris', [len(t) for t, _ in T])
        bw = V[5].astype('f8'); bw = bw / bw.sum(1, keepdims=True); o = np.argsort(-bw, 1, 'stable'); bw = np.take_along_axis(bw, o, 1); bi = np.take_along_axis(V[4].astype('i8'), o, 1); N = V[1] / np.maximum(np.linalg.norm(V[1], axis=1, keepdims=True), 1e-9)
        b += [struct.pack('<i', len(used)), V[0].astype('<f4').tobytes(), N.astype('<f4').tobytes(), V[2].astype('<f4').tobytes(), V[3].astype('u1').tobytes(), bi.astype('u1').tobytes(), bw.astype('<f4').tobytes(), W.astype('<u2').tobytes()]
        for t, n in T: b += [struct.pack('<ii', len(t), n), to[t].astype('<u2').tobytes()]
    S = np.load(f'{os.path.dirname(os.path.abspath(__file__))}/chars/inside.npz'); near, tone = S['near'], S['tone']; V3 = lambda a: a.transpose(2, 1, 0, 3).tobytes()      # x runs fastest
    b += [struct.pack('<3i', *near.shape[:3]), struct.pack('<8f', *(S['low'] * 1), float(S['vox']), float(S['first']), *map(float, S['arm'])), struct.pack('<6i', *map(int, S['count']), *map(int, S['sleeve'])), V3(near), V3(tone)]; return b''.join(b)
if __name__ == '__main__': d = data(); write(OUT, d); meta_text(OUT); print(OUT, len(d) // 1000, 'kB')
