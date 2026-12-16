// Headless IMGUI recorder for renderer tests. Never part of the player assembly.
using System;
using System.Collections.Generic;

namespace UnityEngine {
 public enum KeyCode { F8=119 }
 public enum EventType {Repaint,KeyUp,KeyDown,MouseDown,MouseDrag,MouseUp,Used}
 public class Event { public static Event current; public EventType type,rawType; public Vector2 mousePosition; public int button; public KeyCode keyCode; public void Use(){type=EventType.Used;} }
 public class Object { public static void Destroy(Object x){} public static implicit operator bool(Object x)=>x!=null; }
 public class Texture:Object {}
 public enum TextureFormat {RGBA32}
 public enum HideFlags {HideAndDontSave}
 public enum TextureWrapMode {Clamp}
 public enum ScaleMode {StretchToFill}
 public static class Screen {public static int width=1100,height=620;}
 public static class RenderTexture {public static bool active;}
 public static class Time {public static float unscaledTime;}
 public class Texture2D:Texture {
  public static Texture2D whiteTexture=new Texture2D(1,1,0,false);
  public int width,height;public HideFlags hideFlags;public TextureWrapMode wrapMode;
  public Texture2D(int w,int h,TextureFormat t,bool mip){width=w;height=h;}
  public void Apply(bool a,bool b){}
  public void ReadPixels(Rect r,int x,int y,bool mip){if(r.x<0||r.y<0||r.xMax>Screen.width||r.y+r.height>Screen.height)throw new Exception("bounds");}
  public Color GetPixelBilinear(float x,float y)=>new Color(x,y,0);
  public void SetPixels(Color[] px){if(px.Length!=width*height)throw new Exception("pixels");}
 }
 public struct Vector2 {
  public float x,y;public Vector2(float a,float b){x=a;y=b;}
  public static Vector2 operator +(Vector2 a,Vector2 b)=>new Vector2(a.x+b.x,a.y+b.y);
  public static Vector2 operator -(Vector2 a,Vector2 b)=>new Vector2(a.x-b.x,a.y-b.y);
  public float sqrMagnitude=>x*x+y*y;
 }
 public struct Rect {
  public float x,y,width,height; public Rect(float a,float b,float c,float d){x=a;y=b;width=c;height=d;}
  public Vector2 position{get=>new Vector2(x,y);set{x=value.x;y=value.y;}}
  public float xMax=>x+width;
  public bool Contains(Vector2 v)=>v.x>=x&&v.x<xMax&&v.y>=y&&v.y<y+height;
 }
 public struct Color{
  public float r,g,b,a;
  public Color(float r,float g,float b,float a=1){this.r=r;this.g=g;this.b=b;this.a=a;}
  public static Color white=>new Color(1,1,1);
  public static Color operator +(Color a,Color b)=>new Color(a.r+b.r,a.g+b.g,a.b+b.b,a.a+b.a);
  public static Color operator *(Color a,float b)=>new Color(a.r*b,a.g*b,a.b*b,a.a*b);
  public string Css=>string.Format("#{0:X2}{1:X2}{2:X2}{3:X2}",(int)Math.Round(r*255),(int)Math.Round(g*255),(int)Math.Round(b*255),(int)Math.Round(a*255));
 }
 public struct Color32{
  Color c;public Color32(byte r,byte g,byte b,byte a){c=new Color(r/255f,g/255f,b/255f,a/255f);}
  public static implicit operator Color(Color32 v)=>v.c;
 }
 public class RectOffset {public RectOffset(int a,int b,int c,int d){}}
 public enum TextAnchor {MiddleLeft,MiddleCenter,MiddleRight}
 public enum FontStyle {Bold,Normal}
 public static class GUIUtility {public static int hotControl;}
 public class GUIContent {public static GUIContent none;}
 public class GUIStyle {
  public GUIStyle(GUIStyle s){} public static GUIStyle none;public int fontSize;public TextAnchor alignment;public bool richText,wordWrap;
  public FontStyle fontStyle;public RectOffset padding;
  public class State{public Color textColor;}
  public State normal=new State(),hover=new State();
 }
 public class GUI{
  public static List<string> seen=new();public static List<object[]> commands=new();
  public static GUI skin=new GUI();public GUIStyle label;
  static float dx,dy;
  public static void DrawTexture(Rect a,Texture t,ScaleMode sm,bool blend,float ar,Color c,float stroke,float radius){
   if(t!=Texture2D.whiteTexture)return;
   commands.Add(new object[]{0,a.x+dx,a.y+dy,a.width,a.height,c.Css,stroke,radius});
  }
  public static void Label(Rect a,string s,GUIStyle g){
   seen.Add(s);commands.Add(new object[]{1,a.x+dx,a.y+dy,a.width,a.height,g.normal.textColor.Css,s,g.fontSize,(int)g.alignment,g.fontStyle==FontStyle.Bold});
  }
  public static bool Button(Rect r,GUIContent c,GUIStyle s){
   var e=Event.current;if(e.type!=EventType.MouseUp||!r.Contains(e.mousePosition))return false;e.Use();return true;
  }
  public static Rect Window(int id,Rect r,Action<int> draw,GUIContent c,GUIStyle s){draw(id);return r;}
  public static void DragWindow(Rect r){}
  public static void BeginGroup(Rect r){dx=r.x;dy=r.y;}
  public static void EndGroup(){dx=dy=0;}
 }
 public class Mathf{
  public static int RoundToInt(float x)=>(int)Math.Round(x);
  public static int Clamp(int x,int a,int b)=>Math.Clamp(x,a,b);
  public static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);
  public static float Clamp01(float x)=>Clamp(x,0f,1f);
  public static float Abs(float x)=>Math.Abs(x);
  public static float Lerp(float x,float y,float a)=>x+(y-x)*a;
  public static float Min(float a,float b)=>Math.Min(a,b);
  public static int Max(int a,int b)=>Math.Max(a,b);
 }
}
