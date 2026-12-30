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
    public partial class Island
    {
        static readonly string[] styles =
        {
            "Мандарин",
            "Классика",
            "Светлый",
            "Стекло",
            "Лёд",
            "Закат",
            "Лес",
            "Пион",
            "Океан",
            "Неон",
            "Графит",
            "Мята",
            "Черника",
            "Мёд",
            "Рубин",
            "Лазурь",
            "Бумага",
            "Терминал",
            "Свой цвет"
        };
        static readonly string[] swatches =
        {
            "FF974B",
            "F7F7FA",
            "D7520D",
            "85BDFF",
            "A0DCFF",
            "FFAA6C",
            "B1E073",
            "FA93C5",
            "53DBFE",
            "E998FF",
            "BCC4D1",
            "54E0BA",
            "B99BFF",
            "FFD064",
            "FF6679",
            "648FFF",
            "AA471D",
            "60F98F",
            "FF8935"
        };
        static readonly string[] backgrounds =
        {
            "121419",
            "0D0D0E",
            "F3F4F7",
            "24303D",
            "162D41",
            "391D17",
            "122719",
            "321B2B",
            "071F32",
            "200D2E",
            "24262B",
            "102A27",
            "211938",
            "2A2312",
            "2D111D",
            "111D37",
            "FFF4E4",
            "0D1711",
            "151516"
        };
        static SolidColorBrush B(string s)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));
            b.Freeze();
            return b;
        }

        static SolidColorBrush Tint(Brush brush, double factor)
        {
            var c = ((SolidColorBrush)brush).Color;
            return new SolidColorBrush(Color.FromArgb((byte)(255 * factor), c.R, c.G, c.B));
        }

        static Brush Contrast(Brush b)
        {
            Color c = ((SolidColorBrush)b).Color;
            return c.R * .30 + c.G * .59 + c.B * .11 > 142 ? B("#151517") : B("#FFFFFF");
        }

        void Palette()
        {
            int i = Math.Max(0, Array.IndexOf(styles, cfg.Theme));
            light = i == 2 || i == 16;
            fg = B(light ? "#1D1D20" : "#FAFAFB");
            muted = B(light ? "#595A62" : "#B3B7C2");
            dim = B(light ? "#71717B" : "#82848D");
            accent = B(i == styles.Length - 1 ? cfg.Custom : "#" + swatches[i]);
            ink = Contrast(accent);
            var baseColor = B(i == styles.Length - 1 ? cfg.Back : "#" + backgrounds[i]);
            if (i == styles.Length - 1)
            {
                light = ((SolidColorBrush)Contrast(baseColor)).Color.B < 100;
                fg = B(cfg.TextColor);
                muted = Tint(fg, .73);
                dim = Tint(fg, .64);
            }

            paper = Tint(baseColor, Math.Min(1.0, (i == 3 ? .83 : 1) * cfg.Opacity / 100d));
            card = Tint(fg, light ? .07 : .065);
            hot = Tint(fg, .14);
            outline = Tint(fg, light ? .12 : .11);
            FontFamily = new FontFamily(cfg.Font=="Segoe UI"?"Segoe UI Variable Text, Segoe UI":cfg.Font);
            Foreground = fg;
        }

        static void Place(Grid grid, FrameworkElement obj, double x, double y)
        {
            obj.HorizontalAlignment = HorizontalAlignment.Left;
            obj.VerticalAlignment = VerticalAlignment.Top;
            obj.Margin = new Thickness(x, y, 0, 0);
            grid.Children.Add(obj);
        }

        static StackPanel Row(params UIElement[] els)
        {
            var p = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            foreach (var el in els)
                p.Children.Add(el);
            return p;
        }

        static Border Gap(double width)
        {
            return new Border
            {
                Width = width
            };
        }

        static StackPanel Stack(params UIElement[] els)
        {
            var p = new StackPanel();
            foreach (var el in els)
                p.Children.Add(el);
            return p;
        }

        static Border Pad(UIElement child, double radius, Brush brush, double hx = 0, double vy = 0)
        {
            return new Border
            {
                Background = brush,
                CornerRadius = new CornerRadius(radius),
                Padding = new Thickness(hx, vy, hx, vy),
                Child = child
            };
        }

        TextBlock Label(string s, double size, Brush color = null, bool bold = false, double width = Double.NaN)
        {
            var t = new TextBlock
            {
                Text = s,
                FontSize = size,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = color ?? fg,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center,
                Width = width,
                TextWrapping = TextWrapping.NoWrap
            };
            Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular);
            return t;
        }

        TextBlock CopyText(string s, double size = 13, double width = 440)
        {
            var t = Label(s, size, muted, false, width);
            t.TextWrapping = TextWrapping.Wrap;
            t.LineHeight = size * 1.41;
            return t;
        }

        TextBlock Live(Func<string> get, double size, Brush color = null, bool bold = false, double width = Double.NaN, bool sm = false)
        {
            var t = Label(get(), size, color, bold, width);
            (sm ? miniUpdates : updates).Add(() =>
            {
                string s = get();
                if (t.Text != s)
                    t.Text = s;
            });
            return t;
        }

        static ControlTemplate buttonTemplate;
        Button Hit(object what, Action action, double width = Double.NaN, double height = 34, Brush bg = null, string tip = null, double r = 11)
        {
            if (buttonTemplate == null)
                buttonTemplate = (ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Grid><Border Background='{TemplateBinding Background}' CornerRadius='{Binding Tag,RelativeSource={RelativeSource TemplatedParent}}'/><Border x:Name='glow' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' CornerRadius='{Binding Tag,RelativeSource={RelativeSource TemplatedParent}}' Background='Transparent'/><ContentPresenter VerticalAlignment='Center' HorizontalAlignment='Center'/></Grid><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='glow' Property='Background' Value='#15A0A0AF'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='glow' Property='Background' Value='#25A0A0AF'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='glow' Property='BorderBrush' Value='{Binding BorderBrush,RelativeSource={RelativeSource TemplatedParent}}'/><Setter TargetName='glow' Property='BorderThickness' Value='1.5'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
            var b = new Button
            {
                Template = buttonTemplate,
                Width = width,
                Height = height,
                Tag = new CornerRadius(width==height || r<10 ? r : Math.Min(11,r)),
                Cursor = Cursors.Hand,
                Background = bg ?? Brushes.Transparent,
                BorderBrush=accent,
                Content = what,
                Foreground = fg,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (!String.IsNullOrEmpty(tip))
            {
                b.ToolTip = tip;
                System.Windows.Automation.AutomationProperties.SetName(b, tip);
            }

            b.Click += (o, e) =>
            {
                e.Handled = true;
                action();
            };
            return b;
        }

        Button Btn(string label, Action act, double w = 100, bool primary = false, double h = 34)
        {
            return Hit(Label(label, 13, primary ? ink : fg, true), act, w, h, primary ? accent : card, label, h / 2);
        }

        Button IB(string ico, string name, Action act, double w = 34, double size = 16, bool active = false)
        {
            return Hit(Icon(ico, size, active ? ink : fg), act, w, w, active ? accent : Brushes.Transparent, name, w / 2);
        }

        TextBox Input(string s, double w, int length = 500)
        {
            var x = new TextBox
            {
                Text = s,
                FontFamily = new FontFamily(cfg.Font),
                FontSize = 14,
                Width = w,
                Background = Brushes.Transparent,
                Foreground = fg,
                CaretBrush = accent,
                SelectionBrush = accent,
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(10, 4, 10, 5),
                Height = 36,
                MaxLength = length,
                BorderThickness = new Thickness(0),
                FocusVisualStyle = null
            };
            x.GotKeyboardFocus += (o, e) =>
            {
                typing = true;
                autoClose = DateTime.MaxValue;
            };
            x.LostKeyboardFocus += (o, e) =>
            {
                typing = false;
            };
            return x;
        }

        static Style slim;
        static ScrollViewer Scroll(FrameworkElement el, double w = 452, double h = 288)
        {
            if (slim == null)
                slim = (Style)XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'>
    <Setter Property='Width' Value='10'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
    <Grid Background='Transparent'><Track Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'>
    <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0'/></Track.DecreaseRepeatButton>
    <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='#888A8B92' CornerRadius='3' Margin='3,1,2,1'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
    <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0'/></Track.IncreaseRepeatButton>
    </Track></Grid></ControlTemplate></Setter.Value></Setter></Style>");
            var s = new ScrollViewer
            {
                Content = el,
                Width = w,
                Height = h,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                PanningMode = PanningMode.VerticalOnly,
                CanContentScroll = false
            };
            s.Resources.Add(typeof(ScrollBar), slim);
            return s;
        }

        static void Add(StackPanel to, FrameworkElement item, double bottom = 8)
        {
            item.HorizontalAlignment = HorizontalAlignment.Left;
            item.Margin = new Thickness(0, 0, 0, bottom);
            to.Children.Add(item);
        }

        UIElement TitleRow(string s, string desc = "")
        {
            return Row(Label(s, 24, fg, true), Gap(12), Label(desc, 12, muted));
        }

        FrameworkElement Tabs(string[] titles, Action<int> change = null, double w = 452)
        {
            var r = Row();
            for (int i = 0; i < titles.Length; i++)
            {
                int j = i;
                if (i > 0)
                    r.Children.Add(Gap(6));
                r.Children.Add(Segment(titles[i], () =>
                {
                    if (change != null)
                        change(j);
                    else
                    {
                        sub = j;
                        Refresh(true);
                    }
                }, Math.Round((w+6)*(i+1)/titles.Length)-Math.Round((w+6)*i/titles.Length)-6, sub == i));
            }

            return r;
        }

        void BuildPage(Grid g)
        {
            switch (page)
            {
                case 0:
                    PulseTime(g);
                    break;
                case 1:
                    TimePage(g);
                    break;
                case 2:
                    Focus(g);
                    break;
                case 3:
                    Summary(g);
                    break;
                case 4:
                    Shelf(g);
                    break;
                case 5:
                    Ideas(g);
                    break;
                case 6:
                    Game(g);
                    break;
                case 7:
                    StylePage(g);
                    break;
                case 8:
                    Settings(g);
                    break;
                case 9:
                    Translate(g);
                    break;
                case 10:
                    Calculate(g);
                    break;
                case 11:
                    Presets(g);
                    break;
                case 12:
                    Music(g);
                    break;
            }
        }

        string Clock()
        {
            return DateTime.Now.ToString((cfg.Clock24 ? "HH:mm" : "hh:mm") + (cfg.ShowSec ? ":ss" : "") + (cfg.Clock24 ? "" : " tt"), CultureInfo.InvariantCulture);
        }

        string DateLabel()
        {
            return DateTime.Now.ToString("dddd, d MMMM", cfg.English ? CultureInfo.GetCultureInfo("en-US") : RU);
        }

        static string Percent(int x)
        {
            return x < 0 ? "—" : x + "%";
        }

        string Stat(int i)
        {
            var power = WF.SystemInformation.PowerStatus;
            switch (i)
            {
                case 0:
                    return Percent(Native.CPU);
                case 1:
                    return Percent(Native.RAM);
                case 2:
                    return Percent(Native.GPU);
                case 3:
                    return Native.Fps > 0 ? Native.Fps.ToString() : "—";
                case 4:
                    return Native.Ping >= 0 ? Native.Ping + Ui.Text(" мс") : "—";
                case 5:
                    return Native.Temp > 0 ? Native.Temp + "°" : "—";
                default:
                    return power.BatteryChargeStatus == WF.BatteryChargeStatus.NoSystemBattery || power.BatteryLifePercent < 0 || power.BatteryLifePercent > 1 ? "" : Percent((int)(power.BatteryLifePercent * 100));
            }
        }

        FrameworkElement Bars(int h)
        {
            var r = Row();
            for (int i = 0; i < 5; i++)
            {
                var b = Pad(null, 2, accent);
                b.Width = 2.6;
                b.Height = 4;
                b.Margin = new Thickness(1, 0, 1, 0);
                b.VerticalAlignment = VerticalAlignment.Center;
                if (track.Playing && !check && !cfg.Eco && cfg.Motion != 2)
                {
                    var a = new DoubleAnimation(3d / h, (h - i % 3 * 3) / (double)h, TimeSpan.FromMilliseconds(225 + (i * 91) % 213))
                    {
                        AutoReverse = true,
                        RepeatBehavior = RepeatBehavior.Forever,
                        BeginTime = TimeSpan.FromMilliseconds(i * 73),
                        EasingFunction = new SineEase
                        {
                            EasingMode = EasingMode.EaseInOut
                        }
                    };
                    b.Height = h;
                    var scale = new ScaleTransform(1, 3d / h);
                    b.RenderTransform = scale;
                    b.RenderTransformOrigin = new Point(.5, .5);
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty, a);
                }
                else
                    b.Height = track.Playing ? new[]
                    {
                        .45,
                        1,
                        .6,
                        .77,
                        .32
                    }[i] * h : 3;
                r.Children.Add(b);
            }

            return r;
        }

        Border Cover(double s)
        {
            var b = Pad(null, s * .24, Tint(accent, .16));
            b.Width = b.Height = s;
            if (track.Art != null && cfg.ShowArt)
                b.Background = new ImageBrush(track.Art)
                {
                    Stretch = Stretch.UniformToFill
                };
            else
                b.Child = Disc(s);
            return b;
        }

        FrameworkElement Notification(Notice n)
        {
            var g = new Grid
            {
                Width = n.Source == null ? Double.NaN : 396
            };
            if (n.Source == null)
            {
                var t = Label(n.Head,13,fg,true,Math.Min(360,Math.Max(110,n.Head.Length*8)));
                t.TextAlignment=TextAlignment.Center;
                t.Margin = new Thickness(13, 0, 13, 0);
                t.HorizontalAlignment = HorizontalAlignment.Center;
                g.Children.Add(t);
                return g;
            }

            var spine=Pad(null,2,accent);spine.Width=3;spine.Height=51;Place(g,spine,6,23);
            Place(g, Row(Icon(n.Call ? "\uE717" : "\uE715", 14, accent), Gap(8), Label(n.Source, 12, muted, true)), 16, 12);
            Place(g, IB("\uE8BB", Ui.Text("Закрыть"), HidePanel, 23, 11), 356, 7);
            Place(g, Label(n.Head, 17, fg, true, 350), 16, 34);
            Place(g, Label(n.Body, 13, muted, false, 360), 16, 60);
            if (n.Call)
            {
                Place(g, Row(Hit(Label(Ui.Text("Принять"), 13, B("#FFFFFF"), true), () => Answer(true), 176, 33, B("#19844E"), Ui.Text("Принять"), 17), Gap(10), Hit(Label(Ui.Text("Отклонить"), 13, B("#FFFFFF"), true), () => Answer(false), 176, 33, B("#BB303C"), Ui.Text("Отклонить"), 17)), 16, 92);
            }
            else
            {
                g.Cursor = Cursors.Hand;
                g.MouseLeftButtonUp += (s, e) =>
                {
                    if (!studio && (n.Source == "Telegram" || n.Source == "Discord"))
                        Feed.Open(n.Source);
                    HidePanel();
                };
            }

            return g;
        }

        void TimePage(Grid g)
        {
            Place(g, Tabs(new[] { Ui.Text("Таймер"), Ui.Text("Секундомер") }), 0, 0);
            if (sub == 0)
            {
                TextBox input=null;
                var t = Live(() => {
                    int value;
                    if(!timer.Running && input!=null && Int32.TryParse(input.Text,out value) && value>=1 && value<=360 && value!=timer.Total.TotalMinutes)
                        return Countdown.Clock(value*60);
                    return timer.ToString();
                }, 62, fg, true, 452);
                t.TextAlignment = TextAlignment.Center;
                Place(g, t, 0, 45);
                var bar = Pad(null, 2, Tint(fg, .14));
                bar.Width = 344;
                bar.Height = 5;
                Place(g, bar, 54, 137);
                var val = Pad(null, 2, accent);
                val.Height = 5;
                Place(g, val, 54, 137);
                updates.Add(() => val.Width = 344 * timer.Progress);
                var presets=Row();
                foreach(int n in new[]{5,15,25,45,60})
                {
                    int min=n;
                    if (presets.Children.Count!=0) presets.Children.Add(Gap(8));
                    presets.Children.Add(Btn(MinuteText(min),()=>SetMinutes(min),84,false,32));
                }
                Place(g,presets,0,155);

                var custom=Input(cfg.Minutes.ToString(),74,3);
                input=custom;
                custom.TextAlignment=TextAlignment.Center;
                custom.IsReadOnly=timer.Running;
                custom.GotKeyboardFocus+=(s,e)=>custom.SelectAll();
                custom.ToolTip=Ui.Text("Своё время в минутах");
                System.Windows.Automation.AutomationProperties.SetName(custom,(string)custom.ToolTip);
                Place(g,Label(Ui.English?"Custom time":"Своё время",14,fg,true),11,204);
                Place(g,Pad(custom,12,card),121,196);
                Place(g,Label(Ui.English?"min":"мин",14,muted),204,204);
                var hint=Label(timer.Running?(Ui.English?"Pause to edit":"Для ввода нажми паузу"):Ui.Text("От 1 до 360 минут"),12,muted,false,191);
                hint.TextAlignment=TextAlignment.Right;
                Place(g,hint,250,206);
                Action startOrPause=()=>{
                    if(!timer.Running)
                    {
                        int min;
                        if(!Int32.TryParse(custom.Text,out min)||min<1||min>360)
                        {
                            hint.Foreground=accent;
                            Tell(Ui.Text("От 1 до 360 минут"));
                            custom.Focus();custom.SelectAll();
                            return;
                        }
                        if(min!=cfg.Minutes||min!=timer.Total.TotalMinutes)
                        {
                            cfg.Minutes=min;timer.Set(min*60);Save();
                        }
                    }
                    ToggleTime();
                    if(timer.Running && CanCollapseTimer) CollapsePanel(false);
                };
                custom.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;startOrPause();}};
                var toggle=Btn(timer.Running?Ui.Text("Пауза"):!ClockInProgress?Ui.Text("Запустить"):Ui.Text("Продолжить"),
                    startOrPause,172,true,42);
                custom.TextChanged+=(s,e)=>{
                    hint.Foreground=muted;
                    if(notice==Ui.Text("От 1 до 360 минут")){until=DateTime.MinValue;Footer();}
                    if(!timer.Running)
                    {
                        int value;
                        bool same=Int32.TryParse(custom.Text,out value)&&value==timer.Total.TotalMinutes;
                        string caption=same&&ClockInProgress?Ui.Text("Продолжить"):Ui.Text("Запустить");
                        var captionView=toggle.Content as TextBlock;
                        if(captionView!=null)captionView.Text=caption;
                        toggle.ToolTip=caption;
                        System.Windows.Automation.AutomationProperties.SetName(toggle,caption);
                    }
                };
                Place(g,Row(Btn(Ui.Text("Сброс"),()=>{
                    timer.Set(cfg.Minutes*60);Refresh(true);
                },132,false,42),Gap(8),toggle,Gap(8),Btn(Ui.Text("Свернуть"),HidePanel,132,false,42)),0,243);
            }
            else
            {
                var t = Live(() => Countdown.Clock(stopwatch.Elapsed.TotalSeconds) + "." + stopwatch.Elapsed.Milliseconds / 100, 52, fg, true, 452);
                t.TextAlignment = TextAlignment.Center;
                Place(g, t, 0, 46);
                Place(g, Row(Btn(Ui.Text("Круг"), () =>
                {
                    if (stopwatch.IsRunning)
                    {
                        laps.Insert(0, t.Text);
                        Refresh(true);
                    }
                }, 100), Gap(8), Btn(stopwatch.IsRunning ? Ui.Text("Пауза") : Ui.Text("Старт"), () =>
                {
                    if (stopwatch.IsRunning)
                        stopwatch.Stop();
                    else
                        stopwatch.Start();
                    Refresh(true);
                }, 150, true, 40), Gap(8), Btn(Ui.Text("Сброс"), () =>
                {
                    stopwatch.Reset();
                    laps.Clear();
                    Refresh(true);
                }, 100)), 43, 135);
                var list = Stack();
                for (int i = 0; i < laps.Count; i++)
                    Add(list, Label(Ui.Text("Круг ") + (laps.Count - i) + "      " + laps[i], 15, muted));
                Place(g, Scroll(list, 380, 92), 45, 189);
            }
        }

        void Focus(Grid g)
        {
            bool busy = quietUntil > DateTime.Now;
            Place(g, Icon("\uE708", 32, accent), 1, 6);
            Place(g, Label(Ui.English?"Quiet time":"Тихое время", 25, fg, true), 50, 0);
            Place(g, CopyText(Ui.English?"Silence Pulse and hide messages for a while. Timers and reminders stay visible.":"Выбери, на сколько отключить сообщения и звуки Pulse. Таймер и напоминания останутся видны.",14), 2, 49);
            Place(g, Live(() => quietUntil > DateTime.Now ? Ui.Text("Осталось  ") + Countdown.Clock((quietUntil - DateTime.Now).TotalSeconds) : Ui.Text("Уведомления разрешены"), 21, accent, true), 2, 109);
            var row = Row();
            foreach (int n in new[]
            {
                15,
                25,
                45,
                60
            }

            )
            {
                int min = n;
                row.Children.Add(Btn(n + Ui.Text(" мин"), () =>
                {
                    quietUntil = DateTime.Now.AddMinutes(min);
                    SilenceCues();
                    Refresh(true);
                }, 108, n==25, 38));
                row.Children.Add(Gap(6));
            }

            Place(g, row, 0, 160);
            Place(g, Row(Btn(busy ? Ui.Text("Завершить") : Ui.Text("До вечера"), () =>
            {
                quietUntil = busy ? DateTime.MinValue : DateTime.Today.AddDays(1);
                if(!busy)SilenceCues();
                Refresh(true);
            }, 155), Gap(8), Btn(Ui.Text("Уведомления Windows  ↗"), () => Launch("ms-settings:notifications"), 285)), 0, 219);
        }

        void Summary(Grid g)
        {
            Place(g, Tabs(new[] { Ui.Text("За сегодня"), Ui.Text("Приложения"), Ui.Text("Треки") }), 0, 0);
            var col = Stack();
            if (sub == 0)
            {
                Add(col, Label(DateLabel(), 20, fg, true));
                string[] titles =
                {
                    Ui.Text("Таймеров завершено"),
                    Ui.Text("Фокус"),
                    Ui.Text("Смена трека"),
                    Ui.Text("Запусков скриншотера"),
                    Ui.Text("Идей добавлено")
                };
                string[] vals =
                {
                    cfg.Finished.ToString(),
                    (cfg.Focus / 60) + Ui.Text(" мин"),
                    cfg.Tracks.ToString(),
                    cfg.Shots.ToString(),
                    cfg.Notes.Count(n => n.Stamp.StartsWith(cfg.Day)).ToString()
                };
                for (int i = 0; i < titles.Length; i++)
                {
                    var line = Row(Label(titles[i], 14, muted, false, 330), Label(vals[i], 15, fg, true));
                    Add(col, Pad(line, 12, card, 12, 7), 5);
                }
            }
            else if (sub == 1)
            {
                Add(col, Toggle(Ui.Text("Время в программах"), cfg.Stats, v => cfg.Stats = v));
                Add(col, CopyText(Ui.Text("Считается только активное время с момента включения. Хранятся названия программ за текущий день."), 12, 410));
                foreach (var item in cfg.DayApps.OrderByDescending(x => x.Value))
                    Add(col, Row(Label(item.Key, 14, fg, false, 295), Label(Countdown.Clock(item.Value), 14, accent, true)));
            }
            else
            {
                Add(col, CopyText(Ui.Text("Последние 20 треков остаются в памяти до выхода."), 13, 412));
                foreach (var s in recent)
                    Add(col, Label(s, 14, fg, false, 416));
            }

            Place(g, Scroll(col, 452, 248), 0, 43);
        }

        void Shelf(Grid g)
        {
            Place(g, Tabs(new[] { Ui.Text("Файлы"), Ui.Text("Программы") }), 0, 0);
            var col = Stack();
            if (sub == 0 && files.Count == 0 || sub == 1 && cfg.Programs.Count == 0)
            {
                bool programs = sub == 1;
                var empty = new Grid { Width = 452, Height = 242 };
                var badge = Pad(Icon(programs ? "\uE8A9" : "\uE8B7", 25, accent), 17, Tint(accent, .12));
                badge.Width = badge.Height = 50;
                Place(empty, badge, 201, programs ? 20 : 37);
                string heading = programs ? (Ui.English ? "Quick launch" : "Быстрый запуск") :
                    (Ui.English ? "Drop files here" : "Перетащи файлы сюда");
                string help = programs ? (Ui.English ? "Pin an app to open it here in one click." :
                    "Закрепи программу, чтобы запускать её в один клик.") :
                    (Ui.English ? "Drag them into a chat or editor later. Files stay in place." :
                    "Отсюда их можно перетащить в чат или редактор.");
                var title = Label(heading, 20, fg, true, 432);
                title.TextAlignment = TextAlignment.Center;
                Place(empty, title, 10, programs ? 82 : 99);
                var hint = Label(help, 13, muted, false, 432);
                hint.TextAlignment = TextAlignment.Center;
                Place(empty, hint, 10, programs ? 116 : 133);
                if (programs)
                {
                    var add = Row(Icon("\uE710",17,ink), Gap(7), Label(Ui.Text("Закрепить программу"),13,ink,true));
                    Place(empty, Hit(add, () => Browse(true), 222, 38, accent, Ui.Text("Закрепить программу"),19),115,160);
                }
                Place(g, empty, 0, 45);
                return;
            }
            if (sub == 0)
            {
                Add(col, CopyText(Ui.Text("Перетащи файл на остров. Отсюда его можно перетащить в монтаж или чат. Полка хранит пути до выхода."), 13, 410));
                foreach (var f in files.ToArray())
                {
                    string path = f;
                    var title = Label(Path.GetFileName(f), 14, fg, true, 322);
                    var widget = Pad(Row(Icon("\uE8A5", 18, accent), Gap(10), title), 12, card, 12, 10);
                    widget.Cursor = Cursors.SizeAll;
                    widget.ToolTip = path;
                    widget.MouseMove += (s, e) =>
                    {
                        if (e.LeftButton == MouseButtonState.Pressed && Native.IsLocalPath(path) && (File.Exists(path) || Directory.Exists(path)))
                            DragDrop.DoDragDrop(widget, new DataObject(DataFormats.FileDrop, new string[] { path }), DragDropEffects.Copy);
                    };
                    Add(col, Row(widget, Gap(8), IB("\uE8BB", Ui.Text("Убрать с полки"), () =>
                    {
                        files.Remove(path);
                        Refresh(true);
                    }, 30, 13)));
                }
            }
            else
            {
                Add(col, Btn(Ui.Text("Закрепить программу"), () => Browse(true), 210, true));
                foreach (string f in cfg.Programs.ToArray())
                {
                    var path = f;
                    Add(col, Row(Hit(Label(Path.GetFileNameWithoutExtension(path), 14, fg, true, 336), () => { if (Native.IsPinnedProgram(path) && File.Exists(path)) Launch(path); else Tell(Ui.Text("Нет доступа к файлу")); }, 365, 38, card, path), Gap(10), IB("\uE77A", Ui.Text("Открепить"), () =>
                    {
                        cfg.Programs.Remove(path);
                        Save();
                        Refresh(true);
                    })));
                }
            }

            Place(g, Scroll(col, 452, 241), 0, 45);
        }

        void Browse(bool program)
        {
            bool old = pin;
            pin = true;
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = program ? Ui.Text("Программы|*.exe;*.lnk") : (Ui.English?"Alarm (*.wav)|*.wav":"Сигнал таймера (*.wav)|*.wav")
            };
            if (dlg.ShowDialog(this) == true)
            {
                if (program ? !Native.IsPinnedProgram(dlg.FileName) : !(Native.IsLocalPath(dlg.FileName) && dlg.FileName.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)))
                {
                    Tell(Ui.English ? "Choose a file on a local disk" : "Выбери файл на локальном диске");
                    pin = old;
                    return;
                }
                if (program)
                {
                    if (!cfg.Programs.Contains(dlg.FileName))
                        cfg.Programs.Add(dlg.FileName);
                }
                else
                    cfg.Signal = dlg.FileName;
                Save();
            }

            pin = old;
            Refresh(true);
        }

        bool choosingReminder;
        void Ideas(Grid g)
        {
            var tabs = Tabs(new[] { Ui.Text("Мои идеи"), Ui.Text("Готово"), Ui.Text("Буфер"), Ui.English ? "For chat" : "Для чата" });
            Place(g, tabs, 0, 0);
            var col = Stack();
            if (sub == 3)
            {
                bool only = true, withTask = false;
                string snapshot = "";
                var status = Label("", 12, accent, true, 143);
                var excerpt = CopyText("", 13, 410);
                excerpt.TextWrapping = TextWrapping.Wrap;
                excerpt.TextTrimming = TextTrimming.None;
                excerpt.Foreground = fg;
                var viewer = Scroll(excerpt, 425, 109);
                Action paint = null;
                var change = Btn("", () => { only = !only; paint(); }, 166);
                var taskBtn = Btn("", () => { withTask = !withTask; paint(); }, 132);
                var warning = Label("", 11, muted, false, 448);
                paint = () =>
                {
                    // Copy exactly the version on screen even if another note arrives later.
                    snapshot = cfg.Pack(only, withTask);
                    status.Text = only ? Ui.Text("Только ссылки") : Ui.Text("Ссылки и заметки");
                    excerpt.Text = snapshot.Length == 0 ? Ui.Text("Подборка пуста") : snapshot;
                    viewer.ScrollToTop();
                    change.Content = Label(only ? Ui.Text("Включить заметки") : Ui.Text("Только ссылки"), 13, fg, true);
                    string taskText = withTask ? (Ui.English ? "✓ Task added" : "✓ С задачей") : (Ui.English ? "+ Add task" : "+ Задача ИИ");
                    taskBtn.Content = Label(taskText, 12, withTask ? ink : fg, true);
                    taskBtn.Background = withTask ? accent : card;
                    System.Windows.Automation.AutomationProperties.SetName(taskBtn, taskText);
                    System.Windows.Automation.AutomationProperties.SetName(change, only ? Ui.Text("Включить заметки") : Ui.Text("Только ссылки"));
                    warning.Text = only
                        ? (Ui.English ? "URL parameters removed. Check addresses before sharing." : "Параметры адресов убраны. Проверь ссылки перед отправкой.")
                        : (Ui.English ? "Includes notes. Review private details and embedded instructions." : "Включён текст заметок. Проверь личные данные и чужие команды.");
                    warning.Foreground = only ? muted : accent;
                };
                paint();
                Place(g, Row(status, change, Gap(8), taskBtn), 0, 40);
                Place(g, Pad(viewer, 12, card, 11, 8), 0, 80);
                Place(g, warning, 2, 208);
                Place(g, Row(Btn(Ui.Text("Скопировать подборку"), () =>
                {
                    if (snapshot.Length > 0) Copy(snapshot);
                    else Tell(Ui.Text("Подборка пуста"));
                }, 448, true)), 0, 231);
                Place(g, Label(Ui.English ? "Copy the preview above, then paste it into your chat manually." : "Копируется текст выше. Вставка и отправка в чат вручную.", 11, muted), 2, 270);
                return;
            }

            if (sub == 2)
            {
                Add(col, Toggle(Ui.Text("Запоминать скопированный текст"), cfg.MonitorClipboard, v =>
                {
                    cfg.MonitorClipboard = v;
                    clips.Clear();
                    clipTick = Native.GetClipboardSequenceNumber();
                }));
                Add(col, CopyText(Ui.Text("До 20 фрагментов в оперативной памяти. Не включай, если копируешь секреты. Отключение очищает список."), 12, 415));
                foreach (var entry in clips)
                {
                    var val = entry;
                    Add(col, Row(Hit(Label(val.Replace('\r', ' ').Replace('\n', ' '), 13, fg, false, 325), () => Copy(val), 350, 35, card, Ui.Text("Копировать")), Gap(4), IB("\uE710", Ui.Text("Сохранить в идеи"), () => AddIdea(val, 0, false))));
                }

                Place(g, Scroll(col, 452, 247), 0, 44);
                return;
            }

            if (sub == 0)
            {
                var note = Input(pendingNote, 308, 16000);
                note.ToolTip = Ui.Text("Мысль или ссылка   /   Enter сохранить");
                System.Windows.Automation.AutomationProperties.SetName(note,Ui.English?"Note or link":"Мысль или ссылка");
                if (!check && !studio)
                {
                    note.Loaded += (o,e) => {
                        if (open && page==5 && sub==0 && drawer==Drawer.Closed && IsActive && !guard)
                        {
                            note.Focus();
                            note.CaretIndex=note.Text.Length;
                            typing=note.Text.Length>0;
                        }
                    };
                }
                var ghost = Label(Ui.Text("Вставь ссылку или запиши мысль"), 13, muted, false, 295);
                ghost.IsHitTestVisible = false;
                ghost.Margin = new Thickness(10, 0, 0, 0);
                var field = new Grid();
                field.Children.Add(ghost);
                field.Children.Add(note);
                ghost.Visibility = note.Text == "" ? Visibility.Visible : Visibility.Hidden;
                note.TextChanged += (s, e) =>
                {
                    pendingNote = note.Text;
                    if (note.IsKeyboardFocused) typing = note.Text.Length > 0;
                    ghost.Visibility = note.Text == "" ? Visibility.Visible : Visibility.Hidden;
                };
                Action store = () => AddIdea(note.Text, delayMinutes, false);
                note.KeyDown += (s, e) =>
                {
                    if (e.Key == Key.Enter)
                    {
                        e.Handled = true;
                        store();
                    }
                };
                Place(g, Row(Pad(field, 12, card), Gap(6), IB("\uE77F", Ui.Text("Вставить из буфера"), () =>
                {
                    var val = ClipboardText();
                    if (val != "")
                        note.Text = val;
                }), Gap(6), Btn(Ui.Text("Добавить"), store, 96, true, 36)), 0, 43);
                if (!choosingReminder)
                {
                    string text=delayMinutes>0 ? (Ui.English?"Remind in ":"Напомнить через ")+MinuteText(delayMinutes) :
                        (Ui.English?"Add a reminder":"Добавить напоминание");
                    var content=Row(Icon("\uEA8F",15,delayMinutes>0?accent:muted),Gap(7),Label(text,12.5,delayMinutes>0?accent:fg,true),Gap(7),Icon("\uE70D",13,muted));
                    Place(g,Hit(content,()=>{choosingReminder=true;Refresh(true);},286,31,card,text,12),0,87);
                    Place(g,Btn(Ui.Text("Экспорт"),Export,158,false,31),294,87);
                }
                else
                {
                    int[] delays={0,15,30,60,180};
                    for(int i=0;i<delays.Length;i++)
                    {
                        int minutes=delays[i];
                        string label=minutes==0?(Ui.English?"No reminder":"Не напоминать") :
                            minutes<60?MinuteText(minutes):minutes/60+(Ui.English?" h":" ч");
                        Place(g,Btn(label,()=>{
                            delayMinutes=minutes;
                            choosingReminder=false;
                            Refresh(true);
                        },i==0?132:74,minutes==delayMinutes,31),i==0?0:138+(i-1)*80,87);
                    }
                }
            }

            var notes = cfg.Notes.Where(x => x.Done == (sub == 1)).ToList();
            if (notes.Count == 0)
            {
                Add(col, Label(sub == 0 ? (Ui.English ? "Save your first idea" : "Сохрани первую идею") : Ui.Text("Пока здесь пусто"), 18, fg, true));
                Add(col, CopyText(sub == 0 ? (Ui.English ? "Type a note or paste a link above and press Enter. To copy a selection into chat, open For chat." : "Вставь ссылку или напиши мысль в поле выше и нажми Enter. Подборку для отправки можно собрать во вкладке «Для чата».") : Ui.Text("Нажми на кружок слева от идеи, чтобы отметить её готовой."), 13, 390));
            }

            foreach (var n in notes)
            {
                var item = n;
                string id = Options.ShortId(n.Link);
                string text = n.Text.Trim().Replace("\n", " ").Replace("\r", " ");
                if (n.Link != "" && text.Length > n.Link.Length)
                    text = text.Replace(n.Link, "").Trim();
                if (id != "" && text == n.Link)
                    text = "YouTube Shorts  /  " + id;
                var status = IB(n.Done ? "\uE73E" : "\uEA3A", n.Done ? Ui.Text("Вернуть") : Ui.Text("Готово"), () =>
                {
                    item.Done = !item.Done;
                    Save();
                    Refresh(true);
                }, 30, 16, n.Done);
                double textWidth=(notes.Count>(sub==0?3:4)?312:332)+(n.Link==""?30:0);
                DateTime created;
                string stamp=DateTime.TryParseExact(n.Stamp,"yyyy-MM-dd HH:mm",System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,out created)?created.ToString(Ui.English?"MMM d, HH:mm":"dd.MM в HH:mm"):n.Stamp;
                var txt = Stack(Label(text, 14, fg, true, textWidth), Label((n.Due > 0 && !n.Done ? Ui.Text("Напомнить ") + new DateTime(n.Due, DateTimeKind.Utc).ToLocalTime().ToString(Ui.Text("dd.MM в HH:mm")) + "   ·   " : "") + (n.Link == "" ? Ui.Text("Заметка") : new Uri(n.Link).Host) + "   /   " + stamp, 11, muted, false, textWidth));
                var line = Row(status, Gap(5), Hit(txt, () => EditIdea(item), textWidth, 42, null, n.Text.Substring(0, Math.Min(420, n.Text.Length))), Gap(5), IB("\uE8C8", Ui.Text("Скопировать"), () => Copy(item.Text), 30, 14));
                if (n.Link != "")
                    line.Children.Add(IB("\uE8A7", Ui.Text("Открыть источник"), () => Launch(Options.WebUrl(item.Link)), 30, 14));
                Add(col, Pad(line, 13, card, 10, 3), 5);
            }

            Place(g, Scroll(col, 452, sub == 0 ? 163 : 240), 0, sub == 0 ? 126 : 44);
        }

        void EditIdea(Note item)
        {
            var text = Input(item.Text, 428, 16000);
            text.AcceptsReturn = true;
            text.Height = 175;
            text.VerticalContentAlignment = VerticalAlignment.Top;
            text.TextWrapping = TextWrapping.Wrap;
            text.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            var container = Stack(Label(Ui.Text("Изменить идею"), 18, fg, true), Pad(text, 15, card, 0, 6), Row(Btn(Ui.Text("Назад"), () => Refresh(true), 116), Gap(8), Btn(Ui.Text("Сохранить"), () =>
            {
                if (String.IsNullOrWhiteSpace(text.Text))
                {
                    Tell(Ui.Text("Введи текст"));
                    return;
                }

                item.Text = text.Text.Trim();
                item.Link = Options.WebUrl(item.Text);
                Save();
                Refresh(true);
            }, 150, true)));
            container.Children[1].SetValue(FrameworkElement.MarginProperty, new Thickness(0, 12, 0, 12));
            var host = (Grid)pane.Children[1];
            host.Children.Clear();
            Place(host, container, 0, 0);
            if (!check)
                text.Focus();
            text.CaretIndex = text.Text.Length;
        }

        FrameworkElement Toggle(string text, bool value, Action<bool> apply)
        {
            var knob = Pad(value?Icon("\uE73E",10,accent):null,9,value?ink:muted);
            knob.Width = knob.Height = 14;
            knob.HorizontalAlignment = value ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            var pill = Pad(knob, 12, value ? accent : hot, 4, 0);
            pill.Height = 22;
            pill.Width = 40;
            var row = Row(Label(text, 13, fg, true, 356), pill);
            return Hit(row, () =>
            {
                apply(!value);
                Save();
                Refresh(true);
            }, 424, 38, card, text, 12);
        }

        FrameworkElement Choice(string name, string value, Action back, Action next)
        {
            return Pad(Row(Label(name, 13, fg, true, 192), IB("\uE76B", Ui.Text("Назад"), back, 28, 12), Gap(5), Centered(value, 12, fg, 134), Gap(5), IB("\uE76C", Ui.Text("Дальше"), next, 28, 12)), 12, card, 14, 4);
        }

        TextBlock Centered(string s, double size, Brush br, double w)
        {
            var t = Label(s, size, br, true, w);
            t.TextAlignment = TextAlignment.Center;
            return t;
        }

        void StylePage(Grid g)
        {
            Place(g, Tabs(new[] { Ui.Text("Темы"), Ui.Text("Палитра"), Ui.Text("Вид"), Ui.English?"Place":"Место", Ui.Text("Панель"), Ui.English?"Size":"Размер" }), 0, 0);
            var p = Stack();
            if (sub == 0)
            {
                var grid = new WrapPanel
                {
                    Width = 432
                };
                for (int i = 0; i < styles.Length; i++)
                {
                    int idx = i;
                    var sw = B(i == styles.Length - 1 ? cfg.Custom : "#" + swatches[i]);
                    var bg = B(i == styles.Length - 1 ? cfg.Back : "#" + backgrounds[i]);
                    var spot = Pad(null, 5, sw);
                    spot.Width = spot.Height = 9;
                    var sample = Pad(Row(spot, Gap(7), Label(Ui.Text(styles[idx]), 13, Contrast(bg), true, 94)), 12, bg, 9, 10);
                    sample.Width = 136;
                    sample.Height = 44;
                    sample.BorderBrush = cfg.Theme == styles[idx] ? accent : outline;
                    sample.BorderThickness = new Thickness(cfg.Theme == styles[idx] ? 2 : 1);
                    var button = Hit(sample, () =>
                    {
                        cfg.Theme = styles[idx];
                        Apply();
                        Save();
                        Refresh(true);
                    }, 136, 44, null, Ui.Text(styles[idx]));
                    button.Margin = new Thickness(0, 0, 7, 7);
                    grid.Children.Add(button);
                }

                Add(p, grid);
            }
            else if (sub == 1)
            {
                ColorsPanel(p);
            }
            else if (sub == 2)
            {
                Action update = () =>
                {
                    Save();
                    Apply();
                    Refresh(true);
                };
                string[] families =
                {
                    "Segoe UI",
                    "Segoe UI Variable",
                    "Montserrat",
                    "Calibri",
                    "Arial",
                    "Consolas",
                    "Georgia",
                    "Verdana"
                };
                Action<int> ff = d =>
                {
                    cfg.Font = families[(Array.IndexOf(families, cfg.Font) + d + families.Length) % families.Length];
                    update();
                };
                Add(p, Choice(Ui.Text("Шрифт"), cfg.Font, () => ff(-1), () => ff(1)));
                Add(p, Choice(Ui.Text("Масштаб"), cfg.Size + "%", () =>
                {
                    cfg.Size = Math.Max(70, cfg.Size - 5);
                    update();
                }, () =>
                {
                    cfg.Size = Math.Min(160, cfg.Size + 5);
                    update();
                }));
                Add(p, Choice(Ui.Text("Скругление"), cfg.Corner.ToString(), () =>
                {
                    cfg.Corner = Math.Max(5, cfg.Corner - 3);
                    update();
                }, () =>
                {
                    cfg.Corner = Math.Min(40, cfg.Corner + 3);
                    update();
                }));
                Add(p, Choice(Ui.Text("Плотность фона"), cfg.Opacity + "%", () =>
                {
                    cfg.Opacity = Math.Max(72, cfg.Opacity - 4);
                    update();
                }, () =>
                {
                    cfg.Opacity = Math.Min(100, cfg.Opacity + 4);
                    update();
                }));
                Add(p, Toggle(Ui.Text("Показывать секунды"), cfg.ShowSec, v => cfg.ShowSec = v));
                Add(p, Toggle(Ui.Text("24-часовой формат"), cfg.Clock24, v => cfg.Clock24 = v));
                Add(p, Toggle(Ui.Text("Показывать обложки"), cfg.ShowArt, v => cfg.ShowArt = v));
                Add(p, Toggle(Ui.Text("Треки на свёрнутом острове"), cfg.ShowMusic, v => cfg.ShowMusic = v));
                Add(p, Toggle(Ui.Text("Таймер на свёрнутом острове"), cfg.ShowTimer, v => cfg.ShowTimer = v));
                Add(p, Toggle(Ui.Text("Загрузка системы на главной"), cfg.ShowStats, v => cfg.ShowStats = v));
                Add(p, Toggle(Ui.Text("Обводка"), cfg.Stroke, v => cfg.Stroke = v));
                Add(p, Toggle(Ui.Text("Тень"), cfg.Shadow, v => cfg.Shadow = v));
            }
            else if (sub == 5){SizingPanel(g);return;}
            else if (sub == 3)
                PositionPanel(p);
            else
                BlocksPanel(p);
            Place(g, Scroll(p, 452, 246), 0, 45);
        }

        void Settings(Grid g)
        {
            Place(g, Tabs(new[] { Ui.Text("Клавиши"), Ui.Text("Остров"), Ui.Text("Сеть"), Ui.Text("О проекте"), Ui.English?"Sounds":"Звуки" }), 0, 0);
            if(sub==4){SoundSettings(g);return;}
            var p = Stack();
            if (sub == 0)
            {
                Add(p, CopyText(bindId >= 0 ? Ui.Text("Нажми Ctrl или Alt и клавишу. Esc для отмены.") : keyErrors.Count > 0 ? Ui.Text("Рыжим отмечены занятые сочетания. Нажми, чтобы заменить.") : keyInfo != "" ? keyInfo : Ui.Text("Нажми сочетание и задай своё. Backspace убирает привязку."), 12, 415));
                Add(p, Row(Btn("Ctrl+Alt+Space", () => SelectKeys("Ctrl+Alt+Space"), 146, actualKey == "Ctrl+Alt+Space", 28), Gap(5), Btn("Ctrl+Alt+I", () => SelectKeys("Ctrl+Alt+I"), 115, actualKey == "Ctrl+Alt+I", 28), Gap(5), Btn("Alt+Shift+Space", () => SelectKeys("Alt+Shift+Space"), 152, actualKey == "Alt+Shift+Space", 28)));
                for (int i = 0; i < Options.Names.Length; i++)
                {
                    int j = i;
                    var s = Options.Names[i];
                    string key = cfg.Keys[s];
                    var widget = Btn(bindId == i ? Ui.Text("Нажми клавиши") : key == "" ? "—" : key, () =>
                    {
                        bindId = j;
                        Unregister();
                        Refresh(true);
                        Activate();
                        Keyboard.Focus(this);
                    }, 164, bindId == i, 30);
                    string actionName = s=="Пресеты" ? NavLabel(11) :
                        s=="Следующий пресет" ? (Ui.English ? "Next mode" : "Следующий режим") : Ui.Text(s);
                    Add(p, Row(Label(actionName, 13, keyErrors.Contains(s) ? accent : fg, false, 254), widget), 5);
                }

                Add(p, Btn(Ui.Text("Вернуть стандартные"), () =>
                {
                    bindId = -1;
                    cfg.Keys.Clear();
                    cfg.Normalize();
                    Register();
                    Save();
                    Refresh(true);
                }, 207));
            }
            else if (sub == 1)
            {
                Add(p, Row(Btn("Русский", () => SelectLanguage(false), 208, !cfg.English), Gap(8), Btn("English", () => SelectLanguage(true), 208, cfg.English)));
                Add(p,Row(Btn(Ui.Text("Видимость и анимация"),()=>ShowPage(11,true,1),208),Gap(8),
                    Btn(Ui.Text("События и устройства"),()=>ShowPage(11,true,2),208)));
                Add(p, Toggle(Ui.Text("Запускать вместе с Windows"), !studio && AutoStart(), Startup));
                Add(p, Toggle(Ui.Text("Всегда поверх окон"), cfg.AlwaysTop, v =>
                {
                    cfg.AlwaysTop = v;
                    Topmost = v && !check;
                }));
                Add(p, Toggle(Ui.Text("Открывать при наведении"), cfg.Hover, v => cfg.Hover = v));
                Add(p, Toggle(Ui.Text("Прятать при полном экране"), cfg.AutoHide, v => cfg.AutoHide = v));
                Add(p, Toggle(Ui.Text("Оповещения Telegram и Discord"), cfg.Notifications, v =>
                {
                    cfg.Notifications = v;
                    feed = v ? new Feed() : null;
                }));
                Add(p, CopyText(Ui.Text("Только новые системные уведомления Windows. Сообщения не записываются. Отображаются поверх окон."), 12, 410));
                if (cfg.Notifications)
                    Add(p, Live(() => feed == null ? Ui.Text("Проверяю доступ") : feed.State, 12, accent, false, 405));
                if (cfg.Notifications)
                    Add(p, Btn(Ui.English ? "Request Windows permission" : "Запросить доступ у Windows", AskNotifications, 251, true));
                Add(p, Btn(Ui.Text("Доступ к уведомлениям  ↗"), () => Launch("ms-settings:privacy-notifications"), 238));
            }
            else if (sub == 2)
            {
                var city = Input(cfg.City, 240, 64);
                Add(p, Toggle(Ui.Text("Погода на главной · Open-Meteo"), cfg.Weather, v =>
                {
                    cfg.Weather = v;
                    if (v)
                        RefreshWeather();
                }));
                Add(p, Row(Pad(city, 10, card), Gap(8), Btn(Ui.Text("Сменить город"), () =>
                {
                    if (city.Text.Trim() == "")
                        return;
                    cfg.City = city.Text.Trim();
                    cfg.Weather = true;
                    Save();
                    RefreshWeather();
                    Refresh(true);
                }, 174)));
                Add(p, CopyText(Ui.Text("В Open-Meteo передаётся только название города. Данные погоды © Open-Meteo, CC BY 4.0."), 12, 410));
                Add(p, Toggle(Ui.Text("Перевод по горячей клавише"), cfg.DirectTranslation, v => cfg.DirectTranslation = v));
                Add(p, CopyText(Ui.Text("Если включить, при нажатии горячей клавиши выделенный текст сразу отправится в Google Translate."), 12, 410));
                Add(p, Toggle(Ui.Text("Пинг в игровой строке"), cfg.NetPing, v =>
                {
                    cfg.NetPing = v;
                    Native.Ping = -1;
                }));
                var host = Input(cfg.PingHost, 232, 90);
                Add(p, Row(Pad(host, 10, card), Gap(10), Btn(Ui.Text("Сохранить адрес"), () =>
                {
                    if (Uri.CheckHostName(host.Text.Trim()) == UriHostNameType.Unknown)
                    {
                        Tell(Ui.Text("Введи адрес сервера"));
                        return;
                    }

                    cfg.PingHost = host.Text.Trim();
                    Save();
                    Tell(Ui.Text("Адрес сохранён"));
                }, 180)));
                Add(p, CopyText(Ui.Text("Измеряется отклик адреса выше. Для пинга игры укажи её сервер. Нужна поддержка ICMP."), 12, 408));
                Add(p, Choice(Ui.Text("Перерыв в игре"), cfg.PauseMinutes == 0 ? Ui.Text("Выключен") : cfg.PauseMinutes + Ui.Text(" мин"), () =>
                {
                    cfg.PauseMinutes = Math.Max(0, cfg.PauseMinutes - 15);
                    Save();
                    Refresh(true);
                }, () =>
                {
                    cfg.PauseMinutes = Math.Min(180, cfg.PauseMinutes + 15);
                    Save();
                    Refresh(true);
                }));
            }
            else
            {
                Add(p,Row(Label("Pulse for Windows",23,fg,true),Gap(10),Label("3.1.1",13,accent,true)));
                Add(p, CopyText(Ui.English ? "A free desktop widget. No account is needed." : "Бесплатный виджет для Windows. Аккаунт не нужен.", 14, 410));
                Add(p, CopyText(Ui.English ? "Your ideas and settings are stored in your Windows profile. Do not share the data folder." : "Идеи и настройки хранятся в твоём профиле Windows. Не публикуй папку данных.", 13, 410));
                Add(p, CopyText(Ui.Text("Левая кнопка открывает, правая сворачивает, колесо над часами меняет громкость. Перетащи ссылку в остров или нажми Ctrl + Alt + D."), 13, 406));
                Add(p, Row(Btn(Ui.Text("Папка данных"), () =>
                {
                    if (!studio)
                    {
                        Directory.CreateDirectory(Storage);
                        Launch(Storage);
                    }
                }, 182)));
                Add(p, Btn(Ui.Text("Закрыть остров"), () => Close(), 182, true));
            }

            var scroll = Scroll(p, 452, 246);
            if (bindId >= 5)
                scroll.Loaded += (s, e) => scroll.ScrollToVerticalOffset(Math.Max(0, bindId * 35 - 38));
            Place(g, scroll, 0, 45);
        }

        Action<string> directTranslate;
        void Translate(Grid g)
        {
            string original = storedSelection;
            Place(g, Row(IB("\uE72B", Ui.Text("Назад"), () => ShowPage(0, true)), Gap(8), Label(Ui.Text("Перевод"), 22, fg, true), Gap(12), Label("Google Translate", 13, muted)), 0, 0);
            var box = Input(original, 450, 500);
            box.TextWrapping = TextWrapping.Wrap;
            box.AcceptsReturn = true;
            box.Height = 72;
            box.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            Place(g, Pad(box, 12, card), 0, 47);
            var result = CopyText(Ui.Text("Текст отправится в Google только после нажатия кнопки языка."), 13, 410);
            var sc = Scroll(result, 440, 68);
            Place(g, sc, 3, 179);
            var copy = Btn(Ui.Text("Копировать перевод"), () => Copy(result.Text), 212);
            copy.Visibility = Visibility.Hidden;
            Place(g, copy, 0, 252);
            Action<string> translate = async lang =>
            {
                if (box.Text.Trim() == "")
                {
                    Tell(Ui.Text("Выдели фразу в редакторе или вставь её сюда"));
                    return;
                }

                if (Encoding.UTF8.GetByteCount(box.Text) > 500)
                {
                    Tell(Ui.Text("Сократи фразу до 500 байт"));
                    return;
                }

                result.Text = Ui.Text("Перевожу…");
                copy.Visibility = Visibility.Hidden;
                try
                {
                    var s = await Services.Translate(box.Text, lang);
                    result.Text = s;
                    result.Foreground = fg;
                    copy.Visibility = Visibility.Visible;
                }
                catch
                {
                    result.Text = Ui.Text("Сервис перевода недоступен. Проверь подключение.");
                }
            };
            directTranslate = translate;
            Place(g, Row(Btn(Ui.Text("На русский"), () => translate("auto|ru"), 134, true), Gap(6), Btn(Ui.Text("На английский"), () => translate("auto|en"), 154), Gap(6), Btn(Ui.Text("Из буфера"), () => box.Text = ClipboardText(), 148)), 0, 130);
            if (!check)
                box.Loaded += (s, e) =>
                {
                    box.Focus();
                    box.CaretIndex = box.Text.Length;
                };
        }

        void Calculate(Grid g)
        {
            Place(g, Row(IB("\uE72B", Ui.Text("Назад"), () => ShowPage(0, true)), Gap(8), Label(Ui.Text("Калькулятор"), 22, fg, true)), 0, 0);
            var box = Input("", 450, 150);
            box.FontSize = 22;
            box.Height = 54;
            Place(g, Pad(box, 12, card), 0, 55);
            var result = Label(Ui.Text("200 + 15%   или   100 USD в RUB"), 18, muted, true, 445);
            Place(g, result, 2, 127);
            Action run = async () =>
            {
                try
                {
                    string s = box.Text.Trim();
                    if (s == "")
                        return;
                    if (Regex.IsMatch(s, @"[a-zA-Zа-яА-Я€$₽]"))
                    {
                        result.Text = Ui.Text("Получаю курсы…");
                        result.Text = await Services.ConvertCurrency(s);
                    }
                    else
                        result.Text = new MathInput().Run(s).ToString("G18", RU);
                    result.Foreground = accent;
                }
                catch
                {
                    result.Text = Ui.Text("Проверь выражение или доступ к курсам");
                    result.Foreground = fg;
                }
            };
            box.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                    run();
            };
            Place(g, Row(Btn(Ui.Text("Посчитать"), run, 174, true, 40), Gap(8), Btn(Ui.Text("Копировать"), () => Copy(result.Text), 143), Gap(8), Btn(Ui.Text("Сброс"), () =>
            {
                box.Clear();
                result.Text = "";
                box.Focus();
            }, 115)), 0, 185);
            Place(g, CopyText(Ui.Text("Для валют загружается таблица cbr-xml-daily.ru. Само выражение остаётся на компьютере."), 12, 421), 4, 242);
            if (!check)
                box.Loaded += (s, e) => box.Focus();
        }
    }
}
