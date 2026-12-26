using System;
using System.Collections.Generic;
using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    [Serializable] public sealed class ResultLine { public GameObject row; public Image back, icon; public TMP_Text name, shards, rescues, coins, xp; }

    /// <summary>How it went: who got out, what they carried, what you earned.</summary>
    public sealed class ResultsScreen : Panel
    {
        public TMP_Text title, place, level, toNext, nextBeast, home; public ResultLine[] lines = new ResultLine[12]; public GameObject tiles; public TMP_Text[] totals = new TMP_Text[4]; [Tooltip("The words over the columns and tiles that mean something else in a hunt.")] public TMP_Text freedHead, freedTile, amberHead, amberTile, outTile, timeTile; public Sprite claw, crown; public RectTransform before, after; public Sprite door, skull; private Canvas canvas; private Vector3 full; private bool up;
        private void Awake() { canvas = GetComponent<Canvas>(); full = transform.localScale; gameObject.SetActive(false); }
        public void Show()
        {
            PlayerRig p = PlayerRig.Instance; up = true; gameObject.SetActive(true); Vector3 f = p.Forward; f.y = 0; f = f.sqrMagnitude < 1e-4f ? Vector3.forward : f.normalized; transform.position = p.Head + f * 1.25f; transform.rotation = Quaternion.LookRotation(f); transform.localScale = full; p.held = false; p.fadeTo = 0; p.fadeRate = 1.2f; RoomState room = RoomState.Instance; bool win = room.Info.Party ? room.Results != null && Array.Exists(room.Results, q => q.seat == room.MySeat && q.escaped) : room.Won; Sound.Ui(win ? "m_win" : "m_lose"); Dirty();
        }
        public void Hide() { if (!up) return; up = false; gameObject.SetActive(false); }
        protected override float Every => 0.5f;
        protected override void LateUpdate() { if (!PlayerRig.Instance.InHeadset) WristMenu.Fit(transform, canvas, 0.5f); base.LateUpdate(); }
        protected override void Draw()
        {
            RoomState r = Room; if (!r || r.Results == null) return; var l = new List<ResultNet>(r.Results); l.Sort((a, b) => b.coins - a.coins); int me = r.MySeat, outs = 0, amber = 0, freed = 0, mine = 0; foreach (ResultNet q in l) { if (q.escaped) outs++; amber += q.shards; freed += q.rescues; if (q.seat == me) mine = q.xp; }
            if (r.Info.Party) l.Sort((a, b) => a.rescues != b.rescues ? a.rescues - b.rescues : b.coins - a.coins); Put(freedHead, "SAVED"); Put(freedTile, "Friends saved"); Put(amberHead, "AMBER FOUND"); Put(amberTile, "Amber found"); Put(outTile, "Got out"); Put(timeTile, "Time inside");
            Put(title, r.Won ? "You got out" : "Nobody got out"); title.color = r.Won ? Palette.Accent : Palette.Bad; Put(place, $"{Catalog.Place(r.Info.map).title}, {Catalog.Difficulty[r.Info.difficulty]}"); tiles.SetActive(l.Count <= 6);
            for (int i = 0; i < lines.Length; i++) { ResultLine w = lines[i]; bool on = i < l.Count; w.row.SetActive(on); if (!on) continue; ResultNet q = l[i]; w.back.color = q.seat == me ? Palette.Hex(0x2c2a19) : Palette.Card; w.icon.sprite = q.escaped ? door : skull; w.icon.color = q.escaped ? Palette.Good : Palette.Bad; Put(w.name, q.name.ToString()); Put(w.shards, q.shards.ToString()); Put(w.rescues, q.rescues.ToString()); Put(w.coins, "+" + q.coins); Put(w.xp, "+" + q.xp); }
            Put(totals[0], Palette.Clock(r.ExpeditionTime)); Put(totals[1], $"{outs} of {l.Count}"); Put(totals[2], amber.ToString()); Put(totals[3], freed.ToString()); if (r.Info.Hunt) HuntText(r, l, me, outs); else if (r.Info.Party) PartyText(r, l, me, outs); int xp = Profile.Data.xp, L = Profile.Level, a = Catalog.XpFor(L), z = Catalog.XpFor(L + 1); Put(level, "Level " + L); Put(toNext, $"{z - xp} XP to level {L + 1}"); string fresh = null; for (int i = 1; i < Catalog.Beasts.Length; i++) if (Profile.News(i)) fresh = "New monster unlocked: " + Catalog.Beasts[i].The; Put(nextBeast, fresh ?? Profile.NextBeast()); nextBeast.color = fresh != null ? Palette.Accent : Palette.Dim; after.anchorMax = new Vector2(Mathf.InverseLerp(a, z, xp), 1); before.anchorMax = new Vector2(Mathf.InverseLerp(a, z, xp - mine), 1); Put(home, $"Back to the lobby in {Mathf.Max(0, Mathf.CeilToInt(r.ResultsUntil - Time.time))}");
        }
        /// <summary>A party game: who came first, and who came where.</summary>
        private void PartyText(RoomState r, List<ResultNet> l, int me, int outs)
        {
            GameMode m = r.Info.mode; int mine = 0, most = 0; string who = ""; foreach (ResultNet q in l) { if (q.seat == me) mine = q.rescues; if (q.escaped) who = q.name.ToString(); most = Mathf.Max(most, q.shards); } bool won = l.Exists(q => q.seat == me && q.escaped);
            Put(title, won ? outs > 1 ? "A draw" : "You win" : outs == 1 ? who + " wins" : outs > 1 ? "A draw" : "Nobody wins"); title.color = won ? Palette.Accent : Palette.Text; Put(place, Catalog.Modes[(int)m].title + (mine > 0 ? $". You came {Ordinal(mine)} of {l.Count}" : ""));
            for (int i = 0; i < lines.Length && i < l.Count; i++) { ResultNet q = l[i]; lines[i].icon.sprite = q.escaped ? crown : door; lines[i].icon.color = q.escaped ? Palette.Accent : Palette.Dim; Put(lines[i].rescues, Ordinal(q.rescues)); }
            Put(amberHead, "ROUNDS"); Put(freedHead, "PLACE"); Put(timeTile, "Time played"); Put(outTile, "Players"); Put(amberTile, "Rounds played"); Put(freedTile, "Your place"); Put(totals[1], l.Count.ToString()); Put(totals[2], most.ToString()); Put(totals[3], mine > 0 ? Ordinal(mine) : "-");
        }
        public static string Ordinal(int n) => n + (n % 100 is 11 or 12 or 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" });
        /// <summary>In a hunt somebody always wins, and what that means depends on which side you were on.</summary>
        private void HuntText(RoomState r, List<ResultNet> l, int me, int outs)
        {
            bool beast = false; int kills = 0, apes = 0; foreach (ResultNet q in l) { kills += q.kills; if (!q.beast) apes++; if (q.seat == me) beast = q.beast; } bool good = beast != r.Won; GameMode m = r.Info.mode;
            Put(title, r.Won ? m == GameMode.Infection ? "They held out" : outs == 1 ? "One got away" : "They got away" : m == GameMode.Infection ? "Everyone turned" : "Nobody got out"); title.color = good ? Palette.Accent : Palette.Bad; Put(place, $"{Catalog.Modes[(int)m].title}, {Catalog.Place(r.Info.map).title}. {(good ? "You won" : "You lost")}");
            for (int i = 0; i < lines.Length && i < l.Count; i++) { ResultNet q = l[i]; if (!q.beast) continue; lines[i].icon.sprite = claw ? claw : skull; lines[i].icon.color = Palette.Bad; Put(lines[i].shards, "-"); Put(lines[i].rescues, q.kills.ToString()); } Put(freedHead, "SAVED / KILLED"); Put(freedTile, "killed"); Put(totals[3], kills.ToString()); Put(totals[1], m == GameMode.Infection ? $"{apes} of {l.Count}" : $"{outs} of {l.Count}");
        }
    }
}
