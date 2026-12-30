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
        readonly List<string> songs = new List<string>();
        readonly Random random = new Random();
        MediaPlayer audio;
        bool local, randomOrder, repeatSong, audioReady;
        int songIndex;
        string lyricTitle = "", audioStatus = "";
        List<KeyValuePair<double, string>> words = new List<KeyValuePair<double, string>>();
        static bool IsMusic(string p)
        {
            return Native.IsLocalPath(p) && Regex.IsMatch(p, @"(?i)\.(mp3|wav|wma|m4a|aac|flac)$");
        }

        void QueueFiles(IEnumerable<string> paths)
        {
            if (studio && !check)
            {
                Tell(Ui.Text("В демо музыка отключена"));
                return;
            }

            int i = -1;
            foreach (string p in paths.Where(f => IsMusic(f) && File.Exists(f)))
            {
                if (!songs.Contains(p))
                    songs.Add(p);
                if (i < 0)
                    i = songs.IndexOf(p);
            }

            if (i < 0)
            {
                Tell(Ui.Text("Выбери звуковой файл"));
                return;
            }

            if (!local)
                PlayFile(i);
            else
            {
                Refresh(true);
                Tell(Ui.Text("В очереди • ") + songs.Count);
            }
        }

        void SelectMusic()
        {
            if (studio)
            {
                Tell(Ui.Text("Музыка доступна в обычном режиме"));
                return;
            }

            bool old = pin;
            pin = true;
            try
            {
                var d = new Microsoft.Win32.OpenFileDialog
                {
                    Multiselect = true,
                    Title = Ui.Text("Добавить треки"),
                    Filter = Ui.Text("Музыка|*.mp3;*.wav;*.wma;*.aac;*.m4a;*.flac")
                };
                if (d.ShowDialog(this) == true)
                    QueueFiles(d.FileNames);
            }
            finally
            {
                pin = old;
            }
        }

        void CloseAudio()
        {
            local = audioReady = false;
            var previous = audio;
            audio = null;
            if (previous != null)
                previous.Close();
        }

        void SystemSource()
        {
            CloseAudio();
            track = new Track();
            audioStatus = "";
            RefreshMedia();
            Refresh(true);
        }

        void PlayFile(int ix)
        {
            if (ix < 0 || ix >= songs.Count || !IsMusic(songs[ix]) || !File.Exists(songs[ix]))
            {
                Tell(Ui.Text("Нет доступа к файлу"));
                return;
            }

            CloseAudio();
            songIndex = ix;
            local = true;
            audioStatus = Ui.Text("Открываю…");
            string file = songs[ix], name = Path.GetFileNameWithoutExtension(file);
            int pos = name.IndexOf(" - ", StringComparison.Ordinal);
            track = new Track
            {
                Title = pos > 0 ? name.Substring(pos + 3) : name,
                Artist = pos > 0 ? name.Substring(0, pos) : "",
                Source = Ui.Text("Встроенный плеер"),
                Id = "local",
                HasControl = true,
                CanSeek = true,
                Playing = true,
                Speed = 1
            };
            lyricTitle = TrackName();
            words.Clear();
            try
            {
                string lrc = Path.ChangeExtension(file, ".lrc");
                if (File.Exists(lrc) && new FileInfo(lrc).Length < 524288)
                    words = ReadLrc(File.ReadAllText(lrc));
                var engine = new MediaPlayer();
                audio = engine;
                engine.Volume = check ? 0 : cfg.PlayerVolume / 100d;
                engine.MediaOpened += (o, e) =>
                {
                    if (audio != engine)
                        return;
                    track.Duration = engine.NaturalDuration.HasTimeSpan ? engine.NaturalDuration.TimeSpan.TotalSeconds : 0;
                    audioReady = true;
                    audioStatus = "";
                    cfg.Tracks++;
                    recent.Remove(name);
                    recent.Insert(0, name);
                    if (recent.Count > 20)
                        recent.RemoveAt(20);
                    SyncAudio();
                    UpdateAudio();
                };
                engine.MediaFailed += (o, e) =>
                {
                    if (audio == engine)
                        AudioError();
                };
                engine.MediaEnded += (o, e) =>
                {
                    if (audio != engine)
                        return;
                    if (repeatSong)
                    {
                        engine.Position = TimeSpan.Zero;
                        engine.Play();
                    }
                    else if (songIndex + 1 < songs.Count || randomOrder)
                        AudioAction("next");
                    else
                    {
                        track.Playing = false;
                        engine.Stop();
                        UpdateAudio();
                    }
                };
                engine.Open(new Uri(Path.GetFullPath(file)));
                engine.Play();
                UpdateAudio();
            }
            catch
            {
                AudioError();
            }
        }

        void AudioError()
        {
            CloseAudio();
            track = new Track();
            audioStatus = Ui.Text("Формат недоступен. Проверь кодек Windows.");
            UpdateAudio();
            Tell(audioStatus);
        }

        void UpdateAudio()
        {
            if (guard || closed || hasPopup)
                return;
            if (!open)
                Small(true);
            else if (page == 0 || page == 12)
                Refresh(true);
        }

        void SyncAudio()
        {
            if (!local || audio == null || !audioReady)
                return;
            track.Position = audio.Position.TotalSeconds;
            track.At = DateTime.UtcNow;
        }

        void AudioAction(string action, double ratio = 0)
        {
            if (!local || audio == null || songs.Count == 0)
                return;
            switch (action)
            {
                case "play":
                    if (track.Playing)
                        audio.Pause();
                    else
                        audio.Play();
                    track.Playing = !track.Playing;
                    break;
                case "prev":
                    PlayFile((songs.Count + songIndex - 1) % songs.Count);
                    return;
                case "next":
                    PlayFile((songIndex + (randomOrder && songs.Count > 1 ? random.Next(1, songs.Count) : 1)) % songs.Count);
                    return;
                case "shuffle":
                    randomOrder = !randomOrder;
                    break;
                case "repeat":
                    repeatSong = !repeatSong;
                    break;
                case "seek":
                    if (track.Duration > 0)
                        audio.Position = TimeSpan.FromSeconds(track.Duration * Limit(ratio, 0, 1));
                    break;
            }

            SyncAudio();
            UpdateAudio();
        }

        string TrackName()
        {
            return track.Artist + " • " + track.Title;
        }

        static List<KeyValuePair<double, string>> ReadLrc(string s)
        {
            var rows = new List<KeyValuePair<double, string>>();
            foreach (string line in s.Split('\n'))
            {
                string content = Regex.Replace(line, @"\[[^\]]+\]", "").Trim();
                if (content.Length == 0)
                    continue;
                foreach (Match m in Regex.Matches(line, @"\[(\d{1,3}):(\d{1,2}(?:\.\d{1,3})?)\]"))
                {
                    double at = int.Parse(m.Groups[1].Value) * 60 + double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                    rows.Add(new KeyValuePair<double, string>(at, content));
                }
            }

            return rows.OrderBy(x => x.Key).ToList();
        }

        async void GetLyrics()
        {
            if (studio || track.Title == "")
            {
                Tell(Ui.Text("Сначала включи трек"));
                return;
            }

            if (track.Artist == "")
            {
                Tell(Ui.Text("Для поиска нужен исполнитель. Для файлов используй «Автор - Трек»"));
                return;
            }

            var name = TrackName();
            Tell(Ui.Text("Ищу в LRCLIB…"));
            try
            {
                var data = await Services.Json("https://lrclib.net/api/get?artist_name=" + Uri.EscapeDataString(track.Artist) + "&track_name=" + Uri.EscapeDataString(track.Title));
                if (closed || name != TrackName())
                    return;
                object obj;
                if (data.TryGetValue("syncedLyrics", out obj) && obj is string)
                {
                    words = ReadLrc((string)obj);
                    lyricTitle = name;
                    if (open && page == 12 && sub == 1)
                        Refresh(true);
                    Tell(Ui.Text("Слова загружены"));
                    return;
                }
            }
            catch
            {
            }

            Tell(Ui.Text("Синхронный текст не найден"));
        }

        void Music(Grid g)
        {
            Place(g, Tabs(new[] { Ui.Text("Очередь"), Ui.Text("Слова"), Ui.Text("Звук"), Ui.Text("Источники") }), 0, 0);
            if (sub == 0)
            {
                if (songs.Count == 0 && !track.HasControl && String.IsNullOrEmpty(audioStatus))
                {
                    EmptyPlayer(g);
                    return;
                }
                var p = Stack();
                Place(g, Row(Btn(Ui.Text("+ Музыка"), SelectMusic, 117, true), Gap(6), Btn(Ui.Text("Плеер Windows"), SystemSource, 149, !local), Gap(6), Btn(Ui.Text("На главную"), () => ShowPage(0, true), 132)), 0, 43);
                var volume = VolumeButton();
                Place(g,volume,418,43);
                Place(g, Live(() => audioStatus != "" ? audioStatus : track.HasControl ? track.Title + "   /   " + Countdown.Clock(track.Estimate) : Ui.Text("Выбери трек"), 14, accent, true, 430), 4, 88);
                var play = IB(track.Playing ? "\uE769" : "\uE768", Ui.Text("Старт / пауза"), () => Media("play"), 37, 16, true);
                bool state = track.Playing;
                updates.Add(() =>
                {
                    if (track.Playing != state)
                    {
                        state = track.Playing;
                        play.Content = Icon(state ? "\uE769" : "\uE768", 16, ink);
                    }
                });
                Place(g, Row(IB("\uE8B1", Ui.Text("Перемешать"), () => Media("shuffle"), 33, 15, local ? randomOrder : track.Shuffle), Gap(9), IB("\uE892", Ui.Text("Предыдущий"), () => Media("prev")), Gap(10), play, Gap(10), IB("\uE893", Ui.Text("Следующий"), () => Media("next")), Gap(10), IB("\uE8EE", Ui.Text("Повтор"), () => Media("repeat"), 33, 15, local && repeatSong), Gap(14), Seek(218)), 0, 114);
                if (songs.Count == 0)
                {
                    Add(p, Label(Ui.Text("Брось музыку сюда"), 17, fg, true));
                    Add(p, CopyText(Ui.Text("Или выбери сразу несколько треков. Очередь живёт до закрытия приложения. Поддержка MP3, WAV, FLAC и M4A зависит от кодеков Windows."), 12, 416));
                }

                for (int i = 0; i < songs.Count; i++)
                {
                    int ix = i;
                    string name = Path.GetFileName(songs[i]);
                    Add(p, Hit(Row(Label((ix + 1).ToString("00"), 12, muted, true, 31), Label(name, 13, local && ix == songIndex ? accent : fg, true, 349), Icon("\uE768", 13)), () => PlayFile(ix), 425, 34, card, name), 4);
                }

                Place(g, Scroll(p, 452, 124), 0, 165);
                VolumeHover(g, volume);
                return;
            }

            if (sub == 1)
            {
                Place(g, Live(() => track.Title, 16, fg, true, 408), 1, 46);
                Func<int> index = () => lyricTitle != TrackName() ? -2 : words.FindLastIndex(x => x.Key <= track.Estimate);
                var lyrics = Stack();
                for (int i = -1; i <= 1; i++)
                {
                    int j = i;
                    Add(lyrics, Live(() =>
                    {
                        int ix = index() + j;
                        return ix < 0 || ix >= words.Count ? "" : words[ix].Value;
                    }, j == 0 ? 18 : 13, j == 0 ? accent : muted, j == 0, 421));
                }

                Place(g, lyrics, 2, 86);
                Place(g, Btn(Ui.Text("Найти слова в LRCLIB"), GetLyrics, 218, true), 0, 185);
                Place(g, CopyText(Ui.Text("При нажатии отправятся название трека и исполнитель. Локально читается одноимённый файл .lrc рядом с музыкой."), 12, 425), 2, 236);
                return;
            }

            var list = Stack();
            if (sub == 2)
            {
                Add(list, Label(Ui.Text("Громкость плеера"), 14, fg, true));
                Add(list, LevelBar(cfg.PlayerVolume, v =>
                {
                    cfg.PlayerVolume = v;
                    if (audio != null && !check)
                        audio.Volume = v / 100d;
                }, Save));
                int system = studio ? 50 : Sound.Level();
                Add(list, Label(system == -2 ? Ui.Text("Системный звук недоступен") : Ui.Text("Громкость Windows"), 14, fg, true));
                if (system != -2)
                    Add(list, LevelBar(Math.Max(0, system), v =>
                    {
                        if (!studio)
                            Sound.Level(false, 0, false, v);
                    }, () =>
                    {
                    }));
                Add(list, Pick(Ui.Text("Визуализация"), new[] { Ui.Text("Нет"), Ui.Text("Полосы"), Ui.Text("Зеркало"), Ui.Text("Волна") }, cfg.Wave, v =>
                {
                    cfg.Wave = v;
                    if (v == 0)
                        cfg.OnlyWave = false;
                }));
                Add(list, Toggle(Ui.Text("Только визуализация"), cfg.OnlyWave, v =>
                {
                    cfg.OnlyWave = v;
                    if (v && cfg.Wave == 0)
                        cfg.Wave = 1;
                }));
                Add(list, Toggle(Ui.Text("Свечение"), cfg.Glow, v => cfg.Glow = v));
                Add(list, Toggle(Ui.Text("Прогресс на острове"), cfg.Progress, v => cfg.Progress = v));
                EffectControls(list);
            }
            else
            {
                Add(list, Label(Ui.Text("Медиасеансы Windows"), 17, fg, true));
                Add(list, Btn(Ui.Text("Автовыбор"), () =>
                {
                    player.Preferred = "";
                    SystemSource();
                }, 198, player.Preferred == "" && !local));
                foreach (string id in player.Ids)
                {
                    string key = id;
                    Add(list, Btn(Player.Pretty(id), () =>
                    {
                        player.Preferred = key;
                        SystemSource();
                    }, 310, !local && id == player.Preferred));
                }

                Add(list, CopyText(Ui.Text("Плеер или вкладка браузера должны поддерживать управление мультимедиа Windows. Для выбора локальных файлов открой «Очередь»."), 13, 412));
            }

            Place(g, Scroll(list, 452, 246), 0, 45);
        }

        FrameworkElement LevelBar(int level, Action<int> change, Action save, int width = 350)
        {
            var s = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = level,
                Width = width,
                IsMoveToPointEnabled = true,
                IsSnapToTickEnabled = true,
                TickFrequency = 1,
                VerticalAlignment = VerticalAlignment.Center
            };
            var value = Label(level + "%", 13, accent, true, 47);
            s.ValueChanged += (o, e) =>
            {
                int v = (int)s.Value;
                value.Text = v + "%";
                change(v);
            };
            s.PreviewMouseLeftButtonUp += (o, e) => save();
            s.KeyUp += (o, e) => save();
            return Row(s, Gap(14), value);
        }

        FrameworkElement Seek(double w)
        {
            var slider = new Grid
            {
                Width = w,
                Height = 24,
                Cursor = Cursors.Hand,
                Background = Brushes.Transparent
            };
            var baseBar = Pad(null, 3, hot);
            baseBar.Height = 5;
            slider.Children.Add(baseBar);
            var fill = Pad(null, 3, accent);
            fill.Height = 5;
            fill.HorizontalAlignment = HorizontalAlignment.Left;
            slider.Children.Add(fill);
            updates.Add(() => fill.Width = track.Duration <= 0 ? 0 : Limit(track.Estimate / track.Duration, 0, 1) * w);
            slider.MouseLeftButtonDown += (o, e) => Media("seek", e.GetPosition(slider).X / w);
            return slider;
        }

        void ProgressMini(Grid box, double w)
        {
            var fill = Pad(null, 2, accent);
            fill.Height = 2;
            fill.Margin = new Thickness(16, 0, 0, 1);
            fill.VerticalAlignment = VerticalAlignment.Bottom;
            fill.HorizontalAlignment = HorizontalAlignment.Left;
            box.Children.Add(fill);
            miniUpdates.Add(() => fill.Width = track.Duration <= 0 ? 0 : Limit(track.Estimate / track.Duration, 0, 1) * (w - 34));
        }

        FrameworkElement AudioWave(int width)
        {
            var grid = new Grid
            {
                Width = width,
                Height = 22
            };
            int n = width / 4;
            if (cfg.Glow && !cfg.Eco)
                grid.Effect = new DropShadowEffect
                {
                    BlurRadius = 9,
                    ShadowDepth = 0,
                    Color = ((SolidColorBrush)accent).Color,
                    Opacity = .75
                };
            for (int i = 0; i < n; i++)
            {
                var dot = Pad(null, 1.3, EffectInk(i / (n - 1d)));
                dot.Width = 2.3;
                dot.Height = cfg.Wave == 3 ? 3 : 6;
                dot.HorizontalAlignment = HorizontalAlignment.Left;
                dot.Margin = new Thickness(4 * i, 0, 0, 0);
                dot.VerticalAlignment = cfg.Wave == 1 ? VerticalAlignment.Bottom : VerticalAlignment.Center;
                if (track.Playing && !check && !cfg.Eco && cfg.Motion != 2)
                {
                    bool line = cfg.Wave == 3;
                    var tween = new DoubleAnimation(line ? -7 : .15, line ? 7 : .65 + .35 * Math.Sin(i * 2.7), TimeSpan.FromMilliseconds(line ? 468 : 220 + i * 37 % 170))
                    {
                        AutoReverse = true,
                        RepeatBehavior = RepeatBehavior.Forever,
                        BeginTime = TimeSpan.FromMilliseconds(i * 42),
                        EasingFunction = new SineEase
                        {
                            EasingMode = EasingMode.EaseInOut
                        }
                    };
                    if (line)
                    {
                        var t = new TranslateTransform();
                        dot.RenderTransform = t;
                        t.BeginAnimation(TranslateTransform.YProperty, tween);
                    }
                    else
                    {
                        dot.Height = 20;
                        var scale = new ScaleTransform(1, .15);
                        dot.RenderTransform = scale;
                        dot.RenderTransformOrigin = new Point(.5, cfg.Wave == 1 ? 1 : .5);
                        scale.BeginAnimation(ScaleTransform.ScaleYProperty, tween);
                    }
                }
                else if (track.Playing)
                    dot.Height = 12 + 7 * Math.Sin(i * 2.7);
                grid.Children.Add(dot);
            }

            if (cfg.React && !cfg.Eco)
            {
                var react = new ScaleTransform(1, 1);
                grid.RenderTransform = react;
                grid.RenderTransformOrigin = new Point(.5, .5);
                miniUpdates.Add(() => react.ScaleY = Math.Min(1.3, .52 + envelope));
            }

            return grid;
        }
    }
}
