using System;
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
        bool ClockInProgress
        {
            get { return timer.Running || (timer.Left > TimeSpan.Zero && timer.Left < timer.Total); }
        }
        bool CanCollapseTimer
        {
            get { return !pin && cfg.VisibilityMode==0 && cfg.ShowTimer && !cfg.DateClock && !cfg.Game && !cfg.Dock && cfg.Reeds!=3; }
        }

        string FooterHelp()
        {
            if (studio) return Ui.English ? "Demo    ·    F2 for the next scene" : "Демо    ·    F2  следующая сцена";
            if (drawer == Drawer.Edit) return Ui.English ? "Changes are saved automatically" : "Выбор сохраняется сразу";
            if (drawer == Drawer.Sections || (page==11 && previewMode>=0)) return Ui.English ? "Esc    Go back" : "Esc    Вернуться назад";
            if (pin) return Ui.English ? "Pinned    ·    Esc to collapse" : "Закреплено    ·    Esc  свернуть";
            if (page == 5 && sub == 0) return Ui.English ? "Enter to save    ·    You can also drop a link on the clock" :
                "Enter  сохранить    ·    Ссылку можно перетащить на часы";
            if (page == 12 && sub == 0) return Ui.English ? "Drop audio files here to add them to the queue" : "Перетащи музыку сюда, чтобы добавить в очередь";
            if (page == 0 && ShortcutText()!="")
                return ShortcutText() + (Ui.English ? "    Open or collapse" : "    Открыть или свернуть");
            return Ui.English ? "Esc    Collapse" : "Esc    Свернуть";
        }

        // A system session can appear or disappear while this window is already open.
        // Leave the active draft, menu and unrelated pages alone.
        void AdoptSession(Track next)
        {
            bool changed = track.HasControl != next.HasControl;
            track = next;
            if (changed && open && !closed && !guard && !hasPopup &&
                ((page == 0 && !ClockInProgress) || (page == 12 && sub == 0)))
                Refresh(true);
        }

        static string MinuteText(int min)
        {
            return min + (Ui.English ? " min" : " мин");
        }

        Button VolumeButton()
        {
            var volume=IB("\uE767",Ui.Text("Щелчок — без звука, колесо — громкость"),()=>Volume(0),34,18);
            volume.PreviewMouseWheel+=(s,e)=>{Volume(e.Delta>0?3:-3);e.Handled=true;};
            return volume;
        }

        Button HomeLink(string code,string text,Action openPage)
        {
            return Hit(Row(Icon(code,17,accent),Gap(8),Label(text,13,fg,true)),openPage,146,40,card,text,10);
        }

        void HomeActions(Grid g)
        {
            bool showTrack=track.HasControl && !ClockInProgress;
            var panel=new Grid{Width=452,Height=148};
            Place(g,Pad(panel,19,Spotlight()),0,86);
            if (ClockInProgress) PulseCountdown(panel);
            else if (showTrack) PulseMusic(panel);
            else PulseReady(panel);
            int next=showTrack ? 1 : 12;
            Place(g,HomeLink(symbols[next],NavLabel(next),()=>ShowPage(next,true)),0,247);
            Place(g,HomeLink("\uE722",Ui.Text("Снимок"),Screenshot),153,247);
            Place(g,HomeLink(symbols[11],NavLabel(11),()=>ShowPage(11,true)),306,247);
        }

        void StartFromHome(int minutes)
        {
            if (guard || !open || page!=0 || ClockInProgress || drawer!=Drawer.Closed) return;
            cfg.Minutes=minutes;
            timer.Set(minutes*60);
            timer.Toggle(DateTime.UtcNow);
            PlayCue(Cue.Start);
            Save();
            if (CanCollapseTimer) CollapsePanel(false);
            else Refresh(true);
        }

        void EmptyPlayer(Grid g)
        {
            var badge=Pad(Icon("\uE8D6",24,accent),17,Tint(accent,.14));
            badge.Width=badge.Height=52;
            Place(g,badge,200,58);
            Place(g,Centered(Ui.English?"Play music":"Включи музыку",20,fg,452),0,121);
            var hint=Label(Ui.English?"Start playback in a browser or drop your audio files here.":
                "Включи трек в браузере или перетащи аудиофайлы сюда.",13,muted,false,452);
            hint.TextAlignment=TextAlignment.Center;
            Place(g,hint,0,155);
            string select=Ui.English?"Choose files":"Выбрать файлы";
            Place(g,Btn(select,SelectMusic,208,true,38),14,200);
            Place(g,Btn(Ui.English?"Audio sources":"Источники звука",()=>{sub=3;Refresh(true);},208,false,38),230,200);
        }
    }
}
