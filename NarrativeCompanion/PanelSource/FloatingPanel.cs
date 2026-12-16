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
    private static readonly Color Glass = new Color32(22,35,31,179);
    private static readonly Color Paper = new Color32(247,250,248,255);
    private static readonly Color Soft = new Color32(214,227,220,255);
    private static readonly Color Mint = new Color32(200,223,209,255);
    private static readonly Color Ink = new Color32(25,51,42,255);
    private const int FloatId = 774106, PanelId = 774107;
    private const int W = 410, H = 324;

    private static Color Fade(Color c, float alpha) { c.a = alpha; return c; }
    private static void Fill(Rect r, Color color, float radius = 0)
    {
        if (Event.current.type != EventType.Repaint) return;
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0f,radius);
    }

    private readonly GUIStyle[] styles = new GUIStyle[3 * 2 * 32];
    private void Text(Rect area, string text, Color color, int size,
                      TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false)
    {
        if (Event.current.type != EventType.Repaint) return;
        int index = size + (bold ? 32 : 0) + (anchor == TextAnchor.MiddleCenter ? 64 :
                     anchor == TextAnchor.MiddleRight ? 128 : 0);
        var s = styles[index];
        if (s == null)
        {
            s = new GUIStyle(GUI.skin.label) {
                fontSize = size, alignment = anchor, richText = false, wordWrap = true,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, padding = new RectOffset(0,0,0,0)
            };
            styles[index] = s;
        }
        s.normal.textColor = s.hover.textColor = color;
        GUI.Label(area, text, s);
    }

    private bool ActionText(Rect area, string label, int size, bool bold = true)
    {
        bool over = area.Contains(Event.current.mousePosition);
        if (over) Fill(area,Fade(Paper,.09f),9);
        Text(area,label,over ? Paper : Soft,size,TextAnchor.MiddleCenter,bold);
        return GUI.Button(area,GUIContent.none,GUIStyle.none);
    }

    // Only sample the panel footprint, in memory. Limit readbacks to 6 Hz.
    // The unblurred pixels never leave the renderer or enter network events.
    private Texture2D sample, frost;
    private const int Columns = 68, Rows = 54;
    private readonly Color[] pixels = new Color[Columns * Rows], temp = new Color[Columns * Rows];
    private float nextSample;
    private bool tintOnly;
    private void Blur(Color[] from, Color[] to, int dx, int dy)
    {
        for(int y=0;y<Rows;y++)
        for(int x=0;x<Columns;x++)
        {
            Color sum = new Color(0,0,0,0);
            for (int k=-2;k<=2;k++)
                sum += from[Mathf.Clamp(y+dy*k,0,Rows-1)*Columns+Mathf.Clamp(x+dx*k,0,Columns-1)];
            sum.a=5;
            to[y*Columns+x] = sum * .2f;
        }
    }

    private void Background()
    {
        if (Event.current.type != EventType.Repaint) return;
        Rect area = new Rect(0,0,W,H);
        if (!tintOnly && Time.unscaledTime >= nextSample)
        {
            nextSample = Time.unscaledTime + 1f/6;
            try
            {
                float sx = Screen.width/1100f, sy = Screen.height/620f;
                int w = Mathf.RoundToInt(W*sx), h = Mathf.RoundToInt(H*sy);
                int left = Mathf.Clamp(Mathf.RoundToInt(window.x*sx),0,Screen.width-w);
                int bottom = Mathf.Clamp(Mathf.RoundToInt((620-window.y-H)*sy),0,Screen.height-h);
                if(w>0 && h>0 && (long)w*h<=1200000 && !RenderTexture.active)
                {
                    if (!sample || sample.width!=w || sample.height!=h)
                    {
                        if (sample) UnityEngine.Object.Destroy(sample);
                        sample = new Texture2D(w,h,TextureFormat.RGBA32,false);
                        sample.hideFlags = HideFlags.HideAndDontSave;
                    }
                    sample.ReadPixels(new Rect(left,bottom,w,h),0,0,false);
                    for(int y=0;y<Rows;y++)
                    for(int x=0;x<Columns;x++)
                        pixels[y*Columns+x]=sample.GetPixelBilinear((x+.5f)/Columns,(y+.5f)/Rows);
                    Blur(pixels,temp,1,0); Blur(temp,pixels,0,1);
                    if (!frost)
                    {
                        frost = new Texture2D(Columns,Rows,TextureFormat.RGBA32,false);
                        frost.hideFlags = HideFlags.HideAndDontSave;
                        frost.wrapMode = TextureWrapMode.Clamp;
                    }
                    frost.SetPixels(pixels);
                    frost.Apply(false,false);
                }
                else if (frost) { UnityEngine.Object.Destroy(frost); frost=null; }
            }
            catch (Exception) { tintOnly = true; Dispose(); }
        }
        if (frost) GUI.DrawTexture(area,frost,ScaleMode.StretchToFill,true,0,Color.white,0f,20f);
        Fill(area,Glass,20);
        GUI.DrawTexture(area,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Fade(Paper,.25f),1f,20f);
    }

    public void Dispose()
    {
        if (sample) UnityEngine.Object.Destroy(sample);
        if (frost) UnityEngine.Object.Destroy(frost);
        sample = frost = null;
    }

    private void Toggle()
    {
        expanded = !expanded;
        movingPath = false;
        dragging = false;
        inspectPath = false;
        pan = 0;
        if (!expanded) { Dispose(); return; }
        nextSample = 0;
        float left = bubble.x > 550 ? bubble.xMax - W : bubble.x;
        window = new Rect(Mathf.Clamp(left,8,682), Mathf.Clamp(bubble.y - 50,8,620-H-8),W,H);
    }

    public bool Draw(string[] route, string[] labels, string[] tooltips, string[] values, string heading)
    {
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
            Fill(bubble,Glass,31);
            if (e.type==EventType.Repaint)
                GUI.DrawTexture(new Rect(bubble.x+5,bubble.y+5,52,52),Texture2D.whiteTexture,
                    ScaleMode.StretchToFill,true,0,Fade(Paper,.4f),1f,26f);
            Text(bubble,"NC",Paper,17,TextAnchor.MiddleCenter,true);
        }
        return expanded && !inspectPath && percentages && labels.Length > 0;
    }

    private void DrawPanel(int id)
    {
        Background();
        if (ActionText(new Rect(354,7,44,44),"×",26,false)) { Toggle(); return; }
        if (choices.Length > 0 && ActionText(new Rect(255,7,94,44),inspectPath ? "Choices" : "Route",14))
        {
            inspectPath = !inspectPath;
            movingPath = false;
            pan = 0;
        }
        GUI.DragWindow(new Rect(0,0,250,56));
        bool showRoute = choices.Length == 0 || inspectPath;
        string caption = showRoute ? "Your path" : title;
        int separator = caption.IndexOf(" · ",StringComparison.Ordinal);
        if(separator>=0)
        {
            Text(new Rect(181,7,68,44),caption.Substring(separator+3),Soft,13);
            caption = caption.Substring(0,separator);
        }
        Text(new Rect(20,7,separator<0 ? 226 : 160,44),caption,Paper,21,TextAnchor.MiddleLeft,true);
        Fill(new Rect(20,262,370,1),Fade(Paper,.17f));
        if (showRoute) { DrawRoute(); return; }

        int hovered = -1;
        float height = Mathf.Min(51,153f/choices.Length);
        for (int i=0;i<choices.Length;i++)
        {
            var area = new Rect(20,64+i*height,370,height-7);
            bool over = area.Contains(Event.current.mousePosition);
            if (over) hovered=i;
            Fill(area,over ? Mint : Fade(Paper,.09f),9);
            Text(new Rect(34,area.y,percentages ? 264 : 342,area.height),choices[i],over ? Ink : Paper,16);
            if (percentages)
                Text(new Rect(298,area.y,78,area.height),rates[i],over ? Ink : Paper,16,TextAnchor.MiddleRight,true);
        }
        Text(new Rect(21,215,368,40),hovered < 0 ? "Hover over a choice for a hint." : hints[hovered],Soft,14);
        if(GUI.Button(new Rect(18,270,172,44),GUIContent.none,GUIStyle.none)) percentages=!percentages;
        Fill(new Rect(20,281,40,22),percentages ? Mint : Fade(Paper,.23f),11);
        Fill(new Rect(percentages ? 41 : 23,284,16,16),percentages ? Ink : Paper,8);
        Text(new Rect(71,270,125,44),"Percentages",Soft,14);
        if (percentages && rates.Length>0)
        {
            string status = rates[0]=="—" ? "No choices yet" : rates[0]=="N/A" ? "Data unavailable" : "";
            Text(new Rect(193,270,196,44),status,Soft,13,TextAnchor.MiddleRight);
        }
    }

    private void DrawRoute()
    {
        if(history.Length==0)
        {
            Text(new Rect(25,95,360,120),"Your path starts with the first story node.",Soft,16,TextAnchor.MiddleCenter);
            return;
        }
        var viewport = new Rect(14,75,382,166);
        var e=Event.current;
        if (e.type==EventType.MouseDown && e.button==0 && viewport.Contains(e.mousePosition))
        {
            movingPath=true;
            panStart=pan;
            pointerStart=e.mousePosition;
            e.Use();
        }
        if(movingPath && e.type==EventType.MouseDrag)
        {
            pan=Mathf.Clamp(panStart+e.mousePosition.x-pointerStart.x,0,(history.Length-1)*78);
            e.Use();
        }
        if(e.rawType==EventType.MouseUp) movingPath=false;
        GUI.BeginGroup(viewport);
        // A branch conveys a direction, never the destination or outcome.
        float start=191+pan;
        for(int i=0;i<choices.Length;i++)
        {
            float y=76+(i-(choices.Length-1)*.5f)*Mathf.Min(48,126f/Mathf.Max(1,choices.Length-1));
            for(int j=0;j<46;j++)
                Fill(new Rect(start+2*j,Mathf.Lerp(76,y,j/50f),2.5f,2),Fade(Mint,.46f));
            Fill(new Rect(start+91,y-10,20,20),Fade(Paper,.55f),10);
            Fill(new Rect(start+92,y-9,18,18),Ink,9);
        }
        for (int i=0;i<history.Length;i++)
        {
            float x=start+(i-history.Length+1)*78;
            if(x < -60 || x > 442) continue;
            bool current=i==history.Length-1;
            float a=Mathf.Clamp01((191-Mathf.Abs(x-191))/42f);
            if(i>0) Fill(new Rect(x-54,75,30,2),Fade(Mint,.56f));
            if(!current)
            {
                Fill(new Rect(x-1,32,2,20),Fade(Mint,.3f*a));
                Fill(new Rect(x-4,27,8,8),Fade(Mint,.55f*a),4);
                Fill(new Rect(x-24,52,48,48),Fade(Paper,.3f*a),24);
                Fill(new Rect(x-23,53,46,46),Fade(Ink,a),23);
            }
            else
            {
                Fill(new Rect(x-31,45,62,62),Fade(Mint,.23f*a),31);
                Fill(new Rect(x-24,52,48,48),Fade(Mint,a),24);
                Text(new Rect(x-45,114,90,28),"Current",Fade(Mint,a),13,TextAnchor.MiddleCenter,true);
            }
            Text(new Rect(x-32,52,64,48),history[i],Fade(current ? Ink : Paper,a),14,TextAnchor.MiddleCenter,true);
        }
        GUI.EndGroup();
        Text(new Rect(21,270,205,44),"Drag to explore your path",Soft,13);
        if(ActionText(new Rect(260,270,140,44),"Center current",14)) pan=0;
    }
}
