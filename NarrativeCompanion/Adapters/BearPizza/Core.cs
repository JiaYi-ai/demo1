// Private compatibility types used by the three Windows test players only.
using System;
using System.Diagnostics;
using System.Drawing;
using DColor=System.Drawing.Color;
namespace UnityEngine {
 public class Object {
  public HideFlags hideFlags {get;set;}
  public static implicit operator bool(Object obj){return obj!=null;}
  public static void Destroy(Object obj){var d=obj as IDisposable;if(d!=null)d.Dispose();}
 }
 public enum HideFlags {HideAndDontSave=61}
 public enum TextureFormat {RGBA32=4}
 public enum TextureWrapMode {Clamp=1}
 public enum KeyCode {None=0,F8=289}
 public class Texture:Object {
  public int width{get;protected set;} public int height{get;protected set;}
  public TextureWrapMode wrapMode {get;set;}
 }
 public class RenderTexture:Texture {public static RenderTexture active{get{return null;}}}
 public class Texture2D:Texture,IDisposable {
  public static Bitmap Backdrop;
  public Bitmap Image;
  private static readonly Texture2D White = new Texture2D(1,1,TextureFormat.RGBA32,false);
  public static Texture2D whiteTexture{get{return White;}}
  public Texture2D(int w,int h,TextureFormat fmt,bool mip){width=w;height=h;}
  public void ReadPixels(Rect r,int x,int y,bool mip){
   if(Backdrop==null)throw new InvalidOperationException();
   Dispose();
   Image=new Bitmap(68,54);
   using(var g=Graphics.FromImage(Image)){
    g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
    g.DrawImage(Backdrop,new Rectangle(0,0,68,54),new Rectangle((int)r.x,620-(int)(r.y+r.height),(int)r.width,(int)r.height),GraphicsUnit.Pixel);
   }
  }
  public Color GetPixelBilinear(float u,float v){
   var c=Image.GetPixel(Mathf.Clamp((int)(68*u),0,67),Mathf.Clamp((int)((1-v)*54),0,53));
   return new Color(c.R/255f,c.G/255f,c.B/255f,1);
  }
  public void SetPixels(Color[] data){
   if(Image==null)Image=new Bitmap(width,height);
   for(int i=0;i<data.Length;i++)Image.SetPixel(i%width,height-1-i/width,data[i].value);
  }
  public void Apply(bool mip,bool discard){}
  public void Dispose(){if(Image!=null)Image.Dispose();Image=null;}
 }
 public struct Vector2 {
  public float x,y; public Vector2(float xx,float yy){x=xx;y=yy;}
  public float sqrMagnitude{get{return x*x+y*y;}}
  public static Vector2 operator +(Vector2 a,Vector2 b){return new Vector2(a.x+b.x,a.y+b.y);}
  public static Vector2 operator -(Vector2 a,Vector2 b){return new Vector2(a.x-b.x,a.y-b.y);}
 }
 public struct Rect {
  public float x{get;set;} public float y{get;set;} public float width{get;set;} public float height{get;set;}
  public Rect(float a,float b,float w,float h):this(){x=a;y=b;width=w;height=h;}
  public Vector2 position{get{return new Vector2(x,y);}set{x=value.x;y=value.y;}}
  public float xMax{get{return x+width;}}
  public RectangleF bounds{get{return new RectangleF(x,y,width,height);}}
  public bool Contains(Vector2 v){return bounds.Contains(v.x,v.y);}
 }
 public struct Color {
  public float r,g,b,a;
  public Color(float R,float G,float B,float A=1){r=R;g=G;b=B;a=A;}
  public static Color white{get{return new Color(1,1,1);}}
  static int Byte(float v){return (int)Math.Round(Mathf.Clamp01(v)*255);}
  public DColor value{get{return DColor.FromArgb(Byte(a),Byte(r),Byte(g),Byte(b));}}
  public static Color operator +(Color c,Color d){return new Color(c.r+d.r,c.g+d.g,c.b+d.b,c.a+d.a);}
  public static Color operator *(Color c,float k){return new Color(c.r*k,c.g*k,c.b*k,c.a*k);}
 }
 public struct Color32 {
  Color c;public Color32(byte r,byte g,byte b,byte a){c=new Color(r/255f,g/255f,b/255f,a/255f);}
  public static implicit operator Color(Color32 v){return v.c;}
 }
 public class RectOffset {public RectOffset(int a,int b,int c,int d){}}
 public static class Time{
  static readonly Stopwatch clock=Stopwatch.StartNew();
  public static float unscaledTime{get{return (float)clock.Elapsed.TotalSeconds;}}
 }
 public static class Screen {public static int width{get{return 1100;}} public static int height{get{return 620;}}}
 public static class Mathf {
  public static int RoundToInt(float v){return (int)Math.Round(v);}
  public static int Clamp(int v,int min,int max){return Math.Min(max,Math.Max(min,v));}
  public static float Clamp(float v,float min,float max){return Math.Min(max,Math.Max(min,v));}
  public static float Clamp01(float v){return Clamp(v,0,1);}
  public static float Abs(float v){return Math.Abs(v);}
  public static float Lerp(float a,float b,float t){return a+(b-a)*t;}
  public static float Min(float a,float b){return Math.Min(a,b);}
  public static int Max(int a,int b){return Math.Max(a,b);}
  public static int CeilToInt(float v){return (int)Math.Ceiling(v);}
 }
}