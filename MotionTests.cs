using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;

namespace PulseDesktop
{
    public partial class Island
    {
        int SnapshotEdge(string filename)
        {
            stage.UpdateLayout();
            int w = (int)stage.ActualWidth, h = (int)stage.ActualHeight;
            var image = new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            image.Render(stage);
            var pixels = new byte[4*w*h];
            image.CopyPixels(pixels,4*w,0);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using(var output = File.Create(Path.Combine(report,filename+".png"))) encoder.Save(output);
            int row = 19, solid = 0;
            for(int x = 0; x < w; x++)
                if (pixels[(w*row+x)*4+3]>200) solid++;
            return solid;
        }

        async Task VerifyMotion(Action<bool,string> expect, Action<string> shot, List<string> log)
        {
            testMotion = false;
            HidePanel();
            new Look().CopyTo(cfg); cfg.Normalize(); cfg.DefaultPanel();
            track = new Track(); timer.Set(1500); quietUntil = until = DateTime.MinValue;
            access = download = batteries = "";
            cfg.EffectsOn = false;
            actualKey = "Ctrl+Alt+I";
            Apply(); Small(true); shot("minimal-clock");
            var texts = Rendered<TextBlock>(mini).ToList();
            expect(texts.Count == 1 && texts[0].Text == Clock() && !Rendered<Image>(mini).Any(),
                   "idle clock contains only time, no initial, weekday or rule");
            expect(shell.Width == 120 && shell.Height == 36 && plate.Shape.Rect.Width == 119,
                   "compact automatic clock on wide displays");
            expect(Spotlight() is SolidColorBrush && paper is SolidColorBrush, "flat surfaces");
            testMotion = true;
            ShowPage(0, false);
            var original = pane;
            var footer = foot;
            var outlineShape = plate.Shape;
            await Task.Delay(390);
            shot("minimal-home");
            expect(plate.Shape.Rect.Width == W-1 && plate.Shape.Rect.Height == H-1,
                   "reveal ends on an aligned edge");
            bool stable = true;
            for (int i=0; i<10; i++)
            {
                foreach(string caption in new [] { "Полка", "Идеи", "Главная", "Ещё", "Ещё" })
                {
                    var item = FindAction(pane,caption);
                    if (item == null) throw new Exception("Test control missing " + caption);
                    item.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    stage.UpdateLayout();
                    stable &= body==original && pane==original && foot==footer && pagesHost.Clip==outlineShape && pagesHost.Children.Count==1 &&
                              !shell.HasAnimatedProperties && !pane.HasAnimatedProperties &&
                              shell.Opacity == 1 && body.Opacity == 1 &&
                              outlineShape.Rect.Width == W-1 && outlineShape.Rect.Height == H-1;
                }
            }
            expect(stable, "50 real command clicks keep one frame, full opacity and the same bounds");
            ShowPage(1,false);
            var bar = ((Grid)pane.Children[0]).Children[0];
            await TestPress("Секундомер");
            expect(((Grid)pane.Children[0]).Children[0]==bar && body==original, "subtab retains header and panel");
            await TestPress("Таймер");
            HidePanel();
            await Task.Delay(55);
            var mid = outlineShape.Rect;
            expect((departing != null && !departing.IsHitTestVisible) || mid.Width <= 171, "departing page cannot intercept input");
            var coverage = SnapshotEdge("motion-close");
            expect(Math.Abs(coverage-mid.Width)<14, "painted closing surface matches the actual edge past compact bounds");
            ShowPage(0,false);
            expect(Math.Abs(mid.Width-outlineShape.Rect.Width)<.1, "mid-flight reversal starts at displayed width");
            await Task.Delay(44);
            var expanding = outlineShape.Rect;
            coverage = SnapshotEdge("motion-reveal");
            expect(Math.Abs(coverage-expanding.Width)<14, "painted opening surface matches the actual edge");
            await Task.Delay(370);
            HidePanel();
            await Task.Delay(350);
            expect(departing==null && pagesHost.Children.Count==1, "old content released as soon as the fold finishes");
            var stamps=new List<double>();
            var widths=new List<double>();
            var elapsed = new Stopwatch();
            TimeSpan last = TimeSpan.MinValue;
            EventHandler record = (sender,e) =>
            {
                TimeSpan time = ((RenderingEventArgs)e).RenderingTime;
                if(time==last) return;
                last=time;
                stamps.Add(elapsed.Elapsed.TotalMilliseconds);
                widths.Add(outlineShape.Rect.Width+1);
            };
            bool monotone = true;
            int moving = 0;
            var intervals = new List<double>();
            for(int i=0; i<6; i++)
            {
                bool opening = (i%2)==0;
                stamps.Clear(); widths.Clear();
                if (opening) ShowPage(0,false); else HidePanel();
                stage.UpdateLayout();
                elapsed.Restart();
                CompositionTarget.Rendering += record;
                try { await Task.Delay(cfg.Speed + 95); }
                finally { CompositionTarget.Rendering -= record; elapsed.Stop(); }
                var path=Path.Combine(report,"edge-"+i+".csv");
                using(var output = new StreamWriter(path))
                {
                    output.WriteLine("elapsed_ms,width_dip");
                    for(int j=0; j<widths.Count; j++)
                    {
                        output.WriteLine(String.Format(CultureInfo.InvariantCulture,"{0:0.000},{1:0.000}",stamps[j],widths[j]));
                        monotone &= widths[j]>=119.99 && widths[j]<=W+.01;
                        if(j==0 || Math.Abs(widths[j]-widths[j-1])<.0001) continue;
                        monotone &= opening ? widths[j]>=widths[j-1] : widths[j]<=widths[j-1];
                        intervals.Add(stamps[j]-stamps[j-1]); moving++;
                    }
                }
            }
            expect(monotone && moving>6, "sampled transitions stay within their bounds and never bounce back");
            if(moving>0)
            {
                intervals.Sort();
                log.Add(String.Format(CultureInfo.InvariantCulture,
                    "WPF render callbacks during movement, offscreen, tier {0}, changed steps {1}, median {2:0.00} ms p95 {3:0.00} ms",
                    RenderCapability.Tier>>16, moving, intervals[moving/2], intervals[(int)(moving*.95)]));
            }
            expect(pagesHost.Children.Count==1 && departing==null, "repeated folds keep a single active view");
            cfg.Motion = 2; ShowPage(0,false);
            expect(outlineShape.Rect.Height==H-1 && !shell.HasAnimatedProperties, "disabled motion takes effect immediately");
            cfg.Motion = 0; cfg.Eco = true; HidePanel();
            expect(outlineShape.Rect.Width==119, "power saver skips geometry clocks");
            cfg.Eco = false;
            testMotion = false;
        }
    }
}
