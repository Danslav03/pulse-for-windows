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
        static readonly string[] GlyphNames = {
            "home","timer","moon","activity","shelf","ideas","game","paint","settings","translate","calc","presets","music"
        };
        // Geometry is drawn in a 24-unit view box. Buttons keep a fixed centre when the page changes.
        static string StrokeData(string key)
        {
            switch(key)
            {
                case "\uE80F":return "M3 10 L10.6 3.8 Q12 2.5 13.4 3.8 L21 10 V18.8 Q21 21 18.8 21 H15 V14 H9 V21 H5.2 Q3 21 3 18.8 Z";
                case "\uE916":return "M12 5.2 A8 8 0 1 1 11.99 5.2 Z M10 2 H14 M18.2 7.8 L20 6 M12 13.2 L15.6 9.5";
                case "\uE708":return "M20.9 14.4 A9.2 9.2 0 1 1 9.6 3.1 A8.2 8.2 0 0 0 20.9 14.4 Z";
                case "\uE9D2":return "M4 20 V13 M10 20 V5 M16 20 V10 M22 20 V3";
                case "\uE8B7":return "M3 9 L5.3 4.8 Q5.8 4 7 4 H17 Q18.2 4 18.7 4.8 L21 9 V18 Q21 20 19 20 H5 Q3 20 3 18 Z M3 11 H8 L9.5 14 H14.5 L16 11 H21";
                case "\uE70B":return "M8.8 16.8 Q8.7 15.4 7 14 A7.2 7.2 0 1 1 17 14 Q15.3 15.4 15.2 16.8 Z M9.6 20 H14.4 M11 22 H13 M12 16 V12 L9.8 9.8 M12 12 L14.2 9.8";
                case "\uE7FC":return "M8 5.5 H16 Q19.9 5.5 20.8 10 L22 16 Q22 20.5 18.6 18.7 L15.3 15.4 H8.7 L5.4 18.7 Q2 20.5 2 16 L3.2 10 Q4.1 5.5 8 5.5 Z M6 10.6 H10 M8 8.7 V12.5 M15 11.5 H15.2 M17.5 9.3 H17.7";
                case "\uE790":return "M12 2.5 C6 2.5 2.5 6.7 2.5 12 A9.5 9.5 0 0 0 12 21.5 C16 21.5 11 15 15.5 15 H17.5 C24.8 15 21.8 2.5 12 2.5 Z M7.3 11.9 H7.6 M9 7.9 H9.3 M13.5 6.8 H13.8 M17 9.8 H17.3";
                case "\uE713":return "M9.6 2.6 H14.4 L15.1 5.1 L17.2 6.4 L19.7 5.8 L22 10 L20.1 12 L20.2 14 L21.5 15.4 L19.2 19.2 L16.7 18.6 L14.9 19.6 L14.3 21.6 H9.7 L9.1 19.6 L7.3 18.6 L4.8 19.2 L2.5 15.4 L3.8 14 L3.9 12 L2 10 L4.3 5.8 L6.8 6.4 L8.9 5.1 Z M12 8.6 A3.5 3.5 0 1 1 11.99 8.6 Z";
                case "\uE8A9":return "M4.6 3 H8.5 Q10 3 10 4.5 V8.5 Q10 10 8.5 10 H4.5 Q3 10 3 8.5 V4.5 Q3 3 4.6 3 Z M17.5 2.4 L21.6 6.5 L17.5 10.6 L13.4 6.5 Z M4.5 14 H8.5 Q10 14 10 15.5 V19.5 Q10 21 8.5 21 H4.5 Q3 21 3 19.5 V15.5 Q3 14 4.5 14 Z M17.5 14 A3.5 3.5 0 1 1 17.49 14 Z";
                case "\uE718":case "\uE77A":return "M13 3 L21 11 M14 4 L8 9 L5 9 L3 11 L13 21 L15 19 L15 16 L20 10 M8 16 L3 21";
                case "\uE921":return "M5 12 H19";
                case "\uE8BB":return "M5 5 L19 19 M19 5 L5 19";
                case "\uE8D6":return "M9 17 V6 L20 3 V14 M9 9 L20 6 M9 17 A3.2 2.8 0 1 1 8.99 17 Z M20 14 A3.2 2.8 0 1 1 19.99 14 Z";
                case "\uE710":return "M12 4 V20 M4 12 H20";
                case "\uE8C1":return "M2 5 H14 M8 2 V5 M12 5 Q10 13 3 17 M5 9 Q6 12 11 15 M12 21 L17 10 L22 21 M13.8 17.5 H20.2";
                case "\uE8EF":return "M6 2.5 H18 Q20 2.5 20 5 V19 Q20 21.5 18 21.5 H6 Q4 21.5 4 19 V5 Q4 2.5 6 2.5 Z M8 7 H16 M8 12 H8.2 M12 12 H12.2 M16 12 V17 M8 17 H8.2 M12 17 H12.2";
                case "\uE722":return "M4.5 7 H7 L9 4 H15 L17 7 H19.5 Q22 7 22 9.5 V17.5 Q22 20 19.5 20 H4.5 Q2 20 2 17.5 V9.5 Q2 7 4.5 7 Z M12 9 A4.2 4.2 0 1 1 11.99 9 Z";
                case "\uE767":return "M3 9 H7 L12 5 V19 L7 15 H3 Z M16 8.5 Q19 12 16 15.5 M19 5 Q25 12 19 19";
                case "\uE768":return "M6.5 3.8 L20 12 L6.5 20.2 Z";
                case "\uE769":return "M7 4 H9 V20 H7 Z M15 4 H17 V20 H15 Z";
                case "\uE892":return "M18 5 L7 12 L18 19 Z M5 5 V19";
                case "\uE893":return "M6 5 L17 12 L6 19 Z M19 5 V19";
                case "\uE8B1":return "M3 6 H5 C10 6 13 18 17 18 H21 M18 15 L21 18 L18 21 M3 18 H5 Q7.5 18 10 14 M14 10 Q16 6 18 6 H21 M18 3 L21 6 L18 9";
                case "\uE8EE":return "M3 11 V9 Q3 6 6 6 H20 M17 3 L20 6 L17 9 M21 13 V15 Q21 18 18 18 H4 M7 15 L4 18 L7 21";
                case "\uE9E9":return "M4 7 H7 M13 7 H20 M4 17 H11 M17 17 H20 M10 4 A3 3 0 1 1 9.99 4 Z M14 14 A3 3 0 1 1 13.99 14 Z";
                case "\uE962":return "M4 3 L21 13 L14 14 L12 21 Z";
                case "\uE915":return "M12 3 A9 9 0 1 1 11.99 3 Z M12 7 V12 L15.5 14";
                case "\uE715":case "\uEA8F":return "M4 17 H20 Q18 14 18 10 A6 6 0 0 0 6 10 Q6 14 4 17 Z M10 20 Q12 22 14 20 M12 4 V2";
                case "\uE717":return "M5 3 H8 L10 8 L8 11 Q9 14 13 16 L16 14 L21 16 V19 Q21 22 17 21 Q5 19 3 7 Q2 3 5 3 Z";
                case "\uE70D":return "M5.5 9 L12 15.5 L18.5 9";
                case "\uE70E":return "M5.5 15 L12 8.5 L18.5 15";
                case "\uE712":return "M4 12 H4.5 M11.75 12 H12.25 M19.5 12 H20";
                case "\uE76B":return "M15.5 5 L8.5 12 L15.5 19";
                case "\uE76C":return "M8.5 5 L15.5 12 L8.5 19";
                case "\uE72B":return "M21 12 H4 M11 5 L4 12 L11 19";
                case "\uE74A":return "M12 20 V4 M5 11 L12 4 L19 11";
                case "\uE74B":return "M12 4 V20 M5 13 L12 20 L19 13";
                case "\uE73E":return "M4 12 L9.5 18 L20 6";
                case "\uEA3A":return "M12 3 A9 9 0 1 1 11.99 3 Z";
                case "\uE77F":return "M9 5 H6 Q4 5 4 7 V19 Q4 21 6 21 H18 Q20 21 20 19 V7 Q20 5 18 5 H15 M9 3 H15 V7 H9 Z M8 12 H16 M8 16 H14";
                case "\uE8C8":return "M9 8 H19 Q21 8 21 10 V19 Q21 21 19 21 H10 Q8 21 8 19 V10 Q8 8 9 8 Z M15 5 V4 Q15 3 13 3 H5 Q3 3 3 5 V13 Q3 15 5 15";
                case "\uE8A7":return "M13 4 H20 V11 M20 4 L10 14 M9 5 H6 Q4 5 4 7 V18 Q4 20 6 20 H17 Q19 20 19 18 V15";
                case "\uE8A5":return "M5 3 H14 L20 9 V19 Q20 21 18 21 H6 Q4 21 4 19 V5 Q4 3 5 3 Z M14 3 V9 H20 M8 13 H15 M8 17 H13";
                case "\uE706":return "M12 7 A5 5 0 1 1 11.99 7 Z M12 1 V3 M12 21 V23 M1 12 H3 M21 12 H23 M4 4 L5.5 5.5 M18.5 18.5 L20 20 M4 20 L5.5 18.5 M18.5 5.5 L20 4";
                case "\uE753":case "\uE9C4":case "\uE9C8":return "M7 17 Q2 17 2 12 Q2 8 6 8 C9 0 18 4 18 9 Q22 9 22 13 Q22 17 18 17 H7 Z M8 20 L7 22 M16 20 L15 22";
                default:return "M3 12 H21 M12 3 V21";
            }
        }

        new FrameworkElement Icon(string code, double size = 16, Brush color = null)
        {
            var brush = color ?? fg;
            bool filled = code == "\uE768" || code == "\uE769" || code == "\uE892" || code == "\uE893";
            var vector = new System.Windows.Shapes.Path {
                Data=Geometry.Parse(StrokeData(code)), Stroke=brush, Fill=filled ? brush : null,
                StrokeThickness=code=="\uE712" ? 3.8 : filled ? 1.7 : 2.05, StrokeLineJoin=PenLineJoin.Round,
                StrokeStartLineCap=PenLineCap.Round, StrokeEndLineCap=PenLineCap.Round,
                UseLayoutRounding=false, Width=24, Height=24
            };
            var box=new Viewbox { Width=size, Height=size, Stretch=Stretch.Uniform, Child=vector,
                HorizontalAlignment=HorizontalAlignment.Center, VerticalAlignment=VerticalAlignment.Center, UseLayoutRounding=false};
            return box;
        }

        static BitmapImage presetSheet;
        FrameworkElement PresetImage(int index)
        {
            if(presetSheet==null)
            {
                using(var source=typeof(Island).Assembly.GetManifestResourceStream("Island.Presets.png"))
                {
                    var sheet = new BitmapImage();
                    sheet.BeginInit();sheet.CacheOption=BitmapCacheOption.OnLoad;
                    sheet.StreamSource=source;sheet.EndInit();sheet.Freeze();presetSheet=sheet;
                }
            }
            int[] dx={11,-6,1,6,-6,-2},dy={18,8,7,-10,-1,-13};
            var piece=new CroppedBitmap(presetSheet,new Int32Rect(512*(index%3)+20+dx[index],512*(index/3)+20+dy[index],472,472));
            piece.Freeze();
            var icon=new Image{Source=piece,Width=52,Height=52,Stretch=Stretch.Uniform,IsHitTestVisible=false};
            RenderOptions.SetBitmapScalingMode(icon,BitmapScalingMode.HighQuality);
            return icon;
        }
    }
}
