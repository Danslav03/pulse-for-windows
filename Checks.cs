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
        Button FindAction(DependencyObject current, string title)
        {
            var b = current as Button;
            if (b != null && b.IsVisible && System.Windows.Automation.AutomationProperties.GetName(b) == title)
                return b;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(current); i++)
            {
                var child = FindAction(VisualTreeHelper.GetChild(current, i), title);
                if (child != null)
                    return child;
            }

            return null;
        }

        async Task TestPress(string name)
        {
            stage.UpdateLayout();
            shell.UpdateLayout();
            var b = FindAction(pane, name);
            if (b == null)
                throw new Exception("button not found: " + name);
            b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            await Task.Delay(120);
        }

        bool testMotion;
        async void CheckUI()
        {
            var log = new List<string>();
            try
            {
                Action<bool, string> expect = (ok, text) =>
                {
                    if (!ok)
                        throw new Exception("FAIL " + text);
                    log.Add("OK " + text);
                };
                var sys = new MathInput();
                expect(sys.Run("(2+1)*8/4") == 6 && sys.Run("200+15%") == 230 && sys.Run("1,5 × 4") == 6, "expressions and relative percent");
                var clock = new Countdown();
                clock.Set(2);
                var now = DateTime.UtcNow;
                clock.Toggle(now);
                clock.Toggle(now.AddSeconds(.5));
                expect(!clock.Step(now.AddSeconds(5)) && clock.Left.TotalSeconds == 1.5, "timer pause");
                clock.Toggle(now.AddSeconds(6));
                expect(clock.Step(now.AddSeconds(8)) && !clock.Step(now.AddSeconds(9)), "one timer completion");
                var db = new Options();
                db.Normalize();
                expect(db.Add("https://youtube.com/shorts/abcdefghijk?is=example", 15) && !db.Add("https://youtu.be/abcdefghijk", 0) && db.Notes.Count == 1, "YouTube duplicates");
                expect(Options.WebUrl("file:///C:/test") == "" && Options.WebUrl("javascript:alert(1)") == "", "reject executable and local schemes");
                expect(Native.DecodeFps(1000, 2000, 111) == 111 && Native.DecodeFps(10, 10, 1) == -1, "FPS valid and missing");
                expect(Notice.IsCall("Входящий звонок") && !Notice.IsCall("привет") && Notice.Identify("org.telegram.desktop") == "Telegram", "notification type");
                var tmp = new Vault(Path.Combine(report, "sample"), false);
                expect(tmp.Save(db) && tmp.Load().Notes[0].Due > 0, "persist reminder");
                db.Add("Второй пример", 0);
                expect(tmp.Save(db) && tmp.Load().Notes.Count == 2, "atomic update");
                expect(File.ReadAllText(tmp.Export(db)).Contains("Второй пример"), "local Markdown export");
                var share = new Options();
                share.Normalize();
                share.Add("PRIVATE_NOTE https://example.org/article?token=TEST_ONLY#frag\nText captured from a web page. \u202e\u200b", 0);
                share.Add("https://www.youtube.com/watch?v=abcdefghijk&si=DEMO_17 https://youtu.be/abcdefghijk", 0);
                share.Add("https://example.org/two https://example.org/three", 0);
                share.Add("https://example.org/private", 0);
                share.Notes[0].Done = true;
                var links = share.Pack(true);
                var full = share.Pack(false);
                expect(!links.Contains("PRIVATE_NOTE") && !links.Contains("captured") && links.Contains("/article"), "strict link projection");
                expect(!links.Contains("TEST_ONLY") && !links.Contains("#frag") && !full.Contains("TEST_ONLY"), "strip URL query and fragment");
                expect(links.Contains("abcdefghijk") && !links.Contains("DEMO_17") && links.IndexOf("abcdefghijk") == links.LastIndexOf("abcdefghijk"), "deduplicate YouTube URLs");
                expect(!full.Contains("\u202e") && !full.Contains("\u200b") && share.Notes.Last().Text.Contains("\u202e"), "strip invisible overrides only in copy");
                expect(links.Contains("/two") && links.Contains("/three") && !links.Contains("/private"), "multiple links, completed entries excluded");
                var json = new System.Web.Script.Serialization.JavaScriptSerializer();
                Func<string,object[]> decode = content => (object[])json.DeserializeObject(content);
                expect(links.StartsWith("[") && full.StartsWith("[") && links.EndsWith("]") && full.EndsWith("]"), "no prompt added by default");
                expect(share.Pack(true,true).EndsWith(links) && share.Pack(true,true).Length > links.Length, "explicit optional task with identical preview data");
                expect(decode(links).Length == 4 && decode(full).Length == 3 && full.Contains("PRIVATE_NOTE"), "valid JSON data for both modes");
                var literal = new Options();
                literal.Add("sample \u0022]\r\n![image](https://example.org/image)\n# no markup",0);
                expect(decode(literal.Pack(false)).Length == 1, "quotes and line breaks stay in one JSON data row");
                var markdown = File.ReadAllText(tmp.Export(literal));
                expect(markdown.Contains("    ![image]") && markdown.Contains("    # no markup"), "literal Markdown export");
                expect(!Native.IsLocalPath("example.txt"), "relative paths not accepted");
                Action<string> shot = (name) =>
                {
                    stage.UpdateLayout();
                    shell.UpdateLayout();
                    if (shell.ActualWidth < 10 || shell.ActualHeight < 10)
                        throw new Exception("empty " + name);
                    var bmp = new RenderTargetBitmap((int)Math.Ceiling(stage.ActualWidth * 2), (int)Math.Ceiling(stage.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
                    bmp.Render(stage);
                    var png = new PngBitmapEncoder();
                    var offset = shell.TranslatePoint(new Point(0, 0), stage);
                    png.Frames.Add(BitmapFrame.Create(new CroppedBitmap(bmp, new Int32Rect((int)Math.Round(offset.X * 2), (int)Math.Round(offset.Y * 2), (int)Math.Round(shell.ActualWidth * 2), (int)Math.Round(shell.ActualHeight * 2)))));
                    using (var f = File.Create(Path.Combine(report, name + ".png")))
                        png.Save(f);
                    log.Add("OK " + name + " " + shell.ActualWidth + " x " + shell.ActualHeight);
                };
                Small(true);
                shot("00-compact");
                int[] count =
                {
                    1,
                    2,
                    1,
                    3,
                    2,
                    4,
                    4,
                    6,
                    5,
                    1,
                    1,
                    4,
                    4
                };
                for (int i = 0; i < count.Length; i++)
                {
                    ShowPage(i, false);
                    for (int k = 0; k < count[i]; k++)
                    {
                        sub = k;
                        Refresh(true);
                        shot("page" + i + "-" + k);
                    }
                }

                foreach (string st in styles)
                {
                    cfg.Theme = st;
                    Palette();
                    ShowPage(0, false);
                    TickPaint();
                    stage.UpdateLayout();
                }

                cfg.Theme = styles[0];
                Palette();
                ShowPage(0, false);
                track = new Track();
                Refresh(true);
                shot("idle");
                HidePanel();
                shot("clock");
                timer.Toggle(DateTime.UtcNow);
                Small(true);
                shot("timer");
                cfg.Game = true;
                Small(true);
                shot("game");
                cfg.Game = false;
                Bubble(new Notice { Source = "Discord · ДЕМО", Head = "Рома", Body = "Входящий звонок", Call = true }, 5000);
                shot("call");
                HidePanel();
                Bubble(new Notice { Source = "Telegram · ДЕМО", Head = "Рома", Body = "Как я и обещал, держи ссылку" }, 5000);
                shot("telegram");
                HidePanel();
                DropData(new DataObject(DataFormats.UnicodeText, "https://www.youtube.com/shorts/abcdefghijk"));
                shot("saved");
                HidePanel();
                ShowPage(5, false);
                shot("ideas");
                EditIdea(cfg.Notes.First());
                shot("edit");
                expect(cfg.Notes.Count == 3, "drag input stored in session");
                expect(cfg.Pack(true).Contains("abcdefghijk") && !cfg.Pack(true).Contains("Записать звук") && cfg.Pack(false).Contains("Записать звук"), "hand-off filter");
                sub = 3;
                Refresh(true);
                shot("pack");
                await TestPress("+ Задача ИИ");
                expect(FindAction(pane,"✓ С задачей")!=null, "enable visible task through button");
                await TestPress("✓ С задачей");
                await TestPress("Включить заметки");
                expect(FindAction(pane,"Только ссылки")!=null && FindAction(pane,"+ Задача ИИ")!=null, "note opt-in independent of optional instruction");
                shot("pack-full");
                var link = new DataObject();
                link.SetData("UniformResourceLocatorW", new MemoryStream(Encoding.Unicode.GetBytes("https://youtu.be/abcdefghijk\0")));
                DropData(link);
                expect(cfg.Notes.Count == 3, "Windows URL drop deduplication");
                DropData(new DataObject(DataFormats.FileDrop, new string[] { tmp.FileName }));
                expect(files.Count == 1 && page == 4 && File.Exists(files[0]), "drop file as reference");
                testMotion = true;
                HidePanel();
                await Task.Delay(460);
                expect(!open && Math.Abs(shell.ActualHeight - CompactSize(cfg,Display().Bounds).Height) < 1, "compact animation");
                ShowPage(0, false);
                await Task.Delay(460);
                expect(open && Math.Abs(shell.ActualHeight - H) < 1, "expand animation");
                await TestPress("Ещё");
                await TestPress("Таймер");
                await TestPress("5 мин");
                pin = true;
                await TestPress("Запустить");
                timer.Step(DateTime.UtcNow.AddSeconds(1));
                expect(timer.Running && timer.Left.TotalSeconds < 300, "timer via native buttons");
                await TestPress("Пауза");
                expect(!timer.Running, "pause via native button");
                await TestPress("Идеи");
                await TestPress("Для чата");
                expect(page == 5 && sub == 3, "ideas handoff");
                await TestPress("Ещё");
                await TestPress("Стиль");
                await TestPress("Светлый");
                expect(light, "light preset");
                await TestPress("Мандарин");
                expect(!light, "orange preset");
                await TestPress("Главная");
                await TestPress("Свернуть");
                await Task.Delay(500);
                expect(!open && Math.Abs(shell.ActualHeight - CompactSize(cfg,Display().Bounds).Height) < 1, "collapse via button");
                await VerifyVersion(expect, shot, log);
                await VerifyUI21(expect,shot,log);
                await VerifyNavigation(expect,shot);
                await VerifySimplicity(expect,shot);
                await VerifyMotion(expect,shot,log);
                log.Add("PASS");
            }
            catch (Exception e)
            {
                log.Add(e.ToString());
                Environment.ExitCode = 2;
            }

            File.WriteAllLines(Path.Combine(report, "qa.txt"), log.ToArray());
            Close();
        }
    }
}
