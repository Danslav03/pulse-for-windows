using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Collections.Generic;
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
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using WF = System.Windows.Forms;
using Color = System.Windows.Media.Color;
using Panel = System.Windows.Controls.Panel;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
[assembly: AssemblyTitle("Pulse for Windows")]
[assembly: AssemblyProduct("Pulse for Windows")]
[assembly: AssemblyVersion("3.1.1.0")]
namespace PulseDesktop
{
    public partial class Island : Window
    {
        const int W = 494, H = 392;
        static readonly CultureInfo RU = CultureInfo.GetCultureInfo("ru-RU");
        readonly bool studio, check;
        bool checkStarted;
        readonly string report;
        readonly Vault vault;
        readonly Options cfg;
        readonly Countdown timer = new Countdown();
        readonly Stopwatch stopwatch = new Stopwatch();
        readonly Player player = new Player();
        readonly List<string> clips = new List<string>(), files = new List<string>(), recent = new List<string>(), laps = new List<string>(), keyErrors = new List<string>();
        Track track = new Track();
        Feed feed;
        Border shell;
        Grid stage;
        FrameworkElement body;
        StackPanel mini;
        Grid pane;
        TextBlock foot;
        Brush fg, muted, dim, accent, paper, card, hot, ink, outline;
        bool light, open, pin, conceal, dragging, closed, typing, networkBusy, mediaBusy, notifyBusy, blockHover, hasPopup;
        Point anchor;
        double startLeft, startTop, zoom = 1;
        int page, sub, delayMinutes, tickN, bindId = -1, studioStep;
        string keyInfo = "";
        string notice = "", storedSelection = "", pendingNote = "";
        DateTime until, quietUntil, gameStart = DateTime.Now, lastBreak = DateTime.Now, weatherAt, autoClose, statsSave = DateTime.Now, mouseLeft = DateTime.MaxValue, lastPoll = DateTime.MinValue;
        Notice popup;
        WF.NotifyIcon tray;
        System.Drawing.Icon appIcon;
        IntPtr handle;
        uint clipTick;
        readonly List<int> regs = new List<int>();
        readonly DispatcherTimer pulse = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(200)
        };
        readonly DispatcherTimer hover = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(240)
        };
        readonly List<Action> updates = new List<Action>();
        readonly List<Action> miniUpdates = new List<Action>();
        static readonly string[] pages =
        {
            "Главная",
            "Время",
            "Фокус",
            "Сводка",
            "Полка",
            "Идеи",
            "Игра",
            "Стиль",
            "Клавиши",
            "Перевод",
            "Счёт",
            "Режимы",
            "Плеер"
        };
        static readonly string[] symbols =
        {
            "\uE80F",
            "\uE916",
            "\uE708",
            "\uE9D2",
            "\uE8B7",
            "\uE70B",
            "\uE7FC",
            "\uE790",
            "\uE713",
            "\uE8C1",
            "\uE8EF",
            "\uE8A9",
            "\uE8D6"
        };
        public static string Storage
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PulseForWindows");
            }
        }

        [STAThread]
        public static void Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture = RU;
            Thread.CurrentThread.CurrentUICulture = RU;
            System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;
            bool qa = args.Contains("--check"), studioMode = args.Contains("--studio");
            if (qa && (args.Length != 2 || !Regex.IsMatch(args[1], @"\Aqa-[a-fA-F0-9]{32}\z")))
            {
                Environment.ExitCode = 3;
                return;
            }

            string dir = qa ? Path.GetFullPath(args.Last()) : null;
            if (qa)
            {
                if (!Native.IsLocalPath(dir) || Directory.Exists(dir) || File.Exists(dir))
                {
                    Environment.ExitCode = 3;
                    return;
                }

                Directory.CreateDirectory(dir);
            }

            int requested = qa ? -1 : args.Contains("--settings") ? 8 : args.Contains("--open") ? 0 : -1;
            bool first;
            using (var gate = new Mutex(true, @"Local\PulseForWindows_" + (qa ? "QA" + Process.GetCurrentProcess().Id : studioMode ? "Studio" : "User"), out first))
            {
                if (!first)
                {
                    ShowExisting(studioMode, requested);
                    return;
                }

                try
                {
                    var app = new Application
                    {
                        ShutdownMode = ShutdownMode.OnMainWindowClose
                    };
                    app.DispatcherUnhandledException += (o, e) =>
                    {
                        ReportError(e.Exception, dir);
                        e.Handled = true;
                        if (qa)
                            app.Shutdown(2);
                        else if (app.MainWindow is Island)
                            ((Island)app.MainWindow).Tell(Ui.Text("Действие недоступно · попробуй ещё раз"));
                    };
                    app.Run(new Island(studioMode || qa, dir, requested));
                }
                catch (Exception e)
                {
                    ReportError(e, dir);
                    Environment.ExitCode = 1;
                }
            }
        }

        static void ReportError(Exception e, string dir)
        {
            try
            {
                Directory.CreateDirectory(dir ?? Storage);
                File.AppendAllText(Path.Combine(dir ?? Storage, "errors.log"), DateTime.Now + " " + (dir == null ? e.GetType().Name + "\n" + e.StackTrace : e.ToString()) + "\n");
            }
            catch
            {
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")]
        static extern bool PostMessage(IntPtr h, int id, IntPtr wp, IntPtr lp);
        static void ShowExisting(bool mode, int requested)
        {
            // The first instance can still be building its window when a second request arrives.
            for (int attempt = 0; attempt < 30; attempt++)
            {
                var h = FindWindow(null, mode ? "Pulse for Windows · Демо" : "Pulse for Windows");
                if (h != IntPtr.Zero && PostMessage(h, 0x8061, new IntPtr(requested == 8 ? 8 : 0), IntPtr.Zero))
                    return;
                Thread.Sleep(60);
            }
            Environment.ExitCode = 4;
        }

        Island(bool demo, string folder, int requested)
        {
            studio = demo;
            check = folder != null;
            report = folder;
            vault = new Vault(folder ?? Storage, studio);
            cfg = vault.Load();
            Ui.English = cfg.English;
            Title = studio ? "Pulse for Windows · Демо" : "Pulse for Windows";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Topmost = cfg.AlwaysTop && !check;
            ShowActivated = false;
            UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);
            timer.Set(60 * cfg.Minutes);
            if (studio)
                Seed();
            var root = new Grid();
            Content = root;
            stage = new Grid
            {
                Width = W + 60,
                Height = H + 56
            };
            root.Children.Add(stage);
            shell = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                ClipToBounds = false,
                AllowDrop = true
            };
            stage.Children.Add(shell);
            shell.Child = layers;
            layers.Children.Add(plate);
            layers.Children.Add(pagesHost);
            pagesHost.Clip = plate.Shape;
            shell.Background = Brushes.Transparent;
            shell.BorderThickness = new Thickness(1);
            shell.MouseEnter += (o, e) =>
            {
                mouseLeft = DateTime.MaxValue;
                if (!open && !hasPopup && !blockHover && !guard && cfg.Hover && !dragging && !check)
                {
                    hover.Stop();
                    hover.Start();
                }
            };
            shell.MouseLeave += (o, e) =>
            {
                hover.Stop();
                blockHover = false;
                mouseLeft = DateTime.Now;
            };
            hover.Tick += (o, e) =>
            {
                hover.Stop();
                if (!guard && shell.IsMouseOver && !open && !dragging && !hasPopup && Mouse.LeftButton != MouseButtonState.Pressed)
                    ShowPage(0, false);
            };
            shell.MouseRightButtonUp += (o, e) =>
            {
                if (!open)
                    ShowPage(8, true);
                else
                    HidePanel();
                e.Handled = true;
            };
            shell.PreviewMouseLeftButtonDown += Down;
            shell.PreviewMouseMove += Move;
            shell.PreviewMouseLeftButtonUp += Up;
            shell.PreviewMouseWheel += Wheel;
            shell.DragOver += Drag;
            shell.Drop += DropItem;
            PreviewKeyDown += OnKey;
            SourceInitialized += (o, e) =>
            {
                handle = new WindowInteropHelper(this).Handle;
                // Set before the first Show. ShowInTaskbar alone can still leave an Alt+Tab tile.
                const int GWL_EXSTYLE = -20;
                SetWindowLong(handle, GWL_EXSTYLE, Native.OverlayStyle(GetWindowLong(handle, GWL_EXSTYLE)));
                HwndSource.FromHwnd(handle).AddHook(Messages);
                clipTick = Native.GetClipboardSequenceNumber();
                if (!check)
                {
                    Tray();
                    Register();
                }

                Apply();
                Small(true);
                if (check)
                {
                    Left = -16000;
                    Top = -16000;
                }
            };
            Loaded += (o, e) =>
            {
                if (check)
                {
                    if (!checkStarted)
                    {
                        checkStarted = true;
                        Dispatcher.BeginInvoke(new Action(CheckUI), DispatcherPriority.ApplicationIdle);
                    }

                    return;
                }

                if (pulse.IsEnabled)
                    return;
                if (!studio)
                {
                    Position();
                    WatchGame();
                    VisibilityTick();
                    if (cfg.Greeting != "" && cfg.VisibilityMode == 0)
                        Tell(cfg.Greeting);
                }

                pulse.Tick += Pulse;
                pulse.Start();
                if (!studio)
                {
                    RefreshMedia();
                    if (cfg.Weather)
                        RefreshWeather();
                }

                if (requested >= 0)
                    Dispatcher.BeginInvoke(new Action(() => OpenRequestedPage(requested)),DispatcherPriority.ApplicationIdle);
                if (vault.Issue != "")
                    Tell(vault.Issue);
                else if (!studio && actualKey != cfg.Keys[Options.Names[0]])
                    Tell(actualKey == "" ? Ui.Text("Вызов через значок в трее") : Ui.Text("Пробел занят • вызов ") + actualKey, 5800);
            };
            Closed += (o, e) =>
            {
                closed = true;
                SilenceCues();
                EndMeter();
                CloseAudio();
                pulse.Stop();
                hover.Stop();
                Unregister();
                if (tray != null)
                {
                    tray.Visible = false;
                    tray.Dispose();
                }

                if (appIcon != null)
                    appIcon.Dispose();
                if (!studio)
                    vault.Save(cfg);
            };
            Deactivated += (o, e) =>
            {
                if (!pin && open && !typing && !check)
                    mouseLeft = DateTime.Now;
            };
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += ScreenChanged;
            Closed += (o, e) => Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= ScreenChanged;
        }

        void ScreenChanged(object s, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (!closed)
                    Position();
            }));
        }

        [DllImport("user32.dll")]
        static extern bool DestroyIcon(IntPtr h);
        void Tray()
        {
            var menu = new WF.ContextMenuStrip();
            Action<string, Action> add = (title, a) =>
            {
                var item = menu.Items.Add(Ui.Text(title), null, (s, e) => Dispatcher.BeginInvoke(a));
                item.Tag = title;
            };
            add("Открыть остров", () => ShowPage(0, true));
            add("Режимы", () => { ShowPage(11, true); sub=0; previewMode=-1; Refresh(true); });
            add("Настроить верхнюю панель", () => { ShowPage(0, true); SetDrawer(Drawer.Edit); });
            add("Встроенный плеер", () => ShowPage(12, true));
            add("Игровая защита вручную · вкл / выкл", () =>
            {
                manual = !manual;
                WatchGame();
            });
            add("Записать идею", () => ShowPage(5, true));
            add("Подборка для разбора", () => Command(18));
            add("Таймер", () => ShowPage(1, true));
            add("Настроить", () => ShowPage(8, true));
            var soundMenu=menu.Items.Add(Ui.English?"Sound effects":"Звуковые эффекты",null,(s,e)=>Dispatcher.BeginInvoke(new Action(()=>ShowPage(8,true,4))));
            soundMenu.Tag="Звуковые эффекты";
            if (studio)
                add("Демо · следующая сцена", StudioNext);
            else
                add("Открыть демо отдельно", () =>
                {
                    HidePanel();
                    conceal = true;
                    Hide();
                    try
                    {
                        Process.Start(Assembly.GetExecutingAssembly().Location, "--studio");
                    }
                    catch
                    {
                        ToggleHide();
                        Tell("Не удалось открыть демо");
                    }
                });
            add("Вернуть наверх по центру",ResetIsland);
            add("Размер",()=>{ShowPage(7,true);sub=5;Refresh(true);});
            add("Скрыть / показать", ToggleHide);
            if (!studio)
                add("Папка данных", () =>
                {
                    Directory.CreateDirectory(Storage);
                    Launch(Storage);
                });
            add(studio ? Ui.Text("Выйти из демо") : Ui.Text("Выйти"), () => Close());
            appIcon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            tray = new WF.NotifyIcon
            {
                Visible = true,
                Icon = appIcon,
                Text = Title,
                ContextMenuStrip = menu
            };
            tray.MouseClick += (s, e) =>
            {
                if (e.Button == WF.MouseButtons.Left)
                    Dispatcher.BeginInvoke(new Action(() => ShowPage(0, true)));
            };
        }

        void Down(object sender, MouseButtonEventArgs e)
        {
            if (guard)
                return;
            anchor = PointToScreen(e.GetPosition(this));
            startLeft = Left;
            startTop = Top;
            dragging = false;
            var p = e.GetPosition(shell);
            if ((!open && !hasPopup) || (open && (p.Y > H - 33 || p.Y < 10)))
            {
                hover.Stop();
                if (!cfg.NoDrag)
                    shell.CaptureMouse();
            }
        }

        void Move(object sender, MouseEventArgs e)
        {
            if (!shell.IsMouseCaptured || e.LeftButton != MouseButtonState.Pressed || cfg.NoDrag || guard)
                return;
            var p = PointToScreen(e.GetPosition(this));
            var dist = p - anchor;
            if (!dragging && dist.Length < 6)
                return;
            dragging = true;
            var m = PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
            var delta = m.Transform(dist);
            Left = startLeft + delta.X;
            Top = startTop + delta.Y;
            e.Handled = true;
        }

        void Up(object sender, MouseButtonEventArgs e)
        {
            if (e.Handled || guard)
                return;
            if (!shell.IsMouseCaptured)
            {
                if (!open && !hasPopup && shell.IsMouseOver)
                    ShowPage(0, true);
                return;
            }

            shell.ReleaseMouseCapture();
            e.Handled = true;
            if (dragging)
            {
                dragging = false;
                StopMoving();
            }
            else if (!open && !hasPopup)
                ShowPage(0, true);
        }

        void Wheel(object sender, MouseWheelEventArgs e)
        {
            if (!open && !hasPopup && !studio)
            {
                Volume(e.Delta > 0 ? 3 : -3);
                e.Handled = true;
            }
        }

        void Drag(object sender, DragEventArgs e)
        {
            e.Effects = (e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent(DataFormats.UnicodeText) || e.Data.GetDataPresent("UniformResourceLocatorW")) ? DragDropEffects.Copy : DragDropEffects.None;
            hover.Stop();
            e.Handled = true;
        }

        void DropItem(object sender, DragEventArgs e)
        {
            DropData(e.Data);
            e.Handled = true;
        }

        void DropData(IDataObject data)
        {
            if (data.GetDataPresent(DataFormats.FileDrop))
            {
                var items = data.GetData(DataFormats.FileDrop) as string[];
                if (items == null) return;
                var paths = items.Take(256).Where(Native.IsLocalPath).ToArray();
                if (paths.Length == 0) { Tell(Ui.English ? "Choose local files" : "Выбери файлы на локальном диске"); return; }
                if (open && page == 12 && paths.Any(IsMusic))
                {
                    QueueFiles(paths);
                    return;
                }

                int before=files.Count;
                foreach (string f in paths)
                    if ((File.Exists(f) || Directory.Exists(f)) && !files.Contains(f))
                        files.Insert(0, f);
                if(files.Count>before)PlayCue(Cue.Shelf);
                ShowPage(4, true);
                sub = 0;
                Refresh();
                Tell(Ui.Text("На полке · ") + files.Count);
            }
            else
            {
                string raw = data.GetData(DataFormats.UnicodeText) as string;
                if (String.IsNullOrWhiteSpace(raw))
                {
                    var mem = data.GetData("UniformResourceLocatorW") as MemoryStream;
                    if (mem != null && mem.Length <= 32002)
                        raw = Encoding.Unicode.GetString(mem.ToArray()).TrimEnd('\0');
                }

                AddIdea(raw, 0, true);
            }
        }

        void OpenRequestedPage(int target)
        {
            if (closed || guard || shooting || (target != 0 && target != 8)) return;
            ShowPage(target, true, target == 8 ? 1 : 0);
        }

        void ShowPage(int target, bool focus, int requestedTab = -1)
        {
            if (closed || guard || shooting)
                return;
            conceal = false;
            Wake();
            hover.Stop();
            hasPopup = false;
            popup = null;
            autoClose = DateTime.MaxValue;
            if (bindId >= 0)
            {
                bindId = -1;
                Register();
            }

            drawer = Drawer.Closed;
            previewMode = -1;
            bool fresh = !open;
            if (requestedTab >= 0)
                sub = requestedTab;
            else if (fresh || page != target)
                sub = 0;
            page = target;
            open = true;
            if(fresh)PlayCue(Cue.Open);
            mouseLeft = DateTime.MaxValue;
            if (!focus && !shell.IsMouseOver)
                autoClose = DateTime.Now.AddSeconds(1.6);
            if (focus && !check)
            {
                Activate();
                if (!shell.IsMouseOver)
                    autoClose = DateTime.Now.AddSeconds(12);
            }

            Refresh();
        }

        void Refresh(bool instant = false)
        {
            if (!open)
            {
                Small(instant);
                return;
            }

            double scrollBack = 0;
            if (instant && pane != null && pane.Tag as string == page + "-" + sub)
            {
                var old = (Grid)pane.Children[1];
                var v = old.Children.OfType<ScrollViewer>().FirstOrDefault();
                if (v != null)
                    scrollBack = v.VerticalOffset;
            }

            updates.Clear();
            miniUpdates.Clear();
            typing = false;
            // Keep the frame, navigation, footer and overlay attached while changing pages.
            if (pane == null || body != pane)
            {
                pane = new Grid { Width = W - 2, Height = H - 2 };
                Place(pane, new Grid { Width = 452, Height = 34 }, 20, 12);
                Place(pane, new Grid { Width = W - 42, Height = 292 }, 20, 60);
                PulseFooter();
                Place(pane, new Grid { Width = 452, Height = 292 }, 20, 60);
                headerKey = null;
            }
            else
            {
                var grip = (Border)pane.Children[3];
                grip.Background = Tint(fg, .24);
                grip.Cursor = cfg.NoDrag ? Cursors.Arrow : Cursors.SizeAll;
            }
            var panel = (Grid)pane.Children[1];
            panel.Children.Clear();
            pane.Tag = page + "-" + sub;
            BuildPage(panel);
            if (scrollBack > 0 && bindId < 0)
            {
                var v = panel.Children.OfType<ScrollViewer>().FirstOrDefault();
                if (v != null)
                    v.ScrollToVerticalOffset(scrollBack);
            }

            PaintNavigation();
            Footer();
            Switch(pane, W, H, instant);
            TickPaint();
        }

        void Footer()
        {
            if (foot == null)
                return;
            foot.Foreground = DateTime.Now < until ? accent : muted;
            foot.Text = DateTime.Now < until ? notice : vault.Issue != "" ? vault.Issue : FooterHelp();
        }

        void HidePanel() { CollapsePanel(true); }
        void CollapsePanel(bool signal)
        {
            if (!open && !hasPopup)
                return;
            if(open&&signal&&!shooting)PlayCue(Cue.Close);
            drawer = Drawer.Closed;
            open = false;
            pin = false;
            blockHover = shell.IsMouseOver;
            typing = false;
            if (bindId >= 0)
            {
                bindId = -1;
                Register();
            }

            autoClose = DateTime.MaxValue;
            popup = null;
            hasPopup = false;
            if (summoned)
            {
                summoned = false;
                Position();
            }

            Small();
            restAt = DateTime.Now.AddMilliseconds(cfg.Speed + 70);
        }

        void ToggleHide()
        {
            if (guard)
                return;
            if (conceal)
            {
                conceal = false;
                Wake();
                HidePanel();
                Small(true);
                restAt = DateTime.Now.AddSeconds(3);
                return;
            }

            HidePanel();
            conceal = true;
            Hide();
        }

        void Small(bool instant = false)
        {
            if (open || hasPopup)
                return;
            updates.Clear();
            miniUpdates.Clear();
            if (cfg.Dock && !InHud && cfg.Middle && (cfg.LeftPct == 0 || cfg.LeftPct == 1))
            {
                var rail = Pad(null, 3, accent);
                rail.Height = 54;
                rail.Width = 4;
                rail.Cursor = Cursors.Hand;
                Switch(rail, 10, 75, instant);
                return;
            }

            mini = Row();
            mini.HorizontalAlignment = HorizontalAlignment.Center;
            mini.VerticalAlignment = VerticalAlignment.Center;
            mini.Cursor = Cursors.Hand;
            mini.ToolTip = null;
            BuildMini();
            TickPaint();
            mini.Measure(new Size(1400, 65));
            var dims=CompactSize(cfg,Display().Bounds);
            double h=dims.Height;
            if(cfg.InTaskbar&&Display().Bounds.Bottom>Display().WorkingArea.Bottom)
                h=Math.Min(h,Math.Max(36,(Display().Bounds.Bottom-Display().WorkingArea.Bottom)/(ScaleOf(Display())*zoom)));
            double w = Math.Min(W,Math.Max(dims.Width,Math.Ceiling(mini.DesiredSize.Width)+34));
            if (cfg.Reeds == 3 && !InHud)
                w = Math.Max(185,w);
            var box = new Grid
            {
                Width = w - 2,
                Height = h-2,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            if(mini.DesiredSize.Width>w-22 || mini.DesiredSize.Height>h-3)
                box.Children.Add(new Viewbox{Child=mini,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,MaxWidth=w-22,MaxHeight=h-3});
            else box.Children.Add(mini);
            Switch(box, w, h, instant);
            FinishMini(box, w);
        }

        void TickPaint()
        {
            foreach (var a in (open ? updates : miniUpdates).ToArray())
                a();
            if (open)
                Footer();
        }

        void Tell(string s, int ms = 2600)
        {
            if (closed || guard || shooting)
                return;
            notice = s;
            until = DateTime.Now.AddMilliseconds(ms);
            if (open)
            {
                Footer();
                return;
            }

            if (hasPopup && popup != null && popup.Call)
                return;
            Bubble(new Notice { Head = s }, ms);
        }

        void Bubble(Notice info, int ms)
        {
            if (shooting || closed || conceal || guard || (!open && cfg.VisibilityMode == 2))
                return;
            Wake();
            if (open && info.Source == null)
            {
                Tell(info.Head, ms);
                return;
            }

            if (open && (typing || pin || bindId >= 0 || drawer != Drawer.Closed))
            {
                Tell((info.Source ?? "") + "  ·  " + info.Head, ms);
                return;
            }

            if (open)
                CollapsePanel(false);
            hasPopup = true;
            popup = info;
            until = DateTime.Now.AddMilliseconds(ms);
            hover.Stop();
            miniUpdates.Clear();
            FrameworkElement scene = Notification(info);
            Switch(scene, info.Source == null ? Math.Max(190, Math.Min(460, 63 + info.Head.Length * 8)) : 400, info.Source == null ? 44 : info.Call ? 143 : 99);
        }

        void Save()
        {
            if (!vault.Save(cfg) && open)
                Tell(vault.Issue);
        }

        void Apply()
        {
            var source = HwndSource.FromHwnd(handle);
            if (source != null && source.CompositionTarget != null)
                source.CompositionTarget.RenderMode = cfg.Eco ? RenderMode.SoftwareOnly : RenderMode.Default;
            Palette();
            Position();
        }

        void Launch(string s)
        {
            try
            {
                Native.OpenTarget(s);
            }
            catch
            {
                Tell(Ui.Text("Не удалось открыть"));
            }
        }
    }
}
