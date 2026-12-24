using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// This player as the monster: bigger, faster, with hands that seize whoever they close on and powers on buttons that otherwise do small things.
    /// It asks; the host decides, and tells everyone what they see and hear.
    /// </summary>
    [DefaultExecutionOrder(6)]
    public sealed class Hunter : MonoBehaviour
    {
        public static Hunter Instance { get; private set; }
        public PlayerRig rig; [Tooltip("Marks people through walls while the howl lasts.")] public Material sense; [Tooltip("A faint red light around a monster's own head, so that it can see in the dark.")] public Light night;
        private readonly float[] readyAt = new float[4], waits = { 1, 1, 1, 1 }; private float seizeAt, slapAt, sight, againAt; private readonly float[] known = new float[Catalog.MaxPlayers + 2]; private bool was; private BeastKind last; private readonly Transform[] marks = new Transform[14]; private Mesh ball;

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; if (ball) Destroy(ball); }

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
        public bool Has(Power k) => Hunting && Me(out PlayerRow r) && r.beast && (k == Power.Mask ? GameDirector.Instance.Mode == GameMode.Shapeshifter : !r.masked);
        /// <summary>0 just used, 1 ready.</summary>
        public float Charge(Power k) => Mathf.Clamp01(1 - (readyAt[(int)k] - Time.time) / Mathf.Max(0.1f, waits[(int)k]));
        public float Left(Power k) => Mathf.Max(0, readyAt[(int)k] - Time.time);

        public void Waits(Power k, float s) { readyAt[(int)k] = Time.time + s; waits[(int)k] = s; }
        /// <summary>Everybody can be seen through the walls for a while.</summary>
        public void Sense(float s) { for (int i = 0; i < known.Length; i++) Know(i, s); }
        /// <summary>Only this one can.</summary>
        public void Know(int seat, float s) { if (seat >= 0 && seat < known.Length) known[seat] = Mathf.Max(known[seat], Time.time + s); }
        /// <summary>The leap has been allowed: go where you are looking.</summary>
        public void Leap(BeastKind k)
        {
            Vector3 f = rig.Aim; if (k == BeastKind.Goliath) { f.y = Mathf.Clamp(f.y, -0.15f, 0.12f); rig.Throw(f.normalized * 11.5f + Vector3.up * 1.7f); rig.Buzz(1, 0.3f); return; }
            bool far = k == BeastKind.Skulk; f.y = Mathf.Clamp(f.y, -0.2f, far ? 0.85f : 0.7f); rig.Throw(f.normalized * (far ? 9.6f : 8.6f) + Vector3.up * (far ? 3.9f : 3.1f)); rig.Buzz(far ? 0.5f : 0.9f, 0.14f);
        }
        public void Use(Power k)
        {
            if (!Has(k)) return; if (Left(k) > 0.05f || Until > 0) { Sound.Ui("ui_bad", 0.5f); return; } if (k == Power.Mask && Me(out PlayerRow r) && r.masked && !rig.Room(Catalog.Of(r.kind).size)) { App.Say("There is no room to change here.", Tone.Bad); return; } readyAt[(int)k] = Time.time + 0.6f; waits[(int)k] = 0.6f; GameDirector.Instance.PowerRpc(k); // the real wait follows when it has worked, for the host before this line is over
        }

        private void LateUpdate()
        {
            bool shows = Hunting && Shows, here = App.Instance && App.Instance.There; BeastKind now = last; if (shows && Me(out PlayerRow mine)) { rig.form = Catalog.Of(mine.kind); now = mine.kind; } rig.Resize(shows ? rig.form.size : 1, Time.deltaTime); if (!shows) rig.form = null; if (shows != was || now != last) { bool other = now != last || Proving.On; /* dropping a disguise is not becoming somebody else */ was = shows; last = now; if (shows) { rig.torch = false; if (other) for (int i = 0; i < 4; i++) readyAt[i] = 0; } } See(shows && here); Marks(shows && here); if (!Hunting || !here || !Me(out PlayerRow me) || me.status != Status.Alive || rig.held) return;
            if (me.beast) { Buttons(); if (shows) Seize(); } else Slaps();
        }
        /// <summary>A monster has no lamp and does not need one.</summary>
        private void See(bool on)
        {
            sight = Mathf.MoveTowards(sight, on ? 1 : 0, Time.deltaTime * 1.4f); Level.Sight = sight * 0.55f; if (!night) return; night.enabled = sight > 0.01f; night.intensity = sight * 1.5f; if (sight > 0) night.transform.position = rig.Head + Vector3.up * 0.1f;
        }
        private void OnDisable() { Level.Sight = 0; if (night) night.enabled = false; sight = 0; }
        private void Buttons()
        {
            HandControls L = rig.controls[0], R = rig.controls[1]; DeskControls d = rig.Desk; bool desk = !rig.InHeadset;
            if (R.highDown || desk && d.power == 1) Use(Power.Leap); if (L.highDown || desk && d.power == 2) Use(Power.Howl); if (L.clickDown || desk && d.power == 3) Use(Power.Dread); if (R.clickDown || desk && d.power == 4) Use(Power.Mask);
        }
        /// <summary>A hand on somebody is enough. Everybody you can reach is prey.</summary>
        private void Seize()
        {
            if (Until > 0) return; if (Killing.By(RoomState.Instance.MySeat, out _, out _)) { if (!Hurl()) Second(); return; } if (Time.time - seizeAt < 0.3f || Time.time < againAt) return; float reach = rig.InHeadset ? 0.31f * rig.Size : 1.15f;
            foreach (NetPlayer p in NetPlayer.All)
            {
                if (p.Local || !p.Seen || p.Row.beast || p.Row.status != Status.Alive) continue; Vector3 h = p.Shown.head, c = h + Vector3.down * 0.35f; bool got = false; for (int i = 0; i < 2 && !got; i++) got = (rig.hands[i] - h).sqrMagnitude < reach * reach || (rig.hands[i] - c).sqrMagnitude < reach * reach; got |= (rig.Head - h).sqrMagnitude < 0.9f * 0.9f; if (!got) continue;
                seizeAt = Time.time; for (int i = 0; i < 2; i++) if (HandsOn.Instance && HandsOn.Instance.Held(i)) HandsOn.Instance.Release(i, false); Grip l = Grip.None, r = Grip.None; victim = p; if (rig.InHeadset) { Grip a = Killing.Nearest(p.ape, rig.hands[0], out float dl), b = Killing.Nearest(p.ape, rig.hands[1], out float dr); if (dl < 0.16f || dl <= dr) l = a; if (dr < 0.16f || dr < dl) r = b; } gripL = l; gripR = r; GameDirector.Instance.SeizeRpc((byte)p.Seat, l, r); rig.Buzz(1, 0.1f); return;
            }
        }
        /// <summary>Hands that were closed on somebody have opened: that throws them, as hard as the hand was moving. On a flat screen a click does it.</summary>
        private bool Hurl()
        {
            int me = RoomState.Instance.MySeat; if (!Killing.Victim(me, out int seat, out Vector3 head)) return false; bool xr = rig.InHeadset; if (xr ? !Killing.Opened(me, rig) : !(rig.controls[1].triggerDown && Time.time - seizeAt > 0.35f)) return false; float k = rig.form != null ? rig.form.throws : 1; Vector3 v = Vector3.zero;
            if (xr) { for (int i = 0; i < 2; i++) { if ((i == 0 ? gripL : gripR) == Grip.None) continue; Vector3 w = rig.swing[i].Release(Time.unscaledTimeAsDouble); if (w.sqrMagnitude > v.sqrMagnitude) v = w; } v *= 1.25f * k; } else v = (rig.HeadRot * Vector3.forward * 10 + Vector3.up * 1.8f) * k + rig.Velocity;
            v = Vector3.ClampMagnitude(v, Toss.Fastest); againAt = Time.time + 0.7f; Killing.Fling(seat, me, head, v); GameDirector.Instance.ThrowRpc(head, v); return true;
        }
        private NetPlayer victim; private Grip gripL, gripR, over; private float overFor; private Vector3 overAt;
        /// <summary>One hand has somebody. The other can take hold too, and where it does changes what happens to them. It closes where it comes to rest, or at once when squeezed, and not on the first thing it brushes past. Two hands that went in together count as one grab, even if one was a little late.</summary>
        private void Second()
        {
            if (!rig.InHeadset || !victim || !victim.Seen || gripL != Grip.None && gripR != Grip.None) return; int free = gripL == Grip.None ? 0 : 1; Grip g = Killing.Nearest(victim.ape, rig.hands[free], out float d); Vector3 at = rig.hands[free] - rig.Head; float speed = (at - overAt).magnitude / Mathf.Max(0.001f, Time.deltaTime); overAt = at; bool both = Time.time - seizeAt < 0.55f && d < 0.17f; if (d > 0.10f && !both) { over = Grip.None; overFor = 0; return; } if (g != over) { over = g; overFor = 0; } overFor += speed < 1.1f ? Time.deltaTime : -Time.deltaTime * 0.5f; overFor = Mathf.Max(0, overFor); if (overFor < (both ? 0.03f : 0.13f) && !rig.controls[free].gripDown) return; over = Grip.None; overFor = 0; if (free == 0) gripL = g; else gripR = g; seizeAt = Time.time; GameDirector.Instance.GripRpc(gripL, gripR); rig.Buzz(free, 1, 0.1f);
        }
        /// <summary>Hitting one works, and it is how you save a friend.</summary>
        private void Slaps()
        {
            if (Time.time - slapAt < 0.4f) return; foreach (NetPlayer p in NetPlayer.All)
            {
                if (p.Local || !p.Seen || !p.Row.beast) continue; float s = p.Size; Vector3 h = p.Shown.head, c = h + Vector3.down * (0.4f * s); for (int i = 0; i < 2; i++) { float v = rig.handVel[i].magnitude; if (v < 1.8f || (rig.hands[i] - h).magnitude > 0.38f * s && (rig.hands[i] - c).magnitude > 0.45f * s) continue; slapAt = Time.time; GameDirector.Instance.SlapRpc((byte)p.Seat, v); rig.Buzz(i, 1, 0.1f); return; }
            }
        }

        // ---- seeing through walls
        private void Marks(bool on)
        {
            int n = 0; if (on && sense) foreach (NetPlayer p in NetPlayer.All)
            {
                if (p.Local || !p.HasShown || n >= marks.Length) continue; bool mate = p.Row.beast; if (p.Row.status != Status.Alive || !mate && Time.time > Known(p)) continue; Transform m = marks[n] ? marks[n] : marks[n] = Make(); n++; Vector3 at = p.Shown.head + Vector3.down * (mate ? 0.4f : 0.25f); float d = (at - rig.Head).magnitude, beat = 1 + 0.18f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Time.time * 7.4f + p.Seat)), 6);
                m.gameObject.SetActive(true); m.SetPositionAndRotation(at, Quaternion.LookRotation(at - rig.eyes.transform.position)); m.localScale = Vector3.one * ((mate ? 0.5f : 0.75f) * beat * Mathf.Max(1, d * 0.09f)); tint.SetColor(ColorId, mate ? new Color(0.9f, 0.45f, 0.05f, 0.35f) : new Color(1.4f, 0.05f, 0.02f, Mathf.Clamp01((Known(p) - Time.time) * 1.5f))); m.GetComponent<MeshRenderer>().SetPropertyBlock(tint);
            }
            for (; n < marks.Length; n++) if (marks[n] && marks[n].gameObject.activeSelf) marks[n].gameObject.SetActive(false);
        }
        private float Known(NetPlayer p) => p.Seat >= 0 && p.Seat < known.Length ? known[p.Seat] : 0;
        private MaterialPropertyBlock tint; private static readonly int ColorId = Shader.PropertyToID("_Color");
        private Transform Make()
        {
            tint ??= new MaterialPropertyBlock(); if (!ball) { ball = new Mesh { name = "Mark", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 2, 3, 1 } }; ball.RecalculateBounds(); }
            var g = new GameObject("Mark", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(null, false); DontDestroyOnLoad(g); g.GetComponent<MeshFilter>().sharedMesh = ball; MeshRenderer r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = sense; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g.transform;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { Instance = null; loose = null; }
    }
}
