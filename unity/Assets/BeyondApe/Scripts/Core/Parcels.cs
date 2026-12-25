using System;

namespace BeyondApe.Core
{
    /// <summary>What a packet between two players is for.</summary>
    public enum Parcel : byte { None, Hello, Welcome, Bye, Ping, Pong, Sure, SureMore, Loose, LoosePart, Newest, NewestPart }

    /// <summary>
    /// One side of a connection between two players over a service that carries packets of 1170 bytes at the most.
    /// Longer messages are cut up here and put back together on the other side. Every packet carries the number of the connection it belongs to,
    /// so that what is still on its way from an earlier visit is never taken for something new.
    /// </summary>
    public sealed class Parcels
    {
        /// <summary>The longest packet the service takes, and what is left of it for the message.</summary>
        public const int Longest = 1170, Head = 4, PartHead = 8;
        /// <summary>Longer messages than these are not something the game sends.</summary>
        public const int MostSure = 4 << 20, MostParts = 8;

        /// <summary>Send this packet. The array is used again right after.</summary>
        public delegate bool Post(byte[] packet, int length, bool sure);

        /// <summary>The number of this connection.</summary>
        public readonly byte life;
        private readonly byte[] box = new byte[Longest];
        private ushort number, newest; private bool any;
        private byte[] sure = new byte[4096]; private int sureLength;
        private readonly Half[] halves = { new Half(), new Half(), new Half(), new Half() }; private int nextHalf;

        /// <summary>A message of which some parts are still missing.</summary>
        private sealed class Half { public bool used; public ushort number; public int parts, got, last; public uint have; public readonly byte[] data = new byte[MostParts * (Longest - PartHead)]; }

        public Parcels(byte life) { this.life = life; }

        public static Parcel KindOf(byte[] p, int n) => n >= 2 && p[0] <= (byte)Parcel.NewestPart ? (Parcel)p[0] : Parcel.None;
        /// <summary>Is a later than b? The numbers start over at 65536.</summary>
        public static bool Later(ushort a, ushort b) => a != b && (ushort)(a - b) < 32768;

        /// <summary>A packet without a message: a greeting, or a ping with the time it was sent.</summary>
        public bool Note(Parcel kind, uint value, bool isSure, Post post)
        {
            box[0] = (byte)kind; box[1] = life; box[2] = box[3] = 0; Put(4, value); return post(box, 8, isSure);
        }
        public static uint NoteOf(byte[] p, int n) => n < 8 ? 0 : (uint)(p[4] | p[5] << 8 | p[6] << 16 | p[7] << 24);

        /// <summary>Send a message. Sure ones arrive, in order. Of the others some get lost, and of those that only matter while they are new, late ones are dropped.</summary>
        public bool Send(ArraySegment<byte> m, bool isSure, bool onlyNewest, Post post)
        {
            if (isSure)
            {
                if (m.Count > MostSure) return false; int at = 0;
                do
                {
                    int n = Math.Min(m.Count - at, Longest - Head); bool more = at + n < m.Count; box[0] = (byte)(more ? Parcel.SureMore : Parcel.Sure); box[1] = life; box[2] = box[3] = 0;
                    if (n > 0) Buffer.BlockCopy(m.Array, m.Offset + at, box, Head, n); if (!post(box, Head + n, true)) return false; at += n;
                }
                while (at < m.Count);
                return true;
            }
            number++;
            if (m.Count <= Longest - Head)
            {
                box[0] = (byte)(onlyNewest ? Parcel.Newest : Parcel.Loose); box[1] = life; box[2] = (byte)number; box[3] = (byte)(number >> 8);
                if (m.Count > 0) Buffer.BlockCopy(m.Array, m.Offset, box, Head, m.Count); return post(box, Head + m.Count, false);
            }
            int size = Longest - PartHead, parts = (m.Count + size - 1) / size; if (parts > MostParts) return false; bool ok = true;
            for (int i = 0; i < parts; i++)
            {
                int n = Math.Min(m.Count - i * size, size); box[0] = (byte)(onlyNewest ? Parcel.NewestPart : Parcel.LoosePart); box[1] = life; box[2] = (byte)number; box[3] = (byte)(number >> 8); box[4] = (byte)i; box[5] = (byte)parts; box[6] = box[7] = 0;
                Buffer.BlockCopy(m.Array, m.Offset + i * size, box, PartHead, n); ok &= post(box, PartHead + n, false);
            }
            return ok;
        }

        /// <summary>
        /// A packet has arrived. True when that completes a message, which is only good until the next packet.
        /// Whatever the other side sends, this never reads or writes outside its own arrays.
        /// </summary>
        public bool Take(byte[] p, int n, out ArraySegment<byte> message)
        {
            message = default; Parcel k = KindOf(p, n); if (n > Longest || n < Head || p[1] != life) return false; ushort num = (ushort)(p[2] | p[3] << 8);
            switch (k)
            {
                case Parcel.Sure: case Parcel.SureMore:
                {
                    int more = n - Head; if (k == Parcel.Sure && sureLength == 0) { message = new ArraySegment<byte>(p, Head, more); return true; }
                    if (sureLength < 0 || sureLength + more > MostSure) { sureLength = k == Parcel.Sure ? 0 : -1; return false; } // far too long: skip it to its end
                    if (sureLength + more > sure.Length) Array.Resize(ref sure, Math.Max(sure.Length * 2, sureLength + more));
                    Buffer.BlockCopy(p, Head, sure, sureLength, more); sureLength += more; if (k == Parcel.SureMore) return false;
                    message = new ArraySegment<byte>(sure, 0, sureLength); sureLength = 0; return true;
                }
                case Parcel.Loose: message = new ArraySegment<byte>(p, Head, n - Head); return true;
                case Parcel.Newest: if (any && !Later(num, newest)) return false; any = true; newest = num; message = new ArraySegment<byte>(p, Head, n - Head); return true;
                case Parcel.LoosePart: case Parcel.NewestPart:
                {
                    if (n <= PartHead) return false; int i = p[4], parts = p[5], size = Longest - PartHead, bytes = n - PartHead; if (parts < 2 || parts > MostParts || i >= parts || i < parts - 1 && bytes != size) return false;
                    bool onlyNewest = k == Parcel.NewestPart; if (onlyNewest && any && !Later(num, newest)) return false;
                    Half h = null; foreach (Half x in halves) if (x.used && x.number == num && x.parts == parts) h = x;
                    if (h == null) { h = halves[nextHalf]; nextHalf = (nextHalf + 1) % halves.Length; h.used = true; h.number = num; h.parts = parts; h.got = 0; h.have = 0; h.last = 0; }
                    if ((h.have & 1u << i) != 0) return false; h.have |= 1u << i; h.got++; if (i == parts - 1) h.last = bytes; Buffer.BlockCopy(p, PartHead, h.data, i * size, bytes); if (h.got < parts) return false;
                    h.used = false; if (onlyNewest) { any = true; newest = num; } message = new ArraySegment<byte>(h.data, 0, (parts - 1) * size + h.last); return true;
                }
                default: return false;
            }
        }
        private void Put(int at, uint v) { box[at] = (byte)v; box[at + 1] = (byte)(v >> 8); box[at + 2] = (byte)(v >> 16); box[at + 3] = (byte)(v >> 24); }
    }
}
