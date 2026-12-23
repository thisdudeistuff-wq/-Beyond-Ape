"""Makes the two lookup tables ub.py needs from a dump of the compiled scripts:

    python index.py types_full.json package_folder...

types.json    every field of the classes this project puts on objects
scripts.json  the GUID of each package script, read from the packages' own .meta files
"""
import json, os, re, sys
D = json.load(open(sys.argv[1])); here = os.path.dirname(os.path.abspath(__file__)); by = {}
for t, v in D.items():
    if v['kind'] in ('mono', 'so') and not v['abstract'] and not t.startswith('BeyondApe.'): by.setdefault(t.split('.')[-1], []).append(t)
G = {}
for r in sys.argv[2:]:
    for dp, dn, fn in os.walk(r):
        for f in fn:
            if f.endswith('.cs.meta') and f[:-8] in by:
                src = open(os.path.join(dp, f[:-5]), errors='replace').read(); ns = re.findall(r'^\s*namespace ([\w.]+)', src, re.M) or ['']
                for t in by[f[:-8]]:
                    if t.rsplit('.', 1)[0] in ns or '.' not in t: G[t] = re.search(r'guid: (\w+)', open(os.path.join(dp, f)).read())[1]
keep = [t for t in D if t.startswith('BeyondApe.')] + [t for t in D if re.match(r'(UnityEngine\.(UI|EventSystems|InputSystem|Rendering\.Universal|Rendering|XR)\.|TMPro\.|Unity\.(Netcode|XR)\.|UnityEditor\.XR)', t)]
json.dump({t: D[t] for t in sorted(set(keep))}, open(here + '/types.json', 'w'), separators=(',', ':')); json.dump(dict(sorted(G.items())), open(here + '/scripts.json', 'w'), indent=0); print(len(keep), 'types', len(G), 'package scripts')
