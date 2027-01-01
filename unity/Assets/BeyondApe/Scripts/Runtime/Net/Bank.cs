using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using BeyondApe.Core;
using Unity.Services.Authentication;
using UnityEngine;
using UnityEngine.Networking;

namespace BeyondApe
{
    /// <summary>
    /// Looks after the player's account. With an account server the account lives there: the game sends wishes, shows what they should lead to, and
    /// takes over whatever the server answers. Without one the same rules run here, and the account stays on this device.
    /// </summary>
    public static class Bank
    {
        public enum Place { Device, Opening, Server, Waiting }

        /// <summary>What is kept on the device: the account as it was last confirmed, and the wishes nobody has answered yet.</summary>
        [Serializable] private sealed class Box { public Account account = new Account(); public string server = ""; public List<Wish> wishes = new List<Wish>(); public List<string> muted = new List<string>(); }
        [Serializable] private sealed class Wishes { public List<Wish> wishes; }
        [Serializable] private sealed class OpenCall { public string old; } [Serializable] private sealed class AskCall { public string wishes; } [Serializable] private sealed class PayCall { public string user, nonce, pack; }
        [Serializable] private sealed class Answer { public string account, error; public long now; public List<string> refused; } [Serializable] private sealed class Reply { public Answer output; }

        private const string Module = "Accounts"; private const int Batch = 30; private static Box box; private static Account shown; private static long ahead; private static bool busy, opening, absent; private static int failures;

        /// <summary>The account as the player should see it, with everything they just asked for already done.</summary>
        public static Account Account { get { Open(); return shown; } }
        public static List<string> Muted { get { Open(); return box.muted; } }
        public static event Action Changed; /// <summary>The account server said no to something that looked fine here. Says why.</summary>
        public static event Action<string> Refused;
        public static Place Where { get; private set; }
        /// <summary>Real money only works with a server that keeps the account.</summary>
        public static bool Trusted => Where == Place.Server;
        private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds() + ahead;

        /// <summary>Ask for something. The answer comes at once, by the same rules the server uses; the server has the last word.</summary>
        public static bool Ask(Ask ask, out string why, string what = "", int n = 0, int[] list = null)
        {
            Open(); var w = new Wish { ask = ask, what = what ?? "", n = n, list = list ?? new int[0], key = Guid.NewGuid().ToString("N") }; Account a = shown.Copy(); if (!Ledger.Do(a, w, Now, out why)) return false;
            shown = a; if (box.server.Length == 0) box.account = a; if (box.server.Length > 0 || opening) box.wishes.Add(w); Save(); Changed?.Invoke(); Send(); return true;
        }
        /// <summary>The backpack that is on my back right now, how much fits into it and how much still does. A borrowed one counts like my own.</summary>
        public static int Bag => RoomState.Instance && RoomState.Instance.Me(out PlayerRow r) && r.Lent > 0 ? Mathf.Min(r.Bag, Wares.Packs.Length - 1) : Account.pack;
        public static int Holds => Wares.Packs[Bag].holds;
        public static int Room => Mathf.Max(0, Holds - Account.Load);
        /// <summary>Lumps go into the backpack here. They are worth nothing until the machine has turned them into amber, and that is a wish.</summary>
        public static bool Pocket(int ore) { Open(); if (ore < 0 || ore >= shown.ore.Length || Room <= 0) return false; shown.ore[ore]++; if (box.account != shown) Array.Copy(shown.ore, box.account.ore, shown.ore.Length); Save(); Changed?.Invoke(); return true; }
        public static void Keep() { Save(); Changed?.Invoke(); }
        /// <summary>Most Coins that can be had for trying things out.</summary>
        public const int TestCoins = 5000;
        /// <summary>Free Coins to try the shops with. They only exist on this device: an account on the server never takes them over.</summary>
        public static bool Test(int coins) { Open(); if (Where != Place.Device || CoinStore.Current != null || shown.coins >= TestCoins) return false; shown.coins = Mathf.Min(TestCoins, shown.coins + coins); if (box.account != shown) box.account.coins = shown.coins; Keep(); return true; }

        // ---- the file ----------------------------------------------------------------------------------------------------------
        private static string Path(string name)
        {
            // Unity's Multiplayer Play Mode runs extra copies of the project; each needs its own ape.
            string p = Application.dataPath.Replace('\\', '/'); int i = p.IndexOf("/Library/VP/", StringComparison.Ordinal); return System.IO.Path.Combine(Application.persistentDataPath, i < 0 ? name + ".json" : name + "-" + (uint)p.GetHashCode() + ".json");
        }
        private static void Open()
        {
            if (box != null) return; box = Read(Path("account")) ?? Read(Path("account-before")) ?? Old() ?? new Box(); Account a = box.account; if (string.IsNullOrEmpty(a.id)) { var r = new Rng(Environment.TickCount); a.id = Guid.NewGuid().ToString("N"); a.name = Words.NewName(r); a.look = r.Range(4) + "||||"; }
            Ledger.Mend(a); a.name = Words.Name(a.name); Redo(); Where = box.server.Length > 0 ? Place.Waiting : Place.Device;
        }
        private static Box Read(string file)
        {
            try { if (!File.Exists(file)) return null; Box b = JsonUtility.FromJson<Box>(File.ReadAllText(file)); if (b?.account == null || string.IsNullOrEmpty(b.account.id)) return null; b.server ??= ""; b.wishes ??= new List<Wish>(); b.muted ??= new List<string>(); return b; }
            catch (Exception e) { Debug.LogWarning("The saved account could not be read. " + e.Message); return null; }
        }
        /// <summary>What versions before 3.0 saved. Their "coins" were amber.</summary>
        [Serializable] private sealed class Before { public string id, name, look; public int xp, coins, games, escapes, rescues, caught, monster, met; public List<string> owned, tapes, eggs, muted; }
        private static Box Old()
        {
            try
            {
                string f = Path("profile"); if (!File.Exists(f)) return null; Before o = JsonUtility.FromJson<Before>(File.ReadAllText(f)); if (o == null || string.IsNullOrEmpty(o.id)) return null;
                return new Box { account = new Account { id = o.id, name = o.name, look = o.look, xp = o.xp, amber = o.coins, games = o.games, escapes = o.escapes, rescues = o.rescues, caught = o.caught, monster = o.monster, met = o.met, owned = o.owned, tapes = o.tapes, eggs = o.eggs }, muted = o.muted ?? new List<string>() };
            }
            catch (Exception e) { Debug.LogWarning("The old save could not be read. " + e.Message); return null; }
        }
        /// <summary>The last good file stays until the new one is complete, so a crash or an empty battery never costs an account.</summary>
        private static void Save()
        {
            try { string f = Path("account"), tmp = f + ".new", old = Path("account-before"); File.WriteAllText(tmp, JsonUtility.ToJson(box)); if (File.Exists(f)) { if (File.Exists(old)) File.Delete(old); File.Move(f, old); } File.Move(tmp, f); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("The account could not be saved. " + e.Message); }
        }
        private static void Redo() { if (box.server.Length == 0) { shown = box.account; return; } shown = box.account.Copy(); foreach (Wish w in box.wishes) Ledger.Do(shown, w, Now, out _); }

        // ---- the server --------------------------------------------------------------------------------------------------------
        /// <summary>Somebody has signed in. Find their account, or start one with what they have here.</summary>
        public static async Task SignedIn()
        {
            Open(); if (busy || absent) return; busy = true; string me = AuthenticationService.Instance.PlayerId; try
            {
                for (int go = 0; go < 8 && !absent && Application.isPlaying && SignedInNow; go++)
                {
                    // What is asked for while the answer is on its way is not in this copy. It is kept, and sent afterwards.
                    if (go > 0) await Task.Delay(Math.Min(60000, 1000 << go)); if (box.server != me) box.wishes.Clear(); string old = box.server.Length == 0 ? JsonUtility.ToJson(box.account) : ""; Where = Place.Opening; opening = true; Answer r; try { r = await Call("Open", JsonUtility.ToJson(new OpenCall { old = old })); } finally { opening = false; }
                    if (r != null && Good(r)) { Take(r, me); break; } if (box.server.Length == 0) box.wishes.Clear(); Where = box.server.Length > 0 ? Place.Waiting : Place.Device; if (absent && box.server.Length == 0 && box.account.id != me) { box.account.id = me; Save(); Changed?.Invoke(); }
                }
            }
            catch (Exception e) { Debug.LogException(e); } finally { busy = false; }
            Send();
        }
        /// <summary>Send what is waiting. Every wish has a key of its own, so sending one again after a lost answer does nothing twice.</summary>
        private static async void Send()
        {
            if (busy || absent || Where != Place.Server && Where != Place.Waiting || box.server.Length == 0 || box.wishes.Count == 0 || !SignedInNow) return; busy = true;
            try
            {
                while (box.wishes.Count > 0)
                {
                    await Task.Delay(failures == 0 ? 350 : Math.Min(30000, 1000 << Math.Min(failures, 5))); if (!Application.isPlaying || !SignedInNow) return; List<Wish> now = box.wishes.GetRange(0, Math.Min(Batch, box.wishes.Count)); string s = JsonUtility.ToJson(new Wishes { wishes = now });
                    Answer r = await Call("Ask", JsonUtility.ToJson(new AskCall { wishes = s.Substring(10, s.Length - 11) })); if (r == null || !Good(r)) { if (absent || failures > 6) return; continue; }
                    box.wishes.RemoveAll(w => now.Exists(x => x.key == w.key)); Take(r, box.server); if (r.refused != null) foreach (string no in r.refused) { int i = no.IndexOf('|'); Refused?.Invoke(i < 0 ? no : no.Substring(i + 1)); }
                }
            }
            catch (Exception e) { Debug.LogException(e); } finally { busy = false; }
        }
        /// <summary>What the account server says about somebody in the same lobby.</summary>
        [Serializable] public sealed class Card { public string look = ""; public int level, escapes, mod, pick, pack, gallery, paint, mate; } [Serializable] private sealed class CardCall { public string who, code, proof; } [Serializable] private sealed class CardReply { public Card output; }
        public static async Task<Card> Look(string who, string code, string proof) { if (!Trusted || string.IsNullOrEmpty(proof)) return null; string s = await Post("Look", JsonUtility.ToJson(new CardCall { who = who, code = code, proof = proof })); Card c = s == null ? null : JsonUtility.FromJson<CardReply>(s)?.output; return c == null || c.level < 1 ? null : c; }
        /// <summary>Proof for one lobby that this is really the owner of the account. It is no use in any other lobby.</summary>
        public static string Proof(string code) { Open(); return box.server.Length == 0 || string.IsNullOrEmpty(box.account.pass) ? "" : Ledger.Proof(box.account.pass, code); }
        /// <summary>Coins from the Meta store: the server asks Meta itself whether they were paid for.</summary>
        public static async Task<string> Paid(string user, string nonce, string pack) { while (busy) await Task.Yield(); busy = true; try { Answer r = await Call("PaidAtMeta", JsonUtility.ToJson(new PayCall { user = user, nonce = nonce, pack = pack })); if (r == null) return "The account server is not answering. Nothing is lost."; if (!string.IsNullOrEmpty(r.error)) return r.error; Take(r, box.server); return ""; } finally { busy = false; } }

        private static bool SignedInNow { get { try { return AuthenticationService.Instance.IsSignedIn; } catch (Exception) { return false; } } }
        private static void Take(Answer r, string me)
        {
            Account a = JsonUtility.FromJson<Account>(r.account); if (a == null || a.id != me) return; int[] ore = shown.ore; Ledger.Mend(a); if (Fits(a, ore)) a.ore = (int[])ore.Clone(); box.account = a; box.server = me; if (r.now > 0) ahead = r.now - DateTimeOffset.UtcNow.ToUnixTimeSeconds(); Where = Place.Server; failures = 0; Redo(); Save(); Changed?.Invoke();
        }
        private static bool Fits(Account a, int[] ore) { int n = 0; foreach (int o in ore) n += o; return ore.Length == a.ore.Length && n <= Wares.MostLoad; }

        private static bool Good(Answer r) { if (string.IsNullOrEmpty(r.error)) return true; failures++; Debug.LogWarning("The account server: " + r.error); return false; }
        /// <returns>What the server said, or nothing when it could not be reached.</returns>
        private static async Task<Answer> Call(string what, string with) { string s = await Post(what, with); if (s == null) { failures++; Where = box.server.Length > 0 ? Place.Waiting : Place.Device; Changed?.Invoke(); return null; } Answer r = JsonUtility.FromJson<Reply>(s)?.output; if (r == null) failures++; return r; }
        private static async Task<string> Post(string what, string with)
        {
            string url = $"https://cloud-code.services.api.unity.com/v1/projects/{Application.cloudProjectId}/modules/{Module}/{what}"; using var q = new UnityWebRequest(url, "POST"); q.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes("{\"params\":" + with + "}")); q.downloadHandler = new DownloadHandlerBuffer(); q.timeout = 15; q.SetRequestHeader("Content-Type", "application/json"); q.SetRequestHeader("Authorization", "Bearer " + AuthenticationService.Instance.AccessToken);
            UnityWebRequestAsyncOperation o = q.SendWebRequest(); while (!o.isDone) await Task.Yield(); if (q.result != UnityWebRequest.Result.Success)
            {
                if (q.responseCode == 404) { absent = true; Debug.Log("There is no account server in this Unity project, so accounts stay on the device. unity/Cloud/README.md says how to set it up."); } else Debug.LogWarning($"The account server did not answer ({q.responseCode} {q.error})."); return null;
            }
            return q.downloadHandler.text;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { box = null; shown = null; Changed = null; Refused = null; busy = opening = absent = false; failures = 0; ahead = 0; Where = Place.Device; }
    }
}
