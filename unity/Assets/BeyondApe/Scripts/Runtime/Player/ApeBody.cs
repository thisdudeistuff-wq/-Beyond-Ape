using System;
using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    [Flags] public enum PoseFlags : ushort
    {
        None = 0, TouchL = 1, TouchR = 2, LatchL = 4, LatchR = 8, Torch = 16, Water = 32, Speaking = 64, Desk = 128,
        /// <summary>There is a pickaxe in this hand.</summary>
        ArmL = 256, ArmR = 512
    }

    /// <summary>A dressed, animated ape driven only by a head and two hands. Everything else is worked out here.</summary>
    [DefaultExecutionOrder(20)]
    public sealed class ApeBody : MonoBehaviour
    {
        [Header("Bones")]
        public Transform chest; public Transform belly, neck, head, jaw, eyeL, eyeR, lidL, lidR;
        [Tooltip("Upper arm, forearm, hand; left then right.")] public Transform[] arms = new Transform[6];
        [Tooltip("Index, middle, ring, pinky, thumb; two joints each; left then right.")] public Transform[] fingers = new Transform[20];
        [Header("Looks")]
        [Tooltip("How much bigger than an ape this one was modelled.")] public float size = 1;
        [Tooltip("The monster a player turns into. It wears no hats, and its fur is a dark memory of the player's own.")] public bool beast;
        public Renderer[] fur = new Renderer[0]; public Renderer[] headParts = new Renderer[0];
        [Tooltip("Eyes, and whatever else burns by itself.")] public Renderer[] burning = new Renderer[0];
        public ProbeLit lighting; public Renderer lens; public Transform lamp, watch; public Light beam; public LODGroup lods; public Transform[] contactShadows = new Transform[0];

        // ---- inputs, set before LateUpdate
        [NonSerialized] public Vector3 headPos, velocity; [NonSerialized] public Quaternion headRot = Quaternion.identity;
        [NonSerialized] public readonly Vector3[] hands = new Vector3[2]; [NonSerialized] public readonly Quaternion[] handRots = { Quaternion.identity, Quaternion.identity };
        [NonSerialized] public readonly float[] curl = new float[4];
        [NonSerialized] public PoseFlags flags; [NonSerialized] public float voice; /// <summary>What the mouth is doing while they speak, if anybody has worked that out.</summary>
        [NonSerialized] public MouthShape lips; [NonSerialized] public Vector3 aim = Vector3.forward; [NonSerialized] public Vector3? lookAt;
        [NonSerialized] public bool own, watchOn, beamAllowed = true;
        /// <summary>The colour of the fur in plain light.</summary>
        public Color Tone { get; private set; } = new Color(0.12f, 0.08f, 0.06f);
        /// <summary>How far the mouth hangs open by itself, how much it shakes, and how limp it is.</summary>
        [NonSerialized] public float snarl, tremble, limp;
        /// <summary>How hot this one burns inside, from 0 to 1.</summary>
        [NonSerialized] public float heat;
        // ---- what a monster's hands do to it. Set again every frame by whoever has hold of it; it all lets go by itself.
        /// <summary>How much the body hangs from somebody's hands instead of from its own head, and which way round.</summary>
        [NonSerialized] public float hang; [NonSerialized] public Quaternion hung = Quaternion.identity;
        /// <summary>The head being pulled away from the neck, the hips from the ribs, and the chest from its middle. In metres.</summary>
        [NonSerialized] public Vector3 headPull, waistPull; [NonSerialized] public float wide;
        /// <summary>Blood on this body, from 0 to 1: hands and forearms, around the mouth, on the chest, everywhere.</summary>
        [NonSerialized] public Vector4 gore;
        /// <summary>How much of it is still wet on each hand. It comes off a little with every print.</summary>
        [NonSerialized] public readonly float[] ink = new float[2];
        public Look Look { get; private set; }
        public bool InWater => (flags & PoseFlags.Water) != 0 || WaterVolume.Any && WaterVolume.HeightAt(chest.position) > chest.position.y;
        public Vector3 Mouth => headPos + headRot * new Vector3(0, -0.05f, 0.12f);

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor"), GoreAt = Shader.PropertyToID("_GoreAt");
        private Vector4 shownGore; private float coat; private Dictionary<string, Transform> named; private Vector3 bellyAt;
        private struct Grip { public Vector3 f, t, p, curl, thumb; }
        private readonly Grip[] bind = new Grip[2]; private readonly Limb[] limb = new Limb[2];
        private readonly Dictionary<string, GameObject> worn = new Dictionary<string, GameObject>();
        private Vector3 neckAt, chestAt, headAt, jawAt, lean, leanV, lastVel, gaze; private float bodyYaw, sway, swayV, blinkAt, blink, jawOpen, gazeAt, clock; private bool fresh = true, shown = true;

        private void Awake()
        {
            clock = UnityEngine.Random.value * 10; blinkAt = 1 + UnityEngine.Random.value * 3;
            Vector3 At(Transform t) => transform.InverseTransformPoint(t.position);
            neckAt = At(neck); chestAt = At(chest); headAt = At(head); bellyAt = belly.localPosition; jawAt = jaw.localPosition;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 1 ? 1 : -1; var g = new Grip { f = new Vector3(s * 0.7071f, -0.7071f, 0), t = Vector3.forward, p = new Vector3(-s * 0.7071f, -0.7071f, 0) };
                g.curl = Vector3.Cross(g.f, g.p).normalized; g.thumb = (Vector3.Cross(g.t, g.p) - g.f * 0.2f).normalized; bind[i] = g;
                limb[i] = new Limb(arms[i * 3], arms[i * 3 + 1], arms[i * 3 + 2], (-g.p + new Vector3(0, 0, -0.6f)).normalized);
            }
        }

        /// <summary>One of its bones, by name.</summary>
        public Transform Bone(string n) { if (named == null) { named = new Dictionary<string, Transform>(); foreach (Transform t in chest.GetComponentsInChildren<Transform>(true)) if (!named.ContainsKey(t.name)) named[t.name] = t; } return named.TryGetValue(n, out Transform b) ? b : null; }
        /// <summary>Where the eyes have to be for the chest to be at a place, turned a certain way.</summary>
        public Vector3 HeadFor(Vector3 chestPos, Quaternion chestQ, Quaternion skull) => chestPos - chestQ * (chestAt - neckAt) - Quaternion.Slerp(skull, chestQ, 0.55f) * neckAt;
        /// <summary>A point of the resting model, when the chest is somewhere. Not for arms, which go their own way.</summary>
        public Vector3 Point(Vector3 model, Vector3 chestPos, Quaternion chestQ) => chestPos + chestQ * (model - chestAt);
        /// <summary>The other way round: which point of the resting model is there now.</summary>
        public Vector3 Model(Vector3 at) => chestAt + Quaternion.Inverse(chest.rotation) * (at - chest.position);
        /// <summary>Forget how the body was moving, after a teleport.</summary>
        public void Snap() => fresh = true;
        public bool Shown { get => shown; set { if (shown == value) return; shown = value; foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.enabled = value; } }

        /// <summary>The player's own head is drawn in mirrors and shadows, but not around their eyes.</summary>
        public void MakeOwn() { own = true; foreach (Renderer r in headParts) r.gameObject.layer = Layers.OwnHead; }

        // ---- open cuts, from a blade ---------------------------------------------------------------------------------
        [Tooltip("Points spread over the skin: where, seen from a bone, and which bone.")] public Vector4[] skinAt = new Vector4[0]; [Tooltip("Which way the skin faces there.")] public Vector3[] skinOut = new Vector3[0]; public Transform[] skinBones = new Transform[0];
        private const int Cuts = 4; private const float Closes = 45; private readonly GameObject[] gash = new GameObject[Cuts]; private readonly float[] gashAt = new float[Cuts], gashBig = new float[Cuts], gashDrip = new float[Cuts], gashLong = new float[Cuts]; private int gashNext;
        /// <summary>The blade went over this place: it stays open for a while, bleeds, and closes.</summary>
        /// <param name="facing">Roughly which way the skin has to face there.</param><param name="along">Which way the blade was going.</param><param name="stretch">How much longer than usual it is that way.</param>
        public void Gash(Vector3 at, Vector3 facing, Vector3 along, float big, float stretch = 1)
        {
            if (!shown || skinAt.Length == 0 || Gore.Blood < 0.05f) return; int best = -1; float bd = 0.12f; Vector3 p = at, n = facing; for (int i = 0; i < skinAt.Length; i++) { Transform b = skinBones[(int)skinAt[i].w]; Vector3 q = b.TransformPoint(skinAt[i]), o = b.rotation * skinOut[i]; float d = (q - at).sqrMagnitude + 0.012f * (1 - Vector3.Dot(o, facing.normalized)); if (d < bd) { bd = d; best = i; p = q; n = o; } } if (best < 0) return;
            int k = gashNext; gashNext = (k + 1) % Cuts; if (!gash[k]) { GameObject g = Library.Active.Prop("gash"); if (!g) return; gash[k] = Instantiate(g); foreach (Renderer r in gash[k].GetComponentsInChildren<Renderer>()) lighting.Take(r); }
            Vector3 up = along - n * Vector3.Dot(along, n); if (up.sqrMagnitude < 1e-3f) up = Vector3.Cross(n, chest.right); Transform t = gash[k].transform; t.SetParent(skinBones[(int)skinAt[best].w], true); t.SetPositionAndRotation(p, Quaternion.LookRotation(n, up)); gashBig[k] = big; gashLong[k] = stretch; t.localScale = new Vector3(big, big * stretch, big); gashAt[k] = Time.time; gashDrip[k] = 0; gash[k].SetActive(true);
        }
        /// <summary>Straight through the chest: one hole where it went in, and one where it came out.</summary>
        public void Run(Vector3 forward) { Vector3 P(float z) => Point(new Vector3(0, -0.24f, z), chest.position, chest.rotation); Vector3 up = chest.rotation * Vector3.up; Gash(P(0.06f), forward, up, 1); Gash(P(-0.20f), -forward, up, 0.9f); }
        private void Bleeding(float dt)
        {
            for (int i = 0; i < Cuts; i++)
            {
                if (!gash[i] || !gash[i].activeSelf) continue; float t = Time.time - gashAt[i]; if (!shown || t > Closes) { gash[i].SetActive(false); continue; } if (t > Closes - 4) { float left = gashBig[i] * (Closes - t) / 4; gash[i].transform.localScale = new Vector3(left, left * gashLong[i], left); } if (t > 7 || Settings.Data.softScares || !Blood.Instance || (gashDrip[i] -= dt) > 0) continue;
                gashDrip[i] = Mathf.Lerp(0.05f, 0.5f, t / 7); Transform g = gash[i].transform; Blood.Instance.Drop(g.position + g.forward * 0.01f - g.up * (0.02f * gashBig[i]), g.forward * (0.55f * (1 - t / 7)) + UnityEngine.Random.insideUnitSphere * 0.12f, 0.010f + 0.006f * (1 - t / 7));
            }
        }
        /// <summary>Whatever is open on it now, for the body that takes its place.</summary>
        public IEnumerable<Transform> Open { get { foreach (GameObject g in gash) if (g && g.activeSelf) yield return g.transform; } }

        private bool laden;
        /// <summary>The ore backpack is on: whatever else they wear on their back stays off until they leave the mine.</summary>
        public bool Laden { get => laden; set { if (laden == value) return; laden = value; Backs(); } }
        private void Backs() { foreach (KeyValuePair<string, GameObject> w in worn) if (w.Value && Catalog.Find(w.Key)?.slot == Slot.Back) w.Value.SetActive(!laden); }

        public void Dress(Look l)
        {
            Look = l; Color raw = Catalog.FurColor(l.fur); if (beast) { float g = raw.r * 0.3f + raw.g * 0.6f + raw.b * 0.1f; raw = Color.Lerp(new Color(g, g, g), raw, 0.55f) * 0.42f + new Color(0.035f, 0.03f, 0.03f); } Tone = raw; Color c = (raw * 1.35f).gamma; c.a = 1; // materials take colours the way a colour picker shows them
            foreach (Renderer r in fur) foreach (Material m in r.sharedMaterials) m.SetColor(BaseColor, c);
            if (beast) return;
            var keep = new HashSet<string>(); for (int i = 0; i < 4; i++) keep.Add(l[(Slot)i]);
            foreach (string k in new List<string>(worn.Keys)) if (!keep.Contains(k)) { Destroy(worn[k]); worn.Remove(k); }
            foreach (string id in keep)
            {
                Cosmetic item = Catalog.Find(id); GameObject prefab = item == null ? null : Library.Active.Wear(id); if (!prefab || worn.ContainsKey(id)) continue;
                bool onHead = item.slot == Slot.Hat || item.slot == Slot.Face; Transform bone = onHead ? head : chest; GameObject g = Instantiate(prefab, bone, false); g.transform.localPosition = -(onHead ? headAt : chestAt); g.name = item.name; worn[id] = g;
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) { lighting.Take(r); if (own && onHead) r.gameObject.layer = Layers.OwnHead; r.enabled = shown; }
            }
            Backs();
        }

        /// <summary>Fingers, face and the shadows underneath move every how many frames, and which of those frames is this one's.</summary>
        [NonSerialized] public int every = 1, who; private float owed;
        /// <summary>Is any part of it in anybody's view on this device, a mirror's included?</summary>
        public bool Watched { get { foreach (Renderer r in fur) if (r && r.isVisible) return true; return false; } }
        private void LateUpdate()
        {
            float dt = Time.deltaTime; clock += dt; owed += dt; bool fine = own || fresh || Turns.Mine(Time.frameCount, who, every); Recoil(Mathf.Min(dt, 0.04f)); Torso(dt); for (int i = 0; i < 2; i++) Arm(i, fine); if (fine) Face(owed);
            lighting.At(new Vector3(chest.position.x, headPos.y - 0.1f, chest.position.z)); Lamp(); Watch(); if (fine) { Shadows(); owed = 0; } Stained(dt); Bleeding(dt); Burn(); hang = Mathf.MoveTowards(hang, 0, dt * 6); float ease = Turn.Ease(dt, 18); headPull = Vector3.Lerp(headPull, Vector3.zero, ease); waistPull = Vector3.Lerp(waistPull, Vector3.zero, ease); wide = Mathf.Lerp(wide, 0, ease);
        }

        // ---- burning
        private float shownHeat; private readonly List<Color> embers = new List<Color>();
        private void Burn() { if (Mathf.Abs(heat - shownHeat) < 0.004f) return; shownHeat = heat; int n = 0; foreach (Renderer r in burning) foreach (Material m in r.sharedMaterials) { if (embers.Count <= n) embers.Add(m.GetColor(Emission)); m.SetColor(Emission, embers[n++] * (1 + heat * 2.2f)); } }
        private void OnDisable() { heat = 0; Burn(); hitHead = hitChest = hitHip = hitArm[0] = hitArm[1] = Vector3.zero; }

        // ---- being hit: each part gives way by itself, swings back a little too far, and settles
        private Vector3 hitHead, hitChest, hitHip, goHead, goChest, goHip; private readonly Vector3[] hitArm = new Vector3[2], goArm = new Vector3[2];
        /// <summary>Something hit this part of the body, going that way. A length of 1 is a hard blow.</summary>
        public void Flinch(Region r, Vector3 way)
        {
            way *= 11; switch (r) { case Region.Head: goHead += way; goChest += way * 0.35f; break; case Region.LeftArm: goArm[0] += way; goChest += way * 0.3f; break; case Region.RightArm: goArm[1] += way; goChest += way * 0.3f; break; case Region.LeftLeg: case Region.RightLeg: goHip += way; goChest -= way * 0.25f; break; default: goChest += way; goHead -= way * 0.4f; goHip += way * 0.3f; break; }
        }
        private static void Spring(ref Vector3 x, ref Vector3 v, float dt) { v += (x * -190 - v * 15) * dt; x = Vector3.ClampMagnitude(x + v * dt, 1.2f); }
        private void Recoil(float dt) { Spring(ref hitHead, ref goHead, dt); Spring(ref hitChest, ref goChest, dt); Spring(ref hitHip, ref goHip, dt); for (int i = 0; i < 2; i++) Spring(ref hitArm[i], ref goArm[i], dt); }
        /// <summary>Tipped over in the direction it was pushed.</summary>
        private static Quaternion Tip(Vector3 way, float much) { way.y = 0; float m = way.magnitude; return m < 1e-3f ? Quaternion.identity : Quaternion.AngleAxis(m * much * Mathf.Rad2Deg, new Vector3(way.z, 0, -way.x) / m); }

        /// <summary>Blood dries slowly, and washes off quickly.</summary>
        private void Stained(float dt)
        {
            if (gore != Vector4.zero) gore = Vector4.MoveTowards(gore, Vector4.zero, dt * (InWater ? 0.6f : 0.009f)); if (Mathf.Approximately(coat, Gore.Coat) && (gore - shownGore).sqrMagnitude < 0.0002f && !(gore == Vector4.zero && shownGore != Vector4.zero)) return;
            shownGore = gore; coat = Gore.Coat; Vector4 g = gore * coat; foreach (Renderer r in fur) foreach (Material m in r.sharedMaterials) m.SetVector(GoreAt, g);
        }

        private void Torso(float dt)
        {
            // The torso follows the head, turning towards wherever the hands are working.
            Vector3 f = headRot * Vector3.forward, u = headRot * Vector3.up; float yaw = Mathf.Abs(f.y) < 0.85f ? Mathf.Atan2(f.x, f.z) : Mathf.Atan2(-u.x * Mathf.Sign(f.y), -u.z * Mathf.Sign(f.y));
            Vector3 across = hands[1] - hands[0]; across.y = 0; if (across.sqrMagnitude > 0.02f) { float d = Angle.Wrap(Mathf.Atan2(-across.z, across.x) - yaw); if (Mathf.Abs(d) < 1.6f) yaw += Mathf.Clamp(d, -0.75f, 0.75f) * 0.45f; }
            if (fresh) { bodyYaw = yaw; lean = leanV = Vector3.zero; lastVel = velocity; fresh = false; }
            bodyYaw += Angle.Wrap(yaw - bodyYaw) * Turn.Ease(dt, 9); float over = Angle.Wrap(yaw - bodyYaw); if (Mathf.Abs(over) > 1.1f) bodyYaw += over - Mathf.Sign(over) * 1.1f;
            // Swinging mass: the body lags behind sudden changes of speed.
            if (dt > 0)
            {
                Vector3 acc = Vector3.ClampMagnitude((velocity - lastVel) / dt, 40); lastVel = velocity; Vector3 want = acc * -0.010f + velocity * -0.045f; want.y = 0; want = Vector3.ClampMagnitude(want, 0.55f);
                leanV = (leanV + (want - lean) * (90 * dt)) * Mathf.Exp(-9 * dt); lean = Vector3.ClampMagnitude(lean + leanV * dt, 0.7f);
            }
            // Seen through your own eyes the body may trail behind but never swing up in front of the view.
            if (own) { Vector3 fw = Angle.Forward(bodyYaw); float ahead = Vector3.Dot(lean, fw); if (ahead > 0.06f) lean += fw * (0.06f - ahead); }
            Quaternion tilt = lean.sqrMagnitude > 1e-9f ? Quaternion.AngleAxis(-lean.magnitude * Mathf.Rad2Deg, new Vector3(lean.z, 0, -lean.x)) : Quaternion.identity;
            Quaternion chestQ = tilt * Quaternion.Euler(0, bodyYaw * Mathf.Rad2Deg, 0) * Turn.X(-0.16f + Mathf.Min(0, Mathf.Asin(Mathf.Clamp(f.y, -1, 1))) * 0.22f + Mathf.Sin(clock * 1.7f) * 0.012f); chestQ = Tip(hitChest, 0.55f) * chestQ; if (hang > 0) chestQ = Quaternion.Slerp(chestQ, hung, hang); if (!own) headRot = Tip(hitHead, 0.9f) * headRot; float breath = 1 + Mathf.Sin(clock * 1.7f) * 0.012f; chest.localScale = new Vector3(breath * (1 + wide), 1, breath);
            // Hang the chest from the base of the skull.
            if (tremble > 0) headRot *= Quaternion.Euler(Mathf.Sin(clock * 47) * 5 * tremble, Mathf.Sin(clock * 39) * 6 * tremble, Mathf.Sin(clock * 53) * 8 * tremble);
            Vector3 neckPos = headPos + Quaternion.Slerp(headRot, chestQ, 0.55f) * neckAt; chest.SetPositionAndRotation(neckPos + chestQ * (chestAt - neckAt), chestQ);
            neck.rotation = Quaternion.Slerp(chestQ, headRot, 0.5f); head.SetPositionAndRotation(headPos + headRot * headAt + headPull, headRot);
            // No legs: the round end of the body trails behind and swings back.
            float trail = Mathf.Clamp((Quaternion.Inverse(chestQ) * velocity).z * 0.16f + Mathf.Max(0, -velocity.y) * 0.08f, -0.9f, 1.1f); swayV = (swayV + (trail - sway) * 60 * dt) * Mathf.Exp(-7 * dt); sway += swayV * dt; belly.localRotation = Quaternion.Inverse(chestQ) * Tip(hitHip * -1, 0.9f) * chestQ * Turn.X(sway * 0.26f); belly.localPosition = bellyAt + Quaternion.Inverse(chestQ) * waistPull;
        }

        private void Arm(int i, bool fine)
        {
            float s = i == 1 ? 1 : -1; Grip b = bind[i]; Vector3 f = handRots[i] * Vector3.forward, th = handRots[i] * Vector3.up;
            Vector3 pole = chest.rotation * new Vector3(s * 0.75f, -0.25f, -0.65f) - th * 0.25f - f * 0.15f; limb[i].Reach(hands[i] + hitArm[i] * 0.22f - f * (0.05f * size), pole); arms[i * 3 + 2].rotation = Limb.Between(b.f, b.t, f, th); if (!fine) return;
            bool touch = (flags & (i == 1 ? PoseFlags.TouchR : PoseFlags.TouchL)) != 0, latch = (flags & (i == 1 ? PoseFlags.LatchR : PoseFlags.LatchL)) != 0;
            float ci = latch ? 0.75f : touch ? Mathf.Min(0.06f, curl[i * 2]) : curl[i * 2], cr = latch ? 0.85f : touch ? Mathf.Min(0.06f, curl[i * 2 + 1]) : curl[i * 2 + 1];
            for (int j = 0; j < 4; j++)
            {
                float c = (j == 0 ? ci : cr) + (touch ? 0 : 0.10f + j * 0.03f), spread = (1.5f - j) * (touch ? 0.12f : 0.04f) * (1 - c); int o = i * 10 + j * 2;
                fingers[o].localRotation = Turn.Axis(b.curl, c * 1.25f) * Turn.Axis(b.p, spread * (i == 1 ? -1 : 1)); fingers[o + 1].localRotation = Turn.Axis(b.curl, c * 1.45f);
            }
            fingers[i * 10 + 8].localRotation = Turn.Axis(b.thumb, cr * 0.6f); fingers[i * 10 + 9].localRotation = Turn.Axis(b.thumb, cr * 0.7f);
        }

        private void Face(float dt)
        {
            float say = lips != null ? lips.Open : Mathf.Min(1, voice * 2.4f), round = lips != null ? lips.Wide * Mathf.Clamp01(say * 3) : 0; jawOpen += (Mathf.Max(snarl, say) - jawOpen) * Turn.Ease(dt, lips != null ? 40 : 24); jaw.localRotation = Turn.X(-jawOpen * (beast ? 0.62f : 0.40f)) * Turn.Z(say * 0.035f * Mathf.Sin(clock * 5.3f));
            jaw.localScale = new Vector3(1 + 0.10f * round, 1, 1 - 0.05f * round); jaw.localPosition = jawAt + Vector3.forward * (0.006f * size * Mathf.Max(0, -round)); if (lips != null && lips.Beat > 0.02f) head.localRotation *= Turn.X(lips.Beat * 0.05f) * Turn.Z(lips.Beat * 0.03f * Mathf.Sin(clock * 1.7f)); // it nods a little with what it says
            if ((blinkAt -= dt) < 0) { blink = 1; blinkAt = 1.6f + UnityEngine.Random.value * 4.5f; }
            blink = Mathf.Max(0, blink - dt * 6.5f); lidL.localRotation = lidR.localRotation = Turn.X(-(Mathf.Sin(Mathf.Min(1, blink) * Mathf.PI) * 1.35f + 0.04f));
            if ((gazeAt -= dt) < 0)
            {
                gazeAt = 0.4f + UnityEngine.Random.value * 1.8f;
                if (lookAt.HasValue) { Vector3 d = (Quaternion.Inverse(headRot) * (lookAt.Value - headPos)).normalized; gaze = d.z > 0.4f ? new Vector3(-Mathf.Asin(Mathf.Clamp(d.y, -0.4f, 0.4f)), Mathf.Clamp(Mathf.Atan2(d.x, d.z), -0.5f, 0.5f), 0) : Vector3.zero; }
                else gaze = new Vector3((UnityEngine.Random.value - 0.5f) * 0.25f, (UnityEngine.Random.value - 0.5f) * 0.6f, 0);
            }
            Quaternion q = Quaternion.Euler(gaze * Mathf.Rad2Deg); eyeL.localRotation = Quaternion.Slerp(eyeL.localRotation, q, Turn.Ease(dt, 26)); eyeR.localRotation = Quaternion.Slerp(eyeR.localRotation, q, Turn.Ease(dt, 26));
        }

        private Material[] glass; private bool glows;
        /// <summary>A lamp clipped to the chest strap keeps both hands free for climbing.</summary>
        private void Lamp()
        {
            bool on = (flags & PoseFlags.Torch) != 0 && shown; if (lens && (glass == null || on != glows)) { glows = on; glass ??= lens.sharedMaterials; foreach (Material m in glass) if (m) m.SetColor(Emission, on ? new Color(6, 5.4f, 4.2f) : Color.black); }
            if (!beam) return; bool lit = on && beamAllowed; if (beam.enabled != lit) beam.enabled = lit; if (own) Level.Torch(lit, lamp.position, aim); if (!lit) return; LightShadows cast = Quality.Shadows > (own ? 0 : 1) ? LightShadows.Hard : LightShadows.None; if (beam.shadows != cast) beam.shadows = cast;
            beam.transform.SetPositionAndRotation(lamp.position + aim * 0.05f, Quaternion.LookRotation(aim)); beam.intensity = 4.4f * (1 + Mathf.Sin(Time.time * 41) * 0.012f);
        }

        private void Shadows()
        {
            for (int i = 0; i < contactShadows.Length; i++)
            {
                Vector3 p = i == 0 ? headPos : hands[i - 1]; float max = (i == 0 ? 1.7f : 0.5f) * size, r = (i == 0 ? 0.24f : 0.075f) * size; Transform t = contactShadows[i];
                SweepHit h = default; bool on = shown && PhysicsWorld.Instance.Sweep(p, 0, Vector3.down * max, 0, out h) && h.normal.y > 0.7f; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) continue;
                float k = Mathf.Max(0, 1 - h.distance / max); t.SetPositionAndRotation(h.point + h.normal * 0.006f, Quaternion.FromToRotation(Vector3.up, h.normal)); t.localScale = Vector3.one * (r * 2 * (1 + h.distance * 0.5f) * (0.35f + 0.65f * k));
            }
        }

        /// <summary>Strap the mission watch to the left forearm, face on the back of the wrist.</summary>
        private void Watch()
        {
            if (!watch) return; bool on = watchOn && shown; if (watch.gameObject.activeSelf != on) watch.gameObject.SetActive(on); if (!on) return;
            Vector3 e = arms[1].position, c = arms[2].position, x = (c - e).normalized, z = handRots[0] * Vector3.left; z = (z - x * Vector3.Dot(x, z)).normalized; watch.SetPositionAndRotation(c - x * 0.072f + z * 0.0605f, Quaternion.LookRotation(-z, Vector3.Cross(-z, x)));
        }
    }
}
