using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using System.IO;

namespace FYP {
[Serializable] public class Option { public string id,label; }
public class NarrativeCompanion : MonoBehaviour {
    public TMP_Text panel;
    public string url="", publishableKey="", version="1.0";
    public bool share;
    [Serializable] class Query { public string g,v,n; }
    [Serializable] class Vote { public string game,version,node,choice,session,@event; }
    [Serializable] class Token { public string access_token,refresh_token; public int expires_in; }
    [Serializable] class Refresh { public string refresh_token; }
    [Serializable] class Row { public string choice; public float pct; public long votes; }
    [Serializable] class Result { public Row[] rows; }
    readonly List<string> path=new List<string>();
    readonly Queue<Vote> pending=new Queue<Vote>();
    string session=Guid.NewGuid().ToString(), current, node, summary;
    Option[] options;
    int revision;
    bool sending;
    Token identity;
    double expires;
    bool Online => url.StartsWith("https://") && publishableKey.Length>0;

    [Serializable] class Layout {
        public int format;
        public string[] sections;
        public string show, hide, compare;
    }
    [Serializable] class Adapter {
        public int format;
        public string game, version;
        public Mapping[] decisions;
    }
    [Serializable] class Mapping {
        public string node, kind, hint;
        public string[] choices;
    }
    [Serializable] class StartInfo { public string game; public bool share; }
    [Serializable] class Decision { public string node; public Option[] choices; }

    Layout layout;
    Adapter adapter;
    bool visible, comparing;
    GameObject overlay;

    static T ReadFile<T>(string folder, string name) where T : class
    {
        string file = Path.Combine(folder, name);
        if (!File.Exists(file) || new FileInfo(file).Length > 65536) return null;
        return JsonUtility.FromJson<T>(File.ReadAllText(file));
    }

    void BeginStory(string payload)
    {
        if (!isActiveAndEnabled) return;
        ResetPath();
        adapter = null;
        var info = JsonUtility.FromJson<StartInfo>(payload);
        if (info == null || string.IsNullOrEmpty(info.game) ||
            !System.Text.RegularExpressions.Regex.IsMatch(info.game, @"^[a-z0-9_-]+$")) return;
        if (!info.share) CancelUploads();
        share = info.share;
        try
        {
            string folder = Path.GetDirectoryName(Application.dataPath);
            var ui = ReadFile<Layout>(folder, "NarrativePanel.json");
            var profile = ReadFile<Adapter>(folder, info.game + ".adapter.json");
            if (ui == null || ui.format != 1 || ui.sections == null ||
                profile == null || profile.format != 1 || profile.game != info.game ||
                profile.version != version || profile.decisions == null) return;
            layout = ui;
            adapter = profile;
        }
        catch (Exception error)
        {
            Debug.LogWarning("Optional companion files unavailable: " + error.Message);
        }
    }

    void VisitDecision(string payload)
    {
        if (!isActiveAndEnabled || adapter == null) return;
        ClosePanel();
        options = null;
        var state = JsonUtility.FromJson<Decision>(payload);
        if (state == null || state.choices == null || state.choices.Length == 0) return;
        var mapping = Array.Find(adapter.decisions, entry => entry != null && entry.node == state.node);
        if (mapping == null || mapping.choices == null || mapping.choices.Length != state.choices.Length) return;
        for (int i = 0; i < mapping.choices.Length; i++)
            if (state.choices[i] == null || mapping.choices[i] != state.choices[i].id) return;

        NotifyStateChange(adapter.game, state.node, state.choices, mapping.kind + " decision\n" + mapping.hint);
    }

    void ConfirmDecision(string choice)
    {
        if (adapter != null && options != null) RecordChoice(adapter.game, node, choice);
    }

    void EndStory(string unused)
    {
        ResetPath();
        adapter = null;
    }

    void ClosePanel()
    {
        visible = comparing = false;
        revision++;
        if (panel) panel.text = "";
    }

    public void ResetPath()
    {
        ClosePanel();
        path.Clear();
        options = null;
        current = null;
        session = Guid.NewGuid().ToString();
    }

    void CancelUploads()
    {
        StopAllCoroutines();
        pending.Clear();
        sending = false;
    }

    void OnDisable()
    {
        CancelUploads();
        EndStory("");
    }

    void OnDestroy()
    {
        if (overlay) Destroy(overlay);
    }

    void EnsurePanel()
    {
        if (panel) return;
        overlay = new GameObject("Companion", typeof(Canvas));
        overlay.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var text = new GameObject("Current decision", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.transform.SetParent(overlay.transform, false);
        text.rectTransform.anchorMin = new Vector2(.62f, .08f);
        text.rectTransform.anchorMax = new Vector2(.95f, .72f);
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        text.enableAutoSizing = true;
        text.fontSizeMin = 10;
        text.fontSizeMax = 26;
        text.raycastTarget = false;
        text.richText = false;
        panel = text;
    }

    public void NotifyStateChange(string gameId, string nodeId, Option[] choices, string hint = "")
    {
        if (!isActiveAndEnabled) return;
        if (current != gameId) ResetPath();
        ClosePanel();
        current = gameId;
        node = nodeId;
        options = choices;
        path.Add(node);
        summary = "";
        var sections = layout?.sections ?? new[] { "path", "hint", "statistics" };
        foreach (string section in sections)
        {
            if (section == "path") summary += "Your path\n" + string.Join(" / ", path) + "\n\n";
            if (section == "hint") summary += hint + "\n\n";
        }
    }

    void OnGUI()
    {
        if (options == null || options.Length == 0) return;
        var previous = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1100f, Screen.height / 620f, 1));
        try
        {
            string label = visible ? layout?.hide ?? "Hide panel" : layout?.show ?? "Show panel";
            if (GUI.Button(new Rect(680, 100, 165, 50), label))
            {
                if (visible) ClosePanel();
                else
                {
                    EnsurePanel();
                    panel.text = summary;
                    visible = true;
                }
            }
            if (!visible || (layout != null && !Array.Exists(layout.sections, s => s == "statistics"))) return;
            if (GUI.Button(new Rect(855, 100, 195, 50), comparing ? "Hide results" : layout?.compare ?? "Player choices"))
            {
                comparing = !comparing;
                revision++;
                panel.text = summary;
                if (!comparing) return;
                panel.text += Online ? "Loading..." : "Data unavailable";
                if (Online) StartCoroutine(Read(revision));
            }
        }
        finally { GUI.matrix = previous; }
    }

    UnityWebRequest Post(string route,string body){
        var r=new UnityWebRequest(url.TrimEnd('/')+route,"POST");
        r.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(body));
        r.downloadHandler=new DownloadHandlerBuffer();
        r.SetRequestHeader("Content-Type","application/json");
        r.SetRequestHeader("apikey",publishableKey);
        r.timeout=8;
        return r;
    }
    IEnumerator Read(int ticket){
        using(var r=Post("/rest/v1/rpc/stats",JsonUtility.ToJson(new Query{g=current,v=version,n=node}))){
            yield return r.SendWebRequest();
            if(ticket!=revision || !panel)yield break;
            panel.text=summary+"Data unavailable";
            if(r.result!=UnityWebRequest.Result.Success)yield break;
            var rows=JsonUtility.FromJson<Result>(r.downloadHandler.text).rows;
            if(rows==null || rows.Length!=options.Length)yield break;
            string lines=""; long total=0;
            foreach(var o in options){
                var x=Array.Find(rows,a=>a.choice==o.id);
                if(x==null)yield break;
                total+=x.votes;
                lines+=o.label+"   "+x.pct.ToString("F1")+"%\n";
            }
            panel.text=summary+(total==0?"No votes yet":total+" first choices\n"+lines);
        }
    }
    public void RecordChoice(string gameId,string nodeId,string choiceId){
        if(!isActiveAndEnabled || !share || !Online || options == null || gameId!=current || nodeId!=node ||
           !Array.Exists(options,o=>o.id==choiceId))return;
        pending.Enqueue(new Vote{game=current,version=version,node=node,choice=choiceId,
            session=session,@event=Guid.NewGuid().ToString()});
        if(!sending)StartCoroutine(Send());
    }
    IEnumerator Send(){
        sending=true;
        try {
            while(share && pending.Count>0){
                if(identity==null || Time.realtimeSinceStartupAsDouble>=expires){
                    using(var r=identity==null?Post("/auth/v1/signup","{}"):
                        Post("/auth/v1/token?grant_type=refresh_token",JsonUtility.ToJson(new Refresh{refresh_token=identity.refresh_token}))){
                        yield return r.SendWebRequest();
                        if(r.result!=UnityWebRequest.Result.Success){Debug.LogWarning("Sign-in failed");yield break;}
                        identity=JsonUtility.FromJson<Token>(r.downloadHandler.text);
                        expires=Time.realtimeSinceStartupAsDouble+identity.expires_in-30;
                    }
                }
                if(!share)yield break;
                using(var r=Post("/rest/v1/choice_events",JsonUtility.ToJson(pending.Peek()))){
                    r.SetRequestHeader("Authorization","Bearer "+identity.access_token);
                    yield return r.SendWebRequest();
                    if(r.result!=UnityWebRequest.Result.Success && r.responseCode!=409){
                        Debug.LogWarning("Upload pending until next choice");yield break;
                    }
                    pending.Dequeue();
                }
            }
        } finally {sending=false;}
    }
}
}
