using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// One part of an ape that has come apart. It starts in exactly the pose the living body had, hangs from the hand that tore it off,
    /// falls or is thrown, and settles in a pose that was worked out beforehand on a real floor. Where it ends up is the same for everybody.
    /// </summary>
    [DefaultExecutionOrder(30)]
    public sealed class TornPiece : MonoBehaviour
    {
        public Piece piece;
        [Tooltip("The first bone, and the one this piece is moved by.")] public Transform root; public Transform main;
        public Transform[] bones = new Transform[0]; [Tooltip("How every bone is turned once it lies still.")] public Quaternion[] rest = new Quaternion[0];
        [Tooltip("Where the moving bone is then, seen from the spot on the floor.")] public Vector3 restAt; public Quaternion restTurn = Quaternion.identity;
        [Tooltip("The cut faces. Forward points out of the body.")] public Transform[] cuts = new Transform[0];
        [Tooltip("Parts in the colour of the fur.")] public Renderer[] fur = new Renderer[0]; [Tooltip("What shows at the cuts.")] public Renderer[] open = new Renderer[0]; public ProbeLit lighting;
        [Tooltip("Where a hat or a scarf goes. Empty when this piece has no head or no chest.")] public Transform head; public Transform chest;
        [Tooltip("Which edges are soaked: neck, arms, waist, middle.")] public Vector4 soak;
        [Tooltip("0 for a hand, 1 for a whole body.")] public float weight = 0.5f;

        private enum Stage { Away, Held, Flying, Lying, Mending }
        private Stage stage; private float at, limp, fall, hop, spin, rise, bob, wet, drip; private Vector3 p0, p1, axis, heldAt, still, lastAt, moving; private Quaternion q0, q1, heldTurn, lean; private Vector3 recoil; private Transform hand; private bool landed; private static int made; private int number; private float torn, flow, beat, soakAt, coat; private bool spurt, clean; private Vector3 down = Vector3.down, side = Vector3.right; private Material[] meat, skin;
        private Quaternion[] live; private Vector3[] livePlace, place; private Vector3 headAt, chestAt; private readonly List<GameObject> worn = new List<GameObject>(); private Transform[] arm; private float floats; private Dictionary<string, int> names;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), GoreAt = Shader.PropertyToID("_GoreAt");
        public bool Holding => stage == Stage.Held; public bool Busy => stage == Stage.Held || stage == Stage.Flying || stage == Stage.Mending;
        /// <summary>The middle of it.</summary>
        public Vector3 At => main.position;

        private void Awake() { if (live == null) Learn(); }
        private void Learn()
        {
            number = ++made * 8; live = new Quaternion[bones.Length]; livePlace = new Vector3[bones.Length]; place = new Vector3[bones.Length]; names = new Dictionary<string, int>(); for (int i = 0; i < bones.Length; i++) { place[i] = livePlace[i] = bones[i].localPosition; live[i] = Quaternion.identity; names[bones[i].name] = i; }
            if (head) headAt = transform.InverseTransformPoint(head.position); if (chest) chestAt = transform.InverseTransformPoint(chest.position); var a = new List<Transform>();
            foreach (string s in new[] { "L", "R" }) if (Has(s) && main.name != "fore" + s) { a.Add(bones[names["up" + s]]); a.Add(bones[names["fore" + s]]); a.Add(bones[names["hand" + s]]); } arm = a.ToArray();
        }
        private bool Has(string side) => piece switch { Piece.Head or Piece.Lower or Piece.NoArms => false, Piece.ArmL or Piece.Left or Piece.NoArmR => side == "L", Piece.ArmR or Piece.Right or Piece.NoArmL => side == "R", _ => true };

        // ================================================================================================ a few of each, kept ready
        private static readonly Dictionary<Piece, Stack<TornPiece>> spare = new Dictionary<Piece, Stack<TornPiece>>(); private static Transform shelf;
        private static TornPiece Make(Piece p)
        {
            if (!shelf) shelf = new GameObject("Torn Pieces").transform; GameObject g = Library.Active.Prop("torn_" + p.ToString().ToLowerInvariant()); if (!g) return null; TornPiece t = Instantiate(g, shelf).GetComponent<TornPiece>(); if (t.live == null) t.Learn(); t.gameObject.SetActive(false); return t;
        }
        /// <summary>Have one of each at hand before anything happens, a few at a time, so that the moment itself does not stutter.</summary>
        public static System.Collections.IEnumerator Prepare() { for (int i = 0; i < 12; i++) { var p = (Piece)i; if (!spare.TryGetValue(p, out Stack<TornPiece> s)) spare[p] = s = new Stack<TornPiece>(); if (s.Count == 0) { TornPiece t = Make(p); if (t) s.Push(t); } yield return null; } }
        public static TornPiece Take(Piece p) { TornPiece t = null; if (spare.TryGetValue(p, out Stack<TornPiece> s)) while (s.Count > 0 && !t) t = s.Pop(); if (!t) t = Make(p); if (t) { t.gameObject.SetActive(true); t.stage = Stage.Away; t.root.localScale = Vector3.one; t.limp = 0; t.landed = false; t.wet = 1; t.floats = 0; t.torn = Time.time; t.flow = Random.value * 5; t.beat = 0; t.spurt = false; t.soakAt = 0; } return t; }
        /// <summary>Not needed any more.</summary>
        public void Give() { if (stage == Stage.Away && !gameObject.activeSelf) return; stage = Stage.Away; hand = null; foreach (GameObject g in worn) Destroy(g); worn.Clear(); gameObject.SetActive(false); if (!spare.TryGetValue(piece, out Stack<TornPiece> s)) spare[piece] = s = new Stack<TornPiece>(); if (s.Count < 3) s.Push(this); else Destroy(gameObject); }
        public static void Clear() { spare.Clear(); if (shelf) Destroy(shelf.gameObject); shelf = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Fresh() { spare.Clear(); shelf = null; }

        // ================================================================================================ whose it was
        public void Dress(Look l, bool whole)
        {
            clean = whole; coat = -1;
            Color c = (Catalog.FurColor(l.fur) * 1.35f).gamma; c.a = 1; foreach (Renderer r in fur) foreach (Material m in r.sharedMaterials) m.SetColor(BaseColor, c);
            foreach (GameObject g in worn) Destroy(g); worn.Clear();
            for (int i = 0; i < 4; i++)
            {
                string id = l[(Slot)i]; Cosmetic item = Catalog.Find(id); GameObject prefab = item == null ? null : Library.Active.Wear(id); if (!prefab) continue; bool top = item.slot == Slot.Hat || item.slot == Slot.Face; Transform bone = top ? head : chest; if (!bone) continue;
                GameObject g = Instantiate(prefab, bone, false); g.transform.localPosition = -(top ? headAt : chestAt); foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) lighting.Take(r); worn.Add(g);
            }
        }
        /// <summary>Take over the exact pose of a living body.</summary>
        public void Copy(ApeBody b) { for (int i = 0; i < bones.Length; i++) { Transform t = b.Bone(bones[i].name); if (!t) continue; live[i] = t.localRotation; livePlace[i] = t.localPosition; } root.SetPositionAndRotation(b.chest.position, b.chest.rotation); Limbs(0); lastAt = main.position; moving = Vector3.zero; }

        // ================================================================================================ what happens to it
        /// <summary>It stays in the hand that has hold of it.</summary>
        public void Hold(Transform h) { stage = Stage.Held; at = Time.time; hand = h; Quaternion q = Quaternion.Inverse(h.rotation); heldAt = q * (main.position - h.position); heldTurn = q * main.rotation; recoil = Vector3.zero; foreach (Transform c in cuts) recoil -= q * c.forward; recoil = recoil.normalized * (Half ? 0.17f : piece == Piece.Head ? -0.05f : 0.06f); lean = Half ? Quaternion.AngleAxis(24, Vector3.Cross(q * Vector3.up, recoil)) : Quaternion.identity; }
        private bool Half => piece == Piece.Left || piece == Piece.Right;
        /// <summary>Let go of it. It comes to rest on this spot, whatever happens on the way.</summary>
        /// <param name="up">How fast it goes up at first, in metres a second. Negative when it is thrown down.</param><param name="turns">Degrees it tumbles through.</param>
        public void Throw(Vector3 spot, float yaw, float up, float turns)
        {
            if (stage == Stage.Held && !hand || !gameObject.activeSelf) { Lay(spot, yaw); return; } Goal(spot, yaw); p0 = main.position; q0 = main.rotation; if ((p0 - p1).sqrMagnitude > 64) { Lay(spot, yaw); return; } for (int i = 0; i < bones.Length; i++) { live[i] = bones[i].localRotation; livePlace[i] = bones[i].localPosition; } limp = 0;
            const float g = 11; float high = Mathf.Max(0.02f, p0.y - p1.y); rise = up; if (p0.y < p1.y) rise = Mathf.Max(up, Mathf.Sqrt(2 * g * (p1.y - p0.y)) + 0.5f); fall = Mathf.Clamp((rise + Mathf.Sqrt(Mathf.Max(0, rise * rise + 2 * g * (p0.y - p1.y)))) / g, 0.08f, 1.6f); rise = (p1.y - p0.y + g / 2 * fall * fall) / fall; hop = 0.10f + 0.12f * Mathf.Clamp01(high * (1.3f - weight));
            spin = turns; float a = (int)piece * 2.4f + yaw; axis = new Vector3(Mathf.Cos(a), 0.35f, Mathf.Sin(a)).normalized; stage = Stage.Flying; at = Time.time; landed = false; hand = null;
        }
        /// <summary>It has been lying there for a while.</summary>
        public void Lay(Vector3 spot, float yaw) { Goal(spot, yaw); stage = Stage.Lying; landed = true; hand = null; at = -99; wet = 0; torn = -999; Limbs(1); Move(p1, q1); lastAt = p1; }
        /// <summary>Everything flows back together.</summary>
        public void Mend(Vector3 to) { if (!gameObject.activeSelf) return; stage = Stage.Mending; at = Time.time; p0 = main.position; q0 = main.rotation; p1 = to; hand = null; }

        private void Goal(Vector3 spot, float yaw)
        {
            Quaternion q = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); p1 = spot + q * restAt; q1 = q * restTurn; still = p1; floats = 0; float water = WaterVolume.HeightAt(spot + Vector3.up * 0.1f); if (water > spot.y + 0.3f) { floats = 1; p1.y = still.y = water - 0.02f - restAt.y * 0.2f; bob = yaw * 3; }
        }
        /// <summary>From the pose it died in to the pose it settles in.</summary>
        private void Limbs(float k) { limp = k; for (int i = 1; i < bones.Length; i++) { bones[i].localRotation = Quaternion.Slerp(live[i], rest[i], k); bones[i].localPosition = Vector3.Lerp(livePlace[i], place[i], k); } }
        /// <summary>Put the moving bone somewhere, and everything else along with it.</summary>
        private void Move(Vector3 p, Quaternion q) { root.rotation = (q.normalized * Quaternion.Inverse((Quaternion.Inverse(root.rotation) * main.rotation).normalized)).normalized; root.position += p - main.position; }
        /// <summary>Arms with nobody in them hang straight down, and swing after the hand that carries the rest.</summary>
        private void Dangle(float k)
        {
            Vector3 down = (Vector3.down * 3 - moving * 0.8f).normalized; for (int i = 0; i + 2 < arm.Length + 0; i += 3) { Transform u = arm[i], f = arm[i + 1], h = arm[i + 2]; Vector3 d = (f.position - u.position).normalized; u.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(d, down), k * 0.92f) * u.rotation; d = (h.position - f.position).normalized; f.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(d, down), k * 0.8f) * f.rotation; }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime, t = Time.time - at; switch (stage)
            {
                case Stage.Held:
                    if (!hand) { stage = Stage.Lying; break; } Limbs(Mathf.SmoothStep(0, 0.35f, t * 1.6f)); Vector3 near = heldAt * Mathf.Min(1, 0.30f / Mathf.Max(0.01f, heldAt.magnitude)); float jump = 1 - Mathf.Exp(-t * 11); Move(hand.position + hand.rotation * (Vector3.Lerp(heldAt, near, t * 6) + recoil * jump), hand.rotation * Quaternion.Slerp(Quaternion.identity, lean, jump) * heldTurn); Dangle(Mathf.Clamp01(t * 2.6f)); break;
                case Stage.Flying:
                    float all = fall + hop, u = Mathf.Clamp01(t / all), w = Mathf.SmoothStep(0, 1, u); Vector3 p, flat = p1 - p0; flat.y = 0; if (t < fall) { p = p0 + flat * (0.86f * t / fall); p.y = p0.y + rise * t - 5.5f * t * t; } else { float k = Mathf.Clamp01((t - fall) / hop); p = p0 + flat * (0.86f + 0.14f * k); p.y = p1.y + Mathf.Sin(k * Mathf.PI) * hop * hop * 1.9f; if (!landed) Landed(); }
                    Quaternion start = q1 * Quaternion.AngleAxis(spin, axis); Limbs(Mathf.SmoothStep(0, 1, u * 1.08f)); Move(p, q1 * Quaternion.AngleAxis(spin * (1 - w), axis) * Quaternion.Slerp(Quaternion.Inverse(start) * q0, Quaternion.identity, w)); if (u >= 1) { stage = Stage.Lying; at = Time.time; Limbs(1); Move(p1, q1); } break;
                case Stage.Lying:
                    if (floats > 0) Move(still + Vector3.up * (Mathf.Sin(Time.time * 0.9f + bob) * 0.025f), Quaternion.Euler(Mathf.Sin(Time.time * 0.7f + bob) * 4, 0, Mathf.Cos(Time.time * 0.6f + bob) * 4) * q1); break;
                case Stage.Mending:
                    float m = Mathf.Clamp01(t / 0.6f), e = m * m * (3 - 2 * m); Move(Vector3.Lerp(p0, p1, e) + Quaternion.Euler(0, m * 300 + (int)piece * 90, 0) * Vector3.forward * (0.22f * Mathf.Sin(m * Mathf.PI)) + Vector3.up * (0.25f * Mathf.Sin(m * Mathf.PI)), Quaternion.Euler(0, m * 240, 0) * q0); root.localScale = Vector3.one * Mathf.Max(0.02f, 1 - Mathf.Max(0, m - 0.55f) * 2.2f); if (m >= 1) { Give(); return; } break;
            }
            if (dt > 0) moving = Vector3.Lerp(moving, (main.position - lastAt) / dt, 0.3f); lastAt = main.position; lighting.At(main.position + Vector3.up * 0.15f); Bleed(dt); Drips(dt);
        }
        // How far it is from the middle of a cut to its rim, and how thick the stream from it is, in metres.
        private float Rim => piece switch { Piece.Head or Piece.NoHead => 0.045f, Piece.Upper or Piece.Lower => 0.085f, Piece.Left or Piece.Right => 0.17f, _ => 0.036f };
        private float Bore => piece switch { Piece.Head or Piece.NoHead => 0.028f, Piece.Upper or Piece.Lower => 0.031f, Piece.Left or Piece.Right => 0.030f, _ => 0.024f };
        private int Runs => piece switch { Piece.Upper or Piece.Lower or Piece.Left or Piece.Right => 3, Piece.Head or Piece.NoHead => 2, _ => 1 };
        private float Wide => Half ? 0.36f : Rim * 1.5f;
        /// <summary>
        /// What is open bleeds: it wells up over everything inside, runs to the lowest edge and pours from there, in beats that get slower and weaker,
        /// and soaks into the fur around it. After a while it only oozes.
        /// </summary>
        private void Bleed(float dt)
        {
            if (cuts.Length == 0) return; meat ??= Own(open); skin ??= Own(fur); float t = Time.time - torn, lasts = Gore.Lasts; bool runs = Gore.Runs && !clean;
            float flowing = runs && stage != Stage.Mending ? Mathf.Max(Mathf.Exp(-t / (4.5f * lasts)), 0.22f * Mathf.Clamp01(1 - t / (50 * lasts))) : 0; beat += dt * Mathf.Lerp(0.8f, 2, flowing); float pulse = 0.5f + 0.5f * Mathf.Sin(beat * 6.2832f); pulse *= pulse;
            // Which way it runs over the cut: down, along the surface.
            Transform c0 = cuts[0]; Vector3 n = c0.forward, d = cuts.Length > 1 ? Vector3.down : Vector3.down - n * Vector3.Dot(Vector3.down, n); float steep = d.magnitude; d = steep > 0.08f ? d / steep : c0.up; down = Vector3.Slerp(down, d, 1 - Mathf.Exp(-dt * 9)).normalized; side = Vector3.Cross(n, down); side = side.sqrMagnitude > 1e-4f ? side.normalized : c0.right;
            flow = Mathf.Repeat(flow + dt * (0.02f + flowing * (0.22f + 0.55f * pulse)) * (0.3f + 0.7f * steep), 5); float film = !runs ? 0.26f : Mathf.Lerp(0.46f, 1, Mathf.Sqrt(flowing)) * Mathf.Min(1.08f, 0.55f + 0.45f * Gore.Blood); Vector3 o = cuts.Length > 1 ? main.position : c0.position;
            foreach (Material m in meat) { m.SetVector(BleedAt, new Vector4(o.x, o.y, o.z, film)); m.SetVector(BleedDown, new Vector4(down.x, down.y, down.z, flow)); m.SetVector(BleedSide, new Vector4(side.x, side.y, side.z, Gore.Insides ? 0 : 1)); }
            float cover = clean ? 0 : Mathf.Lerp(0.8f, 1.35f, Mathf.Clamp01(t / 5)) * Gore.Coat; if ((soakAt -= dt) <= 0 && !Mathf.Approximately(cover, coat)) { soakAt = 0.12f; coat = cover; foreach (Material m in skin) m.SetVector(GoreAt, soak * cover); }
            float reach = clean ? 0 : Mathf.Lerp(0.35f, 1, Mathf.Sqrt(Mathf.Clamp01(t / 7))) * Mathf.Min(1.15f, Gore.Coat); for (int i = 0; i < 2; i++) { bool has = i < cuts.Length; Vector3 p = has ? cuts[i].position : Vector3.zero, f = has ? cuts[i].forward : Vector3.up; foreach (Material m in skin) { m.SetVector(SoakAt[i], new Vector4(p.x, p.y, p.z, has ? reach : 0)); m.SetVector(SoakOut[i], new Vector4(f.x, f.y, f.z, Wide)); } }

            Blood b = Blood.Instance; if (!b || flowing <= 0) return; if (floats > 0) { if (flowing > 0.2f && Random.value < dt * 1.4f) b.Cloud(cuts[Random.Range(0, cuts.Length)].position, 0.3f); return; }
            bool push = pulse > 0.8f && !spurt; if (push) spurt = true; else if (pulse < 0.3f) spurt = false; int each = Runs + (Gore.Level == GoreLevel.Savage ? 1 : 0);
            for (int i = 0; i < cuts.Length; i++)
            {
                Transform c = cuts[i]; n = c.forward; if (push && flowing > 0.4f) b.Burst(c.position, n * ((0.9f + 1.5f * flowing) * Gore.Force) + Vector3.up * 0.25f, Gore.Level == GoreLevel.Savage ? 7 : 3, 0.35f);
                if (stage == Stage.Flying || flowing < 0.14f) continue; d = Vector3.down - n * Vector3.Dot(Vector3.down, n); if (d.sqrMagnitude < 0.02f) continue; d = d.normalized; Vector3 across = Vector3.Cross(n, d);
                for (int j = 0; j < each; j++) { float u = each > 1 ? (j - 0.42f * (each - 1)) / (each - 1) * 1.1f : 0; b.Pour(number + i * 4 + j, c.position + d * (Rim * (1 - 0.7f * u * u)) + across * (u * Rim) + n * 0.008f, moving * 0.6f + n * ((stage == Stage.Held ? 0.12f + 0.75f * flowing * pulse : 0.10f) * Gore.Force) + d * 0.15f, Bore * Gore.Force * Mathf.Sqrt(flowing) * (0.55f + 0.45f * pulse) * Mathf.Clamp(Gore.Blood, 0.4f, 1.25f) * (1 - 0.6f * Mathf.Abs(u))); }
            }
        }
        private static readonly int BleedAt = Shader.PropertyToID("_BleedAt"), BleedDown = Shader.PropertyToID("_BleedDown"), BleedSide = Shader.PropertyToID("_BleedSide"); private static readonly int[] SoakAt = { Shader.PropertyToID("_SoakAt"), Shader.PropertyToID("_SoakAt2") }, SoakOut = { Shader.PropertyToID("_SoakOut"), Shader.PropertyToID("_SoakOut2") };
        private static Material[] Own(Renderer[] from) { var l = new List<Material>(); foreach (Renderer r in from) if (r) foreach (Material m in r.sharedMaterials) if (m && !l.Contains(m)) l.Add(m); return l.ToArray(); }
        /// <summary>For a moment it also throws off drops, wherever it is.</summary>
        private void Drips(float dt)
        {
            if (wet <= 0 || cuts.Length == 0 || !Blood.Instance || clean) return; wet -= dt * (stage == Stage.Lying ? 0.45f : 0.24f); drip += dt * wet * wet * (stage == Stage.Lying ? 9 : 34) * Gore.Blood; while (drip > 1) { drip -= 1; Transform c = cuts[Random.Range(0, cuts.Length)]; Vector3 side = Random.insideUnitSphere * 0.05f; Blood.Instance.Drop(c.position + side - c.forward * Vector3.Dot(side, c.forward), c.forward * (0.2f + 0.7f * wet * Random.value) + moving * 0.5f + Random.insideUnitSphere * 0.25f, (0.007f + Random.value * Random.value * 0.016f) * Gore.Drops); }
        }
        private void Landed()
        {
            landed = true; PlayerRig me = PlayerRig.Instance; bool soft = Settings.Data.softScares; float hard = Mathf.Clamp01((11 * fall - rise) / 7); if (floats > 0) { App.Splash(p1, 0.8f + weight * 1.6f); if (Blood.Instance && !soft) Blood.Instance.Cloud(p1, 0.5f + weight); return; }
            Sound.Play(weight > 0.6f ? "slam_body" : piece == Piece.Head ? "thud_hollow" : "flop" + Random.Range(0, 3), p1, (soft ? 0.4f : 0.75f) + hard * 0.25f, 0.95f + Random.value * 0.1f, 1.6f, 28); if (me && (me.Head - p1).sqrMagnitude < 16) me.Buzz(0.15f + weight * 0.5f, 0.05f);
            if (Effects.Instance) Effects.Instance.Dust(still, Vector3.up, 1.5f + weight * 3, Effects.DustOf(Footfall.Under(p1 + Vector3.up * 0.3f, p1))); if (Blood.Instance && !soft && soak != Vector4.zero) { if (weight > 0.5f) Blood.Instance.Smeared(p1 - moving.normalized * 0.25f, moving, 0.9f); foreach (Transform c in cuts) Blood.Instance.Burst(c.position, c.forward * (1.1f * Gore.Force) + Vector3.up * 0.8f, 5 + (int)(weight * 8), 0.8f); }
        }
    }
}
