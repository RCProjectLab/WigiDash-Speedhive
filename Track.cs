using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Drawing;
namespace MSV {
class Track : IDisposable {
 public const string Home="52032148";
 public string Id {get;private set;}
 public Race Current {get;private set;}
 public Action<Bitmap> Show;
 readonly string file;
 bool asleep,disposed;
 public static string Parse(string text){
 var m=Regex.Match((text??"").Trim(),@"\A(?:https?://speedhive\.mylaps\.com/practice/)?([0-9]{1,18})/?(?:[?#].*)?\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
 return m.Success?m.Groups[1].Value.TrimStart('0'):"";
 }
 public Track(string key):this(key,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MSV-Speedhive")){}
 internal Track(string key,string root){
 file=Path.Combine(root,key+".txt");
 string id="";
 try{if(File.Exists(file))id=Parse(File.ReadAllText(file));}catch(IOException){}catch(UnauthorizedAccessException){}
 Set(id==""?Home:id);
 }
 void Set(string id){
 if(Current!=null)Current.Dispose();
 Id=id;
 var race=new Race(id);Current=race;
 race.Show=b=>{var f=Show;if(race==Current&&f!=null&&!disposed)f(b);else b.Dispose();};
 race.Pause(asleep);
 }
 public void Pause(bool value){asleep=value;Current.Pause(value);}
 public void Start(){Current.Update();Current.Start();}
 public string Save(string input){
 if(disposed)return "Anzeige geschlossen.";
 string id=Parse(input);
 if(id=="")return "Bitte eine gültige Strecken-ID oder einen Practice-Link eingeben.";
 try{Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllText(file,id);}
 catch(Exception e){return "Speichern fehlgeschlagen: "+e.Message;}
 Set(id);Start();return "";
 }
 public void Dispose(){disposed=true;Current.Dispose();Show=null;}
}
}
