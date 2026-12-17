using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using DColor=System.Drawing.Color;
namespace UnityEngine {
 public enum EventType {MouseDown=0,MouseUp=1,MouseMove=2,MouseDrag=3,KeyDown=4,KeyUp=5,Repaint=7,Used=12}
 public class Event {
  public static Event current{get;set;} public EventType type{get;set;} public EventType rawType{get;set;}
  public Vector2 mousePosition{get;set;} public int button{get;set;} public KeyCode keyCode{get;set;}
  public void Use(){type=EventType.Used;}
 }
 public enum ScaleMode {StretchToFill}
 public static class GUIUtility {public static int hotControl{get;set;}}
 public class GUIContent {public static readonly GUIContent none=new GUIContent();}
 public class GUIStyleState {public Color textColor{get;set;}}
 public class GUIStyle {
  public GUIStyle(GUIStyle other){}
  public static GUIStyle none {get{return null;}}
  public int fontSize{get;set;}
  public TextAnchor alignment{get;set;}
  public bool richText{get;set;}
  public bool wordWrap{get;set;}
  public FontStyle fontStyle{get;set;}
  public RectOffset padding{get;set;}
  public GUIStyleState normal{get;private set;}=new GUIStyleState();
  public GUIStyleState hover{get;private set;}=new GUIStyleState();
 }
 public class GUISkin {
  public GUIStyle label{get;private set;}=new GUIStyle(null);
  public GUIStyle button=new GUIStyle(null),toggle=new GUIStyle(null);
 }
 public struct Matrix4x4 { public static Matrix4x4 Scale(Vector3 v){return new Matrix4x4();} }
 public struct Vector3 {public Vector3(float x,float y,float z){}}

 public static class GUI {
  public static string Game, Title;
  public static bool UsingPanel;
  public static Rect? VisibleWindow;
  public static bool Over;
  public static Action<string> Trace;
  static bool moving;
  static Vector2 dragOrigin, windowOrigin, initialPosition;
  static RectangleF? pressedButton;
  public delegate void WindowFunction(int id);
  public static Rect Window(int id,Rect r,WindowFunction fn,GUIContent content,GUIStyle style){
   var e=Event.current;
   Vector2 mouse=e.mousePosition;
   if(moving && e.type==EventType.MouseDrag){
    r.position=initialPosition+mouse-dragOrigin;
    r.x=Mathf.Clamp(r.x,0,1100-r.width);r.y=Mathf.Clamp(r.y,0,620-r.height);
    e.Use();
   }
   if(e.type==EventType.MouseDown)pressedButton=null;
   if(e.type==EventType.MouseUp) moving=false;
   VisibleWindow=r;
   Over=r.Contains(mouse);
   windowOrigin=r.position;
   e.mousePosition=mouse-r.position;
   GraphicsState saved=canvas==null?null:canvas.Save();
   if(saved!=null)canvas.TranslateTransform(r.x,r.y);
   try {fn(id);}finally{if(saved!=null)canvas.Restore(saved);e.mousePosition=mouse;}
   return r;
  }
  public static void DragWindow(Rect r){
   var e=Event.current;
   if(e.type==EventType.MouseDown&&r.Contains(e.mousePosition)){
    initialPosition=windowOrigin;dragOrigin=e.mousePosition+windowOrigin; moving=true;e.Use();
   }
  }
  public static void CancelDrag(){moving=false;pressedButton=null;GUIUtility.hotControl=0;}
  static GraphicsState clip;
  public static void BeginGroup(Rect r){
   if(canvas==null)return;
   clip=canvas.Save();canvas.SetClip(r.bounds,CombineMode.Intersect);canvas.TranslateTransform(r.x,r.y);
  }
  public static void EndGroup(){if(canvas!=null&&clip!=null){canvas.Restore(clip);clip=null;}}
  public static bool Button(Rect r,GUIContent content,GUIStyle style){
   if(r.y==270 && r.x==18)return false; // Local-only adapter
   var e=Event.current;
   if(!r.Contains(e.mousePosition))return false;
   hot=true;
   if(e.type==EventType.MouseDown){pressedButton=r.bounds;e.Use();}
   if(e.type==EventType.MouseUp&&pressedButton==r.bounds){pressedButton=null;e.Use();return true;}
   return false;
  }
  static GraphicsPath Rounded(RectangleF b,float radius){
   var path=new GraphicsPath();float d=Math.Min(2*radius,Math.Min(b.Width,b.Height));
   if(d<=0){path.AddRectangle(b);return path;}
   if(d==b.Width&&d==b.Height){path.AddEllipse(b);return path;}
   path.AddArc(b.Left,b.Top,d,d,180,90);path.AddArc(b.Right-d,b.Top,d,d,270,90);
   path.AddArc(b.Right-d,b.Bottom-d,d,d,0,90);path.AddArc(b.Left,b.Bottom-d,d,d,90,90);path.CloseFigure();return path;
  }
  public static void DrawTexture(Rect r,Texture tex,ScaleMode mode,bool alpha,float aspect,Color color,float border,float radius){
   if(canvas==null||color.a<=0)return;
   if(VisibleWindow.HasValue && (r.y==281&&r.x==20 || r.y==284&&r.x==23))return;
   if(!VisibleWindow.HasValue && r.Contains(Event.current.mousePosition)){hot=Over=true;}
   using(var path=Rounded(r.bounds,radius)){
    if(tex==Texture2D.whiteTexture && (radius==31&&r.width==62||r.width==410&&r.height==324) && border==0) {
      using(var bg=new SolidBrush(DColor.FromArgb(22,35,31)))canvas.FillPath(bg,path);
    }
    if(tex!=Texture2D.whiteTexture){
     var img=((Texture2D)tex).Image;
     if(img!=null){var s=canvas.Save();canvas.SetClip(path,CombineMode.Intersect);canvas.DrawImage(img,r.bounds);canvas.Restore(s);}
    }else if(border>0){using(var pen=new Pen(color.value,border))canvas.DrawPath(pen,path);}
    else using(var br=new SolidBrush(color.value))canvas.FillPath(br,path);
   }
  }
  public static void Label(Rect r,string text,GUIStyle style){
   if(Trace!=null)Trace(text);
   if(text=="Percentages"){text="Local only";r.x=21;}
   if(canvas==null)return;
   using(var font=new Font("Segoe UI",text.Length>32?13:style.fontSize,style.fontStyle==FontStyle.Bold?System.Drawing.FontStyle.Bold:System.Drawing.FontStyle.Regular,GraphicsUnit.Pixel))
   using(var br=new SolidBrush(style.normal.textColor.value))
   using(var f=new StringFormat()){
    f.LineAlignment=StringAlignment.Center;
    f.Alignment=style.alignment==TextAnchor.MiddleRight?StringAlignment.Far:style.alignment==TextAnchor.MiddleCenter?StringAlignment.Center:StringAlignment.Near;
    canvas.DrawString(text,font,br,r.bounds,f);
   }
  }
  public static GUISkin skin{get;private set;}=new GUISkin();
  public static Matrix4x4 matrix;
  public static Color contentColor;
  public static Graphics canvas;
  public static PointF mouse=new PointF(-1,-1);
  public static PointF click=new PointF(-1,-1);
  public static bool hot;
  static void Draw(Rect r, string text, bool button) {
   if(canvas==null)return;
   using(var font=new Font("Segoe UI",button?skin.button.fontSize:skin.label.fontSize,System.Drawing.FontStyle.Regular,GraphicsUnit.Pixel))
   using(var format=new StringFormat()){
    format.LineAlignment=StringAlignment.Center;
    format.Alignment=button?StringAlignment.Center:StringAlignment.Near;
    canvas.DrawString(text,font,Brushes.White,r.bounds,format);
   }
  }
  public static void Label(Rect r,string text){Draw(r,text,false);}
  public static bool Toggle(Rect r,bool active,string label){return UsingPanel && label.Contains("Floating");}
  public static bool Button(Rect r,string text){
   if(text=="DETECTIVE"||text=="ROMANCE"||text=="ADVENTURE"){
    if(text!=Game.ToUpperInvariant())return false;
    r=new Rect(60,260,550,58);
    text=Title;
   }
   bool over=r.bounds.Contains(mouse);
   hot|=over;
   if(canvas!=null){
    using(var brush=new SolidBrush(over?DColor.FromArgb(79,101,119):DColor.FromArgb(50,65,77)))canvas.FillRectangle(brush,r.bounds);
    using(var pen=new Pen(DColor.FromArgb(115,137,154)))canvas.DrawRectangle(pen,r.bounds.X,r.bounds.Y,r.bounds.Width,r.bounds.Height);
   }
   Draw(r,text,true);
   return r.bounds.Contains(click);
  }
 }
}