using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PulseDesktop
{
    public partial class Island
    {
        int previewMode = -1;
        Look previousMode;
        bool previousCustom;
        string UndoLabel { get { return Ui.English ? "Undo switch" : "Отменить смену"; } }
        static readonly string[] RussianModes = {"Сверху по центру","Часы и дата","У курсора","По наведению","Для игр","Плеер внизу"};
        static readonly string[] EnglishModes = {"Top center","Clock and date","At cursor","On hover","Gaming","Music player"};

        static string ModeName(int i)
        {
            return (Ui.English ? EnglishModes : RussianModes)[i];
        }

        string ShortcutText()
        {
            // In a real session only show the key combination accepted by Windows.
            string combo = actualKey;
            if (studio && String.IsNullOrEmpty(combo)) combo = cfg.Keys[Options.Names[0]];
            return String.IsNullOrEmpty(combo) ? "" : combo.Replace("Space", Ui.English ? "Space" : "Пробел").Replace("+"," + ");
        }

        string OpeningHint()
        {
            string key = ShortcutText();
            if (key == "") return Ui.English ? "No shortcut is active. Click the tray icon or assign a shortcut below." :
                "Клавиши вызова не назначены или заняты. Нажми значок в трее или выбери сочетание ниже.";
            string hint = cfg.VisibilityMode == 2 ? (Ui.English ? "The island and pop-ups stay hidden." : "Остров и уведомления скрыты.") :
                cfg.VisibilityMode == 1 ? (Ui.English ? "Move the cursor near the island to show it." : "Остров появится, когда подведёшь мышь к его месту.") :
                (Ui.English ? "The island stays on screen." : "Остров остаётся на экране.");
            return hint + " " + key + (Ui.English ? " opens and closes the panel." : " открывает и сворачивает панель.");
        }

        string ModeSummary(int i)
        {
            string key = ShortcutText();
            if (Ui.English)
            {
                switch (i)
                {
                    case 0: return "Always visible.\nHover to open.";
                    case 1: return "Bottom right, above\nthe Windows clock.";
                    case 2: return key == "" ? "Hidden. Open from\nthe system tray." : "Hidden until you press\n" + key;
                    case 3: return "Move the cursor to\nthe top center.";
                    case 4: return "PC stats. Hidden\nin fullscreen games.";
                    default: return "Track and progress\nat the bottom.";
                }
            }
            switch (i)
            {
                case 0: return "Часы всегда видны.\nНаведи, чтобы открыть.";
                case 1: return "Справа внизу, над\nчасами Windows.";
                case 2: return key == "" ? "Скрыт. Открывай\nчерез значок в трее." : "Скрыт до нажатия\n" + key;
                case 3: return "Скрыт до наведения\nвверх по центру.";
                case 4: return "В полноэкранной\nигре исчезает.";
                default: return "Название трека\nи полоса прогресса.";
            }
        }

        string ModeExplanation(int i)
        {
            string key = ShortcutText();
            if (Ui.English)
            {
                switch(i)
                {
                    case 0: return "The clock stays at the top center. Hover over it to expand the island.";
                    case 1: return "See the time and date above the taskbar. Hover to open the island upwards.";
                    case 2: return key == "" ? "No shortcut is active. Set one to open at the cursor. The tray icon can still open the panel." :
                        "Press " + key + " to open near the cursor. Press again to hide. Pop-ups stay off.";
                    case 3: return "The island stays hidden. Hover near the top center to open. The shortcut opens it in the center.";
                    case 4: return "PC stats appear at the top left. Fullscreen hides the island and releases shortcuts. FPS needs RTSS.";
                    default: return "The current song and progress appear at the bottom center. Hover to control playback. Idle shows the clock.";
                }
            }
            switch(i)
            {
                case 0: return "Часы всегда видны сверху. Наведи курсор на часы, и панель раскроется. Убери курсор, чтобы её свернуть.";
                case 1: return "Время и дата появятся над часами Windows. Наведи курсор, и остров раскроется вверх.";
                case 2: return key == "" ? "Нет доступного сочетания. Назначь клавиши для вызова у курсора. Открыть панель можно и из трея." :
                    "Нажми " + key + ", чтобы открыть панель у курсора. Нажми ещё раз, чтобы скрыть её вместе с уведомлениями.";
                case 3: return "Подведи курсор к верхнему краю по центру. Убери курсор, и остров исчезнет. По клавишам он откроется в центре.";
                case 4: return "Слева вверху видна нагрузка ПК. В полном экране остров исчезает и освобождает клавиши. Для FPS нужен RTSS.";
                default: return "Снизу по центру появится трек. Наведи курсор, чтобы сменить песню. Если плеер закрыт, видны часы.";
            }
        }

        // Derive the active behaviour from the live settings, including after a restart.
        int CurrentMode()
        {
            if (cfg.Free || cfg.Dock || cfg.InTaskbar || cfg.Middle) return -1;
            for (int i=0; i<6; i++)
            {
                var wanted=BuiltIn(i);
                if (cfg.Bottom==wanted.Bottom && Math.Abs(cfg.LeftPct-wanted.LeftPct)<.00001
                    && cfg.VisibilityMode==wanted.VisibilityMode && cfg.CallAt==wanted.CallAt
                    && cfg.Game==wanted.Game && cfg.AutoHide==wanted.AutoHide && cfg.AutoHud==wanted.AutoHud
                    && cfg.Hover==wanted.Hover && cfg.DateClock==wanted.DateClock
                    && cfg.ShowClock==wanted.ShowClock && cfg.ShowMusic==wanted.ShowMusic
                    && cfg.AlwaysTop==wanted.AlwaysTop && !cfg.OnlyWave && !cfg.MiniLyrics
                    && (i!=5 || cfg.Progress)) return i;
            }
            return -1;
        }

        void UndoMode()
        {
            if (previousMode == null) return;
            var restore = previousMode;
            previousMode = null;
            UseLook(restore, previousCustom, true);
        }

        bool CloseModePreview()
        {
            if (!open || page != 11 || sub != 0 || previewMode < 0) return false;
            previewMode = -1;
            Refresh(true);
            return true;
        }

        void ModeList(Grid g)
        {
            int active = CurrentMode();
            for (int i=0; i<6; i++)
            {
                int id = i;
                bool selected = i == active;
                var tile = new Grid {Width=220, Height=62};
                Place(tile, PresetImage(i), 4, 5);
                var title = new Viewbox {Child=Label(ModeName(i),13.5,fg,true),MaxWidth=137,MaxHeight=20,
                    StretchDirection=StretchDirection.DownOnly};
                Place(tile, title, 60, 3);
                string[] lines = ModeSummary(i).Split('\n');
                for (int row=0; row<lines.Length; row++)
                {
                    var line = Label(lines[row],12,selected ? fg : muted);
                    var fit = new Viewbox { Child=line, MaxWidth=154, MaxHeight=17, StretchDirection=StretchDirection.DownOnly };
                    Place(tile, fit, 60, 24+row*16);
                }
                if (selected) Place(tile, Icon("\uE73E",15,accent),198,6);
                var select = Hit(tile, () => { previewMode=id; Refresh(true); }, 220,62,
                    selected ? Tint(accent,.13) : card, ModeName(id), 15);
                select.ToolTip = Ui.English ? "Preview this mode" : "Посмотреть, как работает режим";
                System.Windows.Automation.AutomationProperties.SetHelpText(select,ModeSummary(i));
                var frame = Pad(select,16,null);
                frame.Width=222; frame.Height=64;
                frame.BorderThickness=new Thickness(1);
                frame.BorderBrush=selected ? accent : Brushes.Transparent;
                Place(g, frame, (i%2)*230, 41+(i/2)*71);
            }
            if (previousMode == null)
            {
                string hint = Ui.English ? "Select a mode to preview it before applying." : "Нажми на режим, чтобы посмотреть, как он работает.";
                Place(g, Centered(hint,12,muted,452),0,263);
            }
            else
            {
                string name = active < 0 ? (Ui.English ? "Custom" : "Свои настройки") : ModeName(active);
                Place(g, Label((Ui.English ? "Now  ·  " : "Сейчас  ·  ")+name,13,fg,true,280), 5,262);
                Place(g, Btn(UndoLabel,UndoMode,156,false,32),296,255);
            }
        }

        // A schematic of the desktop made from the same WPF controls as the island.
        FrameworkElement ScreenSample(int id)
        {
            var v = BuiltIn(id);
            int style = Math.Max(0, Array.IndexOf(styles,v.Theme));
            var color = B("#"+swatches[style]);
            var shellColor=B("#"+backgrounds[style]);
            var display = new Grid {Width=168,Height=104, ClipToBounds=true};
            var surface = Pad(display,11,Tint(color,.12));
            surface.BorderBrush=Tint(fg,.20);
            surface.BorderThickness=new Thickness(1);
            var app = new Grid {Width=94,Height=52};
            for (int k=0;k<3;k++)
            {
                var dot=Pad(null,2,Tint(fg,.38));
                dot.Width=dot.Height=3;
                Place(app,dot,6+k*5,5);
            }
            var inside=Pad(null,4,Tint(fg,.075));inside.Width=24;inside.Height=32;
            Place(app,inside,5,14);
            for (int k=0;k<3;k++)
            {
                var line=Pad(null,2,Tint(fg,k==0?.23:.12));
                line.Width=51-k*7;line.Height=3;
                Place(app,line,35,17+9*k);
            }
            Place(display,Pad(app,6,Tint(fg,.09)),37,24);
            var task=Pad(null,3,Tint(fg,.13));task.Width=142;task.Height=6;
            Place(display,task,13,94);
            double width = id==1?46:id==4?77:id==5?84:60;
            double height=id==1?22:16;
            double x=id==1?118:id==2?72:id==4?4:(168-width)/2;
            double y=id==1?69:id==2?29:id==5?75:4;
            var sample=new Grid {Width=width,Height=height};
            if (id==1)
            {
                Place(sample,Centered("12:45",9,B("#FFFFFF"),46),0,0);
                Place(sample,Centered("22.12",7,Tint(B("#FFFFFF"),.75),46),0,11);
            }
            else if (id==5)
            {
                Place(sample,Icon("\uE8D6",10,color),7,3);
                for (int i=0;i<2;i++)
                {
                    var progress=Pad(null,2,i==0?Tint(color,.28):color);
                    progress.Width=i==0?53:33;progress.Height=3;
                    Place(sample,progress,22,6);
                }
            }
            else if (id==4)
                Place(sample,Centered("CPU    GPU    FPS",8,color,width),0,2);
            else
            {
                Place(sample,Icon("\uE915",10,color),9,3);
                Place(sample,Label("12:45",9,B("#FFFFFF"),true),24,2);
            }
            Place(display,Pad(sample,9,shellColor),x,y);
            if (id==2 || id==3)
                Place(display,Icon("\uE962",17,fg),id==2?100:80,id==2?46:17);
            return surface;
        }

        void ModeDetail(Grid g, int id)
        {
            var v=BuiltIn(id);
            var overview=new Grid {Width=452,Height=152};
            Place(overview,ScreenSample(id),12,16);
            Place(overview,Centered((Ui.English?"Theme  ·  ":"Тема  ·  ")+Ui.Text(v.Theme),11.5,muted,180),7,126);
            Place(overview,Label(ModeName(id),18,fg,true,238),198,13);
            var description=CopyText(ModeExplanation(id),13,240);
            description.Foreground=fg;
            Place(overview,description,198,45);
            Place(g,Pad(overview,16,card),0,43);
            string hint=Ui.English?"Position, size and style will reset. Your toolbar and shortcuts stay." :
                "Режим задаст место, размер и стиль. Кнопки и клавиши сохранятся.";
            var info=CopyText(hint,12,442);
            info.TextAlignment=TextAlignment.Center;
            Place(g,info,5,206);
            Place(g,Btn(Ui.Text("Назад"),()=>CloseModePreview(),179,false,38),0,250);
            bool needsKey=id==2 && ShortcutText()=="";
            string action=needsKey?(Ui.English?"Set shortcut":"Назначить клавиши"):Ui.Text("Применить");
            Place(g,Btn(action,()=>{
                if (needsKey) ShowPage(8,true);
                else SelectLook(id);
            },265,true,38),187,250);
        }
    }
}
