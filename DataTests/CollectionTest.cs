using System;
using PulseDesktop;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Web.Script.Serialization;
class CollectionTest {
 public static int Main(){
  var serializer=new JavaScriptSerializer {MaxJsonLength=16000000};
  var c=new Options();c.Normalize();
  for(int i=0;i<1000;i++)
   c.Add("PrivateMemo "+i+"\nhttps://example.org/ref/"+i+"?token=TEST"+i+"#private",0);
  for(int j=0;j<100;j++)c.Add("https://example.org/ref/"+j+"?utm_source=demo",0);
  for(int j=0;j<30;j++)c.Add("Closed https://example.org/closed/"+j,0);
  foreach(var n in c.Notes.Take(30))n.Done=true;
  c.Pack(true);
  var watch=new Stopwatch();
  var times=new List<double>();
  const int count=10;
  string result=null;
  for(int i=0;i<count;i++){
   watch.Restart();result=c.Pack(true);watch.Stop();times.Add(watch.Elapsed.TotalMilliseconds);
  }
  var arr=(object[])serializer.DeserializeObject(result);
  var extracted=arr.Select(o=>(Dictionary<string,object>)o).ToArray();
  bool exact=extracted.All(o=>o.Count==1&&o.ContainsKey("url"))&&new HashSet<string>(extracted.Select(o=>(string)o["url"])).SetEquals(Enumerable.Range(0,1000).Select(i=>"https://example.org/ref/"+i));
  bool ok=c.Notes.Count==1130&&arr.Length==1000&&exact&&!result.Contains("PrivateMemo")&&!result.Contains("TEST")&&!result.Contains("closed");
  times.Sort();
  Console.WriteLine("Notes "+c.Notes.Count+" | 30 closed | 100 duplicate URLs | distinct output "+arr.Length);
  Console.WriteLine("Exact expected URL set and no other fields "+exact);
  Console.WriteLine("In-memory export, 10 measured runs after warmup, ms. Min {0:0.0}, median {1:0.0}, max {2:0.0}",times.First(),(times[4]+times[5])/2,times.Last());
  Console.WriteLine(ok?"PASS":"FAIL");
  return ok?0:1;
 }
}
