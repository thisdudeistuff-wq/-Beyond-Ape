"""Checks the finished project the way the Editor would when it opens it: ids, references, scripts, fields and object trees.

Needs PACKAGE_IDS (json: asset id -> path, made by index.py's `ids` from the package cache) for references into Unity's packages.
"""
import collections, json, os, re, sys
from uy import PROJ, full
HERE = os.path.dirname(os.path.abspath(__file__)); TYPES = json.load(open(HERE + '/types.json')); PKG = json.load(open(os.environ['PACKAGE_IDS'])); bad = collections.Counter(); shown = collections.Counter(); n = collections.Counter()
def err(kind, msg):
    bad[kind] += 1
    if shown[kind] < 12: shown[kind] += 1; print(f'  {kind}: {msg}')
BUILTIN = re.compile(r'0000000000000000[0def]000000000000000')
REF = re.compile(r'\{fileID: (-?\d+)(?:, guid: (\w{32}), type: (\d))?\}'); DOC = re.compile(r'^--- !u!(\d+) &(-?\d+)( stripped)?$', re.M)
CLASS = {1: 'GameObject', 4: 'Transform', 224: 'RectTransform', 20: 'Camera', 23: 'MeshRenderer', 33: 'MeshFilter', 54: 'Rigidbody', 64: 'MeshCollider', 65: 'BoxCollider', 81: 'AudioListener', 82: 'AudioSource', 108: 'Light', 114: 'MonoBehaviour', 135: 'SphereCollider', 136: 'CapsuleCollider', 137: 'SkinnedMeshRenderer', 167: 'AudioReverbZone', 169: 'AudioLowPassFilter', 205: 'LODGroup', 215: 'ReflectionProbe', 222: 'CanvasRenderer', 223: 'Canvas', 225: 'CanvasGroup', 43: 'Mesh', 21: 'Material', 28: 'Texture2D', 213: 'Sprite', 83: 'AudioClip', 134: 'PhysicsMaterial', 49: 'TextAsset', 48: 'Shader', 128: 'Font'}
KIN = dict(MeshRenderer=['Renderer'], SkinnedMeshRenderer=['Renderer'], BoxCollider=['Collider'], MeshCollider=['Collider'], SphereCollider=['Collider'], CapsuleCollider=['Collider'], RectTransform=['Transform'], Texture2D=['Texture'])
def is_a(k, want):
    short = want.split('.')[-1]; return short in ('Object', 'Component', 'Behaviour') or k in (want, short) or short in KIN.get(k, []) or want in TYPES.get(k, {}).get('bases', []) or (want in ('UnityEngine.MonoBehaviour', 'UnityEngine.ScriptableObject') and k in TYPES)

# ---- every file and its .meta
ids, files = {}, {}
for dp, dn, fn in os.walk(full('Assets')):
    for x in dn + [f for f in fn if not f.endswith('.meta')]:
        p = os.path.relpath(os.path.join(dp, x), PROJ); m = full(p) + '.meta'
        if not os.path.exists(m): err('no .meta', p); continue
        t = open(m, encoding='utf-8').read(); g = re.search(r'^guid: ([0-9a-f]{32})$', t, re.M)
        if not g: err('bad .meta', p); continue
        if g[1] in ids: err('same id twice', f'{p} and {ids[g[1]]}')
        if g[1] in PKG: err('id already used by a package', p)
        ids[g[1]] = p; files[p] = t; n['assets'] += 1
    for f in fn:
        if f.endswith('.meta') and not os.path.exists(os.path.join(dp, f[:-5])): err('.meta without a file', f)
# ---- documents inside YAML assets
class Doc: __slots__ = ('cls', 'id', 'strip', 'text')
docs = {}
def load(p):
    if p in docs: return docs[p]
    t = open(full(p), encoding='utf-8').read(); o = {}; ms = list(DOC.finditer(t))
    for a, b in zip(ms, ms[1:] + [None]):
        d = Doc(); d.cls, d.id, d.strip, d.text = int(a[1]), int(a[2]), bool(a[3]), t[a.end() + 1:b.start() if b else len(t)]
        if d.id in o: err('same object id twice', f'{p} {d.id}')
        o[d.id] = d
    docs[p] = o; return o
YAML = [p for p in ids.values() if p.endswith(('.prefab', '.unity', '.asset', '.mat', '.physicMaterial'))]
for p in YAML: load(p)
for f in sorted(os.listdir(full('ProjectSettings'))):
    if f.endswith('.asset') and open(full('ProjectSettings/' + f), encoding='utf-8').read(5) == '%YAML': YAML.append('ProjectSettings/' + f); load('ProjectSettings/' + f)
script = {g: os.path.basename(p)[:-3] for g, p in ids.items() if p.endswith('.cs')}
def cls_of(guid_):
    """Full class name of a script, ours or a package's."""
    if guid_ in script: c = [k for k in TYPES if k.startswith('BeyondApe.') and k.split('.')[-1] == script[guid_] and '+' not in k]; return c[0] if c else None
    return PKGCLASS.get(guid_)
PKGCLASS = {g: c for c, g in json.load(open(HERE + '/scripts.json')).items()}
def what(p, i, seen=()):
    """What object `i` of asset `p` is: a class name, or None when there is no such object."""
    if p.endswith(('.prefab', '.unity', '.asset', '.mat', '.physicMaterial')):
        d = load(p).get(i)
        if d is None:
            for q in load(p).values():                                    # an object inside a prefab placed in this prefab
                if q.cls == 1001: g = re.search(r'm_SourcePrefab: .*guid: (\w+)', q.text)[1]; r = what(ids[g], i ^ q.id) if g in ids else None
                else: r = None
                if r: return r
            return None
        if d.cls == 114: s = re.search(r'm_Script: \{fileID: 11500000, guid: (\w+)', d.text); return (cls_of(s[1]) or 'unknown script ' + s[1]) if s else None
        return CLASS.get(d.cls, str(d.cls))
    m = files[p]; e = p.rsplit('.', 1)[-1].lower()
    if e in ('png', 'jpg'): return 'Texture2D' if i == 2800000 else 'Sprite' if (i == 21300000 and 'spriteMode: 1' in m) or f'internalID: {i}\n' in m else None
    return {('wav', 8300000): 'AudioClip', ('ogg', 8300000): 'AudioClip', ('shader', 4800000): 'Shader', ('cs', 11500000): 'MonoScript', ('bytes', 4900000): 'TextAsset', ('txt', 4900000): 'TextAsset', ('ttf', 12800000): 'Font', ('inputactions', -944628639613478452): 'InputActionAsset', ('shadergraph', -6465566751694194690): 'Shader', ('shadergraph', 4800000): 'Shader'}.get((e, i))
def check_ref(p, at, i, g):
    """Every reference must lead somewhere. Returns the class it leads to."""
    if i == 0 and not g: return None
    if not g:
        r = what(p, i); n['references inside files'] += 1
        if not r: err('dangling reference', f'{p} {at} -> {i}')
        return r
    if BUILTIN.fullmatch(g): return '*'
    n['references between files'] += 1
    if g in ids: r = 'Prefab' if i == 100100000 else what(ids[g], i)
    elif g in PKG: return '*'
    else: r = None; err('missing asset', f'{p} {at} -> {g}'); return None
    if not r: err('missing object', f'{p} {at} -> {ids[g]} {i}')
    return r
FIELD = re.compile(r'^  (\w[\w ]*):(.*)$')
def fields_of(t):
    F = {}
    for b in [t] + TYPES[t]['bases']:
        if b in TYPES and isinstance(TYPES[b].get('fields'), list):
            for q in TYPES[b]['fields']: F.setdefault(q[0], q)
    return F
for p in YAML:
    D = docs[p]
    for d in D.values():
        flat = re.sub(r',\n\s+type:', ', type:', d.text); cls = None; F = None
        if d.cls == 114:
            s = re.search(r'm_Script: \{fileID: (-?\d+)(?:, guid: (\w+))?', d.text)
            if not s or not s[2]: err('missing script', f'{p} {d.id}'); continue
            cls = cls_of(s[2]); n['components from scripts'] += 1
            if s[2] not in ids and s[2] not in PKG: err('missing script', f'{p} {d.id} {s[2]}'); continue
            if s[2] in script and not cls: err('file name is not the class name', f'{p} {script[s[2]]}'); continue
            F = fields_of(cls) if cls in TYPES else None
        top = None
        for line in flat.split('\n'):
            m = FIELD.match(line)
            if m and not line.startswith('  - '): top = m[1]
            if F is not None and m and not line.startswith('  - ') and not top.startswith(('m_ObjectHide', 'm_Corr', 'm_Prefab', 'm_GameObject', 'm_Enabled', 'm_EditorHide', 'm_Script', 'm_Name', 'm_EditorClass')) and top not in F and cls.startswith('BeyondApe'): err('field the script does not have', f'{p} {cls}.{top}')
            for r in REF.finditer(line):
                if top == 'm_CorrespondingSourceObject' and d.strip: src = check_ref(p, top, int(r[1]), r[2]); continue
                k = check_ref(p, f'{cls or CLASS.get(d.cls, d.cls)}.{top}', int(r[1]), r[2])
                q = F.get(top) if F else None
                if q and q[3] == 'obj' and k and k not in ('*', 'Prefab') and not is_a(k, q[1]): err('wrong kind of object', f'{p} {cls}.{top} wants {q[1]}, has {k}')
        if d.strip: continue
        if d.cls == 1:
            comps = [int(x) for x in re.findall(r'component: \{fileID: (-?\d+)\}', d.text)]; n['objects'] += 1
            for c in comps:
                if c in D and f'm_GameObject: {{fileID: {d.id}}}' not in D[c].text: err('component belongs to another object', f'{p} {d.id}')
            have = {CLASS.get(D[c].cls) if D[c].cls != 114 else (cls_of(re.search(r'guid: (\w+)', re.search(r'm_Script: .*', D[c].text)[0])[1])) for c in comps if c in D}
            for h in list(have):
                for r in (TYPES.get(h, {}) or {}).get('req', []):
                    if not any(r == x or r.split('.')[-1] == x or x in TYPES and r in TYPES[x]['bases'] or r.split('.')[-1] in KIN.get(x, []) for x in have if x): err('needs another component', f'{p} {h} wants {r}')
        if d.cls in (4, 224):
            for c in re.findall(r'  - \{fileID: (-?\d+)\}', re.search(r'm_Children:(.*?)\n  m_Father', d.text, re.S)[1]):
                c = int(c); q = D.get(c)
                if q and not q.strip and f'm_Father: {{fileID: {d.id}}}' not in q.text: err('child has another parent', f'{p} {c}')
                if q and q.strip: i = int(re.search(r'm_PrefabInstance: \{fileID: (-?\d+)\}', q.text)[1]); assert f'm_TransformParent: {{fileID: {d.id}}}' in D[i].text or err('placed prefab has another parent', f'{p} {i}') is None
            f = int(re.search(r'm_Father: \{fileID: (-?\d+)\}', d.text)[1])
            if f and f not in D: err('no parent', f'{p} {d.id}')
        if d.cls == 1001:
            g = re.search(r'm_SourcePrefab: .*guid: (\w+)', d.text)[1]; n['placed prefabs'] += 1
            for t, path in re.findall(r'- target: \{fileID: (-?\d+), guid: \w+, type: 3\}\n      propertyPath: (.*)', d.text):
                k = what(ids[g], int(t))
                if not k: err('override of an object that is not there', f'{p} {path}')
                elif k in TYPES and path.split('.')[0] not in fields_of(k) and not path.startswith('m_Enabled'): err('override of a field that is not there', f'{p} {k}.{path}')
# ---- materials: keywords must agree with the tick boxes and lists they belong to, or Unity may switch them off again
SH = {}
for g, p in ids.items():
    if not p.endswith('.shader') or 'BeyondApe' not in p: continue
    for m in re.finditer(r'\[(\w+)\(([^\]]*)\)\]', open(full(p), encoding='utf-8').read()):
        if not re.fullmatch(r'[A-Za-z0-9_. ]+(, *[A-Za-z0-9_. ]+)*', m[2]) or (m[1] == 'Header' and ',' in m[2]): err('symbols in a shader property label (Unity then rejects the whole shader)', f'{p}: {m[0]}')
    s = open(full(p), encoding='utf-8').read(); q = s[s.index('Properties'):s.index('SubShader')]
    SH[g] = ({m[2]: ['', m[1]] for m in re.finditer(r'\[Toggle\((\w+)\)\][^\n]*?(\w+)\("', q)} | {m[2]: [f'{m[2]}_{x.strip()}'.upper() for x in m[1].split(',')] for m in re.finditer(r'\[KeywordEnum\(([^)]*)\)\][^\n]*?(\w+)\("', q)},
             {m[1]: float(m[2]) for m in re.finditer(r'(\w+)\("[^"]*", *(?:Float|Range\([^)]*\))\) *= *([\d.-]+)', q)})
for p in (p for p in ids.values() if p.endswith('.mat')):
    s = open(full(p), encoding='utf-8').read(); g = re.search(r'm_Shader: \{fileID: -?\d+(?:, guid: (\w+))?', s)[1]
    if g not in SH: continue
    sets, val = SH[g]; val = val | {k: float(v) for k, v in re.findall(r'^    - (\w+): ([\d.eE+-]+)$', s[s.index('m_Floats'):s.index('m_Colors')], re.M)}; n['materials'] += 1
    on = set(re.findall(r'^  - (\w+)$', s[s.index('m_ValidKeywords'):s.index('m_InvalidKeywords')], re.M)); want = {v[int(val.get(k, 0))] for k, v in sets.items()} - {''}
    if on != want: err('keywords and tick boxes disagree', f'{p} {sorted(on)} {sorted(want)}')
# ---- screens: a RectTransform that hangs on something that is not one is placed by its anchored position. Unity ignores x and y of m_LocalPosition there, so without it a screen sits at 0, 0
def pair(t, k): m = re.search(rf'^  {k}: \{{x: ([^,]+), y: ([^,}}]+)', t, re.M); return float(m[1]), float(m[2])
def rect(p, i):
    """Is object `i` of asset `p` a RectTransform?"""
    return i != 0 and what(p, i) == 'RectTransform'
for p in YAML:
    D = docs[p]
    for d in D.values():
        if d.cls == 224 and not d.strip and not rect(p, int(re.search(r'm_Father: \{fileID: (-?\d+)\}', d.text)[1])):
            a, b = pair(d.text, 'm_AnchoredPosition'), pair(d.text, 'm_LocalPosition'); n['free-standing screens'] += 1
            if max(abs(a[0] - b[0]), abs(a[1] - b[1])) > 1e-4: err('screen that Unity would move', f'{p} {d.id}: anchored at {a}, local {b}')
        if d.cls == 1001:
            q = ids[re.search(r'm_SourcePrefab: .*guid: (\w+)', d.text)[1]]; v = collections.defaultdict(dict)
            for t, k, x in re.findall(r'- target: \{fileID: (-?\d+), guid: \w+, type: 3\}\n      propertyPath: (m_(?:AnchoredPosition|LocalPosition)\.[xy])\n      value: (\S+)', d.text): v[int(t)][k] = float(x)
            if rect(p, int(re.search(r'm_TransformParent: \{fileID: (-?\d+)\}', d.text)[1])): continue
            for t, x in v.items():
                if what(q, t) != 'RectTransform': continue
                n['free-standing screens'] += 1
                if any(abs(x.get('m_AnchoredPosition.' + c, 0) - x.get('m_LocalPosition.' + c, 0)) > 1e-4 for c in 'xy'): err('screen that Unity would move', f'{p}: {q} {x}')
# ---- C# names, assemblies and settings
for g, c in script.items():
    p = ids[g]; t = open(full(p), encoding='utf-8').read()
    for m in re.finditer(r'(?:class|struct) (\w+) *: *[^{]*\b(?:MonoBehaviour|NetworkBehaviour|ScriptableObject)\b', t):
        if m[1] != c and not TYPES.get('BeyondApe.' + m[1], {}).get('abstract'): err('component class in a file with another name', f'{p}: {m[1]}')
# Names Unity calls by itself. A component must not use them for anything else: Unity logs "Start() can not take parameters".
MAGIC = {**{k: ('',) for k in 'Awake Start Update LateUpdate FixedUpdate OnEnable OnDisable OnDestroy Reset OnValidate OnGUI OnApplicationQuit OnBecameVisible OnBecameInvisible'.split()}, 'OnApplicationPause': ('bool',), 'OnApplicationFocus': ('bool',), 'OnTriggerEnter': ('Collider', ''), 'OnTriggerExit': ('Collider', ''), 'OnTriggerStay': ('Collider', ''), 'OnCollisionEnter': ('Collision', ''), 'OnCollisionExit': ('Collision', ''), 'OnCollisionStay': ('Collision', ''), 'OnAudioFilterRead': ('float[] int',)}
for g, c in script.items():
    p = ids[g]; t = open(full(p), encoding='utf-8').read()
    if not re.search(r'class \w+ *: *[^{]*\b(?:MonoBehaviour|NetworkBehaviour|UIBehaviour|MonsterBody|PuzzlePart)\b', t): continue
    for m in re.finditer(r'\b((?:static )?)(?:void|IEnumerator) (\w+)\(([^()]*)\)', t):
        if m[2] in MAGIC and (m[1] or ' '.join(q.strip().rsplit(' ', 1)[0] for q in m[3].split(',') if q.strip()) not in MAGIC[m[2]]): err('a name Unity keeps for itself', f'{p}: {m[2]}({m[3]})')
# Something has to pull the player down: either the rig's Rigidbody or the arm solver, and never both. Without it you hang in the air, just out of reach of the floor.
own = re.search(r'^--- !u!54 .*?m_UseGravity: (\d)', open(full('Assets/BeyondApe/Prefabs/App.prefab')).read(), re.S | re.M)[1] == '1'; falls = 'Solver.Fall(' in open(full('Assets/BeyondApe/Scripts/Runtime/Player/PlayerRig.cs')).read()
if own == falls: err('the player needs exactly one source of gravity', f'Rigidbody {own}, arm solver {falls}')
# Every sound a script names has to exist: by itself, or as a numbered set.
clips = {re.sub(r'\.(wav|ogg)$', '', os.path.basename(p)) for p in ids.values() if '/Art/Audio/' in p}; clips |= {c[:-1] for c in clips if c.endswith('0')}; SURFACES = set(re.findall(r'"(\w+)"', re.search(r'string\[\] On = [^;]*', open(full('Assets/BeyondApe/Scripts/Runtime/Audio/Footfall.cs')).read())[0])) - {'bounce'}; assert SURFACES, 'surface names'
for p in (q for q in ids.values() if q.startswith('Assets/BeyondApe/Scripts/Runtime/') and q.endswith('.cs')):
    for m in re.finditer(r'Sound\.(?:Ui|Play|Loop)\(((?:[^(),"]|"[^"]*"|\([^()]*\))*)', open(full(p), encoding='utf-8').read()):
        for q in re.findall(r'(?<![=+] )(?<!== )"([a-z]\w+)"(?! \+)', m[1]): n['sounds named'] += 1; (q in clips or q.endswith('_') and (all(q + w in clips for w in SURFACES) or sum(c.startswith(q) for c in clips) == dict(simon_=13, trick_=7).get(q))) or err('no such sound', f'{p}: {q}')
for a in (p for p in ids.values() if p.endswith('.asmdef')): json.load(open(full(a)))
lock = json.load(open(full('Packages/packages-lock.json')))['dependencies']; man = json.load(open(full('Packages/manifest.json')))['dependencies']
for k, v in man.items():
    if lock.get(k, {}).get('version') != v: err('package versions disagree', k)
for k, v in lock.items():
    for q in v.get('dependencies', {}):
        if q not in lock: err('package dependency missing', f'{k} needs {q}')
used = {m for p in YAML for d in docs[p].values() for m in re.findall(r'guid: (\w{32})', d.text)} & set(PKG)
for g in used:
    m = re.search(r'(com\.unity\.[\w.-]+?)(?:@|/)', PKG[g] + '/')
    if m and m[1] not in lock: err('asset from a package that is not installed', PKG[g])
print(', '.join(f'{v} {k}' for k, v in n.items())); print('PROJECT OK' if not bad else f'{sum(bad.values())} PROBLEMS {dict(bad)}'); sys.exit(bool(bad))
