using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Networking;

namespace FYP
{
    [Serializable] public class Option { public string id, label; }

    [DefaultExecutionOrder(-200)]
    public sealed class NarrativeCompanion : MonoBehaviour
    {
        const string Endpoint = "https://narrative-companion-fyp.encouragingaisle34.chatgpt.site";
        const string PanelDigest = "51D6DE5426BD5740F4D07A913A94C8DC5EB358767842CEFAC1DF297B827B15F3";
        const string PlayerKey = "FYP.AnonymousPlayer";
        public string version = "1.0";
        public bool share;

        [Serializable] class StartInfo { public string game; public bool share; }
        [Serializable] class Decision { public string node; public Option[] choices; }
        [Serializable] class Mapping { public string node, kind, hint; public string[] choices, hints; }
        [Serializable] class Adapter { public int format; public string game, version; public Mapping[] decisions; }
        [Serializable] class Vote { public string game, version, node, choice, player; }
        [Serializable] class Result { public Row[] rows; }
        [Serializable] class Row { public string choice; public float pct; public long votes; }

        delegate bool DrawPanel(string[] route, string[] labels, string[] hints, string[] rates, string title);
        DrawPanel draw;
        Action release;
        Adapter adapter;
        string game, node, heading;
        readonly List<string> visited = new List<string>();
        string[] route = Array.Empty<string>();
        Option[] options = Array.Empty<Option>();
        string[] labels = Array.Empty<string>(), hints = Array.Empty<string>(), rates = Array.Empty<string>();
        Coroutine polling;
        int generation;
        bool sharingAllowed;
        bool allowPanel = true;

        void SetCompanionVisible(bool enabledPanel)
        {
            allowPanel = enabledPanel;
            if (!allowPanel) EndStory("");
        }

        static string Folder => Path.GetDirectoryName(Application.dataPath);

        void OnEnable()
        {
            try
            {
                var file = new FileInfo(Path.Combine(Folder, "NarrativePanel.dll"));
                if (!file.Exists || file.Length > 1048576) return;
                byte[] bytes = File.ReadAllBytes(file.FullName);
                using (var sha = SHA256.Create())
                {
                    string digest = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
                    if (digest != PanelDigest) { Debug.LogWarning("Incompatible panel package"); return; }
                }
                var type = Assembly.Load(bytes).GetType("FloatingPanel", true);
                object view = Activator.CreateInstance(type);
                draw = (DrawPanel)Delegate.CreateDelegate(typeof(DrawPanel),view,"Draw");
                release = (Action)Delegate.CreateDelegate(typeof(Action),view,"Dispose");
            }
            catch (Exception e)
            {
                draw = null;
                Debug.LogWarning("Panel unavailable: " + e.Message);
            }
        }

        void OnDisable()
        {
            EndStory("");
            StopAllCoroutines();
            release?.Invoke();
            release = null;
            draw = null;
        }

        // Titles are for players. Use the profile's stable ID and version to select it.
        Adapter ReadAdapter(string path, string gameId)
        {
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists || file.Length > 65536) return null;
                var profile = JsonUtility.FromJson<Adapter>(File.ReadAllText(file.FullName));
                if (profile == null || profile.format != 1 || profile.version != version ||
                    profile.game != gameId || profile.decisions == null) return null;
                return profile;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                Debug.LogWarning("Could not read adapter: " + Path.GetFileName(path));
                return null;
            }
        }

        Adapter FindAdapter(string gameId)
        {
            foreach (var path in Directory.EnumerateFiles(Folder, "*_Game adapters.json", SearchOption.TopDirectoryOnly))
            {
                var match = ReadAdapter(path, gameId);
                if (match != null) return match;
            }
            return ReadAdapter(Path.Combine(Folder, gameId + ".adapter.json"), gameId);
        }

        void BeginStory(string payload)
        {
            EndStory("");
            if (!isActiveAndEnabled || draw == null) return;
            var info = JsonUtility.FromJson<StartInfo>(payload);
            if (info == null || string.IsNullOrEmpty(info.game) ||
                !System.Text.RegularExpressions.Regex.IsMatch(info.game, @"^[a-z0-9_-]+$")) return;
            if (!info.share) StopAllCoroutines();
            try
            {
                adapter = FindAdapter(info.game);
                if (adapter == null) return;
                share = info.share;
                sharingAllowed = info.share;
            }
            catch (Exception e) { Debug.LogWarning("Adapter unavailable: " + e.Message); }
        }

        void VisitDecision(string payload)
        {
            if (!isActiveAndEnabled || adapter == null) return;
            ClearChoices();
            var state = JsonUtility.FromJson<Decision>(payload);
            if (state == null || state.choices == null || string.IsNullOrEmpty(state.node)) return;
            if (state.choices.Length == 0)
            {
                NotifyStateChange(adapter.game, state.node, state.choices);
                return;
            }
            var map = Array.Find(adapter.decisions, entry => entry != null && entry.node == state.node);
            if (map == null || map.choices == null || map.choices.Length != state.choices.Length) return;
            for (int i = 0; i < map.choices.Length; i++)
                if (state.choices[i] == null || map.choices[i] != state.choices[i].id) return;
            NotifyStateChange(adapter.game, state.node, state.choices, map.hint);
            if (map.hints != null && map.hints.Length == labels.Length) hints = map.hints;
            heading = map.kind + " decision · " + node;
        }

        void ConfirmDecision(string id)
        {
            if (adapter != null) RecordChoice(adapter.game, node, id);
        }

        void EndStory(string unused)
        {
            ResetPath();
            adapter = null;
            sharingAllowed = share = false;
        }

        void StopPolling()
        {
            generation++;
            if (polling != null) StopCoroutine(polling);
            polling = null;
        }

        void ClearChoices()
        {
            StopPolling();
            options = Array.Empty<Option>();
            labels = hints = rates = Array.Empty<string>();
            heading = "";
        }

        public void ResetPath()
        {
            ClearChoices();
            visited.Clear();
            route = Array.Empty<string>();
            game = node = null;
        }

        public void NotifyStateChange(string gameId, string nodeId, Option[] choices, string hint = "")
        {
            if (!isActiveAndEnabled || draw == null) return;
            if (gameId != game) ResetPath();
            ClearChoices();
            game = gameId;
            node = nodeId;
            if (visited.Count == 0 || visited[visited.Count-1] != node) visited.Add(node);
            route = visited.ToArray();
            options = choices ?? Array.Empty<Option>();
            labels = Array.ConvertAll(options, x => x.label);
            hints = Array.ConvertAll(options, x => hint);
            rates = Array.ConvertAll(options, x => "...");
            heading = "Decision " + node;
        }

        void OnGUI()
        {
            if (draw == null || !allowPanel) return;
            Matrix4x4 matrix = GUI.matrix;
            int depth = GUI.depth;
            try
            {
                GUI.depth = -200;
                GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1100f, Screen.height / 620f, 1));
                bool requested = draw(route, labels, hints, rates, heading);
                if (requested && polling == null && options.Length > 0)
                    polling = StartCoroutine(Read(generation));
                if (!requested && polling != null)
                {
                    StopPolling();
                    rates = Array.ConvertAll(options, x => "...");
                }
            }
            finally
            {
                GUI.matrix = matrix;
                GUI.depth = depth;
            }
        }

        IEnumerator Read(int ticket)
        {
            string query = "?game=" + UnityWebRequest.EscapeURL(game) + "&node=" +
                UnityWebRequest.EscapeURL(node) + "&version=" + UnityWebRequest.EscapeURL(version);
            while (ticket == generation)
            {
                using (var request = UnityWebRequest.Get(Endpoint + "/api/stats" + query))
                {
                    request.timeout = 8;
                    yield return request.SendWebRequest();
                    if (generation != ticket) yield break;
                    Result result = null;
                    if (request.result == UnityWebRequest.Result.Success)
                    {
                        try { result = JsonUtility.FromJson<Result>(request.downloadHandler.text); }
                        catch (ArgumentException) { result = null; }
                    }
                    rates = Array.ConvertAll(options, x => "N/A");
                    if (result?.rows != null && result.rows.Length == options.Length)
                    {
                        bool any = Array.Exists(result.rows, x => x != null && x.votes > 0);
                        for (int i = 0; i < options.Length; i++)
                        {
                            var row = Array.Find(result.rows, x => x != null && x.choice == options[i].id);
                            if (row != null) rates[i] = any ? row.pct.ToString("F1") + "%" : "—";
                        }
                    }
                }
                yield return new WaitForSecondsRealtime(5);
            }
        }

        public void RecordChoice(string gameId, string nodeId, string choiceId)
        {
            if (!isActiveAndEnabled || !share || (adapter != null && !sharingAllowed) ||
                gameId != game || nodeId != node || !Array.Exists(options, x => x.id == choiceId)) return;
            string player = PlayerPrefs.GetString(PlayerKey, "");
            if (player.Length != 32)
            {
                player = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(PlayerKey, player);
            }
            var vote = new Vote {game = game, version = version, node = node, choice = choiceId, player = player};
            StartCoroutine(Upload(JsonUtility.ToJson(vote)));
        }

        IEnumerator Upload(string payload)
        {
            byte[] body = System.Text.Encoding.UTF8.GetBytes(payload);
            for (int attempt = 0; attempt < 3; attempt++)
            {
                using (var request = new UnityWebRequest(Endpoint + "/api/choices", "POST"))
                {
                    request.uploadHandler = new UploadHandlerRaw(body);
                    request.downloadHandler = new DownloadHandlerBuffer();
                    request.SetRequestHeader("Content-Type", "application/json");
                    request.timeout = 8;
                    yield return request.SendWebRequest();
                    if (request.result == UnityWebRequest.Result.Success) yield break;
                    if (request.responseCode == 400) break;
                }
                yield return new WaitForSecondsRealtime(2);
            }
            Debug.LogWarning("Choice could not be shared.");
        }
    }
}
