using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using WF=System.Windows.Forms;
using Color=System.Windows.Media.Color;
using Panel=System.Windows.Controls.Panel;
namespace PulseDesktop {
 public partial class Island {
        static readonly string[] Ratios={"4:3","16:10","16:9","21:9","32:9"};
        static readonly double[] Aspects={4d/3,1.6,16d/9,21d/9,32d/9};
        static readonly int[] Widths={128,146,164,204,256}, Heights={38,40,40,42,46};
        double lastW=120,lastH=36;
        static int MatchRatio(int width,int height)
        {
            double ratio=width/(double)Math.Max(1,height);
            return Enumerable.Range(0,Aspects.Length).OrderBy(i=>Math.Abs(Aspects[i]-ratio)).First();
        }
        static Size CompactSize(Look v, System.Drawing.Rectangle monitor)
        {
            // Automatic sizing starts with the clock. Small() accounts for active items.
            if (v.Shape == 0) return new Size(120, 36);
            int pick=v.Shape-1;
            return pick<0||pick>=Widths.Length
                ?new Size(Limit(v.PillWidth,120,420),Limit(v.PillHeight,36,56))
                :new Size(Widths[pick],Heights[pick]);
        }
        static void MacPosition(Look v)
        {
            v.Free=v.Middle=v.Bottom=v.InTaskbar=v.Dock=false;
            v.LeftPct=.5;v.FreeY=.5;v.Gap=6;v.Screen=0;
            v.VisibilityMode=0;v.NoDrag=false;v.Hover=true;v.AlwaysTop=true;
        }
        void ResetIsland()
        {
            MacPosition(cfg);summoned=false;conceal=false;
            Save();Position();
            if(open)HidePanel();
            if(!guard){Wake();Small(true);}
        }

        // The pointer is in physical desktop pixels, including negative monitor origins.
        static void AnchorAfterDrag(Look v,System.Drawing.Rectangle work,Point center,Size actual,double dpi)
        {
            double halfW=Math.Min(actual.Width/2,work.Width/2d),halfH=Math.Min(actual.Height/2,work.Height/2d);
            double distance=28*dpi;
            bool left=center.X-halfW<=work.Left+distance, right=center.X+halfW>=work.Right-distance;
            bool high=center.Y-halfH<=work.Top+distance, low=center.Y+halfH>=work.Bottom-distance;
            bool corner=(left||right)&&(high||low);
            bool centerTop=high&&Math.Abs(center.X-(work.Left+work.Width*.5))<=60*dpi;
            v.InTaskbar=v.Dock=false;v.Free=!(corner||centerTop);v.Middle=false;
            v.LeftPct=corner?(left?0:1):centerTop?.5:Limit((center.X-work.Left)/work.Width,0,1);
            v.Bottom=corner&&!high;v.FreeY=Limit((center.Y-work.Top)/work.Height,0,1);
        }

        void StopMoving()
        {
            var screen=WF.Screen.FromPoint(WF.Cursor.Position);
            var p=shell.PointToScreen(new Point(0,0));
            var q=shell.PointToScreen(new Point(shell.ActualWidth,shell.ActualHeight));
            cfg.Screen=Array.FindIndex(WF.Screen.AllScreens,s=>s.DeviceName==screen.DeviceName)+1;
            AnchorAfterDrag(cfg,screen.WorkingArea,new Point((p.X+q.X)/2,(p.Y+q.Y)/2),
                new Size(Math.Abs(q.X-p.X),Math.Abs(q.Y-p.Y)),ScaleOf(screen));
            summoned=false;Save();Position();
            if(!open&&!hasPopup)Small(true);
            if(open&&page==7)Refresh(true);
        }

        void PositionPanel(StackPanel list)
        {
            var icon=Icon("\uE962",20,accent);
            var info=Stack(Label(Ui.English?"Drag the island":"Перетащи остров",15,fg,true),
                Label(Ui.English?"Drag the clock or bottom grip to a corner":"Потяни часы или нижнюю ручку к углу",12,muted));
            var row=Pad(Row(icon,Gap(14),info),14,card,15,12);row.Width=424;
            Add(list,row);
            Add(list,Row(Btn(Ui.English?"Reset to top center":"Вернуть наверх по центру",ResetIsland,256,true,36),Gap(8),
                Btn(Ui.English?"Size":"Размер",()=>{sub=5;Refresh(true);},160,false,36)));
            Add(list,Toggle(Ui.Text("Запретить перетаскивание"), cfg.NoDrag, v=>cfg.NoDrag=v));
            int n=WF.Screen.AllScreens.Length;
            Add(list,Choice(Ui.Text("Монитор"),cfg.Screen<1||cfg.Screen>n?Ui.Text("Основной"):Ui.Text("Экран ")+cfg.Screen,()=>ChangeMonitor(-1),()=>ChangeMonitor(1)));
            Add(list,Toggle(Ui.Text("Часы и дата в две строки"),cfg.DateClock,v=>cfg.DateClock=v));
            Add(list,Toggle(Ui.Text("Полоска у левой или правой стены"),cfg.Dock,v=>{
                cfg.Dock=v;
                if(v){summoned=cfg.Bottom=cfg.InTaskbar=cfg.Free=false;cfg.LeftPct=cfg.LeftPct<.5?0:1;cfg.Middle=true;cfg.Gap=0;cfg.Hover=true;}
                Position();
            }));
            Add(list,Toggle(Ui.Text("На панели задач • поверх часов Windows"),cfg.InTaskbar,v=>{
                cfg.InTaskbar=v;summoned=false;
                if(v){cfg.Free=cfg.Dock=cfg.Middle=false;cfg.DateClock=cfg.Bottom=true;cfg.LeftPct=1;cfg.Gap=6;cfg.ShowMusic=false;}
                Position();
            }));
        }

        // Show the physical aspect as a reference. Dimensions stay in WPF logical units.
        void SizingPanel(Grid parent)
        {
            var monitor=Display().Bounds;
            int guessed=MatchRatio(monitor.Width,monitor.Height);
            var current=CompactSize(cfg,monitor);
            var choices=Row();
            for(int i=0;i<7;i++)
            {
                int id=i;
                string label=i==0?(Ui.English?"Auto":"Авто"):i==6?(Ui.English?"Custom":"Свой"):Ratios[i-1];
                if(i>0)choices.Children.Add(Gap(4));
                choices.Children.Add(Btn(label,()=>{
                    if(id==6){var size=CompactSize(cfg,monitor);cfg.PillWidth=(int)size.Width;cfg.PillHeight=(int)size.Height;}
                    cfg.Shape=id;Save();Refresh(true);
                },i==6?68:60,cfg.Shape==i,30));
            }
            Place(parent,choices,0,44);
            var center=new Grid{Width=452,Height=66};
            var sample=Pad(Label(Clock(),16,fg,true),18,paper,12,0);
            sample.Child.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            sample.BorderThickness=new Thickness(1);sample.BorderBrush=outline;
            sample.Width=current.Width;sample.Height=current.Height;
            center.Children.Add(sample);
            Place(parent,Pad(center,16,card),0,84);
            var dimensions=Label("",12,muted,false,282);
            Action redraw=()=>{
                var dim=CompactSize(cfg,monitor);
                sample.Width=dim.Width;sample.Height=dim.Height;sample.CornerRadius=new CornerRadius(dim.Height*.5);
                dimensions.Text=monitor.Width+" × "+monitor.Height+"    ·    "+Ratios[guessed]+"    ·    "+(cfg.Shape==0?Ui.English?"Auto":"Авто":cfg.Shape==6?Ui.English?"Custom":"Свой":Ratios[cfg.Shape-1]);
            };
            redraw();
            Action<bool> control=width=>{
                var value=Label((width?current.Width:current.Height).ToString("0"),13,accent,true,42);value.TextAlignment=TextAlignment.Right;
                var rail=new Grid{Width=292,Height=32,Background=Brushes.Transparent,Cursor=Cursors.Hand};
                var baseBar=Pad(null,3,hot);baseBar.Height=5;rail.Children.Add(baseBar);
                var fill=Pad(null,3,accent);fill.HorizontalAlignment=HorizontalAlignment.Left;fill.Height=5;rail.Children.Add(fill);
                var dot=Pad(null,8,fg);dot.Width=dot.Height=14;dot.HorizontalAlignment=HorizontalAlignment.Left;rail.Children.Add(dot);
                double min=width?120:36,max=width?420:56;
                Action<double> draw=d=>{
                    double offset=278*(d-min)/(max-min);
                    fill.Width=offset+7;dot.Margin=new Thickness(offset,0,0,0);value.Text=d.ToString("0");
                };
                draw(width?current.Width:current.Height);
                Action<double> adjust=x=>{
                    if(cfg.Shape!=6)
                    {
                        var old=CompactSize(cfg,monitor);cfg.PillWidth=(int)old.Width;cfg.PillHeight=(int)old.Height;cfg.Shape=6;
                    }
                    int v=(int)Math.Round((min+Limit((x-7)/278,0,1)*(max-min))/2)*2;
                    if(width)cfg.PillWidth=v;else cfg.PillHeight=v;
                    draw(v);redraw();
                };
                rail.MouseLeftButtonDown+=(o,e)=>{if(!guard){rail.CaptureMouse();adjust(e.GetPosition(rail).X);e.Handled=true;}};
                rail.MouseMove+=(o,e)=>{if(rail.IsMouseCaptured&&e.LeftButton==MouseButtonState.Pressed)adjust(e.GetPosition(rail).X);};
                rail.MouseLeftButtonUp+=(o,e)=>{if(rail.IsMouseCaptured){rail.ReleaseMouseCapture();Save();Refresh(true);e.Handled=true;}};
                rail.PreviewMouseWheel+=(o,e)=>{double v=width?sample.Width:sample.Height;adjust(7+278*(v+(e.Delta>0?1:-1)*(width?6:2)-min)/(max-min));Save();Refresh(true);e.Handled=true;};
                var row=Row(Label(width?(Ui.English?"Width":"Ширина"):(Ui.English?"Thickness":"Толщина"),13,fg,true,92),rail,Gap(16),value);
                Place(parent,row,4,width?156:192);
            };
            control(true);control(false);
            Place(parent,dimensions,4,236);
            Place(parent,Btn(Ui.English?"Reset size":"Сбросить размер",()=>{cfg.Shape=0;cfg.PillWidth=164;cfg.PillHeight=40;Save();Refresh(true);},156,false,30),296,230);
            Place(parent,Label(Ui.English?"Minimum width. Music or the HUD can expand the island.":"При воспроизведении и в игре остров может стать шире.",12,muted,false,448),4,269);
        }
    }
}
