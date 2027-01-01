"""Pictures of things for the shops, drawn straight from their models: a small renderer with a depth buffer and three lamps."""
import numpy as np
from PIL import Image, ImageFilter
def look(yaw, pitch): a, b = np.radians(yaw), np.radians(pitch); Y = np.array([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]]); X = np.array([[1, 0, 0], [0, np.cos(b), -np.sin(b)], [0, np.sin(b), np.cos(b)]]); return X @ Y
LAMPS = [(np.array(d, 'f8') / np.linalg.norm(d), np.array(c)) for d, c in (((-.55, .75, -.6), (1.15, 1.05, .90)), ((.85, .10, -.35), (.34, .42, .58)), ((.2, .5, .9), (.75, .60, .42)))]
def still(parts, size=256, yaw=-35, pitch=18, roll=0, fill=.90, over=2):
    """parts: (points, normals, triangles, colour, shine 0-1, glow), and for a textured one also (uv, picture in linear light, shade of every corner). Seen from -z. Returns a picture with a see-through background."""
    S = size * over; R = look(yaw, pitch); a = np.radians(roll); R = np.array([[np.cos(a), -np.sin(a), 0], [np.sin(a), np.cos(a), 0], [0, 0, 1]]) @ R; Q = [np.asarray(p[0], 'f8') @ R.T for p in parts]; A = np.concatenate(Q); lo, hi = A.min(0), A.max(0); k = fill * S / max(hi[0] - lo[0], hi[1] - lo[1]); c = (lo + hi) / 2; D = np.full((S, S), 1e9); C = np.zeros((S, S, 3)); M = np.zeros((S, S), bool); g = np.random.default_rng(1)
    for q, (_, N, I, flat, shine, glow, *skin) in zip(Q, parts):
        n = np.asarray(N, 'f8') @ R.T; x, y, z = (q[:, 0] - c[0]) * k + S / 2, S / 2 - (q[:, 1] - c[1]) * k, q[:, 2]; flat = np.asarray(flat, 'f8')
        for t in np.asarray(I).reshape(-1, 3):
            X, Y = x[t], y[t]; x0, x1, y0, y1 = int(max(0, X.min())), int(min(S - 1, X.max()) + 1), int(max(0, Y.min())), int(min(S - 1, Y.max()) + 1); d = (Y[1] - Y[2]) * (X[0] - X[2]) + (X[2] - X[1]) * (Y[0] - Y[2])
            if abs(d) < 1e-9 or x1 <= x0 or y1 <= y0: continue
            v, u = np.mgrid[y0:y1, x0:x1] + .5; a = ((Y[1] - Y[2]) * (u - X[2]) + (X[2] - X[1]) * (v - Y[2])) / d; b = ((Y[2] - Y[0]) * (u - X[2]) + (X[0] - X[2]) * (v - Y[2])) / d; e = 1 - a - b; w = a * z[t[0]] + b * z[t[1]] + e * z[t[2]]; on = (a >= -1e-6) & (b >= -1e-6) & (e >= -1e-6) & (w < D[y0:y1, x0:x1])
            if not on.any(): continue
            col = flat
            if skin: W = np.stack([a[on], b[on], e[on]], 1); at = W @ skin[0][t]; im = skin[1]; col = im[(np.floor((1 - at[:, 1]) * im.shape[0]).astype(int)) % im.shape[0], np.floor(at[:, 0] * im.shape[1]).astype(int) % im.shape[1]] * (W @ skin[2][t])[:, None]
            m = a[on, None] * n[t[0]] + b[on, None] * n[t[1]] + e[on, None] * n[t[2]]; m /= np.maximum(np.linalg.norm(m, axis=1, keepdims=True), 1e-9); m = np.where(m[:, 2:3] > .25, -m, m); L = np.full((len(m), 3), .16) * col
            for l, lc in LAMPS: h = l + (0, 0, -1); h = h / np.linalg.norm(h); L = L + col * lc * np.clip(m @ l, 0, 1)[:, None] * (1 - .45 * shine) + lc * (shine * (.35 + .65 * col)) * (np.clip(m @ h, 0, 1) ** (8 + 60 * shine))[:, None] * 1.25
            L = L + col * glow * (.55 + .45 * np.clip(-m[:, 2:3], 0, 1)); D[y0:y1, x0:x1][on] = w[on]; C[y0:y1, x0:x1][on] = L; M[y0:y1, x0:x1][on] = True
    C = 1 - np.exp(-C * 1.35); C = np.clip(C, 0, 1) ** (1 / 2.2); im = Image.fromarray((np.dstack([C, M]) * 255).astype('u1')); im = im.convert('RGBa').resize((size, size), Image.LANCZOS).convert('RGBA')
    halo = Image.new('RGBA', im.size, (0, 0, 0, 0)); sh = im.getchannel('A').filter(ImageFilter.GaussianBlur(size / 42)).point(lambda v: int(v * .55)); halo.putalpha(sh); return Image.alpha_composite(halo, im)
