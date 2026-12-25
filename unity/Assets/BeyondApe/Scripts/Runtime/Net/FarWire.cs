using System;
using System.Collections.Generic;
using BeyondApe.Core;
using Unity.Netcode;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// Netcode's connection between players who are not on the same network. The online service finds a way from one to the other, straight through both routers or through its own computers, and carries packets.
    /// Everything on top of that is here: greeting and goodbye, long messages, how long a packet takes, and noticing that somebody is gone.
    /// </summary>
    public sealed class FarWire : NetworkTransport
    {
        /// <summary>Seconds without an answer to a knock, seconds without a word from somebody who was there, and how long a goodbye gets to arrive.</summary>
        public const float KnockFor = 14, QuietFor = 15, Linger = 1.5f;
        private const int MostPeers = 24; private const int MostWaiting = 8000;

        private sealed class Peer
        {
            public ulong id; public string who; public Parcels box; public Parcels.Post post; public bool up; public float quiet, pingAt, trip = 90; public readonly Queue<byte[]> waiting = new Queue<byte[]>();
        }
        private readonly Dictionary<string, Peer> byName = new Dictionary<string, Peer>(); private readonly Dictionary<ulong, Peer> byId = new Dictionary<ulong, Peer>(); private readonly List<Peer> all = new List<Peer>();
        private readonly Queue<(NetworkEvent what, ulong id)> news = new Queue<(NetworkEvent, ulong)>(); private readonly List<(string who, string door, float at)> leaving = new List<(string, string, float)>();
        private readonly byte[] buffer = new byte[Parcels.Longest]; private OnlineService service; private string door = "", host; private bool hidden, up, serving; private ulong last; private static byte lives;

        public override ulong ServerClientId => 0;
        /// <summary>The host closed the lobby properly, so there is no point in looking for it.</summary>
        public bool Farewell { get; private set; }
        /// <summary>The door this side listens at, or knocks at.</summary>
        public string Door => door;

        /// <summary>The next StartHost lets players in here.</summary>
        public void Open(OnlineService s, bool hide) { service = s; door = "ape" + Guid.NewGuid().ToString("N").Substring(0, 20); host = null; hidden = hide; }
        /// <summary>The next StartClient goes there.</summary>
        public void Aim(OnlineService s, Listing there) { service = s; door = there.door; host = there.owner; hidden = there.open; }
        /// <summary>Whether connections from now on hide where players are.</summary>
        public void Hide(bool on) { hidden = on; if (up && serving) service.Listen(door, on); }

        public override void Initialize(NetworkManager networkManager = null) { }
        public override bool StartServer()
        {
            if (service == null || !service.SignedIn) return false; Begin(true); service.Listen(door, hidden); return true;
        }
        public override bool StartClient()
        {
            if (service == null || !service.SignedIn || string.IsNullOrEmpty(host) || string.IsNullOrEmpty(door)) return false;
            Begin(false); leaving.RemoveAll(l => l.who == host && l.door == door); service.Dial(host, door, hidden); if (lives == 0) lives = (byte)UnityEngine.Random.Range(1, 200); lives = (byte)(lives % 250 + 1); Peer p = Add(host, 0, lives); p.box.Note(Parcel.Hello, 0, true, p.post); return true;
        }
        private void Begin(bool asHost) { Clear(); up = true; serving = asHost; Farewell = false; last = 0; service.Closed -= Closed; service.Closed += Closed; }
        private void Clear() { byName.Clear(); byId.Clear(); all.Clear(); news.Clear(); }

        private Peer Add(string who, ulong id, byte life)
        {
            var p = new Peer { who = who, id = id, box = new Parcels(life) }; p.post = (b, n, sure) => Out(p, b, n, sure); byName[who] = p; byId[id] = p; all.Add(p); return p;
        }
        private void Remove(Peer p) { all.Remove(p); byId.Remove(p.id); if (byName.TryGetValue(p.who, out Peer q) && q == p) byName.Remove(p.who); }
        /// <summary>That one is gone, and Netcode has to know.</summary>
        private void Lose(Peer p, DisconnectEvents why)
        {
            if (!all.Contains(p)) return; Remove(p); SetDisconnectEvent(why); news.Enqueue((NetworkEvent.Disconnect, p.id));
        }

        // ================================================================================================ sending
        private bool Out(Peer p, byte[] b, int n, bool sure)
        {
            if (!sure) return p.waiting.Count == 0 && service.Send(p.who, door, b, n, false);
            if (p.waiting.Count == 0 && service.Send(p.who, door, b, n, true)) return true;
            var copy = new byte[n]; Buffer.BlockCopy(b, 0, copy, 0, n); p.waiting.Enqueue(copy); return true; // the service is full right now. What has to arrive waits here, in order
        }
        public override void Send(ulong clientId, ArraySegment<byte> payload, NetworkDelivery delivery)
        {
            if (!up || !byId.TryGetValue(clientId, out Peer p) || !p.up) return;
            p.box.Send(payload, delivery != NetworkDelivery.Unreliable && delivery != NetworkDelivery.UnreliableSequenced, delivery == NetworkDelivery.UnreliableSequenced, p.post);
        }

        // ================================================================================================ receiving
        public override NetworkEvent PollEvent(out ulong clientId, out ArraySegment<byte> payload, out float receiveTime)
        {
            clientId = 0; payload = default; receiveTime = Time.realtimeSinceStartup;
            for (; ; )
            {
                if (news.Count > 0) { (NetworkEvent what, ulong id) = news.Dequeue(); clientId = id; return what; }
                if (!up || !service.Receive(buffer, out int n, out string who)) return NetworkEvent.Nothing;
                Parcel k = Parcels.KindOf(buffer, n); byName.TryGetValue(who, out Peer p);
                if (k == Parcel.Hello && serving) { Greet(who, p, buffer[1]); continue; }
                if (p == null || k == Parcel.None || buffer[1] != p.box.life) continue; p.quiet = 0;
                switch (k)
                {
                    case Parcel.Welcome: if (!serving && !p.up) { p.up = true; news.Enqueue((NetworkEvent.Connect, p.id)); } break;
                    case Parcel.Bye: if (!serving) Farewell = true; Lose(p, DisconnectEvents.ClosedByRemote); service.Hang(p.who, door); break;
                    case Parcel.Ping: p.box.Note(Parcel.Pong, Parcels.NoteOf(buffer, n), false, p.post); break;
                    case Parcel.Pong: { uint ms = Now - Parcels.NoteOf(buffer, n); if (ms < 5000) p.trip = Mathf.Lerp(p.trip, ms, 0.25f); break; }
                    default: if (p.up && p.box.Take(buffer, n, out payload)) { clientId = p.id; return NetworkEvent.Data; } break;
                }
            }
        }
        /// <summary>Somebody knocked. If they were here before, that visit is over.</summary>
        private void Greet(string who, Peer before, byte life)
        {
            if (before != null) { if (before.box.life == life) return; Lose(before, DisconnectEvents.Disconnected); }
            if (all.Count >= MostPeers) { service.Hang(who, door); return; }
            leaving.RemoveAll(l => l.who == who && l.door == door); Peer p = Add(who, ++last, life); p.up = true; p.box.Note(Parcel.Welcome, 0, true, p.post); news.Enqueue((NetworkEvent.Connect, p.id));
        }
        private void Closed(string who, string at) { if (up && at == door && byName.TryGetValue(who, out Peer p)) Lose(p, p.up ? DisconnectEvents.ClosedByRemote : DisconnectEvents.MaxConnectionAttempts); }

        private static uint Now => (uint)(Time.realtimeSinceStartupAsDouble * 1000);
        public override ulong GetCurrentRtt(ulong clientId) => byId.TryGetValue(clientId, out Peer p) ? (ulong)p.trip : 0;

        // ================================================================================================ every frame
        protected override void OnEarlyUpdate() { if (up) service.Tick(); }
        protected override void OnPostLateUpdate()
        {
            if (!up) return; float dt = Mathf.Min(Time.unscaledDeltaTime, 0.25f); // a long frame of our own is not their silence
            for (int i = all.Count - 1; i >= 0; i--)
            {
                Peer p = all[i]; p.quiet += dt; while (p.waiting.Count > 0 && service.Send(p.who, door, p.waiting.Peek(), p.waiting.Peek().Length, true)) p.waiting.Dequeue();
                if (p.quiet > (p.up ? QuietFor : KnockFor) || p.waiting.Count > MostWaiting) { Peer lost = p; Lose(lost, lost.up ? DisconnectEvents.ProtocolTimeout : DisconnectEvents.MaxConnectionAttempts); service.Hang(lost.who, door); continue; }
                if (p.up && (p.pingAt -= dt) <= 0) { p.pingAt = 1; p.box.Note(Parcel.Ping, Now, false, p.post); }
            }
            service.Tick();
        }
        private void Update()
        {
            OnlineService s = service ?? OnlineService.Available; if (s == null || OnlineService.Off) return; if (!up) s.Tick();
            for (int i = leaving.Count - 1; i >= 0; i--) if (Time.realtimeSinceStartup > leaving[i].at) { s.Hang(leaving[i].who, leaving[i].door); leaving.RemoveAt(i); }
        }

        // ================================================================================================ leaving
        /// <summary>Say goodbye, and hang up a little later so that this and whatever was said before it still arrive.</summary>
        private void Part(Peer p) { p.box.Note(Parcel.Bye, 0, true, p.post); leaving.Add((p.who, door, Time.realtimeSinceStartup + Linger)); Remove(p); }
        public override void DisconnectRemoteClient(ulong clientId) { if (up && byId.TryGetValue(clientId, out Peer p)) Part(p); }
        public override void DisconnectLocalClient() { if (up && !serving && byId.TryGetValue(0, out Peer p)) Part(p); }
        public override void Shutdown()
        {
            if (!up) return; for (int i = all.Count - 1; i >= 0; i--) Part(all[i]); if (serving) service.Deaf(); service.Closed -= Closed; up = false; Clear();
        }
        private void OnDestroy() { if (service != null) service.Closed -= Closed; }
    }
}
