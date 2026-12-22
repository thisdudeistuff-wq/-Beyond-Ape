"""Shared helpers for the art pipeline: image IO, OIDN denoising, KTX2 encoding, tileable noise."""
import ctypes, json, os, subprocess, sys, tempfile, time
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
OUT = os.path.join(ROOT, 'client', 'public', 'assets')
CACHE = os.environ.get('ART_CACHE', os.path.join(ROOT, '.art-cache'))
HERE = os.path.dirname(os.path.abspath(__file__))

def srgb2lin(c): c = np.asarray(c, 'f4'); return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def lin2srgb(c): c = np.clip(np.asarray(c, 'f4'), 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)

def load(path, size=None, mode='RGB'):
    im = Image.open(path).convert(mode)
    if size and im.size != (size, size): im = im.resize((size, size), Image.LANCZOS)
    return np.asarray(im, 'f4') / 255

def tex(name, kind, size=1024):
    return load(f'{CACHE}/tex/{name}/{kind}.jpg', size)

def save_png(path, a):
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype('u1')).save(path)

# ---- tileable procedural noise -------------------------------------------------------------------------------
def noise(size, freq, seed=0, octaves=1, gain=0.5):
    """Periodic smooth noise in 0..1."""
    out = np.zeros((size, size), 'f4'); amp = 1; tot = 0
    rng = np.random.default_rng(seed)
    for o in range(octaves):
        f = min(freq * 2 ** o, size)
        g = rng.random((f, f)).astype('f4')
        g = np.pad(g, ((2, 2), (2, 2)), mode='wrap')
        c = (np.arange(size) + 0.5) * f / size + 1.5
        yy, xx = np.meshgrid(c, c, indexing='ij')
        out += amp * ndi.map_coordinates(g, [yy, xx], order=3, mode='nearest', prefilter=False)
        tot += amp; amp *= gain
    return np.clip(out / tot, 0, 1)

def blur(a, s):
    return ndi.gaussian_filter(a, (s, s) + (0,) * (a.ndim - 2), mode='wrap')

def smooth(e0, e1, x): t = np.clip((x - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)

def height_to_normal(h, strength):
    """Height in texels -> OpenGL tangent-space normal, periodic."""
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5 * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5 * strength
    n = np.stack([-dx, dy, np.ones_like(h)], -1)
    return n / np.linalg.norm(n, axis=-1, keepdims=True) * 0.5 + 0.5

def blend_normals(a, b, k=1.0):
    a = a * 2 - 1; b = b * 2 - 1
    n = np.stack([a[..., 0] + b[..., 0] * k, a[..., 1] + b[..., 1] * k, a[..., 2] * np.maximum(b[..., 2], .2)], -1)
    return n / np.linalg.norm(n, axis=-1, keepdims=True) * 0.5 + 0.5

def recolor(img, target, keep=0.35, contrast=1.0):
    """Shift an albedo to a target sRGB mean, keeping its local contrast and part of its hue variation."""
    lum = img @ np.array([.3, .59, .11], 'f4'); m = lum.mean()
    detail = (lum / m - 1) * contrast + 1
    hue = img / np.maximum(lum[..., None], 1e-3); hue = hue / hue.reshape(-1, 3).mean(0)
    return np.clip(np.asarray(target, 'f4') * detail[..., None] * (1 + (hue - 1) * keep), 0, 1)

# ---- OIDN (bundled with bpy) ---------------------------------------------------------------------------------
_oidn = None
def denoise(img, directional=False):
    """Denoise a linear HxWx3 float32 image."""
    global _oidn
    if _oidn is None:
        import scipy
        lib = os.path.join(os.path.dirname(os.path.dirname(scipy.__file__)), 'bpy', 'lib', 'libOpenImageDenoise.so.2')
        o = ctypes.CDLL(lib); P = ctypes.c_void_p; S = ctypes.c_size_t; C = ctypes.c_char_p
        o.oidnNewDevice.restype = P; o.oidnNewDevice.argtypes = [ctypes.c_int]
        o.oidnCommitDevice.argtypes = [P]
        o.oidnNewFilter.restype = P; o.oidnNewFilter.argtypes = [P, C]
        o.oidnNewBuffer.restype = P; o.oidnNewBuffer.argtypes = [P, S]
        o.oidnGetBufferData.restype = P; o.oidnGetBufferData.argtypes = [P]
        o.oidnSetFilterImage.argtypes = [P, C, P, ctypes.c_int, S, S, S, S, S]
        o.oidnSetFilterBool.argtypes = [P, C, ctypes.c_bool]
        for f in ('oidnCommitFilter', 'oidnExecuteFilter', 'oidnReleaseFilter', 'oidnReleaseBuffer'): getattr(o, f).argtypes = [P]
        o.oidnGetDeviceError.argtypes = [P, ctypes.POINTER(C)]; o.oidnGetDeviceError.restype = ctypes.c_int
        d = o.oidnNewDevice(1); o.oidnCommitDevice(d); _oidn = (o, d)
    o, d = _oidn; h, w = img.shape[:2]; n = h * w * 12
    src, dst = o.oidnNewBuffer(d, n), o.oidnNewBuffer(d, n)
    ctypes.memmove(o.oidnGetBufferData(src), np.ascontiguousarray(img, 'f4').ctypes.data, n)
    f = o.oidnNewFilter(d, b'RT')
    o.oidnSetFilterImage(f, b'color', src, 3, w, h, 0, 0, 0); o.oidnSetFilterImage(f, b'output', dst, 3, w, h, 0, 0, 0)
    o.oidnSetFilterBool(f, b'hdr', True)
    o.oidnCommitFilter(f); o.oidnExecuteFilter(f)
    e = ctypes.c_char_p()
    if o.oidnGetDeviceError(d, ctypes.byref(e)): raise RuntimeError(e.value)
    out = np.empty((h, w, 3), 'f4'); ctypes.memmove(out.ctypes.data, o.oidnGetBufferData(dst), n)
    o.oidnReleaseFilter(f); o.oidnReleaseBuffer(src); o.oidnReleaseBuffer(dst)
    return out

# ---- KTX2 ----------------------------------------------------------------------------------------------------
class Encoder:
    """Collects encode jobs and runs them across a few node processes."""
    def __init__(self): self.tmp = tempfile.TemporaryDirectory(); self.jobs = []
    def add(self, out, a, mode='etc1s', srgb=True, normal=False, mips=True, quality=190, rdo=0):
        a = np.clip(a, 0, 1)
        if a.ndim == 2: a = np.repeat(a[..., None], 3, 2)
        if a.shape[2] == 3: a = np.concatenate([a, np.ones(a.shape[:2] + (1,), 'f4')], 2)
        raw = f'{self.tmp.name}/{len(self.jobs)}.raw'; (a * 255 + 0.5).astype('u1').tofile(raw)
        os.makedirs(os.path.dirname(out), exist_ok=True)
        self.jobs.append(dict(raw=raw, w=a.shape[1], h=a.shape[0], out=out, mode=mode, srgb=srgb, normal=normal, mips=mips, quality=quality, rdo=rdo))
    def run(self, procs=4):
        """Encode from a shared queue, cheapest first; RDO is skipped on very large images where it takes minutes."""
        q = []
        for k, j in enumerate(sorted(self.jobs, key=lambda j: j['w'] * j['h'] * (3 if j['mode'] == 'uastc' else 1))):
            if j['w'] * j['h'] > 2 ** 22: j['rdo'] = 0
            p = f'{self.tmp.name}/job{k}.json'; json.dump([j], open(p, 'w')); q.append(p)
        live, bad = [], 0
        while q or live:
            while q and len(live) < procs: live.append(subprocess.Popen(['node', f'{HERE}/encode.mjs', q.pop(0)], cwd=ROOT, stdout=subprocess.DEVNULL))
            for p in live[:]:
                if p.poll() is not None: live.remove(p); bad += p.returncode != 0
            time.sleep(.05)
        if bad: sys.exit(f'{bad} texture encodes failed')
        self.jobs = []
