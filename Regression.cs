using System;
using System.Collections;
using System.Reflection;
using System.Drawing;
class Regression {
 static object Field(object r,string n){return r.GetType().GetField(n,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(r);}
 static void Check(bool ok,string s){if(!ok)throw new Exception(s);Console.WriteLine("OK "+s);}
 static void Main(string[] args){
 foreach(string file in args){
 var t=Assembly.LoadFrom(System.IO.Path.GetFullPath(file)).GetType("MSV.Race");
 string source=null;
 Func<string,string> get=path=>path.StartsWith("locations/")?source:"{\"stats\":{\"lapCount\":38,\"fastestTime\":\"12.210\",\"averageTime\":\"12.846\"}}";
 var r=Activator.CreateInstance(t,BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{get},null);
 Action<string> poll=s=>{source=s;t.GetMethod("Poll").Invoke(r,new object[]{null});};
 poll("{\"location\":{\"status\":\"OFFLINE\"},\"activities\":[{\"id\":1,\"name\":\"Olaf\",\"chipCode\":\"A\",\"startTime\":\"2026-12-19T23:15:00Z\"},{\"id\":2,\"name\":\"Olaf\",\"chipCode\":\"A\",\"startTime\":\"2026-12-20T08:00:00Z\"},{\"id\":3,\"name\":\"Test\",\"chipCode\":\"B\",\"startTime\":\"2026-12-20T11:00:00Z\",\"stats\":{\"lapCount\":5,\"fastestTime\":\"13.210\",\"averageTime\":\"13.846\"}},{\"id\":4,\"name\":\"Alt\",\"startTime\":\"2026-12-18T12:00:00Z\"}]}");
 var rows=(IList)Field(r,"rows");
 Check(rows.Count==2&&(string)Field(r,"date")=="20.12.2026"&&(string)Field(r,"status")=="OFFLINE","day, status, two drivers");
 Check((int)rows[0].GetType().GetField("laps").GetValue(rows[0])==76,"merge");
 using(var b=(Bitmap)t.GetMethod("Draw").Invoke(r,null)){Check(b.Width==1016&&b.Height==592,"render");b.Save("test-render.png",System.Drawing.Imaging.ImageFormat.Png);}
 poll("<html>");Check(((string)Field(r,"info")).Contains("HTML")&&((IList)Field(r,"rows")).Count==2,"HTML and cached rows");
 poll("{}");Check(((string)Field(r,"info")).Contains("fehlt"),"missing list");
 poll("{\"activities\":[]}");Check(((IList)Field(r,"rows")).Count==0&&(string)Field(r,"status")!="ABRUFFEHLER","empty list");
 Func<string> names=()=>{var list=new System.Collections.Generic.List<string>();foreach(var item in (IList)Field(r,"rows"))list.Add((string)item.GetType().GetField("name").GetValue(item));return string.Join("|",list);};
 poll("{\"activities\":[{\"id\":1,\"name\":\"Practice\",\"startTime\":\"2026-12-19T12:00:00Z\",\"chipLabel\":\"SlowFox\",\"chipCode\":\"123\"},{\"id\":2,\"name\":\"Practice\",\"startTime\":\"2026-12-19T12:00:00Z\",\"chipLabel\":\"BlauerKlaus\",\"chipCode\":\"456\"}]}");Check(names()=="SlowFox|BlauerKlaus","driver labels 1");
 poll("{\"activities\":[{\"id\":1,\"name\":\"Practice\",\"startTime\":\"2026-12-19T12:00:00Z\",\"chipLabel\":\" Practice \",\"chipCode\":\"123\"},{\"id\":2,\"name\":\"Practice\",\"startTime\":\"2026-12-19T12:00:00Z\",\"driverName\":\"Olaf\",\"chipLabel\":\"Auto\",\"chipCode\":\"456\"}]}");Check(names()=="TP 123|Olaf","driver labels 2");
 poll("{\"activities\":[{\"id\":1,\"name\":\"Practice\",\"startTime\":\"2026-12-19T12:00:00Z\"},{\"id\":2,\"name\":\"Practice\",\"startTime\":\"2026-12-19T12:00:00Z\"}]}");Check(names()=="Fahrt 1|Fahrt 2","driver labels 3");
 poll("{\"activities\":[{\"id\":1,\"name\":\"Practice\",\"startTime\":\"2026-12-19T12:00:00Z\",\"chipCode\":\"123\"},{\"id\":2,\"name\":\"Practice\",\"startTime\":\"2026-12-19T12:00:00Z\",\"chipCode\":\"123\",\"chipLabel\":\"SlowFox\"}]}");Check(names()=="SlowFox","driver labels 4");
 var trackType=t.Assembly.GetType("MSV.Track");
 string root=System.IO.Path.Combine(Environment.CurrentDirectory,"settings-test-"+Guid.NewGuid().ToString("N"));
 Func<string,object> create=k=>Activator.CreateInstance(trackType,BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{k,root},null);
 var a=create("Windows");
 Func<object,string> id=o=>(string)trackType.GetProperty("Id").GetValue(o,null);
 Check(id(a)=="52032148","MSV default");
 trackType.GetMethod("Pause").Invoke(a,new object[]{true});
 Func<string,string> save=input=>(string)trackType.GetMethod("Save").Invoke(a,new object[]{input});
 var previous=trackType.GetProperty("Current").GetValue(a,null);
 Check(save("https://speedhive.mylaps.com/practice/12345678?demo=1")==""&&id(a)=="12345678","practice URL");
 Check((bool)Field(previous,"stop"),"old source stopped");
 Check(save("0")!=""&&save("bad/id")!=""&&id(a)=="12345678","invalid input retained old setting");
 var restart=create("Windows");var other=create("Widget-B");
 Check(id(restart)=="12345678"&&id(other)=="52032148","persistent independent profiles");
 Check(save("52032148")==""&&id(a)=="52032148","reset");
 foreach(var instance in new[]{a,restart,other})((IDisposable)instance).Dispose();
 string requested="";
 Func<string,string> api=path=>{requested=path;return "{\"location\":{\"name\":\"Test Track\",\"status\":\"ONLINE\"},\"activities\":[]}";};
 var custom=Activator.CreateInstance(t,BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{api},null);
 t.GetField("location",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(custom,"12345678");
 t.GetMethod("Poll").Invoke(custom,new object[]{null});
 Check(requested.StartsWith("locations/12345678/activities?")&&(string)Field(custom,"trackName")=="Test Track","custom request and title");
 ((IDisposable)custom).Dispose();
 ((IDisposable)r).Dispose();
 }}}


