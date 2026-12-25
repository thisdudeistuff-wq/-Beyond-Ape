using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// One part of an ape that has come apart, or all of one that no longer moves by itself. It starts in exactly the pose the living body had, and from
    /// then on it is a ragdoll: it hangs from whatever hand has it, flops when it lands, and gives way when it is hit. Its middle follows the path the
    /// host agreed to, so it ends up in the same place for everybody; how the arms lie is each device's own business.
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
        [Tooltip("The two halves of a chest that was opened, hinged at the ribs: left, then right.")] public Transform[] flaps = new Transform[0]; [Tooltip("What still beats for a moment.")] public Transform heart;
        [Tooltip("Only for what a blade left: that gets its shape when it is needed.")] public SlicedBody sliced;

        private enum Stage { Away, Held, Flying, Lying, Mending, Leaving }
        private Stage stage; private float at, limp, wet, drip, torn, flow, beat, soakAt, coat, wayAt, quiet, smearAt, water = float.NegativeInfinity, tide, swat; private Vector3 p0, p1, lastAt, moving, heldAt, pinned, palm, smeared; private Quaternion q0, heldTurn, roll; private Transform hand; private static int made; private int number, pin = -1; private bool spurt, clean, rigid; private Vector3 down = Vector3.down, side = Vector3.right, along; private Material[] meat, skin;
        private readonly float[] swing = new float[2], swingV = new float[2]; private float beats; private Vector3 axis; private bool onBlade; private int thumps;
        /// <summary>The blade it hangs on went in from behind.</summary>
        public bool behind { get; private set; }
        private Ragdoll rag; private Vector3? home; private float stopped; private Vector3 stoodAt; private readonly List<Vector3> way = new List<Vector3>(); private Transform belly, neck; private readonly Transform[] up = new Transform[2], fore = new Transform[2], paw = new Transform[2]; private Vector3 mainBind, bellyBind, neckBind; private readonly Vector3[] upBind = new Vector3[2], foreBind = new Vector3[2]; private Transform[] owner; private Vector3[] ownerBind; private bool[] driven;
        private Quaternion[] live; private Vector3[] livePlace, place; private Vector3 headAt, chestAt; private readonly List<GameObject> worn = new List<GameObject>(); private Dictionary<string, int> names;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), GoreAt = Shader.PropertyToID("_GoreAt");
        private Vector3[] bindAt; private bool[] limb; private Material[] coats; private float[] rims; private TornPiece veil; private readonly List<TornPiece> heirs = new List<TornPiece>(); private float left; private int laid;
        /// <summary>Which part of a body this is, as cuts.</summary>
        public Fragment Form => sliced ? sliced.Shape : Fragment.Of(piece);
        /// <summary>It is there to be seen, or could be at once.</summary>
        public bool Ready => !sliced || sliced.Ready; /// <summary>Something else is still shown in its place. Asked every frame until it says yes.</summary>
        public System.Func<bool> Wait;
        public bool Holding => stage == Stage.Held; public bool Busy => stage == Stage.Held || stage == Stage.Flying || stage == Stage.Mending;
        /// <summary>The middle of it.</summary>
        public Vector3 At => main.position;
        /// <summary>The middle of its weight, which is what flies along the path of a throw.</summary>
        public Vector3 Middle => rag != null ? rag.Middle : main.position;
        /// <summary>How far a hand is from the nearest part of it, and which part that is.</summary>
        public float Reach(Vector3 p, out int part) { part = rag.Nearest(p, out float d); return d; }
        /// <summary>The hand it hangs from, or nothing.</summary>
        public Transform Hand => stage == Stage.Held ? hand : null; public bool Held => stage == Stage.Held; public bool Flying => stage == Stage.Flying;
        public bool Still => stage == Stage.Lying && rag.Asleep;

        private void Awake() { if (live == null) Learn(); }
        private void Learn()
        {
            number = ++made * 32; live = new Quaternion[bones.Length]; livePlace = new Vector3[bones.Length]; place = new Vector3[bones.Length]; bindAt = new Vector3[bones.Length]; limb = new bool[bones.Length]; names = new Dictionary<string, int>(); for (int i = 0; i < bones.Length; i++) { string n = bones[i].name; place[i] = livePlace[i] = bones[i].localPosition; live[i] = Quaternion.identity; names[n] = i; bindAt[i] = transform.InverseTransformPoint(bones[i].position); limb[i] = n.StartsWith("up") || n.StartsWith("fore") || n.StartsWith("hand"); } Fit();
        }
        private Transform Bone(string n) => names.TryGetValue(n, out int k) ? bones[k] : null; private Vector3 In(Transform t) => bindAt[names[t.name]];
        /// <summary>Which bones are moved by which weights. For what a blade left this is worked out anew every time.</summary>
        private void Fit()
        {
            Fragment f = sliced ? sliced.Shape : null; if (sliced && f == null) f = Fragment.Of((ulong[])null); if (sliced) { main = Bone(f.main); weight = f.Weight; head = sliced.Head ? Bone("head") : null; chest = sliced.Chest ? Bone("chest") : null; soak = Vector4.zero; if (sliced.Shape != null) { cuts = sliced.Place(Bone, n => bindAt[names[n]]); rims = new float[cuts.Length]; for (int i = 0; i < cuts.Length; i++) rims[i] = f.faces[f.faces.Length - 1 - i].rim; } }
            if (head) headAt = In(head); if (chest) chestAt = In(chest); rag = f != null ? new Ragdoll(f) : new Ragdoll(piece); mainBind = In(main); belly = Bone("belly"); neck = Bone("neck"); bellyBind = In(belly); neckBind = In(neck); driven = new bool[bones.Length];
            for (int i = 0; i < 2; i++) { string s = i == 0 ? "L" : "R"; up[i] = Bone("up" + s); fore[i] = Bone("fore" + s); paw[i] = Bone("hand" + s); upBind[i] = In(up[i]); foreBind[i] = In(fore[i]); } owner = new Transform[rag.Count]; ownerBind = new Vector3[rag.Count];
            for (int i = 0; i < rag.Count; i++) { Transform o = rag.solid && main != root ? main : root; if (i == rag.skull) o = Bone("head"); else if (i == rag.hips && piece != Piece.Left && piece != Piece.Right) o = belly; for (int k = 0; k < 2; k++) if (i == rag.elbow[k]) o = sliced && rag.hand[k] < 0 ? up[k] : fore[k]; else if (i == rag.hand[k]) o = paw[k]; else if (i == rag.shoulder[k] && !rag.solid) o = up[k]; owner[i] = o; ownerBind[i] = In(o); }
            void Mark(Transform t) { if (t) driven[names[t.name]] = true; } Mark(root); Mark(main); if (f != null) { if (rag.hips >= 0 && rag.hips != rag.core) Mark(belly); if (rag.skull >= 0) { Mark(neck); Mark(Bone("head")); } for (int k = 0; k < 2; k++) if (rag.elbow[k] >= 0) { Mark(up[k]); if (rag.hand[k] >= 0) { Mark(fore[k]); Mark(paw[k]); } } return; }
            if (piece != Piece.Head) { Mark(belly); Mark(neck); Mark(Bone("head")); } for (int k = 0; k < 2; k++) { Mark(up[k]); Mark(fore[k]); Mark(paw[k]); }
        }
        /// <summary>How a bone that nothing moves is turned. In a cut piece all of those are straight, because its weights are laid out that way, except for fingers.</summary>
        private Quaternion Rest(int i) => sliced && limb[i] ? Quaternion.identity : rest[i];
        private Material[] Skin() => skin ??= sliced ? new[] { sliced.levels[0].sharedMaterials[0] } : Own(fur); private Material[] Meat() { if (meat != null) return meat; if (!sliced) return meat = Own(open); Material[] m = sliced.levels[0].sharedMaterials; return meat = new[] { m[1], m[2] }; }

        /// <summary>Which point of the resting model is at this place, and how the part it belongs to is turned.</summary>
        public void Model(Vector3 at, out Vector3 model, out Quaternion turned)
        {
            int i = rag.Nearest(at, out _); Transform o = owner[i]; model = ownerBind[i] + Quaternion.Inverse(o.rotation) * (at - o.position); for (int k = 0; k < 2; k++) if (i == rag.hand[k] && Vector3.Dot(model - Slice.Shoulder(k + 1), Slice.Along(k + 1)) < Slice.Wrist - 0.02f) { o = fore[k]; model = foreBind[k] + Quaternion.Inverse(o.rotation) * (at - o.position); } else if (i == rag.elbow[k] && Vector3.Dot(model - Slice.Shoulder(k + 1), Slice.Along(k + 1)) < Slice.Elbow - 0.02f) { o = up[k]; model = upBind[k] + Quaternion.Inverse(o.rotation) * (at - o.position); } turned = o.rotation;
        }
        /// <summary>How far something long, like a blade, is from the surface of it, and where on the blade that is.</summary>
        public float Meets(Vector3 a, Vector3 b, out Vector3 at)
        {
            float best = 99; at = b; Vector3 l = b - a; float n = Mathf.Max(1e-6f, l.sqrMagnitude); void Try(Vector3 p, float r, ref Vector3 o) { Vector3 q = a + l * Mathf.Clamp01(Vector3.Dot(p - a, l) / n); float d = (q - p).magnitude - r; if (d < best) { best = d; o = q; } }
            for (int i = 0; i < rag.Count; i++) Try(rag.at[i], rag.size[i], ref at); void Between(int i, int j, ref Vector3 o) { if (i < 0 || j < 0) return; for (int k = 1; k < 4; k++) Try(Vector3.Lerp(rag.at[i], rag.at[j], k / 4f), Mathf.Min(rag.size[i], rag.size[j]), ref o); } for (int k = 0; k < 2; k++) { Between(rag.shoulder[k], rag.elbow[k], ref at); Between(rag.elbow[k], rag.hand[k], ref at); } if (rag.solid) { Between(0, 1, ref at); Between(1, 2, ref at); Between(0, 2, ref at); } Between(rag.core, rag.hips, ref at); return best;
        }

        // ================================================================================================ a few of each, kept ready
        private static readonly Dictionary<Piece, Stack<TornPiece>> spare = new Dictionary<Piece, Stack<TornPiece>>(); private static Transform shelf;
        private static TornPiece Make(Piece p)
        {
            if (!shelf) shelf = new GameObject("Torn Pieces").transform; GameObject g = Library.Active.Prop("torn_" + p.ToString().ToLowerInvariant()); if (!g) return null; TornPiece t = Instantiate(g, shelf).GetComponent<TornPiece>(); if (t.live == null) t.Learn(); t.gameObject.SetActive(false); return t;
        }
        /// <summary>Have one of each at hand before anything happens, a few at a time, so that the moment itself does not stutter.</summary>
        public static System.Collections.IEnumerator Prepare() { for (int i = 0; i <= (int)Piece.Sliced; i++) { var p = (Piece)i; if (!spare.TryGetValue(p, out Stack<TornPiece> s)) spare[p] = s = new Stack<TornPiece>(); for (int k = s.Count; k < (p == Piece.Sliced ? 3 : 1); k++) { TornPiece t = Make(p); if (t) s.Push(t); } yield return null; } }
        /// <summary>Told when this player hits it, with the speed it should leave at. True when somebody else decides where it goes from there.</summary>
        public System.Func<Vector3, bool> Struck;
        /// <param name="f">For what a blade left: which part it is.</param>
        public static TornPiece Take(Piece p, Fragment f = null) { TornPiece t = null; if (spare.TryGetValue(p, out Stack<TornPiece> s)) while (s.Count > 0 && !t) t = s.Pop(); if (!t) t = Make(p); if (t) { t.gameObject.SetActive(true); t.stage = Stage.Away; t.root.localScale = Vector3.one; t.limp = 0; t.pin = -1; t.home = null; t.way.Clear(); t.wet = 1; t.torn = Time.time; t.flow = Random.value * 5; t.beat = 0; t.spurt = false; t.soakAt = 0; t.beats = 0; t.thumps = 0; t.swing[0] = t.swing[1] = 4; t.swingV[0] = t.swingV[1] = 0; t.Off(); t.veil = null; t.Wait = null; t.laid = 0; if (t.sliced) { for (int i = 1; i < t.bones.Length; i++) t.bones[i].localPosition = t.place[i]; t.sliced.Become(f ?? Fragment.Of((ulong[])null)); t.Fit(); } } return t; }
        /// <summary>
        /// Two pieces where there was one. The old one stays, quite still, until both new ones can be seen; that is one blink, and it is also what makes a cut feel hard.
        /// </summary>
        public static TornPiece From(TornPiece o, Fragment f)
        {
            TornPiece t = Take(Piece.Sliced, f); if (!t) return null; t.clean = o.clean; t.look = o.look; t.Dress(o.look, false); for (int i = 0; i < t.bones.Length; i++) if (o.names.TryGetValue(t.bones[i].name, out int k)) { t.live[i] = o.bones[k].localRotation; t.livePlace[i] = o.bones[k].localPosition; t.bones[i].localRotation = t.live[i]; t.bones[i].localPosition = t.livePlace[i]; } t.root.SetPositionAndRotation(o.root.position, o.root.rotation);
            foreach (GameObject g in o.worn) if (g && g.name == Wound && o.names.TryGetValue(g.transform.parent.name, out int k)) t.Gash(g.transform, k, o.bindAt[k]); t.limp = 0; t.stopped = Time.time + Killing.Stop; t.stoodAt = t.root.position; t.Weigh(o.moving, false); t.lastAt = t.main.position; t.moving = o.moving; t.veil = o; o.heirs.Add(t); return t;
        }
        /// <summary>It has come apart, and what it was goes on as other pieces.</summary>
        public void Leave() { Struck = null; Off(); hand = null; stage = Stage.Leaving; left = Time.time; }
        /// <summary>It goes its own way: away from what it was part of a moment ago.</summary>
        public void Part(Vector3 with, float hard) { if (rag == null) return; Vector3 v = (cuts.Length > 0 ? -cuts[0].forward : Vector3.up) * (0.9f * hard) + with + Vector3.up * (0.5f * hard); for (int i = 0; i < rag.Count; i++) rag.Push(i, v + Random.insideUnitSphere * (0.35f * hard)); }
        /// <summary>The newest cut opens: it is heard, and it bleeds at once.</summary>
        public void Opened(Vector3 way, bool loud)
        {
            wet = 1; torn = Time.time; beat = 0; bool soft = Settings.Data.softScares; if (loud) { Sound.Play("cut_off" + Random.Range(0, 3), Middle, soft ? 0.35f : 0.95f, (weight < 0.15f ? 1.12f : 0.96f) + Random.value * 0.08f, 1.8f, 34); } Blood b = Blood.Instance; if (!b || soft || clean || cuts.Length == 0) return; Transform c = cuts[0]; float big = Mathf.Clamp(RimOf(0) * 11, 0.35f, 1.2f); Vector3 d = way.sqrMagnitude > 0.01f ? way.normalized : c.forward;
            b.Burst(c.position, d * (2.2f * Gore.Force) + c.forward * 0.8f + Vector3.up * 0.4f, (int)(13 * big), 0.9f); Fan(c.position, d, c.forward, big); if (Chunks.Instance) Chunks.Instance.Throw(c.position, d * 1.6f + c.forward, 1.8f * big, 1.1f);
        }
        /// <summary>What a blade throws off lands in one line, as steep as the cut was.</summary>
        public static void Fan(Vector3 at, Vector3 way, Vector3 face, float big) { Blood b = Blood.Instance; if (!b) return; Vector3 line = Vector3.Cross(way, face); if (line.sqrMagnitude < 0.01f) line = Vector3.Cross(way, Vector3.up); line = line.normalized; for (int i = -3; i <= 3; i++) b.Splash(at, way + line * (i * 0.15f), 1, big * (1 - 0.09f * Mathf.Abs(i))); }
        private const string Wound = "Gash (kept)"; private Look look;
        /// <summary>A wound it already had stays where it was, if that place is still here.</summary>
        private void Gash(Transform c, int bone, Vector3 bind) { if (sliced && !sliced.Shape.Has(bind + c.localPosition)) return; GameObject g = Instantiate(Library.Active.Prop("gash"), bones[bone], false); g.name = Wound; g.transform.SetLocalPositionAndRotation(c.localPosition, c.localRotation); g.transform.localScale = c.localScale; foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) lighting.Take(r); worn.Add(g); if (sliced) g.SetActive(sliced.Shown); }
        /// <summary>From now on it is this one that can be seen.</summary>
        private void Reveal() { sliced.Show(); foreach (GameObject g in worn) g.SetActive(true); }
        /// <summary>Not needed any more.</summary>
        public void Give() { Struck = null; if (stage == Stage.Away && !gameObject.activeSelf) return; stage = Stage.Away; hand = null; foreach (GameObject g in worn) Destroy(g); worn.Clear(); heirs.Clear(); veil = null; Wait = null; if (sliced) sliced.Hide(); gameObject.SetActive(false); if (!spare.TryGetValue(piece, out Stack<TornPiece> s)) spare[piece] = s = new Stack<TornPiece>(); if (s.Count < 3) s.Push(this); else Destroy(gameObject); }
        public static void Clear() { spare.Clear(); if (shelf) Destroy(shelf.gameObject); shelf = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Fresh() { spare.Clear(); shelf = null; }

        // ================================================================================================ whose it was
        public void Dress(Look l, bool whole)
        {
            clean = whole; coat = -1; look = l;
            Color c = (Catalog.FurColor(l.fur) * 1.35f).gamma; c.a = 1; foreach (Material m in Skin()) m.SetColor(BaseColor, c);
            foreach (GameObject g in worn) Destroy(g); worn.Clear();
            for (int i = 0; i < 4; i++)
            {
                string id = l[(Slot)i]; Cosmetic item = Catalog.Find(id); GameObject prefab = item == null ? null : Library.Active.Wear(id); if (!prefab) continue; bool top = item.slot == Slot.Hat || item.slot == Slot.Face; Transform bone = top ? head : chest; if (!bone) continue;
                GameObject g = Instantiate(prefab, bone, false); g.transform.localPosition = -(top ? headAt : chestAt); foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) lighting.Take(r); worn.Add(g); if (sliced) g.SetActive(sliced.Shown);
            }
        }
        /// <summary>Take over the exact pose of a living body, and the way it was going.</summary>
        public void Copy(ApeBody b, Vector3 speed = default)
        {
            for (int i = 0; i < bones.Length; i++) { Transform t = b.Bone(bones[i].name); if (!t) continue; live[i] = t.localRotation; livePlace[i] = t.localPosition; bones[i].localRotation = live[i]; bones[i].localPosition = livePlace[i]; } root.SetPositionAndRotation(b.chest.position, b.chest.rotation); if (!clean && (sliced || Takedowns.Main(piece) && piece != Piece.Pierced)) foreach (Transform c in b.Open) if (names.TryGetValue(c.parent.name, out int k)) Gash(c, k, bindAt[k]); limp = 0; stopped = Time.time + Killing.Stop; stoodAt = root.position; Weigh(speed, false); lastAt = main.position; moving = speed;
        }
        /// <summary>Where the weights are follows from where the bones are. From then on it is the other way round.</summary>
        private void Weigh(Vector3 speed, bool sleep) { rag.Set(PhysicsWorld.Instance, i => owner[i].position + owner[i].rotation * (rag.bind[i] - ownerBind[i]), speed, sleep); if (!rag.solid) { roll = main.rotation; along = Along; } }
        private int Side => sliced ? sliced.Shape.Which : piece == Piece.ArmR ? 1 : 0; private Vector3 Along => rag.at[rag.hand[Side]] - rag.at[rag.elbow[Side]];

        // ================================================================================================ what happens to it
        /// <summary>It is in a hand. part is which of its weights that hand has, or none when nobody said.</summary>
        public void Hold(Transform h, int part = -1, Vector3 grip = default)
        {
            Off(); stage = Stage.Held; at = Time.time; hand = h; palm = grip; home = null; way.Clear(); Vector3 p = h.position + h.rotation * grip; rigid = piece == Piece.Head || piece == Piece.Lower || sliced && rag.Count == 3; pin = part >= 0 && part < rag.Count ? part : rag.Nearest(p, out _); pinned = rag.at[pin]; rag.Wake();
            if (!rigid) return; Quaternion q = Quaternion.Inverse(h.rotation); heldAt = q * (main.position - p); heldTurn = q * main.rotation;
        }
        private void Off() { onBlade = false; if (rag != null) { rag.staked = -1; rag.stakeAt = null; } }
        /// <summary>It hangs on a blade that goes right through it. Everything is seen from the hand: where on the blade, and which way the blade points.</summary>
        public void Spear(Transform h, Vector3 on, Vector3 dir, bool fromBehind)
        {
            if (rag.front < 0) { Hold(h, -1, on); return; } stage = Stage.Held; at = Time.time; hand = h; palm = on; axis = dir * (fromBehind ? -1 : 1); behind = fromBehind; home = null; way.Clear(); rigid = false; onBlade = true; pin = rag.front; rag.staked = rag.back; rag.stakeAt = rag.at[rag.back]; pinned = rag.at[pin]; rag.Wake();
        }
        /// <summary>Along a path that everybody works out for themselves, 60 steps a second.</summary>
        public void Fly(List<Vector3> path, float since) { Off(); if (path.Count < 2) { Settle(path.Count > 0 ? path[0] : Middle); return; } stage = Stage.Flying; ends = null; hand = null; at = Time.time; wayAt = Mathf.Max(since, stopped); way.Clear(); way.AddRange(path); pinned = rag.Middle; home = null; rag.Wake(); smearAt = 0; }
        /// <summary>Let go of it. It comes to rest on this spot, whatever happens on the way.</summary>
        /// <param name="rise">How fast it goes up at first, in metres a second. Negative when it is thrown down.</param>
        public void Throw(Vector3 spot, float rise)
        {
            if (stage == Stage.Held && !hand || !gameObject.activeSelf) { Lay(spot, 0); return; } Vector3 a = rag.Middle, b = Rests(spot); if ((a - b).sqrMagnitude > 64) { Lay(spot, 0); return; } if (Afloat(spot)) { Settle(spot); return; }
            const float g = 11; if (a.y < b.y) rise = Mathf.Max(rise, Mathf.Sqrt(2 * g * (b.y - a.y)) + 0.5f); float fall = Mathf.Clamp((rise + Mathf.Sqrt(Mathf.Max(0, rise * rise + 2 * g * (a.y - b.y)))) / g, 0.08f, 1.6f); rise = (b.y - a.y + g / 2 * fall * fall) / fall; var l = new List<Vector3>(); int n = Mathf.Max(2, Mathf.CeilToInt(fall * 60)); for (int i = 0; i <= n; i++) { float t = i * fall / n; Vector3 p = Vector3.Lerp(a, b, t / fall); p.y = a.y + rise * t - g / 2 * t * t; l.Add(p); } Fly(l, Time.time);
        }
        /// <summary>It has come off, and nothing decides yet where it goes.</summary>
        public void Loose(Vector3 v) { Off(); stage = Stage.Lying; at = Time.time; hand = null; pin = -1; way.Clear(); home = null; for (int i = 0; i < rag.Count; i++) rag.Push(i, v + Random.insideUnitSphere * (v.magnitude * 0.25f)); }
        /// <summary>Fingers close on it, and it gives.</summary>
        public void Squeeze(float hard)
        {
            Blood b = Blood.Instance; Sound.Play("squish" + Random.Range(0, 3), Middle, (Settings.Data.softScares ? 0.3f : 0.8f) * hard, 0.92f + Random.value * 0.18f, 1, 14); if (!b || clean || Settings.Data.softScares) return; wet = Mathf.Max(wet, 0.55f); torn = Mathf.Max(torn, Time.time - 9 * Gore.Lasts); foreach (Transform c in cuts) { b.Burst(c.position, c.forward * (3.1f * Gore.Force) + Vector3.up * 0.3f, 8, 0.8f); b.Splash(c.position, c.forward, 1, 0.8f); if (Chunks.Instance) Chunks.Instance.Throw(c.position, c.forward * 1.5f, 0.6f, 0.8f); }
        }
        private Vector3 Rests(Vector3 spot) => spot + Vector3.up * rag.size[rag.core];
        private bool Afloat(Vector3 spot) => WaterVolume.HeightAt(spot + Vector3.up * 0.1f) > spot.y + 0.3f;
        /// <summary>It belongs here now. If it is close it finds its own way.</summary>
        public void Settle(Vector3 spot) { if ((rag.Middle - spot).sqrMagnitude > 6) { Lay(spot, 0); return; } Off(); stage = Stage.Lying; hand = null; pin = -1; way.Clear(); home = Rests(spot); rag.Wake(); }
        /// <summary>It has been lying there for a while.</summary>
        public void Lay(Vector3 spot, float yaw)
        {
            Quaternion q = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); for (int i = 1; i < bones.Length; i++) { bones[i].localRotation = rest[i]; bones[i].localPosition = place[i]; live[i] = rest[i]; livePlace[i] = place[i]; } Off(); swing[0] = swing[1] = Gapes; beats = 99; Move(spot + q * restAt, q * restTurn); stage = Stage.Lying; hand = null; pin = -1; way.Clear(); limp = 1; at = torn = -999; wet = 0; home = Rests(spot); Weigh(Vector3.zero, true); Vector3 off = spot - rag.Middle; off.y = 0; if (sliced) { float low = 99; for (int i = 0; i < rag.Count; i++) low = Mathf.Min(low, rag.at[i].y - rag.size[i]); off.y = spot.y + 0.01f - low; } Move(main.position + off, main.rotation); Weigh(Vector3.zero, !Afloat(spot) && (!sliced || ++laid > 2)); /* a cut piece has no pose of its own to lie in, so it finds one */ /* its middle on the spot, like everywhere else, or it would slide over */ lastAt = main.position; moving = Vector3.zero;
        }
        /// <summary>Everything flows back together.</summary>
        public void Mend(Vector3 to) { if (!gameObject.activeSelf) return; stage = Stage.Mending; at = Time.time; p0 = main.position; q0 = main.rotation; p1 = to; hand = null; pin = -1; }

        /// <summary>Put the moving bone somewhere, and everything else along with it.</summary>
        private void Move(Vector3 p, Quaternion q) { root.rotation = (q.normalized * Quaternion.Inverse((Quaternion.Inverse(root.rotation) * main.rotation).normalized)).normalized; root.position += p - main.position; }
        /// <summary>The bones go where the weights are. At first a little of the pose it died in shows through.</summary>
        private void Shape(float dt)
        {
            limp = Mathf.MoveTowards(limp, 1, dt * 3.4f); float k = Mathf.SmoothStep(0, 1, limp); if (limp < 1) for (int i = 1; i < bones.Length; i++) { bones[i].localPosition = Vector3.Lerp(livePlace[i], place[i], k); if (!driven[i]) bones[i].localRotation = Quaternion.Slerp(live[i], Rest(i), k); }
            Quaternion q; if (rag.solid) { q = rag.Turned; Move(rag.Point(mainBind, q), q); } else
            {
                int s = Side; Vector3 d = Along; roll = (Quaternion.FromToRotation(along, d) * roll).normalized; along = d; root.rotation = roll; Aim(up[s], roll * (foreBind[s] - upBind[s]), rag.at[rag.elbow[s]] - rag.at[rag.shoulder[s]], roll, 1); fore[s].rotation = roll; root.position += rag.at[rag.elbow[s]] - fore[s].position; paw[s].localRotation = Quaternion.Slerp(live[names[paw[s].name]], Quaternion.identity, k); return;
            }
            if (piece == Piece.Head || piece == Piece.Lower || rag.Count == 3) return; if (rag.hips >= 0 && rag.hips != rag.core) Aim(belly, q * (rag.bind[rag.hips] - bellyBind), rag.at[rag.hips] - belly.position, q, k);
            if (rag.skull >= 0) { Quaternion n = Quaternion.FromToRotation(q * (rag.bind[rag.skull] - neckBind), rag.at[rag.skull] - neck.position) * q; Turn_(neck, Quaternion.Slerp(q, n, 0.5f), k); Turn_(bones[names["head"]], n, k); }
            if (sliced) for (int s = 0; s < 2; s++) if (rag.elbow[s] >= 0 && rag.hand[s] < 0) Aim(up[s], q * (rag.bind[rag.elbow[s]] - upBind[s]), rag.at[rag.elbow[s]] - up[s].position, q, k); // a stump
            for (int s = 0; s < 2; s++) { if (rag.hand[s] < 0) continue; Aim(up[s], q * (foreBind[s] - upBind[s]), rag.at[rag.elbow[s]] - up[s].position, q, k); Quaternion u = up[s].rotation; Aim(fore[s], u * (rag.bind[rag.hand[s]] - foreBind[s]), rag.at[rag.hand[s]] - fore[s].position, u, k); paw[s].localRotation = Quaternion.Slerp(live[names[paw[s].name]], Quaternion.identity, k); }
        }
        private void Aim(Transform b, Vector3 rests, Vector3 now, Quaternion with, float k) { if (now.sqrMagnitude > 1e-6f) Turn_(b, Quaternion.FromToRotation(rests, now) * with, k); }
        private void Turn_(Transform b, Quaternion q, float k) { b.rotation = q; if (k < 1) b.localRotation = Quaternion.Slerp(live[names[b.name]], b.localRotation, k); }

        private Vector3? ends;
        /// <summary>The host says it lies here now. It may still be in the air on this device.</summary>
        public void Land(Vector3 spot) { if (stage == Stage.Flying) ends = Rests(spot); else Settle(spot); }
        private void LateUpdate()
        {
            if (stage == Stage.Leaving) { bool all = heirs.Count > 1 || Time.time - left > 0.12f; foreach (TornPiece h in heirs) all &= !h || h.Ready; if (all || Time.time - left > 0.35f) Give(); return; }
            if (sliced) { sliced.Tick(); if (!sliced.Shown && sliced.Ready && (!veil || veil.stage != Stage.Leaving) && (Wait == null || Wait())) Reveal(); }
            if (Time.time < stopped && stage != Stage.Mending) { root.position = stoodAt + Random.insideUnitSphere * 0.014f; lighting.At(main.position + Vector3.up * 0.15f); return; }
            float dt = Time.deltaTime, t = Time.time - at; IWorldQuery w = PhysicsWorld.Instance; if (WaterVolume.Any && (tide -= dt) < 0) { tide = 0.25f; water = WaterVolume.HeightAt(rag.Middle); } switch (stage)
            {
                case Stage.Held:
                    if (!hand) { Settle(rag.Middle); break; } Vector3 g = hand.position + hand.rotation * palm; float k = 1 - Mathf.Exp(-t * 16); if (onBlade) { Vector3 a = hand.rotation * axis * 0.08f; pinned = Vector3.Lerp(pinned, g - a, k); rag.stakeAt = Vector3.Lerp(rag.at[rag.back], g + a, k); rag.Tick(w, dt, pin, pinned, null, water); break; }
                    if (rigid) { Vector3 near = heldAt * Mathf.Min(1, 0.13f / Mathf.Max(0.01f, heldAt.magnitude)); Quaternion q = hand.rotation * heldTurn; Vector3 o = g + hand.rotation * Vector3.Lerp(heldAt, near, k); rag.Carry(i => o + q * (rag.bind[i] - mainBind), dt); } else { pinned = Vector3.Lerp(pinned, g, k); rag.Tick(w, dt, pin, pinned, null, water); } break;
                case Stage.Flying:
                    float e = (Time.time - wayAt) * 60; int n = Mathf.FloorToInt(e); if (n >= way.Count - 1) { home = ends ?? way[way.Count - 1]; ends = null; stage = Stage.Lying; at = Time.time; way.Clear(); rag.Tick(w, dt, -1, default, home, water); break; } Vector3 to = Vector3.Lerp(way[Mathf.Max(0, n)], way[Mathf.Max(0, n) + 1], e - n); pinned = Vector3.Lerp(pinned, to, 1 - Mathf.Exp(-t * 30)); if (e > 8) Bounce(n); rag.Tick(w, dt, rag.core, pinned, null, water); break;
                case Stage.Lying:
                    if (!home.HasValue) { rag.Tick(w, dt, -1, default, null, water); break; } bool late = t >= 0.9f && Time.time >= swat + 0.9f; Vector3 h = home.Value, off = h - rag.Middle; off.y = 0; if (late && off.sqrMagnitude > 6 || !rag.Lie(w, dt, h, water, late)) Lay(h - Vector3.up * rag.size[rag.core], 0); break;
                case Stage.Mending:
                    float m = Mathf.Clamp01(t / 0.6f), f = m * m * (3 - 2 * m); Move(Vector3.Lerp(p0, p1, f) + Quaternion.Euler(0, m * 300 + (int)piece * 90, 0) * Vector3.forward * (0.22f * Mathf.Sin(m * Mathf.PI)) + Vector3.up * (0.25f * Mathf.Sin(m * Mathf.PI)), Quaternion.Euler(0, m * 240, 0) * q0); root.localScale = Vector3.one * Mathf.Max(0.02f, 1 - Mathf.Max(0, m - 0.55f) * 2.2f); if (m >= 1) { Give(); return; } break;
            }
            if (stage != Stage.Mending) { if (!rag.Asleep || limp < 1) Shape(dt); foreach (Ragdoll.Knock h in rag.knocks) Hit(h); Touched(dt); Trail(); }
            if (dt > 0) moving = Vector3.Lerp(moving, (main.position - lastAt) / dt, 0.3f); lastAt = main.position; lighting.At(main.position + Vector3.up * 0.15f); Gape(dt); Bleed(dt); Drips(dt);
        }
        // ---- a chest that was opened -------------------------------------------------------------------------------------------
        private const float Gapes = 118;
        /// <summary>Both halves fly open, swing past, and come to rest; after that they move with the body. The heart goes on for a little while.</summary>
        private void Gape(float dt)
        {
            if (flaps.Length < 2 || dt <= 0) return; dt = Mathf.Min(dt, 0.033f); Vector3 v = Quaternion.Inverse(root.rotation) * (moving - lastMove) / dt; lastMove = moving; for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1, pull = Mathf.Clamp(-v.z * 5 + v.x * s * 3, -500, 500), down = Vector3.Dot(flaps[i].rotation * Vector3.forward, Vector3.down) * 60; swingV[i] += ((Gapes - swing[i]) * 150 + pull * 6 + down) * dt; swingV[i] *= Mathf.Exp(-dt * (swing[i] > 80 ? 7 : 3)); swing[i] += swingV[i] * dt; if (swing[i] > 146) { swing[i] = 146; swingV[i] *= -0.3f; } else if (swing[i] < 30 && beats > 1) { swing[i] = 30; swingV[i] *= -0.3f; } flaps[i].localRotation = Quaternion.Euler(0, s * swing[i], 0);
            }
            if (!heart) return; float lives = 14 * Gore.Lasts, left = Mathf.Clamp01(1 - beats / lives); if (left <= 0) { heart.localScale = Vector3.one; return; } beats += dt; float phase = beats * 2.5f - beats * beats * (1.6f / (2 * lives)), u = Mathf.Repeat(phase, 1); float squeeze = Mathf.Exp(-Mathf.Pow((u - 0.15f) / 0.07f, 2)) + 0.6f * Mathf.Exp(-Mathf.Pow((u - 0.36f) / 0.08f, 2)); heart.localScale = new Vector3(1 + 0.10f * squeeze * left, 1 - 0.13f * squeeze * left, 1 + 0.10f * squeeze * left);
            if ((int)phase == thumps) return; thumps = (int)phase; if (stage != Stage.Mending && left > 0.1f) Sound.Play("heart_wet", heart.position, 0.55f * left * (Settings.Data.softScares ? 0.4f : 1), 0.95f + Random.value * 0.1f, 0.7f, 7);
        }
        private Vector3 lastMove;
        /// <summary>The middle follows a path instead of falling, so what it hits on the way is read from the bends in that path.</summary>
        private void Bounce(int n)
        {
            if (n < 1 || n + 1 >= way.Count || Time.time < quiet) return; Vector3 a = (way[n] - way[n - 1]) * 60, b = (way[n + 1] - way[n]) * 60, d = b - a; d.y += Weight.Pull / 60; if (d.sqrMagnitude < 5) return; Vector3 normal = d.normalized; Hit(new Ragdoll.Knock { point = rag.core, at = way[n] - normal * rag.size[rag.core], normal = normal, going = a, speed = Mathf.Max(0, -Vector3.Dot(a, normal)) });
        }
        /// <summary>It knocked against something: that is heard, and seen.</summary>
        private void Hit(Ragdoll.Knock h)
        {
            if (h.speed < 1.7f || Time.time < quiet) return; quiet = Time.time + (h.speed > 5 ? 0.16f : 0.1f); bool soft = Settings.Data.softScares; float hard = Mathf.Clamp01((h.speed - 1.5f) / 7); bool heavy = weight > 0.6f && (h.point == rag.core || h.point == rag.hips || h.point == rag.skull || rag.shoulder[0] == h.point || rag.shoulder[1] == h.point); PlayerRig me = PlayerRig.Instance;
            Sound.Play(heavy && hard > 0.35f ? "slam_body" : piece == Piece.Head ? "thud_hollow" : "flop" + Random.Range(0, 3), h.at, (soft ? 0.35f : 0.35f + 0.65f * hard) * (heavy ? 1 : 0.8f), 0.93f + Random.value * 0.14f, 1.4f, 14 + 22 * hard); if (me && (me.Head - h.at).sqrMagnitude < 9 * hard) me.Buzz((0.2f + weight * 0.6f) * hard, 0.05f); if (hard > 0.3f && Effects.Instance) Effects.Instance.Dust(h.at + h.normal * 0.02f, h.normal, 1 + weight * 4 * hard, Effects.DustOf(Footfall.Under(h.at + h.normal * 0.3f, h.at)));
            Blood b = Blood.Instance; if (!b || soft || clean && hard < 0.5f) return; float juice = clean ? 0.6f : 1; if (h.speed > 5 && !clean && Time.time - torn < 60 && Chunks.Instance) Chunks.Instance.Throw(h.at + h.normal * 0.06f, h.normal * 1.6f, 1.2f, 1.6f); if (hard > 0.12f) b.Splash(h.at + h.normal * 0.12f, (h.going.normalized * 0.7f - h.normal).normalized, Mathf.CeilToInt((1 + 5 * hard) * juice), 0.5f + 0.6f * hard); if (hard > 0.3f) foreach (Transform c in cuts) b.Burst(c.position, c.forward * (1.5f * Gore.Force) + h.normal * (1 + 2 * hard), 3 + (int)(9 * hard), 0.9f);
        }
        /// <summary>What is dragged over a floor leaves a line.</summary>
        private void Trail()
        {
            if (rag.Asleep || clean || cuts.Length == 0 || !Blood.Instance || Settings.Data.softScares || Time.time < smearAt) return; int low = 0; for (int i = 1; i < rag.Count; i++) if (rag.at[i].y - rag.size[i] < rag.at[low].y - rag.size[low]) low = i; Vector3 p = rag.at[low], d = p - smeared; if (d.sqrMagnitude < 0.05f) return; smearAt = Time.time + 0.05f; smeared = p; if (d.sqrMagnitude > 0.6f || !PhysicsWorld.Instance.Sweep(p, 0, Vector3.down * (rag.size[low] + 0.035f), 0, out _)) return; Blood.Instance.Smeared(p, d.normalized * Mathf.Min(3, d.magnitude / Mathf.Max(0.02f, Time.deltaTime)), Mathf.Lerp(0.9f, 0.35f, Mathf.Clamp01((Time.time - torn) / 40)));
        }
        /// <summary>A hand that hits it moves it.</summary>
        private void Touched(float dt)
        {
            if (stage != Stage.Lying || Time.time < swat) return; PlayerRig me = PlayerRig.Instance; if (!me || (me.Head - rag.Middle).sqrMagnitude > 9 || RoomState.Instance && RoomState.Instance.Me(out PlayerRow r) && r.status is Status.Dead or Status.Out) return;
            for (int h = 0; h < 2; h++) { Vector3 v = me.handVel[h]; if (v.sqrMagnitude < 1.2f || me.carrying[h]) continue; Vector3 p = me.hands[h], back = v * PlayerRig.Tick; int i = rag.Nearest(p, out float d); for (int k = 1; k < 4 && d > 0.055f * me.Size; k++) { p = me.hands[h] - back * (k / 3f); i = rag.Nearest(p, out d); } /* a fast hand is past it before the next picture */ if (d > 0.055f * me.Size || Vector3.Dot(v, rag.at[i] - p) < 0) continue; swat = Time.time + 0.18f; float hard = Mathf.Min(7 * me.Size, v.magnitude); rag.Push(i, v.normalized * (hard * (i == rag.core ? 0.45f : 0.8f)) + Vector3.up * 0.7f); if (Struck != null && Struck(v.normalized * (hard * (i == rag.core ? 0.95f : 0.65f)) + Vector3.up * 1.1f)) swat += 0.25f; me.Buzz(h, 0.3f + hard * 0.08f, 0.04f); Hit(new Ragdoll.Knock { point = i, at = me.hands[h], normal = -v.normalized, going = v, speed = 1.6f + hard * 0.5f }); return; }
        }
        // How far it is from the middle of a cut to its rim, and how thick the stream from it is, in metres.
        private float RimOf(int i) => rims != null && i < rims.Length ? rims[i] : Rim; private float BoreOf(int i) => rims != null ? Mathf.Lerp(0.018f, 0.031f, RimOf(i) / 0.1f) : Bore; private int RunsOf(int i) => rims != null ? RimOf(i) > 0.1f ? 3 : RimOf(i) > 0.05f ? 2 : 1 : Runs; private float WideOf(int i) => rims != null ? RimOf(i) * Mathf.Lerp(1.4f, 2.2f, RimOf(i) / 0.17f) : Wide;
        private float Rim => piece switch { Piece.Head or Piece.NoHead => 0.045f, Piece.Upper or Piece.Lower => 0.085f, Piece.Left or Piece.Right => 0.17f, Piece.Opened => 0.10f, Piece.Pierced => 0.012f, _ => 0.036f };
        private float Bore => piece switch { Piece.Head or Piece.NoHead => 0.028f, Piece.Upper or Piece.Lower => 0.031f, Piece.Left or Piece.Right or Piece.Opened => 0.030f, Piece.Pierced => 0.019f, _ => 0.024f };
        private int Runs => piece switch { Piece.Upper or Piece.Lower or Piece.Left or Piece.Right or Piece.Opened => 3, Piece.Head or Piece.NoHead => 2, _ => 1 };
        private bool Half => piece == Piece.Left || piece == Piece.Right;
        private float Wide => Half ? 0.36f : piece == Piece.Pierced ? 0.075f : Rim * 1.5f;
        /// <summary>
        /// What is open bleeds: it wells up over everything inside, runs to the lowest edge and pours from there, in beats that get slower and weaker,
        /// and soaks into the fur around it. After a while it only oozes.
        /// </summary>
        private void Bleed(float dt)
        {
            if (cuts.Length == 0) return; Meat(); Skin(); float t = Time.time - torn, lasts = Gore.Lasts; bool runs = Gore.Runs && !clean;
            float flowing = runs && stage != Stage.Mending ? Mathf.Max(Mathf.Exp(-t / (4.5f * lasts)), 0.22f * Mathf.Clamp01(1 - t / (50 * lasts))) : 0; beat += dt * Mathf.Lerp(0.8f, 2, flowing); float pulse = 0.5f + 0.5f * Mathf.Sin(beat * 6.2832f); pulse *= pulse;
            // Which way it runs over the cut: down, along the surface.
            Transform c0 = cuts[0]; Vector3 n = c0.forward, d = cuts.Length > 1 ? Vector3.down : Vector3.down - n * Vector3.Dot(Vector3.down, n); float steep = d.magnitude; d = steep > 0.08f ? d / steep : c0.up; down = Vector3.Slerp(down, d, 1 - Mathf.Exp(-dt * 9)).normalized; side = Vector3.Cross(n, down); side = side.sqrMagnitude > 1e-4f ? side.normalized : c0.right;
            flow = Mathf.Repeat(flow + dt * (0.02f + flowing * (0.22f + 0.55f * pulse)) * (0.3f + 0.7f * steep), 5); float film = !runs ? 0.26f : Mathf.Lerp(0.46f, 1, Mathf.Sqrt(flowing)) * Mathf.Min(1.08f, 0.55f + 0.45f * Gore.Blood); if (piece == Piece.Opened || sliced && sliced.Shape.opened) film *= 0.42f; else if (sliced) film *= 0.6f; /* thin enough to see what is what in there */ Vector3 o = cuts.Length > 1 ? main.position : c0.position;
            foreach (Material m in meat) { m.SetVector(BleedAt, new Vector4(o.x, o.y, o.z, film)); m.SetVector(BleedDown, new Vector4(down.x, down.y, down.z, flow)); m.SetVector(BleedSide, new Vector4(side.x, side.y, side.z, Gore.Insides ? 0 : 1)); }
            float cover = clean ? 0 : Mathf.Lerp(0.8f, 1.35f, Mathf.Clamp01(t / 5)) * Gore.Coat; if ((soakAt -= dt) <= 0 && !Mathf.Approximately(cover, coat)) { soakAt = 0.12f; coat = cover; foreach (Material m in skin) m.SetVector(GoreAt, soak * cover); }
            float reach = clean ? 0 : Mathf.Lerp(0.35f, 1, Mathf.Sqrt(Mathf.Clamp01(t / 7))) * Mathf.Min(1.15f, Gore.Coat); for (int i = 0; i < 2; i++) { bool has = i < cuts.Length; Vector3 p = has ? cuts[i].position : Vector3.zero, f = has ? cuts[i].forward : Vector3.up; foreach (Material m in skin) { m.SetVector(SoakAt[i], new Vector4(p.x, p.y, p.z, has ? reach : 0)); m.SetVector(SoakOut[i], new Vector4(f.x, f.y, f.z, WideOf(i))); } }

            Blood b = Blood.Instance; if (!b || flowing <= 0) return; if (rag.Middle.y < water - 0.05f) { if (flowing > 0.2f && Random.value < dt * 1.4f) b.Cloud(cuts[Random.Range(0, cuts.Length)].position, 0.3f); return; }
            bool push = pulse > 0.8f && !spurt; if (push) spurt = true; else if (pulse < 0.3f) spurt = false;
            for (int i = 0; i < cuts.Length && i < 3; i++)
            {
                int each = RunsOf(i) + (Gore.Level == GoreLevel.Savage ? 1 : 0); float Rim = RimOf(i), Bore = BoreOf(i);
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
    }
}
