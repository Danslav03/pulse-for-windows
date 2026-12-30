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
        string actualKey = "";
        void Register()
        {
            Unregister();
            keyErrors.Clear();
            keyInfo = "";
            if (guard || shooting || ((studio || check) && !nativeTest) || handle == IntPtr.Zero)
                return;
            actualKey = cfg.Keys[Options.Names[0]];
            for (int i = 0; i < (nativeTest ? 1 : Options.Names.Length); i++)
            {
                var title = Options.Names[i];
                string combo = cfg.Keys[title];
                if (String.IsNullOrEmpty(combo))
                    continue;
                try
                {
                    var keys = combo.Split('+');
                    uint mod = 0x4000;
                    if (keys.Contains("Alt"))
                        mod |= 1;
                    if (keys.Contains("Ctrl"))
                        mod |= 2;
                    if (keys.Contains("Shift"))
                        mod |= 4;
                    Key k = (Key)Enum.Parse(typeof(Key), keys.Last());
                    if (Native.RegisterHotKey(handle, 100 + i, mod, (uint)KeyInterop.VirtualKeyFromKey(k)))
                        regs.Add(i);
                    else if (i == 0 && combo == "Ctrl+Alt+Space" && !cfg.Keys.Values.Contains("Ctrl+Alt+I") && Native.RegisterHotKey(handle, 100, 0x4003, 0x49))
                    {
                        regs.Add(0);
                        actualKey = "Ctrl+Alt+I";
                        keyInfo = Ui.Text("Ctrl + Alt + Пробел занято. Сейчас работает Ctrl + Alt + I.");
                    }
                    else if (i == 3 && combo == "Ctrl+Alt+M" && !cfg.Keys.Values.Contains("Ctrl+Alt+Shift+M") && Native.RegisterHotKey(handle, 100 + i, 0x4007, 0x4D))
                    {
                        regs.Add(i);
                        cfg.Keys[title] = "Ctrl+Alt+Shift+M";
                        if (keyInfo == "")
                            keyInfo = Ui.Text("Микрофон  ·  Ctrl + Alt + Shift + M");
                    }
                    else
                        keyErrors.Add(title);
                }
                catch
                {
                    keyErrors.Add(title);
                }
            }

            if (!regs.Contains(0))
                actualKey = "";
            if (tray != null)
                tray.Text = Title + (actualKey == "" ? Ui.Text(" • Вызов через трей") : " • " + actualKey);
        }

        void SelectKeys(string combo)
        {
            string name = Options.Names[0];
            string old = cfg.Keys[name];
            if (cfg.Keys.Any(k => k.Value == combo && k.Key != name))
            {
                Tell(Ui.Text("Занято другим действием"));
                return;
            }

            cfg.Keys[name] = combo;
            Register();
            if (keyErrors.Contains(name))
            {
                cfg.Keys[name] = old;
                Register();
                Tell(Ui.Text("Занято в Windows"));
            }
            else
            {
                Save();
                Tell(combo == actualKey || studio ? Ui.Text("Сочетание сохранено") : Ui.Text("Сейчас доступно ") + actualKey);
            }

            Refresh(true);
        }

        void Unregister()
        {
            foreach (int i in regs)
                Native.UnregisterHotKey(handle, 100 + i);
            regs.Clear();
        }

        IntPtr Messages(IntPtr hwnd, int message, IntPtr wp, IntPtr lp, ref bool used)
        {
            if (message == 0x312)
            {
                int code = (int)wp - 100;
                if (code >= 0 && code < Options.Names.Length)
                {
                    used = true;
                    Dispatcher.BeginInvoke(new Action(() => Command(code)));
                }
            }

            if (message == 0x8061)
            {
                used = true;
                int target = wp == new IntPtr(8) ? 8 : 0;
                Dispatcher.BeginInvoke(new Action(() => OpenRequestedPage(target)));
            }

            if (message == 0x02E0 && !check)
                Dispatcher.BeginInvoke(new Action(Position));
            return IntPtr.Zero;
        }

        void OnKey(object sender, KeyEventArgs e)
        {
            Key k = e.Key == Key.System ? e.SystemKey : e.Key;
            if (bindId >= 0)
            {
                e.Handled = true;
                if (k == Key.Escape)
                {
                    bindId = -1;
                    Register();
                    Refresh(true);
                    return;
                }

                if (new[]
                {
                    Key.LeftAlt,
                    Key.RightAlt,
                    Key.LeftShift,
                    Key.RightShift,
                    Key.LeftCtrl,
                    Key.RightCtrl,
                    Key.LWin,
                    Key.RWin
                }.Contains(k))
                    return;
                var mods = Keyboard.Modifiers;
                bool ctrl = mods.HasFlag(ModifierKeys.Control), alt = mods.HasFlag(ModifierKeys.Alt), shift = mods.HasFlag(ModifierKeys.Shift);
                if (k != Key.Back && (!(ctrl || alt) || mods.HasFlag(ModifierKeys.Windows)))
                {
                    Tell(Ui.Text("Используй Ctrl или Alt"));
                    return;
                }

                string combo = k == Key.Back ? "" : (ctrl ? "Ctrl+" : "") + (alt ? "Alt+" : "") + (shift ? "Shift+" : "") + k;
                string name = Options.Names[bindId];
                if (combo != "" && cfg.Keys.Any(x => x.Key != name && x.Value == combo))
                {
                    Tell(Ui.Text("Уже используется на острове"));
                    return;
                }

                string old = cfg.Keys[name];
                cfg.Keys[name] = combo;
                bindId = -1;
                Register();
                if (keyErrors.Contains(name))
                {
                    cfg.Keys[name] = old;
                    Register();
                    Tell(Ui.Text("Занято другой программой"));
                }
                else
                {
                    Save();
                    Tell(Ui.Text("Клавиши сохранены"));
                }

                Refresh(true);
                return;
            }

            if (k == Key.Escape)
            {
                if (drawer==Drawer.Closed && open && page==5 && sub==0 && choosingReminder)
                {
                    choosingReminder=false;
                    Refresh(true);
                }
                else if (!DrawerBack() && !CloseModePreview()) HidePanel();
                e.Handled = true;
                return;
            }
            if (open && (k == Key.Apps || (k == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift)))
            {
                SetDrawer(Drawer.Edit);
                e.Handled = true;
                return;
            }

            if (studio && k == Key.F2)
            {
                StudioNext();
                e.Handled = true;
            }
        }

        async void Command(int id)
        {
            if (guard)
                return;
            if (studio && new[]
            {
                2,
                3,
                8,
                9,
                10
            }.Contains(id))
            {
                Tell(Ui.Text("В демо системные действия отключены"));
                return;
            }

            switch (id)
            {
                case 0:
                    Summon();
                    break;
                case 1:
                    ToggleTime();
                    break;
                case 2:
                    Screenshot();
                    break;
                case 3:
                    var m = Sound.Level(true, 0, true);
                    Tell(m == -2 ? Ui.Text("Микрофон недоступен") : m == -1 ? Ui.Text("Микрофон выключен") : Ui.Text("Микрофон включён"));
                    break;
                case 4:
                    ShowPage(10, true);
                    break;
                case 5:
                    var h = Native.GetForegroundWindow();
                    string q = await Task.Run(() => Native.Selection());
                    if (closed || h != Native.GetForegroundWindow())
                        return;
                    storedSelection = q;
                    ShowPage(9, true);
                    if (!studio && cfg.DirectTranslation && q != "" && directTranslate != null)
                        directTranslate(Regex.IsMatch(q, "[А-Яа-яЁё]") ? "auto|en" : "auto|ru");
                    break;
                case 6:
                    ToggleHide();
                    break;
                case 7:
                    Close();
                    break;
                case 8:
                    Media("play");
                    break;
                case 9:
                    Media("next");
                    break;
                case 10:
                    Media("prev");
                    break;
                case 11:
                    quietUntil = quietUntil > DateTime.Now ? DateTime.MinValue : DateTime.Now.AddMinutes(25);
                    if(quietUntil>DateTime.Now)SilenceCues();
                    Tell(quietUntil > DateTime.Now ? Ui.Text("Фокус · 25 минут") : Ui.Text("Фокус завершён"));
                    break;
                case 12:
                    AddIdea(ClipboardText(), 0, true);
                    break;
                case 13:
                    ShowPage(5, true);
                    break;
                case 14:
                    manual = !manual;
                    WatchGame();
                    break;
                case 15:
                    ShowPage(4, true);
                    break;
                case 16:
                    if (conceal)
                        ToggleHide();
                    else
                        ShowPage(0, true);
                    break;
                case 17:
                    ShowPage(1, true);
                    sub = 1;
                    Refresh(true);
                    break;
                case 18:
                    ShowPage(5, true);
                    sub = 3;
                    Refresh(true);
                    break;
                case 19:
                    ShowPage(7, true);
                    break;
                case 20:
                    if (!studio && track.Id != "" && System.Text.RegularExpressions.Regex.IsMatch(track.Id, @"^[A-Za-z0-9._!\-]+$"))
                        Launch("shell:AppsFolder\\" + track.Id);
                    else
                        Tell(Ui.Text("Открой плеер в панели задач"));
                    break;
                case 21:
                    Volume(0);
                    break;
                case 22:
                    Volume(3);
                    break;
                case 23:
                    Volume(-3);
                    break;
                case 24:
                    ShowPage(12, true);
                    break;
                case 25:
                    ShowPage(11, true);
                    break;
                case 26:
                    NextLook();
                    break;
                case 27:
                    ShowPage(12, true);
                    sub = 1;
                    Refresh(true);
                    break;
                case 28:
                    ChangeMonitor(1);
                    break;
            }
        }

        void AddIdea(string raw, int mins, bool collapse)
        {
            if (String.IsNullOrWhiteSpace(raw))
            {
                Tell(Ui.Text("Нужна ссылка или текст"));
                return;
            }

            if (raw.Length > 16000)
            {
                Tell(Ui.Text("Слишком длинная заметка"));
                return;
            }

            bool ok = cfg.Add(raw, mins);
            pendingNote = "";
            choosingReminder = false;
            delayMinutes = 0;
            Save();
            if(vault.Issue=="")PlayCue(Cue.Save);
            if (collapse)
                CollapsePanel(false);
            else
                Refresh(true);
            Tell(vault.Issue != "" ? vault.Issue : ok ? Ui.Text("Идея сохранена") : Ui.Text("Уже есть · поднял в начало"));
        }

        void Export()
        {
            if (studio)
            {
                Tell(Ui.Text("В демо файлы не записываются"));
                return;
            }

            try
            {
                var p = vault.Export(cfg);
                Tell(Ui.Text("Экспорт готов"));
                Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "/select,\"" + p + "\"");
            }
            catch
            {
                Tell(Ui.Text("Не удалось сохранить список"));
            }
        }

        string ClipboardText()
        {
            if (studio)
                return "https://example.org/demo";
            try
            {
                return Clipboard.ContainsText() ? Clipboard.GetText().Trim() : "";
            }
            catch
            {
                return "";
            }
        }

        void Copy(string value)
        {
            if (studio)
            {
                Tell(Ui.Text("Демо · буфер не изменён"));
                return;
            }

            try
            {
                Clipboard.SetText(value);
                clipTick = Native.GetClipboardSequenceNumber();
                Tell(Ui.Text("Скопировано"));
            }
            catch
            {
                Tell(Ui.Text("Буфер сейчас занят"));
            }
        }

        void MonitorClipboard()
        {
            uint tick = Native.GetClipboardSequenceNumber();
            if (tick == clipTick)
                return;
            clipTick = tick;
            try
            {
                string source = Native.Active(Native.GetClipboardOwner()).ToLowerInvariant();
                if (new[]
                {
                    "bitwarden",
                    "keepass",
                    "1password",
                    "lastpass",
                    "dashlane",
                    "enpass",
                    "protonpass",
                    "keeper"
                }.Any(s => source.Contains(s)))
                    return;
                if (Clipboard.ContainsData("ExcludeClipboardContentFromMonitorProcessing") || Clipboard.ContainsData("CanIncludeInClipboardHistory"))
                    return;
                string s0 = ClipboardText();
                if (s0.Length == 0 || s0.Length > 2000 || Regex.IsMatch(s0, @"(?i)password|пароль|secret|токен|token|key=|passcode|-----BEGIN |^(\d[\s-]*){4,20}$|^[a-zA-Z0-9+_/=\-]{22,}$"))
                    return;
                clips.Remove(s0);
                clips.Insert(0, s0);
                if (clips.Count > 20)
                    clips.RemoveAt(20);
                if (open && page == 5 && sub == 2)
                    Refresh(true);
                else if (!open && !hasPopup && quietUntil <= DateTime.Now)
                    Tell(Ui.Text("Буфер  ·  ") + s0.Replace("\n", " ").Substring(0, Math.Min(38, s0.Length)), 1650);
            }
            catch
            {
            }
        }

        bool shooting;
        Capture activeCapture;
        async void Screenshot()
        {
            if (studio || shooting || guard)
            {
                Tell(Ui.Text("Снимок недоступен"));
                return;
            }

            shooting = true;
            var sc = WF.Screen.FromPoint(WF.Cursor.Position);
            HidePanel();
            Hide();
            Unregister();
            try
            {
                await Task.Delay(180);
                if (closed || guard)
                    return;
                using (var editor = new Capture(sc))
                {
                    activeCapture = editor;
                    editor.CopyFailed=()=>PlayCue(Cue.Reject);
                    editor.ShowDialog();
                    if (editor.Saved)
                    {
                        PlayCue(Cue.Save);
                        cfg.Shots++;
                        Save();
                    }
                }
            }
            catch
            {
                try
                {
                    Native.OpenTarget("ms-screenclip:");
                }
                catch
                {
                }
            }
            finally
            {
                shooting = false;
                activeCapture = null;
                if (!closed && !guard)
                {
                    Register();
                    VisibilityTick();
                }
            }
        }

        void Volume(int delta)
        {
            if (studio)
            {
                Tell(Ui.Text("Демо · системный звук не меняется"));
                return;
            }

            int v = Sound.Level(false, delta, delta == 0);
            Tell(v == -2 ? Ui.Text("Звук недоступен") : v == -1 ? Ui.Text("Звук выключен") : Ui.Text("Громкость  ") + v + "%", 1350);
        }

        void SetMinutes(int min)
        {
            cfg.Minutes = min;
            timer.Set(min * 60);
            Save();
            if (open)
                Refresh(true);
            else
                Small();
        }

        void ToggleTime()
        {
            timer.Toggle(DateTime.UtcNow);
            PlayCue(timer.Running?Cue.Start:Cue.Pause);
            if (open)
                Refresh(true);
            else if (!hasPopup)
                Small();
        }

        async void Media(string what, double ratio = 0)
        {
            if (local)
            {
                AudioAction(what, ratio);
                return;
            }

            if (studio)
            {
                if (what == "play")
                    track.Playing = !track.Playing;
                if (what == "seek")
                    track.Position = ratio * track.Duration;
                track.At = DateTime.UtcNow;
                Refresh(true);
                return;
            }

            if (!track.HasControl)
            {
                Tell(Ui.Text("Сначала включи музыку"));
                return;
            }

            bool ok = await Task.Run(() => player.Command(what, ratio));
            if (!ok)
                Tell(Ui.Text("Плеер не поддерживает это действие"));
            await Task.Delay(160);
            RefreshMedia();
        }

        async void RefreshMedia()
        {
            if (mediaBusy || closed || studio || local)
                return;
            mediaBusy = true;
            try
            {
                var t = await Task.Run(() => player.Read());
                if (closed || local)
                    return;
                bool diff = t.Title != track.Title || t.Playing != track.Playing || t.Id != track.Id || t.HasControl != track.HasControl;
                if (t.Title != "" && t.Title != track.Title && t.Playing)
                {
                    cfg.Tracks++;
                    string desc = String.Join(" · ", new[] { t.Artist, t.Title }.Where(x => x != ""));
                    recent.Remove(desc);
                    recent.Insert(0, desc);
                    if (recent.Count > 20)
                        recent.RemoveAt(20);
                }

                AdoptSession(t);
                if (diff && !open && !hasPopup && !guard && !dragging && !conceal)
                    Small();
            }
            finally
            {
                mediaBusy = false;
            }
        }

        async void AskNotifications()
        {
            if (studio || guard)
                return;
            try
            {
                var req = Windows.UI.Notifications.Management.UserNotificationListener.Current.RequestAccessAsync();
                for (int i = 0; i < 600 && req.Status == Windows.Foundation.AsyncStatus.Started; i++)
                    await Task.Delay(150);
                if (closed)
                    return;
                if (req.Status == Windows.Foundation.AsyncStatus.Completed && req.GetResults() == Windows.UI.Notifications.Management.UserNotificationListenerAccessStatus.Allowed)
                {
                    if (cfg.Notifications)
                        feed = new Feed();
                    Tell(Ui.English ? "Access granted" : "Доступ получен");
                    return;
                }
            }
            catch
            {
            }

            if (!closed)
                Tell(Ui.English ? "Windows did not grant notification access" : "Windows не предоставила доступ к уведомлениям");
        }

        async void PollMessages()
        {
            if (notifyBusy || closed || studio)
                return;
            notifyBusy = true;
            var service = feed ?? (feed = new Feed());
            try
            {
                var item = await Task.Run(() => service.Check());
                if (!closed && feed == service && item != null && cfg.Notifications && quietUntil <= DateTime.Now && !conceal && !(popup != null && popup.Call && !item.Call))
                    Bubble(item, item.Call ? 16000 : 4600);
            }
            finally
            {
                notifyBusy = false;
            }
        }

        async void Answer(bool yes)
        {
            var info = popup;
            if (info == null || !info.Call)
                return;
            HidePanel();
            if (studio)
            {
                Tell(yes ? Ui.Text("ДЕМО  ·  Звонок  00:01") : Ui.Text("ДЕМО  ·  Отклонено"));
                return;
            }

            bool ok = await Task.Run(() => Feed.DiscordAction(yes));
            if (!ok)
            {
                bool visible = Feed.Open("Discord");
                Tell(visible ? Ui.Text("Подтверди звонок в Discord") : Ui.Text("Не вижу кнопок звонка в Discord"));
            }
            else
                Tell(yes ? Ui.Text("Нажато «Принять»") : Ui.Text("Нажато «Отклонить»"));
        }

        async void RefreshWeather()
        {
            if (studio || !cfg.Weather)
                return;
            var city = cfg.City;
            weatherAt = DateTime.Now;
            try
            {
                await Services.Weather(city);
                if (!closed && cfg.Weather && cfg.City == city && open && page == 0)
                    Refresh(true);
            }
            catch
            {
                Services.WeatherAt = "";
                if (open)
                    Tell(Ui.Text("Не удалось обновить погоду"));
            }
        }

        async void NetPing()
        {
            if (networkBusy || studio || !cfg.NetPing)
                return;
            networkBusy = true;
            try
            {
                using (var ping = new System.Net.NetworkInformation.Ping())
                {
                    var result = await ping.SendPingAsync(cfg.PingHost, 1200);
                    Native.Ping = result.Status == System.Net.NetworkInformation.IPStatus.Success ? (int)result.RoundtripTime : -1;
                }
            }
            catch
            {
                Native.Ping = -1;
            }
            finally
            {
                networkBusy = false;
            }
        }

        void Pulse(object sender, EventArgs e)
        {
            if (closed)
                return;
            DateTime now = DateTime.Now;
            tickN++;
            WatchGame();
            VisibilityTick();
            PaintBeat();
            if (local && (!guard || hud))
                SyncAudio();
            if (!studio && !guard && tickN % 5 == 1)
                PollSignals();
            if (hasPopup && now >= until)
            {
                hasPopup = false;
                popup = null;
                blockHover = shell.IsMouseOver;
                Small();
            }

            if (timer.Step(DateTime.UtcNow))
            {
                cfg.Finished++;
                Save();
                if(!studio)PlayCue(Cue.Finish);
                if (open && (page == 1 || page == 0))
                    Refresh(true);
                Tell(Ui.Text("Таймер завершён"), 4600);
            }

            if (open && !pin && !typing && bindId < 0 && !dragging && !shell.IsMouseOver && ((now - mouseLeft).TotalMilliseconds > 940 || now > autoClose))
                CollapsePanel(false);
            if (!studio && !guard && cfg.MonitorClipboard && tickN % 2 == 0)
                MonitorClipboard();
            if (tickN % 5 == 1)
            {
                if (!studio)
                {
                    if (cfg.Day != now.ToString("yyyy-MM-dd"))
                        cfg.NewDay(now.ToString("yyyy-MM-dd"));
                    if (!guard || hud)
                        Native.Sample(InHud || page == 6 && open);
                    if (guard && cfg.Measure)
                        samples.Add(hud ? Native.Fps : Native.RTSS());
                    if (!guard && cfg.Notifications && quietUntil <= now)
                        PollMessages();
                    if (!guard && !conceal && (tickN % (cfg.Eco ? 25 : 10) == 1 || open && page == 0))
                        RefreshMedia();
                    if (cfg.Weather && (now - weatherAt).TotalMinutes >= 30)
                        RefreshWeather();
                    if (cfg.NetPing && (InHud || open && page == 6) && tickN % 20 == 1)
                        NetPing();
                    IntPtr active = Native.GetForegroundWindow();
                    if (cfg.Stats && active != handle && !Native.Idle())
                    {
                        string name = Native.Active(active);
                        if (name != "")
                        {
                            int count;
                            cfg.DayApps.TryGetValue(name, out count);
                            cfg.DayApps[name] = count + 1;
                        }
                    }

                    if (quietUntil > now)
                        cfg.Focus++;
                    if ((now - statsSave).TotalMinutes >= 3 && (cfg.Stats || cfg.Focus > 0 || cfg.Tracks > 0))
                    {
                        Save();
                        statsSave = now;
                    }

                    if (cfg.Game && cfg.PauseMinutes > 0 && (now - lastBreak).TotalMinutes >= cfg.PauseMinutes)
                    {
                        Tell(Ui.Text("Перерыв  ·  ") + cfg.PauseMinutes + Ui.Text(" мин в игре"), 4200);
                        lastBreak = now;
                    }
                }

                var due = cfg.Notes.FirstOrDefault(x => x.Due > 0 && !x.Done && x.Due <= DateTime.UtcNow.Ticks);
                if (due != null && !guard && cfg.VisibilityMode != 2 && !conceal && !hasPopup)
                {
                    due.Due = 0;
                    PlayCue(Cue.Reminder);
                    Save();
                    Bubble(new Notice { Source = Ui.Text("Напоминание"), Head = Ui.Text("Не забыть"), Body = due.Text }, 8500);
                }
            }

            if ((!guard || hud) && IsVisible)
                TickPaint();
        }

        void Seed()
        {
            track = new Track
            {
                Title = Ui.Text("Мандариновый закат"),
                Artist = "Pulse",
                Source = Ui.Text("Демо"),
                HasControl = true,
                CanSeek = true,
                Playing = true,
                Duration = 184,
                Position = 62,
                Speed = check ? 0 : 1
            };
            cfg.Notes.Add(new Note { Text = Ui.Text("Снять, как ссылка падает на остров"), Stamp = "2026-12-22 09:14" });
            cfg.Notes.Add(new Note { Text = Ui.Text("Записать звук клавиши"), Stamp = "2026-12-22 09:16" });
            Native.CPU = 17;
            Native.GPU = 64;
            Native.RAM = 48;
            Native.Temp = 58;
            Native.Fps = 117;
            Native.Ping = 34;
            clips.Add(Ui.Text("Идея для следующего ролика"));
            clips.Add("https://example.org/demo");
            storedSelection = "Are you coming to the game tonight?";
        }

        void StudioNext()
        {
            studioStep = (studioStep + 1) % 9;
            HidePanel();
            cfg.Game = false;
            timer.Set(1500);
            switch (studioStep)
            {
                case 0:
                    cfg.ShowMusic = true;
                    Small();
                    break;
                case 1:
                    ShowPage(0, true);
                    pin = true;
                    break;
                case 2:
                    Bubble(new Notice { Source = Ui.Text("Telegram · ДЕМО"), Head = Ui.Text("Рома"), Body = Ui.Text("Скинь, где ты это нашёл") }, 5500);
                    break;
                case 3:
                    ShowPage(1, true);
                    ToggleTime();
                    HidePanel();
                    break;
                case 4:
                    ShowPage(5, true);
                    pin = true;
                    break;
                case 5:
                    cfg.Game = true;
                    Small();
                    break;
                case 6:
                    Bubble(new Notice { Source = Ui.Text("Discord · ДЕМО"), Head = Ui.Text("Рома"), Body = Ui.Text("Входящий звонок"), Call = true }, 13000);
                    break;
                case 7:
                    ShowPage(7, true);
                    pin = true;
                    break;
                case 8:
                    cfg.ShowMusic = false;
                    Small();
                    break;
            }
        }
    }
}
