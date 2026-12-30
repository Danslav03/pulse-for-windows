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
        static string MakeTone(string folder, string title)
        {
            var f = Path.Combine(folder, title + ".wav");
            using (var stream = new BinaryWriter(File.Open(f, FileMode.CreateNew)))
            {
                int samples = 6 * 16000;
                stream.Write(Encoding.ASCII.GetBytes("RIFF"));
                stream.Write(36 + samples * 2);
                stream.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                stream.Write(16);
                stream.Write((short)1);
                stream.Write((short)1);
                stream.Write(16000);
                stream.Write(32000);
                stream.Write((short)2);
                stream.Write((short)16);
                stream.Write(Encoding.ASCII.GetBytes("data"));
                stream.Write(samples * 2);
                for (int i = 0; i < samples; i++)
                    stream.Write((short)(1200 * Math.Sin(Math.PI * 440 * i / 16000)));
            }

            return f;
        }

        async Task VerifyVersion(Action<bool, string> expect, Action<string> shot, List<string> log)
        {
            testMotion = false;
            HidePanel();
            Func<bool> outsideSwitcher = () => !ShowInTaskbar && (GetWindowLong(handle, -20) & 0x40080) == 0x80;
            expect(Native.OverlayStyle(0x080c0028) == 0x080800a8, "overlay strips APPWINDOW and keeps layered, topmost and game flags");
            expect(outsideSwitcher(), "Alt+Tab excludes the compact clock");
            ShowPage(0, false);
            expect(outsideSwitcher(), "Alt+Tab excludes the expanded dashboard");
            ShowPage(8, false, 1);
            expect(outsideSwitcher() && (GetWindowLong(handle, -20) & 0x08000000) == 0, "Alt+Tab excludes settings without blocking input");
            HidePanel();
            expect(Options.DefaultKeys.Length == Options.Names.Length && cfg.Keys.Count == Options.Names.Length && cfg.Keys[Options.Names[0]] == "Ctrl+Alt+Space", "29 assignable actions");
            bool ok = Native.RegisterHotKey(handle, 4900, 0x4003, 0x20);
            if (ok)
                Native.UnregisterHotKey(handle, 4900);
            log.Add("Ctrl+Alt+Space " + (ok ? "REGISTERED and released" : "BUSY (OS)"));
            if (!ok)
            {
                bool fallback = Native.RegisterHotKey(handle, 4901, 0x4003, 0x49);
                if (fallback)
                    Native.UnregisterHotKey(handle, 4901);
                log.Add("Ctrl+Alt+I fallback " + (fallback ? "REGISTERED and released" : "BUSY (OS)"));
            }

            expect(!Native.IsLocalPath("//example.invalid/item") && !Native.IsPinnedProgram("https://example.org/app.exe"), "files and pinned programs require local paths");
            expect(Native.IsLocalPath(typeof(Island).Assembly.Location) && Native.IsPinnedProgram(typeof(Island).Assembly.Location), "allow the local executable");
            expect(!Native.IsPinnedProgram(Path.ChangeExtension(typeof(Island).Assembly.Location, ".txt")), "pinned programs reject documents");
            expect(typeof(Island).Assembly.GetCustomAttributes(typeof(DefaultDllImportSearchPathsAttribute),false).Cast<DefaultDllImportSearchPathsAttribute>().Single().Paths==DllImportSearchPath.System32, "system DLL resolution policy");
            var settings = new Options();
            settings.Normalize();
            var saved = new Look();
            settings.CopyTo(saved);
            settings.Keys.Clear();
            settings.Order.Reverse();
            settings.Notes.Add(new Note { Text = "private test" });
            settings.Profiles["A"] = saved;
            var firstRun = new Vault(Path.Combine(report, "bootstrap"), false);
            Directory.CreateDirectory(firstRun.Root);
            File.WriteAllText(firstRun.FileName, "{}");
            var setup = firstRun.Load();
            expect(setup.Programs.Count == 0 && setup.Keys.Count == 29 && setup.Notes.Count == 0 && setup.AutoHide && !setup.NoDrag && !setup.MonitorClipboard && !setup.Notifications, "empty independent profile, dragging enabled, monitoring off");
            var prefs = new Vault(Path.Combine(report, "prefs"), false);
            expect(prefs.Save(settings) && prefs.Load().Profiles["A"].Keys.Count == Options.Names.Length && saved.Order[0] == 0 && saved.Order.Count == 13, "profile snapshot persistence, independent settings");
            saved.CopyTo(settings);
            expect(settings.Notes.Count == 1 && !new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(saved).Contains("private test"), "profile excludes notes");
            expect(Ratio(Colors.White, Colors.Black) > 20 && Ratio(Colors.Gray, Colors.Gray) < 1.02, "contrast");
            foreach (var sc in WF.Screen.AllScreens)
            {
                var r = sc.WorkingArea;
                int total = 0;
                foreach (var scale in new[]
                {
                    1.0,
                    1.25,
                    1.5,
                    2.0
                }

                )
                    foreach (var size in new[]
                    {
                        70,
                        100,
                        160
                    }

                    )
                        for (int i = 0; i < 9; i++)
                        {
                            var style = new Look
                            {
                                Size = size,
                                LeftPct = i % 3 * .5,
                                Middle = i / 3 == 1,
                                Bottom = i / 3 == 2
                            };
                            foreach (var pt in new[]
                            {
                                new System.Drawing.Point(r.Left, r.Top),
                                new System.Drawing.Point(r.Right - 1, r.Bottom - 1),
                                new System.Drawing.Point(r.Left, r.Bottom - 1),
                                new System.Drawing.Point(r.Right - 1, r.Top)
                            }

                            )
                            {
                                foreach (bool temp in new[]
                                {
                                    false,
                                    true
                                }

                                )
                                {
                                    var l = Locate(style, r, sc.Bounds, scale, temp, pt, true);
                                    double z = l.Scale * scale, top = l.Y + (l.Row < 0 ? 8 : l.Row > 0 ? 48 : 28) * z;
                                    if (l.X + 30 * z < r.Left - 1 || l.X + (W + 30) * z > r.Right + 1 || top < r.Top - 1 || top + H * z > r.Bottom + 1)
                                        throw new Exception("Offscreen " + i + " " + scale + " " + size + " " + temp);
                                    total++;
                                }
                            }
                        }

                expect(total == 864, "placement " + r.X + " / " + r.Y + " (" + total + " layouts)");
            }

            var fpsSample = new Frames();
            fpsSample.Add(-1);
            fpsSample.Add(0);
            expect(fpsSample.N == 0 && fpsSample.Mean() == "—", "missing FPS never sampled");
            foreach (int value in new[]
            {
                65,
                70,
                75
            }

            )
                fpsSample.Add(value);
            expect(fpsSample.Min == 65 && fpsSample.Max == 75 && fpsSample.N == 3 && fpsSample.Mean() == "70", "FPS sample summary");
            expect(Listed(" mygame.exe, abc", "MYGAME") && !Listed("mygame.exe", "game"), "game name exact");
            expect(!Near(new Look(), new System.Drawing.Rectangle(0, 0, 1200, 900), new System.Drawing.Point(10, 8), 1), "avoid browser tabs away from trigger");
            nativeTest = true;
            var previousFocus = Native.GetForegroundWindow();
            Register();
            log.Add("Pre-guard focus is island " + (previousFocus == handle));
            log.Add("Native registration actual " + actualKey);
            bool registered = regs.Count > 0;
            Protect(true, false);
            expect(!IsWindowVisible(handle), "Win32 actually hidden during protection");
            expect(outsideSwitcher(), "Alt+Tab style preserved during game protection");
            expect(guard && !shell.IsHitTestVisible && !shell.AllowDrop && regs.Count == 0 && (GetWindowLong(handle, -20) & 0x8000020) == 0x8000020, "game pass-through flags and no registered keys");
            ShowPage(1, false);
            Bubble(new Notice { Head = "unexpected" }, 1000);
            expect(!open && !hasPopup, "game blocks panel and notifications");
            Protect(true, true);
            expect(outsideSwitcher(), "Alt+Tab excludes the visible game HUD");
            expect(IsWindowVisible(handle) && (GetWindowLong(handle, -20) & 0x8000020) == 0x8000020, "Win32 visible transparent no-activate HUD");
            shot("hud");
            expect(guard && InHud && !shell.IsHitTestVisible, "passive HUD");
            Protect(false, false);
            expect(!guard && shell.IsHitTestVisible && shell.AllowDrop && (GetWindowLong(handle, -20) & 0x8000020) == 0, "return from game");
            log.Add("Restored HWND visible " + IsWindowVisible(handle) + " WPF " + IsVisible + " foreground matches " + (previousFocus == Native.GetForegroundWindow()) + " active self " + (Native.GetForegroundWindow() == handle));
            expect(IsWindowVisible(handle), "restore visible overlay");
            expect(outsideSwitcher(), "Alt+Tab excludes the island after game protection");
            expect(previousFocus == Native.GetForegroundWindow(), "restore overlay without stealing focus");
            expect(!registered || regs.Count == 1, "restore registered shortcut after guard");
            Unregister();
            nativeTest = false;
            cfg.Reeds = 3;
            Small(true);
            shot("reeds");
            cfg.Reeds = 0;
            cfg.Dock = true;
            cfg.Middle = true;
            cfg.LeftPct = 0;
            Position();
            Small(true);
            shot("dock");
            cfg.Dock = false;
            cfg.Middle = false;
            cfg.LeftPct = .5;
            Position();
            for (int wi = 0; wi < 8; wi++)
            {
                cfg.WaveColor = wi;
                cfg.Wave = 1 + (wi % 3);
                var v = AudioWave(104);
                v.Measure(new Size(300, 100));
                expect(v.DesiredSize.Width == 104, "wave palette " + wi);
            }

            ShowPage(0, false);
            await TestPress("Ещё");
            await TestPress("Режимы");
            await TestPress("Часы и дата");
            await TestPress("Применить");
            HidePanel();
            shot("clock-two");
            expect(cfg.Bottom && cfg.LeftPct == 1 && cfg.DateClock && !cfg.InTaskbar, "clock above tray by default");
            ShowPage(11, false);
            await TestPress("У курсора");
            await TestPress("Применить");
            HidePanel();
            Summon();
            expect(open && summoned && cfg.VisibilityMode == 2, "summon at cursor");
            Summon();
            expect(!summoned && !open, "second summon closes");
            ShowPage(11, false);
            await TestPress("Сверху по центру");
            await TestPress("Применить");
            await TestPress("Главная");
            await TestPress("Плеер");
            expect(page == 12, "player button");
            string f1 = MakeTone(report, "Test - Pulse"), f2 = MakeTone(report, "Test - Second");
            File.WriteAllText(Path.ChangeExtension(f1, ".lrc"), "[00:00.01]A\n[00:02.30][00:04.25]B");
            QueueFiles(new[] { f1, f2 });
            for (int i = 0; i < 80 && local && !audioReady; i++)
                await Task.Delay(100);
            expect(audioReady && local && Math.Abs(track.Duration - 6) < .2 && audio.Volume == 0, "decode muted local WAV");
            await Task.Delay(550);
            SyncAudio();
            expect(track.Position > .12 && track.Playing, "playback clock");
            AudioAction("play");
            expect(!track.Playing, "pause local audio");
            AudioAction("seek", .6);
            await Task.Delay(220);
            SyncAudio();
            expect(Math.Abs(track.Position - 3.6) < .35, "seek local audio");
            expect(words.Count == 3 && Math.Abs(words[1].Key - 2.3) < .01, "read timecoded LRC");
            shot("queue");
            AudioAction("shuffle");
            AudioAction("repeat");
            expect(randomOrder && repeatSong, "shuffle and repeat");
            AudioAction("next");
            expect(songIndex == 1 && track.Title == "Second", "next file");
            AudioAction("prev");
            expect(songIndex == 0, "previous file");
            CloseAudio();
            var down = Path.Combine(report, "downloads");
            Directory.CreateDirectory(down);
            string file = Path.Combine(down, "check.mp3");
            File.WriteAllText(file + ".crdownload", "partial");
            string done;
            expect(ScanBrowser(down, out done).StartsWith("↓") && done == "", "partial browser download");
            File.Move(file + ".crdownload", file);
            expect(ScanBrowser(down, out done) == "" && done.Contains("check.mp3"), "browser finished file");
            File.WriteAllText(Path.Combine(down, "appmanifest_100.acf"), "\"StateFlags\" \"1048576\"\n\"BytesDownloaded\" \"23\"\n\"BytesToDownload\" \"100\"");
            expect(SteamProgress(down).Contains("23%"), "Steam progress sample");
            var region = Capture.Box(new System.Drawing.Point(90, 76), new System.Drawing.Point(12, 6));
            expect(region.Width == 78 && region.Height == 70, "reverse capture selection");
            using (var testCanvas = new System.Drawing.Bitmap(150, 90))
            using (var dst = new System.Drawing.Bitmap(150, 90))
            {
                using (var gg = System.Drawing.Graphics.FromImage(testCanvas))
                {
                    gg.Clear(System.Drawing.Color.White);
                    gg.FillRectangle(System.Drawing.Brushes.Black, 36, 6, 6, 60);
                }

                using (var gg = System.Drawing.Graphics.FromImage(dst))
                    Capture.Soften(testCanvas, gg, region);
                expect(dst.GetPixel(38, 25).R > 10 && dst.GetPixel(100, 30).A == 0, "blur within selected region");
            }

            ShowPage(8, false);
            sub = 1;
            Refresh(true);
            await TestPress("English");
            expect(cfg.English && FindAction(pane, "Home") != null, "switch interface to English");
            await TestPress("More");
            await TestPress("Modes");
            shot("english");
            await TestPress("More");
            await TestPress("Settings");
            sub = 1;
            Refresh(true);
            await TestPress("Русский");
            expect(!cfg.English && FindAction(pane, "Главная") != null, "switch interface back to Russian");
            Native.Sample(false);
            await Task.Delay(120);
            Native.Sample(true);
            log.Add("Native sensors (outside demo) CPU " + Native.CPU + " RAM " + Native.RAM + " GPU " + Native.GPU + " TEMP " + Native.Temp + " FPS " + Native.Fps);
            expect(Native.CPU >= 0 && Native.RAM > 0 && Native.RAM <= 100, "live system counters");
        }
    }
}
