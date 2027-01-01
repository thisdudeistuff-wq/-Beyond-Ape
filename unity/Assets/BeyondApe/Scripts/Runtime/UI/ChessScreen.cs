using BeyondApe.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BeyondApe
{
    /// <summary>The board next to a chess table: who plays, whose move it is, and everything that is not moving a piece.</summary>
    public sealed class ChessScreen : Panel
    {
        public ChessTable table; public TMP_Text title, line, moves; public TMP_Text[] names = new TMP_Text[2]; public Image[] turns = new Image[2]; public UiButton[] sit = new UiButton[2]; public UiButton caretaker, draw, resign, again, leave; public GameObject becomes, shop; public UiButton shows, before, after, watch, take, close; public TMP_Text shopAmber, shopCoins, shopName, shopLine, shopPrice, shopNote; public Image shopPicture; public Sprite[] pictures = new Sprite[7]; public UiChoice wish = new UiChoice();
        private static readonly Man[] Wishes = { Man.Queen, Man.Rook, Man.Bishop, Man.Knight }; private bool sure; private float sureAt; private int at;

        private void Awake()
        {
            for (int i = 0; i < 2; i++) { int s = i; sit[i].Clicked += () => Commons.Instance?.Sit(table.index, s); } caretaker.Clicked += () => Commons.Instance?.Call(table.index); draw.Clicked += () => Commons.Instance?.Offer(table.index); again.Clicked += () => Commons.Instance?.Again(table.index); wish.Bind(i => { table.wish = Wishes[i]; Dirty(); });
            shows.Clicked += () => { at = Wares.MateOf(Bank.Account.mate); shop.SetActive(true); sure = false; Dirty(); }; close.Clicked += () => { shop.SetActive(false); sure = false; Dirty(); }; before.Clicked += () => Turn(-1); after.Clicked += () => Turn(1); watch.Clicked += () => table.Try(at); take.Clicked += Take;
            resign.Clicked += () => { if (!Sure()) return; Commons.Instance?.Resign(table.index); }; leave.Clicked += () => { if (table.Net.Full && table.Game.End == ChessEnd.None && !Sure()) return; Commons.Instance?.Leave(table.index); };
        }
        /// <summary>Giving a game away takes two presses.</summary>
        private bool Sure() { if (sure && Time.time - sureAt < 5) { sure = false; return true; } sure = true; sureAt = Time.time; Dirty(); return false; }
        private void Turn(int d) { at = (at + d + Wares.Mates.Length) % Wares.Mates.Length; sure = false; Dirty(); }
        /// <summary>Choose how your checkmates look, and pay for it first if it is not yours yet.</summary>
        private void Take()
        {
            Mate m = Wares.Mates[at]; if (at == 0 || Profile.Owns(m.id)) { if (Bank.Ask(Ask.Mate, out string no, at == 0 ? "" : m.id)) Sound.Ui("ui_good", 0.7f); else App.Say(no, Tone.Bad); Dirty(); return; }
            if (m.coins > 0 && !Sure()) return; if (!Bank.Ask(Ask.Buy, out string why, m.id)) { App.Say(why, Tone.Bad); return; } Sound.Ui("buy"); App.Say($"{m.name}: your next checkmate looks like this", Tone.Good); table.Try(at); Dirty();
        }
        private void Shop()
        {
            Account a = Bank.Account; Mate m = Wares.Mates[at]; bool mine = at == 0 || Profile.Owns(m.id), on = Wares.MateOf(a.mate) == at; int price = m.coins > 0 ? m.coins : m.price, have = m.coins > 0 ? a.coins : a.amber; string what = m.coins > 0 ? "Coins" : "amber"; Put(shopAmber, a.amber.ToString()); Put(shopCoins, a.coins.ToString()); shopPicture.sprite = pictures[at]; Put(shopName, m.name); Put(shopLine, m.line);
            Put(shopPrice, mine ? on ? "In use" : "Yours" : $"{price} {what}"); shopPrice.color = mine ? Palette.Good : have >= price ? Palette.Accent : Palette.Bad; Put(shopNote, !mine && have < price ? $"{price - have} more {what}" : table.Idle ? "" : "Wait until this game is over to watch it"); watch.Usable = table.Idle; take.Usable = mine ? !on : have >= price; take.Text = mine ? on ? "In use" : "Use it" : sure ? "Tap again to pay" : "Buy it";
        }
        protected override void OnEnable() { base.OnEnable(); Commons.Played += Dirty; Bank.Changed += Dirty; shop.SetActive(false); }
        protected override void OnDisable() { base.OnDisable(); Commons.Played -= Dirty; Bank.Changed -= Dirty; }
        protected override float Every => 0.5f;

        protected override void Draw()
        {
            if (sure && Time.time - sureAt > 5) sure = false; if (shop.activeSelf) { Shop(); return; } BoardNet b = table.Net; Chess g = table.Game; int me = table.Side; bool full = b.Full, on = full && g.End == ChessEnd.None; for (int i = 0; i < 2; i++) { int who = b.Who(i); Put(names[i], who == 0 ? "Empty chair" : Commons.Name(who)); names[i].color = who == 0 ? Palette.Dim : Palette.Text; turns[i].enabled = on && g.Turn == i; sit[i].gameObject.SetActive(me < 0 && (who == 0 || who == BoardNet.Caretaker)); sit[i].Text = i == 0 ? "Play white" : "Play black"; }
            Put(moves, full ? $"Move {g.Moves}" : ""); string say; if (on) say = me >= 0 && g.Turn == me ? g.Check ? "Check. Save your king" : b.offer == 2 - me ? $"{Commons.Name(b.Who(1 - me))} offers a draw" : "Your move. Grip a piece" : g.Check ? $"{Commons.Name(b.Who(g.Turn))} is in check" : me >= 0 && b.offer == me + 1 ? "You offered a draw" : $"{Commons.Name(b.Who(g.Turn))} is thinking"; else if (full || b.end != ChessEnd.None) say = Ending(b, me); else say = me >= 0 ? "Waiting for somebody to sit down" : "Take a chair to play";
            Put(line, say); line.color = g.Check && on ? Palette.Bad : on && me == g.Turn ? Palette.Good : Palette.Accent; caretaker.gameObject.SetActive(me >= 0 && !full); draw.gameObject.SetActive(me >= 0 && on); draw.Usable = b.offer != me + 1; draw.Text = b.offer == 2 - me && me >= 0 ? "Accept the draw" : "Offer a draw"; resign.gameObject.SetActive(me >= 0 && on); resign.Text = sure ? "Tap again" : "Give up"; again.gameObject.SetActive(me >= 0 && full && !on); leave.gameObject.SetActive(me >= 0); leave.Text = sure && on ? "Tap again" : "Leave"; becomes.SetActive(me >= 0 && on); wish.Show(System.Array.IndexOf(Wishes, table.wish));
        }
        private static string Ending(BoardNet b, int me)
        {
            string who = b.winner < 0 ? "" : b.winner == me ? "You win" : (b.winner == 0 ? "White" : "Black") + " wins"; return b.end switch { ChessEnd.Mate => "Checkmate. " + who, ChessEnd.Resigned => who + ": the other gave up", ChessEnd.Left => who + ": the other left", ChessEnd.Stalemate => "Stalemate. Nobody wins", ChessEnd.Material => "Draw: not enough pieces left", ChessEnd.Threefold => "Draw: the same position three times", ChessEnd.FiftyMoves => "Draw: fifty moves without a capture", ChessEnd.Agreed => "Draw, agreed", _ => "" };
        }
    }
}
