using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The sandbox as this device sees it: what the switches are set to, and how to ask the host for something. The rules are in Core/Sandbox.cs.</summary>
    public static class Proving
    {
        public static GameDirector Here { get { GameDirector g = GameDirector.Instance; return g && g.IsSpawned && g.Sandbox ? g : null; } }
        public static bool On => Here;
        public static bool Has(SandFlag f) { GameDirector g = Here; return g && (g.Switches & f) != 0; }
        /// <summary>Nothing hunts this player, and nothing hurts them.</summary>
        public static bool Ghost { get { GameDirector g = Here; return g && g.Ghost(RoomState.Instance.MySeat); } }
        /// <summary>How fast everything but real hands moves while time is slowed.</summary>
        public const float Slowly = 0.35f;

        /// <summary>A button was pressed. The host does it, or says why not.</summary>
        public static void Ask(SandAct act, int n = 0) { GameDirector g = Here; if (!g) { Sound.Ui("ui_bad", 0.5f); return; } g.SandRpc(act, (byte)n); }
        /// <summary>The switches that change how things move. Every device sets its own clock, so all of them see the same.</summary>
        public static void Apply(SandFlag f) { Time.timeScale = (f & SandFlag.Slow) != 0 ? Slowly : 1; Weight.Pull = (f & SandFlag.Light) != 0 ? Weight.Little : Weight.Normal; }
        /// <summary>Whatever happens in there, nowhere else may end up slow or weightless.</summary>
        public static void Reset() => Apply(SandFlag.None);

        /// <summary>Who is in here, in a few words.</summary>
        public static string Crowd()
        {
            RoomState r = RoomState.Instance; int apes = 0, beasts = MonsterActor.All.Count; for (int i = 0; r && i < r.Count; i++) { PlayerRow w = r.Row(i); if (w.beast) beasts++; else if (w.status == Status.Alive) apes++; } return $"{apes} {(apes == 1 ? "ape" : "apes")}, {beasts} {(beasts == 1 ? "monster" : "monsters")}";
        }
        /// <summary>Back to the lobby. Whoever leads takes everybody along; anybody else leaves by themselves.</summary>
        public static void Home()
        {
            RoomState r = RoomState.Instance; if (!On || !r || Session.Instance.Busy) return; if (r.Leader) r.AbandonRpc(); else Session.Instance.Alone();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { Time.timeScale = 1; Weight.Pull = Weight.Normal; }
    }
}
