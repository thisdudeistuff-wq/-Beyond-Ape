using UnityEngine;

namespace BeyondApe
{
    /// <summary>Something hidden in the lobby that answers when you touch it. Finding one pays amber, once.</summary>
    public sealed class Secret : MonoBehaviour
    {
        [Tooltip("One of the ids in Catalog.Eggs.")] public string id; public string says = ""; public string sound = "ui_good"; public Color flash = new Color(1, 0.8f, 0.3f); [Tooltip("Disappears once found, and floats until then.")] public Transform floats; public HandSpot spot; private Vector3 home; private float cool;
        private void Awake() { spot.Touched = Find; if (floats) home = floats.position; }
        private void Find(int hand, float speed)
        {
            if (Time.time < cool) return; cool = Time.time + 1.2f; bool had = Profile.Data.eggs.Contains(id); if (floats && had) return; Sound.Play(sound, transform.position, 0.8f); PlayerRig.Instance.Buzz(hand, 0.5f, 0.04f); if (Effects.Instance) Effects.Instance.Sparkle(transform.position, flash, floats ? 30 : 12); if (says.Length > 0) App.Say(says); string won = Profile.Egg(id); if (won != null) App.Say(won, Core.Tone.Good);
        }
        private void Update() { if (!floats) return; bool on = !Profile.Data.eggs.Contains(id); if (floats.gameObject.activeSelf != on) floats.gameObject.SetActive(on); if (on) floats.SetPositionAndRotation(home + Vector3.up * (Mathf.Sin(Time.time + home.x) * 0.05f), Turn.Y(Time.time * 0.8f)); }
    }
}
