using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace BeyondApe
{
    [Serializable] public sealed class ReportRecord { public string at, reason, room, place, from, fromName, target, targetName, keptBy; }

    /// <summary>
    /// Player reports. Each is written to reports.jsonl on the reporter's device and on the host's, and, when a moderation address is set
    /// on the App prefab, sent there as JSON. Reports that could not be sent are kept and tried again next time.
    /// </summary>
    public static class Reports
    {
        private static readonly List<float> recent = new List<float>(); private static readonly HashSet<string> done = new HashSet<string>();
        private static string Folder => Application.persistentDataPath; private static string Log => Path.Combine(Folder, "reports.jsonl"); private static string Waiting => Path.Combine(Folder, "reports-unsent.jsonl");
        public static bool Already(string id) => done.Contains(id);

        /// <summary>Report somebody, and stop hearing them.</summary>
        /// <returns>Null when it went through, otherwise why not.</returns>
        public static string File_(PlayerRow who, int reason)
        {
            string id = who.id.ToString(); if (done.Contains(id)) return "You already reported this player. Thank you."; float now = Time.realtimeSinceStartup; recent.RemoveAll(t => now - t > 600); if (recent.Count >= 6) return "Too many reports in a short time.";
            recent.Add(now); done.Add(id); RoomState r = RoomState.Instance; Profile.Mute(id, true); r.ReportRpc(who.client, (byte)reason);
            Record(new ReportRecord { reason = Core.Catalog.ReportReasons[reason], room = r.Info.code.ToString(), place = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, from = Profile.Data.id, fromName = Profile.Data.name, target = id, targetName = who.name.ToString(), keptBy = "reporter" }, true); return null;
        }
        public static void Record(ReportRecord r, bool send)
        {
            r.at = DateTime.UtcNow.ToString("o"); string line = JsonUtility.ToJson(r);
            try { File.AppendAllText(Log, line + "\n"); if (send && App.Instance && App.Instance.moderationUrl.Length > 0) { File.AppendAllText(Waiting, line + "\n"); App.Instance.StartCoroutine(Send()); } } catch (IOException e) { Debug.LogWarning("A report could not be saved: " + e.Message); }
        }
        /// <summary>Send whatever is waiting. Does nothing without a moderation address.</summary>
        public static IEnumerator Send()
        {
            string url = App.Instance.moderationUrl; if (url.Length == 0 || !File.Exists(Waiting)) yield break; string body = File.ReadAllText(Waiting).Trim(); if (body.Length == 0) yield break;
            using var q = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST) { uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("[" + body.Replace("\n", ",") + "]")), downloadHandler = new DownloadHandlerBuffer(), timeout = 15 }; q.SetRequestHeader("Content-Type", "application/json");
            yield return q.SendWebRequest(); if (q.result == UnityWebRequest.Result.Success) File.Delete(Waiting); else Debug.LogWarning("Reports will be sent later: " + q.error);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() { recent.Clear(); done.Clear(); }
    }
}
