using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Authentication;
using System.Net.Security;
using System.Threading.Tasks;
using System.Threading;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;
namespace MSV {
class Driver {
 public string name,key; public int priority; public int laps,stints; public double best,avg;
}
class Race : IDisposable {
 public Action<Bitmap> Show;
 public static string Str(Map m,params string[] keys){object v; foreach(var k in keys) if(m!=null && m.TryGetValue(k,out v)&&v!=null&&!String.IsNullOrWhiteSpace(v.ToString()))return v.ToString();return "";}
 static Map Child(Map m,string k){return m!=null&&m.ContainsKey(k)?m[k] as Map:null;}
 public static double Time(string s){
 double n=0,v; foreach(var p in s.Replace(',','.').Split(':')){
 if(!double.TryParse(p,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out v))return 0;n=60*n+v;}return n;}
 internal static HttpClientHandler MakeHandler(){
 var h=new HttpClientHandler();
 h.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
 h.UseCookies=false;
 // A legacy manager or executable can default to SSL3/TLS1.0.
 // Only configure the Speedhive handler, never the hosting process.
 h.SslProtocols=ServicePointManager.SecurityProtocol==(SecurityProtocolType)0?SslProtocols.None:SslProtocols.Tls12;
 return h;
 }
 static readonly HttpClient client=new HttpClient(MakeHandler()){Timeout=TimeSpan.FromSeconds(12)};
 class ApiError:Exception{
 public readonly int Code;
 public ApiError(int code):base("Speedhive HTTP "+code){Code=code;}
 public ApiError(string text):base(text){}
 }
 readonly Func<string,string> fetch;
 internal string location=Track.Home;
 string trackName="";
 public Race():this(Download){}
 public Race(string id):this(Download){location=id;}
 internal Race(Func<string,string> source){fetch=source;}
 Map Get(string path){
 string json=fetch(path);
 string part=path.StartsWith("locations/")?"Aktivitäten":"Statistik";
 if(String.IsNullOrWhiteSpace(json))throw new ApiError(part+" • Leere Antwort");
 json=json.TrimStart().TrimStart((char)0xfeff).TrimStart();
 if(json.StartsWith("<"))throw new ApiError(part+" • HTML statt JSON");
 if(!json.StartsWith("{"))throw new ApiError(part+" • JSON-Objekt fehlt");
 try{return new JavaScriptSerializer{MaxJsonLength=8388608}.Deserialize<Map>(json);}
 catch(ArgumentException){throw new ApiError(part+" • Ungültiges JSON");}
 catch(InvalidOperationException){throw new ApiError(part+" • JSON zu groß oder zu tief");}
 }
 static string Download(string path){
 try{
 using(var req=new HttpRequestMessage(HttpMethod.Get,"https://practice-api.speedhive.com/api/v1/"+path)){
 req.Headers.Add("Accept","application/json");
 req.Headers.Add("Origin","https://sporthive.com");
 req.Headers.UserAgent.ParseAdd("MSV-RaceDisplay/1.2");
 using(var res=client.SendAsync(req).ConfigureAwait(false).GetAwaiter().GetResult()){
 if(!res.IsSuccessStatusCode)throw new ApiError((int)res.StatusCode);
 string json=res.Content.ReadAsStringAsync().ConfigureAwait(false).GetAwaiter().GetResult();
 return json;
 }}}
 catch(TaskCanceledException){throw new ApiError("Zeitüberschreitung (12 s)");}
 catch(HttpRequestException ex){
 var web=ex.InnerException as WebException;
 var root=ex.GetBaseException();
 throw new ApiError((web==null?"HTTPS":web.Status.ToString())+" • 0x"+root.HResult.ToString("X8"));
 }
 }
 public static DateTime Day(Map a){
 DateTimeOffset dt;foreach(var k in new[]{"startTime","endTime"})if(DateTimeOffset.TryParse(Str(a,k),CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out dt)&&dt.Year>2000)return TimeZoneInfo.ConvertTimeBySystemTimeZoneId(dt,"W. Europe Standard Time").Date;return DateTime.MinValue;}
 static string Pick(params string[] values){
 foreach(var raw in values){
 var v=(raw??"").Trim();
 switch(v.ToLowerInvariant()){
 case "":case "practice":case "training":case "practice session":case "unknown":case "null":case "-":case "0":continue;
 default:return v;
 }
 }
 return "";
 }
 public static Driver Read(Map a,Map doc){
 var s=Child(doc,"stats")??doc;
 int n;int.TryParse(Str(s,"lapCount"),out n);
 var transponder=Child(s,"chip");
 var chip=Pick(Str(a,"chipCode"),Str(transponder,"code"));
 var person=Pick(Str(a,"driverName"),Str(a,"participantName"),Str(Child(a,"driver"),"name"),Str(Child(a,"participant"),"name"),Str(s,"driverName"),Str(s,"participantName"),Str(a,"name"));
 var label=Pick(Str(a,"chipLabel"),Str(transponder,"label"),Str(s,"chipLabel"));
 if(person==chip)person="";
 if(label==chip)label="";
 string id=Str(a,"id","activityId");
 var account=Pick(Str(a,"accountId"));
 string key=chip!=""?"chip:"+chip:account!=""?"account:"+account:"activity:"+id;
 string name=Pick(person,label,chip==""?"":"TP "+chip,"Fahrt "+id);
 int priority=person!=""?3:label!=""?2:chip!=""?1:0;
 double b=Time(Str(s,"fastestTime"));if(b==0)b=Time(Str(Child(doc,"bestLap"),"duration"));
 return new Driver{name=name,priority=priority,key=key,laps=n,best=b,avg=Time(Str(s,"averageTime")),stints=1};}
 public static List<Driver> Merge(List<Driver> data){
 return data.GroupBy(x=>x.key).Select(g=>new Driver{key=g.Key,name=g.OrderByDescending(x=>x.priority).First().name,laps=g.Sum(x=>x.laps),best=g.Where(x=>x.best>0).Select(x=>x.best).DefaultIfEmpty().Min(),avg=g.All(x=>x.avg>0)?g.Sum(x=>x.avg*x.laps)/g.Sum(x=>x.laps):0,stints=g.Count()}).ToList();}
 readonly object gate=new object();Timer timer;int busy,page,sort;volatile bool stop,sleep;
 List<Driver> rows=new List<Driver>(); string status="VERBINDE",info="Speedhive wird abgerufen …",date="",stamp="";string focus;
 Dictionary<string,Driver> cache=new Dictionary<string,Driver>();
 public void Start(){timer=new Timer(Poll,null,100,30000);}
 public void Pause(bool pause){sleep=pause;if(!pause&&timer!=null&&!stop)timer.Change(0,30000);}
 public void Dispose(){stop=true;if(timer!=null)timer.Dispose();Show=null;}
 public void Poll(object unused){
 if(stop||sleep||Interlocked.Exchange(ref busy,1)!=0)return;
 try{
 var doc=Get("locations/"+location+"/activities?order=desc&count=30&offset=0");
 if(stop||sleep)return;
 lock(gate){trackName=Str(Child(doc,"location"),"name","displayName","locationName").Trim();}
 object value;
 if(!doc.TryGetValue("activities",out value))throw new ApiError("Feld activities fehlt");
 var arr=value as System.Collections.IList;
 if(arr==null)throw new ApiError("activities ist keine Liste");
 if(arr.OfType<Map>().Count()!=arr.Count)throw new ApiError("Ungültiger Eintrag in activities");
 var acts=arr.OfType<Map>().ToList();var day=acts.Select(Day).DefaultIfEmpty().Max();
 if(acts.Count>0&&day==DateTime.MinValue)throw new ApiError("Start- und Endzeit nicht lesbar");
 var list=new List<Driver>();int failed=0;string error="";
 var next=new Dictionary<string,Driver>();var seen=new HashSet<string>();
 foreach(var a in acts.Where(x=>Day(x)==day)){
 if(stop||sleep)return;
 string id=Str(a,"id","activityId");if(id==""){failed++;continue;}if(!seen.Add(id))continue;
 string key=id+"|"+Str(a,"endTime"); Driver d;
 try{
 if(!cache.TryGetValue(key,out d)){
 string path="training/activities/"+Uri.EscapeDataString(id);
 try{d=Read(a,Child(a,"stats")!=null?a:Get(path+"/sessions?numlaps=1"));}
 catch(ApiError ex){if(ex.Code!=404&&ex.Code!=400)throw;d=Read(a,Get(path+"/statistics"));}
 if(d.laps<=0 && d.best<=0)d=Read(a,Get(path+"/statistics"));
 if(d.laps<=0){failed++;continue;}
 }
 if(d.laps>0)list.Add(d);
 DateTimeOffset end;if(DateTimeOffset.TryParse(Str(a,"endTime"),out end)&&end.Year>2000&&end<DateTimeOffset.UtcNow.AddMinutes(-10))next[key]=d;
 }catch(ApiError e){failed++;error=e.Message;if(e.Code==429||e.Code==0)break;}
 catch(Exception e){failed++;error=e.GetType().Name;}
 }
 cache=next;
 lock(gate){
 if(failed>0&&list.Count==0){status="DATENFEHLER";info=error==""?"Keine Rundenstatistik verfügbar":error;}
 else{
 rows=Merge(list);date=day==DateTime.MinValue?"":day.ToString("dd.MM.yyyy");stamp=DateTime.Now.ToString("HH:mm:ss");
 status=Str(Child(doc,"location"),"status").ToUpperInvariant();if(status=="")status="UNBEKANNT";
 info=failed>0?"Unvollständige Statistik":rows.Count==0?"Keine Aktivitäten verfügbar":rows.Count+" Fahrer   /   "+list.Count+" Aktivitäten";
 }}
 }catch(Exception e){lock(gate){status="ABRUFFEHLER";info=e is ApiError?(((ApiError)e).Code==404?"Strecke "+location+" nicht gefunden":e.Message):"Verarbeitung • "+e.GetType().Name;}}
 finally{Interlocked.Exchange(ref busy,0);try{Update();}catch(Exception){}}
 }

 public void Update(){lock(gate){var f=Show;if(!stop&&!sleep&&f!=null)f(Draw());}}
 int Pages{get{return Math.Max(1,(rows.Count+6)/7);}}
 List<Driver> Sorted(){return rows.OrderBy(x=>sort==2?-x.laps:sort==1?(x.best>0?x.best:1e9):(x.avg>0?x.avg:1e9)).ThenBy(x=>x.name).ToList();}
 public void Tap(int x,int y){lock(gate){
 if(focus!=null)focus=null;
 else if(y>=525){if(x<190)page=(page+Pages-1)%Pages;else if(x>825)page=(page+1)%Pages;else{sort=(sort+1)%3;page=0;}}
 else if(y>=123&&y<522){var d=Sorted().ElementAtOrDefault(page*7+(y-123)/57);if(d!=null)focus=d.key;}
 else if(y>=76){sort=x<552?2:x<705?1:0;page=0;}
 }Update();}
 public static Race Demo(){
 var r=new Race{date="TRAINING",status="DEMO",stamp="14:32:15",info="Beispieldaten"};
 int i=0;foreach(string name in new[]{"Olaf","Daniel","Thomas","Marcel","Stefan","Lena","Jan","Mika"}){
 r.rows.Add(new Driver{name=name,key=name,laps=124-i*9,avg=12.846+i*.131,best=12.210+i*.147,stints=4-i/3});i++;}return r;}
 static string Sec(double t){return t<=0?"–":t.ToString("0.000",CultureInfo.InvariantCulture);}
 static Color C(string s){return ColorTranslator.FromHtml("#"+s);}
 static void Box(Graphics g,string c,int x,int y,int w,int h){using(var b=new SolidBrush(C(c)))g.FillRectangle(b,x,y,w,h);}
 static void T(Graphics g,string s,int x,int y,int w,int size,string c,bool right=false){
 using(var f=new Font("Segoe UI",size,FontStyle.Bold,GraphicsUnit.Pixel))
 using(var b=new SolidBrush(C(c)))using(var sf=new StringFormat{Alignment=right?StringAlignment.Far:StringAlignment.Near,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
 g.DrawString(s,f,b,new RectangleF(x,y-25,w,50),sf);}
 public Bitmap Draw(){lock(gate){
 var b=new Bitmap(1016,592);using(var g=Graphics.FromImage(b)){
 g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
 string white="F4F7FF",muted="A0B4CB",lime="B7F740",bg="0B1019",panel="172334",orange="FFB454";
 g.Clear(C(bg));Box(g,lime,0,0,8,73);if(location==Track.Home){T(g,"MSV",23,35,90,33,lime);T(g,"NEUBRANDENBURG",110,35,320,29,white);}
 else {T(g,trackName==""?"SPEEDHIVE":trackName,22,23,400,25,white);T(g,"ID  "+location,23,54,395,17,lime);}
 T(g,date,430,35,165,22,muted);T(g,status,590,35,240,22,status=="ACTIVE"||status=="ONLINE"?lime:orange,true);T(g,stamp,841,35,153,23,white,true);
 Box(g,panel,0,76,1016,46);
 var all=Sorted();page=Math.Min(page,Pages-1);double p1=rows.Where(x=>x.avg>0).Select(x=>x.avg).DefaultIfEmpty().Min();
 double fastest=rows.Where(x=>x.best>0).Select(x=>x.best).DefaultIfEmpty().Min();
 var sel=rows.FirstOrDefault(x=>x.key==focus);
 if(sel==null)focus=null;
 if(sel!=null){
 T(g,"FAHRERDETAIL   /   "+info,20,98,950,19,muted);
 T(g,sel.name,30,183,945,39,white);
 var vals=new[]{Sec(sel.best),Sec(sel.avg),Sec(sel.avg-sel.best),sel.laps.ToString(),sel.stints.ToString(),sel.avg>0?"+"+ (sel.avg-p1).ToString("0.000"):"–"};
 for(int i=0;i<6;i++){int x=26+i%3*330,y=265+i/3*125;T(g,new[]{"BESTE RUNDE","Ø RUNDE","Ø − BEST","RUNDEN","AKTIVITÄTEN","Δ P1  (Ø)"}[i],x,y,310,19,muted);T(g,vals[i],x,y+48,310,35,lime);}
 T(g,"Tippen für die Rangliste",20,558,940,23,white);
 }else{
 T(g,"#",21,98,55,20,muted);T(g,"FAHRER",88,98,275,19,muted);
 T(g,"RUNDEN",370,98,155,19,sort==2?lime:muted,true);T(g,"BEST",535,98,145,19,sort==1?lime:muted,true);T(g,"AVG",690,98,138,19,sort==0?lime:muted,true);T(g,"Δ P1 (AVG)",835,98,160,19,muted,true);
 int j=0;foreach(var d in all.Skip(page*7).Take(7)){
 int y=123+57*j;if(j%2==0)Box(g,"111C2B",0,y,1016,56);
 int pos=page*7+j+1;y+=28;
 T(g,pos.ToString("00"),17,y,65,23,pos==1?lime:muted);T(g,d.name,88,y,316,26,white);
 T(g,d.laps.ToString(),405,y,120,25,white,true);T(g,Sec(d.best),535,y,145,26,d.best==fastest&&fastest>0?"DDA1FF":white,true);
 T(g,Sec(d.avg),690,y,138,26,d.avg==p1&&p1>0?lime:white,true);
 T(g,d.avg<=0?"–":d.avg==p1?"P1":"+"+Sec(d.avg-p1),835,y,160,24,d.avg==p1?lime:muted,true);j++;}
 if(rows.Count==0)T(g,info,65,300,900,29,white);
 Box(g,panel,0,525,1016,67);T(g,"‹  ZURÜCK",17,558,169,22,white);T(g,(page+1)+" / "+Pages+"     "+new[]{"AVG","BEST","RUNDEN"}[sort],201,558,220,21,lime);
 T(g,info,420,558,408,19,muted);T(g,"WEITER  ›",830,558,165,22,white,true);
 }}return b;}}
}
}





