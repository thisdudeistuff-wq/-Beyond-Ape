using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The bell over the shaft. Hit it, and everybody knows who made it to the top.</summary>
    public sealed class ShaftBell : MonoBehaviour
    {
        public static ShaftBell Instance { get; private set; }
        public Transform swings; public HandSpot spot; private float rung = -9, asked = -9; private int again; private Vector3 axis = Vector3.right;
        private void Awake() { Instance = this; spot.Touched = Hit; }
        private void OnDestroy() { if (Instance == this) Instance = null; }
        private void Hit(int hand, float speed) { if (Time.time - asked < 0.5f) return; asked = Time.time; again = 2; PlayerRig.Instance.Buzz(hand, 1, 0.15f); Proving.Ask(SandAct.Bell); }
        public void Ring(string who, bool mine)
        {
            rung = Time.time; again = 0; axis = Quaternion.Euler(0, Random.value * 360, 0) * Vector3.right; Sound.Play("great_bell", transform.position, 1, 1, 6, 90, 0.9f); if (Effects.Instance) Effects.Instance.Sparkle(transform.position, new Color(1, 0.8f, 0.4f), 20); if (!mine) App.Say($"{who} rang the bell at the top");
        }
        private void Update() { if (again > 0 && Time.time - asked > 0.35f) { again--; asked = Time.time; Proving.Ask(SandAct.Bell); } float t = Time.time - rung; swings.localRotation = t < 7 ? Quaternion.AngleAxis(24 * Mathf.Exp(-t * 0.6f) * Mathf.Sin(t * 4.2f), axis) : Quaternion.identity; }
    }
}
