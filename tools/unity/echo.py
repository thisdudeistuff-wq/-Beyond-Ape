"""How far it is from any point of a map to the nearest wall, for the water: its shader follows reflected rays through this until they meet something.
One byte a voxel. The file: magic, size in voxels (x, y, z), size of a voxel, low corner, the longest distance a byte can hold, then the distances (x fastest, then y, then z)."""
import struct
import numpy as np
from levels import Lvl
def field(name, step=None, reach=4.):
    from scipy.ndimage import distance_transform_edt
    L = Lvl(name); W = L.h['water']
    if not W: return None
    P, I, s, _ = L.col(); step = step or (.25 if L.W < 80 else .3); far = 15; lo = np.array([max(-1, min(w['x0'] for w in W) - far), min(w['y'] for w in W) - .4, max(-1, L.D - max(w['z1'] for w in W) - far)]); hi = np.array([min(L.W + 1, max(w['x1'] for w in W) + far), min(P[:, 1].max(), max(w['y'] for w in W) + 13) + .5, min(L.D + 1, L.D - min(w['z0'] for w in W) + far)])
    n = np.ceil((hi - lo) / step).astype(int); on = np.zeros(n, bool); T = P[I]; T = T[(T.min(1) < hi).all(1) & (T.max(1) > lo).all(1)]
    # Water only ever sends rays upwards, and those never meet anything that faces up. Leaving floors out lets a low ray cross them in a few long jumps.
    u = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); area = np.linalg.norm(u, axis=1); ny = u[:, 1] / np.maximum(area, 1e-9); low = np.abs(T[:, :, 1]).max(1) < .3; ny *= np.sign((ny * area)[low].sum() or 1); T = T[ny < .7]
    # Points all over every triangle, closer together than half a voxel.
    a, b, c = T[:, 0], T[:, 1], T[:, 2]; k = np.ceil(np.maximum(np.maximum(np.linalg.norm(b - a, axis=1), np.linalg.norm(c - a, axis=1)), np.linalg.norm(c - b, axis=1)) / (step * .45)).astype(int) + 1
    for m in np.unique(k):
        t = T[k == m]; u, v = np.meshgrid(np.arange(m + 1), np.arange(m + 1)); q = u + v <= m; u, v = u[q] / m, v[q] / m
        for part in np.array_split(t, max(1, len(t) * len(u) // 4_000_000 + 1)):
            p = part[:, 0, None] * (1 - u - v)[None, :, None] + part[:, 1, None] * u[None, :, None] + part[:, 2, None] * v[None, :, None]; j = np.floor((p - lo) / step).astype(int).reshape(-1, 3); j = j[((j >= 0) & (j < n)).all(1)]; on[tuple(j.T)] = True
    d = distance_transform_edt(~on, sampling=step); return struct.pack('<I3if3ff', 0x4f484345, *map(int, n), step, *map(float, lo), reach) + np.clip(np.round(d / reach * 255), 0, 255).astype('u1').transpose(2, 1, 0).tobytes()
if __name__ == '__main__':
    import sys, time
    for n in sys.argv[1:] or ('lobby', 'yellow', 'pipes', 'baths', 'sandbox', 'sanctuary', 'party', 'simon', 'street', 'lava', 'kitchen', 'lair', 'harvest'): t = time.time(); b = field(n); h = struct.unpack('<I3if3ff', b[:36]); print(n, h[1:], len(b) // 1000, 'kB', round(time.time() - t, 1), 's', round(np.mean(np.frombuffer(b, 'u1', offset=36) == 0), 3))
