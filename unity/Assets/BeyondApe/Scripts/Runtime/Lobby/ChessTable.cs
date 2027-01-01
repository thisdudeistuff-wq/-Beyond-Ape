using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeyondApe
{
    /// <summary>
    /// A chess table. Whoever sits at it picks a piece up, sees where it may go, and lets go of it there. The host knows the rules and has the last word;
    /// everybody around the table sees the same game. White sits on the near side, black on the far one.
    /// </summary>
    [DefaultExecutionOrder(8)]
    public sealed class ChessTable : MonoBehaviour
    {
        public static readonly List<ChessTable> All = new List<ChessTable>();
        public int index; [Tooltip("The middle of the board, with its top at zero.")] public Transform board; public float cell = 0.13f; [Tooltip("Pawn, knight, bishop, rook, queen, king.")] public Mesh[] men = new Mesh[6]; [Tooltip("What stands still is one mesh for each side.")] public MeshFilter[] sides = new MeshFilter[2]; public Material[] paint = new Material[2]; public ProbeLit lighting;
        [Tooltip("Lights up squares. Shows the colour of each corner.")] public Material glow; [Tooltip("The board itself. Hands of players at the table go through it, so that nobody pushes themselves away.")] public Collider top; public MateKit mate = new MateKit();
        private const float Reach = 0.15f, Slide = 0.32f; private readonly Mesh[] still = new Mesh[2]; private Transform loose; private MeshFilter looseShape; private MeshRenderer looseLook; private Mesh marks; private MeshRenderer marksLook;
        private Checkmate show; private bool trying; private Chess game = new Chess(); private BoardNet net; private bool known, dirty = true; private int hand = -1, from = -1, over = -1, flying = -1; private float started, said; private Vector3 leftAt; private bool ours; private readonly List<CombineInstance> parts = new List<CombineInstance>(); private readonly List<Vector3> verts = new List<Vector3>(); private readonly List<Color> tones = new List<Color>(); private readonly List<Vector2> maps = new List<Vector2>(); private readonly List<int> tris = new List<int>();

        public Chess Game => game; public BoardNet Net => net;
        /// <summary>Which side I play here: 0 white, 1 black, -1 neither.</summary>
        public int Side { get; private set; } = -1;
        /// <summary>What a pawn of mine turns into at the far end.</summary>
        [System.NonSerialized] public Man wish = Man.Queen;

        private void Awake()
        {
            for (int i = 0; i < 2; i++) { still[i] = new Mesh { name = i == 0 ? "White Men" : "Black Men" }; still[i].MarkDynamic(); sides[i].sharedMesh = still[i]; } var g = new GameObject("Moving Piece", typeof(MeshFilter), typeof(MeshRenderer)); loose = g.transform; loose.SetParent(board, false); looseShape = g.GetComponent<MeshFilter>(); looseLook = g.GetComponent<MeshRenderer>(); looseLook.shadowCastingMode = ShadowCastingMode.Off; looseLook.enabled = false;
            var m = new GameObject("Marks", typeof(MeshFilter), typeof(MeshRenderer)); m.transform.SetParent(board, false); marks = new Mesh { name = "Marks" }; marks.MarkDynamic(); m.GetComponent<MeshFilter>().sharedMesh = marks; marksLook = m.GetComponent<MeshRenderer>(); marksLook.sharedMaterial = glow; marksLook.shadowCastingMode = ShadowCastingMode.Off; marksLook.receiveShadows = false;
        }
        private void OnDestroy() { show?.Free(); foreach (Mesh m in still) if (m) Destroy(m); if (marks) Destroy(marks); }
        private void OnEnable() { All.Add(this); Commons.Played += News; }
        private void OnDisable() { All.Remove(this); Commons.Played -= News; Drop(); }
        private void News() => dirty = true;

        public Vector3 Place(int square) => new Vector3(((square & 7) - 3.5f) * cell, 0, ((square >> 3) - 3.5f) * cell);
        private int Under(Vector3 p) { int f = Mathf.RoundToInt(p.x / cell + 3.5f), r = Mathf.RoundToInt(p.z / cell + 3.5f); return f < 0 || f > 7 || r < 0 || r > 7 ? -1 : r * 8 + f; }
        private static Quaternion Facing(int side) => side == 0 ? Quaternion.identity : new Quaternion(0, 1, 0, 0);

        private void LateUpdate()
        {
            PlayerRig me = PlayerRig.Instance; if (!me) return; if (!Commons.Instance || !Commons.Instance.Board(index, out BoardNet b)) return; if (dirty || !known || !b.Equals(net)) Take(b); top.enabled = Side < 0; bool close = (me.Head - board.position).sqrMagnitude < 144; if (marksLook.enabled != close) { marksLook.enabled = close; sides[0].GetComponent<Renderer>().enabled = sides[1].GetComponent<Renderer>().enabled = close; } if (!close) { Drop(); if (show != null && show.On) { show.Stop(); Rebuild(); } return; } if (show != null && show.On) { show.Tick(Time.deltaTime); if (show.Over && trying) { trying = false; show.Stop(); Rebuild(); } }
            if (flying >= 0) { float k = (Time.time - started) / Slide; if (k >= 1) { flying = -1; Rebuild(); if (hand < 0) looseLook.enabled = false; Down(game.Last.to, false); } else { k = k * k * (3 - 2 * k); loose.localPosition = Vector3.Lerp(leftAt, Place(flying), k) + Vector3.up * (0.09f * Mathf.Sin(k * Mathf.PI)); } } Hands(me);
        }

        // ---- what the host says
        private void Take(BoardNet b)
        {
            dirty = false; string text = b.game.ToString(); bool fresh = !known || net.game != b.game; if (show != null && (fresh || b.end == ChessEnd.None)) { bool had = show.On || show.Over; trying = false; show.Stop(); if (had) Rebuild(); } BoardNet was = net; net = b; int seat = RoomState.Instance ? RoomState.Instance.MySeat : 0; Side = seat == 0 ? -1 : b.white == seat ? 0 : b.black == seat ? 1 : -1;
            if (fresh || game.Save() != text) { Chess old = game; bool mine = ours && old.Save() == text; ours = false; game = new Chess(text); if (known && !mine && !old.Save().Equals(text) && old.Turn != game.Turn && old.At(game.Last.from) != Man.None && old.Side(game.Last.from) == old.Turn && game.Moves - old.Moves <= 1) Glide(old, game.Last); else flying = -1; if (hand >= 0 && (game.Turn != Side || game.At(from) == Man.None)) Drop(); Rebuild(); }
            game.Stop(b.end, b.winner); if (known && b.end != ChessEnd.None && was.end == ChessEnd.None && Near) { if (b.end == ChessEnd.Mate && b.winner >= 0) { Show(Style(b.Who(b.winner)), 1 - b.winner, flying >= 0 ? Slide + 0.35f : 0.35f); App.Cheer("Checkmate", board.position + Vector3.up * 0.75f, Side == 1 - b.winner ? Tone.Bad : Tone.Good); } else Sound.Play("chess_end", board.position, 0.8f, 1, 2, 20); } if (known && was.offer != b.offer && b.offer != 0 && Side >= 0 && b.offer != Side + 1) App.Say($"{Commons.Name(b.Who(1 - Side))} offers a draw"); if (known && game.Check && game.End == ChessEnd.None && fresh && Side == game.Turn) { Sound.Play("chess_check", board.position, 0.7f, 1, 1.5f, 12); } known = true;
        }
        /// <summary>How the checkmates of whoever sits there look.</summary>
        private static int Style(int seat) { if (seat == BoardNet.Caretaker) return Wares.CaretakersMate; RoomState r = RoomState.Instance; if (r) for (int i = 0; i < r.Count; i++) if (r.Row(i).seat == seat) return r.Row(i).mate; return 0; }
        private void Show(int style, int loser, float wait) { Drop(); show ??= new Checkmate(this); show.Begin(style, game, loser, wait); }
        /// <summary>Nobody is playing here, so a checkmate can be tried out. Only the player who tries it sees it.</summary>
        public bool Idle => known && (!net.Full || game.End != ChessEnd.None);
        public void Try(int style) { if (!Idle) return; trying = true; Show(style, 1, 0.1f); }
        public void Redraw() => Rebuild();
        private bool Near => PlayerRig.Instance && (PlayerRig.Instance.Head - board.position).sqrMagnitude < 100;
        private void Glide(Chess old, ChessMove m) { flying = m.to; started = Time.time; leftAt = Place(m.from); Hold(old.Side(m.from), old.At(m.from)); loose.localPosition = leftAt; loose.localRotation = Facing(old.Side(m.from)); if (old.At(m.to) != Man.None) Puff(m.to); }
        private void Hold(int side, Man man) { looseShape.sharedMesh = men[(int)man - 1]; looseLook.sharedMaterial = sides[side].GetComponent<Renderer>().sharedMaterial; looseLook.enabled = true; }
        private void Puff(int square) { if (Effects.Instance) Effects.Instance.Dust(board.TransformPoint(Place(square)) + Vector3.up * 0.05f, Vector3.up, 1.2f, new Color(0.5f, 0.45f, 0.38f)); Sound.Play("chess_take", board.TransformPoint(Place(square)), 0.7f, 1, 1, 12); }
        private void Down(int square, bool mine) => Sound.Play("chess_put", board.TransformPoint(Place(square)), mine ? 0.8f : 0.6f, 0.95f + Random.value * 0.1f, 1, 12);

        /// <summary>Everything that stands still, as one mesh for each side.</summary>
        private void Rebuild()
        {
            int skip = hand >= 0 ? from : flying; for (int s = 0; s < 2; s++) { parts.Clear(); for (int q = 0; q < 64; q++) if (q != skip && game.Side(q) == s && (show == null || !show.Took(q))) parts.Add(new CombineInstance { mesh = men[(int)game.At(q) - 1], transform = Matrix4x4.TRS(Place(q), Facing(s), Vector3.one) }); still[s].Clear(); if (parts.Count > 0) still[s].CombineMeshes(parts.ToArray(), true, true); } Light();
        }

        // ---- my hands
        private void Hands(PlayerRig me)
        {
            bool turn = Side >= 0 && net.Full && game.End == ChessEnd.None && game.Turn == Side && flying < 0; if (hand >= 0) { Carry(me, turn); return; } if (!turn) return;
            for (int h = 0; h < 2; h++)
            {
                HandControls c = me.controls[h]; if (!c.gripDown && !(c.triggerDown && !HandPointer.Over(h == 1))) continue; Vector3 p = board.InverseTransformPoint(Point(me, h)); if (Mathf.Abs(p.x) > cell * 5 || Mathf.Abs(p.z) > cell * 5 || p.y < -0.15f || p.y > 0.5f) continue;
                int best = -1; float bd = Reach; for (int q = 0; q < 64; q++) { if (game.Side(q) != Side) continue; Vector3 d = Place(q) - p; d.y = 0; if (d.magnitude < bd) { bd = d.magnitude; best = q; } } if (best < 0) continue; bool any = false; foreach (ChessMove m in game.Legal) any |= m.from == best; if (!any) { me.Buzz(h, 0.3f, 0.03f); if (Time.time - said > 3) { said = Time.time; App.Say(game.Check ? "You are in check. That piece cannot help" : "That piece cannot move", Tone.Dim); } return; }
                hand = h; from = best; over = -1; Hold(Side, game.At(best)); Rebuild(); me.Buzz(h, 0.6f, 0.04f); Sound.Play("chess_lift", board.TransformPoint(Place(best)), 0.6f, 1, 1, 8); return;
            }
        }
        private static Vector3 Point(PlayerRig me, int h) => Vector3.Lerp(me.hands[h], me.tips[h], 0.6f);
        private void Carry(PlayerRig me, bool turn)
        {
            HandControls c = me.controls[hand]; Vector3 p = board.InverseTransformPoint(Point(me, hand)); me.carrying[hand] = true; Vector3 at = new Vector3(p.x, Mathf.Clamp(p.y - 0.10f, 0.02f, 0.6f), p.z); loose.localPosition = Vector3.Lerp(loose.localPosition, at, Turn.Ease(PlayerRig.Tick, 30)); loose.localRotation = Facing(Side); int now = Under(p); if (now >= 0 && now != from && !game.Find(from, now, wish, out _)) now = -1; if (now != over) { over = now; if (now >= 0) me.Buzz(hand, 0.25f, 0.02f); Light(); }
            if (c.Holding || c.trigger > 0.4f && turn) return; int h = hand, start = from; hand = from = -1; if (turn && over >= 0 && over != start && game.Find(start, over, wish, out ChessMove m)) { if (game.At(m.to) != Man.None) Puff(m.to); game.Play(m); ours = true; Commons.Instance.Move(index, m); Down(m.to, true); me.Buzz(h, 0.7f, 0.04f); looseLook.enabled = false; }
            else { flying = start; started = Time.time; leftAt = loose.localPosition; } over = -1; Rebuild();
        }
        private void Drop() { if (hand < 0) return; hand = from = over = -1; looseLook.enabled = false; Rebuild(); }

        // ---- light under the pieces
        private void Light()
        {
            verts.Clear(); tones.Clear(); maps.Clear(); tris.Clear(); if (game.Moves > 1 || game.Turn == 1) { Mark(game.Last.from, new Color(1, 0.72f, 0.2f, 0.16f), 0.96f); Mark(game.Last.to, new Color(1, 0.72f, 0.2f, 0.26f), 0.96f); }
            if (game.Check) for (int q = 0; q < 64; q++) if (game.At(q) == Man.King && game.Side(q) == game.Turn) Mark(q, new Color(1, 0.12f, 0.05f, 0.6f), 0.98f); if (hand >= 0) foreach (ChessMove m in game.Legal) if (m.from == from && (m.into == Man.None || m.into == Man.Queen)) Mark(m.to, game.At(m.to) != Man.None ? new Color(1, 0.35f, 0.1f, m.to == over ? 0.85f : 0.42f) : new Color(0.3f, 1, 0.55f, m.to == over ? 0.8f : 0.34f), m.to == over ? 0.98f : 0.6f);
            marks.Clear(); marks.SetVertices(verts); marks.SetUVs(0, maps); marks.SetColors(tones); marks.SetTriangles(tris, 0); marks.RecalculateBounds();
        }
        private void Mark(int q, Color c, float wide) { int o = verts.Count; Vector3 p = Place(q) + Vector3.up * 0.0035f; float h = cell * 0.5f * wide; for (int i = 0; i < 4; i++) { verts.Add(p + new Vector3((i & 1) == 0 ? -h : h, 0, i < 2 ? -h : h)); maps.Add(new Vector2(0.5f, 0.5f)); tones.Add(c); } tris.Add(o); tris.Add(o + 2); tris.Add(o + 1); tris.Add(o + 1); tris.Add(o + 2); tris.Add(o + 3); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => All.Clear();
    }
}
