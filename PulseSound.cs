using System;
using System.IO;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PulseDesktop
{
    internal enum Cue { Open, Close, Pin, Save, Shelf, Mode, Start, Pause, Finish, Reminder, Reject }

    // Deterministic two-voice resonators, with a damped strike and a soft attack.
    // The sample stream is created locally. No microphone, system mixer or downloaded assets.
    internal static class PulseSound
    {
        internal const int Rate=44100;
        internal static byte[] Render(Cue cue, int tone, int volume)
        {
            double length=.22;
            double[] f, at;
            switch(cue)
            {
                case Cue.Open: f=new[]{392.0,587.33}; at=new[]{0.0,.049}; length=.235; break;
                case Cue.Close: f=new[]{440.0,293.66}; at=new[]{0.0,.042}; length=.188; break;
                case Cue.Pin: f=new[]{659.26,493.88}; at=new[]{0.0,.038}; length=.152; break;
                case Cue.Save: f=new[]{587.33,880.0}; at=new[]{0.0,.081}; length=.342; break;
                case Cue.Shelf: f=new[]{293.66,440.0}; at=new[]{0.0,.057}; length=.255; break;
                case Cue.Mode: f=new[]{493.88,587.33,739.99}; at=new[]{0.0,.056,.11}; length=.34; break;
                case Cue.Start: f=new[]{329.63,493.88}; at=new[]{0.0,.073}; length=.3; break;
                case Cue.Pause: f=new[]{369.99,293.66}; at=new[]{0.0,.065}; length=.246;break;
                case Cue.Finish: f=new[]{392.0,493.88,587.33,783.99,987.77,783.99}; at=new[]{0.0,.137,.269,.435,.777,.946}; length=1.69; break;
                case Cue.Reminder: f=new[]{659.26,587.33,880.0}; at=new[]{0.0,.125,.301}; length=.87; break;
                default: f=new[]{329.63,277.18}; at=new[]{0.0,.086}; length=.278;break;
            }
            bool wood=tone==1;
            int samples=(int)(Rate*length),bytes=samples*2;
            double gain=Math.Max(0,Math.Min(100,volume))*.01;
            if(cue==Cue.Open||cue==Cue.Close)gain*=.61;
            var pcm=new double[samples];
            double peak=.01;
            for(int i=0;i<samples;i++)
            {
                double now=i/(double)Rate, sample=0;
                for(int j=0;j<f.Length;j++)
                {
                    double t=now-at[j];
                    if(t<0)continue;
                    double decay=(cue==Cue.Finish?.245:cue==Cue.Reminder?.147:.065)*(wood?.70:1);
                    double p=2*Math.PI*f[j]*(wood?.75:1)*(t+(wood?.00086:.00021)*(1-Math.Exp(-t*135)));
                    double core=Math.Sin(p)+.145*Math.Sin(p*2.002)*Math.Exp(-t*14);
                    double top=wood?.24*Math.Sin(p*3.67)*Math.Exp(-t*82):.17*Math.Sin(p*3.01)*Math.Exp(-t*12);
                    double env=(1-Math.Exp(-t*(wood?780:430)))*Math.Exp(-t/decay);
                    sample+=(core+top)*env*(j==0?.84:1);
                }
                double end=Math.Min(1,(samples-1-i)/(Rate*.032));
                pcm[i]=sample*end*end*(3-2*end);
                peak=Math.Max(peak,Math.Abs(pcm[i]));
            }
            using(var buf=new MemoryStream(bytes+44))
            using(var w=new BinaryWriter(buf))
            {
                w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(36+bytes);
                w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);
                w.Write(Rate);w.Write(Rate*2);w.Write((short)2);w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data"));w.Write(bytes);
                for(int i=0;i<samples;i++)w.Write((short)Math.Round(pcm[i]*gain*21300/peak));
                return buf.ToArray();
            }
        }
        // SND_MEMORY | SND_NODEFAULT. Keep the buffer pinned until playback returns on the worker.
        [DllImport("winmm.dll",EntryPoint="PlaySoundW",SetLastError=true)]
        internal static extern bool Play(byte[] wave,IntPtr module,uint flags);
    }

    public partial class Island
    {
        int cueToken;
        DateTime cueUntil=DateTime.MinValue;
        MediaPlayer externalBell;
        bool AllowCue(Cue which,bool preview)
        {
            if(guard||closed||conceal||quietUntil>DateTime.Now||cfg.EffectVolume<=0||!cfg.EffectsOn)return false;
            if(preview)return true;
            if(which==Cue.Finish)return cfg.PlaySignal;
            if(which==Cue.Reminder)return cfg.AlertSounds;
            if(which==Cue.Open||which==Cue.Close||which==Cue.Pin||which==Cue.Mode)return cfg.WindowSounds;
            return cfg.ActionSounds;
        }
        void SilenceCues()
        {
            Interlocked.Increment(ref cueToken);
            cueUntil=DateTime.MinValue;
            if(externalBell!=null){externalBell.Close();externalBell=null;}
            if(!check)PulseSound.Play(null,IntPtr.Zero,2);
        }
        void PlayCue(Cue which,bool preview=false)
        {
            if(check||!AllowCue(which,preview))return;
            bool alert=which==Cue.Finish||which==Cue.Reminder;
            if(!preview&&!alert&&(DateTime.UtcNow<cueUntil||externalBell!=null))return;
            if(!preview&&which==Cue.Reminder&&DateTime.UtcNow<cueUntil&&cueUntil>DateTime.UtcNow.AddMilliseconds(450))return;
            if(externalBell!=null){externalBell.Close();externalBell=null;}
            int tag=Interlocked.Increment(ref cueToken),volume=cfg.EffectVolume,tone=cfg.EffectTone;
            cueUntil=DateTime.UtcNow.AddMilliseconds(which==Cue.Finish?1700:which==Cue.Reminder?880:which==Cue.Open?100:230);
            if(which==Cue.Finish&&Native.IsLocalPath(cfg.Signal)&&
                System.IO.Path.GetExtension(cfg.Signal).Equals(".wav",StringComparison.OrdinalIgnoreCase)&&File.Exists(cfg.Signal))
            {
                try{
                    var custom=new MediaPlayer{Volume=volume*.01};
                    externalBell=custom;
                    custom.MediaEnded+=(s,e)=>{if(externalBell==custom){custom.Close();externalBell=null;}};
                    custom.MediaFailed+=(s,e)=>{if(externalBell==custom){
                        custom.Close();externalBell=null;RenderAndPlay(which,tone,volume,tag);
                    }};
                    custom.Open(new Uri(cfg.Signal,UriKind.Absolute));
                    custom.Play();return;
                }catch{if(externalBell!=null)externalBell.Close();externalBell=null;}
            }
            RenderAndPlay(which,tone,volume,tag);
        }
        void RenderAndPlay(Cue which,int tone,int volume,int tag)
        {
            ThreadPool.QueueUserWorkItem(delegate{
                try{
                    byte[] data=PulseSound.Render(which,tone,volume);
                    if(Volatile.Read(ref cueToken)==tag&&!PulseSound.Play(data,IntPtr.Zero,6))
                        Dispatcher.BeginInvoke(new Action(()=>{if(!closed&&tag==cueToken)Tell(Ui.English?"Check the audio output":"Проверь устройство вывода звука");}));
                }catch(Exception){/* An unavailable sound card must not interrupt the desktop. */}
            });
        }
        void SoundSettings(Grid g)
        {
            var list=Stack();
            string title=Ui.English?"Sound effects":"Звуковые эффекты";
            Add(list,Toggle(title,cfg.EffectsOn,v=>{cfg.EffectsOn=v;if(!v)SilenceCues();else PlayCue(Cue.Open,true);}),6);
            var volumeLine=new Grid{Width=424,Height=34};
            Place(volumeLine,Label(Ui.English?"Volume":"Громкость",13,fg,true),11,7);
            var value=Label(cfg.EffectVolume+"%",13,fg,true,47);value.TextAlignment=TextAlignment.Right;
            Place(volumeLine,value,364,7);
            var adjust=new Slider{Minimum=0,Maximum=100,Value=cfg.EffectVolume,TickFrequency=1,IsSnapToTickEnabled=true,
                SmallChange=2,LargeChange=10,IsMoveToPointEnabled=true,Height=24,Width=239,Foreground=accent,Background=card};
            adjust.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Slider'>
              <Grid Background='Transparent'>
               <Border Background='{TemplateBinding Background}' Height='5' CornerRadius='2.5'/>
               <Track x:Name='PART_Track' Focusable='False'>
                <Track.DecreaseRepeatButton><RepeatButton Background='{TemplateBinding Foreground}' Command='Slider.DecreaseLarge' Focusable='False'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Border Background='{TemplateBinding Background}' Margin='0,0,-8,0' Height='5' CornerRadius='2.5'/></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
                <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Focusable='False' Opacity='0'/></Track.IncreaseRepeatButton>
                <Track.Thumb><Thumb Width='18' Height='18' Background='{TemplateBinding Foreground}'><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Fill='{TemplateBinding Background}' Stroke='#44222222'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
               </Track>
              </Grid></ControlTemplate>");
            AutomationProperties.SetName(adjust,Ui.English?"Effect volume":"Громкость эффектов");
            adjust.ValueChanged+=(s,e)=>{
                cfg.EffectVolume=(int)Math.Round(adjust.Value);
                value.Text=cfg.EffectVolume+"%";
                if(cfg.EffectVolume==0)SilenceCues();
            };
            Action commit=()=>{Save();PlayCue(Cue.Save,true);};
            adjust.AddHandler(Mouse.PreviewMouseUpEvent,new MouseButtonEventHandler((s,e)=>{if(e.ChangedButton==MouseButton.Left)commit();}),true);
            adjust.PreviewKeyUp+=(s,e)=>{if(e.Key==Key.Left||e.Key==Key.Right||e.Key==Key.Up||e.Key==Key.Down||e.Key==Key.End||e.Key==Key.Home)commit();};
            adjust.LostKeyboardFocus+=(s,e)=>Save();
            Place(volumeLine,adjust,113,6);Add(list,volumeLine,6);
            Action<int> tone=i=>{cfg.EffectTone=i;Save();Refresh(true);PlayCue(Cue.Mode,true);};
            Add(list,Row(Btn(Ui.English?"Glass":"Стекло",()=>tone(0),126,cfg.EffectTone==0,33),Gap(7),
                Btn(Ui.English?"Wood":"Дерево",()=>tone(1),126,cfg.EffectTone==1,33),Gap(7),
                Btn(Ui.English?"Preview":"Послушать",()=>{
                    if(!AllowCue(Cue.Save,true))Tell(Ui.English?"Check volume, effects and Focus":"Проверь громкость, эффекты и фокус");
                    else PlayCue(Cue.Save,true);
                },158,false,33)),9);
            Add(list,CopyText(Ui.English?"Muted in Focus and during game protection. The player has its own volume.":
                "В фокусе и при игровой защите эффекты молчат. Громкость музыки настраивается отдельно.",12,418),9);
            Add(list,Toggle(Ui.English?"Open, close, pin and modes":"Открытие, сворачивание и режимы",cfg.WindowSounds,v=>cfg.WindowSounds=v),6);
            Add(list,Toggle(Ui.English?"Saves, shelf and timer controls":"Сохранение, полка и запуск таймера",cfg.ActionSounds,v=>cfg.ActionSounds=v),6);
            Add(list,Toggle(Ui.English?"Idea reminders":"Напоминания об идеях",cfg.AlertSounds,v=>cfg.AlertSounds=v),6);
            Add(list,Toggle(Ui.Text("Звук таймера"),cfg.PlaySignal,v=>{cfg.PlaySignal=v;if(!v)SilenceCues();}),8);
            Add(list,Label(String.IsNullOrWhiteSpace(cfg.Signal)?(Ui.English?"Built-in chime":"Встроенный сигнал"):System.IO.Path.GetFileName(cfg.Signal),12,muted,false,420));
            Add(list,Row(Btn(Ui.Text("Выбрать WAV"),()=>Browse(false),133),Gap(6),
                Btn(Ui.English?"Reset":"Сбросить",()=>{cfg.Signal="";SilenceCues();Save();Refresh(true);},122),Gap(6),
                Btn(Ui.English?"Play alarm":"Проба сигнала",()=>{if(AllowCue(Cue.Finish,true))PlayCue(Cue.Finish,true);else Tell(Ui.English?"Sound muted":"Звук отключён");},157)));
            Place(g,Scroll(list,452,246),0,45);
        }
    }
}
