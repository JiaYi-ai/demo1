using UnityEngine;
using System;

// Render-only panel. All inputs are display values, never game objects or branch targets.
public sealed class FloatingPanel
{
    private Rect bubble = new Rect(1010, 246, 62, 62);
    private Rect window;
    private bool expanded, dragging, percentages, inspectPath;
    private bool movingPath, keyHeld;
    private Vector2 pointerStart, bubbleStart;
    private float pan, panStart;
    private int previousCount = -1;
    private string[] history, choices, hints, rates;
    private string title;
    private Texture2D disc;
    private static readonly Color Ink = new Color32(23,36,59,255);
    private static readonly Color Blue = new Color32(33,84,204,255);
    private static readonly Color Soft = new Color32(232,238,252,255);
    private static readonly Color Muted = new Color32(82,103,132,255);
    private const int FloatId = 774106, PanelId = 774107;

    private static void Fill(Rect area, Color color, Texture texture = null)
    {
        Color saved = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(area, texture ? texture : Texture2D.whiteTexture);
        GUI.color = saved;
    }

    private static void Text(Rect area, string text, Color color, int size,
                             TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false)
    {
        var style = new GUIStyle(GUI.skin.label) {
            fontSize = size, alignment = anchor, richText = false, wordWrap = true,
            fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            padding = new RectOffset(0,0,0,0)
        };
        style.normal.textColor = color;
        style.hover.textColor = color;
        GUI.Label(area, text, style);
    }

    private void MakeDisc()
    {
        disc = new Texture2D(96,96,TextureFormat.RGBA32,false);
        disc.hideFlags = HideFlags.HideAndDontSave;
        for (int y=0; y<96; y++)
        for (int x=0; x<96; x++)
        {
            float alpha = Mathf.Clamp01(47.5f - Vector2.Distance(new Vector2(x,y),new Vector2(47.5f,47.5f)));
            disc.SetPixel(x,y,new Color(1,1,1,alpha));
        }
        disc.Apply(false,true);
    }

    public void Dispose()
    {
        if (disc) UnityEngine.Object.Destroy(disc);
    }

    private void Toggle()
    {
        expanded = !expanded;
        movingPath = false;
        dragging = false;
        inspectPath = false;
        pan = 0;
        if (expanded)
        {
            float left = bubble.x > 550 ? bubble.xMax - 410 : bubble.x;
            window = new Rect(Mathf.Clamp(left,8,682), Mathf.Clamp(bubble.y - 50,8,216),410,396);
        }
    }

    public bool Draw(string[] route, string[] labels, string[] tooltips, string[] values, string heading)
    {
        if (!disc) MakeDisc();
        history = route;
        choices = labels;
        hints = tooltips;
        rates = values;
        title = heading;
        if (previousCount != route.Length)
        {
            pan = 0;
            movingPath = inspectPath = false;
            previousCount = route.Length;
        }

        var e = Event.current;
        if (e.type == EventType.KeyUp && e.keyCode == KeyCode.F8) keyHeld = false;
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.F8)
        {
            if (!keyHeld)
            {
                if (GUIUtility.hotControl == FloatId) GUIUtility.hotControl = 0;
                Toggle();
            }
            keyHeld = true;
            e.Use();
        }

        if (expanded)
        {
            window = GUI.Window(PanelId, window, DrawPanel, GUIContent.none, GUIStyle.none);
            window.x = Mathf.Clamp(window.x, 0, 1100-window.width);
            window.y = Mathf.Clamp(window.y, 0, 620-window.height);
        }
        else
        {
            var mouse = e.mousePosition;
            if (e.type == EventType.MouseDown && e.button == 0 && bubble.Contains(mouse))
            {
                pointerStart = mouse;
                bubbleStart = bubble.position;
                GUIUtility.hotControl = FloatId;
                dragging = false;
                e.Use();
            }
            if (GUIUtility.hotControl == FloatId)
            {
                if (e.type == EventType.MouseDrag)
                {
                    Vector2 delta = mouse-pointerStart;
                    dragging |= delta.sqrMagnitude > 16;
                    if (dragging) bubble.position = new Vector2(Mathf.Clamp(bubbleStart.x+delta.x,0,1038),
                                                               Mathf.Clamp(bubbleStart.y+delta.y,0,558));
                    e.Use();
                }
                if (e.type == EventType.MouseUp)
                {
                    GUIUtility.hotControl = 0;
                    if (!dragging) Toggle();
                    e.Use();
                }
            }
            Fill(bubble, Ink, disc);
            Fill(new Rect(bubble.x+6,bubble.y+6,50,50), Color.white, disc);
            Fill(new Rect(bubble.x+10,bubble.y+10,42,42), Blue, disc);
            Text(bubble,"NC",Color.white,17,TextAnchor.MiddleCenter,true);
        }
        return expanded && !inspectPath && percentages && labels.Length > 0;
    }

    private void DrawPanel(int id)
    {
        Fill(new Rect(0,0,410,396),Ink);
        Fill(new Rect(2,2,406,392),Color.white);
        Fill(new Rect(0,0,410,52),Ink);
        Text(new Rect(17,0,276,52),"Narrative Companion",Color.white,19,TextAnchor.MiddleLeft,true);
        if (GUI.Button(new Rect(297,8,101,36),"Hide  F8")) Toggle();
        GUI.DragWindow(new Rect(0,0,292,52));
        bool showRoute = choices.Length == 0 || inspectPath;
        if (choices.Length > 0 && GUI.Button(new Rect(282,64,110,36),inspectPath ? "Choices" : "Route"))
        {
            inspectPath = !inspectPath;
            movingPath = false;
            pan = 0;
        }
        Text(new Rect(18,60,254,46),showRoute ? "Your path" : title,Ink,18,TextAnchor.MiddleLeft,true);
        if (showRoute) { DrawRoute(); return; }

        int hovered = -1;
        float height = Mathf.Min(52,174f/choices.Length);
        for (int i=0; i<choices.Length; i++)
        {
            var area = new Rect(18,115+i*height,374,height-5);
            bool over = area.Contains(Event.current.mousePosition);
            if (over) hovered = i;
            Fill(area,over ? Blue : Soft);
            Text(new Rect(29,area.y,percentages ? 268 : 350,area.height),choices[i],over ? Color.white : Ink,16);
            if (percentages)
                Text(new Rect(299,area.y,80,area.height),rates[i],over ? Color.white : Blue,16,TextAnchor.MiddleRight,true);
        }
        Text(new Rect(19,285,370,56),hovered < 0 ? "Hover over a choice for a hint." : hints[hovered],Muted,16);
        if (GUI.Button(new Rect(18,345,186,36),percentages ? "Percentages: on" : "Percentages: off"))
            percentages = !percentages;
        if (percentages && rates.Length > 0 && rates[0] == "—")
            Text(new Rect(211,344,185,38),"No choices yet",Muted,14,TextAnchor.MiddleCenter);
    }

    private void DrawRoute()
    {
        if (history.Length == 0)
        {
            Text(new Rect(25,135,360,120),"Your path starts with the first story node.",Muted,18,TextAnchor.MiddleCenter);
            return;
        }
        var viewport = new Rect(12,117,386,182);
        var e = Event.current;
        if (e.type == EventType.MouseDown && viewport.Contains(e.mousePosition))
        {
            movingPath = true;
            panStart = pan;
            pointerStart = e.mousePosition;
            e.Use();
        }
        if (movingPath && e.type == EventType.MouseDrag)
        {
            pan = Mathf.Clamp(panStart + e.mousePosition.x-pointerStart.x,0,(history.Length-1)*94);
            e.Use();
        }
        if (e.rawType == EventType.MouseUp) movingPath = false;
        GUI.BeginGroup(viewport);
        // Show only possible directions at this decision, never their destinations.
        if (choices.Length > 0)
        {
            float start = 193 + pan;
            for (int i = 0; i < choices.Length; i++)
            {
                float y = 89 + (i - (choices.Length - 1) * .5f) * 52;
                for (int step = 0; step < 24; step++)
                {
                    float progress = step / 24f;
                    float alpha = Mathf.Clamp01(.65f - progress * .48f - pan / 210f);
                    Fill(new Rect(start + step * 4, Mathf.Lerp(89,y,progress),5,3),
                        new Color(.32f,.4f,.52f,alpha));
                }
                Fill(new Rect(start + 84, y-12,24,24),new Color(.32f,.4f,.52f,.28f),disc);
            }
        }
        for (int i=0;i<history.Length;i++)
        {
            float x = 193 + pan + (i-history.Length+1)*94;
            float alpha = Mathf.Clamp01(1 - Mathf.Abs(x-193)/210f);
            bool current = i == history.Length-1;
            Color tint = current ? Blue : Ink;
            tint.a = alpha;
            if (i>0) Fill(new Rect(x-94,88,94,3),new Color(.32f,.4f,.52f,alpha*.5f));
            if (!current && x >= -30 && x <= 420)
            {
                Fill(new Rect(x,44,2,44),new Color(.32f,.4f,.52f,alpha*.25f));
                Fill(new Rect(x-5,38,10,10),new Color(.32f,.4f,.52f,alpha*.4f),disc);
            }
            if (x < -30 || x > 420) continue;
            Fill(new Rect(x-24,65,48,48),tint,disc);
            Text(new Rect(x-32,65,64,48),history[i],new Color(1,1,1,alpha),14,TextAnchor.MiddleCenter,true);
            if (current) Text(new Rect(x-45,118,90,27),"Current",tint,14,TextAnchor.MiddleCenter);
        }
        GUI.EndGroup();
        Text(new Rect(12,293,386,40),"Drag to explore your path",Muted,16,TextAnchor.MiddleCenter);
        if (GUI.Button(new Rect(123,340,164,36),"Center current")) pan = 0;
    }
}
