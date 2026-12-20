using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Controls;
using WigiDashWidgetFramework;
using WigiDashWidgetFramework.WidgetUtility;
namespace MSV {
public class Speedhive : IWidgetObject {
 public Guid Guid{get{return new Guid("6B76510F-74AF-48DE-8EE8-2F6018B0BD79");}}
 public string Name{get{return "MSV Speedhive";}}
 public string Author{get{return "MSV Neubrandenburg";}}
 public string Website{get{return "https://rc-neubrandenburg.de";}}
 public string Description{get{return "Race Display • Training • Strecken-ID einstellbar";}}
 public Version Version{get{return new Version(1,4,0,0);}}
 public SdkVersion TargetSdk{get{return SdkVersion.Version_1;}}
 public List<WidgetSize> SupportedSizes{get{return new List<WidgetSize>{new WidgetSize(5,4)};}}
 public Bitmap PreviewImage{get{return Race.Demo().Draw();}}
 public Bitmap WidgetThumbnail{get{var b=new Bitmap(144,144);using(var g=Graphics.FromImage(b))using(var f=new Font("Segoe UI",30,FontStyle.Bold)){g.Clear(Color.FromArgb(11,16,25));g.DrawString("MSV",f,Brushes.GreenYellow,6,43);}return b;}}
 public Bitmap GetWidgetPreview(WidgetSize s){return PreviewImage;}
 public IWidgetManager WidgetManager{get;set;}
 public string LastErrorMessage{get;set;}
 Dictionary<Guid,Instance> items=new Dictionary<Guid,Instance>();
 public IWidgetInstance CreateWidgetInstance(WidgetSize s,Guid id){RemoveWidgetInstance(id);return items[id]=new Instance(this,id,s);}
 public bool RemoveWidgetInstance(Guid id){Instance i;if(!items.TryGetValue(id,out i))return false;i.Dispose();return items.Remove(id);}
 public WidgetError Load(string path){return WidgetError.NO_ERROR;}
 public WidgetError Unload(){foreach(var i in items.Values)i.Dispose();items.Clear();return WidgetError.NO_ERROR;}
 public void Dispose(){Unload();}
}
public class Instance:IWidgetInstance {
 public IWidgetObject WidgetObject{get;private set;}
 public Guid Guid{get;private set;}
 public WidgetSize WidgetSize{get;private set;}
 public event WidgetUpdatedEventHandler WidgetUpdated;
 Track track;
 public Instance(IWidgetObject w,Guid id,WidgetSize s){WidgetObject=w;Guid=id;WidgetSize=s;
 track=new Track("Widget-"+id.ToString("N"));
 track.Show=b=>{var h=WidgetUpdated;if(h!=null)h(this,new WidgetUpdatedEventArgs{WidgetBitmap=b,Offset=Point.Empty,WaitMax=1000});else b.Dispose();};track.Start();}
 public void ClickEvent(ClickType t,int x,int y){if(t==ClickType.Single)track.Current.Tap(x,y);else if(t==ClickType.SwipeLeft)track.Current.Tap(990,560);else if(t==ClickType.SwipeRight)track.Current.Tap(20,560);}
 public void RequestUpdate(){track.Current.Update();}
 public void EnterSleep(){track.Pause(true);}
 public void ExitSleep(){track.Pause(false);}
 public System.Windows.Controls.UserControl GetSettingsControl(){ var panel=new StackPanel{Margin=new System.Windows.Thickness(8)};
 var caption=new TextBlock{Text="Speedhive • Strecken-ID oder Practice-Link",TextWrapping=System.Windows.TextWrapping.Wrap};
 var input=new TextBox{Text=track.Id,MinHeight=28,Margin=new System.Windows.Thickness(0,8,0,8)};
 var save=new Button{Content="Übernehmen",MinHeight=32};
 var home=new Button{Content="MSV-Standard",MinHeight=30,Margin=new System.Windows.Thickness(0,6,0,6)};
 var msg=new TextBlock{Text="Aktive ID "+track.Id,TextWrapping=System.Windows.TextWrapping.Wrap};
 Action apply=()=>{string err=track.Save(input.Text);msg.Text=err==""?"Gespeichert • ID "+track.Id:err;if(err=="")input.Text=track.Id;};
 save.Click+=(s,e)=>apply();home.Click+=(s,e)=>{input.Text=Track.Home;apply();};
 panel.Children.Add(caption);panel.Children.Add(input);panel.Children.Add(save);panel.Children.Add(home);panel.Children.Add(msg);
 return new UserControl{Content=panel};}
 public void Dispose(){track.Dispose();}
}
}




