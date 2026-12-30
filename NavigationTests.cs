using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Threading.Tasks;

namespace PulseDesktop
{
    public partial class Island
    {
        static void ValidateToolbar(Grid top)
        {
            var ranges = new List<Tuple<double,double>>();
            Action<DependencyObject> inspect = null;
            inspect = node =>
            {
                var item = node as Button;
                if (item != null)
                {
                    double x = item.TranslatePoint(new Point(), top).X;
                    double right = x + item.ActualWidth;
                    if (x < -0.5 || right > top.ActualWidth+.5 || item.ActualWidth < 20 || item.ActualHeight < 30 ||
                        ranges.Any(p=>p.Item1 < right-.5 && x < p.Item2-.5))
                        throw new Exception("Overlapping header item at "+x+" to "+right);
                    ranges.Add(Tuple.Create(x,right));
                    return;
                }
                int n=System.Windows.Media.VisualTreeHelper.GetChildrenCount(node);
                for (int i=0;i<n;i++) inspect(System.Windows.Media.VisualTreeHelper.GetChild(node,i));
            };
            inspect(top);
        }
        async Task VerifyNavigation(Action<bool,string> expect, Action<string> shot)
        {
            var old=new Options{Theme="Неон"};
            old.Normalize();
            expect(old.Shortcuts().SequenceEqual(new[]{0,4,5}) && old.Theme=="Неон","new default and unmodified old settings use three tabs");
            var tuned=new Options{Off=new List<int>{1,2,3,4,5,6,7}};
            tuned.Order.Reverse();tuned.Normalize();
            expect(tuned.Shortcuts().SequenceEqual(new[]{8,11,0}),"preserve old custom order and hidden tabs");
            var malformed=new Options{Order=new List<int>{3,-500,3,70},Off=new List<int>{5,5,60},PanelAdjusted=true};
            malformed.Normalize();
            expect(malformed.Order.Count==13 && malformed.Shortcuts().SequenceEqual(new[]{3}),"deduplicate invalid or missing tab IDs");
            BuiltIn(0).CopyTo(cfg);cfg.Normalize();cfg.DefaultPanel();
            cfg.Theme="Неон"; Apply();pin=true;
            previousMode=null;actualKey="Ctrl+Alt+I";until=DateTime.MinValue;
            ShowPage(4,false);sub=1;Refresh(true);
            shot("neon-apps");
            var original = pane.Children[1];
            var rightClick = new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,
                Environment.TickCount,System.Windows.Input.MouseButton.Right)
                { RoutedEvent=UIElement.PreviewMouseRightButtonUpEvent };
            ((Grid)pane.Children[0]).Children[0].RaiseEvent(rightClick);
            expect(rightClick.Handled && drawer==Drawer.Edit && open,"right click on toolbar opens editor without collapsing");
            await TestPress("Готово");
            await TestPress("Ещё");shot("neon-menu");
            expect(drawer==Drawer.Sections && Look.Sections.All(i=>FindAction(pane,NavLabel(i))!=null),"all 13 sections accessible");
            await TestPress("Настроить панель");shot("neon-editor");
            await TestPress("Кнопка Полка");
            expect(!cfg.Shortcuts().Contains(4) && FindAction(pane.Children[0],"Полка")==null,"can hide the active shortcut");
            await TestPress("Кнопка Настройки");
            await TestPress("Кнопка Режимы");
            await TestPress("Кнопка Главная");
            expect(cfg.Shortcuts().Contains(11)&&cfg.Shortcuts().Contains(8)&&!cfg.Shortcuts().Contains(0),"all old mandatory tabs are optional");
            await TestPress("Кнопки окна");
            expect(cfg.HideWindowButtons && FindAction(pane.Children[0],"Свернуть")==null,"hide window controls");
            await TestPress("Только меню");
            await TestPress("Готово");shot("neon-minimal");
            expect(drawer==Drawer.Closed && cfg.HideWindowButtons && cfg.Shortcuts().Count==0 && pane.Children[1]==original && page==4 && sub==1,"menu only keeps the page and subpage");
            var store=new Vault(Path.Combine(report,"panel"),false);
            expect(store.Save(cfg)&&store.Load().Shortcuts().Count==0&&store.Load().HideWindowButtons,"menu-only persists after reload");
            await TestPress("Меню");shot("neon-menu-only");
            expect(FindAction(pane,"Свернуть")!=null&&FindAction(pane,"Выйти")!=null&&FindAction(pane,"Открепить")!=null,"window controls stay reachable");
            await TestPress("Режимы");
            expect(page==11 && cfg.Shortcuts().Count==0,"opening hidden section keeps the header empty");
            await TestPress("Меню");await TestPress("Настроить панель");
            await TestPress("По умолчанию");
            expect(!cfg.HideWindowButtons&&cfg.Shortcuts().SequenceEqual(new[]{0,4,5})&&cfg.Theme=="Неон","restore default toolbar only");
            expect(DrawerBack()&&drawer==Drawer.Sections&&DrawerBack()&&drawer==Drawer.Closed&&!DrawerBack(),"Escape backs out of editor and menu");
            for(int count=0;count<=13;count++)
                foreach(bool hidden in new[]{true,false})
                {
                    cfg.Off=cfg.Order.Skip(count).ToList();cfg.HideWindowButtons=hidden;PaintNavigation();
                    stage.UpdateLayout();shell.UpdateLayout();
                    ValidateToolbar((Grid)pane.Children[0]);
                    if(FindAction(pane.Children[0],MoreLabel)==null)throw new Exception("No menu");
                }
            expect(true,"28 toolbar layouts without overlap, 0 to 13 shortcuts");
            cfg.DefaultPanel();PaintNavigation();
            foreach(int target in Look.Sections)
            {
                SetDrawer(Drawer.Sections);stage.UpdateLayout();
                var menuButton=FindAction(pane,NavLabel(target));
                if (menuButton==null) throw new Exception("Missing section "+target);
                menuButton.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                if (page!=target || drawer!=Drawer.Closed || cfg.Shortcuts().Count!=3)
                    throw new Exception("Could not open "+target);
            }
            expect(true,"all 13 section buttons navigate without changing toolbar");
            ShowPage(5,false);EditIdea(cfg.Notes.First());
            var draft=pane.Children[1];
            await TestPress("Ещё");await TestPress("Настроить панель");await TestPress("Готово");
            expect(pane.Children[1]==draft&&FindAction(pane,"Сохранить")!=null,"opening panel settings preserves the note editor");
            ShowPage(7,false);await TestPress("Панель");
            await TestPress("Настроить панель");await TestPress("Кнопка Идеи");await TestPress("Готово");
            expect(page==7&&sub==4&&cfg.Off.Contains(5),"toolbar customization from Style tab");
            cfg.DefaultPanel();ShowPage(11,false);until=DateTime.MinValue;
            shot("neon-modes");
            string oldKey=actualKey;
            await TestPress("У курсора");shot("neon-preview");
            expect(previewMode==2 && cfg.VisibilityMode==0 && cfg.Theme=="Неон" && ModeExplanation(2).Contains("Ctrl + Alt + I"),"preview has real fallback key, no changes");
            await TestPress("Назад");
            expect(cfg.Theme=="Неон"&&previewMode==-1&&previousMode==null,"cancel preview without applying");
            actualKey="";
            string configured=cfg.Keys[Options.Names[0]];
            cfg.Keys[Options.Names[0]]="";
            await TestPress("У курсора");
            expect(FindAction(pane,"Назначить клавиши")!=null&&FindAction(pane,"Применить")==null,"no unusable cursor mode when shortcut is missing");
            expect(CloseModePreview()&&previewMode==-1,"Escape returns from preview");
            cfg.Keys[Options.Names[0]]=configured;
            actualKey=oldKey;
            cfg.Shape=6;cfg.PillWidth=244;cfg.PillHeight=52;cfg.Free=true;cfg.FreeY=.33;
            cfg.LeftPct=.73;cfg.Screen=1;cfg.Off.Add(4);cfg.HideWindowButtons=true;
            int notes=cfg.Notes.Count;
            for(int i=0;i<6;i++)
            {
                await TestPress(ModeName(i));
                until=DateTime.MinValue;
                shot("detail-"+i);
                expect(cfg.Free && cfg.PillWidth==244 && previewMode==i,"preview "+i+" leaves position unchanged");
                await TestPress("Применить");
                expect(CurrentMode()==i && cfg.Off.Contains(4)&&cfg.HideWindowButtons&&cfg.Screen==1,"apply mode "+i+" preserves toolbar and monitor");
                if(i==4)shot("neon-applied");
                await TestPress("Отменить смену");
                expect(cfg.Free&&cfg.FreeY==.33&&cfg.LeftPct==.73&&cfg.PillWidth==244&&cfg.PillHeight==52&&cfg.Theme=="Неон"&&cfg.Notes.Count==notes&&previousMode==null,"undo mode "+i);
            }
            var restored=new Look();restored.CopyTo(cfg);cfg.Normalize();Apply();until=DateTime.MinValue;pin=false;
            ShowPage(11,false);shot("modes");
            ShowPage(0,false);await TestPress("Ещё");shot("menu");
            await TestPress("Настроить панель");shot("editor");
            await TestPress("Готово");
            cfg.Theme="Светлый";Apply();SelectLanguage(true);
            await TestPress("More");shot("light-menu");
            await TestPress("Customize toolbar");shot("light-editor");
            await TestPress("Menu only");await TestPress("Done");
            await TestPress("Menu");await TestPress("Modes");shot("light-modes");
            await TestPress("Gaming");shot("light-game");
            await TestPress("Apply");
            await TestPress("Undo switch");
            expect(cfg.Theme=="Светлый" && cfg.Shortcuts().Count==0,"English and light theme, including undo");
            cfg.DefaultPanel();SelectLanguage(false);
            cfg.Theme="Неон";
            Apply(); ShowPage(11,false);
            var customLook = new Look();
            cfg.CopyTo(customLook);
            customLook.HideWindowButtons=true;
            customLook.Free=true;
            customLook.FreeY=.15;
            customLook.Off=customLook.Order.ToList();
            UseLook(customLook,true);
            expect(cfg.HideWindowButtons&&cfg.Shortcuts().Count==0&&cfg.Free,"saved mode includes its own toolbar");
            UndoMode();
            expect(!cfg.HideWindowButtons&&cfg.Shortcuts().SequenceEqual(new[]{0,4,5})&&!cfg.Free,"undo custom mode returns original toolbar");
            HidePanel();
        }
    }
}
