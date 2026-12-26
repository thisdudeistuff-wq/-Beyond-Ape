using System;
using BeyondApe.Core;
using TMPro;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The Party Games machine in the lobby. Press a game and you are on your way: into a round that is waiting for players if there is one, or else into a new one that others can join.</summary>
    public sealed class ContestGate : Panel
    {
        public UiButton[] games = new UiButton[4]; public UiButton any, join; public TMP_Text line, note; [Tooltip("Bulbs around the sign. They take turns.")] public Renderer[] bulbs = new Renderer[2];
        private string code = "", whose = ""; private GameMode there; private float look; private MaterialPropertyBlock block; private static readonly int Emission = Shader.PropertyToID("_EmissionColor"); private Color lit; private int beat = -1; private readonly Rng luck = new Rng(Environment.TickCount);
        private void Awake()
        {
            block = new MaterialPropertyBlock(); if (bulbs.Length > 0 && bulbs[0]) lit = bulbs[0].sharedMaterial.GetColor(Emission); for (int i = 0; i < games.Length; i++) { int k = i; games[i].Clicked += () => Go(Catalog.PartyGames[k]); }
            any.Clicked += () => Go(Catalog.PartyGames[luck.Range(Catalog.PartyGames.Length)]); join.Clicked += () => { if (code.Length > 0) Session.Instance.Hunt(code, false); };
        }
        private void Go(GameMode m)
        {
            Session s = Session.Instance; if (!s || s.Busy) return; RoomState r = Room; if (!r || r.Info.phase == Phase.Countdown) { App.Say("Everyone is about to leave already.", Tone.Bad); return; } s.Hunt(new HuntPlan { mode = m, map = MapId.Sandbox, difficulty = r.Info.difficulty }, false); Dirty();
        }
        private void Update() { int b = (int)(Time.time * 2.6f) & 1; if (b == beat) return; beat = b; for (int i = 0; i < bulbs.Length; i++) if (bulbs[i]) { block.SetColor(Emission, lit * (i == b ? 1.25f : 0.22f)); bulbs[i].SetPropertyBlock(block); } }
        protected override float Every => 1;
        protected override void Draw()
        {
            Session s = Session.Instance; RoomState r = Room; if (!s || !r) return; if (!s.Busy && Time.time > look) { look = Time.time + 15; s.Look(); }
            code = whose = ""; if (r.Hunt.HasValue && Catalog.Party(r.Hunt.Value.mode) && Time.realtimeSinceStartup < r.Hunt.Value.until) { code = r.Hunt.Value.code; whose = r.Hunt.Value.who; there = r.Hunt.Value.mode; } else foreach (OpenLobby l in s.Lobbies) if (Catalog.Party(l.mode) && !l.busy && l.count < Catalog.MaxPlayers) { code = l.code; there = l.mode; break; }
            foreach (UiButton b in games) b.Usable = !s.Busy; any.Usable = !s.Busy; bool others = r.NetworkManager.IsServer && NetPlayer.All.Exists(p => !p.Local && !p.IsStray); Put(line, s.Busy ? "On the way" : "Pick a game"); Put(note, others ? "Everyone in this lobby comes along." : "Empty places are filled, so you can always play.");
            join.gameObject.SetActive(code.Length > 0 && !s.Busy); join.Text = $"{(whose.Length > 0 ? "Join " + whose : "Join a game that is starting")}: {Catalog.Modes[(int)there].title}";
        }
    }
}
