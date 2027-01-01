"""Every screen of the game, as prefabs."""
from uikit import *
import shops as SH
FOLDER = BASE + '/Prefabs/UI'
FURS = 12; REASONS = ['Harassment', 'Cheating or exploiting', 'Inappropriate behaviour', 'Voice chat abuse', 'Something else']
WORLD, FRONT = 0, 5                  # layers: Default for screens in the world, UI for what follows the player

# ================================================================================================ the troop list
def troop(u, x, y, w, h, compact):
    root = u.node('Troop', x, y, w, h); L = root.comp('TroopList'); rh = h / 12.6; f = rh * .52; cx = lambda k: x + w * k; R = []
    rank, name, lvl, esc, stat, act = cx(.035), cx(.10), cx(.45 if compact else .415), cx(.52), cx(.56 if compact else .61), cx(.70 if compact else .755); hy = y + rh * .3
    with u.inside(root):
        with u.group('List', x, y, w, h) as lst:
            T = dict(color=DIM, space=2); s = f * .66; u.text('#', rank, hy, s, align='center', **T); u.text('PLAYER', name, hy, s, **T); u.text('LEVEL', lvl, hy, s, align='center', **T); u.text('STATUS', stat, hy, s, **T)
            if not compact: u.text('ESCAPES', esc, hy, s, align='center', **T)
            for i in range(12):
                Y = y + rh * .62 + i * rh; my = Y + rh / 2; b = u.box(x, Y + 3, w, rh - 6, EMPTY, 10, LINE, name=f'Row {i + 1}'); b.line.set(m_Enabled=0); r = dict(back=b, edge=b.line)
                with u.inside(b.node):
                    r['rank'] = u.text(str(i + 1), rank, my, f, FAINT, 'Head', 'center', max=w * .06, name='Rank')
                    line = u.node('Who', name, my - f * .75, lvl - name - f * 1.1, f * 1.5); line.comp('HorizontalLayoutGroup', m_Spacing=round(f * .25, 1), m_ChildAlignment=3, m_ChildControlWidth=1, m_ChildControlHeight=1, m_ChildForceExpandWidth=0, m_ChildForceExpandHeight=0)
                    with u.inside(line):
                        def tag(k, c, nm, on=False): q = u.icon(k, name + f, my, f * .85, c, nm); d = q.node.rect[2]; q.node.active = on; q.node.comp('LayoutElement', m_MinWidth=d, m_MinHeight=d, m_PreferredWidth=d, m_PreferredHeight=d); return q
                        r['leader'] = tag('crown', ACCENT, 'Leader'); r['mate'] = tag('people', INFO, 'Party'); r['name'] = u.text('Open spot', name, my, f, FAINT, max=200, name='Name'); r['voice'] = tag('mic', GOOD, 'Voice', True); r['voice'].set(m_Enabled=0)
                    with u.group('Filled', x, Y, w, rh, active=False) as g:
                        r['filled'] = g; r['level'] = u.text('1', lvl, my, f, kind='Head', align='center', max=w * .08, name='Level'); r['escapes'] = None if compact else u.text('0', esc, my, f, align='center', max=w * .1, name='Escapes'); r['dot'] = u.icon('dot', stat + f * .2, my, f * .9, DIM, 'Dot'); r['status'] = u.text('In the lobby', stat + f * .65, my, f * .86, DIM, max=act - stat - f, name='Status'); r['you'] = u.text('You', x + w - 18, my, f * .86, ACCENT, align='right', max=w * .15, name='You')
                        bw = (x + w - act - 10) / (2.5 if compact else 2.75); bh = rh - 14; by = Y + 7
                        with u.group('Buttons', act, by, x + w - act, bh) as g2: r['buttons'] = g2; r['mute'] = u.button('', act, by, bw * .62, bh, icon='mic', size=f * .9, name='Mute'); r['more'] = u.button('', act + bw * .68, by, bw * .62, bh, icon='plus', size=f * .9, name='More'); r['report'] = u.button('Report', act + bw * 1.36, by, x + w - 8 - act - bw * 1.36, bh, 'danger', f * .8, 'flag')
                R.append(r)
        if not compact: y -= 64; h += 64      # the heading above the list is hidden while a dialog is open
        k = h / 760
        with u.group('Reason', x, y, w, h, active=False) as pr:
            rt = u.text('Report', x, y + 34 * k, 58 * k, kind='Head', max=w); u.text('What happened?', x, y + 96 * k, 34 * k, DIM); rb = [u.button(l, x, y + (138 + i * 92) * k, w, 78 * k, size=38 * k) for i, l in enumerate(REASONS)]; rc = u.button('Cancel', x, y + h - 84 * k, w * .32, 78 * k, size=34 * k, icon='back')
        with u.group('Confirm', x, y, w, h, active=False) as pc:
            u.text('Send this report?', x, y + 34 * k, 58 * k, kind='Head'); u.box(x, y + 100 * k, w, 170 * k, CARD, 16, LINE); cn = u.text('Player', x + 34 * k, y + 154 * k, 46 * k, max=w - 60 * k); cr = u.text('Reason', x + 34 * k, y + 214 * k, 36 * k, BAD, max=w - 60 * k); u.wrap('The report is saved with the lobby code and the time. You will stop hearing this player, and they are not told who reported them.', x, y + 326 * k, w, 31 * k, lines=4)
            cs = u.button('Send report', x, y + h - 116 * k, w * .58, 100 * k, 'danger', 42 * k, 'flag'); cb = u.button('Go back', x + w * .62, y + h - 116 * k, w * .38, 100 * k, size=38 * k)
        with u.group('Sent', x, y, w, h, active=False) as ps:
            u.icon('check', x + w / 2, y + 190 * k, 130 * k, GOOD); u.text('Report sent', x + w / 2, y + 330 * k, 60 * k, kind='Head', align='center'); st = u.wrap('Thank you.', x + w / 2, y + 400 * k, w * .9, 34 * k, align='center', lines=2); sb = u.button('Back to the list', x + w * .25, y + h - 130 * k, w * .5, 96 * k, size=38 * k)
        with u.group('Manage', x, y, w, h, active=False) as pm:
            who = u.text('Player', x, y + 34 * k, 58 * k, kind='Head', max=w); facts = u.text('Level 1', x, y + 98 * k, 32 * k, DIM, max=w); m = [u.button(l, x, y + (140 + 96 * i) * k, w, 82 * k, d, 38 * k, ic) for i, (l, ic, d) in enumerate((('Invite to party', 'people', 'plain'), ('Mute for me', 'muted', 'plain'), ('Report', 'flag', 'danger'), ('Make leader', 'crown', 'plain'), ('Remove from lobby', 'cross', 'danger')))]; mb = u.button('Back', x, y + h - 84 * k, w * .32, 78 * k, size=34 * k, icon='back')
    return L.set(list=lst, reasons=pr, confirm=pc, sent=ps, manage=pm, rows=R, reasonTitle=rt, reasonButtons=rb, reasonBack=rc, confirmName=cn, confirmReason=cr, confirmSend=cs, confirmBack=cb, sentText=st, sentBack=sb, who=who, facts=facts, invite=m[0], muteMe=m[1], reportMe=m[2], promote=m[3], remove=m[4], manageBack=mb, mic=PC.icon('icon_mic'), muted=PC.icon('icon_muted'), flag=PC.icon('icon_flag'), check=PC.icon('icon_check'))

def board():
    u = Ui('Troop Board', (1480, 968), 3.7, 'TroopBoard')
    with u.group('Top', 0, 0, u.w, 112) as top:
        u.text('Who\u2019s here', 44, 62, 66, kind='Head'); n = u.text('1 of 12', 420, 66, 40, DIM, max=240, name='Count'); code = u.text('APE123', u.w - 44, 60, 72, ACCENT, 'Head', 'right', space=8, max=420, fit=.6, name='Code'); kind = u.text('Private lobby', u.w - 490, 44, 32, DIM, align='right', max=430, name='Kind'); why = u.text('', u.w - 490, 86, 24, DIM, align='right', max=560, fit=.7, name='Why')
    u.script.set(top=top, count=n, code=code, kind=kind, why=why, list=troop(u, 40, 112, u.w - 80, u.h - 142, False)); return u

def vote():
    """Where to next and how scary: in front of every player while a vote runs."""
    u = Ui('Vote Screen', (1240, 838), 1.16, 'VoteScreen', order=42, over=True, layer=FRONT, bga=.97); X, W = 36, u.w - 72; u.text('Where to next?', X, 58, 58, kind='Head'); voted = u.text('0 of 1 voted', u.w - 236, 58, 34, DIM, align='right', max=300, name='Voted'); sec = u.text('30', u.w - 164, 58, 68, ACCENT, 'Head', 'center', max=120, name='Seconds'); shut = u.button('', u.w - 104, 22, 72, 72, icon='cross', size=32, name='Close', silent=1)
    left = u.bar(X, 110, W, 14, OFF, ACCENT, name='Time Left', at=.99); cw = (W - 32) / 3; M = []
    for i, (p, t, m) in enumerate((('MapYellowHalls', 'Yellow Halls', 'The Lank'), ('MapPipeworks', 'Pipeworks', 'The Hark'), ('MapDrownedBaths', 'Drowned Baths', 'The Bather'))):
        x, y = X + i * (cw + 16), 144; c = u.card(t, x, y, cw, 424, 18)
        with u.inside(c.node):
            pic = u.picture(p, x + 10, y + 10, cw - 20, 178); pic.set(m_PreserveAspect=0); u.box(x + 10, y + 182, cw - 20, 6, MAPS[i], 3); q = dict(card=c, picture=pic, title=u.text(t, x + 22, y + 224, 35, kind='Head', max=cw - 150, name='Title'), votes=u.text('2 votes', x + cw - 20, y + 224, 34, ACCENT, align='right', max=130, name='Votes'), monster=u.text(m, x + 22, y + 266, 28, MAPS[i], max=cw - 40, name='Monster'), blurb=u.wrap('What to expect there.', x + 22, y + 304, cw - 42, 24, lead=29, lines=3, name='Blurb')); V = []; g = (cw - 44) / 12
            for k in range(12):
                ring = u.icon('dot', x + 22 + g * (k + .5), y + 398, 41, TEXT, f'Voter {k + 1}')
                with u.inside(ring.node): V.append(u.icon('dot', x + 22 + g * (k + .5), y + 398, 33, '6b5038', 'Fur'))
            q['voters'] = V; M.append(q)
    u.text('How scary?', X, 604, 34, DIM); L = [u.button(t, X + i * (cw + 16), 632, cw, 94, size=38, sub='A gentler start', name=t) for i, t in enumerate(('Uneasy', 'Dreadful', 'Nightmare'))]
    say = u.text('Pick a map and how scary it gets. Most votes win.', X, 782, 32, max=W - 300, name='Say'); stop = u.button('Cancel vote', u.w - 36 - 260, 748, 260, 68, 'danger', 32)
    u.script.set(seconds=sec, voted=voted, say=say, left=left, maps=M, levels=L, close=shut, cancel=stop); return u

RED = 'c4281c'
BEASTS = (('BeastHowler', 'The Howler', ('grab', 'throw', 'punch')), ('BeastSkulk', 'The Skulk', ('cut', 'blade', 'grab')))
MODES = (('HuntOne', 'One Player'), ('HuntTwo', 'Two Players'), ('HuntInfection', 'Infection'), ('HuntShapeshifter', 'Shapeshifter'))
def form_screen():
    """In the keeper's room of the Night House: which monster you turn into when it picks you."""
    u = Ui('Form Screen', (1560, 900), 3.2, 'FormScreen', bg='120c0a'); X, W = 44, u.w - 88; S = u.script; u.icon('claw', X + 34, 60, 70, RED, 'Claw'); u.text('If it picks you', X + 90, 60, 62, kind='Head', max=640, name='Heading'); u.text('Which one do you turn into?', X + W, 60, 36, 'e88a72', align='right', max=640, name='Step'); u.box(X, 108, W, 4, '4a1812', 2, name='Line'); bw = 640; gap = 28; x0 = (u.w - 2 * bw - gap) / 2; Q = []
    for i, (pic, t, ics) in enumerate(BEASTS):
        x, y = x0 + i * (bw + gap), 130; c = u.card(t, x, y, bw, 644, 18); d = dict(card=c)
        with u.inside(c.node):
            q = u.picture(pic, x + 10, y + 10, bw - 20, 262); q.set(m_PreserveAspect=0); u.box(x + 10, y + 267, bw - 20, 6, RED, 3); d['picture'] = q
            with u.group('Locked', x + 10, y + 10, bw - 20, 257, active=False) as lk: u.box(x + bw / 2 - 166, y + 192, 332, 60, '0e0f0b', 30, ACCENT, .92, name='Needs'); u.icon('lock', x + bw / 2 - 122, y + 221, 38, ACCENT, 'Padlock'); d['needs'] = u.text('Reach level 10', x + bw / 2 + 22, y + 222, 36, ACCENT, 'Head', 'center', max=250, name='Level')
            d['locked'] = lk; d['title'] = u.text(t, x + 22, y + 304, 44, kind='Head', max=bw - 40, name='Title'); d['line'] = u.text('It remembers how to climb.', x + 22, y + 346, 27, 'e88a72', max=bw - 40, fit=.7, name='Line'); A, B = [], []
            with u.group('Facts', x, y + 366, bw, 276) as fc:
                fc.comp('CanvasGroup', m_Interactable=0, m_BlocksRaycasts=0)
                for j, ic in enumerate(ics): yy = y + 399 + j * 58; u.icon(ic, x + 44, yy, 44, TEXT, f'Move {j + 1}'); A.append(u.text('Grab', x + 82, yy - 11, 28, kind='Head', max=bw - 90, name=f'Name {j + 1}')); B.append(u.text('Touch them and squeeze the grip', x + 82, yy + 16, 24, DIM, max=bw - 98, fit=.7, name=f'What {j + 1}'))
                u.icon('check', x + 44, y + 577, 26, GOOD, 'Good'); d['strong'] = u.text('Good at everything', x + 82, y + 577, 25, GOOD, max=bw - 90, fit=.7, name='Strong'); u.icon('cross', x + 44, y + 612, 22, BAD, 'Bad'); d['weak'] = u.text('Has to get close to hurt anyone', x + 82, y + 612, 25, BAD, max=bw - 90, fit=.7, name='Weak')
            d.update(facts=fc.get('UnityEngine.CanvasGroup'), moves=A, does=B); Q.append(d)
    S.set(beasts=Q, level=u.text('Level 1', X, 826, 44, ACCENT, 'Head', max=200, name='Level'), xp=u.bar(X + 210, 803, W - 210, 22, OFF, ACCENT, name='XP', at=.3), next=u.text('160 XP to level 2. The Skulk unlocks at level 10.', X + 210, 852, 30, DIM, max=W - 210, name='Next')); return u

def hunt_hud():
    """Low in the view while a hunt gathers or runs."""
    u = Ui('Hunt Hud', (1000, 250), .74, 'HuntHud', order=58, over=True, layer=FRONT, bg=None, press=False); g = u.root.comp('CanvasGroup', m_Alpha=0, m_Interactable=0, m_BlocksRaycasts=0); b = u.box(130, 0, 740, 64, '0e0f0b', 32, '3a2a22', .84, name='Strip'); line = u.text('5 apes left', 162, 32, 32, max=560, name='Line'); clock = u.text('7:00', 842, 32, 42, ACCENT, 'Head', 'right', max=130, name='Clock'); cards = u.node('Moves', 0, 84, u.w, 160); cards.comp('HorizontalLayoutGroup', m_Spacing=14, m_ChildAlignment=4, m_ChildControlWidth=1, m_ChildControlHeight=1, m_ChildForceExpandWidth=0, m_ChildForceExpandHeight=1); P = []
    with u.inside(cards):
        for i, (ic, t) in enumerate((('grab', 'Grab'), ('throw', 'Throw'), ('punch', 'Punch'), ('mask', 'Disguise'))):
            x, y, w = 7 + i * 250, 84, 236; q = u.box(x, y, w, 160, '160f0d', 18, LINE, .86, name=t); n = q.node; n.comp('LayoutElement', m_MinWidth=w, m_PreferredWidth=w); cg = n.comp('CanvasGroup', m_Interactable=0, m_BlocksRaycasts=0)
            with u.inside(n): k = u.icon(ic, x + 44, y + 48, 56, TEXT); P.append(dict(group=cg, back=q, edge=q.line, icon=k, wait=u.text('', x + w - 18, y + 48, 46, ACCENT, 'Head', 'right', max=100, name='Wait'), title=u.text(t, x + 16, y + 100, 30, max=w - 30, fit=.7, name='Title'), key=u.text('Grip and trigger', x + 16, y + 128, 23, DIM, max=w - 30, fit=.6, name='Key'), charge=u.bar(x + 14, y + 145, w - 28, 7, OFF, RED, name='Charge', at=1)))
    cards.active = False; ch = u.node('Chances', 440, 76, 120, 30, active=False)
    with u.inside(ch): pips = [u.icon('dot', 464 + i * 36, 91, 30, ACCENT, f'Chance {i + 1}') for i in range(3)]
    hu = u.node('Health', 300, 78, 400, 30); hurt = hu.comp('CanvasGroup', m_Alpha=0, m_Interactable=0, m_BlocksRaycasts=0)
    with u.inside(hu): bar = u.bar(300, 84, 400, 16, OFF, BAD, name='Health', at=1); blood = bar.get('UnityEngine.UI.Image')
    u.script.set(canvas=u.canvas, all=g, cards=cards, strip=b, line=line, clock=clock, moves=P, hurt=hurt, health=bar, blood=blood, chances=ch, pips=pips, pictures=[PC.icon('icon_' + ic) for b in BEASTS for ic in b[2]]); return u

def door_tally():
    """The votes for one door, hanging in the doorway. Returns (panel, number, word)."""
    u = Ui('Votes', (460, 340), 1.7, None, order=2, bg='0e0f0b', bga=.72, r=46, rim=False, press=False); return u, u.text('0', 230, 136, 210, ACCENT, 'Head', 'center', max=420, name='Number'), u.text('votes', 230, 276, 52, TEXT, align='center', max=430, name='Word')

def party():
    u = Ui('Party Board', (1240, 968), 3.1, 'PartyBoard'); X, W = 40, u.w - 80; S = u.script; S.set(tabs=dict(options=[u.button(l, 36 + i * 392, 30, 380, 78, size=36) for i, l in enumerate(('Lobbies', 'Join by code', 'Party'))]))
    with u.group('Lobbies Page') as p0:
        S.set(quick=u.button('Quick play', X, 134, W * .48, 100, 'main', 42, sub='Join the busiest open lobby'), newOpen=u.button('New public', X + W * .5, 134, W * .24, 100, size=34), newPrivate=u.button('New private', X + W * .76, 134, W * .24, 100, size=34, icon='lock'), refresh=u.button('Refresh', X + W - 190, 254, 190, 48, size=26), reach=u.text('Open lobbies', X, 278, 32, DIM, max=W - 210, name='Reach'), none=u.wrap('No other public lobbies right now. Start one and share the code.', X, 350, W, 34, lines=2, name='None')); L = []
        for i in range(7):
            y = 316 + i * 88; b = u.box(X, y, W, 78, CARD, 12, LINE, name=f'Lobby {i + 1}'); b.node.active = False
            with u.inside(b.node): L.append(dict(row=b.node, code=u.text('ABC123', X + 22, y + 39, 42, ACCENT, 'Head', space=4, max=330, fit=.6, name='Code'), what=u.text('Waiting in the lobby', X + 370, y + 39, 32, max=360, name='What'), count=u.text('1/12', X + W - 210, y + 39, 38, align='right', max=140, name='Count'), join=u.button('Join', X + W - 184, y + 9, 172, 60, size=32)))
        y = u.h - 270; b = u.box(X, y, W, 230, CARD, 18, LINE, name='Here')
        with u.inside(b.node): pic = u.picture('MapLobby', X + 16, y + 16, 374, 198); pic.set(m_PreserveAspect=0); u.text('You are here', X + 418, y + 46, 30, DIM); S.set(here=b.node, herePicture=pic, hereCode=u.text('APE123', X + 418, y + 112, 92, ACCENT, 'Head', space=12, max=480, fit=.5, name='Code'), hereCount=u.text('1 of 12 players, private', X + 418, y + 176, 30, max=420, name='Count'), hereNext=u.text('You vote on the next stop', X + W - 24, y + 46, 30, DIM, align='right', max=400, name='Next'), leaveHere=u.button('Leave', X + W - 214, y + 136, 190, 72, size=32, icon='door'))
        S.set(lobbies=L)
    with u.group('Code Page', active=False) as p1:
        u.text('Type a lobby code', X, 168, 48, kind='Head'); y = 216; sw = 92; bx, let = [], []
        for i in range(8): b = u.box(X + i * (sw + 8), y, sw, 92, CARD, 12, LINE, name=f'Letter {i + 1}'); bx.append(b.line); u.stack.append(u.at); u.at = b.node; let.append(u.text('', X + i * (sw + 8) + sw / 2, y + 46, 62, kind='Head', align='center', name='Letter')); u.at = u.stack.pop()
        gx = X + 8 * (sw + 8) + 6; join = u.button('Join', gx, y, X + W - gx, 92, 'main', 36); kw, kh = W / 9, 64; keys = [u.button(k, X + i % 9 * kw, y + 108 + i // 9 * kh, kw - 6, kh - 6, size=34, name=f'Key {k}') for i, k in enumerate('ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789')]
        S.set(letters=let, boxes=bx, keys=keys, join=join, erase=u.button('Delete', X, y + 108 + 4 * kh, W * .5 - 6, kh - 6, size=30, icon='back'), clear=u.button('Clear', X + W * .5, y + 108 + 4 * kh, W * .5 - 6, kh - 6, size=30), codeHelp=u.wrap('This lobby\u2019s code is here.', X, 700, W, 30, lines=3, name='Code Help'), leave=u.button('Leave this lobby', X, u.h - 116, W * .44, 78, 'danger', 34, 'door'), open=u.switch('Public lobby', X + W * .5, u.h - 77, W * .5, 'Anyone can find it in the list'))
    with u.group('Party Page', active=False) as p2:
        with u.group('Alone') as alone:
            Y = 136; u.text('Stay together', X, Y + 34, 48, kind='Head'); u.wrap('A party moves between lobbies as one, so nobody gets left behind.', X, Y + 92, W, 32, lines=1); cw = (W - 32) / 3
            for i, (ic, h, t) in enumerate((('people', 'Start a party', 'Press the button below. You are its leader.'), ('plus', 'Invite friends', 'On the player board, press + next to anyone in this lobby.'), ('door', 'Go anywhere', 'When you change lobby, your whole party comes with you.'))):
                x = X + i * (cw + 16); b = u.box(x, Y + 140, cw, 322, CARD, 16, LINE, name=h)
                with u.inside(b.node): u.icon(ic, x + 62, Y + 208, 72, ACCENT); u.text(h, x + 26, Y + 292, 40, kind='Head', max=cw - 40, fit=.6); u.wrap(t, x + 26, Y + 344, cw - 48, 27, lines=3)
            begin = u.button('Start a party', X, Y + 490, W * .48, 96, 'main', 40, 'people', name='Begin')
        with u.group('Together', active=False) as tog:
            u.text('Your party', X, Y + 34, 48, kind='Head'); quit_ = u.button('Leave party', X + W - 260, Y, 260, 70, 'danger', 32); mates = []
            for i in range(12):
                cx, yy = X + i % 2 * (W / 2 + 6), Y + 96 + i // 2 * 82; b = u.box(cx, yy, W / 2 - 6, 72, CARD, 12, LINE, name=f'Mate {i + 1}')
                with u.inside(b.node): mates.append(dict(row=b.node, name=u.text('Friend', cx + 60, yy + 36, 34, max=W / 2 - 220, name='Name'), dot=u.icon('dot', cx + 32, yy + 36, 34, GOOD, 'Dot'), remove=u.button('', cx + W / 2 - 86, yy + 9, 66, 54, icon='cross', size=26, name='Remove')))
            ph = u.wrap('Invite people with the + button on the player board.', X, 770, W, 29, lines=2, name='Party Help')
        b = u.box(X, u.h - 148, W, 108, CHOSEN, 14, ACCENT, name='Invitation'); b.node.active = False
        with u.inside(b.node): y = u.h - 94; inv = u.text('A friend invited you to a party', X + 24, y, 36, max=W - 440, name='Inviter'); yes = u.button('Join', X + W - 380, y - 36, 180, 72, 'main', 34); no = u.button('No thanks', X + W - 190, y - 36, 174, 72, size=30)
        S.set(alone=alone, together=tog, begin=begin, quit=quit_, mates=mates, partyHelp=ph, invited=b.node, inviter=inv, yes=yes, no=no)
    S.set(pages=[p0, p1, p2]); return u

def shop():
    u = Ui('Shop Screen', (1360, 760), 3.4, 'ShopScreen'); u.text('Oddities', 40, 60, 62, kind='Head'); u.icon('amber', u.w - 60, 58, 48, AMBER); am = u.text('0', u.w - 96, 60, 58, ACCENT, 'Head', 'right', max=400, name='Amber'); u.text('amber', u.w - 40, 104, 26, DIM, align='right'); cells = []; cw = 148
    for i in range(len(PC.WEAR)):
        x, y = 40 + i % 5 * (cw + 10), 140 + i // 5 * 190; c = u.card(f'Ware {i + 1}', x, y, cw, 178, 14)
        with u.inside(c.node): cells.append(dict(cell=c, picture=u.picture('Wear' + PC.X.pascal(PC.WEAR[i]), x + cw / 2 - 46, y + 4, 92, 92), name=_mid(u, 'Name', x + 8, y + 92, cw - 16, 52, 23, 23), amber=u.icon('amber', x + 26, y + 154, 24, AMBER, 'Amber'), tick=u.icon('check', x + 26, y + 154, 24, GOOD, 'Owned'), state=u.text('0', x + 46, y + 154, 27, max=70, fit=.7, name='State'), level=u.text('', x + cw - 10, y + 154, 22, BAD, align='right', max=46, fit=.6, name='Level')))
    X = 860; W = u.w - X - 40; b = u.box(X, 140, W, u.h - 180, CARD, 18, LINE, name='Detail')
    with u.inside(b.node):
        pic = u.picture('WearHardhat', X + W / 2 - 110, 140, 220, 220); t = u.text('Site Helmet', X + 28, 384, 46, kind='Head', max=W - 50, fit=.6, name='Title'); wh = u.text('Worn on the head', X + 28, 426, 27, DIM, max=W - 50, name='Where'); bl = u.wrap('A few words about it.', X + 28, 466, W - 56, 28, TEXT, lines=3, name='Blurb')
        with u.group('Cost', X + 28, 540, 170, 60) as cost: u.icon('amber', X + 46, 569, 40, AMBER); pr = u.text('0', X + 76, 570, 46, ACCENT, 'Head', max=120, name='Price')
        ms = u.text('', X + W - 28, 570, 29, BAD, align='right', max=250, fit=.7, name='Missing'); buy = u.button('Buy', X + 28, u.h - 150, W - 56, 90, 'main', 42)
    u.text('Pick anything to try it on in the mirror.', 40, u.h - 34, 27, DIM); u.script.set(amber=am, cells=cells, picture=pic, title=t, where=wh, blurb=bl, price=pr, missing=ms, cost=cost, buy=buy); return u
def _mid(u, name, x, y, w, h, size, lead, color=TEXT, kind='Label'): return u.words(u.node(name, x, y, w, h), name, size, color, kind, 'center', wrap=True, lead=lead, middle=True, fit=.8)

def wardrobe():
    u = Ui('Wardrobe Screen', (1360, 760), 3.4, 'WardrobeScreen'); S = u.script; u.text('Wardrobe', 40, 60, 62, kind='Head'); S.set(tabs=dict(options=[u.button(l, 340 + i * 196, 28, 186, 68, size=34) for i, l in enumerate(('Fur', 'Head', 'Face', 'Neck', 'Back'))])); X, W = 40, u.w - 80
    with u.group('Furs') as furs:
        cw = (W - 50) / 6; F = []
        for i in range(FURS):
            x, y = X + i % 6 * (cw + 10), 122 + i // 6 * 278; c = u.card(f'Fur {i + 1}', x, y, cw, 266)
            with u.inside(c.node): F.append(dict(cell=c, swatch=u.box(x + 18, y + 18, cw - 36, 136, '6b5038', 14, name='Swatch'), name=u.text('Fur', x + cw / 2, y + 184, 34, align='center', max=cw - 16, fit=.6, name='Name'), state=u.text('Wear', x + cw / 2, y + 228, 30, DIM, align='center', max=cw - 16, name='State')))
        u.text('Want another color? Type any mix on the computer in Arrivals.', X, u.h - 42, 29, DIM)
    with u.group('Wear', active=False) as wear:
        cw = (W - 30) / 4; G = []
        for i in range(8):
            x, y = X + i % 4 * (cw + 10), 124 + i // 4 * 300; c = u.card(f'Item {i + 1}', x, y, cw, 288)
            with u.inside(c.node): G.append(dict(cell=c, picture=u.picture('WearHardhat', x + cw / 2 - 80, y + 6, 160, 160), nothing=u.icon('cross', x + cw / 2, y + 84, 64, '4c4c3b', 'Nothing'), name=u.text('Item', x + cw / 2, y + 190, 33, align='center', max=cw - 30, fit=.6, name='Name'), blurb=u.wrap('', x + cw / 2, y + 226, cw - 36, 23, lead=28, align='center', lines=2, name='Blurb'), amber=u.icon('amber', x + cw / 2 - 34, y + 238, 28, AMBER, 'Amber'), price=u.text('0', x + cw / 2 - 12, y + 239, 32, DIM, max=90, name='Price')))
    S.set(furs=furs, wear=wear, furCells=F, wearCells=G); return u

def settings(u, X, Y, W, H):
    """The settings pages, on the wall or in the wrist menu."""
    S = u.script; S.set(tabs=dict(options=[u.button(l, X + i * (W / 4), Y, W / 4 - 10, 64, size=32) for i, l in enumerate(('Movement', 'Sound', 'Game', 'Gore'))])); st = (H - 100) / 6.2; y = lambda i: Y + 108 + i * st
    with u.group('Movement Page', X, Y + 70, W, H - 70) as a:
        t = u.row('Turning', X, y(0), W, ['Snap', 'Smooth', 'Off'])[1]; ar, an = u.row('Snap angle', X, y(1), W, ['30\u00b0', '45\u00b0', '60\u00b0', '90\u00b0']); ts = u.slide('Turn speed', X, y(1), W); ts['row'].active = False; S.set(turn=t, angle=an, angleRow=ar, turnSpeed=ts, vignette=u.slide('Comfort vignette', X, y(2), W), haptics=u.slide('Hand vibration', X, y(3), W), menuHand=u.row('Menu hand', X, y(4), W, ['Left', 'Right'])[1]); u.wrap('The vignette darkens the edges of your view while you move fast. Turn it up if swinging makes you queasy.', X, y(5) - 8, W, 23, lines=2)
    with u.group('Sound Page', X, Y + 70, W, H - 70, active=False) as b: S.set(master=u.slide('Everything', X, y(0), W), voice=u.slide('Voices', X, y(1), W), effects=u.slide('Effects', X, y(2), W), ambience=u.slide('Ambience', X, y(3), W), mic=u.switch('Microphone', X, y(4), W, 'Turn on for voice chat'), pushToTalk=u.switch('Push to talk', X, y(5), W, 'Hold a button to speak'))
    with u.group('Game Page', X, Y + 70, W, H - 70, active=False) as c:
        S.set(detail=u.row('Detail', X, y(0), W, ['Auto', 'Low', 'Medium', 'High'])[1], brightness=u.slide('Brightness', X, y(1), W), names=u.switch('Name tags', X, y(2), W), captions=u.switch('Sound captions', X, y(3), W, 'Describes nearby sounds in text'), speed=u.text('72 frames a second', X, y(4), 28, DIM, max=W, name='Speed'))
    with u.group('Gore Page', X, Y + 70, W, H - 70, active=False) as d:
        S.set(gore=u.row('Gore', X, y(0), W, ['Tame', 'Wild', 'Savage'])[1], about=u.text('Cuts bleed, and blood runs and pools.', X + W * .42, y(.72), 24, DIM, 'Body', max=W * .58, name='About'), blood=u.slide('Blood', X, y(1.5), W), insides=u.switch('Show the insides', X, y(2.6), W, 'What you see where something was torn'), bloodyView=u.switch('Blood on your view', X, y(3.7), W, 'It can splash on your face'), softScares=u.switch('Gentler scares', X, y(4.8), W, 'Bodies stay whole, stings are quieter'))
    S.set(pages=[a, b, c, d])
def settings_wall(): u = Ui('Settings Screen', (1200, 670), 2.4, 'SettingsScreen'); settings(u, 36, 32, u.w - 72, u.h - 50); return u

def welcome():
    u = Ui('Welcome Board', (1500, 610), 3.2, 'WelcomeBoard', press=False); u.text('Your arms are your legs', 44, 56, 60, kind='Head'); W = 344; q = None
    for i, (p, h, t) in enumerate((('MovePush', 'Push', 'Put a palm on the floor and pull it back past you. Your body goes the other way.'), ('MoveJump', 'Jump', 'Slap down with both hands at once. Faster hands, higher jump.'), ('MoveClimb', 'Climb', 'Hold grip on pipes, ladders and shelves. Squeeze a wall between two hands to go up it.'), ('MoveLamp', 'Lamp', 'Press the lamp button for your chest lamp. Monsters can see it too.'))):
        x = 44 + i * (W + 12); b = u.box(x, 104, W, 404, CARD, 16, LINE, name=h)
        with u.inside(b.node): u.picture(p, x + 10, 114, W - 20, 176).set(m_PreserveAspect=0); u.text(h, x + 22, 324, 42, ACCENT, 'Head'); q = u.wrap(t, x + 22, 366, W - 40, 26, TEXT, 32, lines=5, name='How')
    u.script.set(lamp=q, more=u.wrap('The computer by the arch sets your name, color and lobby code. Step into any of the three doors to vote on where to go.', 44, 542, u.w - 88, 29, lead=36, lines=2, name='More')); return u

# ================================================================================================ screens that follow the player
def wrist():
    u = Ui('Wrist Menu', (1120, 840), .40, 'WristMenu', order=40, over=True, layer=FRONT, bga=.97); S = u.script; S.set(tabs=dict(options=[u.button(l, 28 + i * 196, 24, 188, 70, size=32) for i, l in enumerate(('You', 'Players', 'Tapes', 'Settings', 'Mods'))]), close=u.button('', u.w - 96, 24, 68, 70, icon='cross', size=32, name='Close', silent=1)); X, W = 32, u.w - 64; Y = 120; H = u.h - Y - 24; on, off = PC.icon('icon_mic'), PC.icon('icon_muted')
    with u.group('You Page') as p0:
        S.set(playerName=u.text('Ape', X, Y + 32, 56, kind='Head', max=W * .5, fit=.6, name='Name'), ids=u.text('Player 0000 0000', X, Y + 78, 26, DIM, max=W * .4, name='Player Number'), level=u.text('Level 1', X + W, Y + 32, 48, ACCENT, 'Head', 'right', max=300, name='Level'), xp=u.bar(X, Y + 102, W, 20, OFF, ACCENT, name='XP', at=.3), toNext=u.text('100 XP to level 2', X, Y + 146, 26, DIM, max=W * .48, fit=.7, name='To Next'), nextBeast=u.text('The Skulk unlocks at level 10', X + W, Y + 146, 26, 'e88a72', align='right', max=W * .5, fit=.7, name='Next Monster')); y = Y + 172; hw = (W - 12) / 2; q = (W - 36) / 4; F = []
        with u.group('Purse', X + W - 560, Y + 56, 560, 44): u.icon('amber', X + W - 260, Y + 78, 32, AMBER); u.picture('Coin', X + W - 134, Y + 62, 32, 32, 'Coin'); S.set(amber=u.text('0', X + W - 236, Y + 79, 30, ACCENT, max=96, fit=.6, name='Amber'), coins=u.text('0', X + W - 94, Y + 79, 30, 'ffd257', max=94, fit=.6, name='Coins'))
        for i, (l, pic, k) in enumerate((('Pickaxe', 'Pick1', 'pick'), ('Backpack', 'Pack1', 'pack'))):
            x = X + i * (hw + 12); b = u.box(x, y, hw, 112, CARD, 12, LINE, name=l)
            with u.inside(b.node): S.set(**{k + 'Picture': u.picture(pic, x + 10, y + 6, 100, 100), k: u.text(l, x + 124, y + 40, 32, kind='Head', max=hw - 140, fit=.55, name='Name')}); u.text(l, x + 124, y + 80, 24, DIM)
        y += 124; b = u.box(X, y, W, 96, CARD, 12, LINE, name='Monsters And Clothes'); B, K = [], []
        with u.inside(b.node):
            for i in range(2): x = X + 34 + i * (W / 2 - 6); K.append(u.icon('lock', x, y + 32, 26, FAINT, f'Mark {i + 1}')); B.append(u.text('The Howler', x + 24, y + 32, 27, max=W / 2 - 60, fit=.7, name=f'Monster {i + 1}'))
            S.set(wears=u.text('Wearing nothing but fur', X + 22, y + 72, 25, DIM, max=W - 40, fit=.7, name='Clothes'))
        y += 108
        for i, l in enumerate(('Expeditions', 'Escapes', 'Rescues', 'Lumps mined')):
            x = X + i * (q + 12); b = u.box(x, y, q, 92, CARD, 12, LINE, name=l)
            with u.inside(b.node): F.append(u.text('0', x + 18, y + 34, 40, kind='Head', max=q - 30, fit=.6, name='Number')); u.text(l, x + 18, y + 71, 23, DIM, max=q - 24, fit=.7)
        by = Y + H - 182; S.set(facts=F, beasts=B, beastMarks=K, open=PC.icon('icon_check'), locked=PC.icon('icon_lock'), gear=[PC.picture(f'Pick{i}') for i in range(1, 7)] + [PC.picture(f'Pack{i}') for i in range(1, 6)], mic=u.button('Mic off', X, by, W * .32, 84, size=34, icon='muted', name='Mic'), ready=u.button('I\u2019m ready', X + W * .34, by, W * .32, 84, 'main', 34, sub='0 of 1 ready', name='Ready'), recentre=u.button('Recentre', X + W * .68, by, W * .32, 84, size=34), leave=u.button('Leave lobby', X, by + 96, W, 82, size=34, icon='door'), invite=u.button('Join party', X, by + 96, W, 82, 'main', 36, 'people', name='Invitation', active=False))
    with u.group('Mission Page', active=False) as p1:
        S.set(goal=u.text('Find a way out', X, Y + 34, 54, kind='Head', max=W - 170, fit=.6, name='Goal'), clock=u.text('20:00', X + W, Y + 34, 46, DIM, align='right', max=160, name='Clock'), hint=u.wrap('What to do next.', X, Y + 92, W, 32, lines=3, name='Hint'), steps=[u.box(X + i * 112, Y + 238, 100, 24, OFF, 8, name=f'Step {i + 1}') for i in range(8)]); D = []
        with u.group('Lift Code', X, Y + 296, W, 90) as code:
            u.text('Lift code', X, Y + 340, 30, DIM)
            for i in range(4):
                b = u.box(X + 150 + i * 92, Y + 298, 80, 84, CARD, 12, LINE, name=f'Digit {i + 1}')
                with u.inside(b.node): D.append(u.text('?', X + 190 + i * 92, Y + 340, 54, FAINT, 'Head', 'center', name='Digit'))
        by = Y + H - 100; S.set(code=code, digits=D, missionMic=u.button('Mic off', X, by, W * .32, 92, size=36, icon='muted', name='Mic'), exit=u.button('Leave expedition', X + W * .34, by, W * .66, 92, 'danger', 36, 'door', name='Exit'))
    with u.group('Players Page', active=False) as p2: S.set(people=troop(u, X, Y, W, H, True))
    with u.group('Tapes Page', active=False) as p3:
        S.set(tapeCount=u.text('0 of 12 found', X, Y + 20, 34, DIM, name='Count')); T = []
        for i in range(12):
            cw = W / 3 - 8; x, y = X + i % 3 * (cw + 12), Y + 50 + i // 3 * 152; b = u.box(x, y, cw, 142, CARD, 12, LINE, name=f'Tape {i + 1}')
            with u.inside(b.node): T.append(dict(icon=u.icon('tape', x + cw - 30, y + 27, 34, '3f4034', 'Tape'), title=u.text('Tape', x + 16, y + 28, 27, ACCENT, max=cw - 70, fit=.7, name='Title'), text=u.wrap('', x + 16, y + 57, cw - 30, 18.5, TEXT, 23, lines=4, name='Words'), unknown=u.text('Yellow Halls', x + cw / 2, y + 84, 27, DIM, align='center', max=cw - 30, name='Unknown')))
        S.set(tapes=T)
    with u.group('Settings Page', active=False) as p4:
        n = p4.node('Settings', rect=(0, 0, u.w, u.h)); n.abs = (0, 0); v = Ui('', (u.w, u.h), .4, 'SettingsScreen', over=True, bg=None, node=n); settings(v, X, Y, W, H)
    with u.group('Mods Page', active=False) as p5: SH.mods(u, X, Y, W, H)
    S.set(pages=[p0, p1, p2, p3, p4, p5], micOn=on, micOff=off); return u

def results():
    u = Ui('Results', (1200, 800), 1.5, 'ResultsScreen', order=40, over=True, layer=FRONT, bga=.97, press=False); m = u.w / 2; S = u.script; S.set(title=u.text('You got out', m, 58, 74, ACCENT, 'Head', 'center', name='Title'), place=u.text('The Yellow Halls', m, 126, 30, DIM, align='center', name='Place'), home=u.text('Back to the lobby in 30', m, u.h - 40, 30, DIM, align='center', name='Home')); L = []; col = [48, 560, 760, 950, 1150]
    heads = {}
    for i, t in enumerate(('PLAYER', 'AMBER FOUND', 'SAVED', 'EARNED', 'XP')): heads[i] = u.text(t, col[i], 164, 23, DIM, align='right' if i else 'left', space=2, max=190 if i != 2 else 230)
    n = u.node('Lines', 36, 184, u.w - 72, 462); n.comp('VerticalLayoutGroup', m_Spacing=5, m_ChildAlignment=1, m_ChildControlWidth=1, m_ChildControlHeight=1, m_ChildForceExpandWidth=1, m_ChildForceExpandHeight=0)
    def tall(node, x, w, right=False): node.ui.update(m_AnchorMin=(0, 0), m_AnchorMax=(0, 1), m_AnchoredPosition=(x, 0), m_SizeDelta=(w, 0), m_Pivot=(1 if right else 0, .5)); return node
    with u.inside(n):
        for i in range(12):
            b = u.box(36, 184 + i * 38, u.w - 72, 34, CARD, 10, name=f'Line {i + 1}'); r = b.node; r.comp('LayoutElement', m_MinHeight=32, m_PreferredHeight=61); q = r.node('Icon', rect=(0, 0, 30, 30)); tall(q, 14, 30); d = dict(row=r, back=b, icon=u.graphic(q, m_Sprite=PC.icon('icon_door'), m_PreserveAspect=1, m_Color=rgba(GOOD)))
            for k, nm in enumerate(('name', 'shards', 'rescues', 'coins', 'xp')): t = r.node(nm.title(), rect=(0, 0, 330 if not k else 150, 30)); tall(t, 60 if not k else col[k] - 36, t.rect[2], k > 0); t.ui.update(m_SizeDelta=(t.rect[2], -10)); d[nm] = u.words(t, '0' if k else 'Ape', 34, ACCENT if k > 2 else TEXT, align='right' if k else 'left', fit=.5)
            L.append(d)
        t = u.node('Tiles', 36, 420, u.w - 72, 200); t.comp('LayoutElement', m_MinHeight=130, m_PreferredHeight=230); V4, names = [], []
        with u.inside(t):
            for i, l in enumerate(('Time inside', 'Got out', 'Amber found', 'Friends saved')):
                b = t.node(l, rect=(0, 0, 10, 10)); b.ui.update(m_AnchorMin=(i / 4, 0), m_AnchorMax=((i + 1) / 4, 1), m_AnchoredPosition=(0, 0), m_SizeDelta=(-12, -10), m_Pivot=(.5, .5)); u.sliced(b, 'box', 14, rgba(CARD)); u.rim(b, LINE, 14); a = b.node('Number', rect=(0, 0, 10, 10)); a.ui.update(m_AnchorMin=(0, .3), m_AnchorMax=(1, .92), m_AnchoredPosition=(0, 0), m_SizeDelta=(-20, 0), m_Pivot=(.5, .5)); V4.append(u.words(a, '0', 84, kind='Head', align='center', fit=.4)); c = b.node('Label', rect=(0, 0, 10, 10)); c.ui.update(m_AnchorMin=(0, .06), m_AnchorMax=(1, .3), m_AnchoredPosition=(0, 0), m_SizeDelta=(-20, 0), m_Pivot=(.5, .5)); last = u.words(c, l, 27, DIM, align='center', fit=.6); names.append(last)
    S.set(amberHead=heads[1], timeTile=names[0], outTile=names[1], amberTile=names[2], crown=PC.icon('icon_crown'))
    y = 690; S.set(nextBeast=u.text('The Skulk unlocks at level 10', m, y + 34, 25, DIM, align='center', max=u.w - 100, name='Next Monster'), level=u.text('Level 1', 48, y, 42, ACCENT, 'Head', max=190, name='Level'), toNext=u.text('100 XP to level 2', u.w - 44, y, 27, DIM, align='right', max=200, fit=.7, name='To Next')); a = u.bar(250, y - 13, u.w - 500, 26, CARD, ACCENT, LINE, 'XP', .6); S.set(after=a, before=u.part(a.parent, '8f7a2a', 13, .3, 'Before'), lines=L, tiles=t, totals=V4, door=PC.icon('icon_door'), skull=PC.icon('icon_skull'), claw=PC.icon('icon_claw'), freedHead=heads[2], freedTile=last); a.parent.children.sort(key=lambda c: c.name == 'Edge'); return u

def hud():
    root = Node('Hud', layer=FRONT); H = root.comp('Hud'); u = Ui('View', (1100, 924), 1.0, None, order=60, over=True, bg=None, press=False); root.put(u.root); m = u.w / 2
    def pill(name, y, h, size, dot, a):
        n = u.node(name, m - 300, y - h / 2, 600, h); n.ui.update(m_AnchorMin=(.5, 1), m_AnchorMax=(.5, 1), m_AnchoredPosition=(0, -y), m_SizeDelta=(600, h), m_Pivot=(.5, .5)); u.sliced(n, 'box', h / 2, rgba('0e0f0b', a)); g = n.comp('CanvasGroup', m_Alpha=0, m_Interactable=0, m_BlocksRaycasts=0); q = None
        if dot: d = n.node('Dot', rect=(0, 0, 38, 38)); d.ui.update(m_AnchorMin=(0, .5), m_AnchorMax=(0, .5), m_AnchoredPosition=(32, 0), m_SizeDelta=(38, 38), m_Pivot=(.5, .5)); q = u.graphic(d, m_Sprite=PC.icon('icon_dot'), m_Color=rgba(ACCENT))
        t = n.node('Words', rect=(0, 0, 10, 10)); t.ui.update(m_AnchorMin=(0, 0), m_AnchorMax=(1, 1), m_AnchoredPosition=(16 if dot else 0, 0), m_SizeDelta=(-72 if dot else -36, 0), m_Pivot=(.5, .5)); return dict(group=g, box=n, text=u.words(t, 'Message', size, align='center', wrap=True, lead=size * 1.16, dots=True), dot=q)
    caps = [pill(f'Caption {i + 1}', u.h - 40 - 46 * i, 42, 32, False, .72) for i in range(3)]; notes = [pill(f'Note {i + 1}', u.h - 184 - 70 * i, 60, 38, True, .86) for i in range(4)]
    n = u.node('Title', 0, 0, u.w, 380); tg = n.comp('CanvasGroup', m_Alpha=0, m_Interactable=0, m_BlocksRaycasts=0)
    with u.inside(n): big = u.text('BEYOND APE', m, 118, 82, ACCENT, 'Head', 'center', max=u.w - 40, fit=None, name='Big'); big.set(m_overflowMode=0); small = u.wrap('', m, 262, u.w * .8, 34, TEXT, kind='Label', align='center', lines=3, name='Small')
    p = Ui('Prompt', (720, 96), .56, None, order=50, over=True, bg=None, press=False); root.put(p.root); b = p.node('Pill', 40, 8, 640, 80); b.ui.update(m_AnchorMin=(.5, .5), m_AnchorMax=(.5, .5), m_AnchoredPosition=(0, 0), m_SizeDelta=(640, 80), m_Pivot=(.5, .5)); p.sliced(b, 'box', 40, rgba('0e0f0b', .82)); p.rim(b, LINE, 40); t = stretch(b.node('Words', rect=(0, 0, 10, 10))); t.ui.update(m_SizeDelta=(-40, 0)); ht = p.words(t, 'Prompt', 50, align='center', dots=True)
    H.set(view=u.canvas, prompt=p.canvas, notes=notes, captions=caps, big=big, small=small, title=tg, hintBox=b, hint=ht); return root

def watch():
    u = Ui('Watch Face', (460, 237), .1112, 'WatchFace', bg='10140f', press=False, r=20); u.script.set(canvas=u.canvas, goal=u.wrap('Find a way out', 24, 46, u.w - 48, 38, TEXT, 40, 'Label', lines=2, name='Goal'), steps=[u.box(24 + i * 52, u.h - 100, 44, 16, '33352a', 6, name=f'Step {i + 1}') for i in range(8)], clock=u.text('20:00', u.w - 22, u.h - 42, 52, ACCENT, 'Head', 'right', max=190, name='Clock'), small=u.text('1 exploring', 24, u.h - 42, 32, DIM, max=220, name='Small'), code=u.text('_ _ _ _', 24, u.h - 42, 56, kind='Head', max=250, name='Code')); return u

def nametag():
    u = Ui('Name Tag', (512, 112), .46, 'NameTag', order=8, bg=None, press=False); g = u.root.comp('CanvasGroup', m_Interactable=0, m_BlocksRaycasts=0); b = u.node('Pill', 40, 14, 432, 84); b.ui.update(m_AnchorMin=(.5, .5), m_AnchorMax=(.5, .5), m_AnchoredPosition=(0, 0), m_SizeDelta=(432, 84), m_Pivot=(.5, .5)); u.sliced(b, 'box', 42, rgba('0e0f0b', .78)); e = u.rim(b, GOOD, 42)
    def left(name, x, w, h, px=0): n = b.node(name, rect=(0, 0, w, h)); n.ui.update(m_AnchorMin=(0, .5), m_AnchorMax=(0, .5), m_AnchoredPosition=(x, 0), m_SizeDelta=(w, h), m_Pivot=(px, .5)); return n
    lv = u.words(left('Level', 48, 60, 60, .5), '1', 40, ACCENT, 'Head', 'center', fit=.6); cr = u.graphic(left('Leader', 103, 36, 36, .5), m_Sprite=PC.icon('icon_crown'), m_PreserveAspect=1, m_Color=rgba(ACCENT)); nm = u.words(left('Name', 86, 330, 70), 'Ape', 54, dots=True); vo = u.graphic(left('Voice', 380, 40, 40, .5), m_Sprite=PC.icon('icon_mic'), m_PreserveAspect=1, m_Color=rgba(GOOD))
    u.script.set(canvas=u.canvas, group=g, box=b, edge=e, crown=cr, voice=vo, level=lv, label=nm, mic=PC.icon('icon_mic'), muted=PC.icon('icon_muted')); return u

def loading_card():
    """Not a Panel: the loading room drives it. Returns (root, group, title, tip, bar)."""
    u = Ui('Card', (1200, 420), 1.2, None, order=45, over=True, bg='0e0f0b', bga=.80, r=34, rim=False, press=False); g = u.root.comp('CanvasGroup', m_Interactable=0, m_BlocksRaycasts=0); t = u.text('THE YELLOW HALLS', 600, 104, 124, ACCENT, 'Head', 'center', max=1120, fit=.4, name='Title'); p = u.wrap('A tip for the road.', 600, 222, 1010, 46, TEXT, 58, align='center', lines=2, name='Tip'); b = u.bar(120, 380, 960, 12, '4a4838', ACCENT, name='Progress', at=.02); return u, g, t, p, b

# ================================================================================================ screens on things
def plinth():
    u = Ui('Label', (440, 130), .56, None, bg=None); c = u.card('Pick', 0, 0, 440, 130, 24)
    with u.inside(c.node): t = u.text('Site Helmet', 220, 44, 42, align='center', max=410, fit=.6, name='Title'); a = u.icon('amber', 186, 92, 34, AMBER, 'Amber'); p = u.text('0', 212, 93, 42, ACCENT, 'Head', max=150, name='Price'); o = u.text('Owned', 220, 93, 36, GOOD, align='center', name='Owned')
    return u, dict(label=u.canvas, title=t, price=p, owned=o, amber=a, pick=c)

TUBE, SOFT, LOW = 'ffc247', 'd59a3a', '5a3c14'
def tube_art():
    """The glow and scan lines of an old terminal, painted once."""
    from PIL import Image, ImageDraw
    w, h = 1000, 722; y, x = np.mgrid[0:h, 0:w]; d = np.hypot((x - w / 2), (y - h * .46)); g = np.clip((d - 60) / (w * .66 - 60), 0, 1); base = np.array([13, 8, 3]) * (1 - .55 * g[..., None]) + np.array([255, 150, 30]) * .055 * (1 - g[..., None]); m = Image.new('L', (w * 2, h * 2), 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, w * 2 - 1, h * 2 - 1), 68, fill=255); m = np.asarray(m.resize((w, h), Image.LANCZOS)); T = PC.T + '/Lobby'; os.makedirs(full(T), exist_ok=True)
    def out(name, rgb, a): p = f'{T}/{name}.png'; q = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), np.clip(a, 0, 255)]).astype('u1')); q.save(full(p), optimize=True); written.add(p); meta_tex(p, 'color', wrap=1, aniso=4, android=50, sprite=True, alpha=True); return sprite(p)
    e = np.clip((np.hypot(x - w / 2, y - h / 2) - w * .36) / (w * .32), 0, 1) * .45; s = np.where(y % 6 < 2, .16, 0); return out('TubeBack', base, m), out('TubeGlass', np.zeros((h, w, 3)), (1 - (1 - e) * (1 - s)) * m)
def computer_screen(root_fields):
    """The lobby computer's screen. `root_fields` collects what LobbyComputer needs."""
    F = root_fields; back, glass = tube_art(); u = Ui('Screen', (1000, 722), .546, None, bg=None); W, H = u.w, u.h; n = u.node('Tube', 0, 0, W, H); u.graphic(n, m_Sprite=back, m_Color=rgba('ffffff'), ray=1)
    with u.group('Idle') as idle:
        u.text('TYPE HERE', W / 2, H * .34, 168, TUBE, 'Head', 'center')
        for i, t in enumerate(('Your name', 'Your color', 'Lobby code')): u.text(t, W / 2, H * (.58 + .13 * i), 78, TUBE, align='center')
    with u.group('Work', active=False) as work:
        tabs = []; w = (W - 100) / 3
        for i, t in enumerate(('NAME', 'COLOR', 'CODE')): tabs.append(u.button(t, 40 + i * (w + 10), 34, w, 84, 'tube', size=50, silent=1, r=10)); tabs[-1].f['label'].set(m_fontAsset=FT.ref('Head'), m_sharedMaterial=FT.matref('Head')); tabs[-1].f['label'].node.kind = 'Head'
        with u.group('Name Page') as pn: u.text('Your name', 48, 196, 46, SOFT); tn = u.text('APE_', 48, 312, 132, TUBE, 'Head', max=W - 96, fit=.38, space=2, name='Typed', rich=True); u.text('This is what friends see above your head.', 48, 446, 40, SOFT, 'Body', max=W - 96, fit=.7)
        with u.group('Color Page', active=False) as pc:
            rows, labels, values, bars, hits = [], [], [], [], []
            for i, l in enumerate(('RED', 'GREEN', 'BLUE')):
                y = 190 + i * 118; rows.append(u.box(30, y - 50, W - 330, 100, 'ffb938', 12, a=.12, name=f'{l.title()} Row')); labels.append(u.text(l, 52, y + 2, 46, SOFT, 'Head', max=150, fit=.7))
                for k in range(9):
                    x = 212 + k * 39; b = u.box(x, y - 26, 32, 52, 'ffb938', 5, a=.1, name=f'{l.title()} {k + 1}', ray=1); b.set(m_RaycastPadding=(-3, -18, -3, -18)); bars.append(b); bt = b.node.comp('Button', m_Transition=0, m_TargetGraphic=b, m_Navigation=dict(NAV)); hits.append(b.node.comp('UiButton', button=bt, face=None, style=0, silent=1))
                values.append(u.text('5', 604, y + 2, 72, TUBE, 'Head', 'center', max=80, name=f'{l.title()} Value'))
            you = u.box(W - 276, 152, 236, 296, '6b5038', 18, SOFT, name='You')
            with u.inside(you.node): yt = u.text('YOU', W - 158, 300, 74, 'fff3d8', 'Head', 'center')
        with u.group('Code Page', active=False) as pk: u.text('Lobby code', 48, 196, 46, SOFT); tc = u.text('_', 48, 312, 132, TUBE, 'Head', max=W - 96, fit=.38, space=14, name='Typed', rich=True); rm = u.text('You\u2019re in a lobby', 48, 420, 44, TUBE, max=W - 96, fit=.6, name='Room'); u.text('A new code opens a private lobby. PUBLIC finds an open one.', 48, 476, 34, SOFT, 'Body', max=W - 96, fit=.6)
        u.box(40, H - 168, W - 80, 3, LOW, 0, name='Rule'); note = u.wrap('Type your name, then press ENTER.', 48, H - 116, W - 96, 44, TUBE, 50, 'Label', lines=2, name='Note')
    u.graphic(u.node('Glass', 0, 0, W, H), m_Sprite=glass, m_Color=rgba('ffffff'))
    F.update(idle=idle, work=work, namePage=pn, colorPage=pc, codePage=pk, tabs=tabs, typedName=tn, typedCode=tc, room=rm, note=note, values=values, labels=labels, rows=rows, bars=bars, barButtons=hits, you=you, youText=yt); return u
def key_deck(keys, metres, depth):
    """Something for pointers to press over each keycap. `keys` = [(id, label, x, z, w, d)] in metres from the deck's middle."""
    W = 1024; H = round(W * depth / metres); u = Ui('Key Pads', (W, H), metres, None, bg=None); k = W / metres; out = []
    for id, label, x, z, w, d in keys:
        n = u.node(f'Key {label or id}', (x + metres / 2) * k - w * k / 2, H / 2 - z * k - d * k / 2, w * k, d * k); g = u.sliced(n, 'box', 8, rgba('ffffff'), ray=1); T = lambda a: C((1, 1, 1, a)); n.comp('Selectable', m_Transition=1, m_TargetGraphic=g, m_Navigation=dict(NAV), m_Colors=dict(m_NormalColor=T(0), m_HighlightedColor=T(.22), m_PressedColor=T(.42), m_SelectedColor=T(0), m_DisabledColor=T(0), m_ColorMultiplier=1, m_FadeDuration=.06)); out.append(n.comp('ComputerKey', id=id))
    return u, out

VALVES = [('Red', 'd8432c', (.78, .10, .05), 'circle'), ('Blue', '3f86d8', (.07, .28, .72), 'square'), ('Green', '4fae52', (.10, .50, .12), 'triangle'), ('Yellow', 'e8bc2a', (.86, .58, .04), 'hexagon')]
def keypad_screen():
    u = Ui('Screen', (520, 157), .172, None, bg=None, press=False); q = u.box(0, 0, 520, 157, '0a1d12', 0, name='Glass'); d = [u.text('\u2013', 520 * (.17 + .22 * i), 82, 116, '2b5a40', 'Head', 'center', max=110, name=f'Digit {i + 1}') for i in range(4)]; w = u.text('ACCEPTED', 260, 82, 88, '7dffb0', 'Head', 'center', max=500, fit=.6, space=8, name='Word'); w.node.active = False; return u, dict(screen=q, digits=d, word=w)
def key_legends(at): u = Ui('Legends', (360, 400), .18, None, bg=None, press=False); [u.text(str(k), (x + .09) * 2000, (.1 - (y + .04)) * 2000, 56, '26251f', 'Head', 'center', max=80) for k, (x, y) in enumerate(at)]; return u
def valve_plate(): u = Ui('Plate', (420, 148), .34, None, bg=None, press=False); u.box(0, 0, 420, 148, 'a89f88', 14, '2a2a22', name='Card'); s = u.icon('shape_circle', 74, 74, 88, VALVES[0][1], 'Shape'); return u, dict(shape=s, label=u.text('Red', 140, 75, 82, '1d1c16', 'Head', max=268, fit=.6, name='Name'))
def bleed_board():
    u = Ui('Panel', (2000, 463), 5.4, None, bg='1c241d', press=False, rim=True); u.text('Bleed order', 60, 78, 78, kind='Head'); u.wrap('Turn each wheel fully, left to right. A wrong wheel resets them all.', 60, 146, 34, 34, DIM, lines=1).node.rect = (60, 146 - .65 * 34, 1080, 50); sh, tk, nm = [], [], []
    for i in range(4):
        x, y = 150 + i * 272, 290
        if i: u.box(x - 186, y - 5, 84, 10, '69705f', 5, name='Pipe'); a = u.icon('back', x - 104, y, 44, '69705f', 'Arrow'); n = a.node; X, Y, w, h = n.rect; n.ui.update(m_Pivot=(.5, .5), m_AnchoredPosition=(X + w / 2, -(Y + h / 2))); n.scale = (-1, 1, 1)
        sh.append(u.icon('shape_' + VALVES[i][3], x, y, 122, VALVES[i][1], f'Shape {i + 1}')); tk.append(u.icon('check', x, y, 80, GOOD, f'Tick {i + 1}')); tk[-1].set(m_Enabled=0); nm.append(u.text(VALVES[i][0], x, y + 112, 46, kind='Head', align='center', max=240, name=f'Name {i + 1}'))
    S = 400; X = u.w - S - 380; Y = 32; b = u.box(X, Y, S, S, '141a15', 12, '69705f', name='Plan'); pl = b.node.node('Floor', rect=(0, 0, S, S)); stretch(pl).ui.update(m_SizeDelta=(-12, -12)); pl.comp('CanvasRenderer'); raw = pl.comp('RawImage', m_RaycastTarget=0, m_Color=rgba('ffffff')); pins = []
    for i, v in enumerate(VALVES): n = pl.node(f'{v[0]} Pin', rect=(0, 0, 30, 30)); n.ui.update(m_AnchorMin=(.5, .5), m_AnchorMax=(.5, .5), m_AnchoredPosition=(0, 0), m_SizeDelta=(30, 30), m_Pivot=(.5, .5)); pins.append(u.graphic(n, m_Sprite=PC.icon('shape_' + v[3]), m_Color=rgba(v[1])))
    n = pl.node('You', rect=(0, 0, 36, 36)); n.ui.update(m_AnchorMin=(.5, .5), m_AnchorMax=(.5, .5), m_AnchoredPosition=(0, 0), m_SizeDelta=(36, 36), m_Pivot=(.5, .5)); u.graphic(n, m_Sprite=PC.icon('icon_dot'), m_Color=rgba(TEXT)); u.icon('dot', X + S + 52, 74, 44, TEXT); u.text('You are here', X + S + 92, 74, 36, DIM)
    for i, v in enumerate(VALVES): u.icon('shape_' + v[3], X + S + 52, 146 + i * 66, 40, v[1]); u.text(v[0], X + S + 92, 146 + i * 66, 38)
    return u, dict(shapes=sh, ticks=tk, names=nm, plan=raw, pins=pins, here=n)

# ================================================================================================ the sandbox
ACTS = 'Ape Crowd Monster Beast Become Switch Ghost Pins Press Under Cannon Load Take Clean Empty Reset Toy Duck Bell'.split()
def _keys(u, K, x, y, w, h, l, size, gap=10):
    """A row of buttons. l = [(words, what it asks for, number[, style[, icon]])]"""
    bw = (w + gap) / len(l)
    for i, (t, a, n, *k) in enumerate(l): b = u.button(t, x + i * bw, y, bw - gap, h, k[0] if k else 'plain', size, k[1] if len(k) > 1 else None); K.append(dict(button=b, act=ACTS.index(a), n=n))
APES = [('Stands there', 'Ape', 0), ('Walks around', 'Ape', 1), ('Runs away', 'Ape', 2), ('Fights back', 'Ape', 3), ('A crowd', 'Crowd', 9, 'plain', 'people')]
OLD = [('The Lank', 'Monster', 0, 'plain', 'skull'), ('The Hark', 'Monster', 1, 'plain', 'skull'), ('The Bather', 'Monster', 2, 'plain', 'skull'), ('The Duplicate', 'Monster', 3, 'plain', 'skull')]
NEW = [('The Howler', 'Beast', 0, 'plain', 'claw'), ('The Skulk', 'Beast', 1, 'plain', 'claw')]
SELF = [('An ape', 'Become', 0), ('The Howler', 'Become', 1), ('The Skulk', 'Become', 2)]
WORLD_ = [('Freeze', 'Switch', 0), ('Slow motion', 'Switch', 1), ('Low gravity', 'Switch', 2), ('Lights out', 'Switch', 3), ('Fast hands', 'Switch', 4), ('Refill', 'Switch', 5)]
TAKE = [('The head', 'Take', 1), ('An arm', 'Take', 2), ('Both arms', 'Take', 4), ('At the waist', 'Take', 5), ('Down the middle', 'Take', 6), ('Open the chest', 'Take', 7), ('Stab', 'Take', 8), ('Flat', 'Take', 0), ('Any angle', 'Take', 9)]
def _sand(name, title, metres, px, rows, top=104, label=250, size=32):
    """rows = [(what it is about, how tall, [buttons])]; a row without words uses the whole width."""
    u = Ui(name, px, metres, 'SandBoard'); X, W = 36, u.w - 72; u.box(X, 22, 12, 60, ACCENT, 4, name='Mark'); u.text(title, X + 30, 52, 54, kind='Head', max=W * .6, name='Heading'); crowd = u.text('1 ape, 0 monsters', X + W, 52, 34, DIM, align='right', max=W * .38, name='Crowd'); K = []; y = top; free = (u.h - top - 26 - sum(r[1] for r in rows)) / max(1, len(rows) - 1)
    for t, h, l in rows:
        if t: u.text(t, X, y + h / 2, 30, 'd8c98a', max=label - 16, name=t)
        if l == 'gore': g = u.choice(['Tame', 'Wild', 'Savage'], X + label, y, (W - label) * .56, h, size, 10); u.script.set(gore=g); _keys(u, K, X + label + (W - label) * .58, y, (W - label) * .42, h, [('Nothing can hurt me', 'Ghost', 0)], size)
        else: x = label if t else 0; _keys(u, K, X + x, y, W - x, h, l, size)
        y += h + free
    u.script.set(keys=K, crowd=crowd); return u
def sand_floor(): return _sand('Sand Floor Board', 'Test Floor', 2.6, (1560, 936), [('Bring in apes', 112, APES), ('Bring in monsters', 112, OLD), ('Monster apes', 112, NEW), ('Turn me into', 112, SELF), ('The place', 100, WORLD_), ('', 96, [('Nothing can hurt me', 'Ghost', 0), ('Clean up the blood', 'Clean', 0, 'plain', 'check'), ('Send everyone away', 'Empty', 0, 'danger', 'cross')])], size=30)
TOYS = [('Beach ball', 'Toy', 0), ('Duck', 'Toy', 1), ('Tyre', 'Toy', 2), ('Block', 'Toy', 3), ('Boom keg', 'Toy', 4, 'danger'), ('Melon', 'Toy', 5)]
def sand_toys(): return _sand('Sand Toys Board', 'Toys', 2.6, (1560, 936), [('', 176, TOYS[:3]), ('', 176, TOYS[3:]), ('Bring in apes', 112, APES), ('The place', 104, WORLD_), ('', 104, [('Nothing can hurt me', 'Ghost', 0), ('Clean up the blood', 'Clean', 0, 'plain', 'check'), ('Reset everything', 'Reset', 0, 'danger', 'back')])], size=34)
def climb_board():
    """At the foot of the climb."""
    u = Ui('Climb Board', (1100, 1000), 1.7, 'ClimbBoard'); X, W = 40, u.w - 80; u.box(X, 26, 12, 62, ACCENT, 4, name='Mark'); u.text('The Climb', X + 32, 58, 58, kind='Head', max=W * .55, name='Heading'); ck = u.text('0.00', X + W, 58, 58, ACCENT, align='right', kind='Head', max=W * .4, name='Clock'); u.wrap('Go through every ring, from the first tree to the bell over the shaft. Spread your arms in the wind to rise.', X, 120, W, 34, DIM, 44, 'Label', lines=2, name='How'); N, T = [], []
    for i in range(6): y = 236 + i * 94; u.box(X, y, W, 82, '1b1f24' if i % 2 else '22272d', 10, name=f'Row {i + 1}'); u.text(str(i + 1), X + 44, y + 41, 42, ACCENT if i == 0 else DIM, align='center', kind='Head', max=60, name=f'Place {i + 1}'); N.append(u.text('', X + 96, y + 41, 42, max=W * .58, name=f'Name {i + 1}')); T.append(u.text('', X + W - 28, y + 41, 42, ACCENT if i == 0 else TEXT, align='right', max=W * .28, name=f'Time {i + 1}'))
    b = u.text('Touch the first ring to start', X, 846, 40, max=W, name='Best'); k = u.text('Golden ducks found: 0 of 5', X, 916, 36, 'd8c98a', max=W, name='Ducks'); u.script.set(names=N, times=T, clock=ck, best=b, ducks=k); return u
def sand_control(): return _sand('Sand Control Board', 'Control', 3.0, (1800, 1080), [('Bring in apes', 112, APES), ('Bring in monsters', 112, OLD), ('Monster apes', 112, NEW), ('Turn me into', 112, SELF), ('The place', 112, WORLD_), ('Gore, just for me', 104, 'gore'), ('', 104, [('Take the nearest one apart', 'Take', 5, 'plain', 'skull'), ('Clean up the blood', 'Clean', 0, 'plain', 'check'), ('Send everyone away', 'Empty', 0, 'danger', 'cross'), ('Reset everything', 'Reset', 0, 'danger', 'back')])], label=290, size=34)
def sand_range(): return _sand('Sand Range Board', 'The Range', 2.6, (1560, 936), [('', 190, [('Load an ape and fire', 'Load', 0, 'main', 'flag'), ('Fire the cannon', 'Cannon', 0, 'danger')]), ('', 150, [('Set up the pins', 'Pins', 0, 'plain', 'people'), ('One standing ape', 'Ape', 0, 'plain', 'plus')]), ('Turn me into', 120, SELF), ('The place', 120, [('Low gravity', 'Switch', 2), ('Slow motion', 'Switch', 1), ('Refill', 'Switch', 5)]), ('', 104, [('Clean up the blood', 'Clean', 0, 'plain', 'check'), ('Send everyone away', 'Empty', 0, 'danger', 'cross')])], size=36)
def sand_press(): return _sand('Sand Press Board', 'The Press', 2.6, (1560, 936), [('', 200, [('Put an ape under it', 'Under', 0, 'plain', 'plus'), ('Drop the press', 'Press', 0, 'main')]), ('Take one apart', 128, TAKE[:4]), ('The nearest ape', 128, TAKE[4:]), ('The place', 116, [('Slow motion', 'Switch', 1), ('Low gravity', 'Switch', 2), ('Refill', 'Switch', 5)]), ('', 104, [('Clean up the blood', 'Clean', 0, 'plain', 'check'), ('Send everyone away', 'Empty', 0, 'danger', 'cross')])], size=36)
def sand_copy(): return _sand('Sand Copy Board', 'The Copy', 2.2, (1320, 792), [('Let one loose', 140, OLD), ('With company', 116, [('Walks around', 'Ape', 1), ('Runs away', 'Ape', 2), ('A crowd', 'Crowd', 2, 'plain', 'people')]), ('The place', 116, [('Lights out', 'Switch', 3), ('Freeze', 'Switch', 0), ('Slow motion', 'Switch', 1)]), ('', 104, [('Nothing can hurt me', 'Ghost', 0), ('Send everyone away', 'Empty', 0, 'danger', 'cross')])], size=32)
def sand_gate():
    """The screen of the gate in the lobby."""
    u = Ui('Sand Gate Screen', (1140, 920), 1.90, 'SandGate'); W = u.w - 80; u.text('Test anything', u.w / 2, 78, 78, kind='Head', align='center', max=W, name='Heading'); line = u.wrap('Bring in apes and monsters. Be any monster. Throw things. Nothing in there counts.', 40, 152, W, 38, TEXT, 48, 'Label', lines=3, name='Line'); R = []
    for i, (ic, t) in enumerate((('people', 'Apes that stand, run or fight'), ('skull', 'All four monsters from the maps'), ('claw', 'Both monster apes, unlocked'), ('flag', 'A press, a cannon and launch pads'))): y = 350 + i * 66; u.icon(ic, 72, y, 46, ACCENT, f'Mark {i + 1}'); u.text(t, 118, y, 38, max=W - 90, name=f'Thing {i + 1}')
    e = u.button('Open the sandbox', 40, 610, W, 124, 'danger', 50); j = u.button('Join an open one', 40, 750, W, 78, size=36, icon='people'); n = u.text('You go first. Anyone here can follow.', u.w / 2, 868, 30, DIM, align='center', max=W, name='Note'); u.script.set(enter=e, join=j, line=line, note=n); return u

PARTY = [('hands', 'Simon Says', 'Do it only when Simon says so.', 'c8b45a'), ('light', 'Red Light, Green Light', 'Run on green. Be a statue on red.', '6fc27a'), ('lava', 'The Floor Is Lava', 'Climb before it comes up.', 'ff8a3a'), ('potato', 'Hot Potato', 'Pass it on before it goes off.', 'e06a5a')]
def contest_gate():
    """The screen of the Party Games machine in the Canopy: what there is to play, and then the question whether you want to go there."""
    u = Ui('Contest Gate Screen', (1180, 960), 2.30, 'ContestGate', bg='15100c'); X, W = 40, u.w - 80; w = (W - 60) / 4
    with u.group('Front') as f:
        u.text('Four games. One Party Room.', u.w / 2, 82, 66, kind='Head', align='center', max=W, name='Heading'); u.text('Everyone votes on what to play.', u.w / 2, 158, 38, DIM, align='center', max=W, name='Line')
        for i, (ic, t, s, c) in enumerate(PARTY):
            x = X + i * (w + 20); b = u.box(x, 214, w, 420, CARD, 20, LINE, name=t)
            with u.inside(b.node): u.box(x + 14, 228, w - 28, 10, c, 5, name='Colour'); u.icon(ic, x + w / 2, 352, 150, c, 'Picture'); u.wrap(t, x + w / 2, 496, w - 28, 40, TEXT, 50, 'Head', 'center', 2, name='Title')
        play = u.button('Go to the Party Games', X, 676, W, 150, 'main', 62, icon='door', name='Play')
    with u.group('Question', active=False) as q:
        u.icon('people', u.w / 2, 150, 150, ACCENT, 'Picture'); u.wrap('Do you want to go to the Party Games?', u.w / 2, 290, W, 82, TEXT, 100, 'Head', 'center', 2, name='Question'); yes = u.button('Yes, let\u2019s go', X, 500, W, 180, 'main', 66, sub='You open a new Party Room', name='Yes'); no = u.button('Not now', X, 706, W, 120, size=46, name='Not now')
    n = u.text('It is a lobby of its own. Friends can join you there with its code.', u.w / 2, 892, 32, DIM, align='center', max=W, fit=.7, name='Note'); u.script.set(front=f, question=q, play=play, yes=yes, no=no, note=n); return u
LAIR = [('claw', 'One Player', 'You against everybody.', 'ff6a3a'), ('people', 'Two Players', 'Hunt as a pair.', 'e8483a'), ('skull', 'Infection', 'Everyone you catch joins you.', '8fd05a'), ('mask', 'Shapeshifter', 'Wear a friend\u2019s face.', 'a98cff')]
WHERE = ((3, 'MapSanctuary', 'The Sanctuary', 'Huge. Indoors and out'), (0, 'MapYellowHalls', 'Yellow Halls', 'Long sight lines'), (1, 'MapPipeworks', 'Pipeworks', 'Dark, loud and close'), (2, 'MapDrownedBaths', 'Drowned Baths', 'Water and echoes'))
def lair_gate():
    """In the Den: what Be the Monster is, and then the question whether you want to go to the Night House."""
    u = Ui('Lair Gate Screen', (1560, 900), 3.5, 'ContestGate', bg='120c0a'); X, W = 44, u.w - 88; cw = (W - 3 * 18) / 4
    with u.group('Front') as f:
        u.icon('claw', X + 34, 66, 78, RED, 'Claw'); u.text('Be the Monster', X + 92, 66, 70, kind='Head', max=700, name='Heading'); u.text('One of you is it. Nobody chooses who.', X + W, 66, 38, 'e88a72', align='right', max=700, fit=.7, name='Step'); u.box(X, 118, W, 4, '4a1812', 2, name='Line')
        for i, (pic, t) in enumerate(MODES):
            x, y = X + i * (cw + 18), 146; b = u.box(x, y, cw, 420, CARD, 18, LINE, name=t)
            with u.inside(b.node): q = u.picture(pic, x + 10, y + 10, cw - 20, 210); q.set(m_PreserveAspect=0); u.box(x + 10, y + 214, cw - 20, 6, RED, 3); u.text(t, x + 22, y + 268, 44, kind='Head', max=cw - 40, name='Title'); u.wrap(LAIR[i][2], x + 22, y + 334, cw - 40, 32, DIM, 38, 'Label', lines=2, name='About')
        play = u.button('Go to the Night House', X, 604, W, 156, 'main', 66, icon='door', name='Play')
    with u.group('Question', active=False) as q:
        u.icon('claw', u.w / 2, 150, 150, RED, 'Picture'); u.wrap('Do you want to go to the Night House?', u.w / 2, 290, W, 82, TEXT, 100, 'Head', 'center', 1, name='Question'); u.wrap('Everybody votes there for a map and a hunt. Then it picks one of you.', u.w / 2, 384, W, 40, DIM, 48, 'Label', 'center', 1, name='How'); yes = u.button('Yes, let\u2019s go', X, 450, W, 176, 'main', 66, sub='You open a new Night House', name='Yes'); no = u.button('Not now', X, 648, W, 112, size=46, name='Not now')
    n = u.text('Friends can join you there with the same code.', u.w / 2, 828, 34, DIM, align='center', max=W, fit=.7, name='Note'); u.script.set(place=11, front=f, question=q, play=play, yes=yes, no=no, note=n); return u
def contest_stand(): return _stand('Contest Stand Screen', PARTY, 0, 'Do it only when Simon says so.', '15100c')
def lair_stand(): return _stand('Lair Stand Screen', LAIR, 1, 'One monster, at full strength', '120c0a')
def _stand(name, LIST, lair, rule, bg):
    """The screen of one machine in the Party Room, or of one cage in the Night House: what it is, how it goes, and who wants it."""
    u = Ui(name, (1180, 960), 2.30, 'ContestStand', bg=bg); X, W = 40, u.w - 80; ic, t, s, c = LIST[0]; pic = u.icon(ic, X + 118, 154, 220, c, 'Picture'); ti = u.text(t, X + 262, 116, 92, TEXT, 'Head', max=W - 262, fit=.6, name='Title'); st = u.box(X, 286, W, 10, c, 5, name='Colour'); li = u.text(s, X + 262, 214, 46, DIM, max=W - 262, fit=.7, name='Line'); R = []
    for i in range(3): u.icon('dot', X + 18, 346 + i * 106, 30, ACCENT, f'Point {i + 1}'); R.append(u.wrap(rule, X + 50, 346 + i * 106, 760, 41, TEXT, 46, 'Label', lines=2, name=f'Rule {i + 1}'))
    b = u.box(X + W - 270, 330, 270, 276, CARD, 20, LINE, name='Tally')
    with u.inside(b.node): n = u.text('0', X + W - 135, 440, 170, DIM, 'Head', 'center', max=250, name='Count'); v = u.text('votes', X + W - 135, 564, 40, DIM, align='center', max=250, name='Votes')
    V = []; g = W / 12
    for k in range(12):
        ring = u.icon('dot', X + g * (k + .5), 676, 74, TEXT, f'Voter {k + 1}'); ring.node.active = False
        with u.inside(ring.node): V.append(u.icon('dot', X + g * (k + .5), 676, 60, '6b5038', 'Fur'))
    vote_ = u.button('Vote for this', X, 742, W, 176, 'main', 72, name='Vote'); u.script.set(lair=lair, pictures=[PC.icon('icon_' + q[0]) for q in LIST], colors=[rgba(q[3]) for q in LIST], picture=pic, stripe=st, title=ti, line=li, count=n, votes=v, rules=R, vote=vote_, voters=V); return u
def hall_board():
    """The big board over the stage of the Party Room."""
    u = Ui('Hall Board', (1800, 950), 5.4, 'HallBoard', bg='15100c'); X, W = 48, u.w - 96; t = u.text('What do we play?', X, 88, 104, ACCENT, 'Head', max=W * .8, name='Title'); c = u.text('30', X + W, 92, 132, ACCENT, 'Head', 'right', max=W * .18, name='Clock'); now = u.text('Press the button on one of the four machines. The first vote starts the clock.', X, 184, 46, max=W, fit=.7, name='Now'); L = []; w = (W - 24) / 2
    for i, (ic, n, s, col) in enumerate(PARTY):
        x, y = X + i % 2 * (w + 24), 236 + i // 2 * 172; b = u.box(x, y, w, 156, CARD, 18, name=n)
        with u.inside(b.node): u.icon(ic, x + 84, y + 78, 112, col, 'Picture'); d = dict(back=b, name=u.text(n, x + 162, y + 56, 54, TEXT, 'Head', max=w - 300, fit=.6, name='Name'), votes=u.text('2', x + w - 32, y + 58, 72, ACCENT, 'Head', 'right', max=110, name='Votes')); k = u.box(x + 162, y + 112, w - 194, 20, OFF, 10, name='Rail'); d['bar'] = u.part(k.node, col, 10, .5)
        L.append(d)
    u.text('How hard?', X, 634, 46, DIM, name='How hard'); lw = (W - 280 - 32) / 3; V = [u.button(l, X + 280 + i * (lw + 16), 588, lw, 126, size=48, sub=s, name=l) for i, (l, s) in enumerate((('Uneasy', 'Gentle'), ('Dreadful', 'As it should be'), ('Nightmare', 'You asked for it')))]
    u.box(X, 746, W, 4, '3a3424', 2, name='Rule'); q = u.wrap('This Party Room\u2019s code is APE123. Anyone can join.', X, 806, W, 54, TEXT, 62, 'Label', lines=1, name='Code'); u.text('Other codes go into the computer by the coats.', X, 886, 38, DIM, max=W, name='Where'); u.script.set(title=t, now=now, clock=c, code=q, lines=L, levels=V); return u
def lair_board():
    """The big board of the Night House: the maps to vote for and how the hunts stand, and then the draw."""
    u = Ui('Lair Board', (1800, 950), 5.4, 'LairBoard', bg='120c0a'); X, W = 48, u.w - 96; S = u.script; M, K = [], []
    with u.group('Vote Page') as p0:
        t = u.text('Who will it be tonight?', X, 78, 92, 'ff7a5a', 'Head', max=W * .8, name='Title'); c = u.text('30', X + W, 82, 120, ACCENT, 'Head', 'right', max=W * .18, name='Clock'); now = u.text('Press a map here, and a button at one of the four cages. The first vote starts the clock.', X, 162, 42, max=W, fit=.7, name='Now'); w = (W - 54) / 4
        for i, (j, p, n, m) in enumerate(WHERE):
            x, y = X + i * (w + 18), 206; k = u.card(n, x, y, w, 348, 18)
            with u.inside(k.node): q = u.picture(p, x + 10, y + 10, w - 20, 210); q.set(m_PreserveAspect=0); u.box(x + 10, y + 214, w - 20, 6, MAPS[j], 3); u.text(n, x + 20, y + 254, 42, kind='Head', max=w - 110, fit=.7, name='Title'); u.text(m, x + 20, y + 294, 27, DIM, max=w - 40, name='About'); v = u.text('2', x + w - 22, y + 258, 58, ACCENT, 'Head', 'right', max=80, name='Votes'); r = u.box(x + 20, y + 320, w - 40, 12, OFF, 6, name='Rail'); M.append(dict(card=k, votes=v, bar=u.part(r.node, 'e8483a', 6, .5)))
        for i, (ic, n, s, col) in enumerate(LAIR):
            x, y = X + i * (w + 18), 574; b = u.box(x, y, w, 96, CARD, 14, name=n)
            with u.inside(b.node): u.icon(ic, x + 46, y + 48, 64, col, 'Picture'); d = dict(back=b, name=u.text(n, x + 92, y + 34, 36, TEXT, 'Head', max=w - 176, fit=.6, name='Name'), votes=u.text('2', x + w - 20, y + 40, 52, ACCENT, 'Head', 'right', max=70, name='Votes')); k = u.box(x + 92, y + 68, w - 176, 12, OFF, 6, name='Rail'); d['bar'] = u.part(k.node, col, 6, .5)
            K.append(d)
        u.text('How hard?', X, 744, 42, DIM, name='How hard'); lw = (W - 260 - 32) / 3; V = [u.button(l, X + 260 + i * (lw + 16), 690, lw, 108, size=44, sub=s, name=l) for i, (l, s) in enumerate((('Uneasy', 'Gentle'), ('Dreadful', 'As it should be'), ('Nightmare', 'You asked for it')))]
        u.box(X, 816, W, 4, '3a1f18', 2, name='Rule'); q = u.wrap('This Night House\u2019s code is APE123. Anyone can join.', X, 856, W, 46, TEXT, 54, 'Label', lines=1, name='Code'); u.text('Other codes go into the computer in the keeper\u2019s room.', X, 912, 34, DIM, max=W, name='Where')
    with u.group('Draw Page', active=False) as p1:
        pl = u.text('One Player, The Sanctuary', u.w / 2, 86, 60, 'e88a72', 'Head', 'center', max=W, fit=.6, name='Plan'); e = u.box(X, 140, W, 10, LINE, 5, name='Strip'); f = u.picture('BeastHowler', u.w / 2 - 330, 182, 660, 310, 'Face'); f.set(m_PreserveAspect=1); wh = u.text('Somebody', u.w / 2, 606, 190, TEXT, 'Head', 'center', max=W - 60, fit=.35, name='Who'); un = u.text('It is choosing', u.w / 2, 778, 66, DIM, align='center', max=W, fit=.5, name='Under')
    S.set(votePage=p0, drawPage=p1, title=t, now=now, clock=c, code=q, maps=M, kinds=K, levels=V, plan=pl, who=wh, under=un, face=f, faces=[PC.picture(b[0]) for b in BEASTS], edge=e); return u
def way_home():
    """Beside the way out of the Party Room."""
    u = Ui('Way Home Screen', (900, 620), 1.55, 'WayHome', bg='0e1510'); X, W = 40, u.w - 80; t = u.text('Back to the Canopy', u.w / 2, 96, 72, kind='Head', align='center', max=W, fit=.7, name='Title'); n = u.wrap('The horror maps, the shop and the mine are there.', u.w / 2, 190, W, 38, DIM, 46, 'Label', 'center', 2, name='Note')
    a = u.button('Leave the Party Room', X, 330, W, 220, 'main', 56, icon='door', name='Leave'); y = u.button('Yes, leave', X, 300, W, 140, 'danger', 52, name='Yes', active=False); k = u.button('Stay here', X, 460, W, 110, size=46, name='Stay', active=False); u.script.set(leave=a, yes=y, no=k, title=t, note=n); return u
def contest_board():
    """The scoreboard of a party game."""
    u = Ui('Contest Board', (1560, 936), 2.6, 'ContestBoard', press=False); X, W = 44, u.w - 88; t = u.text('Simon Says  3 of 18', X, 66, 68, ACCENT, 'Head', max=W * .8, name='Title'); c = u.text('4', X + W, 66, 84, TEXT, 'Head', 'right', max=W * .18, name='Clock'); now = u.text('Simon says: hands up', X, 146, 50, max=W, fit=.7, name='Now'); u.box(X, 192, W, 4, '3a3424', 2, name='Rule'); L = []; w = (W - 24) / 2
    for i in range(12):
        x, y = X + i // 6 * (w + 24), 216 + i % 6 * 98; b = u.box(x, y, w, 86, CARD, 12, name=f'Line {i + 1}')
        with u.inside(b.node): d = dict(row=b.node, back=b, name=u.text('Ape', x + 24, y + 43, 40, max=w * .42, name='Name'), state=u.text('Still in', x + w - 150, y + 43, 32, DIM, align='right', max=w * .32, name='State'), pips=[u.icon('dot', x + w - 116 + k * 42, y + 43, 38, ACCENT, f'Chance {k + 1}') for k in range(3)])
        L.append(d)
    r = u.wrap('Do it only when Simon says so. If he does not say it, do nothing.', X, 836, W, 32, DIM, 42, 'Label', lines=2, name='Rules'); u.script.set(title=t, now=now, clock=c, rules=r, lines=L); return u

SCREENS = dict(TroopBoard=board, VoteScreen=vote, PartyBoard=party, ShopScreen=shop, WardrobeScreen=wardrobe, SettingsScreen=settings_wall, WelcomeBoard=welcome, WristMenu=wrist, Results=results, Hud=hud, WatchFace=watch, NameTag=nametag, FormScreen=form_screen, HuntHud=hunt_hud, SandFloor=sand_floor, SandControl=sand_control, SandRange=sand_range, SandPress=sand_press, SandCopy=sand_copy, SandToys=sand_toys, ClimbBoard=climb_board, SandGate=sand_gate, ContestGate=contest_gate, ContestStand=contest_stand, LairGate=lair_gate, LairStand=lair_stand, LairBoard=lair_board, HallBoard=hall_board, WayHome=way_home, ContestBoard=contest_board, OutfitScreen=SH.outfit, CoinScreen=SH.coins, ModShopScreen=SH.modshop, CrusherScreen=SH.crusher, ChessScreen=SH.chess)
def build():
    out = {}
    for k, f in SCREENS.items(): r = f(); out[k] = File(f'{FOLDER}/{(r if isinstance(r, Node) else r.root).name}.prefab', [r if isinstance(r, Node) else r.root]).save()
    have = set(map(chr, FT.CHARS)) | {'\n'}; assert ALL_TEXT <= have, sorted(ALL_TEXT - have); return out
if __name__ == '__main__': PC.sprites(); print(len(build()), 'screens')
