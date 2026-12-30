using System;
using System.IO;
using System.Linq;
using System.Windows.Controls;
namespace PulseDesktop {
 public partial class Island {
  void VerifyPulse(Action<bool,string> expect,Action<string> shot){
   var quiet=quietUntil;quietUntil=DateTime.MinValue;
   bool driver=PulseSound.Play(PulseSound.Render(Cue.Pin,0,0),IntPtr.Zero,6);
   File.WriteAllText(Path.Combine(report,"wave-output.txt"),driver?"Silent PCM buffer accepted by Windows":"No audio endpoint");
   bool fx=cfg.EffectsOn, ui=cfg.WindowSounds,actions=cfg.ActionSounds,alarm=cfg.PlaySignal,remind=cfg.AlertSounds;
   int tone=cfg.EffectTone,level=cfg.EffectVolume;
   cfg.EffectsOn=cfg.WindowSounds=cfg.ActionSounds=cfg.PlaySignal=cfg.AlertSounds=true;
   cfg.EffectVolume=32;cfg.EffectTone=0;
   using(var icon=System.Drawing.Icon.ExtractAssociatedIcon(typeof(Island).Assembly.Location))
    expect(icon!=null && icon.Width>=16,"application and tray icon is available");
   var directory=Path.Combine(report,"sounds");Directory.CreateDirectory(directory);
   foreach(Cue c in Enum.GetValues(typeof(Cue))){
    byte[] first=null;
    for(int t=0;t<2;t++){
      var wave=PulseSound.Render(c,t,100);
      File.WriteAllBytes(Path.Combine(directory,(t==0?"glass":"wood")+"-"+c+".wav"),wave);
      int max=0;
      for(int i=44;i<wave.Length;i+=2)max=Math.Max(max,Math.Abs((int)BitConverter.ToInt16(wave,i)));
      expect(BitConverter.ToInt32(wave,24)==44100&&BitConverter.ToInt32(wave,40)==wave.Length-44&&max<=21300&&max>=10000&&
         BitConverter.ToInt16(wave,44)==0&&BitConverter.ToInt16(wave,wave.Length-2)==0,"PCM "+c+" "+t+" usable peak and zero endpoints");
      if(first!=null)expect(!first.SequenceEqual(wave),"different timbres "+c);
      first=wave;
    }
   }
   expect(PulseSound.Render(Cue.Save,0,0).Skip(44).All(b=>b==0),"digital silence at volume 0");
   expect(AllowCue(Cue.Start,false)&&AllowCue(Cue.Open,false)&&AllowCue(Cue.Reminder,false),"independent defaults");
   cfg.ActionSounds=false;expect(!AllowCue(Cue.Start,false)&&AllowCue(Cue.Open,false),"mute saves and timer controls only");
   cfg.WindowSounds=false;expect(!AllowCue(Cue.Pin,false)&&AllowCue(Cue.Finish,false),"muted window cues leave timer available");
   cfg.AlertSounds=false;expect(!AllowCue(Cue.Reminder,false)&&AllowCue(Cue.Finish,false),"reminders can be muted alone");
   cfg.PlaySignal=false;expect(!AllowCue(Cue.Finish,false),"old timer opt out retained");
   cfg.EffectsOn=false;expect(!AllowCue(Cue.Save,true),"master mute blocks preview");
   cfg.EffectsOn=cfg.WindowSounds=cfg.ActionSounds=cfg.PlaySignal=cfg.AlertSounds=true;
   guard=true;expect(!AllowCue(Cue.Open,true)&&!AllowCue(Cue.Finish,false),"game suppresses audio");guard=false;
   quietUntil=DateTime.Now.AddSeconds(90);expect(!AllowCue(Cue.Start,false)&&!AllowCue(Cue.Save,true)&&!AllowCue(Cue.Finish,false),"Focus suppresses all built-in cues");quietUntil=DateTime.MinValue;
   var prefs=new Options{EffectTone=1,EffectVolume=26,WindowSounds=false,PlaySignal=false};
   var copy=new Vault(Path.Combine(report,"effects"),false);copy.Save(prefs);
   var reread=copy.Load();
   expect(reread.EffectTone==1&&reread.EffectVolume==26&&!reread.WindowSounds&&!reread.PlaySignal,"timbre, volume and choices survive restart");
   var legacy=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Options>("{\"PlaySignal\":false,\"Minutes\":32}");
   legacy.Normalize();expect(!legacy.PlaySignal&&legacy.Minutes==32&&legacy.EffectVolume==32&&legacy.EffectsOn,"upgrade preferences preserved");
   prefs.EffectTone=-2;prefs.EffectVolume=177;prefs.Normalize();
   expect(prefs.EffectTone==0&&prefs.EffectVolume==100,"clamp effect settings");
   until=DateTime.MinValue;ShowPage(0,false);SetDrawer(Drawer.Sections);stage.UpdateLayout();
   var quick=FindAction(pane,"Звуки");
   expect(quick!=null,"sound control is visible in the menu");
   quick.RaiseEvent(new System.Windows.RoutedEventArgs(Button.ClickEvent));
   expect(page==8&&sub==4&&drawer==Drawer.Closed,"menu opens sound settings directly");
   shot("pulse-sounds");
   var control=Rendered<Slider>(pane).First();
   control.Value=0;expect(!AllowCue(Cue.Mode,true)&&cfg.EffectVolume==0,"live slider mutes all effects");
   control.Value=37;expect(AllowCue(Cue.Mode,true)&&cfg.EffectVolume==37,"live slider restores preview");
   FindAction(pane,"Дерево").RaiseEvent(new System.Windows.RoutedEventArgs(Button.ClickEvent));
   expect(cfg.EffectTone==1,"select wood from the settings UI");
   stage.UpdateLayout();shell.UpdateLayout();
   var master=FindAction(pane,"Звуковые эффекты");
   expect(master!=null,"sound panel remains after switching tone");
   master.RaiseEvent(new System.Windows.RoutedEventArgs(Button.ClickEvent));
   expect(!cfg.EffectsOn,"toggle all cues from the settings UI");
   stage.UpdateLayout();
   var soundPanel=Rendered<ScrollViewer>(pane).First();
   soundPanel.ScrollToEnd();stage.UpdateLayout();shot("pulse-detail");
   cfg.EffectsOn=fx;cfg.WindowSounds=ui;cfg.ActionSounds=actions;cfg.PlaySignal=alarm;cfg.AlertSounds=remind;
   cfg.EffectTone=tone;cfg.EffectVolume=level;quietUntil=quiet;until=DateTime.MinValue;
  }
 }
}
