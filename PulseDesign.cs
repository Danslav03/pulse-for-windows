using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Input;

namespace PulseDesktop
{
    public partial class Island
    {
        Brush Spotlight()
        {
            return card;
        }
        void PulseFooter()
        {
            foot=Label("",11,muted,false,448);
            foot.TextAlignment=TextAlignment.Center;
            Place(pane,foot,22,357);
            var grip=Pad(null,2,Tint(fg,.27));grip.Width=46;grip.Height=4;
            grip.Cursor=cfg.NoDrag?Cursors.Arrow:Cursors.SizeAll;
            Place(pane,grip,223,379);
        }
        FrameworkElement Segment(string title,Action press,double width,bool selected)
        {
            var text=Label(title,12.5,selected?fg:muted,true);
            var v=new Viewbox{Child=text,MaxWidth=width-10,MaxHeight=20,StretchDirection=StretchDirection.DownOnly};
            var layer=new Grid{Width=width,Height=32};
            layer.Children.Add(v);
            if(selected){
                var edge=Pad(null,1.5,accent);edge.Width=width*.44;edge.Height=2.5;
                edge.VerticalAlignment=VerticalAlignment.Bottom;layer.Children.Add(edge);
            }
            return Hit(layer,press,width,32,selected?Tint(accent,.115):card,title,8);
        }
        void PulseTime(Grid g)
        {
            var t=Live(Clock,cfg.Clock24?(cfg.ShowSec?35:45):(cfg.ShowSec?28:34),fg,true,222);
            t.FontFamily=new FontFamily("Segoe UI Variable Display, Segoe UI");t.FontWeight=FontWeights.Bold;
            Place(g,t,1,cfg.Clock24&&!cfg.ShowSec?-5:6);
            Place(g,Live(DateLabel,13.2,muted,false,221),3,54);
            if(cfg.Weather&&Services.WeatherAt!=""){
                Place(g,Icon(Services.WeatherSymbol,34,accent),235,13);
                var temp=Label(Services.WeatherAt,26,fg,true,167);temp.TextAlignment=TextAlignment.Right;Place(g,temp,282,3);
                var place=Label(Services.WeatherDesc,12,muted,false,174);place.TextAlignment=TextAlignment.Right;Place(g,place,274,40);
            }
            else if(cfg.ShowStats)
            {
                int[] ids=Stat(6)==""?new[]{0,1}:new[]{0,1,6};
                int spacing=ids.Length==3?72:88;
                for(int index=0;index<ids.Length;index++){
                    int id=ids[index]; double x=451-(ids.Length-index)*spacing;
                    var value=Live(()=>Stat(id),17,fg,true,spacing-12);
                    Place(g,value,x+6,21);
                    var title=Label(id==0?"CPU":id==1?"RAM":Ui.English?"BATT":"ЗАРЯД",10.5,muted,true,spacing-12);
                    Place(g,title,x+6,7);
                    double width=spacing-14;
                    var rail=Pad(null,2,Tint(fg,.12));rail.Width=width;rail.Height=4;Place(g,rail,x+6,50);
                    var fill=Pad(null,2,accent);fill.Height=4;Place(g,fill,x+6,50);
                    updates.Add(()=>{int p;fill.Width=int.TryParse(Stat(id).TrimEnd('%'),out p)?width*Limit(p/100d,0,1):0;});
                }
            }
            if(cfg.Devices||cfg.Privacy||cfg.Downloads){
                var items=Live(()=>String.Join("  •  ",new[]{access,download,batteries}.Where(x=>x!="")),10.5,accent,true,220);
                items.TextAlignment=TextAlignment.Right;Place(g,items,228,62);
            }
            HomeActions(g);
        }
        // Every stroke on this dial represents one minute out of a 60-minute turn,
        // or a sixtieth of the active countdown. The missing sector stays visible.
        Grid Dial(bool active)
        {
            var face=new Grid{Width=126,Height=126,IsHitTestVisible=false};
            var marks=new Line[60];
            Brush inactive=Tint(fg,light?.19:.18);
            for(int i=0;i<60;i++){
                double a=(i*6-90)*Math.PI/180,dx=Math.Cos(a),dy=Math.Sin(a);
                double inside=i%5==0?47:51;
                var segment=new Line{X1=63+inside*dx,Y1=63+inside*dy,X2=63+57*dx,Y2=63+57*dy,
                    StrokeThickness=i%5==0?2.8:1.75,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
                    Stroke=i<25?accent:inactive,UseLayoutRounding=false};
                face.Children.Add(segment);marks[i]=segment;
            }
            var center=new Ellipse{Width=84,Height=84,Fill=active?Tint(accent,.1):accent};
            face.Children.Add(center);
            if(!active){
                var number=Label("25",30,ink,true);number.FontWeight=FontWeights.Bold;
                var desc=Row(Icon("\uE768",10,ink),Gap(4),Label(Ui.English?"min":"мин",11.5,ink,true));
                number.HorizontalAlignment=desc.HorizontalAlignment=HorizontalAlignment.Center;
                var label=Stack(number,desc);label.VerticalAlignment=VerticalAlignment.Center;
                label.Margin=new Thickness(0,-5,0,0);face.Children.Add(label);
            }else{
                var number=Live(()=>((int)Math.Ceiling(100*Limit(1-timer.Progress,0,1)))+"%",20,accent,true,80);
                number.TextAlignment=TextAlignment.Center;
                face.Children.Add(number);
                int before=-1;
                updates.Add(()=>{
                    int n=(int)Math.Ceiling(60*Limit(1-timer.Progress,0,1));
                    if(n!=before){for(int i=0;i<60;i++)marks[i].Stroke=i<n?accent:inactive;before=n;}
                });
            }
            return face;
        }
        void PulseReady(Grid g)
        {
            var lead=Hit(Dial(false),()=>StartFromHome(25),126,126,null,MinuteText(25),56);
            lead.ToolTip=(Ui.English?"Start a timer for ":"Запустить таймер на ")+MinuteText(25);
            Place(g,lead,12,11);
            Place(g,Label(Ui.English?"Timer":"Таймер",21,fg,true),151,20);
            string custom=Ui.English?"Custom time":"Своё время";
            var more=Row(Label(custom,12.5,muted,true),Gap(4),Icon("\uE76C",13,muted));
            Place(g,Hit(more,()=>ShowPage(1,true),115,32,null,custom,8),323,18);
            Place(g,Label(Ui.English?"Choose a duration to start":"Выбери время для запуска",12.5,muted,false,282),152,51);
            for(int i=0;i<2;i++){
                int min=i==0?5:45;
                string name=MinuteText(min);
                var row=Row(Icon("\uE768",13,accent),Gap(7),Label(name,15,fg,true));
                var b=Hit(row,()=>StartFromHome(min),135,43,Tint(fg,.084),name,11);
                b.ToolTip=(Ui.English?"Start a timer for ":"Запустить таймер на ")+name;
                Place(g,b,152+i*144,83);
            }
        }
        void PulseCountdown(Grid g)
        {
            Place(g,Hit(Dial(true),()=>ShowPage(1,true),126,126,null,NavLabel(1),56),12,11);
            var h=Label((timer.Running?(Ui.English?"Remaining":"Осталось"):(Ui.English?"Paused":"На паузе"))+"   ·   "+MinuteText((int)timer.Total.TotalMinutes),13,muted,true,240);
            Place(g,h,153,13);
            var clock=Live(()=>timer.ToString(),34,fg,true,277);
            Place(g,Hit(clock,()=>ShowPage(1,true),277,46,null,NavLabel(1),8),152,31);
            var name=timer.Running?Ui.Text("Пауза"):Ui.Text("Продолжить");
            Place(g,Hit(Row(Icon(timer.Running?"\uE769":"\uE768",14,ink),Gap(8),Label(name,13,ink,true)),ToggleTime,145,39,accent,name,10),153,88);
            var cancel=Ui.English?"Cancel timer":"Отменить таймер";
            Place(g,Hit(Label(Ui.English?"Cancel":"Отменить",13,fg,true),()=>{timer.Set(cfg.Minutes*60);PlayCue(Cue.Close);Refresh(true);},122,39,card,cancel,10),308,88);
        }
        FrameworkElement Disc(double size)
        {
            var vinyl=new Grid {Width=size,Height=size,IsHitTestVisible=false};
            var black=new SolidColorBrush(Color.FromRgb(25,26,31));
            var record=new Ellipse{Width=size*.81,Height=size*.81,Fill=black,
                Stroke=Tint(B("#FFFFFF"),.22),StrokeThickness=1};
            vinyl.Children.Add(record);
            if(size>30)foreach(double r in new[]{.65,.55})
                vinyl.Children.Add(new Ellipse{Width=size*r,Height=size*r,Stroke=Tint(B("#FFFFFF"),.16),StrokeThickness=.7});
            vinyl.Children.Add(new Ellipse{Width=size*.37,Height=size*.37,Fill=accent});
            vinyl.Children.Add(new Ellipse{Width=size*.095,Height=size*.095,Fill=black});
            return vinyl;
        }
        void PulseMusic(Grid g)
        {
            var cover=Cover(56);
            var title=Live(()=>String.IsNullOrWhiteSpace(track.Title)?Ui.Text("Плеер"):track.Title,16,fg,true,208);
            var artist=Live(()=>String.Join(" · ",new[]{track.Artist,track.Source}.Where(x=>!String.IsNullOrWhiteSpace(x))),12.5,muted,false,208);
            artist.Margin=new Thickness(0,4,0,0);
            var link=Hit(Row(cover,Gap(12),Stack(title,artist)),()=>ShowPage(12,true),282,64,null,NavLabel(12),12);
            link.ToolTip=Ui.English?"Open full player":"Открыть плеер и очередь";
            Place(g,link,13,12);
            var play=IB(track.Playing?"\uE769":"\uE768",Ui.Text("Пауза / воспроизведение"),()=>Media("play"),46,19,true);
            Place(g,IB("\uE892",Ui.Text("Предыдущий трек"),()=>Media("prev"),37,19),300,25);
            Place(g,play,342,21);
            Place(g,IB("\uE893",Ui.Text("Следующий трек"),()=>Media("next"),37,19),393,25);
            var timeline=new Grid{Width=414,Height=35,Background=Brushes.Transparent};
            var trackBar=Pad(null,1,Tint(fg,.15));trackBar.Height=2;timeline.Children.Add(trackBar);
            var fill=Pad(null,1,accent);fill.Height=2;fill.HorizontalAlignment=HorizontalAlignment.Left;timeline.Children.Add(fill);
            var ticks=new Border[69];var off=Tint(fg,.25);
            for(int j=0;j<ticks.Length;j++){
                double h=j%6==0?20:j%3==0?13:7;
                var part=Pad(null,1.2,off);part.Width=2.5;part.Height=h;
                Place(timeline,part,j*6+1,(35-h)*.5);ticks[j]=part;
            }
            var head=Pad(null,2,accent);head.Height=30;head.Width=4;Place(timeline,head,0,2);
            timeline.MouseLeftButtonDown+=(s,e)=>{if(track.CanSeek&&track.Duration>0)Media("seek",Limit(e.GetPosition(timeline).X/414,0,1));};
            Place(g,timeline,19,78);
            Place(g,Live(()=>track.Duration>0?Countdown.Clock(track.Estimate):"",12,muted),18,115);
            var end=Live(()=>track.Duration>0?Countdown.Clock(track.Duration):"",12,muted,false,83);
            end.TextAlignment=TextAlignment.Right;Place(g,end,351,115);
            var wave=new Grid();wave.Children.Add(Bars(12));Place(g,wave,212,117);
            var prior=track;
            updates.Add(()=>{
                timeline.Cursor=track.CanSeek&&track.Duration>0?Cursors.Hand:Cursors.Arrow;
                double ratio=track.Duration<=0?0:Limit(track.Estimate/track.Duration,0,1);
                head.Visibility=track.Duration>0?Visibility.Visible:Visibility.Hidden;
                head.Margin=new Thickness(Math.Round(410*ratio),2,0,0);fill.Width=414*ratio;
                for(int j=0;j<ticks.Length;j++)ticks[j].Background=j<ticks.Length*ratio?accent:off;
                if(prior!=track&&(prior.Playing!=track.Playing||prior.Art!=track.Art||prior.Title!=track.Title)){
                    var newCover=Cover(56);cover.Child=null;cover.Background=newCover.Background;
                    if(track.Art==null||!cfg.ShowArt)cover.Child=Disc(56);
                    wave.Children.Clear();wave.Children.Add(Bars(12));
                    play.Content=Icon(track.Playing?"\uE769":"\uE768",19,ink);
                }
                prior=track;
            });
        }
    }
}
