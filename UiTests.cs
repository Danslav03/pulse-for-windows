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
using WF=System.Windows.Forms;
using Color=System.Windows.Media.Color;
using Panel=System.Windows.Controls.Panel;
namespace PulseDesktop {
 public partial class Island {
        async Task VerifyUI21(Action<bool,string> expect,Action<string> shot,List<string> log)
        {
            int tested=0;
            var rnd=new Random(2121);
            int[][] displays={new[]{800,600},new[]{1024,768},new[]{1280,720},new[]{1920,1080},new[]{1920,1200},new[]{2560,1080},new[]{3440,1440},new[]{3840,2160},new[]{5120,1440},new[]{1080,1920}};
            foreach(var d in displays)
            foreach(int origin in new[]{-1,0,1})
            foreach(double scale in new[]{1,1.25,1.5,1.75,2,2.5})
            foreach(int shape in Enumerable.Range(0,7))
            {
                var physical=new System.Drawing.Rectangle(d[0]*origin,origin*34,d[0],d[1]);
                var area=new System.Drawing.Rectangle(physical.Left,physical.Top,d[0],d[1]-48);
                var state=new Look{Shape=shape,PillWidth=rnd.Next(120,421),PillHeight=rnd.Next(36,57),Size=rnd.Next(70,161)};
                var dim=CompactSize(state,physical);
                if(dim.Width<120||dim.Width>420||dim.Height<36||dim.Height>56)throw new Exception("Size limits");
                for(int spot=0;spot<12;spot++)
                {
                    bool corner=spot<4;
                    var point=corner?new Point(spot%2==0?area.Left:area.Right,spot<2?area.Top:area.Bottom):
                        new Point(area.Left+area.Width*(.2+.6*rnd.NextDouble()),area.Top+area.Height*(.2+.6*rnd.NextDouble()));
                    AnchorAfterDrag(state,area,point,new Size(120,40),scale);
                    if(corner&&(state.Free||state.LeftPct!=spot%2||state.Bottom!=(spot>=2)))throw new Exception("Wrong corner");
                    foreach(bool expanded in new[]{false,true})
                    {
                        double ww=expanded?W:dim.Width,hh=expanded?H:dim.Height;
                        var m=Locate(state,area,physical,scale,false,new System.Drawing.Point(),expanded,ww,hh);
                        double z=m.Scale*scale;
                        double x=m.X+z*(m.Side==0?(W+60-ww)/2:m.Side<0?30:W+30-ww);
                        double y=m.Y+z*(m.Row==0?(H+56-hh)/2:m.Row<0?8:H+48-hh);
                        if(x<area.Left-.05||y<area.Top-.05||x+z*ww>area.Right+.05||y+z*hh>area.Bottom+.05)throw new Exception("Placement at "+d[0]+" "+shape+" "+scale+" "+spot);
                        tested++;
                    }
                }
            }
            expect(tested==30240,"30,240 layouts incl. 10 resolutions, 6 scales and free/snap states");
            var user=new Options{Shape=6,PillWidth=-500,PillHeight=10000,Free=true,FreeY=2};
            user.Normalize();
            expect(user.PillWidth==120&&user.PillHeight==56&&user.FreeY==1,"clamp custom dimensions");
            AnchorAfterDrag(user,new System.Drawing.Rectangle(-1920,-34,1920,1032),new Point(-810,350),new Size(140,46),1);
            expect(user.Free&&Math.Abs(user.LeftPct-1110d/1920)<.00001&&Math.Abs(user.FreeY-384d/1032)<.00001,"retain free coordinates on left monitor");
            var db=new Vault(Path.Combine(report,"size"),false);
            expect(db.Save(user)&&db.Load().Free&&db.Load().PillWidth==120&&db.Load().PillHeight==56,"size and anchor persistence");
            MacPosition(user);expect(!user.Free&&!user.Bottom&&user.LeftPct==.5&&user.Screen==0&&!user.NoDrag,"reset to default top center");
            expect(MatchRatio(1600,1200)==0&&MatchRatio(1920,1200)==1&&MatchRatio(3840,2160)==2&&MatchRatio(2560,1080)==3&&MatchRatio(5120,1440)==4,"aspect selection");
            expect(presetSheet!=null&&presetSheet.PixelWidth==1536&&presetSheet.PixelHeight==1024,"embedded six-icon transparent PNG atlas");
            for(int i=0;i<6;i++)expect(((CroppedBitmap)((Image)PresetImage(i)).Source).PixelWidth==472,"preset pictogram "+i);
            var prior=new List<double>();
            for(int t=0;t<pages.Length;t++)
            {
                ShowPage(t,false);Refresh(true);stage.UpdateLayout();
                var centers=cfg.Shortcuts().Select(j=>FindAction(pane.Children[0],NavLabel(j))).Select(b=>b.TranslatePoint(new Point(b.ActualWidth/2,0),pane).X).ToList();
                if(t>0&&centers.Where((x,k)=>Math.Abs(prior[k]-x)>.1).Any())throw new Exception("Header shift "+t);
                for(int k=1;k<centers.Count;k++)if(Math.Abs(centers[k]-centers[k-1]-88)>.1)throw new Exception("Header pitch "+k);
                prior=centers;
            }
            expect(true,"13 pages consistent header centres");
            ShowPage(7,false);await TestPress("Размер");
            expect(sub==5,"open sizing page");
            foreach(string aspect in Ratios)await TestPress(aspect);
            await TestPress("Свой");expect(cfg.Shape==6&&cfg.PillWidth==256&&cfg.PillHeight==46,"custom inherits selected aspect");
            await TestPress("Сбросить размер");expect(cfg.Shape==0,"reset to display aspect");
            await TestPress("Место");await TestPress("Вернуть наверх по центру");
            expect(!open&&!cfg.Free&&!cfg.Bottom&&cfg.LeftPct==.5,"reset via UI");
            cfg.ShowMusic=false;cfg.ShowTimer=false;cfg.Shape=6;cfg.PillWidth=420;cfg.PillHeight=56;Small(true);shot("wide");
            expect(shell.ActualWidth==420&&shell.ActualHeight==56,"custom maximum rendered");
            cfg.PillWidth=120;cfg.PillHeight=36;Small(true);shot("thin");
            expect(shell.ActualWidth>=120&&shell.ActualHeight==36,"custom minimum rendered");
        }
    }
}
