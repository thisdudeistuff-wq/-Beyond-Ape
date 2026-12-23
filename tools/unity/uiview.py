"""Draws screen prefabs with Pillow, straight from the object tree, to check a layout without the Editor. python uiview.py OUT.png name..."""
import sys
from PIL import Image, ImageDraw, ImageFont, ImageChops
from uikit import *
import ui as U
SHEETIM = {}; FONT = {}
def rects(n, box):
    """Screen rectangle of a RectTransform inside its parent's rectangle (y down)."""
    u = placed(n); X, Y, W, H = box; a0, a1 = u['m_AnchorMin'], u['m_AnchorMax']; pv, ps, sd = u['m_Pivot'], u['m_AnchoredPosition'], u['m_SizeDelta']; w = (a1[0] - a0[0]) * W + sd[0]; h = (a1[1] - a0[1]) * H + sd[1]
    rx = a0[0] * W + (a1[0] - a0[0]) * W * pv[0] + ps[0]; ry = a0[1] * H + (a1[1] - a0[1]) * H * pv[1] + ps[1]; l = rx - pv[0] * w; b = ry - pv[1] * h; return (X + l, Y + H - b - h, w, h)
def sprite_im(r):
    k = str(r)
    if k not in SHEETIM:
        import re
        for dp, dn, fn in os.walk(full(BASE + '/Art')):
            for f in fn:
                if f.endswith('.meta') and guid(os.path.relpath(os.path.join(dp, f[:-5]), PROJ)) == r.guid:
                    im = Image.open(os.path.join(dp, f[:-5])).convert('RGBA'); t = open(os.path.join(dp, f)).read(); m = re.search(r'name: \S+\n      rect:\n        serializedVersion: 2\n        x: (\d+)\n        y: (\d+)\n        width: (\d+)\n        height: (\d+)\n(?:(?!    - ser).*\n)*?      internalID: %d\n' % r.fileID, t)
                    if m: x, y, w, h = map(int, m.groups()); im = im.crop((x, im.height - y - h, x + w, im.height - y))
                    SHEETIM[k] = im
    return SHEETIM[k]
def tint(im, c, a): L = im.split(); return Image.merge('RGBA', [p.point(lambda v, q=q: int(v * q)) for p, q in zip(L, (*[max(0, min(1, x)) for x in c[:3]], c[3] * a))])
def nine(im, w, h, b, r):
    k = r / b; w, h = max(1, round(w)), max(1, round(h)); q = max(1, round(min(b * k, w / 2, h / 2))); s = im.size[0]; o = Image.new('RGBA', (w, h)); xs, xd = [0, b, s - b, s], [0, q, w - q, w]; ys, yd = xs, [0, q, h - q, h]
    for i in range(3):
        for j in range(3):
            if xd[i + 1] > xd[i] and yd[j + 1] > yd[j]: o.paste(im.crop((xs[i], ys[j], xs[i + 1], ys[j + 1])).resize((xd[i + 1] - xd[i], yd[j + 1] - yd[j]), Image.BILINEAR), (xd[i], yd[j]))
    return o
def font(k, s): return FONT.setdefault((k, round(s, 1)), ImageFont.truetype(full(f'{FT.F}/{FT.FONTS[k][1]}.ttf'), max(4, round(s, 1))))
def width(k, s, t, sp): return font(k, s).getlength(t) + sp * len(t)
def draw(im, n, box, a, log, st):
    if not n.active and n.name not in SHOWALL: return
    R = box if n is st['root'] else rects(n, box); g = n.get('UnityEngine.CanvasGroup'); a *= (g.f.get('m_Alpha', 1) if g and not SHOWALL else 1); x, y, w, h = R; q = n.get('UnityEngine.UI.Image')
    if q and q.f.get('m_Enabled', 1) and q.f['m_Sprite'] and w > 0 and h > 0:
        s = sprite_im(q.f['m_Sprite']); c = q.f['m_Color']; sel = n.get('UnityEngine.UI.Selectable'); aa = .15 if sel and sel.type.endswith('.Selectable') else a
        if q.f.get('m_Type'): t = nine(s, w, h, 34, 34 / q.f['m_PixelsPerUnitMultiplier'])
        else:
            tw, th = w, h
            if q.f.get('m_PreserveAspect'): k = min(w / s.width, h / s.height); tw, th = s.width * k, s.height * k
            t = s.resize((max(1, round(tw)), max(1, round(th))), Image.LANCZOS); x += (w - tw) / 2; y += (h - th) / 2
            if n.scale[0] < 0: t = t.transpose(Image.FLIP_LEFT_RIGHT)
        im.alpha_composite(tint(t, c, aa), (max(0, round(x)), max(0, round(y))))
    t = n.get('TMPro.TMP_Text')
    if t and t.f['m_text']:
        x, y, w, h = R; f = t.f; k = n.kind; s = f['m_fontSize']; sp = lambda s: f['m_characterSpacing'] * s / 100; al = f['m_HorizontalAlignment']; words = f['m_text']; d = ImageDraw.Draw(im); c = tuple(int(max(0, min(1, v)) * 255) for v in f['m_fontColor'][:3]) + (int(f['m_fontColor'][3] * a * 255),)
        def lines(s):
            if not f['m_TextWrappingMode']: return [words]
            o = []
            for p in words.split('\n'):
                l = ''
                for v in p.split(' '):
                    e = (l + ' ' + v).strip()
                    if width(k, s, e, sp(s)) > w and l: o.append(l); l = v
                    else: l = e
                o.append(l)
            return o
        lead = lambda s: s * (LINEH[k] + f.get('m_lineSpacing', 0) / 100)
        if f.get('m_enableAutoSizing'):
            while s > f['m_fontSizeMin'] and (max(width(k, s, l, sp(s)) for l in lines(s)) > w or len(lines(s)) * lead(s) > h + s * .5): s -= .5
        L = lines(s); over = max(width(k, s, l, sp(s)) for l in L) > w + 1 or f['m_TextWrappingMode'] and len(L) * lead(s) > h + s * .4
        if over: log.append(f'{n.name!r}: "{words[:60]}" does not fit {w:.0f}x{h:.0f} at {s}')
        if f['m_TextWrappingMode'] and len(L) * lead(s) > h + s * .4: L = L[:max(1, int((h + s * .4) / lead(s)))]
        y0 = y + ASC[k] * s if f['m_VerticalAlignment'] == 256 else y + h / 2 + CAP[k] * s - (len(L) - 1) * lead(s) / 2
        for i, l in enumerate(L):
            if not f['m_TextWrappingMode'] and f['m_overflowMode'] == 1 and width(k, s, l, sp(s)) > w:
                while l and width(k, s, l + '\u2026', sp(s)) > w: l = l[:-1]
                l += '\u2026'
            lw = width(k, s, l, sp(s)) - sp(s); X = x if al == 1 else x + w - lw if al == 4 else x + (w - lw) / 2; tmp = Image.new('RGBA', im.size) if a < 1 else None
            for ch in l: d.text((X, y0 + i * lead(s)), ch, font=font(k, s), fill=c, anchor='ls'); X += font(k, s).getlength(ch) + sp(s)
    H = n.get('UnityEngine.UI.HorizontalLayoutGroup'); VG = n.get('UnityEngine.UI.VerticalLayoutGroup'); kids = [c for c in n.children if c.active or c.name in SHOWALL]
    if H and kids:
        def pref(c):
            e = c.get('UnityEngine.UI.LayoutElement'); t = c.get('TMPro.TMP_Text'); return e.f['m_PreferredWidth'] if e else width(c.kind, t.f['m_fontSize'], t.f['m_text'], t.f['m_characterSpacing'] * t.f['m_fontSize'] / 100)
        P = [pref(c) for c in kids]; sp = H.f['m_Spacing']; tot = sum(P) + sp * (len(P) - 1); mn = sum(p for p, c in zip(P, kids) if c.get('UnityEngine.UI.LayoutElement')) + sp * (len(P) - 1)
        if tot > R[2]: P = [p if c.get('UnityEngine.UI.LayoutElement') else max(0, R[2] - mn) for p, c in zip(P, kids)]; tot = R[2]
        x = R[0] + (R[2] - tot) / 2 if H.f['m_ChildAlignment'] == 4 else R[0]
        for p, c in zip(P, kids): e = c.get('UnityEngine.UI.LayoutElement'); hh = e.f.get('m_PreferredHeight', c.rect[3] if getattr(c,'rect',None) else 160) if e else c.get('TMPro.TMP_Text').f['m_fontSize'] * LINEH[c.kind]; forced(im, c, (x, R[1] + (R[3] - hh) / 2, p, hh), a, log, st); x += p + sp
        return
    if VG and kids:
        E = [c.get('UnityEngine.UI.LayoutElement').f for c in kids]; sp = VG.f['m_Spacing']; av = R[3] - sp * (len(kids) - 1); lo, hi = sum(e['m_MinHeight'] for e in E), sum(e['m_PreferredHeight'] for e in E); k = np.clip((av - lo) / max(1e-6, hi - lo), 0, 1); y = R[1]
        for c, e in zip(kids, E): q = e['m_MinHeight'] + (e['m_PreferredHeight'] - e['m_MinHeight']) * k; forced(im, c, (R[0], y, R[2], q), a, log, st); y += q + sp
        return
    for c in n.children: draw(im, c, R, a, log, st)
def forced(im, c, r, a, log, st): old, u = c.rect, c.ui; c.rect = r; c.ui = dict(m_AnchorMin=(0, 1), m_AnchorMax=(0, 1), m_AnchoredPosition=(r[0], -r[1]), m_SizeDelta=(r[2], r[3]), m_Pivot=(0, 1)); draw(im, c, (0, 0, *im.size), a, log, st); c.rect, c.ui = old, u
SHOWALL = set()
def shot(root, show=(), hide=()):
    """Render a panel with the named objects switched on or off."""
    was = []
    for n in root.walk():
        if n.name in hide or n.name in show: was.append((n, n.active)); n.active = n.name in show
    log = []; W, H = map(int, root.rect[2:]); im = Image.new('RGBA', (W, H), (70, 74, 70, 255)); draw(im, root, (0, 0, W, H), 1, log, dict(root=root))
    for n, a in was: n.active = a
    return im.convert('RGB'), log
def sheet(ims, cols, path, scale=1.0):
    ims = [i.resize((round(i.width * scale), round(i.height * scale)), Image.LANCZOS) for i in ims]; rows = [ims[i:i + cols] for i in range(0, len(ims), cols)]; W = max(sum(i.width + 8 for i in r) for r in rows); H = sum(max(i.height for i in r) + 8 for r in rows); o = Image.new('RGB', (W, H)); y = 0
    for r in rows:
        x = 0
        for i in r: o.paste(i, (x, y)); x += i.width + 8
        y += max(i.height for i in r) + 8
    o.save(path); print(path, o.size)
