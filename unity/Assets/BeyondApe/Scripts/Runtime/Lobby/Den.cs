using UnityEngine;

namespace BeyondApe
{
    /// <summary>The Den: it notices when somebody comes in, and the mouth over the door breathes.</summary>
    public sealed class Den : MonoBehaviour
    {
        [Tooltip("The hinge of the door's lower jaw.")] public Transform jaw; public Light[] glow = new Light[0]; public Transform mouth; [Tooltip("The three monsters on the plinth, and the head and the eyes of each. The one this player has chosen stands there.")] public GameObject[] statues = new GameObject[3]; public Transform[] heads = new Transform[3]; public Renderer[] eyes = new Renderer[3]; [Tooltip("How far the watcher's head can follow somebody, in degrees.")] public float turn = 50; private int shown = -1; private Transform watcher; private Quaternion rest, stare; private float open, near, blink; private Loop breath; private bool inside; private float[] bright; private Vector3 home;
        private void Awake() { if (jaw) rest = jaw.localRotation; bright = new float[glow.Length]; for (int i = 0; i < glow.Length; i++) bright[i] = glow[i].intensity; }
        /// <summary>Put the monster this player has chosen on the plinth.</summary>
        private void Show(int k, bool quiet)
        {
            if (watcher) watcher.localRotation = stare; shown = k; for (int i = 0; i < statues.Length; i++) statues[i].SetActive(i == k); watcher = heads[k]; stare = watcher.localRotation; home = watcher.forward; blink = 1.5f; if (!quiet && Effects.Instance) Effects.Instance.Smoke(watcher.position + Vector3.down * 0.5f, 26, 1.6f);
        }
        private void OnEnable() => breath = Sound.Loop("den_breath", mouth.position, 0.5f, 2.5f, 16);
        private void OnDisable() { breath?.Stop(0.3f); breath = null; }
        private void Update()
        {
            PlayerRig p = PlayerRig.Instance; if (!p || !p.Placed) return; float d = (p.Head - mouth.position).magnitude, t = Time.time, dt = Time.deltaTime; near += ((d < 5 ? 1 : 0) - near) * Mathf.Min(1, dt * 1.6f); open = (0.5f + 0.5f * Mathf.Sin(t * 1.05f)) * 4 + near * 9; if (jaw) jaw.localRotation = rest * Quaternion.Euler(open, 0, 0);
            for (int i = 0; i < glow.Length; i++) glow[i].intensity = bright[i] * (0.8f + 0.2f * Mathf.Sin(t * 1.05f + i) - (Mathf.PerlinNoise(t * 7, i * 3.7f) > 0.74f ? 0.5f : 0)); Vector3 at = transform.InverseTransformPoint(p.Head); bool now = Mathf.Abs(at.x) < 6 && Mathf.Abs(at.z) < 4 && at.y > -0.5f && at.y < 5; if (now != inside) { inside = now; if (now) Sound.Play("den_enter", mouth.position, 0.8f, 1, 4, 30); }
            int mine = (int)Profile.Monster; if (mine != shown) Show(mine, shown < 0); Vector3 way = p.Head - watcher.position; Quaternion want = watcher.parent.rotation * stare; if (inside && Vector3.Angle(home, way) < turn * 1.6f) want = Quaternion.RotateTowards(want, Quaternion.LookRotation(way) * Quaternion.Inverse(Quaternion.LookRotation(home)) * want, turn); watcher.rotation = Quaternion.Slerp(watcher.rotation, want, Mathf.Min(1, dt * 0.9f)); if (eyes[shown]) { if ((blink -= dt) < 0) blink = 2 + Random.value * 5; eyes[shown].enabled = blink > 0.13f; }
        }
    }
}
