using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The rings of the climb. The host decides who went through what and when; here the next one is lit for whoever is on their way.</summary>
    public sealed class ClimbCourse : MonoBehaviour
    {
        public static ClimbCourse Instance { get; private set; }
        public Transform[] rings = new Transform[0]; public Renderer[] glows = new Renderer[0];
        /// <summary>The ring this player has to reach next, or 0 when they are not climbing.</summary>
        public int Next { get; private set; }
        /// <summary>How long they have been at it.</summary>
        public float Since => Next > 0 ? Time.time - began : 0;
        /// <summary>This player's best on this device, in hundredths of a second. 0 is none. It is only ever shown to them.</summary>
        public static int Best => PlayerPrefs.GetInt(Kept, 0);
        private const string Kept = "BeyondApe.Climb"; private float began; private float[] hit; private MaterialPropertyBlock block; private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly Color Idle = new Color(0.10f, 0.55f, 0.65f), Now = new Color(3.2f, 1.7f, 0.25f), Done = new Color(0.15f, 1.5f, 0.35f);

        private void Awake() { Instance = this; block = new MaterialPropertyBlock(); hit = new float[rings.Length]; for (int i = 0; i < hit.Length; i++) hit[i] = -9; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Somebody went through a ring. n is which, or -1 when they took too long.</summary>
        public void Through(int n, Vector3 at, bool mine)
        {
            if (n >= 0 && n < hit.Length) hit[n] = Time.time; if (n >= 0) Sound.Play("ring", at, mine ? 0.9f : 0.35f, Mathf.Pow(1.0595f, n * 2), 2, 24); if (!mine) return;
            if (n < 0) { Next = 0; App.Say("Out of time. Touch the first ring to start again."); return; } if (n == 0) { began = Time.time; if (Next == 0) App.Say("Reach every ring. The clock is running!", Tone.Good); } else App.Cheer($"{n + 1} of {rings.Length}   {Clock(Mathf.RoundToInt(Since * 100))}", at + Vector3.up * 0.4f, Tone.Good); Next = n + 1;
        }
        /// <summary>Somebody is at the top. time is in hundredths of a second.</summary>
        public void Finish(int time, Vector3 at, bool mine, bool first, string who)
        {
            Sound.Play("lap", at, mine ? 1 : 0.5f, 1, 3, 40); if (Effects.Instance) Effects.Instance.Sparkle(at, new Color(1, 0.75f, 0.25f), 40); if (!mine) { App.Say($"{who} climbed it in {Clock(time)}"); return; }
            Next = 0; int old = Best; bool best = old == 0 || time < old; if (best) { PlayerPrefs.SetInt(Kept, time); PlayerPrefs.Save(); } App.Title(Clock(time), best ? "Your best climb so far. Ring the bell!" : $"Your best is {Clock(old)}. Ring the bell!", 3.5f);
        }
        public static string Clock(int hundredths) => hundredths >= 6000 ? $"{hundredths / 6000}:{hundredths / 100 % 60:00}.{hundredths % 100:00}" : $"{hundredths / 100}.{hundredths % 100:00}";

        private void Update()
        {
            PlayerRig p = PlayerRig.Instance; if (!p) return; for (int i = 0; i < rings.Length; i++)
            {
                bool now = Next > 0 ? i == Next : i == 0; float e = Time.time - hit[i], flash = e < 0.8f ? 1 - e / 0.8f : 0; rings[i].localRotation = Quaternion.Euler(0, Time.time * (now ? 70 : 22) + i * 40, 0); rings[i].localScale = Vector3.one * ((now ? 1.05f + 0.06f * Mathf.Sin(Time.time * 5) : 0.85f) + flash * 0.4f);
                block.SetColor(Emission, (now ? Now : i < Next ? Done : Idle) * (1 + flash * 3)); glows[i].SetPropertyBlock(block);
            }
        }
    }
}
