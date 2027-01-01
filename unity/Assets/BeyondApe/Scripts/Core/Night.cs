using System.Collections.Generic;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>
    /// Sometimes the power fails in the whole building, and stays out for two to three minutes. The lights die one section after another, the last ones where the troop is.
    /// Whatever lives there comes closer while it is dark. Sections whose power somebody repairs in the meantime stay lit.
    /// </summary>
    public sealed partial class Game
    {
        public const float ShortOutage = 120, LongOutage = 180; private const float Cold = 0.02f;
        private float cutAt, cutTill; private bool[] fed;
        /// <summary>The power is out in the whole building.</summary>
        public bool Outage { get; private set; }
        /// <summary>Seconds until the lights come back by themselves.</summary>
        public float OutageLeft => Outage ? Mathf.Max(0, cutTill - Time) : 0;
        /// <summary>Only places made to be frightening have bad wiring.</summary>
        private bool Haunted => !Sandbox && !Contest;
        private bool Cut(int zone) => Outage && !fed[zone];
        private void Wire() { fed = new bool[power.Length]; cutAt = (Hunt ? 70 : 85) + Rand.Next() * 65; if (mode == GameMode.Expedition && Rand.Next() < DuplicateOdds) copyAt = 90 + Rand.Next() * 150; }

        private void TickNight()
        {
            if (!Haunted) return; if (Outage) { if (Time >= cutTill) Relight(); return; }
            if (Time < cutAt || liftAt > 0 || doorOpen) return; Fail();
        }
        /// <summary>The far ends of the building go first, and then it comes towards the players.</summary>
        private void Fail()
        {
            Outage = true; cutTill = Time + Mathf.Lerp(ShortOutage, LongOutage, Rand.Next()); for (int i = 0; i < fed.Length; i++) fed[i] = false;
            var near = new Dictionary<int, float>(); foreach (Entity e in entities) Count(e.pos); foreach (List<Marker> all in markers.Values) foreach (Marker m in all) Count(m.pos);
            void Count(Vector3 at) { int z = Nav.ZoneAt(at); if (z < 0 || z >= power.Length) return; float d = NearestPrey(at); if (!near.TryGetValue(z, out float was) || d < was) near[z] = d; }
            var order = new List<int>(); for (int i = 0; i < power.Length; i++) order.Add(i); float Far(int z) => near.TryGetValue(z, out float d) ? d : 1e6f; order.Sort((a, b) => Far(b) != Far(a) ? Far(b).CompareTo(Far(a)) : a.CompareTo(b));
            float t = 0; foreach (int z in order) { int zone = z; if (Far(z) < 1e5f) t += 0.34f; After(t, () => { if (Cut(zone)) host.PowerChanged(zone, Lit(zone)); }); }
            host.Night(true); host.Cue(Fx.Outage, Vector3.zero, Mathf.RoundToInt(cutTill - Time)); Anger(0.18f); quiet = Time - 200; nextScare = Mathf.Max(nextScare, Time + 9); if (mode == GameMode.Expedition && !copied && copyAt < 0 && Rand.Next() < DarkOdds) copyAt = Time + 20 + Rand.Next() * 45;
        }
        private void Relight()
        {
            Outage = false; cutAt = Time + 150 + Rand.Next() * 110; host.Night(false); for (int i = 0; i < power.Length; i++) host.PowerChanged(i, power[i]); host.Cue(Fx.Restored, Vector3.zero);
        }
        /// <summary>A section gets its own power for a moment or for good. A repair holds during an outage, a flicker does not.</summary>
        private void SetPower(int zone, float v, bool repair = true) { power[zone] = v; fed[zone] = repair && v > 0.5f; host.PowerChanged(zone, Lit(zone)); }
        /// <summary>For tests and for the host's own tools: let it happen now.</summary>
        public void FailNow() { if (Haunted && !Outage) Fail(); }
    }
}
