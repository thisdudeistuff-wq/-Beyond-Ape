using Unity.Netcode;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The line in the Boning Room that still runs: it pulls its load along a little, stops with a clank, waits, and pulls again. What hangs there swings, and swings when you push past. Now and then one of them moves by itself.</summary>
    public sealed class HookLine : MonoBehaviour
    {
        public Transform[] load = new Transform[0]; public float halfX = 7, halfZ = 3, corner = 1.5f; private Vector2[] lean, push; private float[] soft; private int round = -1, jerk; private const float Every = 9, Runs = 4.2f, Step = 1.35f;
        private void Awake() { lean = new Vector2[load.Length]; push = new Vector2[load.Length]; soft = new float[load.Length]; }
        private float Length => 4 * (halfX + halfZ - 2 * corner) + 2 * Mathf.PI * corner;
        /// <summary>A place on the rail, d metres along it, and which way it runs there.</summary>
        private Vector3 On(float d, out float yaw)
        {
            float a = halfX - corner, b = halfZ - corner, q = Mathf.PI * corner / 2; d = Mathf.Repeat(d, Length);
            for (int k = 0; k < 4; k++)
            {
                float side = k % 2 == 0 ? 2 * a : 2 * b, turn = k * Mathf.PI / 2; Vector2 u = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)), v = new Vector2(-u.y, u.x), c = -v * (k % 2 == 0 ? b : a) + u * (k % 2 == 0 ? a : b);
                if (d < side) { yaw = turn; Vector2 p = c - u * (side - d) - v * corner; return new Vector3(p.x, 0, p.y); }
                d -= side; if (d < q) { float w = d / corner; yaw = turn + w; Vector2 p = c + u * (Mathf.Sin(w) * corner) - v * (Mathf.Cos(w) * corner); return new Vector3(p.x, 0, p.y); } d -= q;
            }
            yaw = 0; return Vector3.zero;
        }
        private void Update()
        {
            PlayerRig me = PlayerRig.Instance; if (!me || load.Length == 0 || (me.Head - transform.position).sqrMagnitude > 1100) return; NetworkManager n = NetworkManager.Singleton; float now = n && n.IsListening ? (float)(n.ServerTime.Time % 90000) : Time.time, dt = Mathf.Min(Time.deltaTime, 0.05f);
            int k = Mathf.FloorToInt(now / Every); float t = now - k * Every, f = Mathf.Clamp01(t / Runs), at = k * Step + Step * f * f * (3 - 2 * f); bool runs = t < Runs; if (k != round) { if (round >= 0) Sound.Play("ratchet", transform.position, 0.5f, 0.55f, 4, 26, 0.9f); round = k; jerk = 0; }
            if (!runs && jerk == 0) { jerk = 1; Sound.Play("clunk", transform.position, 0.6f, 0.7f, 4, 30, 1); }
            float drag = runs ? -0.05f * Mathf.Sin(f * Mathf.PI * 2) : 0.085f * Mathf.Exp(-(t - Runs) * 0.75f) * Mathf.Sin((t - Runs) * 3.1f); int restless = (k * 7 + 3) % (load.Length * 3); bool twitch = t > 6.4f && t < 7.1f && !Settings.Data.softScares; if (twitch && jerk == 1 && restless < load.Length) { jerk = 2; Sound.Play("strain", load[restless].position + Vector3.down * 1.6f, 0.45f, 0.8f, 1.5f, 14, 0.7f); }
            for (int i = 0; i < load.Length; i++)
            {
                Transform x = load[i]; Vector3 p = On(at + Length * i / load.Length, out float yaw); x.localPosition = p; Vector3 w = x.position + Vector3.down * 1.75f; Vector2 kick = Vector2.zero;
                for (int h = 0; h < 3; h++) { Vector3 q = (h < 2 ? me.hands[h] : me.Head + Vector3.down * 0.25f) - w; q.y = Mathf.Max(0, Mathf.Abs(q.y) - 0.85f); float r = q.magnitude; if (r < 0.42f) { Vector2 o = new Vector2(-q.x, -q.z); kick += o.normalized * ((0.42f - r) * 46); if (soft[i] <= 0) { soft[i] = 0.9f; Sound.Play("rope_creak", x.position, 0.5f, 0.8f + 0.1f * (i % 4), 1.2f, 14, 0.7f); } } }
                if (soft[i] > 0) soft[i] -= dt; if (twitch && i == restless) kick += new Vector2(Mathf.Sin(now * 31), Mathf.Cos(now * 27)) * 2.6f; push[i] += (kick - lean[i] * 5.6f - push[i] * 0.55f) * dt; lean[i] = Vector2.ClampMagnitude(lean[i] + push[i] * dt, 0.5f);
                Vector3 along = new Vector3(Mathf.Cos(yaw), 0, Mathf.Sin(yaw)) * drag + transform.InverseTransformDirection(new Vector3(lean[i].x, 0, lean[i].y)); x.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(-along.x, 1, -along.z)) * Quaternion.Euler(0, -yaw * Mathf.Rad2Deg + i * 67 + Mathf.Sin(now * 0.31f + i * 1.7f) * 24, 0);
            }
        }
    }
}
