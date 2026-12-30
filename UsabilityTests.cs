using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace PulseDesktop
{
    public partial class Island
    {
        static IEnumerable<T> Rendered<T>(DependencyObject root) where T:FrameworkElement
        {
            if(root is T && ((T)root).IsVisible)yield return (T)root;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
                foreach(var item in Rendered<T>(VisualTreeHelper.GetChild(root,i))) yield return item;
        }

        static void ValidateButtons(FrameworkElement host)
        {
            var seen=new List<Rect>();
            foreach(var button in Rendered<Button>(host))
            {
                var bounds=new Rect(button.TranslatePoint(new Point(),host),button.RenderSize);
                if(bounds.Left<-.75 || bounds.Top<-.75 || bounds.Right>host.ActualWidth+.75 || bounds.Bottom>host.ActualHeight+.75)
                    throw new Exception("Outside panel "+AutomationProperties.GetName(button)+" "+bounds);
                bounds.Inflate(-.6,-.6);
                if(seen.Any(r=>r.IntersectsWith(bounds))) throw new Exception("Overlapping "+AutomationProperties.GetName(button));
                seen.Add(bounds);
            }
        }

        async Task VerifySimplicity(Action<bool,string> expect,Action<string> shot)
        {
            var basic=new Look(); basic.CopyTo(cfg); cfg.Normalize();
            cfg.Theme="Неон"; Apply(); actualKey="Ctrl+Alt+I"; until=DateTime.MinValue;
            pin=false;timer.Set(25*60);track=new Track();CloseAudio();songs.Clear();audioStatus="";
            ShowPage(0,false);Refresh(true);shot("start");
            expect(FindAction(pane,"25 мин")!=null && FindAction(pane,"Пауза / воспроизведение")==null,"no inactive controls on the idle home screen");
            ValidateButtons((Grid)pane.Children[1]);
            await TestPress("Плеер");shot("empty-player");
            expect(FindAction(pane,"Выбрать файлы")!=null&&FindAction(pane,"Старт / пауза")==null,"empty player offers a file picker instead of silent controls");
            await TestPress("Главная");await TestPress("Своё время");
            expect(page==1&&sub==0&&!timer.Running,"custom time opens timer without starting");
            var custom=Rendered<TextBox>(pane).First();
            custom.Text="0";await TestPress("Запустить");
            expect(!timer.Running && open,"zero minutes cannot start the old duration");
            custom.Text="361";await TestPress("Запустить");
            expect(!timer.Running && open,"custom duration is limited to 360 minutes");
            custom.Text="17";TickPaint();shot("custom");
            ValidateButtons((Grid)pane.Children[1]);
            await TestPress("Запустить");
            expect(timer.Running && timer.Total.TotalMinutes==17 && cfg.Minutes==17,"custom minutes used directly on Start");
            timer.Set(25*60);cfg.Minutes=25;until=DateTime.MinValue;
            foreach(int minutes in new[]{5,25,45})
            {
                ShowPage(0,false);pin=false;
                await TestPress(MinuteText(minutes));
                expect(timer.Running&&!open&&timer.Total.TotalMinutes==minutes,"one click starts and collapses "+minutes+" min");
                timer.Set(25*60);
            }
            ShowPage(0,false);pin=true;await TestPress("25 мин");
            expect(open&&timer.Running&&FindAction(pane,"Пауза")!=null,"pinned countdown stays visible");
            timer.Step(DateTime.UtcNow.AddSeconds(219));TickPaint();shot("countdown");
            ValidateButtons((Grid)pane.Children[1]);
            await TestPress("Пауза");
            expect(!timer.Running&&ClockInProgress&&FindAction(pane,"Продолжить")!=null,"pause on the home screen");
            await TestPress("Продолжить");
            expect(timer.Running,"resume on the home screen");
            var song=new Track{HasControl=true,CanSeek=true,Title="Вечерний город",Artist="Pulse",Source="Демо",Playing=true,Position=58,Duration=173,Speed=0};
            AdoptSession(song);stage.UpdateLayout();
            expect(timer.Running&&FindAction(pane,"Пауза")!=null && FindAction(pane,"Плеер")!=null,"active timer stays accessible when music starts");
            await TestPress("Отменить таймер");pin=false;Refresh(true);shot("now-playing");
            expect(!ClockInProgress&&FindAction(pane,"Пауза / воспроизведение")!=null,"music returns after timer reset");
            ValidateButtons((Grid)pane.Children[1]);
            expect(FindAction(pane,"Перемешать")==null&&FindAction(pane,"Повтор")==null,"secondary controls stay in player");
            await TestPress("Пауза / воспроизведение");
            expect(!track.Playing,"home play/pause button controls demo playback");
            await TestPress("Плеер");
            expect(page==12&&FindAction(pane,"Перемешать")!=null&&FindAction(pane,"Повтор")!=null,"track area opens full player controls");
            AdoptSession(new Track());stage.UpdateLayout();
            expect(FindAction(pane,"Выбрать файлы")!=null,"closing the system source refreshes the player");
            await TestPress("Главная");AdoptSession(song);stage.UpdateLayout();
            expect(FindAction(pane,"Пауза / воспроизведение")!=null,"live session appears on home");
            await TestPress("Ещё");AdoptSession(new Track());stage.UpdateLayout();
            expect(drawer==Drawer.Sections&&FindAction(pane,"Настроить панель")!=null,"media changes do not close the menu");
            await TestPress("Ещё");
            expect(FindAction(pane,"25 мин")!=null,"idle action restored after session ends");
            cfg.VisibilityMode=2;await TestPress("5 мин");
            expect(open&&timer.Running,"shortcut-only clock keeps the countdown accessible");
            timer.Set(5*60);cfg.VisibilityMode=0;
            var stored=cfg.Notes.ToArray();cfg.Notes.Clear();
            ShowPage(5,false);Refresh(true);shot("empty-ideas");
            var entry=Rendered<TextBox>(pane).First();
            entry.Text="Пример https://example.org/demo?token=TEST_ONLY";
            await TestPress("Добавить напоминание");
            expect(choosingReminder&&Rendered<TextBox>(pane).First().Text.Contains("https://example.org"),"opening reminders preserves typed idea");
            await TestPress("15 мин");shot("reminder");
            await TestPress("Добавить");
            expect(cfg.Notes.Count==1&&cfg.Notes[0].Due>0&&delayMinutes==0&&pendingNote=="","save idea with a reminder and clear input");
            await TestPress("Для чата");
            expect(sub==3&&cfg.Pack(true).Contains("https://example.org/demo")&&!cfg.Pack(true).Contains("TEST_ONLY"),"chat preview keeps the URL filter");
            cfg.Notes.Clear();cfg.Notes.AddRange(stored);ShowPage(0,false);
            var random=new Random(2323);
            int layouts=0;
            foreach(bool english in new[]{false,true})
            foreach(bool buttonsHidden in new[]{false,true})
            {
                Ui.English=cfg.English=english;cfg.HideWindowButtons=buttonsHidden;
                for(int count=0;count<=13;count++)
                {
                    for(int trial=0;trial<3;trial++)
                    {
                        cfg.Off=cfg.Order.OrderBy(x=>random.Next()).Skip(count).ToList();
                        SetDrawer(Drawer.Sections);stage.UpdateLayout();
                        var layer=(Grid)pane.Children[pane.Children.Count-1];
                        ValidateButtons(layer);ValidateToolbar((Grid)pane.Children[0]);
                        foreach(int id in Look.Sections)
                        {
                            var inTop=FindAction(pane.Children[0],NavLabel(id))!=null;
                            var inMenu=FindAction(layer,NavLabel(id))!=null;
                            if(inTop==inMenu||inMenu!=cfg.Off.Contains(id))throw new Exception("Missing or repeated section "+id+" in "+count);
                        }
                        layouts++;
                    }
                }
            }
            expect(layouts==168,"168 English and Russian toolbar/menu combinations without duplicate or clipped controls");
            Ui.English=cfg.English=false;cfg.DefaultPanel();cfg.Theme="Мандарин";Apply();SetDrawer(Drawer.Closed);
            VerifyPulse(expect,shot);
            ShowPage(0,false);shot("orange-home");
            OpenRequestedPage(8);stage.UpdateLayout();shot("desktop-settings");
            expect(page==8 && sub==1 && FindAction(pane,"Запускать вместе с Windows")!=null,"desktop shortcut opens startup settings");
            OpenRequestedPage(5);
            expect(page==8 && sub==1,"unsupported external page ignored");
            bool handled=false;
            Messages(handle,0x8061,IntPtr.Zero,IntPtr.Zero,ref handled);
            await Task.Delay(150);
            expect(handled&&page==0&&open,"second launch opens home in the existing window");
            Messages(handle,0x8061,new IntPtr(8),IntPtr.Zero,ref handled);
            await Task.Delay(150);
            expect(page==8&&sub==1,"running instance handles desktop settings");
            OpenRequestedPage(0);
            guard=true;OpenRequestedPage(8);
            expect(page==0,"desktop launch respects game protection");
            guard=false;
            await TestPress("Режимы");expect(page==11&&sub==0,"modes accessible in one click from home");
            cfg.Theme="Светлый";Apply();SelectLanguage(true);ShowPage(0,false);shot("english-home");
            await TestPress("5 min");expect(timer.Running&&timer.Total.TotalMinutes==5,"English quick timer");
            timer.Set(25*60);cfg.Minutes=25;Ui.English=cfg.English=false;cfg.Theme="Неон";Apply();ShowPage(0,false);HidePanel();
        }
    }
}
