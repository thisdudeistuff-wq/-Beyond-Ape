using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The cannon at the end of the range. Whoever is in the barrel when it goes off flies, and the host knows who that is.</summary>
    public sealed class CannonPart : MonoBehaviour
    {
        public static CannonPart Instance { get; private set; }
        [Tooltip("The barrel, pointing along its own forward axis. It kicks back when it fires.")] public Transform barrel; public Transform fuse, muzzle; public Light flash;
        private float lit = -99, fired = -99, bright; private Vector3 rest;
        /// <summary>The way out of the barrel.</summary>
        public Vector3 Way => barrel.forward;
        private void Awake() { Instance = this; rest = barrel.localPosition; bright = flash ? flash.intensity : 0; if (flash) flash.enabled = false; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>0: somebody lit it. 1: it goes off.</summary>
        public void Fire(Vector3 at, int n)
        {
            if (n == 0) { lit = Time.time; Sound.Play("fuse_buzz", fuse.position, 0.9f, 1.3f, 2, 24); return; } lit = -99; fired = Time.time; Sound.Play("cannon", muzzle.position, 1.2f, 1, 6, 110); Effects fx = Effects.Instance; if (fx) { fx.Smoke(muzzle.position + Way * 0.4f, 34, 2.2f); fx.Sparks(muzzle.position + Way * 0.2f, 26); for (int i = 0; i < 14; i++) fx.Ember(muzzle.position, Way * (3 + Random.value * 6) + Random.insideUnitSphere * 1.5f, new Color(3, 1.2f, 0.3f)); }
            PlayerRig rig = PlayerRig.Instance; if (!rig) return; float d = (rig.Head - at).magnitude; if (d < 20) rig.Buzz(1 - d / 24, 0.2f); if (d < 6 && !Settings.Data.softScares) rig.Jolt(Vector3.down * 0.5f);
        }
        private void Update()
        {
            float t = Time.time - lit; if (t < Game.FuseFor + 0.2f && Effects.Instance && Random.value < Time.deltaTime * 60) Effects.Instance.Sparks(fuse.position, 2);
            float k = Time.time - fired; barrel.localPosition = rest - transform.InverseTransformDirection(Way) * (k < 1.4f ? 0.42f * Mathf.Exp(-k * 3.2f) * Mathf.Clamp01(k * 30) : 0); if (!flash) return; bool on = k < 0.16f; flash.enabled = on; if (on) flash.intensity = bright * (1 - k / 0.16f);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => Instance = null;
    }
}
