using System;
using UnityEngine;

// Only the current prompt's options cross the optional companion boundary.
public class StoryDemo : MonoBehaviour
{
    [Serializable] public class Edge { public string id, label; public int next; }
    [Serializable] public class Node { public string id, line; public int seconds; public Edge[] choices; }
    [Serializable] public class Story { public string id, title; public Node[] nodes; }
    [Serializable] class VisibleOption { public string id, label; }
    [Serializable] class Decision { public string node; public VisibleOption[] choices; }
    [Serializable] class StartInfo { public string game; public bool share; }

    Story game;
    Node scene;
    float deadline;
    bool assist = true;
    bool consent;

    int Resolve(int index)
    {
        if (game.id != "romance") return scene.choices[index].next;
        return scene.id == "N01" ? 1 + index : 3 + index;
    }

    void Publish(string message, string payload)
    {
        if (!assist) return;
        try
        {
            gameObject.SendMessage(message, payload, SendMessageOptions.DontRequireReceiver);
        }
        catch (Exception error)
        {
            Debug.LogWarning("Companion unavailable: " + error.Message);
        }
    }

    void Begin(string id)
    {
        game = JsonUtility.FromJson<Story>(Resources.Load<TextAsset>(id).text);
        Publish("BeginStory", JsonUtility.ToJson(new StartInfo { game = game.id, share = consent }));
        Enter(0);
    }

    void Enter(int index)
    {
        scene = game.nodes[index];
        deadline = Time.unscaledTime + scene.seconds;
        if (!assist) return;
        var decision = new Decision {
            node = scene.id,
            choices = Array.ConvertAll(scene.choices, c => new VisibleOption { id = c.id, label = c.label })
        };
        Publish("VisitDecision", JsonUtility.ToJson(decision));
    }

    bool Expired => scene.seconds > 0 && Time.unscaledTime >= deadline;

    void Update()
    {
        if (game != null && Expired) Enter(9);
    }

    void OnGUI()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1100f, Screen.height / 620f, 1));
        GUI.skin.label.fontSize = 24;
        GUI.skin.button.fontSize = 20;
        GUI.skin.toggle.fontSize = 18;
        GUI.contentColor = Color.white;
        GUI.Label(new Rect(60, 45, 900, 48), game == null ? "Story library" : game.title + "    " + scene.id);
        if (game == null)
        {
            bool enabledPanel = GUI.Toggle(new Rect(60, 130, 800, 42), assist, "  Floating companion (F8)");
            if (assist != enabledPanel)
            {
                assist = enabledPanel;
                gameObject.SendMessage("SetCompanionVisible", assist, SendMessageOptions.DontRequireReceiver);
            }
            consent = assist && GUI.Toggle(new Rect(60, 180, 990, 48), consent,
                "  Share first choices and anonymous installation ID for player statistics");
            int y = 260;
            foreach (string id in new[] { "detective", "romance", "adventure" })
            {
                if (GUI.Button(new Rect(60, y, 550, 58), id.ToUpperInvariant()))
                {
                    Begin(id);
                    return;
                }
                y += 74;
            }
            return;
        }

        GUI.Label(new Rect(60, 126, 550, 115), scene.line);
        if (scene.seconds > 0)
            GUI.Label(new Rect(60, 220, 550, 45), Mathf.Max(0, Mathf.CeilToInt(deadline - Time.unscaledTime)) + " s");
        for (int i = 0; i < scene.choices.Length; i++)
        {
            if (GUI.Button(new Rect(60, 275 + i * 70, 550, 56), scene.choices[i].label) && !Expired)
            {
                int next = Resolve(i);
                Publish("ConfirmDecision", scene.choices[i].id);
                Enter(next);
                return;
            }
        }
        if (GUI.Button(new Rect(60, 525, 220, 48), "Story library"))
        {
            game = null;
            Publish("EndStory", "");
            consent = false;
        }
    }

    void Start()
    {
        if (!Camera.main) return;
        Camera.main.clearFlags = CameraClearFlags.SolidColor;
        Camera.main.backgroundColor = new Color(.06f, .1f, .14f);
    }
}
