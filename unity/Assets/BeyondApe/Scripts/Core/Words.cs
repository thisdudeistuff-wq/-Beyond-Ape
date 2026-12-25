using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

// Nothing in this file may use UnityEngine: the account server is built from the same file.
namespace BeyondApe.Core
{
    /// <summary>Small deterministic random source, so an expedition can be replayed from its seed.</summary>
    public sealed class Rng
    {
        private uint a;
        public Rng(int seed) { a = unchecked((uint)seed); }
        public float Next()
        {
            unchecked
            {
                a += 0x6d2b79f5u;
                uint t = (a ^ (a >> 15)) * (1u | a);
                t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
                return (float)((t ^ (t >> 14)) / 4294967296.0) * 0.9999999f;
            }
        }
        public void Shuffle<T>(List<T> a) { for (int i = a.Count - 1; i > 0; i--) { int j = Range(i + 1); (a[i], a[j]) = (a[j], a[i]); } }
        public int Range(int n) => Math.Min(n - 1, (int)(Next() * n));
    }

    /// <summary>Cleans whatever players type before anybody else sees it.</summary>
    public static class Words
    {
        private static readonly Regex Bad = new Regex(@"(n[i1!]gg|f[a@]gg?[o0]t|k[i1]ke|sp[i1]c\b|ch[i1]nk|tr[a@]nny|r[e3]t[a@]rd|n[a@]z[i1]|h[i1]tl[e3]r|r[a@]p[e3]|c[u]nt|f[u]ck|sh[i1]t|b[i1]tch|wh[o0]re|p[e3]d[o0])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private const string CodeLetters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

        public static bool Rude(string s) => Bad.IsMatch(Regex.Replace(s ?? "", @"[ _.\-]", ""));

        /// <summary>Lobby codes are 3 to 8 letters or digits.</summary>
        public static string Code(string s)
        {
            var b = new StringBuilder();
            foreach (char c in (s ?? "").ToUpperInvariant()) if (((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) && b.Length < Wares.CodeMax) b.Append(c);
            return b.ToString();
        }
        public static bool CodeAllowed(string code) => code.Length >= 3 && !Bad.IsMatch(code);

        /// <summary>A tidy name, or null when it is empty or rude.</summary>
        public static string Name(string s)
        {
            string n; try { n = (s ?? "").Normalize(NormalizationForm.FormKC); } catch (ArgumentException) { return null; }
            n = Regex.Replace(n, @"[^\p{L}\p{N} _.\-]", ""); n = Regex.Replace(n, @"\s+", " ").Trim();
            if (n.Length > Wares.NameMax) n = n.Substring(0, Wares.NameMax).Trim();
            return n.Length == 0 || Rude(n) ? null : n;
        }
        public static string NewCode(Rng r, int n = 4)
        {
            for (;;) { var b = new StringBuilder(); for (int i = 0; i < n; i++) b.Append(CodeLetters[r.Range(CodeLetters.Length)]); string c = b.ToString(); if (CodeAllowed(c)) return c; }
        }
        /// <summary>What to tell somebody who asked for a lobby and is the first one there.</summary>
        /// <param name="offline">Why nobody can come over the internet, or nothing when they can.</param>
        public static string Nobody(string code, string offline) => offline == null ? $"Nobody is in {code} yet, so you opened it. Friends need the same version of the game." : $"Nobody else is in {code}. {offline}";
        /// <summary>The code a group meets at when the lobby with this one is gone. Everybody works out the same.</summary>
        public static string After(string code) { int seed = 17; foreach (char c in code) seed = unchecked(seed * 31 + c); return NewCode(new Rng(seed)); }
        /// <summary>What a lobby is listed under. Somebody who knows the code can work it out, but nobody can read the code of a private lobby from it.</summary>
        public static string Key(string code)
        {
            using System.Security.Cryptography.SHA256 h = System.Security.Cryptography.SHA256.Create(); byte[] d = h.ComputeHash(Encoding.UTF8.GetBytes("beyond ape lobby " + code)); var b = new StringBuilder(); for (int i = 0; i < 10; i++) b.Append(d[i].ToString("x2")); return b.ToString();
        }
        public static string NewName(Rng r) => "Ape" + (100 + r.Range(900));
    }
}
