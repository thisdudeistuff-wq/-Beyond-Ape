"""The screens of the Night Market and the mine: the Outfitter, the Vault, the mod shop, the Crusher, the chess tables, and the Mods page of the wrist menu."""
from uikit import *
COINC, TUNE, TRICK, ARCH = 'ffd257', 'f0c430', 'ff6ad5', '63d8ea'
def money(u, x, y, amber=True):
    """A balance in the corner, right-aligned."""
    if amber: u.icon('amber', x, y - 2, 46, AMBER)
    else: u.picture('Coin', x - 24, y - 25, 48, 48, 'Coin')
    return u.text('0', x - 36, y, 52, ACCENT if amber else COINC, 'Head', 'right', max=250, fit=.6, name='Amber' if amber else 'Coins')

def outfit():
    u = Ui('Outfit Screen', (1500, 900), 3.2, 'OutfitScreen'); S = u.script; u.text('Outfitter', 40, 62, 62, kind='Head'); S.set(amber=money(u, u.w - 62, 62), coins=money(u, u.w - 372, 62, False)); S.set(tabs=u.choice(('Pickaxes', 'Backpacks', 'The mine', 'Paint', 'Checkmates'), 40, 116, 900, 70, 31, 10)); cells = []; cw, ch = 290, 322
    for i in range(6):
        x, y = 40 + i % 3 * (cw + 10), 206 + i // 3 * (ch + 10); c = u.card(f'Ware {i + 1}', x, y, cw, ch, 16)
        with u.inside(c.node): cells.append(dict(cell=c, picture=u.picture('Pick1', x + cw / 2 - 98, y + 14, 196, 196), name=u.text('Rusty Pick', x + cw / 2, y + 238, 32, kind='Head', align='center', max=cw - 24, fit=.6, name='Name'), amber=u.icon('amber', x + 34, y + 284, 30, AMBER, 'Amber'), tick=u.icon('check', x + 34, y + 284, 30, GOOD, 'Owned'), state=u.text('In use', x + cw / 2 + 8, y + 285, 30, DIM, align='center', max=cw - 90, fit=.7, name='State')))
    X, W = 970, u.w - 970 - 40; b = u.box(X, 116, W, u.h - 156, CARD, 18, LINE, name='Detail'); F, V, B = [], [], []
    with u.inside(b.node):
        pic = u.picture('Pick2', X + W / 2 - 118, 126, 236, 236); t = u.text('Silver Pick', X + 30, 388, 50, kind='Head', max=W - 60, fit=.6, name='Title'); r = u.text('Common', X + 30, 430, 27, ACCENT, max=W - 60, fit=.7, name='Kind'); bl = u.wrap('A few words about it.', X + 30, 470, W - 60, 27, DIM, lines=2, name='Blurb')
        for i in range(3): y = 556 + i * 48; F.append(u.text('Mining power', X + 30, y, 26, DIM, max=W * .5, name=f'Fact {i + 1}')); V.append(u.text('1.6', X + W - 30, y, 28, align='right', max=W * .5, fit=.7, name=f'Value {i + 1}')); B.append(u.bar(X + 30, y + 17, W - 60, 7, OFF, ACCENT, name=f'Bar {i + 1}'))
        with u.group('Cost', X + 30, 702, 230, 60) as cost: am = u.icon('amber', X + 50, 730, 40, AMBER, 'Amber'); co = u.picture('Coin', X + 29, 709, 42, 42, 'Coin'); pr = u.text('150', X + 82, 731, 46, ACCENT, 'Head', max=160, name='Price')
        ms = u.text('', X + W - 30, 731, 27, BAD, align='right', max=270, fit=.6, name='Missing'); buy = u.button('Buy', X + 30, 768, W - 60, 78, 'main', 40)
    S.set(cells=cells, picture=pic, title=t, rarity=r, blurb=bl, facts=F, values=V, bars=B, cost=cost, priceAmber=am, priceCoin=co, price=pr, missing=ms, buy=buy, pictures=[PC.picture(n) for n in [f'Pick{i}' for i in range(1, 7)] + [f'Pack{i}' for i in range(1, 6)] + [f'Gallery{i}' for i in range(1, 4)] + [f'Paint{i}' for i in range(1, 6)] + [f'Mate{i}' for i in range(2, 8)]]); return u

def coins():
    u = Ui('Coin Screen', (1320, 850), 2.8, 'CoinScreen', bg='14110a'); u.text('The Vault', 40, 64, 62, COINC, 'Head'); u.text('You have', u.w - 330, 66, 28, DIM, align='right'); P = []; cw = (u.w - 80 - 36) / 4
    for i in range(4):
        x, y = 40 + i * (cw + 12), 124; c = u.card(f'Pack {i + 1}', x, y, cw, 490, 18)
        with u.inside(c.node): u.picture(f'Coins{i + 1}', x + 16, y + 18, cw - 32, 230); P.append(dict(cell=c, name=u.text('A Handful', x + cw / 2, y + 282, 32, DIM, align='center', max=cw - 20, fit=.7, name='Name'), coins=u.text('250', x + cw / 2, y + 348, 74, COINC, 'Head', 'center', max=cw - 20, fit=.6, name='Amount'), price=u.text('Not for sale yet', x + cw / 2, y + 442, 30, align='center', max=cw - 20, fit=.6, name='Price'))); u.box(x + 20, y + 400, cw - 40, 3, LINE, 1, name='Line')
    n = u.wrap('Coins buy paint, special clothes and mod menus. They never make you stronger in a match.', 40, 660, u.w - 80, 29, TEXT, lines=2, name='Notice'); t = u.button('Free test Coins', 40, 736, 420, 80, 'main', 36, name='Test Coins'); u.script.set(balance=money(u, u.w - 60, 64, False), notice=n, packs=P, test=t); return u

TIERS = (('Tinkerer', TUNE, 'Small changes to yourself', ('Longer arms', 'Higher jumps', 'Glowing trail', 'Night eyes')), ('Trickster', TRICK, 'All of Tinkerer, and the air is yours', ('Steps in the air', 'Moon gravity', 'Sticky hands', 'Extra speed')), ('Architect', ARCH, 'All of Trickster, and no limits', ('Fly', 'Grapple', 'Draw in the air', 'Walk through walls')))
def modshop():
    u = Ui('Mod Shop Screen', (1400, 840), 3.0, 'ModShopScreen', bg='100e14'); u.text('Mod menus', 40, 62, 62, kind='Head'); C_ = []; cw = (u.w - 80 - 36) / 3
    for i, (n, col, line, does) in enumerate(TIERS):
        x, y = 40 + i * (cw + 18), 122; b = u.box(x, y, cw, 610, CARD, 18, col, name=n)
        with u.inside(b.node):
            u.box(x + 14, y + 14, cw - 28, 96, col, 12, a=.16, name='Band'); u.text(n, x + cw / 2, y + 64, 56, col, 'Head', 'center', max=cw - 40); u.wrap(line, x + cw / 2, y + 146, cw - 48, 26, DIM, 32, align='center', lines=2, name='Line')
            for j, d in enumerate(does): u.box(x + 30, y + 214 + j * 50, 14, 14, col, 3 if i == 2 else 7, name='Mark'); u.text(d, x + 60, y + 222 + j * 50, 31, max=cw - 80, fit=.7)
            co = u.picture('Coin', x + 28, y + 424, 46, 46, 'Coin'); p = u.text('400', x + 86, y + 448, 48, ACCENT, 'Head', max=170, name='Price'); s = u.text('', x + cw - 26, y + 449, 25, DIM, align='right', max=cw - 60, fit=.6, name='State'); C_.append(dict(coin=co, price=p, state=s, buy=u.button('Buy', x + 24, y + 502, cw - 48, 84, 'main', 38)))
    u.text('They work in the lobby and in the sandbox. Never in Be the Monster, and never on an expedition.', 40, u.h - 52, 28, DIM, max=u.w - 80, fit=.7); u.script.set(balance=money(u, u.w - 62, 62, False), cards=C_); return u

ORES = ('Coal', 'Copper', 'Silver', 'Gold', 'Sapphire', 'Ruby')
def crusher():
    u = Ui('Crusher Screen', (900, 640), 1.34, 'CrusherScreen', bg='13100a'); S = u.script; u.text('The Crusher', 34, 54, 50, kind='Head'); R = []; S.set(load=u.text('0 of 12', u.w - 34, 54, 44, align='right', max=300, fit=.7, name='Load'), fill=u.bar(34, 96, u.w - 68, 16, OFF, ACCENT, name='Backpack', at=.4))
    for j, s in enumerate(('Small', 'Medium', 'Large')): u.text(s, 254 + j * 74, 140, 20, DIM, align='center', max=72, name=s)
    for i, o in enumerate(ORES): y = 184 + i * 56; R.append(dict(picture=u.picture(f'Ore{i + 1}', 32, y - 25, 50, 50, o), name=u.text(o, 92, y, 31, max=130, fit=.7, name='Name'), counts=[u.text('0', 254 + j * 74, y, 33, align='center', max=70, name='Count') for j in range(3)]))
    b = u.box(450, 132, u.w - 484, 364, CARD, 16, LINE, name='Pays'); x = 450 + (u.w - 484) / 2
    with u.inside(b.node): u.text('Worth', x, 180, 32, DIM, align='center'); u.icon('amber', x - 92, 270, 76, AMBER); w = u.text('0', x - 34, 272, 92, ACCENT, 'Head', max=210, fit=.5, name='Amber'); xp = u.text('and 0 XP', x, 362, 34, align='center', max=330, name='XP'); u.text('Everything in your backpack', x, 446, 25, DIM, align='center', max=360, fit=.7)
    with u.group('Working', 34, 512, u.w - 68, 40, active=False) as g: d = u.bar(34, 524, u.w - 68, 20, OFF, AMBER, name='Progress', at=.4)
    S.set(rows=R, worth=w, xp=xp, working=g, done=d, line=u.text('Pull the lever', u.w / 2, 590, 40, ACCENT, 'Head', 'center', max=u.w - 60, name='Line')); return u

def chess():
    u = Ui('Chess Screen', (900, 660), 1.16, 'ChessScreen'); S = u.script; S.set(title=u.text('Chess', 34, 54, 50, kind='Head'), moves=u.text('', u.w - 34, 56, 30, DIM, align='right', max=260, name='Moves')); N, T_, SIT = [], [], []; w = (u.w - 68 - 16) / 2
    for i, (n, c, k) in enumerate((('White', 'f3e6cc', '2a241b'), ('Black', '1a1512', 'd8c9ad'))):
        x = 34 + i * (w + 16); b = u.box(x, 104, w, 210, CARD, 16, LINE, name=n); 
        with u.inside(b.node): T_.append(u.edge(x, 104, w, 210, ACCENT, 16, 'Turn')); u.box(x + 20, 126, 62, 62, c, 12, '6a6250', name='Color'); u.icon('crown', x + 51, 156, 40, k); N.append(u.text('Empty chair', x + 100, 158, 36, max=w - 120, fit=.6, name='Name')); SIT.append(u.button('Play ' + n.lower(), x + 20, 220, w - 40, 72, size=32))
    S.set(names=N, turns=T_, sit=SIT, line=u.text('Take a chair to play', u.w / 2, 362, 38, ACCENT, 'Head', 'center', max=u.w - 60, fit=.6, name='Line'))
    with u.group('Becomes', 34, 404, u.w - 68, 64, active=False) as g: u.text('A pawn turns into a', 34, 436, 28, DIM, max=290); S.set(wish=u.choice(('Queen', 'Rook', 'Bishop', 'Knight'), 330, 408, u.w - 364, 56, 27))
    S.set(becomes=g, caretaker=u.button('Play the Caretaker', 34, 480, u.w - 68, 74, 'main', 34, sub='A computer player', name='Caretaker'), draw=u.button('Offer a draw', 34, 480, w, 70, size=30, name='Draw'), resign=u.button('Give up', 34 + w + 16, 480, w, 70, 'danger', 30, name='Give Up'), again=u.button('Play again', 34, 480, u.w - 68, 74, 'main', 34, name='Again'), leave=u.button('Leave', 34, 566, u.w - 68, 62, size=30)); S.set(shows=u.button('Checkmates', u.w - 264, 24, 230, 62, 'main', 30, icon='crown', name='Checkmates'))
    with u.group('Shop', 0, 0, u.w, u.h, active=False) as g:
        b = u.box(0, 0, u.w, u.h, '14110d', 22, LINE, name='Cover')
        with u.inside(b.node):
            u.text('How you win', 34, 54, 46, kind='Head', max=420); am, co = money(u, u.w - 40, 56), money(u, u.w - 250, 56, False); pic = u.picture('Mate1', 58, 112, 300, 300); back = u.button('Back', 34, 424, 168, 72, size=32, name='Before'); ahead = u.button('Next', 214, 424, 168, 72, size=32, name='After')
            X, W = 412, u.w - 412 - 34; n = u.text('The Long Fall', X, 142, 46, kind='Head', max=W, fit=.6, name='Show'); l = u.wrap('The king goes down, and everybody hears it.', X, 196, W, 29, DIM, lines=3, name='Words'); p = u.text('Yours', X, 330, 40, ACCENT, 'Head', max=W, fit=.6, name='Price'); nt = u.text('', X, 384, 26, DIM, max=W, fit=.6, name='Note'); w = u.button('Watch it here', X, 424, W, 72, size=32, name='Watch')
            buy = u.button('Use it', 34, 512, u.w - 68, 76, 'main', 36, name='Take'); cl = u.button('Back to the game', 34, 600, u.w - 68, 48, size=26, name='Close')
    S.set(shop=g, shopAmber=am, shopCoins=co, shopPicture=pic, before=back, after=ahead, shopName=n, shopLine=l, shopPrice=p, shopNote=nt, watch=w, take=buy, close=cl, pictures=[PC.picture(f'Mate{i}') for i in range(1, 8)]); return u
def plate(name, w, h, size, k):
    """What a lock says about itself: a small sign without a background, made to lie on its iron plate."""
    def make(): u = Ui(name, (w, h), size, 'LockPlate', press=False, bg=None); u.icon('lock', w * .5 - k * 1.95, h * .30, k * 1.0, 'ffb04a', 'Mark'); t = u.text('LOCKED', w * .5 + k * .45, h * .30, k, 'ffb04a', 'Head', 'center', max=w * .62, fit=.6, name='Title'); l = u.text('Level 4 and 520 amber', w * .5, h * .72, k * .62, TEXT, 'Label', 'center', max=w * .92, fit=.5, name='Line'); u.script.set(title=t, line=l); return u
    return make
def mods(u, X, Y, W, H):
    """A part for everybody, and the three official menus. The first of those is a workshop panel, the second a wheel of neon, the third a blueprint."""
    n = u.at; v = n.comp('ModMenu'); SW = [None] * 12; looks = []; tw = 224; cols = (TUNE, TRICK, ARCH)
    v.set(tiers=dict(options=[u.button(t, X + i * (tw + 8), Y, tw, 62, size=30, name=t) for i, t in enumerate(['Spawn'] + [t[0] for t in TIERS])]), allOff=u.button('All off', X + W - 128, Y, 128, 62, size=26, name='All Off'), lit=[rgba(c) for c in cols]); y0, h0 = Y + 78, H - 78
    with u.group('Tinkerer Look') as a:                       # rows of heavy switches on a steel plate
        u.box(X, y0, W, h0, '2a2612', 12, '7a661c', name='Plate'); [u.box(X + dx, y0 + dy, 16, 16, '8a7836', 8, name='Bolt') for dx in (14, W - 30) for dy in (14, h0 - 30)]
        for k in range(4):
            y = y0 + 40 + k * ((h0 - 70) / 4); hh = (h0 - 70) / 4 - 14; b = u.button('', X + 48, y, W - 96, hh, 'card', name=TIERS[0][3][k])
            with u.inside(b.node): u.text(TIERS[0][3][k], X + 80, y + hh / 2, 44, kind='Head', max=W * .5, fit=.7, name='Name'); hp = u.text('', X + W * .56, y + hh / 2, 25, DIM, max=W * .16, name='Help'); lamp = u.box(X + W - 330, y + hh / 2 - 24, 48, 48, OFF, 24, '7a661c', name='Lamp'); st = u.text('Off', X + W - 80, y + hh / 2, 44, ACCENT, 'Head', 'right', max=170, name='State')
            SW[k] = dict(button=b, state=st, help=hp, lamp=lamp)
    with u.group('Trickster Look', active=False) as b_:         # four round neon buttons
        u.box(X, y0, W, h0, '1d0f22', 30, '7a2a68', name='Night'); d = min(h0 - 150, W / 4 - 26); gap = (W - 4 * d) / 5
        for k in range(4):
            x = X + gap + k * (d + gap); y = y0 + 44 + (34 if k % 2 else 0); b = u.button('', x, y, d, d, 'card', r=d / 2, name=TIERS[1][3][k])
            with u.inside(b.node): lamp = u.sliced(u.node('Ring', x - 7, y - 7, d + 14, d + 14), 'edge', (d + 14) / 2, rgba(TRICK), 0); u.words(u.node('Name', x + 14, y + d * .28, d - 28, d * .34), TIERS[1][3][k], 34, TEXT, 'Head', 'center', wrap=True, lead=38, middle=True); st = u.text('Off', x + d / 2, y + d * .76, 34, TRICK, 'Head', 'center', max=d - 40, name='State')
            hp = u.wrap('', x + d / 2, y + d + 36, d + gap * .8, 22, 'c79abc', 27, align='center', lines=2, name='Help'); SW[4 + k] = dict(button=b, state=st, help=hp, lamp=lamp)
    with u.group('Architect Look', active=False) as c_:          # a drawing on blue paper
        u.box(X, y0, W, h0, '0a2a40', 4, '2f86b0', name='Paper'); [u.box(X + i * W / 16, y0 + 3, 2, h0 - 6, '2f86b0', 0, a=.18, name='Grid') for i in range(1, 16)]; [u.box(X + 3, y0 + i * h0 / 9, W - 6, 2, '2f86b0', 0, a=.18, name='Grid') for i in range(1, 9)]
        for k in range(4):
            w, h = (W - 60) / 2, (h0 - 60) / 2; x, y = X + 20 + k % 2 * (w + 20), y0 + 20 + k // 2 * (h + 20); b = u.button('', x, y, w, h, 'card', r=4, name=TIERS[2][3][k])
            with u.inside(b.node): u.text(f'{k + 1}', x + 24, y + 40, 30, ARCH, max=40, name='Number'); u.text(TIERS[2][3][k], x + 60, y + 42, 42, kind='Head', max=w - 80, fit=.7, name='Name'); hp = u.text('', x + 24, y + 98, 27, 'a8d6ea', max=w - 40, fit=.7, name='Help'); lamp = u.box(x + 24, y + h - 40, w - 170, 12, OFF, 6, name='Lamp'); st = u.text('Off', x + w - 26, y + h - 34, 40, ARCH, 'Head', 'right', max=110, name='State')
            SW[8 + k] = dict(button=b, state=st, help=hp, lamp=lamp)
    with u.group('Spawn Look', active=False) as sp:          # free for everybody: every ore, every backpack
        O, B = [], []; cw = (W - 5 * 10) / 6; y = y0 + 4; u.text('Ore', X, y + 20, 38, kind='Head', name='Ore Title'); sz = u.choice(('Small', 'Medium', 'Large'), X + 110, y - 5, 480, 46, 26); u.text('Free for everyone', X + W, y + 20, 25, DIM, align='right', max=W * .5, name='Free')
        for i, n in enumerate(ORES):
            x = X + i * (cw + 10); b = u.button('', x, y + 46, cw, 178, 'card', name=n); O.append(b)
            with u.inside(b.node): u.picture(f'Ore{i + 1}', x + cw / 2 - 58, y + 54, 116, 116, 'Picture'); u.text(n, x + cw / 2, y + 196, 26, align='center', max=cw - 14, fit=.6, name='Name')
        y += 246; bw = (W - 4 * 10) / 5; u.text('Bookbags', X, y + 20, 38, kind='Head', name='Bag Title'); tip = u.text('Grab a bag, then let go behind your shoulder to wear it', X + W, y + 20, 25, DIM, align='right', max=W - 230, fit=.7, name='Tip')
        for i, (n, h) in enumerate((('Small', 20), ('Medium', 40), ('Large', 70), ('Advanced', 110), ('Deep Miner\u2019s', 160))):
            x = X + i * (bw + 10); b = u.button('', x, y + 46, bw, 212, 'card', name=f'{n} Bag'); B.append(b)
            with u.inside(b.node): u.picture(f'Pack{i + 1}', x + bw / 2 - 66, y + 50, 132, 132, 'Picture'); u.text(n, x + bw / 2, y + 200, 29, kind='Head', align='center', max=bw - 16, fit=.6, name='Name'); u.text(f'Holds {h}', x + bw / 2, y + 234, 23, DIM, align='center', max=bw - 16, name='Holds')
        y += 272; bare = u.button('Take bag off', X, y, 250, 68, size=30, name='Bag Off'); clear = u.button('Clear my things', X + 260, y, 280, 68, size=30, name='Clear'); more = u.wrap('More mods are sold at the mod shop in the Night Market.', X + 566, y + 20, W - 570, 24, DIM, 28, lines=2, name='More')
    with u.group('Off Here', active=False) as of: u.icon('lock', X + W / 2, Y + 220, 92, BAD); u.text('Switched off here', X + W / 2, Y + 324, 54, kind='Head', align='center'); why = u.text('Mod menus work in the lobby and in the sandbox', X + W / 2, Y + 390, 34, DIM, align='center', max=W - 40, fit=.7, name='Why')
    v.set(looks=[a, b_, c_], switches=SW, spawn=sp, elsewhere=of, why=why, sizes=sz, ores=O, bags=B, bare=bare, clear=clear, tip=tip, more=more)
