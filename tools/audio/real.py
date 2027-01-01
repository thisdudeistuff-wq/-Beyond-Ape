# Recorded sounds (public domain, see cc0/CREDITS.md) for everything that is heard all the time: hands on every kind of floor, keys, and flesh.
# They are layered, so that a palm still sounds like a palm and not like a shoe. Read by tools/unity/audio.py after play.py; what has the same name replaces the older sound.
import functools, re
@functools.lru_cache(None)
def _raw(f):
    p = os.path.join(os.path.dirname(__file__), 'cc0', f); x = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', p, '-ac', '1', '-ar', str(SR), '-f', 'f32le', '-'], stdout=subprocess.PIPE, check=True).stdout, '<f4').astype('f8'); e = np.abs(x); a = max(0, int(np.argmax(e > e.max() * .06)) - 30); return x[a:] / e.max()
def cc(f, rate=1., lo=None, hi=None):
    """One recording, faster or slower, with only part of its pitch range."""
    x = _raw(f); n = int(len(x) / rate); x = np.interp(np.arange(n) * rate, np.arange(len(x)), x); return filt(x, lo, hi) if lo or hi else x
def lev(x, w=.08):
    """How loud its loudest moment is, to an ear, in decibels."""
    m = x if x.ndim == 2 else x[:, None]; y = filt(m, 110, 9000, 1); y = ((y + .6 * filt(m, 1500, 7000, 1)) ** 2).mean(1); k = max(1, int(w * SR)); c = np.cumsum(np.r_[0, y]); e = (c[k:] - c[:-k]) / k if len(y) > k else np.array([y.sum() / k]); return 10 * np.log10(e.max() + 1e-12)
def to(x, db, peak=.8):
    """Bring it to that loudness. What sticks out is rounded off instead of turned up."""
    for _ in range(3): x = x * 10 ** ((db - lev(x)) / 20); m = np.abs(x); x = np.where(m > peak * .6, np.sign(x) * (peak * .6 + peak * .4 * np.tanh((m - peak * .6) / (peak * .4))), x)
    return x
def SFX_COUNT(k): return max(1, sum(q.startswith(k) and q[len(k):].isdigit() for q in SFX))
def lay(d, *q): o = box(d); [put(o, x, at, g) for x, at, g in q]; return o
def palm(h, i): return cc('slap-1.mp3', [1, 1.07, .94, 1.03][i % 4], 260, 1700 + 900 * h)
def weight(i, f=70, k=30): return heel(f * [1, 1.06, .95, 1.02][i % 4], k, .22)
STEPS = dict(
    carpet=lambda i, h: lay(.42, (cc(f'footstep_carpet_00{i}.mp3', .92, None, 3200), 0, 1), (cc(f'cloth{i % 4 + 1}.mp3', 1.2, 300, 3600), .012, .20 + .12 * h), (weight(i, 62, 26), 0, .35)),
    concrete=lambda i, h: lay(.42, (cc(f'footstep_concrete_00{i}.mp3', .95, None, 5000), 0, 1), (cc(f'footstep0{i}.mp3', 1, 300, 6000), .008, .30 + .20 * h), (palm(h, i), 0, .16)),
    tile=lambda i, h: lay(.46, (cc(f'footstep_concrete_00{i}.mp3', 1.08), 0, .8), (palm(h, i), 0, .34), (cc(f'impactPlate_light_00{i}.mp3', 1.25, 700, 6500), 0, .10 + .06 * h), (cc(f'footstep0{i + 4}.mp3', 1.1, 900, 7000), .02, .14)),
    wood=lambda i, h: lay(.5, (cc(f'footstep_wood_00{i}.mp3', 1.04), 0, 1), (cc(f'impactWood_light_00{i}.mp3', .82, 160, 3000), 0, .26 + .10 * h), (palm(h, i), 0, .10), *([(cc('creak1.mp3', 1.1, 250, 2400), .05, .07)] if i == 3 else [])),
    metal=lambda i, h: lay(.7, (cc(f'footstep_concrete_00{i}.mp3', .88, None, 1600), 0, 1), (cc(f'impactMetal_light_00{i}.mp3', .62, 180, 4200), 0, .20 + .10 * h), (cc(f'impactTin_medium_00{i}.mp3', .7, 120, 2600), .002, .22), (palm(h, i), 0, .12)),
    wall=lambda i, h: lay(.42, (cc(f'impactSoft_medium_00{i}.mp3', 1.05), 0, .7), (cc(f'impactPlank_medium_00{i}.mp3', 1.05, 90, 1900), 0, .42 + .15 * h), (palm(h, i), 0, .16)),
    glass=lambda i, h: lay(.5, (cc(f'footstep_concrete_00{i}.mp3', 1.1, None, 3000), 0, .8), (cc(f'impactGlass_light_00{i}.mp3', .72, 500, 6500), 0, .16 + .08 * h), (palm(h, i), 0, .24)),
    leaf=lambda i, h: lay(.6, (cc(f'footstep_grass_00{i}.mp3', 1), 0, .8), (cc(f'leaves-{i + 1}.mp3', 1.15, 700, 8000), 0, .28 + .14 * h), (cc(f'footstep_snow_00{i}.mp3', 1.2, 500, 6000), .015, .22), (weight(i, 60), 0, .25)),
    wet=lambda i, h: lay(.75, (cc(f'footstep_concrete_00{i}.mp3', .9, None, 900), 0, .8), (cc(f'splash-{i + 1}.mp3', 1.15 - .2 * h, 250, 5600), .004, .34 + .26 * h), (cc(f'squish-{i + 1}.mp3', 1.1, 300, 3200), .02, .14), (palm(h, i), 0, .16)),
    rock=lambda i, h: lay(.5, (cc(f'footstep_concrete_00{i}.mp3', .88, None, 4000), 0, 1), (cc(f'footstep_snow_00{i}.mp3', 1.1, 400, 6500), .006, .42 + .2 * h), (cc(f'footstep0{i + 2}.mp3', .92, 500, 5000), .015, .30)))
for _k, _f in STEPS.items():
    sfx('step_' + _k, 4)(lambda i, f=_f: fade(to(f(i, 0), -24, .6), .0008, .07)); sfx('run_' + _k, 4)(lambda i, f=_f: fade(to(lay(.8, (f(i, 1), 0, 1), (cc(f'impactSoft_medium_00{i}.mp3', .9), 0, .5)), -20.5, .75), .0006, .08))
def _slap(k, n, *more): sfx('slap_' + k, n)(lambda i: fade(to(lay(.9, (STEPS[k](i, 1), 0, 1), (cc('slap-1.mp3', [1, .93, 1.06, .97][i], 180, 5200), 0, .55), (cc(f'impactPunch_medium_00{i}.mp3', 1, None, 1800), 0, .5), *[(cc(m.format(i), r, 150, 6000), 0, g) for m, r, g in more]), -18.5, .85), .0005, .1))
_slap('carpet', 4); _slap('wall', 4, ('impactWood_medium_00{}.mp3', 1, .3)); _slap('concrete', 4); _slap('metal', 4, ('impactMetal_medium_00{}.mp3', .8, .26)); _slap('tile', 4, ('impactPlate_medium_00{}.mp3', 1.1, .14)); _slap('wood', 4, ('impactWood_medium_00{}.mp3', .9, .5)); _slap('wet', 4, ); _slap('glass', SFX_COUNT('slap_glass'), ('impactGlass_medium_00{}.mp3', .9, .22)); _slap('leaf', SFX_COUNT('slap_leaf')); _slap('rock', 3)
@sfx('jump', 3)
def _(i): return fade(to(lay(.5, (cc(f'cloth{i + 1}.mp3', .85, 160, 4200), 0, .9), (cc(f'impactSoft_medium_00{i}.mp3', .8), 0, .5)), -27, .5), .002, .12)
@sfx('land_soft', 3)
def _(i): return fade(to(lay(.55, (cc(f'impactSoft_heavy_00{i}.mp3', .95), 0, 1), (cc(f'cloth{i + 2}.mp3', .9, 200, 3800), .01, .35)), -24, .7), .001, .12)
@sfx('land_hard', 3)
def _(i): return fade(to(lay(.8, (cc(f'impactSoft_heavy_00{i}.mp3', .78), 0, 1), (cc(f'impactPunch_heavy_00{i}.mp3', .8, None, 1600), 0, .7), (cc(f'cloth{i + 1}.mp3', .8, 200, 4000), .012, .4)), -20, .8), .0008, .16)
# ---- keys: down, and a softer click as each one comes back up
def _key(f, r, db, up=.075): x = cc(f, r, 140, 9000); return fade(to(lay(.24, (x, 0, 1), (cc(f, r * 1.22, 900, 9000), up, .26), (cc('impactSoft_medium_003.mp3', 1.5, None, 700), 0, .10)), db, .5), .0004, .04)
@sfx('key', 6)
def _(i): return _key(['keyboard-letter-soft.flac', 'keyboard-letter-medium.flac', 'keyboard-letter-firm.flac'][i % 3], [1, .97, 1.03, 1.06, 1.02, .95][i], -31, [.075, .082, .070, .088, .078, .092][i])
@sfx('key_space')
def _(i): return _key('keyboard-space-medium.flac', .94, -30, .10)
@sfx('key_enter')
def _(i): return _key('keyboard-return-medium.flac', .92, -29, .11)
# ---- flesh
@sfx('squish', 3)
def _(i): return fade(to(lay(.6, (cc(f'squish-{i + 1}.mp3', .82, 120, 5200), 0, 1), (cc(f'squish-{i + 3}.mp3', .62, 90, 2600), .04, .6), (weight(i, 74, 22), 0, .3)), -25, .7), .002, .12)
@sfx('crunch', 3)
def _(i): return fade(to(lay(.7, (cc(f'chop_food-{i + 1}.mp3', .62, 90, 6500), 0, 1), (cc(f'twig_snap-{i % 2 + 1}.mp3', .7, 200, 6000), .012, .55), (cc(f'squish-{i + 2}.mp3', .7, 120, 3600), .03, .5), (cc(f'impactPunch_heavy_00{i}.mp3', .85, None, 1200), 0, .5)), -22, .8), .0008, .14)
@sfx('stab')
def _(i): return fade(to(lay(1.0, (cc('knifeSlice.mp3', .86, 900, 9000), 0, .40), (cc('impactPunch_medium_002.mp3', .85, None, 1500), .035, .8), (cc('squish-2.mp3', .74, 110, 4200), .045, 1), (cc('squish-4.mp3', .60, 90, 2400), .20, .55), (cc('twig_snap-1.mp3', .75, 250, 4000), .05, .25)), -21, .8), .001, .2)
@sfx('unstick')
def _(i): return fade(to(lay(1.0, (cc('squish-3.mp3', .7, 110, 4600)[::-1], 0, .7), (cc('squish-5.mp3', .8, 130, 5200), .30, 1), (cc('knifeSlice2.mp3', .95, 1500, 9000), .26, .28)), -23, .75), .01, .2)
@sfx('cut', 2)
def _(i): return fade(to(lay(.8, (cc(['knifeSlice.mp3', 'knifeSlice2.mp3'][i], 1.05, 700, 10000), 0, .6), (cc(f'squish-{i + 1}.mp3', .9, 130, 5000), .05, 1), (cc(f'impactPunch_medium_00{i}.mp3', 1, None, 1400), .03, .6)), -22, .8), .001, .16)
@sfx('cut_off', 3)
def _(i):
    # one clean stroke: steel, bone that gives at once, and only then what is wet about it
    return fade(to(lay(1.1, (cc(['knifeSlice.mp3', 'knifeSlice2.mp3', 'knifeSlice.mp3'][i], [.92, .88, .82][i], 700, 10000), 0, .75), (cc(f'chop_food-{i + 1}.mp3', .78, 110, 7000), .045, 1), (cc(f'twig_snap-{i % 2 + 1}.mp3', .66, 200, 6500), .052, .45), (cc(f'impactPunch_heavy_00{i}.mp3', .8, None, 1100), .04, .8), (cc(f'squish-{i + 2}.mp3', .68, 90, 4400), .09, .9), (cc(f'squish-{i + 1}.mp3', .52, 80, 2200), .26, .5)), -19, .9), .001, .24)
@sfx('heart_wet')
def _(i): t = heel(58, 20, .22); return fade(to(lay(.6, (t, 0, 1), (cc('squish-1.mp3', .55, 80, 1100), .01, .22), (heel(68, 26, .2), .20, .7), (cc('squish-2.mp3', .6, 80, 1000), .21, .16)), -27, .6), .004, .1)
@sfx('tear_open')
def _(i):
    # ribs first, one after another, then everything that held on, and then what was underneath
    q = [(cc(f'chop_food-{k % 3 + 1}.mp3', .55 + .05 * k, 90, 6000), .02 + .055 * k + .01 * (k % 2), .9 - .08 * k) for k in range(6)] + [(cc(f'twig_snap-{k % 2 + 1}.mp3', .62 + .07 * k, 180, 6500), .04 + .07 * k, .5) for k in range(4)]
    return fade(to(lay(1.7, *q, (cc('zipper-1.mp3', .42, 160, 2600)[:N(.5)] * bell(.5), .02, .35), (cc('squish-5.mp3', .55, 80, 4200), .28, 1), (cc('squish-3.mp3', .48, 80, 2600), .46, .8), (cc('impactPunch_heavy_002.mp3', .7, None, 900), 0, .9)), -18, .9), .001, .3)
@sfx('draw')
def _(i): return fade(to(cc('drawKnife1.mp3', .82, 300, 9000), -27, .6), .002, .1)

# ---------------------------------------------------------------------------------------------- how loud everything is
# Every sound used to be turned up as far as it goes. Now each kind has a loudness of its own, and only the monsters and the worst moments are really loud.
KINDS = [(r'scream|.*roar|jumpscare|tv_face|maul_|husk_scream|husk_grab|hark_screech|lank_charge|great_bell|church_bell|boom|ready$', -14.5), (r'tear_|flesh|bite|grab_|slam_body|remains|splat|smack|punch|bones|flop|chew|cut|stab', -17), (r'ui_hover', -36), (r'ui_|keytone|chess_', -28), (r'key|mod_|denied|tape_get|pick_away|pick_out|insert', -26),
    (r'coins|buy|score|lap|ring$|level|unlock|powerup|cheer|chime|yourturn|count|step_made|crush_done|valve_done|m_win|m_lose|role_|ready', -22), (r'toy_|squeak|quack|bounce|melon|boing', -22), (r'pick_|ore_|amber|pack_full|press_|crush|ratchet|lump', -21.5), (r'.*drip|.*drop|whisper|drag|nails|knock|tannoy|phone|park_|corn_|crow|mill_|husk_rustle|pool_far|yellow_|pipes_|pool_', -21), (r'heart|near_breath|dying|groan|strain', -20), (r'.*step\d', -18.5)]
def master(name, x):
    """Down to the loudness of its kind. Never up."""
    if name in MINE: return x
    want = next((v for k, v in KINDS if re.match(k, name)), -19.5); return x * 10 ** (min(0, want - lev(np.asarray(x, 'f8'))) / 20)
def master_loop(name, x):
    x = np.asarray(x, 'f8'); return x * 10 ** (min(0, (-25 if name.startswith(('a_', 'gale', 'falls')) else -23) - lev(x, 1.)) / 20)
