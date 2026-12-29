using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>The online service said no, in words a player can use.</summary>
    public sealed class OnlineException : Exception { public OnlineException(string why) : base(why) { } }

    /// <summary>The five values that tell the online service which game this is. They are made on Epic's developer site and typed into Beyond Ape > Online Play.</summary>
    [Serializable]
    public sealed class OnlineKeys
    {
        public string product = "", sandbox = "", deployment = "", client = "", secret = "";
        /// <summary>The file they are kept in, under Resources. It is left out of the project's shared history on purpose.</summary>
        public const string File = "OnlineKeys";
        public bool Complete => Ok(product) && Ok(sandbox) && Ok(deployment) && Ok(client) && Ok(secret);
        private static bool Ok(string s) => !string.IsNullOrWhiteSpace(s) && s.Length <= 64;
        /// <summary>The keys of this copy of the game, or null when nobody has filled them in.</summary>
        public static OnlineKeys Load()
        {
            var t = Resources.Load<TextAsset>(File); if (!t) return null;
            try { OnlineKeys k = JsonUtility.FromJson<OnlineKeys>(t.text); return k != null && k.Complete ? k : null; } catch (ArgumentException) { return null; }
        }
    }

    /// <summary>
    /// What lobbies need from a service on the internet: who am I, which lobbies are there, and carry this packet to that player.
    /// The game talks to nothing but this. BeyondApe.Epic does it with Epic Online Services once its files are in the project.
    /// </summary>
    public abstract class OnlineService
    {
        /// <summary>The service this copy of the game was built with, or null when there is none.</summary>
        public static OnlineService Available { get; set; }
        /// <summary>In the Editor: stay on this Wi-Fi. Two copies on one computer are the same player to the online service, so they can only meet like this.</summary>
        public const string OffKey = "BeyondApe.WifiOnly";
#if UNITY_EDITOR
        public static bool Off => UnityEditor.EditorPrefs.GetBool(OffKey, false);
#else
        public static bool Off => false;
#endif
        /// <summary>Makes the service for these keys. Null while its files are not in the project.</summary>
        public static Func<OnlineKeys, OnlineService> Maker { get; set; }
        /// <summary>What this copy of the game lacks for internet play, in a few words, or null when it has everything.</summary>
        public static string Lacks => Off ? "\u201CPlay On This Wi-Fi Only\u201D is ticked in Unity." : Maker == null ? "This copy was made without Epic\u2019s files." : OnlineKeys.Load() == null ? "This copy was made without the online keys." : null;

        public abstract bool SignedIn { get; }
        /// <summary>This player's name at the service. The same one every time on this device.</summary>
        public abstract string Me { get; }
        /// <summary>Sign in without asking the player for anything. Null when that worked, or else why not.</summary>
        public abstract Task<string> SignIn(string name);
        /// <summary>Lets the service do its work. Every frame, on the main thread.</summary>
        public abstract void Tick();
        /// <summary>The game is closing: say goodbye and let go of everything.</summary>
        public abstract void Close();
        /// <summary>The headset was taken off, or put on again.</summary>
        public virtual void Asleep(bool asleep) { }

        // ---- lobbies
        /// <summary>Lobbies with this key, or public ones for this kind of round, or all public ones.</summary>
        /// <exception cref="OnlineException">The service could not be asked.</exception>
        public abstract Task<List<Listing>> Find(string key, GameMode? mode);
        /// <summary>Put this player's lobby on the service, or bring it up to date. Null when that worked, or else why not.</summary>
        public abstract Task<string> Show(Listing l);
        /// <summary>Take this player's lobby off the service.</summary>
        public abstract Task Hide();

        // ---- packets
        /// <summary>Let players in who knock at this door. Hidden connections go through the service's own computers, so that nobody learns where anybody is.</summary>
        public abstract void Listen(string door, bool hidden);
        public abstract void Deaf();
        /// <summary>Get ready to talk to the player behind that door.</summary>
        public abstract void Dial(string who, string door, bool hidden);
        /// <summary>False when it can't be sent right now.</summary>
        public abstract bool Send(string who, string door, byte[] packet, int length, bool sure);
        /// <summary>The next packet that has arrived, or false when there is none.</summary>
        public abstract bool Receive(byte[] into, out int length, out string who);
        public abstract void Hang(string who, string door);
        /// <summary>A connection is gone for good: who was on the other side, and at which door.</summary>
        public event Action<string, string> Closed;
        protected void Gone(string who, string door) => Closed?.Invoke(who, door);
    }
}
