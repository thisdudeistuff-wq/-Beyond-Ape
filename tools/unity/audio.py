"""Renders every sound from tools/audio/make.py at full quality for Unity: short sounds as WAV, loops as Ogg Vorbis (which loops exactly)."""
import importlib.util, os, subprocess, zlib
from multiprocessing import Pool
import numpy as np
from uy import *
spec = importlib.util.spec_from_file_location('make', os.path.join(ROOT, 'tools', 'audio', 'make.py')); M = importlib.util.module_from_spec(spec); spec.loader.exec_module(M)
for n in ('horror.py', 'dread.py', 'farm.py', 'mine.py', 'play.py', 'real.py', 'party.py'):
    with open(os.path.join(ROOT, 'tools', 'audio', n)) as fh: exec(compile(fh.read(), n, 'exec'), M.__dict__)      # sounds only this version has
FROM = lambda *f: [n for n in [*M.SFX, *M.LOOPS] if {**M.SFX, **M.LOOPS}[n][0].__code__.co_filename in f]; M.NEW = FROM('party.py'); M.MINE = set(FROM('real.py', 'party.py')); A = BASE + '/Art/Audio'
def job(q):
    kind, name = q; M.R = np.random.default_rng(zlib.crc32(name.encode()))
    if kind == 's': f, i, _ = M.SFX[name]; x = M.master(name, f(i)); p = f'{A}/Effects/{name}.wav'; codec = ['-c:a', 'pcm_s16le', '-f', 'wav']
    else: f, d, _ = M.LOOPS[name]; x = M.master_loop(name, f(d)[:int(d * M.SR + 1e-6)]); p = f'{A}/Loops/{name}.ogg'; codec = ['-c:a', 'libvorbis', '-q:a', '8', '-f', 'ogg', '-serial_offset', str(zlib.crc32(name.encode()) & 0xffff)]
    x = np.nan_to_num(np.asarray(x, 'f4')); ch = 1 if x.ndim == 1 else 2; pcm = (np.clip(x, -1, 1) * 32767).astype('<i2').tobytes()
    b = subprocess.run(['ffmpeg', '-v', 'error', '-f', 's16le', '-ar', str(M.SR), '-ac', str(ch), '-i', '-', '-map_metadata', '-1', '-fflags', '+bitexact', '-flags:a', '+bitexact', *codec, '-'], input=pcm, stdout=subprocess.PIPE, check=True).stdout
    if kind == 's': n = len(pcm); import struct; b = b'RIFF' + struct.pack('<I', 36 + n) + b'WAVEfmt ' + struct.pack('<IHHIIHH', 16, 1, ch, M.SR, M.SR * 2 * ch, 2 * ch, 16) + b'data' + struct.pack('<I', n) + pcm
    write(p, b)
    # Effects are decoded up front so they answer instantly; loops stay compressed in memory.
    if kind == 's': meta_audio(p, load=0, fmt=2 if len(x) < 3 * M.SR else 1, quality=.75)
    else: meta_audio(p, load=1, fmt=1, quality=.6)
    return p
def tidy():
    """Sounds that no longer exist must not stay behind."""
    for d, e, names in (('Effects', '.wav', M.SFX), ('Loops', '.ogg', M.LOOPS)):
        for f in os.listdir(full(f'{A}/{d}')):
            b = f[:-5] if f.endswith('.meta') else f
            if b.endswith(e) and b[:-4] not in names: os.remove(full(f'{A}/{d}/{f}'))
def run():
    tidy()
    with Pool(3) as p: return sorted(p.imap_unordered(job, [('s', n) for n in M.SFX] + [('l', n) for n in M.LOOPS], chunksize=2))
def clips():
    out = []
    for d, e in (('Effects', 'wav'), ('Loops', 'ogg')): out += [f'{A}/{d}/{f}' for f in sorted(os.listdir(full(f'{A}/{d}'))) if f.endswith('.' + e)]
    return out
if __name__ == '__main__':
    import sys
    if len(sys.argv) > 1: r = [job(('s' if n in M.SFX else 'l', n)) for n in (M.__dict__['NEW'] if sys.argv[1] == 'new' else sys.argv[1:])]      # only those from party.py, or only these
    else: r = run()
    print(len(r), 'sounds')
