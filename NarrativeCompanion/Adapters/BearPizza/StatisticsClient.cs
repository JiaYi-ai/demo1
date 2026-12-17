using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Globalization;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text;
using System.Web.Script.Serialization;

// Shared transport. Only IDs and the current set of visible IDs cross the boundary.
sealed class StatisticsClient : IDisposable {
 const string Endpoint="https://narrative-companion-fyp.encouragingaisle34.chatgpt.site";
 readonly HttpClient http;
 readonly string player,game,version,build;
 readonly HashSet<string> sent=new HashSet<string>();
 public bool Sharing { get {return player!=null;} }
 public StatisticsClient(string game,string version,string build,string folder,bool share,HttpMessageHandler handler=null){
  this.game=game;this.version=version;this.build=build;
  if(handler==null){
   // .NET Framework may otherwise negotiate only obsolete TLS versions.
   var protocols=System.Net.ServicePointManager.SecurityProtocol;
   if((int)protocols!=0 && (protocols&System.Net.SecurityProtocolType.Tls12)==0)
    System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
   var transport=new HttpClientHandler{AllowAutoRedirect=false};
   Uri proxy;
   if(Uri.TryCreate(Environment.GetEnvironmentVariable("HTTPS_PROXY"),UriKind.Absolute,out proxy)
      && proxy.Scheme==Uri.UriSchemeHttp && string.IsNullOrEmpty(proxy.UserInfo))
    transport.Proxy=new System.Net.WebProxy(proxy);
   handler=transport;
  }
  http=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(10)};
  if(!share)return;
  try{
   Directory.CreateDirectory(folder);
   var file=Path.Combine(folder,"anonymous.txt");
   if(!File.Exists(file)){
    using(var stream=new FileStream(file,FileMode.CreateNew,FileAccess.Write))
    using(var writer=new StreamWriter(stream))writer.Write(Guid.NewGuid().ToString("N"));
   }
   Guid id;
   if(Guid.TryParseExact(File.ReadAllText(file),"N",out id))player=id.ToString("N");
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 class Row {public string choice;public long votes;public double pct;}
 class Response {public string game,version,node,menu;public long total,asOf;public Row[] rows;}
 class Receipt {public bool ok; public bool? recorded;}
 public async Task<string[]> Query(string node,string[] ids){
  string menu=string.Join(",",ids);
  var uri=Endpoint+"/api/stats?game="+Uri.EscapeDataString(game)+"&version="+Uri.EscapeDataString(version)+
    "&node="+Uri.EscapeDataString(node)+"&menu="+Uri.EscapeDataString(menu);
  try{
   var body=await http.GetStringAsync(uri).ConfigureAwait(false);
   var s=new JavaScriptSerializer().Deserialize<Response>(body);
   if(s.game!=game||s.version!=version||s.node!=node||s.menu!=menu||s.asOf<=0||s.total<0||
       s.rows.Length!=ids.Length||!s.rows.Select(x=>x.choice).SequenceEqual(ids)||
       s.rows.Sum(x=>x.votes)!=s.total||s.rows.Any(x=>x.votes<0||
       x.pct!=(s.total==0?0:Math.Floor(1000d*x.votes/s.total+0.5)/10)))throw new InvalidDataException();
   return s.rows.Select(x=>s.total==0?"—":x.pct.ToString("F1",CultureInfo.InvariantCulture)+"%").ToArray();
  }catch{return ids.Select(x=>"N/A").ToArray();}
 }
 public async Task<string> Confirm(string node,string choice,string[] ids){
  if(!Sharing||!ids.Contains(choice)||!sent.Add(node))return null;
  var payload=new JavaScriptSerializer().Serialize(new{
    game,version,build,node,choice,player,availableChoices=ids,eventId=Guid.NewGuid().ToString("N")
  });
  for(int attempt=0;attempt<3;attempt++){
   try{
    using(var body=new StringContent(payload,Encoding.UTF8,"application/json"))
    using(var res=await http.PostAsync(Endpoint+"/api/choices",body).ConfigureAwait(false)){
     if(res.IsSuccessStatusCode){
      var receipt=new JavaScriptSerializer().Deserialize<Receipt>(await res.Content.ReadAsStringAsync().ConfigureAwait(false));
      if(receipt.ok&&receipt.recorded.HasValue)return receipt.recorded.Value?"Shared":"Already counted";
     }else if((int)res.StatusCode<500&&(int)res.StatusCode!=429&&(int)res.StatusCode!=408)break;
    }
   }catch(ObjectDisposedException){return null;}catch(Exception){}
   if(attempt<2)await Task.Delay(500<<attempt).ConfigureAwait(false);
  }
  return "Sharing unconfirmed";
 }
 public void Dispose(){http.Dispose();}
}