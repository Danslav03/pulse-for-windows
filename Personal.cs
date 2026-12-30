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
        static Look BuiltIn(int n)
        {
            var v = new Look();
            switch (n)
            {
                case 1:
                    v.Bottom = v.DateClock = true;
                    v.LeftPct = 1;
                    v.ShowMusic = false;
                    v.Corner = 16;
                    v.Motion = 1;
                    v.Theme = styles[1];
                    break;
                case 2:
                    v.VisibilityMode = 2;
                    v.CallAt = 1;
                    v.Hover = false;
                    v.Theme = styles[4];
                    break;
                case 3:
                    v.VisibilityMode = 1;
                    v.Trigger = 58;
                    v.Motion = 1;
                    v.CallAt = 2;
                    v.Theme = styles[6];
                    break;
                case 4:
                    v.LeftPct = 0;
                    v.Hover = false;
                    v.AutoHide = true;
                    v.AutoHud = false;
                    v.Game = true;
                    v.Theme = styles[9];
                    v.GameStyle = 1;
                    break;
                case 5:
                    v.Bottom = true;
                    v.ShowClock = false;
                    v.Glow = true;
                    v.Wave = 2;
                    v.Theme = styles[7];
                    break;
            }

            return v;
        }

        void UseLook(Look v, bool custom, bool undo = false)
        {
            if (!undo)
            {
                previousMode = new Look();
                cfg.CopyTo(previousMode);
                previousCustom = custom;
            }
            previewMode = -1;
            var keys = cfg.Keys;
            int screen = cfg.Screen;
            // Built-in looks change appearance without replacing personal navigation.
            if (!custom)
            {
                v.Order = cfg.Order.ToList();
                v.Off = cfg.Off.ToList();
                v.PanelAdjusted = true;
                v.HideWindowButtons = cfg.HideWindowButtons;
            }
            v.CopyTo(cfg);
            if (!custom)
            {
                cfg.Keys = keys;
                cfg.Screen = screen;
            }

            cfg.Normalize();
            summoned = false;
            Register();
            Save();
            Apply();
            restAt = DateTime.Now.AddSeconds(1);
            Refresh(true);
            PlayCue(Cue.Mode);
            Tell(undo ? (Ui.English ? "Previous settings restored" : "Прежние настройки возвращены") :
                keyErrors.Count > 0 ? Ui.Text("Есть занятые сочетания • проверь вкладку клавиш") : Ui.Text("Режим включён"));
        }

        void SelectLook(int n)
        {
            UseLook(BuiltIn(n), false);
        }

        void NextLook()
        {
            int next = (CurrentMode() + 1) % 6;
            if (next == 2 && ShortcutText() == "") next = 3;
            SelectLook(next);
        }

        void UpdateLook()
        {
            cfg.Normalize();
            Save();
            Apply();
            Refresh(true);
        }

        FrameworkElement Pick(string name, string[] values, int index, Action<int> change)
        {
            Action<int> set = n =>
            {
                change((index + n + values.Length) % values.Length);
                UpdateLook();
            };
            return Choice(name, values[index], () => set(-1), () => set(1));
        }

        void Presets(Grid g)
        {
            string[] headings = Ui.English ? new[]{"Modes","Opening","Events","My modes"} : new[]{"Режимы","Вызов","События","Мои режимы"};
            Place(g, Tabs(headings, i => { previewMode = -1; sub = i; Refresh(true); }), 0, 0);
            var p = Stack();
            if (sub == 0)
            {
                if (previewMode >= 0) ModeDetail(g,previewMode);
                else ModeList(g);
                return;
            }

            if (sub == 1)
            {
                Add(p, Pick(Ui.English?"Show island":"Когда показывать", Ui.English ?
                    new[]{"Always","Near the edge","By shortcut"} : new[]{"Всегда","У края экрана","По клавишам"}, cfg.VisibilityMode, i => cfg.VisibilityMode = i));
                Add(p, Pick(Ui.English?"Open with shortcut":"Где открыть по клавише", Ui.English ?
                    new[]{"At the island","At cursor","Screen center"} : new[]{"На месте","У курсора","В центре экрана"}, cfg.CallAt, i => cfg.CallAt = i));
                Add(p, CopyText(OpeningHint(), 13, 420), 10);
                Add(p, Btn(Ui.English?"Change shortcut":"Настроить клавиши вызова",()=>ShowPage(8,true), 424,false,32));
                Add(p, Pick(Ui.Text("Анимация"), new[] { Ui.English ? "Quick" : "Быстро", Ui.Text("Плавно"), Ui.Text("Отключена") }, cfg.Motion, i => cfg.Motion = i));
                Add(p, Choice(Ui.Text("Длительность"), cfg.Speed + Ui.Text(" мс"), () =>
                {
                    cfg.Speed -= 40;
                    UpdateLook();
                }, () =>
                {
                    cfg.Speed += 40;
                    UpdateLook();
                }));
                Add(p, Toggle(Ui.Text("Всегда поверх окон"), cfg.AlwaysTop, v =>
                {
                    cfg.AlwaysTop = v;
                    Position();
                }));
                Add(p, Toggle(Ui.Text("Раскрывать при наведении"), cfg.Hover, v => cfg.Hover = v));
                Add(p, Choice(Ui.Text("Зона у края"), cfg.Trigger + " px", () =>
                {
                    cfg.Trigger = Math.Max(8, cfg.Trigger - 10);
                    UpdateLook();
                }, () =>
                {
                    cfg.Trigger = Math.Min(180, cfg.Trigger + 10);
                    UpdateLook();
                }));
                Add(p, Toggle(Ui.Text("Блокировать перенос мышью"), cfg.NoDrag, v => cfg.NoDrag = v));
                Add(p, Toggle(Ui.Text("Экономия • без анимаций и тени"), cfg.Eco, v =>
                {
                    cfg.Eco = v;
                    Apply();
                }));
                var hello = Input(cfg.Greeting, 272, 46);
                Add(p, Label(Ui.Text("Приветствие при запуске"), 13, muted));
                Add(p, Row(Pad(hello, 12, card), Gap(7), Btn(Ui.Text("Сохранить"), () =>
                {
                    cfg.Greeting = hello.Text.Trim();
                    Save();
                    Tell(Ui.Text("Сохранено"));
                }, 141)));
            }
            else if (sub == 2)
                SignalPanel(p);
            else
            {
                var name = Input("", 247, 26);
                Add(p, Label(Ui.Text("Сохрани текущий вид и клавиши"), 18, fg, true));
                Add(p, Row(Pad(name, 11, card), Gap(8), Btn(Ui.Text("Сохранить"), () =>
                {
                    string id = name.Text.Trim();
                    if (id == "")
                    {
                        Tell(Ui.Text("Введи название"));
                        return;
                    }

                    if (cfg.Profiles.Keys.Any(k => String.Equals(k, id, StringComparison.OrdinalIgnoreCase)))
                    {
                        Tell(Ui.Text("Такое имя уже есть"));
                        return;
                    }

                    var look = new Look();
                    cfg.CopyTo(look);
                    cfg.Profiles[id] = look;
                    Save();
                    Refresh(true);
                }, 167, true)));
                Add(p, CopyText(Ui.English ? "Save your current layout, shortcuts and keys. Notes and files are shared across modes." :
                    "Сохраняются вид, положение, кнопки и сочетания клавиш. Заметки и файлы остаются общими.", 12, 410));
                if (previousMode != null) Add(p, Btn(UndoLabel, UndoMode, 422, false, 32));
                foreach (var key in cfg.Profiles.Keys)
                {
                    string id = key;
                    Add(p, Row(Label(id, 14, fg, true, 268), Btn(Ui.Text("Применить"), () =>
                    {
                        UseLook(cfg.Profiles[id], true);
                    }, 155)));
                }
            }

            Place(g, Scroll(p, 452, 246), 0, 45);
        }

        void ColorsPanel(StackPanel p)
        {
            var bg = Input(cfg.Back, 124, 7);
            var text = Input(cfg.TextColor, 124, 7);
            var color = Input(cfg.Custom, 124, 7);
            var preview = Pad(null, 20, card, 20, 14);
            preview.Width = 422;
            Func<bool> paint = () =>
            {
                if (!new[]
                {
                    bg,
                    text,
                    color
                }.All(x => Regex.IsMatch(x.Text, "^#[a-fA-F0-9]{6}$")))
                    return false;
                preview.Background = B(bg.Text);
                var a = B(color.Text);
                var t = B(text.Text);
                preview.Child = Row(Icon("\uE8D6", 20, a), Gap(12), Label(Ui.Text("Моя музыка"), 15, t, true, 212), Label(Clock(), 15, t, true), Gap(12), Icon("\uE768", 14, a));
                return true;
            };
            paint();
            foreach (var field in new[]
            {
                bg,
                text,
                color
            }

            )
                field.TextChanged += (o, e) => paint();
            Add(p, preview, 16);
            Add(p, Row(Label(Ui.Text("Фон"), 12, muted, false, 144), Label(Ui.Text("Текст"), 12, muted, false, 144), Label(Ui.Text("Акцент"), 12, muted)));
            Add(p, Row(Pad(bg, 12, card), Gap(20), Pad(text, 12, card), Gap(20), Pad(color, 12, card)), 18);
            Add(p, Row(Btn(Ui.Text("Применить палитру"), () =>
            {
                if (!paint())
                {
                    Tell(Ui.Text("Цвет должен выглядеть как #FF8935"));
                    return;
                }

                if (Ratio(B(bg.Text).Color, B(text.Text).Color) < 3)
                {
                    Tell(Ui.Text("Текст сливается с фоном"));
                    return;
                }

                cfg.Back = bg.Text;
                cfg.TextColor = text.Text;
                cfg.Custom = color.Text;
                cfg.Theme = styles.Last();
                UpdateLook();
            }, 212, true), Gap(8), Btn(Ui.Text("Взять текущие"), () =>
            {
                bg.Text = ((SolidColorBrush)paper).Color.ToString().Remove(1, 2);
                text.Text = ((SolidColorBrush)fg).Color.ToString().Remove(1, 2);
                color.Text = ((SolidColorBrush)accent).Color.ToString().Remove(1, 2);
            }, 190)));
            Add(p, CopyText(Ui.Text("Меняй значения HEX. Образец сверху обновляется сразу."), 12, 414));
        }

        static double Ratio(Color a, Color b)
        {
            Func<double, double> f = x => x <= .04 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4);
            Func<Color, double> y = x => .2126 * f(x.R / 255d) + .7152 * f(x.G / 255d) + .0722 * f(x.B / 255d) + .05;
            return Math.Max(y(a) / y(b), y(b) / y(a));
        }

        void BlocksPanel(StackPanel p)
        {
            Add(p, Btn(EditHeaderLabel, () => SetDrawer(Drawer.Edit), 424, true, 36), 12);
            Add(p, Label(Ui.Text("Свёрнутый остров"), 17, fg, true));
            foreach (var i in cfg.Blocks)
            {
                int id = i;
                var flags = new[]
                {
                    cfg.ShowMusic,
                    cfg.ShowClock,
                    cfg.ShowTimer,
                    cfg.ShowBattery
                };
                Add(p, OrderRow(cfg.Blocks, i, new[] { Ui.Text("Музыка"), Ui.Text("Часы"), Ui.Text("Таймер"), Ui.Text("Батарея") }[i], flags[i], () =>
                {
                    switch (id)
                    {
                        case 0:
                            cfg.ShowMusic = !cfg.ShowMusic;
                            break;
                        case 1:
                            cfg.ShowClock = !cfg.ShowClock;
                            break;
                        case 2:
                            cfg.ShowTimer = !cfg.ShowTimer;
                            break;
                        case 3:
                            cfg.ShowBattery = !cfg.ShowBattery;
                            break;
                    }
                }));
            }

            Add(p, Label(Ui.English ? "Shortcut order" : "Порядок кнопок сверху", 17, fg, true));
            Add(p, Label(Ui.English ? "Drag a row or use the arrows." : "Перетащи строку или нажми стрелку.", 12, muted));
            foreach (var j in cfg.Order)
            {
                int id = j;
                Add(p, OrderRow(cfg.Order, id, NavLabel(id), !cfg.Off.Contains(id), (Action)(() =>
                {
                    if (!cfg.Off.Remove(id))
                        cfg.Off.Add(id);
                })));
            }
        }

        FrameworkElement OrderRow(List<int> order, int i, string text, bool visible, Action toggle)
        {
            Action<int> move = d =>
            {
                int k = order.IndexOf(i);
                if (k + d < 0 || k + d >= order.Count)
                    return;
                order.RemoveAt(k);
                order.Insert(k + d, i);
                UpdateLook();
            };
            var row = Row(Label(text, 14, visible ? fg : muted, true, 216), IB("\uE74A", Ui.Text("Выше"), () => move(-1)), Gap(6), IB("\uE74B", Ui.Text("Ниже"), () => move(1)), Gap(14), toggle == null ? (FrameworkElement)Label(Ui.Text("Основная"), 12, muted) : Btn(visible ? Ui.Text("Скрыть") : Ui.Text("Вернуть"), () =>
            {
                toggle();
                UpdateLook();
            }, 92, false, 28));
            var tile = Pad(row, 11, card, 12, 1);
            tile.Width = 424;
            Point press = new Point();
            tile.PreviewMouseLeftButtonDown += (o, e) => press = e.GetPosition(tile);
            tile.MouseMove += (o, e) =>
            {
                if (!guard && e.LeftButton == MouseButtonState.Pressed && Math.Abs((e.GetPosition(tile) - press).Y) > 8)
                    DragDrop.DoDragDrop(tile, new DataObject(order == cfg.Order ? "IslandTab" : "IslandBlock", i), DragDropEffects.Move);
            };
            tile.AllowDrop = true;
            string format = order == cfg.Order ? "IslandTab" : "IslandBlock";
            tile.DragOver += (o, e) =>
            {
                if (e.Data.GetDataPresent(format))
                {
                    e.Effects = DragDropEffects.Move;
                    e.Handled = true;
                }
            };
            tile.Drop += (o, e) =>
            {
                if (e.Data.GetDataPresent(format))
                {
                    int from = (int)e.Data.GetData(format);
                    int pos = order.IndexOf(i);
                    if (order.Remove(from))
                    {
                        order.Insert(pos, from);
                        UpdateLook();
                    }

                    e.Handled = true;
                }
            };
            return tile;
        }

        sealed class Frames
        {
            public int N, Min, Max;
            public long Total;
            public void Add(int v)
            {
                if (v <= 0 || v > 10000)
                    return;
                Min = N == 0 ? v : Math.Min(Min, v);
                Max = Math.Max(Max, v);
                N++;
                Total += v;
            }

            public string Mean()
            {
                return N == 0 ? "—" : ((double)Total / N).ToString("0.#");
            }
        }

        Frames samples = new Frames();
        void FramePage(Grid g)
        {
            Place(g, Toggle(Ui.English ? "Sample FPS during protection" : "Замерять FPS во время защиты", cfg.Measure, v => cfg.Measure = v), 0, 44);
            Func<string>[] values =
            {
                () => samples.N == 0 ? "—" : samples.Min.ToString(),
                samples.Mean,
                () => samples.N == 0 ? "—" : samples.Max.ToString()
            };
            string[] labels = Ui.English ? new[]
            {
                "MIN",
                "AVERAGE",
                "MAX"
            }

            : new[]
            {
                "МИНИМУМ",
                "СРЕДНЕЕ",
                "МАКСИМУМ"
            };
            for (int i = 0; i < 3; i++)
            {
                var tile = Pad(Stack(Label(labels[i], 11, muted, true), Live(values[i], 25, i == 1 ? accent : fg, true, 106)), 14, card, 16, 10);
                Place(g, tile, i * 151, 96);
            }

            Place(g, Live(() => samples.N == 0 ? (Ui.English ? "No RTSS samples yet" : "Нет данных от RTSS") : (Ui.English ? "Valid samples • " : "Замеров за сеанс • ") + samples.N, 14, fg, true), 0, 182);
            Place(g, CopyText(Ui.English ? "One reading per second from RTSS. A new protected session resets the report. Nothing is written to disk." : "Раз в секунду читаем FPS из RTSS. Следующая игровая сессия сбросит отчёт. Замеры остаются только в памяти.", 12, 430), 0, 215);
        }

        void Game(Grid g)
        {
            Place(g, Tabs(new[] { Ui.Text("Показатели"), Ui.Text("Защита"), Ui.Text("Вид строки"), Ui.English ? "Report" : "Замеры" }), 0, 0);
            if (sub == 3)
            {
                FramePage(g);
                return;
            }

            if (sub == 0)
            {
                var block = new UniformGrid
                {
                    Columns = 3,
                    Rows = 2,
                    Width = 456,
                    Height = 136
                };
                int[] idx =
                {
                    3,
                    0,
                    2,
                    1,
                    4,
                    5
                };
                string[] names =
                {
                    "FPS  /  RTSS",
                    "CPU",
                    "GPU  /  NVIDIA",
                    "RAM",
                    Ui.Text("ПИНГ"),
                    "GPU  /  °C"
                };
                for (int i = 0; i < 6; i++)
                {
                    int k = idx[i];
                    var data = Stack(Label(names[i], 10, muted, true), Live(() => Stat(k), 22, i == 0 ? accent : fg, true));
                    var cell = Pad(data, 13, card, 13, 6);
                    cell.Margin = new Thickness(0, 0, 6, 6);
                    block.Children.Add(cell);
                }

                Place(g, block, 0, 45);
                Place(g, Live(() => Ui.Text("Сеанс   ") + Countdown.Clock((DateTime.Now - gameStart).TotalSeconds) + Ui.Text("    ·    FPS активного процесса из RTSS"), 12, muted), 1, 185);
                Place(g, Row(Btn(cfg.Game ? Ui.Text("Убрать строку") : Ui.Text("Строка на столе"), () =>
                {
                    cfg.Game = !cfg.Game;
                    gameStart = lastBreak = DateTime.Now;
                    Save();
                    HidePanel();
                }, 184, true), Gap(8), Btn(Ui.Text("Настроить пинг и перерыв"), () =>
                {
                    ShowPage(8, true);
                    sub = 2;
                    Refresh(true);
                }, 258)), 0, 236);
                return;
            }

            var p = Stack();
            if (sub == 1)
            {
                Add(p, Toggle(Ui.Text("Автозащита в полном экране и играх"), cfg.AutoHide, v => cfg.AutoHide = v));
                Add(p, Toggle(Ui.Text("Оставить показатели • клики насквозь"), cfg.AutoHud, v => cfg.AutoHud = v));
                Add(p, CopyText(Ui.Text("При защите отключаются наведение, уведомления и горячие клавиши. Вручную переключить режим можно через значок в трее."), 12, 416));
                Add(p, Label(Ui.Text("Игры в окне • имена процессов через запятую"), 13, fg, true));
                var processes = Input(cfg.Games, 287, 1000);
                Add(p, Row(Pad(processes, 12, card), Gap(6), Btn(Ui.Text("Запомнить"), () =>
                {
                    cfg.Games = processes.Text.Trim();
                    Save();
                    Tell(Ui.Text("Список сохранён"));
                }, 131, true)));
                Add(p, CopyText(Ui.Text("Например, game.exe, client.exe. Курсор не удерживается в пределах монитора."), 12, 414));
                Add(p, Btn(Ui.Text("Включить до отмены в трее"), () =>
                {
                    if (!studio)
                    {
                        manual = true;
                        WatchGame();
                    }
                }, 272));
            }
            else
            {
                Add(p, Pick(Ui.Text("Вид"), new[] { Ui.Text("Обычный"), Ui.Text("Неон"), Ui.Text("Красный") }, cfg.GameStyle, i => cfg.GameStyle = i));
                Add(p, Toggle(Ui.Text("Показатели на рабочем столе"), cfg.Game, v => cfg.Game = v));
                Add(p, CopyText(Ui.Text("Реальные FPS доступны с работающим RTSS. Прочерк означает отсутствие данных. В эксклюзивном полном экране игра может скрыть строку."), 13, 415));
            }

            Place(g, Scroll(p, 452, 246), 0, 45);
        }

        void BuildMini()
        {
            Action<UIElement> add = el => mini.Children.Add(el);
            if (studio && !check)
            {
                add(Label(Ui.Text("ДЕМО"), 9, accent, true));
                add(Gap(10));
            }

            if (InHud)
            {
                var primary = cfg.GameStyle == 0 ? accent : B(cfg.GameStyle == 1 ? "#45FEC9" : "#FF655D");
                int[] idx =
                {
                    3,
                    0,
                    2,
                    1,
                    4
                };
                string[] labels =
                {
                    "FPS",
                    "CPU",
                    "GPU",
                    "RAM",
                    "MS"
                };
                for (int i = 0; i < idx.Length; i++)
                {
                    int k = idx[i];
                    if (k == 4 && !cfg.NetPing && !studio)
                        continue;
                    add(Live(() => k == 4 ? (Native.Ping < 0 ? "—" : Native.Ping.ToString()) : Stat(k), k == 3 ? 15 : 12, k == 3 ? primary : fg, true, k == 3 ? 36 : 34, true));
                    add(Label(labels[i], 10, muted));
                    add(Gap(11));
                }

                add(Live(() => Countdown.Clock((DateTime.Now - gameStart).TotalSeconds), 13, primary, true, 61, true));
                return;
            }

            if (access != "")
            {
                add(Label(access, 10, accent, true));
                add(Gap(10));
            }

            if (download != "")
            {
                add(Label(download, 11, accent, true, Math.Min(132, download.Length * 7)));
                add(Gap(8));
            }

            if (cfg.DateClock)
            {
                var t = Live(Clock, 13, fg, true, Double.NaN, true);
                var d = Live(() => DateTime.Now.ToString("dd.MM.yyyy"), 11, muted, false, Double.NaN, true);
                d.TextAlignment = t.TextAlignment = cfg.LeftPct > .5 ? TextAlignment.Right : cfg.LeftPct < .5 ? TextAlignment.Left : TextAlignment.Center;
                add(Stack(t, d));
                return;
            }

            if (cfg.Reeds == 3)
                return;
            bool any = false;
            Action next = () =>
            {
                if (any)
                    add(Gap(13));
                any = true;
            };
            foreach (int id in cfg.Blocks)
            {
                if (id == 0 && track.HasControl && cfg.ShowMusic)
                {
                    next();
                    if (!cfg.OnlyWave)
                    {
                        if (cfg.ShowArt)
                        {
                            add(Cover(24));
                            add(Gap(8));
                        }

                        if (cfg.MiniLyrics && words.Count > 0 && lyricTitle == TrackName())
                        {
                            add(Live(() =>
                            {
                                int ix = words.FindLastIndex(line => line.Key <= track.Estimate);
                                return ix < 0 ? track.Title : words[ix].Value;
                            }, 12, fg, true, 148, true));
                        }
                        else
                            add(Label(track.Title, 12, fg, true, Math.Min(125, Math.Max(56, track.Title.Length * 7.7))));
                        add(Gap(8));
                    }

                    if (cfg.Wave != 0)
                        add(AudioWave(cfg.OnlyWave ? 104 : 32));
                }

                if (id == 1 && cfg.ShowClock && !(cfg.OnlyWave && track.HasControl && cfg.ShowMusic))
                {
                    next();
                    if (quietUntil > DateTime.Now && (!track.HasControl || !cfg.ShowMusic))
                    {
                        add(Icon("\uE708", 14, muted));
                        add(Gap(7));
                    }
                    add(Live(Clock, 16, fg, true, Double.NaN, true));
                }

                if (id == 2 && ClockInProgress && cfg.ShowTimer)
                {
                    next();
                    add(Icon("\uE916", 13, accent));
                    add(Gap(5));
                    add(Live(() => timer.ToString(), 14, accent, true, Double.NaN, true));
                }

                if (id == 3 && cfg.ShowBattery && Stat(6) != "")
                {
                    next();
                    add(Live(() => Stat(6), 13, fg, true, Double.NaN, true));
                }
            }

            if (cfg.Devices && cfg.ShowBattery && batteries != "")
            {
                next();
                add(Label(batteries, 11, accent, true, 72));
            }

            if (!any)
                add(Live(Clock, 15, fg, true, Double.NaN, true));
        }
    }
}
