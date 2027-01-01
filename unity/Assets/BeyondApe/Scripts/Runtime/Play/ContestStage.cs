using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// A party game as this device shows it: Simon's voice and his wheel, the traffic lights, the lava, the potato, and the words in front of your eyes. Every game has a scene of its own, and only the pieces it needs.
    /// Nothing is decided here. The host says what is going on (<see cref="ContestNet"/>), and every device works out the same picture from it.
    /// </summary>
    [DefaultExecutionOrder(62)]
    public sealed class ContestStage : MonoBehaviour
    {
        public static ContestStage Instance { get; private set; }
        [Tooltip("The sheet of lava. It lies under the floor until it is needed.")] public Transform lava; public Renderer lavaSheet; public Light heat;
        [Tooltip("The thing that is ticking, and its burning end.")] public Transform bomb, spark; public Light fuse;
        [Tooltip("The painted ring, lit up while everybody has to be in it.")] public Renderer ring;
        [Tooltip("The four glasses of Simon's wheel, lit from behind one at a time.")] public Renderer[] panes = new Renderer[0];
        [Tooltip("Every red glass of the field, every amber one and every green one, and the light that falls on the sand.")] public Renderer[] lamps = new Renderer[0]; public Light signal; public Color[] colours = new Color[0];
        [Tooltip("The giant toy behind the far line: the head that turns, the key in her back, and her eyes.")] public Transform motherHead, motherKey; public Renderer motherEyes; public Light stare;
        private MaterialPropertyBlock block; private static readonly int Tint = Shader.PropertyToID("_EmissionColor"); private Color ringLit; private float heatFull, fuseFull, bombAt, tick, seenLava; private int serial = -1, holder, pane = -1; private float signalFull; private Loop tune, boil, hiss; private GameDirector d; private Vector3 bombPos;
        private static PlayerRig P => PlayerRig.Instance; private static RoomState R => RoomState.Instance;

        /// <summary>A party game is being played here, or is about to be.</summary>
        public static bool On => R && R.IsSpawned && R.Info.Party && R.Info.phase is Phase.Gather or Phase.Game or Phase.Results;
        private static GameDirector Here { get { GameDirector g = GameDirector.Instance; return g && g.IsSpawned && g.Party ? g : null; } }
        public static bool Running => Here;
        public static ContestNet News => Here ? Here.Contest : default;

        private void Awake() { Instance = this; block = new MaterialPropertyBlock(); if (ring) { ringLit = ring.sharedMaterial.GetColor(Tint); ring.enabled = false; } if (heat) { heatFull = heat.intensity; heat.enabled = lavaSheet.enabled = false; } if (fuse) { fuseFull = fuse.intensity; fuse.enabled = false; bomb.gameObject.SetActive(false); } if (signal) signalFull = signal.intensity; foreach (Renderer r in panes) r.enabled = false; Glow(0); }
        private void OnDestroy() { if (Instance == this) Instance = null; Hook(null); Quiet(); }
        private void Quiet() { tune?.Stop(0.05f); boil?.Stop(0.4f); hiss?.Stop(0.05f); tune = boil = hiss = null; }
        private void Hook(GameDirector g) { if (d == g) return; if (d) d.Cued -= Cue; d = g; serial = -1; if (d) d.Cued += Cue; }

        // ---- words ---------------------------------------------------------------------------------------------------------
        private static readonly string[] Phrases = { "", "hands up", "left hand up", "right hand up", "clap", "arms out wide", "hands on your head", "jump", "look up", "turn around", "get in the ring", "get out of the ring", "touch the floor", "freeze" };
        public static string Phrase(Order o) => Phrases[Mathf.Clamp((int)o, 0, Phrases.Length - 1)];
        private static string Big(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
        /// <summary>What is going on, in one line, and how long it lasts. A clock that would give something away is left out.</summary>
        public static string Line(out string clock, out bool urgent)
        {
            ContestNet n = News; int me = R.MySeat; float left = n.Left; clock = ""; urgent = false; string Seconds() => Mathf.Max(0, Mathf.CeilToInt(left)).ToString();
            if (n.act == Act.Crown) return n.seat == 0 ? "That was it" : n.seat == me ? "You win!" : R.NameOf(n.seat) + " wins!"; if (n.act == Act.Ready || n.act == Act.None) { clock = n.act == Act.Ready ? Seconds() : ""; return "Get ready"; }
            if (n.Home(me)) return "You made it. Watch the others"; if (n.Chances(me) == 0) return "You are out. Watch the others"; bool done = n.Done(me);
            switch (n.act)
            {
                case Act.Order: clock = Seconds(); urgent = left < 1.5f && n.said && !done; return done && n.said && n.order != Order.Freeze ? "Good. Wait for the next one" : n.said ? "Simon says: " + Phrase(n.order) : Big(Phrase(n.order)) + "!";
                case Act.Judge: return "Wait for it"; case Act.Green: return "Go! Get to the far line"; case Act.Turning: urgent = true; return "Stop!"; case Act.Red: urgent = true; return "Do not move";
                case Act.Calm: clock = Seconds(); urgent = !done && left < 4; return done ? "You touched the ring. Catch your breath" : "Get back to the ring"; case Act.Warn: clock = Seconds(); urgent = left < 3; return $"Climb! It comes up to {n.level:0.0} m"; case Act.Lava: clock = Seconds(); return "Stay above it";
                case Act.Potato: urgent = n.seat == me; clock = urgent ? "!" : ""; return urgent ? "You have it! Touch somebody" : R.NameOf(n.seat) + " has it. Stay away"; case Act.Rest: clock = Seconds(); return "Catch your breath";
            }
            return "";
        }
        /// <summary>One word about somebody, for the scoreboard.</summary>
        public static string State(int seat)
        {
            ContestNet n = News; if (!Running) return "Here"; if (n.Home(seat)) return "Made it"; if (n.Chances(seat) == 0) return "Out"; if (n.act == Act.Potato && n.seat == seat) return "Has it"; if (R.Info.mode == GameMode.RedLight) return "On the way"; if (n.act is Act.Order or Act.Calm && n.Done(seat) && (n.said || n.act == Act.Calm)) return "Did it"; return "Still in";
        }
        private static bool Me(int seat) => seat > 0 && R && seat == R.MySeat;
        private static bool Playing => News.Chances(R.MySeat) > 0;
        private static Vector3 Voice(GameMode m) { foreach (MonsterActor a in MonsterActor.All) return a.transform.position + Vector3.up * 1.9f; return (Arena.Range(m) ? Arena.Post : Arena.Stage) + Vector3.up * 2; }

        // ---- the clock ---------------------------------------------------------------------------------------------------------
        private void LateUpdate()
        {
            GameDirector g = Here; Hook(g); if (!g || !P) { if (heat && lavaSheet.enabled) lavaSheet.enabled = heat.enabled = false; if (bomb && bomb.gameObject.activeSelf) { bomb.gameObject.SetActive(false); fuse.enabled = false; } if (ring) ring.enabled = false; Wheel(default); Glow(0); Quiet(); if (motherHead) Mother(default); return; }
            ContestNet n = g.Contest; if (n.serial != serial && App.Instance.There) { bool first = serial < 0; serial = n.serial; Enter(g, n, first); } if (heat) Lava(g, n); if (bomb) Potato(n); Wheel(n); if (lamps.Length > 2) Glow(n.act == Act.Green || n.act == Act.Crown ? 2 : n.act == Act.Turning ? 1 : 0); if (motherHead) Mother(n); bool lit = n.act == Act.Calm || n.act == Act.Order && n.order is Order.Ring or Order.OutOfRing; if (ring) { ring.enabled = lit; if (lit) { block.SetColor(Tint, ringLit * (0.7f + 0.5f * Mathf.Sin(Time.time * 6))); ring.SetPropertyBlock(block); } }
            if (tune != null) tune.pos = Voice(g.Mode); Level l = Level.Current; if (l) { l.Mood(g.Mode == GameMode.Lava && n.act == Act.Lava ? 0.55f : g.Mode == GameMode.SimonSays ? 0.8f : 1); l.Alarm(n.act == Act.Red || n.act == Act.Warn); }
        }
        /// <summary>Something new begins.</summary>
        private void Enter(GameDirector g, ContestNet n, bool first)
        {
            Vector3 at = Voice(g.Mode); bool mine = Playing, late = n.Into > 1.5f; if (n.act != Act.Green) { tune?.Stop(0.04f); tune = null; }
            switch (n.act)
            {
                case Act.Ready: { ModeInfo m = Catalog.Modes[(int)g.Mode]; App.Title(m.title, m.line, 6); Sound.Ui("role_prey", 0.7f); break; }
                case Act.Order: if (late) break; Sound.Play((n.said ? "simon_" : "trick_") + n.order.ToString().ToLowerInvariant(), at, 1, 1, 9, 80, 0.7f); App.Title(n.said ? "Simon says: " + Phrase(n.order) : Big(Phrase(n.order)) + "!", "", Mathf.Min(2.4f, n.lasts)); break;
                case Act.Green: tune = Sound.Loop("musicbox", at, 0.8f, 9, 80, 0.6f); if (mine && !late) { App.Title("Green light", "", 1.2f); P.Buzz(0.3f, 0.05f); } break;
                case Act.Turning: Sound.Play("red_light", at, 1, 1, 12, 90, 0.6f); if (mine) { App.Title("Red light", "", 1.6f); P.Buzz(0.9f, 0.12f); } break;
                case Act.Calm: if (mine) App.Title("Back to the ring", "Touch it before the time is up", 2.6f); Sound.Ui("right", 0.6f); break;
                case Act.Warn: if (mine) App.Title("Climb!", $"The lava comes up to {n.level:0.0} m", 2.6f); Sound.Play("lava_warn", Arena.Middle + Vector3.up * 4, 0.9f, 1, 14, 90); break;
                case Act.Lava: Sound.Play("lava_rise", Arena.Middle, 1, 1, 12, 70); break;
                case Act.Crown: { string who = n.seat == 0 ? Won(n) > 1 ? "A draw" : "Nobody wins" : Me(n.seat) ? "You win!" : R.NameOf(n.seat) + " wins!"; App.Title(who, Catalog.Modes[(int)g.Mode].title, 4.5f); break; }
            }
        }
        /// <summary>Simon's wheel runs round and stops, one glass for every order. It runs the same whether he said so or not: it gives nothing away.</summary>
        private void Wheel(ContestNet n)
        {
            if (panes.Length == 0) return; int k = -1; if (n.act == Act.Order) { float t = n.Into; int stop = n.serial * 7 % 4; k = t < 0.6f ? (int)(t / 0.075f) % 4 : t < 1.6f ? (Mathf.Repeat(t, 0.2f) < 0.14f ? stop : -1) : stop; } else if (n.act == Act.Crown) k = (int)(Time.time * 7) % 4; else if (n.act == Act.Ready) k = (int)(Time.time * 2) % 4;
            if (k == pane) return; pane = k; for (int i = 0; i < panes.Length; i++) panes[i].enabled = i == k;
        }
        private int shown = -1;
        /// <summary>Red, amber or green, on every traffic light of the street at once.</summary>
        private void Glow(int k)
        {
            if (shown == k || lamps.Length < 3) return; shown = k; for (int i = 0; i < 3; i++) lamps[i].enabled = i == k; if (signal) { signal.color = colours[k]; signal.intensity = signalFull * (k == 1 ? 0.6f : 1); }
        }
        private float faces = 180, gaze; private bool saw;
        /// <summary>
        /// The giant toy. While it is green she looks at her tree. Then her head comes around, and from there on she looks at you: everybody sees her look at them.
        /// </summary>
        private void Mother(ContestNet n)
        {
            float dt = Time.deltaTime; bool away = n.act == Act.Green, turning = n.act == Act.Turning, red = n.act == Act.Red; Vector3 at = motherHead.position; float to = away ? 180 : 0; if (red && P) { Vector3 v = motherHead.parent.InverseTransformPoint(P.Head) - motherHead.localPosition; to = Mathf.Clamp(Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, -75, 75); }
            if (turning && !saw) { saw = true; Sound.Play("mill_creak", at, 1, 1.55f, 14, 120); } else if (away && saw) { saw = false; Sound.Play("mill_creak", at, 0.7f, 1.2f, 12, 110); }
            float pace = turning ? 260 : away ? 190 : red ? 70 : 120; faces = Mathf.MoveTowards(faces, to, pace * dt); /* wood on wood: it goes in little jerks */ float step = turning || away ? 7.5f : 1.2f; motherHead.localRotation = Quaternion.Euler(0, Mathf.Round(faces / step) * step, red ? 2.5f * Mathf.Sin(Time.time * 0.9f) : 0);
            if (away || n.act == Act.Crown) motherKey.localRotation *= Quaternion.Euler(0, 0, 95 * dt); gaze = Mathf.MoveTowards(gaze, red ? 1 : turning ? 0.35f : 0, dt * 5); block.SetColor(Tint, Color.Lerp(new Color(0.10f, 0.06f, 0.02f), new Color(6.5f, 0.55f, 0.20f), gaze)); motherEyes.SetPropertyBlock(block); stare.enabled = gaze > 0.02f; stare.intensity = 60 * gaze;
        }
        private static int Won(ContestNet n) { int k = 0; for (int s = 1; s < 15; s++) if (n.Chances(s) > 0) k++; return k; }

        private void Lava(GameDirector g, ContestNet n)
        {
            float y = g.Mode == GameMode.Lava ? Arena.Lava(n.act, n.Into, n.level) : Arena.Below; bool up = y > Arena.Below + 0.01f; lavaSheet.enabled = heat.enabled = up; if (!up) { boil?.Stop(0.5f); boil = null; return; }
            lava.position = new Vector3(Arena.Middle.x, y, Arena.Middle.z); float k = Mathf.Clamp01((y + 0.25f) / 0.5f); heat.transform.position = new Vector3(Arena.Middle.x, y + 1.6f, Arena.Middle.z); heat.intensity = heatFull * k * (0.88f + 0.12f * Mathf.PerlinNoise(Time.time * 3, 0)); boil ??= Sound.Loop("lava_boil", Arena.Middle, 0, 8, 60, 0.4f); boil.gain = k; boil.pos = new Vector3(P.Head.x, y, P.Head.z);
            if (Effects.Instance && Time.time > seenLava) { seenLava = Time.time + 0.11f; Vector3 p = Arena.Middle + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * Random.Range(1f, 11.5f) + Vector3.up * (y + 0.05f); Effects.Instance.Sparks(p, 1); }
        }
        private float passAt; private readonly Vector3[] swept = new Vector3[2];
        /// <summary>
        /// I have it. Anybody it meets gets it: the potato, or either of my hands, on any part of them, where I see them. Hands are followed between two frames, so that a quick slap counts.
        /// On a flat screen a click does it to whoever is right in front.
        /// </summary>
        private void Touch(ContestNet n)
        {
            float now = Time.time; bool fresh = passAt == 0; if (fresh) passAt = now; NetPlayer who = null; float best = 0.09f; bool desk = !P.InHeadset, click = desk && P.controls[1].triggerDown; foreach (NetPlayer p in NetPlayer.All)
            {
                if (p.Local || !p.Seen || p.Row.status != Status.Alive || n.Chances(p.Seat) == 0) continue; Vector3 to = p.Shown.head + Vector3.down * 0.25f - P.Head; if (to.sqrMagnitude > 6.3f) continue;
                for (int i = 0; i < 2; i++) { Vector3 h = P.hands[i], from = fresh || (h - swept[i]).sqrMagnitude > 1 ? h : swept[i]; Killing.Meets(p.ape, from, h, out float d, out _); if (i == 1) { Killing.Meets(p.ape, h + Vector3.up * 0.06f, h + Vector3.up * 0.24f, out float e, out _); d = Mathf.Min(d, e - 0.09f); } if (d < best) { best = d; who = p; } }
                if (click && Vector3.Dot(to.normalized, P.Forward) > 0.82f && to.magnitude < 2.3f) { who = p; best = -1; }
            }
            for (int i = 0; i < 2; i++) swept[i] = P.hands[i]; if (!who || now < passAt) return; passAt = now + 0.15f; GameDirector.Instance.PassRpc((byte)who.Seat); P.Buzz(1, 0.7f, 0.04f);
        }
        private void Potato(ContestNet n)
        {
            bool live = n.act == Act.Potato && n.seat > 0; if (bomb.gameObject.activeSelf != live) { bomb.gameObject.SetActive(live); fuse.enabled = live; tick = 0; if (!live) { hiss?.Stop(0.05f); hiss = null; holder = 0; } } if (!live) return; if (Me(n.seat)) Touch(n); else passAt = 0;
            NetPlayer q = NetPlayer.BySeat(n.seat); Vector3 at = Me(n.seat) ? P.hands[1] : q && q.HasShown ? q.Shown.right : bombPos; at += Vector3.up * 0.17f; if (holder != n.seat) { bombAt = holder == 0 ? 1 : 0; holder = n.seat; } bombAt = Mathf.MoveTowards(bombAt, 1, Time.deltaTime * 5); bombPos = bombAt >= 1 ? at : Vector3.Lerp(bombPos, at, bombAt * bombAt);
            float gone = Mathf.Clamp01(n.Into / Mathf.Max(1, n.lasts)), beat = Mathf.Lerp(0.72f, 0.11f, gone * gone); bomb.position = bombPos; if ((tick -= Time.deltaTime) <= 0) { tick = beat; Sound.Play("tick", bombPos, 1, 0.9f + 0.35f * gone, 2.5f, 34); if (Me(n.seat)) P.Buzz(0.25f + 0.5f * gone, 0.03f); }
            float swell = Mathf.Clamp01(tick / beat); bomb.localScale = Vector3.one * (1 + 0.16f * swell * (0.4f + gone)); bomb.rotation = Quaternion.Euler(8 * Mathf.Sin(Time.time * 3), Time.time * 40, 10 * Mathf.Cos(Time.time * 2.3f)); spark.localScale = Vector3.one * (0.7f + 0.6f * Random.value); fuse.intensity = fuseFull * (0.6f + 0.6f * Random.value); hiss ??= Sound.Loop("fuse_burn", bombPos, 0.5f, 1.2f, 14); hiss.pos = bombPos;
            if (Effects.Instance && Random.value < Time.deltaTime * 14) Effects.Instance.Sparks(spark.position, 1);
        }

        // ---- things that happen to people ------------------------------------------------------------------------------------------
        private static readonly string[] Why = { "Simon did not say it", "Too slow", "You moved", "That was lava", "You did not come down", "You were holding it" };
        private void Cue(Fx k, Vector3 pos, int n, int zone, int about)
        {
            if (!R) return; bool me = Me(about); switch (k)
            {
                case Fx.Wrong:
                    if (zone == (int)Slip.Burnt) Sound.Play("lava_burn", pos, 1, 1, 2, 34); else Sound.Play("strike", pos, me ? 1 : 0.6f, 1, 2, 30); if (Effects.Instance) Effects.Instance.Sparks(pos + Vector3.down * 0.2f, me ? 4 : 9);
                    if (me) { P.hurt = 0.8f; P.Buzz(1, 0.25f); App.Title(Why[Mathf.Clamp(zone, 0, Why.Length - 1)], n > 1 ? $"{n} chances left" : n == 1 ? "One chance left" : "That was your last chance", 2.4f); } else if (n == 0) App.Say($"{R.NameOf(about)} is out", Tone.Bad); break;
                case Fx.Right: if (zone > 0 && !me) { if (zone == 1) App.Say($"{R.NameOf(about)} is over the line", Tone.Good); break; } if (!me) break; Sound.Ui("right", 0.8f); P.Buzz(0.4f, 0.06f); if (zone == 1) App.Title(n == 1 ? "First over the line!" : "You made it", n == 1 ? "" : $"Place {n}", 3); break;
                case Fx.Passed: Sound.Play("potato_pass", pos, 1, 1, 2.5f, 34); if (me) { App.Title("You have it!", "Touch somebody", 1.8f); P.Buzz(1, 0.2f); } else if (Me(n)) App.Title("It is gone", "Run", 1.2f); break;
                case Fx.Crown: Sound.Ui(n > 0 ? "m_win" : "m_lose", 0.8f); if (n > 0) { Sound.Play("cheer0", pos + Vector3.up * 2, 0.9f, 1, 10, 80); if (Effects.Instance) for (int i = 0; i < 8; i++) Effects.Instance.Sparks(pos + new Vector3(Mathf.Sin(i * 0.785f) * 3, 2.5f, Mathf.Cos(i * 0.785f) * 3), 6); } break;
                case Fx.Stray: if (me) { App.Say("Stay in the room, or you will be brought back.", Tone.Bad); Sound.Ui("ui_bad", 0.6f); } break;
            }
        }
        /// <summary>The host put this player somewhere.</summary>
        public static void Placed(Vector3 head, float yaw)
        {
            if (!P) return; P.held = false; P.spirit = 0; P.hurt = 0; P.Teleport(head, yaw); P.fade = 1; P.fadeRate = 1.6f; P.fadeTo = 0; Sound.Moved(); NetPlayer.Mine?.body.Snap();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => Instance = null;
    }
}
