using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PulseDesktop
{
    public partial class Island
    {
        enum Drawer { Closed, Sections, Edit }
        Drawer drawer;
        bool editFromMenu;
        string EditHeaderLabel { get { return Ui.English ? "Customize toolbar" : "Настроить панель"; } }
        string MoreLabel { get { return cfg.Shortcuts().Count == 0 ? (Ui.English ? "Menu" : "Меню") : (Ui.English ? "More" : "Ещё"); } }

        static string NavLabel(int id)
        {
            switch (id)
            {
                case 1: return Ui.English ? "Timer" : "Таймер";
                case 8: return Ui.English ? "Settings" : "Настройки";
                case 11: return Ui.English ? "Modes" : "Режимы";
                case 10: return Ui.English ? "Calculator" : "Калькулятор";
                default: return Ui.Text(pages[id]);
            }
        }

        static string ToggleLabel(int id)
        {
            return (Ui.English ? "Shortcut " : "Кнопка ") + NavLabel(id);
        }

        // Keep the underlying page alive, including the caret, draft, current tab and scroll offset.
        void SetDrawer(Drawer target)
        {
            if (guard || !open || shooting || closed || pane == null) return;
            if (target == Drawer.Edit && drawer != Drawer.Edit) editFromMenu = drawer == Drawer.Sections;
            if (bindId >= 0)
            {
                bindId = -1;
                Register();
                Refresh(true);
            }
            bool refreshOrder = drawer == Drawer.Edit && page == 7 && sub == 4;
            drawer = target;
            autoClose = DateTime.MaxValue;
            if (refreshOrder) Refresh(true);
            else PaintNavigation();
        }

        bool DrawerBack()
        {
            if (drawer == Drawer.Closed) return false;
            SetDrawer(drawer == Drawer.Edit && editFromMenu ? Drawer.Sections : Drawer.Closed);
            return true;
        }

        void ChangeNavigation(Action change, string keepFocus = null)
        {
            var focused = Keyboard.FocusedElement as Button;
            bool byKeyboard = focused != null && !focused.IsMouseOver;
            change();
            cfg.NormalizePanel();
            Save();
            PaintNavigation();
            if (byKeyboard && keepFocus != null)
            {
                var layer = (Grid)pane.Children[pane.Children.Count-1];
                var pick = layer.Children.OfType<Button>().FirstOrDefault(b => AutomationProperties.GetName(b) == keepFocus);
                if (pick != null) pick.Focus();
            }
        }

        void SwitchShortcut(int id)
        {
            ChangeNavigation(() =>
            {
                if (!cfg.Off.Remove(id)) cfg.Off.Add(id);
            }, ToggleLabel(id));
        }

        void TogglePin()
        {
            pin = !pin;
            PlayCue(Cue.Pin);
            PaintNavigation();
            Footer();
        }

        string headerKey;
        Brush headerAccent;
        void PaintNavigation()
        {
            var top = (Grid)pane.Children[0];
            var body = (Grid)pane.Children[1];
            var layer = (Grid)pane.Children[pane.Children.Count - 1];
            string key = String.Join("/", page, pin, drawer, Ui.English, cfg.HideWindowButtons,
                                      String.Join(",", cfg.Shortcuts()));
            if (headerKey != key || headerAccent != accent)
            {
                var next = Header();
                top.Children.Clear();
                top.Children.Add(next);
                headerKey = key;
                headerAccent = accent;
            }
            bool showMenu = drawer != Drawer.Closed;
            body.Visibility = showMenu ? Visibility.Hidden : Visibility.Visible;
            layer.Visibility = showMenu ? Visibility.Visible : Visibility.Collapsed;
            layer.Children.Clear();
            if (drawer == Drawer.Sections) SectionMenu(layer);
            if (drawer == Drawer.Edit) ToolbarEditor(layer);
        }

        void GoToSection(int id)
        {
            if (id == page && drawer == Drawer.Closed) return;
            if (id == page && drawer != Drawer.Closed)
            {
                SetDrawer(Drawer.Closed);
                return;
            }
            ShowPage(id, true);
        }

        FrameworkElement Header()
        {
            var bar = new Grid {Width = 452, Height = 34, Background = Brushes.Transparent};
            var visible = cfg.Shortcuts();
            int count = visible.Count;
            bool showLabels = count > 0 && count <= 3;
            bool smallMenu = !cfg.HideWindowButtons && count > 8;
            double right = cfg.HideWindowButtons ? 452 : 338;
            double menuWidth = smallMenu ? 32 : count == 0 ? 86 : 72;
            double menuX = right - menuWidth;
            double room = menuX - 6;
            if (count == 0)
            {
                string name = drawer == Drawer.Edit ? (Ui.English ? "Toolbar" : "Панель") :
                    drawer == Drawer.Sections ? (Ui.English ? "All sections" : "Все разделы") : NavLabel(page);
                var title = Label(name, 19, fg, true, room - 8);
                title.Height = 30;
                Place(bar, title, 2, 3);
            }
            else
            {
                // Three labelled buttons fit with the window controls. Larger selections use tooltips.
                double step = showLabels ? Math.Floor(Math.Min(count == 3 ? 88 : 108, (room + 4) / count))
                                         : Math.Min(44, Math.Floor(room / count));
                for (int k = 0; k < count; k++)
                {
                    int id = visible[k];
                    bool current = page == id && drawer == Drawer.Closed;
                    Brush color = current ? accent : muted;
                    double w = showLabels ? step - 4 : Math.Min(36, step - 1);
                    FrameworkElement child;
                    if (showLabels)
                    {
                        // Shrink the text and pictogram together for longer names or custom fonts.
                        var line = Row(Icon(symbols[id],16,color),Gap(6),Label(NavLabel(id),13,color,true));
                        child = new Viewbox { Child = line, MaxHeight = 23, MaxWidth = w - 10,
                            StretchDirection = StretchDirection.DownOnly, Stretch = Stretch.Uniform };
                    }
                    else child = Icon(symbols[id], step < 28 ? 16 : 19, color);
                    if(current){
                        var track=new Grid{Width=w,Height=32};track.Children.Add(child);
                        var dash=Pad(null,1.5,accent);dash.Width=Math.Min(29,w*.61);dash.Height=2.5;
                        dash.VerticalAlignment=VerticalAlignment.Bottom;track.Children.Add(dash);child=track;
                    }
                    var item = Hit(child, () => GoToSection(id), w, 32, null, NavLabel(id), 8);
                    item.ToolTip = NavLabel(id) + (Ui.English ? "  ·  Right-click to customize" : "  ·  Правый клик для настройки");
                    Place(bar, item, k*step + (showLabels ? 0 : (step-w)/2), 1);
                }
            }

            bool expanded = drawer != Drawer.Closed;
            bool selected = !visible.Contains(page) && count > 0;
            Brush menuFg = expanded ? ink : selected ? accent : fg;
            FrameworkElement caption = smallMenu ? Icon("\uE712",19,menuFg) :
                (FrameworkElement)Row(Label(MoreLabel, 13, menuFg, true),Gap(5),Icon(expanded ? "\uE70E" : "\uE70D",14,menuFg));
            var menu = Hit(caption, () => SetDrawer(drawer == Drawer.Closed ? Drawer.Sections : Drawer.Closed),
                menuWidth, 32, expanded ? accent : selected ? Tint(accent,.14) : card, MoreLabel, 12);
            menu.ToolTip = expanded ? (Ui.English ? "Back to " : "Вернуться в раздел «") + NavLabel(page) + (Ui.English ? "" : "»")
                : (Ui.English ? "Tools and toolbar settings" : "Инструменты и настройка панели");
            Place(bar, menu, menuX, 1);
            if (!cfg.HideWindowButtons)
            {
                var sep = Pad(null,1,outline); sep.Width = 1; sep.Height = 18;
                Place(bar, sep, 344, 8);
                var controls = Row(
                    IB(pin ? "\uE77A" : "\uE718", pin ? Ui.Text("Открепить") : Ui.Text("Закрепить"), TogglePin, 34, 18, pin),
                    IB("\uE921", Ui.Text("Свернуть"), HidePanel, 34, 18),
                    IB("\uE8BB", Ui.Text("Завершить приложение"), () => Close(), 34, 17));
                Place(bar, controls, 350, 0);
            }
            bar.PreviewMouseRightButtonUp += (o, e) =>
            {
                e.Handled = true;
                SetDrawer(drawer == Drawer.Edit ? Drawer.Closed : Drawer.Edit);
            };
            return bar;
        }

        Button SectionTile(int id, bool editing, double width, double height)
        {
            bool selected = editing ? !cfg.Off.Contains(id) : page == id;
            string tip=editing||height<43?"":id==11?(Ui.English?"When to show":"Как показывать"):
                id==7?(Ui.English?"Color and size":"Цвет и размер"):id==8?(Ui.English?"Sound and keys":"Звук и клавиши"):"";
            var line = new Grid { Width = width - 18, Height = tip==""?26:39 };
            var glyph = Icon(symbols[id], editing ? 16 : 18, selected ? accent : editing ? muted : fg);
            Place(line, glyph, 0, editing ? 5 : tip==""?4:10);
            var text = Label(NavLabel(id), editing ? 12.5 : 13.5, fg, true, width - (editing ? 62 : 46));
            text.Height = 22;
            Place(line, text, editing ? 22 : 26, tip==""?2:0);
            if(tip!="") Place(line,Label(tip,11,muted,false,width-44),26,20);
            if (editing)
            {
                var mark = Pad(selected ? Icon("\uE73E", 12, ink) : null, 8, selected ? accent : null);
                mark.Width = mark.Height = 16;
                if (!selected)
                {
                    mark.BorderBrush = Tint(fg,.32);
                    mark.BorderThickness = new Thickness(1);
                }
                Place(line, mark, width-34, 5);
            }
            string title = editing ? ToggleLabel(id) : NavLabel(id);
            var b = Hit(line, () => { if (editing) SwitchShortcut(id); else GoToSection(id); },
                width, height, selected ? Tint(accent,.17) : card, title, editing ? 11 : 14);
            if(tip!="") b.ToolTip=NavLabel(id)+" · "+tip;
            if (editing)
            {
                string action = selected ? (Ui.English ? "Hide " : "Скрыть ") : (Ui.English ? "Show " : "Показать ");
                b.ToolTip = action + NavLabel(id);
                AutomationProperties.SetHelpText(b, (string)b.ToolTip);
            }
            else if (selected) AutomationProperties.SetHelpText(b,Ui.English ? "Current section" : "Текущий раздел");
            return b;
        }

        // A section belongs to exactly one place, either the top row or this menu.
        void SectionMenu(Grid g)
        {
            var tools = new[] {0,4,5,12,1,2,6,3,10,9}.Where(i=>cfg.Off.Contains(i)).ToList();
            var preferences = new[] {11,7,8}.Where(i=>cfg.Off.Contains(i)).ToList();
            const int shotId=20, clipsId=21;
            tools.Add(shotId);
            tools.Add(clipsId);
            var heading=Label(Ui.English?"Tools":"Инструменты",17,fg,true);
            Place(g,heading,2,4);
            var sounds=Ui.English?"Sounds":"Звуки";
            var settings=Row(Icon("\uE767",15,accent),Gap(7),Label(sounds,12.5,fg,true));
            Place(g,Hit(settings,()=>ShowPage(8,true,4),99,31,card,sounds,9),171,0);
            var edit=Row(Icon("\uE9E9",16,accent),Gap(7),Label(EditHeaderLabel,12.5,fg,true));
            Place(g,Hit(edit,()=>SetDrawer(Drawer.Edit),174,31,card,EditHeaderLabel,12),278,0);

            int rows=(tools.Count+2)/3;
            int extra=preferences.Count>0?1:0;
            double height=cfg.HideWindowButtons?252:292;
            double step=Math.Min(57,Math.Floor((height-40-extra*28)/(rows+extra)));
            for(int i=0;i<tools.Count;i++)
            {
                int id=tools[i];
                int cols=Math.Min(3,tools.Count-(i/3)*3);
                double width=(452-7*(cols-1))/(double)cols;
                Button control;
                if(id==shotId || id==clipsId)
                {
                    bool shot=id==shotId;
                    string name=shot?Ui.Text("Снимок"):Ui.Text("Буфер");
                    var line=new Grid {Width=width-18,Height=26};
                    Place(line,Icon(shot?"\uE722":"\uE77F",18,fg),0,4);
                    Place(line,Label(name,13.5,fg,true,width-46),26,2);
                    control=Hit(line,()=>{
                        if (shot) { SetDrawer(Drawer.Closed); Screenshot(); }
                        else { ShowPage(5,true); sub=2; Refresh(true); }
                    }, width,step-6,card,name,14);
                }
                else control=SectionTile(id,false,width,step-6);
                Place(g,control,(i%3)*(width+7),40+(i/3)*step);
            }

            if (preferences.Count>0)
            {
                double offset=40+rows*step;
                Place(g,Label(Ui.English?"Personalize Pulse":"Настройка Pulse",14,muted,true),2,offset+1);
                double width=(452-7*(preferences.Count-1))/(double)preferences.Count;
                for(int i=0;i<preferences.Count;i++)
                    Place(g,SectionTile(preferences[i],false,width,step-6),i*(width+7),offset+28);
            }
            if (cfg.HideWindowButtons)
            {
                string pinText = pin ? Ui.Text("Открепить") : Ui.Text("Закрепить");
                Place(g, Btn(pinText, TogglePin, 146, pin, 32), 0, 257);
                Place(g, Btn(Ui.Text("Свернуть"), HidePanel, 146, false, 32), 153, 257);
                Place(g, Btn(Ui.English ? "Quit app" : "Выйти", () => Close(), 146, false, 32), 306, 257);
            }
        }

        void ToolbarEditor(Grid g)
        {
            Place(g, Label(Ui.English ? "Show on top" : "Показывать сверху", 17, fg, true), 1, 0);
            string hint = Ui.English ? "Hidden tabs stay in the menu" : "Скрытые разделы будут в меню";
            var note = Label(hint, 12, muted, false, 227);
            note.TextAlignment = TextAlignment.Right;
            Place(g, note, 224, 4);
            for (int i = 0; i < Look.Sections.Length; i++)
            {
                int id = Look.Sections[i];
                Place(g, SectionTile(id, true, 146, 35), (i%3)*153, 33+(i/3)*42);
            }
            bool controls = !cfg.HideWindowButtons;
            var row = new Grid {Width = 278, Height = 26};
            string name = Ui.English ? "Window buttons" : "Кнопки окна";
            Place(row, Label(name,13,fg,true), 0, 3);
            Place(row, Row(Icon("\uE718",15,muted),Gap(6),Icon("\uE921",15,muted),Gap(6),Icon("\uE8BB",15,muted)), 144, 5);
            var toggle = Pad(null,11,controls ? accent : Tint(fg,.2));
            toggle.Width = 38; toggle.Height = 21;
            var knob = Pad(null,8,controls ? ink : fg);
            knob.Width = knob.Height = 15;
            knob.Margin = new Thickness(3);
            knob.HorizontalAlignment = controls ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            toggle.Child = knob;
            Place(row,toggle,240,2);
            var win = Hit(row, () => ChangeNavigation(() => cfg.HideWindowButtons = !cfg.HideWindowButtons,name), 299,35,card,name,11);
            win.ToolTip = Ui.English ? "Move pin, collapse and quit between the menu and the toolbar" :
                "Перенести закрепление, сворачивание и выход между панелью и меню";
            Place(g,win,153,201);
            Place(g, Btn(Ui.English ? "Menu only" : "Только меню", () => ChangeNavigation(() =>
            {
                cfg.Off = cfg.Order.ToList();
                cfg.HideWindowButtons = true;
            }), 146, false, 36), 0, 252);
            Place(g, Btn(Ui.English ? "Reset toolbar" : "По умолчанию", () => ChangeNavigation(cfg.DefaultPanel), 146,false,36),153,252);
            Place(g, Btn(Ui.English ? "Done" : "Готово", () => SetDrawer(Drawer.Closed),146,true,36),306,252);
        }
    }
}
