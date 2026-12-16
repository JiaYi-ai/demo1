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
 static void Main(){
  var story=JsonDocument.Parse(File.ReadAllText("Demo/Resources/detective.json")).RootElement;
  var map=JsonDocument.Parse(File.ReadAllText("PlayerFiles/detective.adapter.json")).RootElement;
  labels=story.GetProperty("nodes")[3].GetProperty("choices").EnumerateArray().Select(x=>x.GetProperty("label").GetString()).ToArray();
  hints=map.GetProperty("decisions")[3].GetProperty("hints").EnumerateArray().Select(x=>x.GetString()).ToArray();
  Frame(); Save("bubble","NC");
  Frame(EventType.MouseDown,1020,256);Frame(EventType.MouseDrag,880,176);Frame(EventType.MouseUp,880,176);
  Frame(); Assert(GUI.seen.Contains("NC"),"bubble drag");
  Click(880,176);
  Assert(!Frame(),"statistics opt in");Save("choices","×");
  Assert(!GUI.seen.Contains("—"),"rates off");
  for(int i=0;i<3;i++){Frame(EventType.Repaint,55,80+i*51);Save("hint"+i,hints[i]);}
  Click(40,290);Assert(Frame(),"polling enabled");Save("rates","No choices yet");
  Click(280,23);Assert(!Frame(),"stop polling");Save("route","Current");
  Frame(EventType.MouseDown,60,110);Frame(EventType.MouseDrag,192,110);Frame(EventType.MouseUp,192,110);
  Frame();Save("past","N01");
  Assert(JsonSerializer.Serialize(frames["past"])!=JsonSerializer.Serialize(frames["route"]),"pan");
  Click(323,288);Frame();Assert(JsonSerializer.Serialize(frames["route"])==JsonSerializer.Serialize(GUI.commands),"center");
  Click(374,24);Assert(!Frame()&&GUI.seen.Contains("NC"),"close");
  Key();Assert(Frame()&&GUI.seen.Contains(labels[1]),"reopen with F8");
  Key();Frame();Assert(GUI.seen.Contains("NC"),"F8 hide");
  labels=Array.Empty<string>();Key();Frame();Assert(GUI.seen.Contains("Your path")&&!GUI.seen.Contains("Choices"),"non-choice");
  panel.Dispose();
  File.WriteAllText("frames.json",JsonSerializer.Serialize(frames));
  Console.WriteLine("Bubble, drag, close, toggle, hints, path, center and F8 OK");
 }
}