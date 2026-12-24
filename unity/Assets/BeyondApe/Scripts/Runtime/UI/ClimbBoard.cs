using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>At the foot of the climb: who was fastest, how long this player has been at it, and their best ever.</summary>
    public sealed class ClimbBoard : Panel
    {
        public TMP_Text[] names = new TMP_Text[6], times = new TMP_Text[6]; public TMP_Text clock, best, ducks; private readonly List<(int seat, int time)> list = new List<(int, int)>();
        protected override float Every => ClimbCourse.Instance && ClimbCourse.Instance.Next > 0 ? 0.1f : 0.5f;
        protected override void Draw()
        {
            GameDirector g = Proving.Here; list.Clear(); if (g) for (int i = 0; i < g.Climbs; i++) list.Add(g.ClimbAt(i)); list.Sort((a, b) => a.time.CompareTo(b.time));
            for (int i = 0; i < names.Length; i++) { bool on = i < list.Count && RoomState.Instance.Seat(list[i].seat, out _); Put(names[i], on ? RoomState.Instance.Seat(list[i].seat, out PlayerRow r) ? r.name.ToString() : "" : i == 0 && list.Count == 0 ? "Nobody yet" : ""); Put(times[i], on ? ClimbCourse.Clock(list[i].time) : ""); }
            ClimbCourse c = ClimbCourse.Instance; Put(clock, c && c.Next > 0 ? ClimbCourse.Clock(Mathf.RoundToInt(c.Since * 100)) : "0.00"); Put(best, ClimbCourse.Best > 0 ? "Your best: " + ClimbCourse.Clock(ClimbCourse.Best) : "Touch the first ring to start"); int found = 0; for (int i = 0; g && i < Core.Game.Ducks; i++) if (g.Duck(i)) found++; Put(ducks, $"Golden ducks found: {found} of {Core.Game.Ducks}");
        }
    }
}
