using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using BeyondApe.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Apis.Extensions;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace BeyondApe.Cloud
{
    /// <summary>Hands the server its connection to Cloud Save.</summary>
    public sealed class Setup : ICloudCodeSetup { void ICloudCodeSetup.Setup(ICloudCodeConfig c) => c.AddGameApiClient(); }

    /// <summary>What the game gets back: the account as it is now, and a reason for everything that was refused.</summary>
    public sealed class Answer { public string account = ""; public long now; public List<string> refused = new List<string>(); public string error = ""; }

    /// <summary>What everybody in a lobby may know about a player. Level 0 means that it was not them.</summary>
    public sealed class Card { public string look = ""; public int level, escapes, mod, pick, pack, gallery, paint, mate; }

    /// <summary>
    /// The account server. Every account lies in Unity Cloud Save under the player's own ID, in the part of it that a game can read but not write.
    /// The game sends wishes; the rules in Ledger.cs, the same file the game uses, decide here.
    /// </summary>
    public sealed class Accounts
    {
        private const string Key = "account"; private const int Tries = 6, MostWishes = 40; private const string Meta = "https://graph.oculus.com/";
        private static readonly HttpClient web = new HttpClient { Timeout = TimeSpan.FromSeconds(10) }; private readonly IGameApiClient api;
        public Accounts(IGameApiClient api) { this.api = api; }

        /// <summary>The account of whoever asks. Somebody new may bring what they had on their own device, up to a limit, once.</summary>
        [CloudCodeFunction("Open")] public async Task<Answer> Open(IExecutionContext c, string old)
        {
            Answer r = await Change(c, (a, fresh, now, x) => { if (fresh) Bring(a, Read(old)); if (a.pass.Length > 0) return fresh; a.pass = Guid.NewGuid().ToString("N"); return true; }); if (r.error.Length > 0) return r;
            // a purchase that was cut short is finished before anything else can be bought, also when the game was installed anew in between
            foreach (string bill in Read(r.account).bills.Where(b => b.StartsWith("?", StringComparison.Ordinal)).ToList()) { string[] p = bill.Substring(1).Split('|'); if (p.Length != 3) continue; Answer done = await Finish(c, await Keys(c), bill, p[1], p[0]); if (done.error.Length == 0) r = done; }
            return r;
        }

        /// <summary>What a host may know about somebody in their lobby. Only that player can have made the proof, and it is only good for this lobby.</summary>
        [CloudCodeFunction("Look")] public async Task<Card> Look(IExecutionContext c, string who, string code, string proof)
        {
            if (string.IsNullOrEmpty(who) || who.Length > 64 || string.IsNullOrEmpty(proof)) return new Card(); Item had = (await api.CloudSaveData.GetProtectedItemsAsync(c, c.ServiceToken, c.ProjectId, who, new List<string> { Key })).Data.Results.FirstOrDefault(x => x.Key == Key); Account a = Read(had?.Value?.ToString()); if (a == null || string.IsNullOrEmpty(a.pass) || Ledger.Proof(a.pass, code) != proof) return new Card();
            Ledger.Mend(a); return new Card { look = a.look, level = a.Level, escapes = a.escapes, mod = a.ModTier, pick = a.pick, pack = a.pack, gallery = a.gallery, paint = Wares.PaintOf(a.finish), mate = Wares.MateOf(a.mate) };
        }

        /// <summary>Do these things, in this order. One that is refused does not stop the others.</summary>
        [CloudCodeFunction("Ask")] public Task<Answer> Ask(IExecutionContext c, string wishes)
        {
            List<Wish> list = null; try { list = JsonConvert.DeserializeObject<List<Wish>>(wishes ?? ""); } catch (JsonException) { } if (list == null || list.Count > MostWishes) return Task.FromResult(new Answer { error = "That cannot be read." });
            return Change(c, (a, fresh, now, r) => { bool any = false; foreach (Wish w in list) { if (w == null || string.IsNullOrEmpty(w.key) || w.key.Length > 64) continue; int was = a.rev; if (!Ledger.Do(a, w, now, out string why)) r.refused.Add(w.key + "|" + why); any |= a.rev != was; } return any; });
        }

        /// <summary>
        /// Coins bought in the Meta store. Meta says who the player is and whether they own the pack; using it up at Meta is what is paid for.
        /// The bill is written down first, so that a crash in between can neither lose a purchase nor pay it out twice.
        /// </summary>
        [CloudCodeFunction("PaidAtMeta")] public async Task<Answer> PaidAtMeta(IExecutionContext c, string user, string nonce, string pack)
        {
            if (string.IsNullOrEmpty(user) || !user.All(char.IsDigit) || string.IsNullOrEmpty(nonce) || !Wares.CoinPacks.Any(p => p.id == pack)) return new Answer { error = "That is not one of ours." };
            (string app, string token) k = await Keys(c); if (k.app == null) return new Answer { error = "The Meta store is not set up on the account server." };
            (bool? real, bool denied) = await Ask(Meta + "user_nonce_validate", "is_valid", ("access_token", k.token), ("nonce", nonce), ("user_id", user)); if (real != true) return new Answer { error = denied ? "Meta does not accept the secrets of the account server." : real == null ? Silent : "Meta could not confirm who you are." };
            string open = "?" + pack + "|" + user + "|", bill = null; Answer had = await Change(c, (a, fresh, now, r) => { bill = a.bills.FirstOrDefault(b => b.StartsWith(open, StringComparison.Ordinal)); return false; }); if (had.error.Length > 0) return had;
            if (bill == null)
            {
                bool? owns = await Owns(k, user, pack); if (owns != true) return new Answer { error = owns == null ? Silent : Ledger.NoBill };
                bill = open + Guid.NewGuid().ToString("N"); string mine = bill; Answer wrote = await Change(c, (a, fresh, now, r) => { if (a.bills.Any(b => b.StartsWith(open, StringComparison.Ordinal))) { mine = null; return false; } a.bills.Add(mine); a.rev++; return true; }); if (wrote.error.Length > 0) return wrote; if (mine == null) return new Answer { error = "Your account is busy. Try again in a moment." };
            }
            return await Finish(c, k, bill, user, pack);
        }
        private const string Silent = "Meta is not answering. Nothing is lost: try again in a moment.";

        /// <summary>Use the pack up at Meta, then hand out the Coins of its bill. When Meta says clearly that the pack is used up already, only the Coins are missing. When Meta says nothing, nothing happens.</summary>
        private async Task<Answer> Finish(IExecutionContext c, (string app, string token) k, string bill, string user, string pack)
        {
            if (k.app == null) return new Answer { error = "The Meta store is not set up on the account server." }; bool? owns = await Owns(k, user, pack); if (owns == null) return new Answer { error = Silent };
            if (owns == true && await Yes($"{Meta}{k.app}/consume_entitlement", "success", ("access_token", k.token), ("user_id", user), ("sku", pack)) != true) return new Answer { error = Silent };
            return await Change(c, (a, fresh, now, r) => a.bills.Remove(bill) && Ledger.Paid(a, pack, "meta" + bill.Substring(1), out _));
        }
        private static Task<bool?> Owns((string app, string token) k, string user, string pack) => Yes($"{Meta}{k.app}/verify_entitlement", "success", ("access_token", k.token), ("user_id", user), ("sku", pack));
        private async Task<(string app, string token)> Keys(IExecutionContext c) { try { string app = (await api.SecretManager.GetSecret(c, "META_APP_ID")).Value.Trim(); return (app, $"OC|{app}|{(await api.SecretManager.GetSecret(c, "META_APP_SECRET")).Value.Trim()}"); } catch (Exception) { return (null, null); } }

        // ---- the parts ---------------------------------------------------------------------------------------------------------
        /// <summary>Load, change, save. If somebody else saved in between, all of it is done again on what they saved.</summary>
        private async Task<Answer> Change(IExecutionContext c, Func<Account, bool, long, Answer, bool> what)
        {
            for (int i = 0; i < Tries; i++)
            {
                Item had = (await api.CloudSaveData.GetProtectedItemsAsync(c, c.ServiceToken, c.ProjectId, c.PlayerId, new List<string> { Key })).Data.Results.FirstOrDefault(x => x.Key == Key); bool fresh = had == null; Account a = fresh ? new Account() : Read(had.Value?.ToString());
                if (a == null) return new Answer { error = "Your account cannot be read. Nothing has been changed." }; a.id = c.PlayerId; Ledger.Mend(a); long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds(); var r = new Answer { now = now };
                if (what(a, fresh, now, r) || fresh)
                {
                    try { await api.CloudSaveData.SetProtectedItemAsync(c, c.ServiceToken, c.ProjectId, c.PlayerId, new SetItemBody(Key, JsonConvert.SerializeObject(a), had?.WriteLock)); }
                    catch (ApiException e) when (e.Response?.StatusCode == HttpStatusCode.Conflict) { await Task.Delay(40 * (i + 1)); continue; }
                }
                r.account = JsonConvert.SerializeObject(a); return r;
            }
            return new Answer { error = "Your account is busy. Try again in a moment." };
        }
        private static Account Read(string s) { try { return string.IsNullOrEmpty(s) ? null : JsonConvert.DeserializeObject<Account>(s); } catch (JsonException) { return null; } }

        /// <summary>What somebody had on their own device cannot be checked, so it counts up to just below the second monster, and never as Coins.</summary>
        private static void Bring(Account a, Account old)
        {
            if (old == null) return; Ledger.Mend(old); a.name = old.name; a.xp = Math.Min(old.xp, Wares.XpFor(Wares.BeastLevels[1]) - 1); a.amber = Math.Clamp(old.amber, Wares.StartAmber, 500); a.look = old.look; a.eggs = old.eggs; a.tapes = old.tapes; a.met = old.met; a.games = Math.Min(old.games, 999); a.escapes = Math.Min(old.escapes, a.games); a.rescues = Math.Min(old.rescues, 999); a.caught = Math.Min(old.caught, 999);
            a.owned = old.owned.Where(o => Wares.Find(o) is Cosmetic k && k.coins == 0).ToList(); a.pick = Math.Min(old.pick, 1); a.pack = Math.Min(old.pack, 1); Ledger.Mend(a);
        }
        /// <returns>Meta's clear yes or no, or nothing at all when it did not answer. No answer must never count as a no.</returns>
        private static async Task<bool?> Yes(string url, string field, params (string, string)[] form) => (await Ask(url, field, form)).yes;
        /// <returns>The same, and whether Meta turned the secrets of this server away (its error 190).</returns>
        private static async Task<(bool? yes, bool denied)> Ask(string url, string field, params (string, string)[] form)
        {
            try { using var body = new FormUrlEncodedContent(form.Select(f => new KeyValuePair<string, string>(f.Item1, f.Item2))); using HttpResponseMessage r = await web.PostAsync(url, body); var said = JObject.Parse(await r.Content.ReadAsStringAsync()); return r.IsSuccessStatusCode ? ((bool?)said[field], false) : (null, (int?)said.SelectToken("error.code") == 190); }
            catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException || e is JsonException || e is ArgumentException || e is FormatException || e is InvalidCastException) { return (null, false); }
        }
    }
}
