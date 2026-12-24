using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>Glowing lines that hang in the air: what somebody draws, the trail behind them, and the steps they make. There is a fixed number, and the oldest go first.</summary>
    public sealed class AirInk : MonoBehaviour
    {
        private const int Most = 40, Points = 48, Tail = 22; private const float Lasts = 30;
        private sealed class Stroke { public LineRenderer line; public int seat, n; public float born; public bool on; }
        private sealed class Wake { public LineRenderer line; public readonly Vector3[] at = new Vector3[Tail]; public float next; public bool on; }
        public static AirInk Instance { get; private set; }
        [Tooltip("Glowing material that shows the colour of each line.")] public Material glow; [Tooltip("What a step looks like to everybody else.")] public GameObject plate;
        private readonly List<Stroke> strokes = new List<Stroke>(); private readonly Dictionary<int, Stroke> open = new Dictionary<int, Stroke>(); private readonly Dictionary<int, Wake> wakes = new Dictionary<int, Wake>(); private readonly List<KeyValuePair<GameObject, float>> plates = new List<KeyValuePair<GameObject, float>>(); private readonly List<int> gone = new List<int>();

        private void Awake() { Instance = this; Commons.Drawn += Heard; Commons.Stepped += Stepped; }
        private void OnDestroy() { if (Instance == this) Instance = null; Commons.Drawn -= Heard; Commons.Stepped -= Stepped; }
        private static bool Mine(int seat) => NetPlayer.Mine && NetPlayer.Mine.Seat == seat;
        private void Heard(int seat, Vector3 a, Vector3 b, bool starts) { if (!Mine(seat)) Line(seat, a, b, starts); }
        private void Stepped(int seat, Vector3 at, Quaternion q) { if (Mine(seat)) return; GameObject g = Instantiate(plate, at, q); g.SetActive(true); plates.Add(new KeyValuePair<GameObject, float>(g, Time.time + 1.4f)); Sound.Play("step_made", at, 0.5f, 1, 1.2f, 14); }

        /// <summary>The colour somebody draws in: that of their fur, only brighter.</summary>
        private static Color Tone(int seat) { NetPlayer p = NetPlayer.BySeat(seat); Color c = p && p.ape ? Catalog.FurColor(p.ape.Look.fur) : Color.white; Color.RGBToHSV(c, out float h, out float s, out _); return Color.HSVToRGB(h, Mathf.Clamp(s * 1.3f, 0.25f, 0.85f), 1); }
        public static void Line(int seat, Vector3 a, Vector3 b, bool starts) { if (Instance) Instance.Add(seat, a, b, starts); }
        private void Add(int seat, Vector3 a, Vector3 b, bool starts)
        {
            if (starts || !open.TryGetValue(seat, out Stroke s) || !s.on || s.n >= Points) { s = Next(); s.seat = seat; s.n = 1; s.line.positionCount = 1; s.line.SetPosition(0, a); open[seat] = s; Color c = Tone(seat); s.line.startColor = s.line.endColor = c; if (starts) return; } s.born = Time.time; s.n++; s.line.positionCount = s.n; s.line.SetPosition(s.n - 1, b); s.line.enabled = true;
        }
        private Stroke Next()
        {
            Stroke s = null; foreach (Stroke o in strokes) if (!o.on) { s = o; break; } if (s == null && strokes.Count < Most) { s = new Stroke { line = Make("Stroke", 0.022f, 0.022f) }; strokes.Add(s); } if (s == null) { s = strokes[0]; foreach (Stroke o in strokes) if (o.born < s.born) s = o; } s.on = true; s.born = Time.time; s.line.enabled = false; return s;
        }
        private LineRenderer Make(string name, float a, float b) { var g = new GameObject(name); g.transform.SetParent(transform, false); LineRenderer l = g.AddComponent<LineRenderer>(); l.sharedMaterial = glow; l.startWidth = a; l.endWidth = b; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false; l.enabled = false; return l; }

        private void LateUpdate()
        {
            float t = Time.time; bool here = Mods.Place; foreach (Stroke s in strokes) { if (!s.on) continue; float left = Lasts - (t - s.born); if (left <= 0 || !here) { s.on = false; s.line.enabled = false; continue; } if (left < 2) { Color c = s.line.startColor; c.a = left / 2; s.line.startColor = s.line.endColor = c; } }
            for (int i = plates.Count - 1; i >= 0; i--) if (t > plates[i].Value) { Destroy(plates[i].Key); plates.RemoveAt(i); } foreach (Wake w in wakes.Values) w.on = false;
            if (here) foreach (NetPlayer p in NetPlayer.All) if ((p.Row.mods & 4) != 0 && p.Seen && !p.Big) Follow(p, t); gone.Clear(); foreach (KeyValuePair<int, Wake> w in wakes) if (!w.Value.on) { Destroy(w.Value.line.gameObject); gone.Add(w.Key); } foreach (int k in gone) wakes.Remove(k);
        }
        private void Follow(NetPlayer p, float t)
        {
            Vector3 at = p.body.chest.position + Vector3.down * 0.05f; if (!wakes.TryGetValue(p.Seat, out Wake w)) { w = new Wake { line = Make("Trail", 0.12f, 0.004f) }; for (int i = 0; i < Tail; i++) w.at[i] = at; w.line.positionCount = Tail; Color c = Tone(p.Seat); c.a = 0.75f; w.line.startColor = c; c.a = 0; w.line.endColor = c; w.line.enabled = true; wakes[p.Seat] = w; }
            w.on = true; if ((w.at[1] - at).sqrMagnitude > 25) for (int i = 0; i < Tail; i++) w.at[i] = at; if (t > w.next) { w.next = t + 0.05f; for (int i = Tail - 1; i > 0; i--) w.at[i] = w.at[i - 1]; } w.at[0] = at; w.line.SetPositions(w.at);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => Instance = null;
    }
}
