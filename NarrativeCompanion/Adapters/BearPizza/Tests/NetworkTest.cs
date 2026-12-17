using System;
using System.Net;
using System.Net.Http;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
class Fake:HttpMessageHandler{
 public List<string> posts=new List<string>();
 public bool down;
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken c){
 if(r.Method==HttpMethod.Get){
 var data=new{game="bear_pizza",version="1.01",node="N01",menu="C1,C2",asOf=123,total=4,rows=new[]{new{choice="C1",votes=1,pct=25},new{choice="C2",votes=3,pct=75}}};
 return new HttpResponseMessage(down?HttpStatusCode.ServiceUnavailable:HttpStatusCode.OK){Content=new StringContent(new JavaScriptSerializer().Serialize(data))};
 }
 posts.Add(await r.Content.ReadAsStringAsync());
 return new HttpResponseMessage(posts.Count==1?HttpStatusCode.ServiceUnavailable:HttpStatusCode.OK){Content=new StringContent("{\"ok\":true,\"recorded\":true}")};
 }
}
class NetworkTest {
 static void Test(bool x){if(!x)throw new Exception("failed");}
 static void Main(){
 string[] ids={"C1","C2"};
 foreach(bool allow in new[]{false,true}){
 var stub=new Fake();
 using(var service=new StatisticsClient("bear_pizza","1.01","24360185","TestPrefs",allow,stub)){
 Test(service.Query("N01",ids).Result.SequenceEqual(new[]{"25.0%","75.0%"}));
 Test(service.Query("N02",ids).Result.All(x=>x=="N/A"));
 stub.down=true;Test(service.Query("N01",ids).Result.All(x=>x=="N/A"));
 Test(service.Confirm("N01","C8",ids).Result==null);
 Test(service.Confirm("N01","C1",ids).Result==(allow?"Shared":null));
 Test(service.Confirm("N01","C2",ids).Result==null);
 Test(stub.posts.Count==(allow?2:0));
 if(allow)Test(stub.posts[0]==stub.posts[1]&&!stub.posts[0].Contains("labels")&&stub.posts[0].Contains("eventId"));
 }
 }
 Console.WriteLine("PASS transport mock: no sharing without consent, validated reads, stale node, unavailable, idempotent retry, no revote.");
 }
}