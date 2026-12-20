using System;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
namespace MSV {
class App {
 [STAThread] static void Main(string[] args){
 if(args.Length>0&&args[0]=="test"){
 using(var h=Race.MakeHandler())System.IO.File.WriteAllText("tls-test.txt",System.Net.ServicePointManager.SecurityProtocol+" / "+h.SslProtocols);
 var j=new JavaScriptSerializer();var d=Race.Read(j.Deserialize<Map>("{\"chipLabel\":\"Olaf\",\"id\":1}"),j.Deserialize<Map>("{\"stats\":{\"lapCount\":38,\"fastestTime\":\"12.210\",\"averageTime\":\"12.846\"}}"));
 if(d.laps!=38||d.avg!=12.846||d.best!=12.210||Race.Time("1:01.100")!=61.1||Race.Merge(new System.Collections.Generic.List<Driver>{d,d})[0].laps!=76)throw new Exception();
 var demo=Race.Demo();demo.Draw().Save("Vorschau.png",System.Drawing.Imaging.ImageFormat.Png);demo.Tap(900,550);demo.Tap(120,150);demo.Tap(0,0);demo.Tap(500,550);return;}
 Application.EnableVisualStyles();
 bool demoMode=args.Length>0&&args[0]=="demo";
 var track=new Track("Windows");
 var preview=demoMode?Race.Demo():null;
 var win=new Form{Text="MSV Speedhive 1.4 • Race Display"+(demoMode?" • DEMO":""),ClientSize=new Size(1016,demoMode?592:640),MinimumSize=new Size(680,460),StartPosition=FormStartPosition.CenterScreen,BackColor=Color.FromArgb(11,16,25)};
 var box=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.StretchImage};win.Controls.Add(box);
 Action<Bitmap> display=b=>{var current=track.Current;win.BeginInvoke((Action)(()=>{if(current!=track.Current||box.IsDisposed){b.Dispose();return;}var old=box.Image;box.Image=b;if(old!=null)old.Dispose();}));};
 if(demoMode)preview.Show=display;
 else{
 track.Show=display;
 var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=48,WrapContents=false,Padding=new Padding(8,6,0,0),Font=new Font("Segoe UI",10),BackColor=Color.FromArgb(23,35,52)};
 var label=new Label{Text="Strecken-ID",AutoSize=true,ForeColor=Color.White,Margin=new Padding(7,7,8,0)};
 var input=new TextBox{Text=track.Id,Width=210,Margin=new Padding(3,5,8,0)};
 var save=new Button{Text="Übernehmen",Width=124,Height=30,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(183,247,64)};
 var home=new Button{Text="MSV-Standard",Width=132,Height=30,FlatStyle=FlatStyle.Flat,ForeColor=Color.White};
 save.Click+=(s,e)=>{var error=track.Save(input.Text);if(error!="")MessageBox.Show(win,error,"Strecken-ID");else input.Text=track.Id;};
 home.Click+=(s,e)=>{input.Text=Track.Home;save.PerformClick();};
 win.AcceptButton=save;
 bar.Controls.AddRange(new Control[]{label,input,save,home});win.Controls.Add(bar);
 }
 box.MouseClick+=(s,e)=>(preview??track.Current).Tap(e.X*1016/box.Width,e.Y*592/box.Height);
 win.Shown+=(s,e)=>{if(demoMode)preview.Update();else track.Start();};
 win.FormClosed+=(s,e)=>{track.Dispose();if(preview!=null)preview.Dispose();};Application.Run(win);
 }
}
}
