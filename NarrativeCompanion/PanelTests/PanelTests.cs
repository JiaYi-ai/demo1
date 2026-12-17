using System;
using UnityEngine;
using System.Text.Json;
using System.IO;
using System.Collections.Generic;
using System.Linq;
class Test {
 static FloatingPanel panel=new();
 static string[] path={"N01","N02","N04"}, labels,hints,rates={"—","—","—"};
 static Dictionary<string,object[]> frames=new();
 static bool Frame(EventType kind=EventType.Repaint,float x=-10,float y=-10,KeyCode key=0){
   Event.current=new Event{type=kind,rawType=kind,mousePosition=new Vector2(x,y),keyCode=key};
   GUI.seen.Clear(); GUI.commands.Clear();
   return panel.Draw(path,labels,hints,rates,"Key decision · N04");
 }
 static void Assert(bool test,string msg){if(!test)throw new Exception(msg);}
 static void Save(string name,string expected){
  Assert(GUI.seen.Contains(expected),name+" missing "+expected);
  Assert(!GUI.seen.Contains("Narrative Companion")&&!GUI.seen.Contains("Hide  F8"),"old controls");
  frames[name]=GUI.commands.ToArray();
 }
 static void Click(float x,float y){Frame(EventType.MouseDown,x,y);Frame(EventType.MouseUp,x,y);}
 static void Key(){Frame(EventType.KeyDown,-1,-1,KeyCode.F8);Frame(EventType.KeyUp,-1,-1,KeyCode.F8);}
 static object[] Label(string name)=>GUI.commands.Single(cmd=>(int)cmd[0]==1 && (string)cmd[6]==name);
 static int Alpha(string name)=>Convert.ToInt32(((string)Label(name)[5]).Substring(7),16);
 static void At(string name,float x,float y){
  var l=Label(name);
  Assert((float)l[1]+(float)l[3]/2==x&&(float)l[2]+(float)l[4]/2==y,name+" position");
 }
 static void Drag(int x,int y){
   Frame(EventType.MouseDown,180,155); Frame(EventType.MouseDrag,180+x,155+y);
   Frame(EventType.MouseUp,180+x,155+y); Frame();
   Assert(GUIUtility.hotControl==0,"pointer released");
 }
 static void Main(){
  var story=JsonDocument.Parse(File.ReadAllText("Demo/Resources/detective.json")).RootElement;
  var map=JsonDocument.Parse(File.ReadAllText("PlayerFiles/The Missing Reel_Game adapters.json")).RootElement;
  labels=story.GetProperty("nodes")[3].GetProperty("choices").EnumerateArray().Select(x=>x.GetProperty("label").GetString()).ToArray();
  hints=map.GetProperty("decisions")[3].GetProperty("hints").EnumerateArray().Select(x=>x.GetString()).ToArray();
  Frame(); Save("bubble","NC");
  Frame(EventType.MouseDown,1020,256);Frame(EventType.MouseDrag,880,176);Frame(EventType.MouseUp,880,176);
  Frame(); Assert(GUI.seen.Contains("NC"),"bubble drag");
  Click(880,176);
  Assert(!Frame(),"no polling on open");Save("route","Current");
  At("N04",205,158);
  Assert(!GUI.seen.Contains(labels[1]) && GUI.seen.Contains("Choices"),"route on open");
  Assert(Alpha("N04")==255 && Alpha("N04")>Alpha("N02") && Alpha("N02")>Alpha("N01"),"past fades");
  var faint=GUI.commands.First(c=>(int)c[0]==0 && (float)c[3]==20);
  Drag(-101,50); At("N04",104,208);
  var clear=GUI.commands.First(c=>(int)c[0]==0 && (float)c[3]==20);
  Assert(Convert.ToInt32(((string)clear[5]).Substring(7),16)>Convert.ToInt32(((string)faint[5]).Substring(7),16),"future branch gains opacity");
  Drag(101,-50); At("N04",205,158);
  Drag(78,-30);At("N02",205,128);Assert(Alpha("N02")>Alpha("N04"),"pan focus");
  Drag(0,30);At("N02",205,158);
  Frame();At("N02",205,158);
  Drag(900,900);At("N01",205,222);
  Drag(-900,-900);At("N04",104,94);
  Click(323,288);Frame();At("N04",205,158);
  Click(280,23);
  Assert(!Frame(),"statistics opt in");Save("choices","×");
  Assert(!GUI.seen.Contains("—"),"rates off");
  for(int i=0;i<3;i++){Frame(EventType.Repaint,55,80+i*51);Save("hint"+i,hints[i]);}
  Click(40,290);Assert(Frame(),"polling enabled");Save("rates","No choices yet");
  Click(280,23);Assert(!Frame(),"stop polling");At("N04",205,158);
  Frame(EventType.MouseDown,60,110);Frame(EventType.MouseDrag,192,110);Frame(EventType.MouseUp,192,110);
  Frame();Save("past","N01");
  Assert(JsonSerializer.Serialize(frames["past"])!=JsonSerializer.Serialize(frames["route"]),"pan");
  Click(323,288);Frame();Assert(JsonSerializer.Serialize(frames["route"])==JsonSerializer.Serialize(GUI.commands),"center");
  Click(374,24);Assert(!Frame()&&GUI.seen.Contains("NC"),"close");
  Key();Assert(!Frame()&&GUI.seen.Contains("Your path"),"reopen with F8");
  Drag(41,37);At("N04",246,195);
  path=new[]{"N01","N03","N05"};Frame();At("N05",205,158);
  Click(280,23);Assert(Frame()&&GUI.seen.Contains(labels[1]),"choice sync");
  path=new[]{"N01","N03","N05","N07"};Assert(!Frame(),"new node stops polling");At("N07",205,158);
  Key();Frame();Assert(GUI.seen.Contains("NC"),"F8 hide");
  labels=Array.Empty<string>();Key();Frame();Assert(GUI.seen.Contains("Your path")&&!GUI.seen.Contains("Choices"),"non-choice");
  path=new[]{"N01"}; Frame(); Drag(45,-44);At("N01",250,114);
  path=Array.Empty<string>(); Frame(); Assert(GUI.seen.Contains("Your path starts with the first story node."),"empty");
  panel.Dispose();
  File.WriteAllText("frames.json",JsonSerializer.Serialize(frames));
  Console.WriteLine("Bubble, drag, close, toggle, hints, path default, 2D pan, fading, clamps, re-centering and F8 OK");
 }
}