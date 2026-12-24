using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>One of the hidden ducks. Squeeze it, and everybody hears it. Whether it has been found is up to the host.</summary>
    public sealed class GoldDuck : MonoBehaviour
    {
        [Tooltip("Its place among the hidden ducks.")] public int index; public HandSpot spot; public Transform shape; private float asked = -9; private int again; private bool shown = true; private float home;
        private void Awake() { spot.Touched = Squeeze; home = shape.localPosition.y; }
        private void Squeeze(int hand, float speed) { if (Time.time - asked < 1 || !shown) return; asked = Time.time; again = 3; PlayerRig.Instance.Buzz(hand, 0.8f, 0.08f); Proving.Ask(SandAct.Duck, index); }
        private void Update()
        {
            GameDirector g = Proving.Here; bool on = g && !g.Duck(index); if (on != shown) { shown = on; shape.gameObject.SetActive(on); spot.enabled = on; } if (!on) return;
            if (again > 0 && Time.time - asked > 0.35f) { again--; asked = Time.time; Proving.Ask(SandAct.Duck, index); } // the hand can be here before the host has heard of it
            shape.localPosition = new Vector3(0, home + Mathf.Abs(Mathf.Sin(Time.time * 2.1f + index)) * 0.03f, 0); PlayerRig p = PlayerRig.Instance; if (p && Effects.Instance && Random.value < Time.deltaTime * 1.5f && (p.Head - transform.position).sqrMagnitude < 64) Effects.Instance.Sparkle(transform.position + Vector3.up * 0.15f, new Color(1, 0.8f, 0.3f), 1);
        }
    }
}
