using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// This player as the monster. Nothing here happens by touch alone: hands take hold when the grip is squeezed on somebody, hit when they are closed and
    /// swung, and shove when they are open and pushed. The Skulk also has a blade on its back, and the Goliath a hook on a chain.
    /// It asks; the host decides, and tells everyone what they see and hear.
    /// </summary>
    [DefaultExecutionOrder(6)]
    public sealed class Hunter : MonoBehaviour
    {
        public static Hunter Instance { get; private set; }
        public PlayerRig rig; [Tooltip("Marks the other monsters through walls.")] public Material sense; [Tooltip("A faint red light around a monster's own head, so that it can see in the dark.")] public Light night;
        /// <summary>How long after squeezing a hand may still find somebody to hold, and how long a hand has to have been shut before it counts as a fist.</summary>
        private const float Early = 0.14f, Shut = 0.2f;
        private float sight, seizeAt = -9, againAt, maskAt, maskFor = 1, hookAt, hookFor = 1; private bool was; private BeastKind last; private readonly Transform[] marks = new Transform[14]; private Mesh ball;
        private readonly float[] squeeze = { -9, -9 }, hitAt = { -9, -9 }, wallAt = { -9, -9 }; private readonly bool[] inside = new bool[2]; private readonly Vector3[] from = new Vector3[2], arm = new Vector3[2], rel = new Vector3[2];

        private void Awake() { Instance = this; rig.Slapped += Wall; }
        private void OnDestroy() { if (Instance == this) Instance = null; if (rig) rig.Slapped -= Wall; if (ball) Destroy(ball); }

        public static bool Me(out PlayerRow r) { r = default; return RoomState.Instance && RoomState.Instance.Me(out r); }
        /// <summary>One of the monsters, disguised or not.</summary>
        public static bool Is => Me(out PlayerRow r) && r.beast;
        /// <summary>A monster that looks like one.</summary>
        public static bool Shows => Me(out PlayerRow r) && r.Shows;
        public static bool Hunting => GameDirector.Instance && GameDirector.Instance.IsSpawned && GameDirector.Instance.Mode != GameMode.Expedition;
        /// <summary>Seconds until the monsters are let loose.</summary>
        public static float Until { get { GameDirector g = GameDirector.Instance; if (!g || loose == g || g.Sandbox || g.Elapsed > Game.Head + 3) return 0; return Mathf.Max(0.1f, Game.Head - g.Elapsed); } }
        private static GameDirector loose;
        /// <summary>The host has said so. Its clock decides, because it is the one that says no.</summary>
        public static void Loose(GameDirector g) => loose = g;

        // ---- the disguise, and the wait after the hook
        public static bool Shape => Hunting && GameDirector.Instance.Mode == GameMode.Shapeshifter && Is;
        public float MaskLeft => Mathf.Max(0, maskAt - Time.time); public float MaskCharge => Mathf.Clamp01(1 - MaskLeft / Mathf.Max(0.1f, maskFor));
        public void MaskWaits(float s) { maskAt = Time.time + s; maskFor = s; }
        public float HookLeft => Mathf.Max(0, hookAt - Time.time); public float HookCharge => Mathf.Clamp01(1 - HookLeft / Mathf.Max(0.1f, hookFor));
        public void HookWaits(float s) { hookAt = Time.time + s; hookFor = s; }
        private void Mask()
        {
            if (!Shape) return; if (MaskLeft > 0.05f || Until > 0) { Sound.Ui("ui_bad", 0.5f); return; } if (Me(out PlayerRow r) && r.masked && !rig.Room(Catalog.Of(r.kind).size)) { App.Say("There is no room to change here.", Tone.Bad); return; } MaskWaits(0.6f); GameDirector.Instance.MaskRpc(); // the real wait follows when it has worked
        }

        private void LateUpdate()
        {
            bool shows = Hunting && Shows, here = App.Instance && App.Instance.There; BeastKind now = last; if (shows && Me(out PlayerRow mine)) { rig.form = Catalog.Of(mine.kind); now = mine.kind; } rig.Resize(shows ? rig.form.size : 1, Time.deltaTime); if (!shows) { rig.form = null; drawn = -1; } if (shows != was || now != last) { was = shows; last = now; drawn = -1; if (shows) { rig.torch = false; hookAt = 0; } } See(shows && here); Marks(shows && here); float dt = PlayerRig.Tick; Moved(dt);
            if (!Hunting || !here || !Me(out PlayerRow me) || me.status != Status.Alive || rig.held || !me.beast) { drawn = -1; return; } HandControls L = rig.controls[0], R = rig.controls[1]; bool desk = !rig.InHeadset; if (L.clickDown || R.clickDown || desk && rig.Desk.mask) Mask(); if (shows && Until <= 0 && rig.dazed <= 0 && rig.Size > rig.form.size * 0.96f) Hands(me, desk, dt); else drawn = -1;
        }
        /// <summary>A monster has no lamp and does not need one.</summary>
        private void See(bool on)
        {
            sight = Mathf.MoveTowards(sight, on ? 1 : 0, Time.deltaTime * 1.4f); Level.Sight = Mathf.Max(sight * 0.55f, Mods.On(Mod.Eyes) ? 0.75f : 0); if (!night) return; night.enabled = sight > 0.01f; night.intensity = sight * 1.5f; if (sight > 0) night.transform.position = rig.Head + Vector3.up * 0.1f;
        }
        private void OnDisable() { Level.Sight = 0; if (night) night.enabled = false; sight = 0; }

        // ---- what the hands are doing ----------------------------------------------------------------------------------------
        /// <summary>How each hand moves compared to the body it belongs to. Somebody who swings past at full speed with still arms is not punching.</summary>
        private void Moved(float dt)
        {
            for (int i = 0; i < 2; i++) { Vector3 r = rig.hands[i] - rig.Head, v = dt > 0 ? (r - arm[i]) / dt : Vector3.zero; arm[i] = r; if (v.sqrMagnitude > 900) v = Vector3.zero; rel[i] = Vector3.Lerp(rel[i], v, Turn.Ease(dt, 34)); if (rig.controls[i].gripDown) squeeze[i] = Time.time; }
        }
        /// <summary>Shut for long enough that it was not meant to take hold of anything, or shut with the trigger.</summary>
        private bool Fist(int i) { HandControls c = rig.controls[i]; return c.tracked && (c.trigger > 0.6f || c.Holding && Time.time - squeeze[i] > Shut); }
        private bool Open(int i) { HandControls c = rig.controls[i]; return c.tracked && c.trigger < 0.4f && c.grip < 0.4f; }
        private bool Mine(int i) => (i == 0 ? gripL : gripR) != Grip.None;
        /// <summary>Whether a squeeze of this hand belongs to somebody alive, or to the blade, rather than to something lying on the floor.</summary>
        public bool Wants(int i) => Shows && rig.form != null && (drawn == i || Reaching(i) || (rig.InHeadset ? Near(i, Reach, out _, out _, out _) : Ahead(DeskReach, out _, out _, out _)));
        private float Reach => 0.10f + 0.05f * rig.Size; private const float DeskReach = 2.3f;

        /// <summary>Whoever this hand is on, or went through since the last frame, and which part of them.</summary>
        private bool Near(int i, float reach, out NetPlayer who, out Grip g, out Vector3 at)
        {
            who = null; g = Grip.None; at = rig.hands[i]; float best = reach; Vector3 a = from[i], b = rig.hands[i], c = rig.tips[i]; if ((a - b).sqrMagnitude > 1) a = b; foreach (NetPlayer p in NetPlayer.All)
            {
                if (!Prey(p) || (p.Shown.head - b).sqrMagnitude > 4) continue; for (int k = 0; k < 4; k++) { Vector3 q = k == 3 ? c : Vector3.Lerp(b, a, k * 0.33f); Grip z = Killing.Nearest(p.ape, q, out float d); if (d < best) { best = d; who = p; g = z; at = q; } }
            }
            return who;
        }
        /// <summary>On a flat screen: whoever is in the middle of the view and close enough, and the part that is looked at.</summary>
        private bool Ahead(float reach, out NetPlayer who, out Grip g, out Vector3 at)
        {
            who = null; g = Grip.None; at = rig.Head; float best = 0.72f; Vector3 f = rig.HeadRot * Vector3.forward; foreach (NetPlayer p in NetPlayer.All)
            {
                if (!Prey(p)) continue; Vector3 m = p.Shown.head + Vector3.down * 0.22f, d = m - rig.Head; float l = d.magnitude; if (l > reach || !PhysicsWorld.Instance.Sees(rig.Head, m)) continue; float dot = Vector3.Dot(d / Mathf.Max(l, 0.01f), f); if (dot > best || l < 0.8f && dot > 0.2f) { best = dot; who = p; at = rig.Head + f * Mathf.Max(0.2f, Vector3.Dot(d, f)); }
            }
            if (who) g = Killing.Nearest(who.ape, at, out _); return who;
        }
        /// <summary>Somebody alive who can be hit. Whoever is in its own hands counts, for the hand that is free.</summary>
        private bool Prey(NetPlayer p) => !p.Local && p.Seen && !p.Row.beast && !Killing.Flying(p.Seat) && (p.Row.status == Status.Alive) && !Killing.Limp(p.Seat, out _);

        private void Hands(in PlayerRow me, bool desk, float dt)
        {
            int seat = me.seat; bool busy = Killing.By(seat, out _, out _); if (!busy && Time.time - seizeAt > 0.8f) { gripL = gripR = Grip.None; victim = null; } if (rig.form.arms == Arms.Blade) Steel(me, desk, dt); if (rig.form.arms == Arms.Chain) Throwing(me, desk); if (desk) { Keys(seat, busy); Remember(); return; }
            if (busy) { if (!Hurl(seat, false)) { Second(); Half(dt); } } else if (Time.time > againAt && Time.time - seizeAt > 0.3f && !Chain.Out(seat)) Take();
            for (int i = 0; i < 2; i++) if (!Mine(i) && drawn != i && Time.time - seizeAt > 0.15f) Hit(i); Remember();
        }
        private void Remember() { for (int i = 0; i < 2; i++) from[i] = rig.hands[i]; }
        /// <summary>A hand that has just been squeezed takes hold of what it is on. If both were squeezed together, both do.</summary>
        private void Take()
        {
            NetPlayer who = null; Grip l = Grip.None, r = Grip.None; for (int i = 0; i < 2; i++)
            {
                if (drawn == i || Reaching(i) || Time.time - squeeze[i] > Early || !rig.controls[i].Holding || HandsOn.Instance && HandsOn.Instance.Held(i) || !Near(i, Reach, out NetPlayer p, out Grip g, out _) || who && p != who) continue; who = p; if (i == 0) l = g; else r = g;
            }
            if (who) Seize(who, l, r);
        }
        private void Seize(NetPlayer who, Grip l, Grip r) { seizeAt = Time.time; victim = who; gripL = l; gripR = r; GameDirector.Instance.SeizeRpc((byte)who.Seat, l, r); for (int i = 0; i < 2; i++) if (Mine(i)) { squeeze[i] = -9; rig.Buzz(i, 1, 0.1f); } }
        private NetPlayer victim; private Grip gripL, gripR;
        /// <summary>One hand has somebody. The other can take hold as well, with a squeeze of its own, and where it does changes how it can end.</summary>
        private void Second()
        {
            if (!victim || !victim.Seen || Mine(0) == Mine(1)) return; int free = Mine(0) ? 1 : 0; if (drawn == free || Time.time - squeeze[free] > Early + 0.06f || !rig.controls[free].Holding) return; Grip g = Killing.Nearest(victim.ape, rig.hands[free], out float d), g2 = Killing.Nearest(victim.ape, rig.tips[free], out float d2); if (d2 < d) { d = d2; g = g2; } if (d > Reach + 0.05f) return;
            squeeze[free] = -9; if (free == 0) gripL = g; else gripR = g; GameDirector.Instance.GripRpc(gripL, gripR); rig.Buzz(free, 1, 0.1f);
        }
        private readonly float[] open = new float[2];
        /// <summary>One of two hands has let go and the other has not. They hang from the one that is left.</summary>
        private void Half(float dt) { for (int i = 0; i < 2; i++) { open[i] = rig.controls[i].Holding ? 0 : open[i] + dt; if (!Mine(0) || !Mine(1) || open[i] < 0.16f || open[1 - i] > 0) continue; if (i == 0) gripL = Grip.None; else gripR = Grip.None; GameDirector.Instance.GripRpc(gripL, gripR); return; } }
        /// <summary>Hands that had somebody have opened. A moving hand throws, as hard as it was moving; a still one puts them down.</summary>
        private bool Hurl(int me, bool now, Vector3? with = null)
        {
            if (!Killing.Victim(me, out int seat, out Vector3 head)) return false; bool xr = rig.InHeadset; if (with == null && (xr ? !Killing.Opened(me, rig) : !now)) return false; float k = rig.form.throws; Vector3 v = with ?? Vector3.zero;
            if (with != null) { } else if (xr) { for (int i = 0; i < 2; i++) { if (!Mine(i)) continue; Vector3 w = rig.swing[i].Release(Time.unscaledTimeAsDouble); if (w.sqrMagnitude > v.sqrMagnitude) v = w; } v = v.magnitude < 1.3f ? Vector3.ClampMagnitude(v, 0.8f) : v * (1.3f * k); } else v = (rig.HeadRot * Vector3.forward * 10 + Vector3.up * 1.8f) * k + rig.Velocity;
            v = Vector3.ClampMagnitude(v, Toss.Fastest); againAt = Time.time + 0.45f; seizeAt = Time.time; gripL = gripR = Grip.None; Killing.Fling(seat, me, head, v); GameDirector.Instance.ThrowRpc(head, v); return true;
        }

        // ---- hitting -----------------------------------------------------------------------------------------------------------
        /// <summary>Is this a fist on its way to somebody close by? It must not push the monster off the floor when it brushes it: people are low.</summary>
        public bool Punching(int i)
        {
            if (!Shows || rig.form == null || !rig.InHeadset || drawn == i || Mine(i) || rel[i].magnitude < Game.PunchFrom || !Fist(i)) return false; Vector3 h = rig.hands[i], way = rel[i].normalized; foreach (NetPlayer p in NetPlayer.All)
            {
                if (!Prey(p)) continue; Vector3 body = p.Shown.head + Vector3.down * 0.24f, to = body - h; float far = to.magnitude; if (far < 0.45f + 0.35f * rig.Size && (far < 0.24f || Vector3.Dot(way, to) > far * 0.72f)) return true;
            }
            return false;
        }
        /// <summary>A closed hand that is swung at somebody hits them. An open one that is pushed at them only moves them.</summary>
        private void Hit(int i)
        {
            bool fist = Fist(i), open = Open(i); if (!fist && !open || HandsOn.Instance && HandsOn.Instance.Held(i)) { inside[i] = false; return; } float speed = rel[i].magnitude; if (!Near(i, 0.05f + 0.045f * rig.Size, out NetPlayer p, out Grip g, out Vector3 at)) { inside[i] = false; return; }
            if (inside[i] || Time.time - squeeze[i] < Early && rig.controls[i].Holding) return; if (speed < (fist ? Game.PunchFrom : Game.ShoveFrom) || Vector3.Dot(rel[i], p.Shown.head + Vector3.down * 0.25f - (rig.hands[i] - rel[i] * 0.05f)) <= 0) return; if (open && rig.Solver.hands[i].touching) return;
            float wait = fist ? rig.form.recover : 0.55f; if (Time.time - hitAt[i] < wait) return; inside[i] = true; hitAt[i] = Time.time; Strike(p, fist ? Blow.Fist : Blow.Shove, g, rel[i] + Vector3.ClampMagnitude(rig.Velocity, 3) * 0.4f, at); rig.Buzz(i, fist ? 1 : 0.5f, fist ? 0.13f : 0.06f);
        }
        /// <summary>Show it here at once, and ask the host to make it true.</summary>
        private void Strike(NetPlayer p, Blow k, Grip g, Vector3 way, Vector3 at, int hand = 1) { way = Vector3.ClampMagnitude(way, 9); Blows.Mine(p.Seat, k, g, at, way); GameDirector.Instance.StrikeRpc((byte)p.Seat, k, g, way, at, (byte)hand); }
        /// <summary>Straight in, up to the guard. If they live, they are stuck on it.</summary>
        private void Stab(NetPlayer p, int h, Grip g, Vector3 way, Vector3 at) { g = g == Grip.Back ? Grip.Back : Grip.Chest; Grip s = g == Grip.Back ? Grip.SteelBack : Grip.Steel; Strike(p, Blow.Stab, g, way, at, h); if (h == 0) gripL = s; else gripR = s; victim = p; seizeAt = stuckAt = Time.time; peak = Vector3.zero; if (rig.InHeadset) rig.Buzz(h, 1, 0.22f); }
        private float stuckAt; private Vector3 peak;
        private readonly float[] brokeAt = new float[2];
        /// <summary>What this hand or blade has hit can be broken: a shut door, boards, or a fuse box.</summary>
        private bool Break(Vector3 at, Blow k, float speed)
        {
            GatePart g = GatePart.Hit(at, 0.3f); FuseboxPart f = g ? null : FuseboxPart.Hit(at, 0.55f); if (!GameDirector.Instance || !g && !f) return false; GameDirector.Instance.BatterRpc(g ? g.E.id : f.E.id, k, speed, at); return true;
        }
        /// <summary>The same with a mouse: whatever is looked at from close by.</summary>
        private bool BreakAhead(Blow k, float speed)
        {
            float reach = rig.Size * (k == Blow.Blade ? 1.35f : 0.85f) + 0.6f; Vector3 f = rig.HeadRot * Vector3.forward; if (GatePart.Ahead(rig.Head, f, reach, out Vector3 at)) return Break(at, k, speed); foreach (FuseboxPart b in FuseboxPart.All) { Vector3 d = b.transform.position - rig.Head; if (d.magnitude < reach && Vector3.Dot(d.normalized, f) > 0.8f) return Break(b.transform.position, k, speed); } return false;
        }
        /// <summary>Fists do not stop at people.</summary>
        private void Wall(Contact c)
        {
            if (!Shows || rig.form == null || Until > 0 || !Fist(c.hand) || rel[c.hand].magnitude < Game.PunchFrom || Time.time - wallAt[c.hand] < 0.25f) return; float fast = rel[c.hand].magnitude; if (Time.time - brokeAt[0] > rig.form.recover * 0.9f && Break(c.point, Blow.Fist, fast)) { brokeAt[0] = wallAt[c.hand] = Time.time; rig.Buzz(c.hand, 1, 0.14f); return; } if (fast < 2.6f) return; wallAt[c.hand] = Time.time; float k = Mathf.InverseLerp(2, 7, rel[c.hand].magnitude); Effects.Instance?.Impact(c.point, c.normal, c.surface, 0.35f + 0.65f * k); Sound.Play("punch_wall", c.point, 0.5f + 0.5f * k, rig.form.voice * (0.94f + Random.value * 0.12f), 2, 34); rig.Buzz(c.hand, 0.6f + 0.4f * k, 0.09f); if (GameDirector.Instance) GameDirector.Instance.NoiseRpc(c.point, 0.4f + 0.35f * k);
        }

        // ---- a mouse and a keyboard ------------------------------------------------------------------------------------------
        private void Keys(int seat, bool busy)
        {
            DeskControls d = rig.Desk; if (busy)
            {
                if (rig.controls[1].triggerDown && Time.time - seizeAt > 0.35f) { Hurl(seat, true); return; } if (d.punch && Time.time - hitAt[1] > 0.5f && Killing.Victim(seat, out _, out Vector3 h)) { hitAt[1] = Time.time; Vector3 a = rig.Head + rig.HeadRot * Vector3.forward * 0.2f, way = rig.HeadRot * Vector3.forward; if (way.y > -0.3f) way = (way + Vector3.down).normalized; if (PhysicsWorld.Instance.Sweep(a, 0.05f, way * 3, 0, out SweepHit w)) GameDirector.Instance.SlamRpc(5.2f, w.point, w.normal); } return;
            }
            if (rig.controls[1].triggerDown && Time.time > againAt && Time.time - seizeAt > 0.3f && !Chain.Out(seat) && Ahead(DeskReach, out NetPlayer p, out Grip g, out _)) { Seize(p, Grip.None, g); return; } if (!d.punch || Time.time - hitAt[1] < rig.form.recover) return; hitAt[1] = Time.time; if (Ahead(rig.Size * 0.85f + 0.8f, out p, out g, out Vector3 at)) Strike(p, Blow.Fist, g, rig.HeadRot * Vector3.forward * 5, at); else if (!BreakAhead(Blow.Fist, 5)) Sound.Play("throw", rig.Head, 0.4f, 0.8f);
        }

        // ---- the Skulk's blade -------------------------------------------------------------------------------------------------
        private int drawn = -1; private Vector3 lowWas, tipWas; private readonly float[] cutAt = new float[Catalog.MaxPlayers + 2]; private readonly bool[] through = new bool[Catalog.MaxPlayers + 2]; private float scrapeAt, sheathAt;
        /// <summary>Which hand has the blade, or -1 while it is on its back.</summary>
        public int Drawn => drawn;
        /// <summary>A hand behind the shoulder, where the handle is.</summary>
        private bool Reaching(int i)
        {
            if (rig.form == null || rig.form.arms != Arms.Blade || drawn >= 0 || !rig.InHeadset) return false; Vector3 h = Quaternion.Euler(0, -rig.Heading * Mathf.Rad2Deg, 0) * (rig.hands[i] - rig.Head) / rig.Size; return h.z < 0.02f && h.y > -0.34f && h.y < 0.22f && h.magnitude < 0.44f;
        }
        private void Steel(in PlayerRow me, bool desk, float dt)
        {
            float S = rig.Size; if (desk)
            {
                if (rig.Desk.weapon && drawn < 0) { drawn = 1; Sound.Play("draw", rig.Head, 0.7f); sheathAt = Time.time + 6; } else if (rig.Desk.weapon && Time.time - hitAt[0] > 0.36f) { hitAt[0] = Time.time; sheathAt = Time.time + 6; Sound.Play("swing" + Random.Range(0, 2), rig.hands[1], 0.7f); Vector3 f = rig.HeadRot * Vector3.forward, side = rig.HeadRot * (Random.value < 0.5f ? Vector3.left : Vector3.right); if (Ahead(S * 1.35f + 0.8f, out NetPlayer q, out Grip z, out Vector3 to)) Strike(q, Blow.Blade, z, (side + f * 0.4f).normalized * 5.2f, to); else BreakAhead(Blow.Blade, 5.2f); }
                if (rig.Desk.stab && !Mine(0) && !Mine(1) && Time.time - hitAt[0] > 0.5f) { hitAt[0] = Time.time; if (drawn < 0) Sound.Play("draw", rig.Head, 0.7f); drawn = 1; sheathAt = Time.time + 6; Sound.Play("swing1", rig.hands[1], 0.7f, 1.1f); if (Ahead(S * 1.35f + 0.8f, out NetPlayer q, out Grip z, out Vector3 to)) Stab(q, 1, z, rig.HeadRot * Vector3.forward * 4, to); } if (Mine(1) && Takedowns.Steel(gripR)) sheathAt = Time.time + 2;
                if (drawn >= 0 && Time.time > sheathAt) drawn = -1; return;
            }
            if (drawn < 0)
            {
                for (int i = 0; i < 2 && drawn < 0; i++) if (Time.time - squeeze[i] < Early && rig.controls[i].Holding && !Mine(i) && Reaching(i)) { drawn = i; squeeze[i] = -9; Sound.Play("draw", rig.hands[i], 0.8f); rig.Buzz(i, 0.8f, 0.12f); Blade.Ends(rig.hands[i], rig.handRots[i], S, out lowWas, out tipWas); for (int k = 0; k < through.Length; k++) through[k] = false; } if (drawn < 0) return;
            }
            int h = drawn; if (!rig.controls[h].Holding && rig.controls[h].grip < 0.3f) { drawn = -1; Sound.Play("sheath", rig.hands[h], 0.6f); rig.Buzz(h, 0.3f, 0.05f); return; } rig.carrying[h] = true; Blade.Ends(rig.hands[h], rig.handRots[h], S, out Vector3 low, out Vector3 tip); if (dt <= 0 || (tip - tipWas).sqrMagnitude > 9) { lowWas = low; tipWas = tip; return; }
            Vector3 along = tip - low, drift = rig.Velocity * dt; Vector3 v0 = (low - lowWas - drift) / dt, v1 = (tip - tipWas - drift) / dt; float fast = v1.magnitude; bool point = fast > Game.StabFrom && Vector3.Dot(v1, along) > 0.74f * fast * along.magnitude; if (fast > 6 && Time.time - hitAt[0] > 0.3f) { hitAt[0] = Time.time; Sound.Play("swing" + Random.Range(0, 2), tip, Mathf.Clamp01(fast / 14), 0.95f + Random.value * 0.1f, 1.4f, 16); }
            // Steel does not pass through walls: it throws sparks, and whoever is behind one is safe.
            bool wall = PhysicsWorld.Instance.Sweep(low, 0, along, 0, out SweepHit hit); if (wall && fast > Game.CutFrom && Time.time - brokeAt[1] > rig.form.recover && Break(hit.point, Blow.Blade, fast)) { brokeAt[1] = Time.time; rig.Buzz(h, 1, 0.12f); } if (wall && fast > 1.5f) { Effects.Instance?.Sparks(hit.point + hit.normal * 0.02f, fast > 5 ? 5 : 2); rig.Buzz(h, 0.35f, 0.02f); if (Time.time > scrapeAt) { scrapeAt = Time.time + 0.32f; Sound.Play(fast > 5 ? "clang" : "scrape", hit.point, Mathf.Clamp01(0.3f + fast / 12), 0.94f + Random.value * 0.12f, 1.8f, 30); if (GameDirector.Instance) GameDirector.Instance.NoiseRpc(hit.point, 0.6f); } }
            // Whoever is on it comes off when it stops hard at the end of a swing.
            Carryable dead = HandsOn.Instance ? HandsOn.Instance.Held(h) : null; if (Mine(h) || dead && dead.kind == ItemKind.Body) { Vector3 w = v1; if (w.magnitude > peak.magnitude) peak = w; else peak *= Mathf.Exp(-dt * 3.5f); if (Time.time - stuckAt > 0.4f && peak.magnitude > 7.5f && fast < peak.magnitude * 0.62f) { Vector3 fling = Vector3.ClampMagnitude(peak * 0.85f, Toss.Fastest); peak = Vector3.zero; stuckAt = Time.time; Sound.Play("unstick", tip, 0.9f, 0.95f + Random.value * 0.1f, 1.6f, 26); if (Blood.Instance) Blood.Instance.Burst(Vector3.Lerp(low, tip, 0.5f), along.normalized * 1.5f, 14, 1.2f); if (Mine(h)) Hurl(me.seat, true, fling); else HandsOn.Instance.Release(h, true, fling); rig.Buzz(h, 1, 0.16f); } }
            // Going in point first, only the point counts: the flat of the blade slides past, and so do arms held in front of a body it is on its way to.
            foreach (NetPlayer p in NetPlayer.All)
            {
                int seat = p.Seat; if (seat < 0 || seat >= through.Length || !Prey(p) || Mine(h) && p == victim || (p.Shown.head - low).sqrMagnitude > 9) continue; float best = 99; Grip g = Grip.None; Vector3 at = tip; float where = 0; bool arms = true; if (point) { Grip ahead = Killing.Meets(p.ape, tipWas, tip + v1 / fast * (0.4f * S), out float off, out _, false); arms = off > 0 || ahead == Grip.Head; } int steps = Mathf.Clamp(Mathf.CeilToInt(fast * dt / 0.09f), 1, 6);
                for (int k = 1; k <= steps; k++) { float u = k / (float)steps; Vector3 b = Vector3.Lerp(tipWas, tip, u), a = Vector3.Lerp(Vector3.Lerp(lowWas, low, u), b, point ? 0.8f : 0); Grip z = Killing.Meets(p.ape, a, b, out float d, out float t, arms); if (d < best) { best = d; g = z; where = t; at = Vector3.Lerp(a, b, t); } }
                if (best > 0.10f) through[seat] = false; if (best > 0.012f || through[seat] || Time.time - cutAt[seat] < 0.32f) continue; Vector3 v = Vector3.Lerp(v0, v1, where); bool thrust = point && g is Grip.Chest or Grip.Back or Grip.Waist or Grip.HipL or Grip.HipR && !Mine(h) && !dead && (!Mine(1 - h) || victim == p); if (v.magnitude < Game.CutFrom && !thrust || !PhysicsWorld.Instance.Sees(low, at)) continue; through[seat] = true; cutAt[seat] = Time.time; if (thrust) { Stab(p, h, g, along.normalized * v1.magnitude, at); continue; } Strike(p, Blow.Blade, g, v, at); rig.Buzz(h, 1, 0.1f + 0.012f * Mathf.Min(8, v.magnitude));
            }
            lowWas = low; tipWas = tip;
        }

        // ---- the Goliath's hook -----------------------------------------------------------------------------------------------
        private int swinging = -1; private bool taut; private float yankAt;
        /// <summary>The hand the hook hangs from, ready to be thrown, or -1.</summary>
        public int Swinging => swinging;
        private void Throwing(in PlayerRow me, bool desk)
        {
            int seat = me.seat; bool mask = Chain.State(seat, out bool caught, out bool stuck, out Vector3 end, out int hand); if (mask)
            {
                // Pulling back, or squeezing the trigger, brings in whoever is on it. On a wall it is the Goliath that moves.
                swinging = -1; if (!caught && !stuck || Time.time < yankAt) { taut = false; return; } if (!taut) { taut = true; if (!desk) rig.Buzz(hand, 1, 0.2f); } Vector3 way = end - rig.hands[hand]; float far = way.magnitude; bool pull = desk ? rig.Desk.weapon : rig.controls[hand].triggerDown || Vector3.Dot(rel[hand], way / Mathf.Max(far, 0.1f)) < -1.7f; if (!desk) rig.Buzz(hand, 0.25f, 0.02f); App.Hint(caught ? "Pull back to drag them in" : "Pull back to swing across", rig.hands[hand] + Vector3.up * 0.25f); if (!pull) return; yankAt = Time.time + 0.6f;
                if (caught) { GameDirector.Instance.YankRpc(); Sound.Play("chain_pull", rig.hands[hand], 1, 1, 2, 30); return; } GameDirector.Instance.ReelRpc(); if (far < 1.8f) return; Vector3 d = end - rig.Head, to = d.normalized; float t = Mathf.Clamp(far / 11, 0.3f, 1.1f); Vector3 v = d * (0.86f / t) + Vector3.up * (Weight.Pull / 2 * t); rig.Throw(Vector3.ClampMagnitude(v, 11.5f)); Sound.Play("chain_pull", rig.hands[hand], 1, 0.9f, 2, 30); return;
            }
            taut = false; if (HookLeft > 0 || Killing.By(seat, out _, out _)) { swinging = -1; return; } if (desk) { if (rig.Desk.weapon) Cast(seat, 1, rig.HeadRot * Vector3.forward); return; }
            if (swinging >= 0)
            {
                HandControls c = rig.controls[swinging]; if (c.trigger > 0.35f && c.tracked) return; int i = swinging; swinging = -1; Vector3 v = rig.swing[i].Release(Time.unscaledTimeAsDouble) - rig.Velocity; if (v.magnitude < 2 || Time.time - hitAt[i] < 0.3f) return; Cast(seat, i, Vector3.Slerp(v.normalized, rig.HeadRot * Vector3.forward, 0.45f)); return;
            }
            for (int i = 0; i < 2; i++) if (rig.controls[i].triggerDown && !Mine(i) && !(HandsOn.Instance && HandsOn.Instance.Held(i))) { swinging = i; Sound.Play("chain_idle", rig.hands[i], 0.5f); break; }
        }
        /// <summary>Hands are not rifles: a throw that is nearly right is helped towards whoever it was meant for.</summary>
        private void Cast(int seat, int hand, Vector3 dir)
        {
            Vector3 a = rig.InHeadset ? rig.hands[hand] : rig.Head + rig.HeadRot * new Vector3(0.25f, -0.15f, 0.4f); float best = 0.955f; Vector3? aim = null; foreach (NetPlayer p in NetPlayer.All) { if (!Prey(p)) continue; Vector3 m = p.Shown.head + Vector3.down * 0.22f; float l = (m - a).magnitude; if (l > HookFlight.Reach || l < 1) continue; m += p.Shown.velocity * (l / HookFlight.Speed) + Vector3.up * (l * l * 0.0036f); float dot = Vector3.Dot((m - a).normalized, dir); if (dot > best && PhysicsWorld.Instance.Sees(a, m)) { best = dot; aim = (m - a).normalized; } }
            if (aim.HasValue) dir = Vector3.Slerp(dir, aim.Value, 0.8f); HookWaits(1.5f); GameDirector.Instance.CastRpc((byte)hand, a, dir.normalized); rig.Buzz(hand, 0.8f, 0.12f);
        }

        // ---- where the other monsters are
        private void Marks(bool on)
        {
            int n = 0; if (on && sense) foreach (NetPlayer p in NetPlayer.All)
            {
                if (p.Local || !p.HasShown || n >= marks.Length) continue; bool mate = p.Row.beast; if (p.Row.status != Status.Alive || !mate) continue; Transform m = marks[n] ? marks[n] : marks[n] = Make(); n++; Vector3 at = p.Shown.head + Vector3.down * 0.4f; float d = (at - rig.Head).magnitude, beat = 1 + 0.18f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Time.time * 7.4f + p.Seat)), 6);
                m.gameObject.SetActive(true); m.SetPositionAndRotation(at, Quaternion.LookRotation(at - rig.eyes.transform.position)); m.localScale = Vector3.one * (0.5f * beat * Mathf.Max(1, d * 0.09f)); tint.SetColor(ColorId, new Color(0.9f, 0.45f, 0.05f, 0.35f)); m.GetComponent<MeshRenderer>().SetPropertyBlock(tint);
            }
            for (; n < marks.Length; n++) if (marks[n] && marks[n].gameObject.activeSelf) marks[n].gameObject.SetActive(false);
        }
        private MaterialPropertyBlock tint; private static readonly int ColorId = Shader.PropertyToID("_Color");
        private Transform Make()
        {
            tint ??= new MaterialPropertyBlock(); if (!ball) { ball = new Mesh { name = "Mark", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 2, 3, 1 } }; ball.RecalculateBounds(); }
            var g = new GameObject("Mark", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(null, false); DontDestroyOnLoad(g); g.GetComponent<MeshFilter>().sharedMesh = ball; MeshRenderer r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = sense; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g.transform;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { Instance = null; loose = null; }
    }
}
