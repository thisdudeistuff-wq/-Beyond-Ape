using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// The part of being hunted that happens before anything touches you: the moment you notice a shape in the fog, the pressure in your ears while something is close and you
    /// cannot see it, and the lamps that fail around you while it runs. All of it is worked out here, on this headset, from where this player is and where they look.
    /// </summary>
    public static class Dread
    {
        private static readonly Dictionary<int, float> lastSeen = new Dictionary<int, float>(); private static float stingAt, press, lampAt, crackAt; private static int turn;
        private static bool Soft => Settings.Data.softScares;

        public static void Tick(Level l, PlayerRig p, bool sandbox, float dt)
        {
            Vector3 head = p.Head, f = p.Forward; float now = Time.time, unseen = 99, sight = Mathf.Min(24, l.Reach); int me = RoomState.Instance.MySeat; bool after = false; MonsterActor close = null;
            foreach (MonsterActor m in MonsterActor.All)
            {
                if (m.Hidden || m.Disguised) continue; MonsterNet n = m.State; Vector3 at = m.transform.position + Vector3.up * (m.kind == MonsterKind.Hark ? 1.5f : 1.7f), to = at - head; float r = Mathf.Max(0.01f, to.magnitude); if (n.state == MonsterState.Chase && n.target == me) after = true;
                bool view = r < sight && Vector3.Dot(to / r, f) > 0.80f && l.Nav.Sees(head, at); if (!view) { if (r < unseen) { unseen = r; close = m; } continue; }
                bool known = lastSeen.TryGetValue(n.id, out float t) && now - t < 24; lastSeen[n.id] = now; if (!known && now > stingAt && r > 2.2f && !p.held && !sandbox && n.state is not (MonsterState.Chase or MonsterState.Loom or MonsterState.Grab or MonsterState.Maul)) Notice(p, at);
            }
            // Something is near and you do not know where. You feel it before you hear it.
            press = Mathf.MoveTowards(press, unseen < 12 && !p.held ? Mathf.Pow(1 - unseen / 12, 1.3f) : 0, dt * 0.45f); if (press > 0.01f && !Soft) Sound.Layer("near", press * 0.9f);
            if (close && unseen < 7 && now > crackAt && !Soft && !p.held) { crackAt = now + 5 + Random.value * 8; if (unseen > 2.5f) Sound.Play("near_breath" + Random.Range(0, 2), close.transform.position + Vector3.up * 1.6f, 0.9f, 0.8f, 2.6f, 14, 0.6f); if (unseen < 4) p.Buzz(0.16f, 0.35f); }
            // It runs, and the lamps along the way give up.
            if (after && now > lampAt) { lampAt = now + 0.7f + Random.value * 0.7f; l.Flicker(l.Here.id, 0.45f); }
        }
        /// <summary>That is not a coat on a hook.</summary>
        private static void Notice(PlayerRig p, Vector3 at) { stingAt = Time.time + 28; Sound.Hush(1.1f); Swell(Soft ? 0.35f : 1); p.Buzz(0.25f, 0.5f); }
        /// <summary>A chord that climbs for a second and a bit and then falls on you.</summary>
        public static void Swell(float gain) { if (PlayerRig.Instance) Sound.Sharp("dread" + turn++ % 3, PlayerRig.Instance.Head + PlayerRig.Instance.Forward * 0.5f, gain, 1, 6, 60, 0.1f); }
        /// <summary>It has chosen this player. There is a breath left.</summary>
        public static void Chosen(PlayerRig p) { stingAt = Time.time + 20; Sound.Hush(1.2f); Swell(Soft ? 0.4f : 1.25f); p.Buzz(0.35f, 0.9f); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { lastSeen.Clear(); stingAt = press = lampAt = crackAt = 0; turn = 0; }
        /// <summary>A new round has begun.</summary>
        public static void Begin() => Clear();
    }
}
