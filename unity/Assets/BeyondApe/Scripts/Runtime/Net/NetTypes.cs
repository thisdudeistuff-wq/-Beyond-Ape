using System;
using BeyondApe.Core;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>Gather: standing in the map a hunt will be played in, while others can still join.</summary>
    public enum Phase : byte { Lobby, Countdown, Game, Results, Vote, Gather }
    public enum Status : byte { Lobby, Ready, Alive, Dead, Escaped, Out }

    /// <summary>A full body pose at one moment.</summary>
    public struct BodyPose
    {
        public Vector3 head, left, right, velocity; public Quaternion headRot, leftRot, rightRot; public float c0, c1, c2, c3; public float voice; public PoseFlags flags;
    }

    /// <summary>One pose on the wire: 45 bytes, positions in steps of 2 mm. Every map has to fit between -Base and Span - Base metres: the Sanctuary is 96 m wide.</summary>
    public struct PosePacket : INetworkSerializable
    {
        public ushort time, hx, hy, hz; public short lx, ly, lz, rx, ry, rz; public uint hq, lq, rq; public sbyte vx, vy, vz; public byte c0, c1, c2, c3, voice; public ushort flags;
        private const float Span = 131.07f, Base = 16f, Arm = 4000f, Speed = 5f;

        public PosePacket(in BodyPose p, ushort time)
        {
            this.time = time; hx = P(p.head.x); hy = P(p.head.y); hz = P(p.head.z); lx = A(p.left.x - p.head.x); ly = A(p.left.y - p.head.y); lz = A(p.left.z - p.head.z); rx = A(p.right.x - p.head.x); ry = A(p.right.y - p.head.y); rz = A(p.right.z - p.head.z);
            Quaternion a = p.headRot, b = p.leftRot, c = p.rightRot; hq = QuaternionCompressor.CompressQuaternion(ref a); lq = QuaternionCompressor.CompressQuaternion(ref b); rq = QuaternionCompressor.CompressQuaternion(ref c);
            vx = S(p.velocity.x); vy = S(p.velocity.y); vz = S(p.velocity.z); c0 = U(p.c0); c1 = U(p.c1); c2 = U(p.c2); c3 = U(p.c3); voice = U(p.voice); flags = (ushort)p.flags;
        }
        private static ushort P(float v) => (ushort)Mathf.Clamp(Mathf.RoundToInt((v + Base) / Span * 65535f), 0, 65535);
        private static float P(ushort v) => v / 65535f * Span - Base;
        private static short A(float v) => (short)Mathf.Clamp(Mathf.RoundToInt(v * Arm), -32000, 32000);
        private static sbyte S(float v) => (sbyte)Mathf.Clamp(Mathf.RoundToInt(v * Speed), -127, 127);
        private static byte U(float v) => (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255);

        public BodyPose Read()
        {
            var p = new BodyPose { head = new Vector3(P(hx), P(hy), P(hz)), velocity = new Vector3(vx, vy, vz) / Speed, c0 = c0 / 255f, c1 = c1 / 255f, c2 = c2 / 255f, c3 = c3 / 255f, voice = voice / 255f, flags = (PoseFlags)flags };
            p.left = p.head + new Vector3(lx, ly, lz) / Arm; p.right = p.head + new Vector3(rx, ry, rz) / Arm; p.headRot = p.leftRot = p.rightRot = Quaternion.identity;
            QuaternionCompressor.DecompressQuaternion(ref p.headRot, hq); QuaternionCompressor.DecompressQuaternion(ref p.leftRot, lq); QuaternionCompressor.DecompressQuaternion(ref p.rightRot, rq); return p;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref time); s.SerializeValue(ref hx); s.SerializeValue(ref hy); s.SerializeValue(ref hz); s.SerializeValue(ref lx); s.SerializeValue(ref ly); s.SerializeValue(ref lz); s.SerializeValue(ref rx); s.SerializeValue(ref ry); s.SerializeValue(ref rz);
            s.SerializeValue(ref hq); s.SerializeValue(ref lq); s.SerializeValue(ref rq); s.SerializeValue(ref vx); s.SerializeValue(ref vy); s.SerializeValue(ref vz); s.SerializeValue(ref c0); s.SerializeValue(ref c1); s.SerializeValue(ref c2); s.SerializeValue(ref c3); s.SerializeValue(ref voice); s.SerializeValue(ref flags);
        }
    }

    /// <summary>One line of the troop board.</summary>
    public struct PlayerRow : INetworkSerializable, IEquatable<PlayerRow>
    {
        public ulong client; public byte seat; public FixedString64Bytes id; public FixedString64Bytes name; public FixedString128Bytes look; public ushort level, escapes, ping; public Status status; public bool ready, silenced; public FixedString32Bytes party;
        /// <summary>What this player voted for, counted from 1, or 0 for nothing yet. In the Night House the second is the kind of hunt, and the third how hard it gets.</summary>
        public byte mapVote, levelVote, scareVote;
        /// <summary>A monster in a hunt; one that looks like the player in seat <see cref="face"/>; an ape nobody controls; drawn to be the monster of the hunt that is about to begin, which only the host decides.</summary>
        public bool beast, masked, stray, chosen; public byte face;
        /// <summary>Which of the three monsters this player is, or would be. The host only ever writes one their level allows.</summary>
        public BeastKind kind;
        /// <summary>What they dig with and carry, how far into the mine they may go, the paint on their pickaxe (1 is the first), which official mod menus are theirs together with the backpack they have borrowed, and how their checkmates look.</summary>
        public byte pick, pack, gallery, paint, mods, mate;
        /// <summary>The backpack they called up from the Mods page and put on, counted from 1, or 0. Only the host writes it.</summary>
        public int Lent { get => mods >> 3 & 7; set => mods = (byte)(mods & 7 | (value & 7) << 3); }
        /// <summary>The backpack on their back.</summary>
        public int Bag => Lent > 0 ? Lent - 1 : pack;
        /// <summary>A monster, and looking like one.</summary>
        public bool Shows => beast && !masked;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref client); s.SerializeValue(ref seat); s.SerializeValue(ref id); s.SerializeValue(ref name); s.SerializeValue(ref look); s.SerializeValue(ref level); s.SerializeValue(ref escapes); s.SerializeValue(ref ping); s.SerializeValue(ref status); s.SerializeValue(ref ready); s.SerializeValue(ref silenced); s.SerializeValue(ref party); s.SerializeValue(ref mapVote); s.SerializeValue(ref levelVote); s.SerializeValue(ref scareVote); s.SerializeValue(ref beast); s.SerializeValue(ref masked); s.SerializeValue(ref stray); s.SerializeValue(ref chosen); s.SerializeValue(ref face); s.SerializeValue(ref kind); s.SerializeValue(ref pick); s.SerializeValue(ref pack); s.SerializeValue(ref gallery); s.SerializeValue(ref paint); s.SerializeValue(ref mods); s.SerializeValue(ref mate);
        }
        public bool Equals(PlayerRow o) => client == o.client && seat == o.seat && id == o.id && name == o.name && look == o.look && level == o.level && escapes == o.escapes && ping == o.ping && status == o.status && ready == o.ready && silenced == o.silenced && party == o.party && mapVote == o.mapVote && levelVote == o.levelVote && scareVote == o.scareVote && beast == o.beast && masked == o.masked && stray == o.stray && chosen == o.chosen && face == o.face && kind == o.kind && pick == o.pick && pack == o.pack && gallery == o.gallery && paint == o.paint && mods == o.mods && mate == o.mate;
    }

    public struct RoomInfo : INetworkSerializable, IEquatable<RoomInfo>
    {
        public FixedString32Bytes code; public bool open; public Phase phase; public MapId map; public byte difficulty; public sbyte count; public ulong leader; public GameMode mode;
        public bool Hunt => !Catalog.Resting(mode) && !Catalog.Party(mode); public bool Party => Catalog.Party(mode);
        /// <summary>This lobby is a Party Room, and people in it are choosing a game.</summary>
        public bool Hall => mode == GameMode.PartyRoom;
        /// <summary>This lobby is the Night House, and people in it are choosing a hunt.</summary>
        public bool Lair => mode == GameMode.NightHouse;
        /// <summary>A lobby where the first vote starts the clock, and where nobody has to say they are ready.</summary>
        public bool Votes => Hall || Lair;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter { s.SerializeValue(ref code); s.SerializeValue(ref open); s.SerializeValue(ref phase); s.SerializeValue(ref map); s.SerializeValue(ref difficulty); s.SerializeValue(ref count); s.SerializeValue(ref leader); s.SerializeValue(ref mode); }
        public bool Equals(RoomInfo o) => code == o.code && open == o.open && phase == o.phase && map == o.map && difficulty == o.difficulty && count == o.count && leader == o.leader && mode == o.mode;
    }

    /// <summary>What a party game is doing now, for everybody. Times are the host's clock, so all devices agree.</summary>
    public struct ContestNet : INetworkSerializable, IEquatable<ContestNet>
    {
        public Act act; public Order order; public bool said; public byte seat, round, rounds, serial; public double began; public float lasts, level; public int chances, done, home;
        public ContestNet(in ContestNews n, double now) { act = n.act; order = n.order; said = n.said; seat = n.seat; round = n.round; rounds = n.rounds; serial = n.serial; began = now - n.into; lasts = n.lasts; level = n.level; chances = n.chances; done = n.done; home = n.home; }
        public readonly float Into => NetworkManager.Singleton ? Mathf.Max(0, (float)(NetworkManager.Singleton.ServerTime.Time - began)) : 0; public readonly float Left => lasts - Into;
        public readonly int Chances(int s) => s > 0 && s < 15 ? chances >> s * 2 & 3 : 0; public readonly bool Done(int s) => s > 0 && s < 31 && (done >> s & 1) != 0; public readonly bool Home(int s) => s > 0 && s < 31 && (home >> s & 1) != 0;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter { s.SerializeValue(ref act); s.SerializeValue(ref order); s.SerializeValue(ref said); s.SerializeValue(ref seat); s.SerializeValue(ref round); s.SerializeValue(ref rounds); s.SerializeValue(ref serial); s.SerializeValue(ref began); s.SerializeValue(ref lasts); s.SerializeValue(ref level); s.SerializeValue(ref chances); s.SerializeValue(ref done); s.SerializeValue(ref home); }
        public bool Equals(ContestNet o) => act == o.act && order == o.order && said == o.said && seat == o.seat && round == o.round && rounds == o.rounds && serial == o.serial && began == o.began && lasts == o.lasts && level == o.level && chances == o.chances && done == o.done && home == o.home;
    }

    /// <summary>What kind of hunt a new lobby is for.</summary>
    public struct HuntPlan { public GameMode mode; public MapId map; public byte difficulty; }

    /// <summary>What a player says about themselves when they arrive or change something.</summary>
    public struct Introduction : INetworkSerializable
    {
        /// <summary>Shows, without giving anything away, that this really is the account it says it is. The account server can tell.</summary>
        public FixedString64Bytes proof; public FixedString64Bytes id, name; public FixedString128Bytes look; public ushort level, escapes; public FixedString32Bytes party; public BeastKind kind; public byte pick, pack, gallery, paint, mods, mate;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter { s.SerializeValue(ref proof); s.SerializeValue(ref id); s.SerializeValue(ref name); s.SerializeValue(ref look); s.SerializeValue(ref level); s.SerializeValue(ref escapes); s.SerializeValue(ref party); s.SerializeValue(ref kind); s.SerializeValue(ref pick); s.SerializeValue(ref pack); s.SerializeValue(ref gallery); s.SerializeValue(ref paint); s.SerializeValue(ref mods); s.SerializeValue(ref mate); }
        public bool Same(in Introduction o) => proof == o.proof && id == o.id && name == o.name && look == o.look && level == o.level && escapes == o.escapes && party == o.party && kind == o.kind && pick == o.pick && pack == o.pack && gallery == o.gallery && paint == o.paint && mods == o.mods && mate == o.mate;
    }

    /// <summary>One clump of the mine: which ore it is and how many lumps are left. None left means it is gone until it grows back.</summary>
    public struct VeinNet : INetworkSerializable, IEquatable<VeinNet>
    {
        public byte ore, left;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter { s.SerializeValue(ref ore); s.SerializeValue(ref left); }
        public bool Equals(VeinNet o) => ore == o.ore && left == o.left;
    }

    /// <summary>One chess board: who sits where, and the game as text.</summary>
    public struct BoardNet : INetworkSerializable, IEquatable<BoardNet>
    {
        /// <summary>The seats of both players, 0 for an empty chair and <see cref="Caretaker"/> for the one who is always there.</summary>
        public byte white, black; public const byte Caretaker = 255;
        public ChessEnd end; public sbyte winner; /// <summary>Who would like to call it a draw: 1 for white, 2 for black.</summary>
        public byte offer; public FixedString128Bytes game;
        public byte Who(int side) => side == 0 ? white : black;
        public bool Full => white != 0 && black != 0;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter { s.SerializeValue(ref white); s.SerializeValue(ref black); s.SerializeValue(ref end); s.SerializeValue(ref winner); s.SerializeValue(ref offer); s.SerializeValue(ref game); }
        public bool Equals(BoardNet o) => white == o.white && black == o.black && end == o.end && winner == o.winner && offer == o.offer && game == o.game;
    }

    public struct EntityNet : INetworkSerializable, IEquatable<EntityNet>
    {
        public ushort id; public EntityKind kind; public Vector3 pos, size; public float yaw, turn; public short state, index; public int value;
        public EntityNet(Entity e) { id = (ushort)e.id; kind = e.kind; pos = e.pos; size = e.size; yaw = e.yaw; turn = e.turn; state = (short)e.state; index = (short)e.index; value = e.value; }
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter { s.SerializeValue(ref id); s.SerializeValue(ref kind); s.SerializeValue(ref pos); s.SerializeValue(ref size); s.SerializeValue(ref yaw); s.SerializeValue(ref turn); s.SerializeValue(ref state); s.SerializeValue(ref index); s.SerializeValue(ref value); }
        public bool Equals(EntityNet o) => id == o.id && kind == o.kind && pos == o.pos && size == o.size && yaw == o.yaw && turn == o.turn && state == o.state && index == o.index && value == o.value;
    }

    public struct ItemNet : INetworkSerializable, IEquatable<ItemNet>
    {
        public ushort id; public ItemKind kind; public ItemState state; public byte by, hand; public Vector3 pos, from, vel; public float yaw;
        /// <summary>Only for a piece of somebody: which, whose, how they were painted, and which part of it is in the hand. For ore and backpacks, whose says which one it is.</summary>
        public Piece piece; public byte whose, part; public ushort fur, remains;
        /// <summary>Only for what a blade left: whether somebody can be called back from it, and every cut it has.</summary>
        public bool main; public byte cuts; private ulong c0, c1, c2, c3, c4, c5, c6;
        private ulong this[int i] { readonly get => i switch { 0 => c0, 1 => c1, 2 => c2, 3 => c3, 4 => c4, 5 => c5, _ => c6 }; set { switch (i) { case 0: c0 = value; break; case 1: c1 = value; break; case 2: c2 = value; break; case 3: c3 = value; break; case 4: c4 = value; break; case 5: c5 = value; break; default: c6 = value; break; } } }
        public readonly ulong[] Code() { var o = new ulong[Mathf.Min(cuts, 7)]; for (int i = 0; i < o.Length; i++) o[i] = this[i]; return o; }
        /// <summary>Which part of a body it is.</summary>
        public readonly Fragment Shape => piece == Piece.Sliced ? Fragment.Of(Code()) : Fragment.Of(piece);
        public ItemNet(Item i) { id = (ushort)i.id; kind = i.kind; state = i.state; by = (byte)i.by; hand = (byte)i.hand; pos = i.pos; from = i.from; vel = i.vel; yaw = i.yaw; bool b = kind == ItemKind.Body; piece = b ? i.piece : 0; whose = (byte)(b || Loot.Is(kind) ? i.whose : 0); part = (byte)(b ? i.part : 0); fur = (ushort)(b ? i.fur : 0); remains = (ushort)(b ? i.remains : 0); main = b && i.main; cuts = 0; c0 = c1 = c2 = c3 = c4 = c5 = c6 = 0; if (b && i.piece == Piece.Sliced && i.code != null) { cuts = (byte)Mathf.Min(7, i.code.Length); for (int k = 0; k < cuts; k++) this[k] = i.code[k]; } }
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter { s.SerializeValue(ref id); s.SerializeValue(ref kind); s.SerializeValue(ref state); s.SerializeValue(ref by); s.SerializeValue(ref hand); s.SerializeValue(ref pos); s.SerializeValue(ref from); s.SerializeValue(ref vel); s.SerializeValue(ref yaw); if (Loot.Is(kind)) { s.SerializeValue(ref whose); return; } if (kind != ItemKind.Body) return; s.SerializeValue(ref piece); s.SerializeValue(ref whose); s.SerializeValue(ref part); s.SerializeValue(ref fur); s.SerializeValue(ref remains); if (piece != Piece.Sliced) return; s.SerializeValue(ref main); s.SerializeValue(ref cuts); if (cuts > 7) cuts = 7; for (int k = 0; k < cuts; k++) { ulong c = this[k]; s.SerializeValue(ref c); this[k] = c; } }
        public bool Equals(ItemNet o) => id == o.id && kind == o.kind && state == o.state && by == o.by && hand == o.hand && pos == o.pos && from == o.from && vel == o.vel && yaw == o.yaw && piece == o.piece && whose == o.whose && part == o.part && fur == o.fur && remains == o.remains && main == o.main && cuts == o.cuts && c0 == o.c0 && c1 == o.c1 && c2 == o.c2 && c3 == o.c3 && c4 == o.c4 && c5 == o.c5 && c6 == o.c6;
    }

    public struct GoalNet : INetworkSerializable, IEquatable<GoalNet>
    {
        public FixedString128Bytes title; public FixedString512Bytes hint; public byte done, total, stage;
        public GoalNet(Objective o) { title = new FixedString128Bytes(o.title ?? ""); hint = new FixedString512Bytes(o.hint ?? ""); done = (byte)o.done; total = (byte)o.total; stage = (byte)o.stage; }
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter { s.SerializeValue(ref title); s.SerializeValue(ref hint); s.SerializeValue(ref done); s.SerializeValue(ref total); s.SerializeValue(ref stage); }
        public bool Equals(GoalNet o) => title == o.title && hint == o.hint && done == o.done && total == o.total && stage == o.stage;
    }

    public struct ResultNet : INetworkSerializable
    {
        public byte seat; public FixedString64Bytes name; public bool escaped, beast; public ushort coins, xp, rescues, shards, kills;
        public ResultNet(ResultRow r) { seat = (byte)r.pid; name = new FixedString64Bytes(r.name ?? ""); escaped = r.escaped; coins = (ushort)r.coins; xp = (ushort)r.xp; rescues = (ushort)r.rescues; shards = (ushort)r.shards; beast = r.beast; kills = (ushort)r.kills; }
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter { s.SerializeValue(ref seat); s.SerializeValue(ref name); s.SerializeValue(ref escaped); s.SerializeValue(ref coins); s.SerializeValue(ref xp); s.SerializeValue(ref rescues); s.SerializeValue(ref shards); s.SerializeValue(ref beast); s.SerializeValue(ref kills); }
    }
}
