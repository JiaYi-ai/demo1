using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

using UnityEngine;
using C=System.Drawing.Color;
using Timer=System.Windows.Forms.Timer;
using Debug=System.Diagnostics.Debug;
class Desktop : Form {
 public const string Title="Bear With Me";
 const string Profile="Bear With Me The Pizza Chronicles (Prequel)_Game adapters.json";
 const string Digest="51D6DE5426BD5740F4D07A913A94C8DC5EB358767842CEFAC1DF297B827B15F3";
 class Frame {public string[] path,labels,ids; public string node,choice;}
 class Spec {public string node;public string[] hints;}
 class Catalog {public string game,version,build;public Spec[] decisions;}
 delegate bool Panel(string[] path,string[] labels,string[] hints,string[] rates,string heading);
 Panel draw;
 Action release;
 readonly JavaScriptSerializer json=new JavaScriptSerializer();
 readonly Timer clock=new Timer{Interval=50};
 readonly Process game;
 readonly Spec[] decisions;
 readonly StatisticsClient stats;
 bool polling,showRates;
 float next,expires,statusUntil;
 string status;
 int generation;
 async void Fetch(Frame f,int ticket){
  polling=true;
  try{
   var result=await stats.Query(f.path.Last(),f.ids);
   if(ticket!=generation||f!=state||IsDisposed)return;
   rates=result;expires=Time.unscaledTime+7;Invalidate();
  }finally{polling=false;}
 }
 async void Confirm(Frame f,string choice){
   var message=await stats.Confirm(f.path.Last(),choice,f.ids);
   if(IsDisposed||message==null)return;
   status=message;statusUntil=Time.unscaledTime+5;next=0;
 }
 Frame state=new Frame{path=new string[0],labels=new string[0],ids=new string[0]};
 string[] hints={}, rates={};
 int page;
 bool dragging, registered;
 const int Hot=381;
 const int W=1100,H=620;
 Rectangle pager;
 int count;
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
 [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rectangle rect);
 [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point p);
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,int mods,int key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x80;return p;}}
 static string Root=Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".."));
 static string Local=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FYP-StoryTests","bear_pizza");
 static byte[] Verified(){
  byte[] bytes=File.ReadAllBytes(Path.Combine(Root,"NarrativePanel.dll"));
  using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","")!=Digest)
    throw new InvalidDataException("Please use the matching NarrativePanel.dll from Downloads.");
  return bytes;
 }
 static Permission Consent(){
  string path=Path.Combine(Local,"permission.txt");
  if((Control.ModifierKeys & Keys.Shift)==0 && File.Exists(path)){
   var text=File.ReadAllText(path);
   if(text=="off"||text=="local")return new Permission{Allow=text=="local"};
  }
  var p=Permission.Ask();
  try{
   if(p.Remember){Directory.CreateDirectory(Local);File.WriteAllText(path,p.Allow?"local":"off");}
   else if(File.Exists(path))File.Delete(path);
  }catch(IOException){}catch(UnauthorizedAccessException){}
  return p;
 }
 Desktop(Process parent,byte[] dll,bool share){
  game=parent;
  var profile=json.Deserialize<Catalog>(File.ReadAllText(Path.Combine(Root,Profile)));
  decisions=profile.decisions;
  stats=new StatisticsClient(profile.game,profile.version,profile.build,Local,share);
  if(share&&!stats.Sharing){status="Sharing unavailable";statusUntil=Time.unscaledTime+15;}
  var panel=Activator.CreateInstance(Assembly.Load(dll).GetType("FloatingPanel",true));
  draw=(Panel)Delegate.CreateDelegate(typeof(Panel),panel,"Draw");
  release=(Action)Delegate.CreateDelegate(typeof(Action),panel,"Dispose");
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;
  AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;
  BackColor=TransparencyKey=C.Fuchsia;ClientSize=new Size(W,H);
  Text=Title+" · NC";clock.Tick+=delegate{Sync();};
 }
 void Sync(){
  if(game.HasExited){Close();return;}
  var hwnd=GetForegroundWindow(); uint id;
  GetWindowThreadProcessId(hwnd,out id);
  Rectangle rc;Point origin=new Point();
  if(id!=game.Id||!GetClientRect(hwnd,out rc)||rc.Width<280||rc.Height<160||!ClientToScreen(hwnd,ref origin)){
   ReleaseKey();if(Visible)Hide();return;
  }
  float scale=Math.Min(1f,Math.Min(rc.Width/(float)W,rc.Height/(float)H));
  int w=(int)(W*scale),h=(int)(H*scale);
  var bounds=new Rectangle(origin.X+rc.Width-w,origin.Y+(rc.Height-h)/2,w,h);
  if(Bounds!=bounds)Bounds=bounds;
  if(!Visible)Show();
  if(!registered)registered=RegisterHotKey(Handle,Hot,0x4000,(int)Keys.F8);
  Invalidate();
 }
 void ReleaseKey(){if(registered){UnregisterHotKey(Handle,Hot);registered=false;}}
 protected override void WndProc(ref Message m){
  if(m.Msg==0x312 && (int)m.WParam==Hot){
    GUI.CancelDrag();dragging=false;
    Render(EventType.KeyDown,Point.Empty,KeyCode.F8);Render(EventType.KeyUp,Point.Empty,KeyCode.F8);Invalidate();return;
  }
  base.WndProc(ref m);
 }
 void Receive(string line){
  if(line==null){Close();return;}
  if(line.Length>20000)return;
  var s=json.Deserialize<Frame>(line);
  if(s==null)return;
  if(s.choice!=null){
   if(stats.Sharing && s.node!=null && state.path.LastOrDefault()==s.node && state.ids.Contains(s.choice))
    Confirm(state,s.choice);
   return;
  }
  if(s.path==null||s.path.Length>6||s.labels==null||s.ids==null||s.labels.Length!=s.ids.Length||s.labels.Length>11)return;
  var spec=decisions.FirstOrDefault(d=>d.node==s.path.LastOrDefault());
  if(s.labels.Length>0&&(spec==null||s.ids.Any(i=>i==null||!i.StartsWith("C")||!int.TryParse(i.Substring(1),out int n)||n<=0||n>spec.hints.Length)))return;
  state=s;page=0;generation++;next=expires=0;
  hints=s.ids.Select(i=>spec.hints[int.Parse(i.Substring(1))-1]).ToArray();
  rates=s.ids.Select(i=>"...").ToArray();Invalidate();
 }
 bool showingList;
 string[] Slice(string[] a){return a.Skip(page*3).Take(3).ToArray();}
 void Render(EventType type,Point pos,KeyCode key=KeyCode.None){
  UnityEngine.Event.current=new UnityEngine.Event{type=type,rawType=type,mousePosition=new Vector2(pos.X,pos.Y),keyCode=key};
  GUI.VisibleWindow=null;GUI.Over=false;
  if(type==EventType.Repaint)showingList=false;
  bool requested=draw(state.path,Slice(state.labels),Slice(hints),Slice(rates),"Choices · "+state.path.LastOrDefault());
  if(type!=EventType.Repaint)return;

  if(showRates!=requested){
   showRates=requested;generation++;next=expires=0;
   rates=state.ids.Select(i=>"...").ToArray();
  }
  if(requested&&state.ids.Length>0){
   if(expires!=0&&Time.unscaledTime>=expires){rates=state.ids.Select(i=>"N/A").ToArray();expires=0;}
   if(!polling&&Time.unscaledTime>=next){
    next=Time.unscaledTime+3;Fetch(state,generation);
   }
  }
  if(GUI.VisibleWindow.HasValue&&!showingList&&status!=null&&Time.unscaledTime<statusUntil){
   var rect=GUI.VisibleWindow.Value;
   using(var bg=new SolidBrush(C.FromArgb(28,46,40)))
   using(var font=new Font("Segoe UI",13,GraphicsUnit.Pixel)){
    GUI.canvas.FillRectangle(bg,rect.x+15,rect.y+269,212,45);
    GUI.canvas.DrawString(status,font,Brushes.White,rect.x+24,rect.y+283);
   }
  }
  pager=Rectangle.Empty;
  if(!GUI.VisibleWindow.HasValue||!showingList||state.ids.Length<=3)return;
  var r=GUI.VisibleWindow.Value;
  count=(state.ids.Length+2)/3;
  pager=new Rectangle((int)r.x+211,(int)r.y+270,177,44);
  using(var bg=new SolidBrush(C.FromArgb(32,54,47)))
  using(var font=new Font("Segoe UI",15,GraphicsUnit.Pixel))
  using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
   GUI.canvas.FillRectangle(bg,pager);
   GUI.canvas.DrawString("‹       "+(page+1)+" / "+count+"       ›",font,Brushes.White,pager,fmt);
  }
 }
 Point Map(Point p){return new Point(p.X*W/Math.Max(1,ClientSize.Width),p.Y*H/Math.Max(1,ClientSize.Height));}
 readonly Bitmap image=new Bitmap(W,H);
 protected override void OnPaint(PaintEventArgs e){
  using(var g=Graphics.FromImage(image)){
   g.Clear(BackColor);GUI.canvas=g;GUI.hot=false;
   GUI.Trace=t=>{if(t=="Percentages")showingList=true;};
   try{Render(EventType.Repaint,Map(PointToClient(Cursor.Position)));}finally{GUI.canvas=null;GUI.Trace=null;}
  }
  e.Graphics.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
  e.Graphics.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
  e.Graphics.DrawImage(image,ClientRectangle);
 }
 protected override void OnMouseDown(MouseEventArgs e){
  if(e.Button!=MouseButtons.Left)return;
  var p=Map(e.Location);
  if(pager.Contains(p)){
    page=(page+(p.X-pager.Left<pager.Width/2?-1:1)+count)%count;Invalidate();return;
  }
  dragging=true;Render(EventType.MouseDown,p);
 }
 protected override void OnMouseMove(MouseEventArgs e){if(dragging)Render(EventType.MouseDrag,Map(e.Location));Invalidate();}
 protected override void OnMouseUp(MouseEventArgs e){
  if(!dragging||e.Button!=MouseButtons.Left)return;dragging=false;Render(EventType.MouseUp,Map(e.Location));Invalidate();
 }
 void Run(){
  var h=Handle;
  var input=new StreamReader(Console.OpenStandardInput(),Encoding.ASCII);
  using(var output=new StreamWriter(Console.OpenStandardOutput(),Encoding.ASCII){AutoFlush=true})output.WriteLine(stats.Sharing?"share":"local");
  Task.Run(()=>{
    try{string line;while((line=input.ReadLine())!=null){string saved=line;BeginInvoke(new Action(()=>Receive(saved)));}}catch{}
    try{BeginInvoke(new Action(Close));}catch{}
  });
  clock.Start();FormClosed+=delegate{Application.ExitThread();};Application.Run();
 }
 protected override void Dispose(bool disposing){
  if(disposing&&release!=null){ReleaseKey();clock.Dispose();release();release=null;image.Dispose();stats.Dispose();}
  base.Dispose(disposing);
 }
 [STAThread] static void Main(string[] args){
  Application.EnableVisualStyles();Application.ThreadException+=delegate{Application.ExitThread();};
  try{
   if(args.Length!=1||!int.TryParse(args[0],out int pid))return;
   using(var game=Process.GetProcessById(pid)){
    var bytes=Verified();var consent=Consent();if(!consent.Allow||game.HasExited)return;
    using(var app=new Desktop(game,bytes,consent.Share))app.Run();
   }
  }catch(Exception x){MessageBox.Show(x.GetBaseException().Message,Title+" · NC");}
 }
}