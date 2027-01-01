using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>
    /// Finds lobbies on the same Wi-Fi by their code, for playing without an online service.
    /// Every host answers "who has this code?" questions sent to the whole network.
    /// </summary>
    public sealed class Lan : IDisposable
    {
        public struct Found { public string address, code; public uint token; public ushort port; public int count; public bool open, busy; public Core.GameMode mode; public Core.MapId map; }
        private const int Port = 47787; private const string Ask = "BEYONDAPE2?", Tell = "BEYONDAPE2!";

        private Socket ears; private readonly byte[] buffer = new byte[512];
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject wifiLock;
#endif
        /// <summary>Tells this device's own answer from everybody else's.</summary>
        public readonly uint token = (uint)Guid.NewGuid().GetHashCode() | 1;
        /// <summary>What to answer. Null while there is nothing to join.</summary>
        public Func<Found?> Describe;

        /// <summary>Start answering questions about this device's lobby.</summary>
        public void Listen()
        {
            if (ears != null) return;
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                // Android drops broadcast packets unless an app says it wants them.
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity")) using (var app = activity.Call<AndroidJavaObject>("getApplicationContext")) using (var wifi = app.Call<AndroidJavaObject>("getSystemService", "wifi"))
                { wifiLock = wifi.Call<AndroidJavaObject>("createMulticastLock", "BeyondApe"); wifiLock.Call("setReferenceCounted", false); wifiLock.Call("acquire"); }
#endif
                ears = Open(Port);
            }
            catch (Exception e) when (e is SocketException || e is AndroidJavaException) { Debug.LogWarning("Other headsets on this Wi-Fi will not find this lobby by code. " + e.Message); ears?.Close(); ears = null; }
        }
        private static Socket Open(int port) { var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { EnableBroadcast = true, Blocking = false }; s.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); s.Bind(new IPEndPoint(IPAddress.Any, port)); return s; }

        /// <summary>Answer whatever has arrived. Called every frame.</summary>
        public void Poll()
        {
            if (ears == null) return;
            for (int k = 0; k < 16; k++)
            {
                if (!Read(ears, out string s, out IPEndPoint who)) return;
                if (!s.StartsWith(Ask, StringComparison.Ordinal)) continue;
                Found? f = Describe?.Invoke(); if (f == null) continue; string code = s.Substring(Ask.Length); Found v = f.Value;
                if (code == "*" ? v.open && !v.busy && v.count < Core.Catalog.MaxPlayers : code == v.code) Send(ears, $"{Tell}{v.code}|{v.port}|{v.count}|{(v.open ? 1 : 0)}|{(v.busy ? 1 : 0)}|{(int)v.mode}|{(int)v.map}|{token}", who);
            }
        }
        private bool Read(Socket s, out string text, out IPEndPoint from)
        {
            text = null; from = null; EndPoint e = new IPEndPoint(IPAddress.Any, 0);
            try { if (s.Available <= 0) return false; int n = s.ReceiveFrom(buffer, ref e); text = Encoding.ASCII.GetString(buffer, 0, n); from = (IPEndPoint)e; return true; }
            catch (SocketException x) when (x.SocketErrorCode == SocketError.WouldBlock) { return false; }
            catch (SocketException) { text = ""; from = new IPEndPoint(IPAddress.Loopback, 0); return true; } // Windows reports a previous send that nobody was listening for
        }
        private static void Send(Socket s, string text, IPEndPoint to) { try { s.SendTo(Encoding.ASCII.GetBytes(text), to); } catch (SocketException) { /* that network card has no way out */ } }

        /// <summary>Ask the network for a code, or "*" for any public lobby with room.</summary>
        public async Task<List<Found>> Seek(string code, float seconds = 0.9f)
        {
            var found = new List<Found>(); Socket mouth; try { mouth = Open(0); } catch (SocketException) { return found; }
            try
            {
                var to = new List<IPEndPoint> { new IPEndPoint(IPAddress.Broadcast, Port), new IPEndPoint(IPAddress.Loopback, Port) };
                try
                {
                    foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == OperationalStatus.Up) foreach (UnicastIPAddressInformation a in n.GetIPProperties().UnicastAddresses)
                        if (a.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address) && a.IPv4Mask != null) { byte[] ip = a.Address.GetAddressBytes(), m = a.IPv4Mask.GetAddressBytes(); for (int i = 0; i < 4; i++) ip[i] |= (byte)~m[i]; to.Add(new IPEndPoint(new IPAddress(ip), Port)); }
                }
                catch (Exception e) when (e is NetworkInformationException || e is NotImplementedException || e is PlatformNotSupportedException) { /* the general broadcast still goes out */ }
                float end = Time.realtimeSinceStartup + seconds, again = 0;
                while (Time.realtimeSinceStartup < end && !(code != "*" && found.Count > 0))
                {
                    if (Time.realtimeSinceStartup >= again) { again = Time.realtimeSinceStartup + 0.25f; foreach (IPEndPoint e in to) Send(mouth, Ask + code, e); }
                    while (Read(mouth, out string s, out IPEndPoint who))
                    {
                        if (!s.StartsWith(Tell, StringComparison.Ordinal)) continue; string[] p = s.Substring(Tell.Length).Split('|'); if (p.Length < 7 || !ushort.TryParse(p[1], out ushort port) || !int.TryParse(p[2], out int n) || !byte.TryParse(p[5], out byte mode) || mode >= Core.Catalog.Modes.Length || !byte.TryParse(p[6], out byte map) || !Enum.IsDefined(typeof(Core.MapId), map)) continue;
                        uint from = 0; if (p.Length > 7) uint.TryParse(p[7], out from); if (from == token) continue;
                        if (code != "*" && p[0] != code || found.Exists(f => f.code == p[0])) continue; found.Add(new Found { address = who.Address.ToString(), code = Core.Words.Code(p[0]), token = from, port = port, count = n, open = p[3] == "1", busy = p[4] == "1", mode = (Core.GameMode)mode, map = (Core.MapId)map });
                    }
                    await Task.Yield();
                }
            }
            finally { mouth.Close(); }
            return found;
        }

        public void Dispose()
        {
            ears?.Close(); ears = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            wifiLock?.Call("release"); wifiLock?.Dispose(); wifiLock = null;
#endif
        }
    }
}
