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
using WF = System.Windows.Forms;
using Color = System.Windows.Media.Color;
using Panel = System.Windows.Controls.Panel;

namespace PulseDesktop
{
    [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IOutputMeter
    {
        void GetPeakValue(out float peak);
    }

    public partial class Island
    {
        IOutputMeter meter;
        DateTime lastConnect;
        double envelope = .18;
        void EndMeter()
        {
            var old = meter;
            meter = null;
            if (old != null)
                try
                {
                    Marshal.ReleaseComObject(old);
                }
                catch
                {
                }
        }

        double Peak()
        {
            if (studio)
                return .4;
            if (meter == null || (DateTime.Now - lastConnect).TotalSeconds > 25)
            {
                if (meter == null && (DateTime.Now - lastConnect).TotalSeconds < 5)
                    return .15;
                EndMeter();
                lastConnect = DateTime.Now;
                IDevices devices = null;
                IDevice d = null;
                try
                {
                    devices = (IDevices)new Enumerator();
                    devices.GetDefaultAudioEndpoint(0, 1, out d);
                    object instance;
                    Guid id = typeof(IOutputMeter).GUID;
                    d.Activate(ref id, 23, IntPtr.Zero, out instance);
                    meter = (IOutputMeter)instance;
                }
                catch
                {
                    return .15;
                }
                finally
                {
                    if (d != null)
                        Marshal.ReleaseComObject(d);
                    if (devices != null)
                        Marshal.ReleaseComObject(devices);
                }
            }

            try
            {
                float level;
                meter.GetPeakValue(out level);
                return Limit(level, 0, 1);
            }
            catch
            {
                EndMeter();
                return .15;
            }
        }

        void PaintBeat()
        {
            if (guard || open || conceal || !IsVisible || cfg.Eco || !track.Playing || !cfg.ShowMusic || hasPopup || InHud || cfg.DateClock || (!cfg.React && !cfg.Glow))
            {
                if (meter != null)
                    EndMeter();
                return;
            }

            envelope = cfg.React ? Math.Max(envelope * .63, Math.Sqrt(Peak())) : .55;
        }

        Brush EffectInk(double ratio)
        {
            if (cfg.WaveColor == 0)
                return accent;
            string[] left =
            {
                "",
                "FF8935",
                "A184FF",
                "15DCB3",
                "FF4C67",
                "FCFCFC",
                "FCD54B",
                "449BFC"
            };
            string[] right =
            {
                "",
                "FF4980",
                "45B7FF",
                "A6ED53",
                "A788FF",
                "999BAB",
                "FF7F31",
                "3DE7DF"
            };
            var a = B("#" + left[cfg.WaveColor]).Color;
            var b = B("#" + right[cfg.WaveColor]).Color;
            return new SolidColorBrush(Color.FromRgb((byte)(a.R + (b.R - a.R) * ratio), (byte)(a.G + (b.G - a.G) * ratio), (byte)(a.B + (b.B - a.B) * ratio)));
        }

        // Reeds remains the persisted field name to retain the selected edge on upgrade.
        void PulseRibbon(Grid box,double width)
        {
            bool solo=cfg.Reeds==3,above=cfg.Reeds==2;
            double height=solo?34:10;
            var plane=new Grid{Width=width-2,Height=height,ClipToBounds=true,IsHitTestVisible=false,
                VerticalAlignment=above?VerticalAlignment.Top:VerticalAlignment.Bottom};
            for(int k=0;k<4;k++)
            {
                double phase=.5*k, amplitude=height*(.45-.038*k);
                var shape=new StreamGeometry();
                using(var brush=shape.Open())
                {
                    for(int i=0;i<=(int)width+3;i++){
                        double x=i/width;
                        double y=height*.5+amplitude*Math.Sin(Math.PI*x)*Math.Sin(4*Math.PI*x+phase);
                        var pt=new Point(i,y);
                        if(i==0)brush.BeginFigure(pt,false,false);
                        else brush.LineTo(pt,true,true);
                    }
                }
                shape.Freeze();
                var path=new System.Windows.Shapes.Path{
                    Data=shape,Stroke=EffectInk(.21*k),StrokeThickness=k==0?(solo?2.45:1.55):1.2,
                    Opacity=(solo?1:.76)*(1-.18*k),UseLayoutRounding=false
                };
                plane.Children.Add(path);
                if(!cfg.Eco&&!check&&cfg.Motion!=2){
                    var flow=new ScaleTransform(1,1);
                    path.RenderTransformOrigin=new Point(.5,.5);
                    path.RenderTransform=flow;
                    flow.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(1,-.82,TimeSpan.FromSeconds(1.75+.16*k)){
                        AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,BeginTime=TimeSpan.FromMilliseconds(k*226),
                        EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}});
                }
            }
            box.Children.Insert(0,plane);
        }

        void FinishMini(Grid box, double w)
        {
            if (InHud)
            {
                if (cfg.GameStyle == 2)
                    plate.Paint(Tint(B("#31080B"), .76),plate.Edge,false);
                if (cfg.GameStyle == 1)
                    plate.Paint(paper,B("#45FEC9"),false);
                return;
            }

            if (cfg.Reeds > 0)
            {
                PulseRibbon(box, w);
                if (cfg.Reeds == 3)
                {
                    plate.Paint(Tint(fg, .01), Brushes.Transparent, false);
                    shell.Effect = null;
                    mini.Visibility = Visibility.Hidden;
                    return;
                }
            }

            if (!cfg.ShowMusic || !track.HasControl || cfg.DateClock)
                return;
            if (cfg.Progress)
                ProgressMini(box, w);
            if (cfg.Grow && cfg.Reeds == 0)
            {
                double prev = 0;
                miniUpdates.Add(() =>
                {
                    double x = w + Math.Round((Math.Min(120, W - w)) * Limit(track.Duration > 0 ? track.Estimate / track.Duration : 0, 0, 1));
                    if (x != prev)
                    {
                        prev = x;
                        GrowSurface(x);
                    }
                });
            }

            if (cfg.Glow && !cfg.Eco)
            {
                var fx = new DropShadowEffect
                {
                    BlurRadius = 24,
                    ShadowDepth = 0,
                    Color = ((SolidColorBrush)EffectInk(.5)).Color,
                    Opacity = .38
                };
                shell.Effect = fx;
                miniUpdates.Add(() => fx.Opacity = track.Playing ? .12 + .75 * envelope : .08);
            }
        }

        void EffectControls(StackPanel list)
        {
            Add(list, Pick(Ui.Text("Палитра"), new[] { Ui.Text("Цвет темы"), Ui.Text("Закат"), Ui.Text("Лёд"), (Ui.English?"Citrus":"Цитрус"), Ui.Text("Ягоды"), Ui.Text("Графит"), Ui.Text("Огонь"), Ui.Text("Море") }, cfg.WaveColor, v => cfg.WaveColor = v));
            Add(list, Toggle(Ui.Text("Реакция на уровень звука Windows"), cfg.React, v => cfg.React = v));
            Add(list, Toggle(Ui.Text("Расширять по мере воспроизведения"), cfg.Grow, v => cfg.Grow = v));
            Add(list, Toggle(Ui.Text("Строка песни на острове"), cfg.MiniLyrics, v => cfg.MiniLyrics = v));
            Add(list, Pick(Ui.English?"Pulse ribbon":"Лента Pulse", new[] { Ui.Text("Нет"), Ui.Text("Снизу"), Ui.Text("Сверху"), (Ui.English?"Ribbon only":"Только лента") }, cfg.Reeds, v => cfg.Reeds = v));
            Add(list, CopyText(Ui.Text("Реакция использует пиковый уровень воспроизведения всей системы. Звук и микрофон не записываются."), 12, 418));
        }

        void VolumeHover(Grid host, Button source)
        {
            var dock = new Grid
            {
                Width = 217,
                Height = 48,
                Background = Brushes.Transparent
            };
            var box = Pad(null, 14, paper, 8, 2);
            box.BorderBrush = outline;
            box.BorderThickness = new Thickness(1);
            box.Height = 42;
            box.VerticalAlignment = VerticalAlignment.Top;
            dock.Children.Add(box);
            Place(host, dock, 235, 76);
            dock.Visibility = Visibility.Collapsed;
            var fade = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(280)
            };
            fade.Tick += (o, e) =>
            {
                fade.Stop();
                if (!dock.IsMouseOver && !source.IsMouseOver)
                    dock.Visibility = Visibility.Collapsed;
            };
            source.MouseEnter += (o, e) =>
            {
                fade.Stop();
                int v = studio ? 50 : Sound.Level();
                if (v == -2)
                    return;
                var strip = LevelBar(Math.Max(0, v), n =>
                {
                    if (!studio)
                        Sound.Level(false, 0, false, n);
                }, () =>
                {
                }, 133);
                box.Child = strip;
                dock.Visibility = Visibility.Visible;
            };
            source.MouseLeave += (o, e) => fade.Start();
            dock.MouseEnter += (o, e) => fade.Stop();
            dock.MouseLeave += (o, e) => fade.Start();
            source.Unloaded += (o, e) => fade.Stop();
        }

        static bool AutoStart()
        {
            try
            {
                return Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run", "PulseForWindows", null) != null;
            }
            catch
            {
                return false;
            }
        }

        void Startup(bool on)
        {
            if (studio)
            {
                Tell(Ui.Text("В демо автозапуск отключён"));
                return;
            }

            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (on)
                        k.SetValue("PulseForWindows", "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\"");
                    else
                        k.DeleteValue("PulseForWindows", false);
                }
            }
            catch
            {
                Tell(Ui.Text("Нет доступа к автозапуску"));
            }
        }
    }
}
