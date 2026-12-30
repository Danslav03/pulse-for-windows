using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PulseDesktop
{
    // One retained drawing for the outline and background. Only its geometry is animated.
    // The WPF compositor can move the edge without doing another Measure/Arrange of the UI.
    sealed class MotionPlate : FrameworkElement
    {
        internal readonly RectangleGeometry Shape = new RectangleGeometry();
        internal Brush Edge { get; private set; }
        Brush paper;
        bool shadow;
        static readonly Pen ambient = new Pen(new SolidColorBrush(Color.FromArgb(16, 0, 0, 0)), 4);
        static readonly Pen key = new Pen(new SolidColorBrush(Color.FromArgb(28, 0, 0, 0)), 2);
        static readonly TranslateTransform offset = new TranslateTransform(0, 1.5);
        static MotionPlate()
        {
            ambient.Freeze(); key.Freeze(); offset.Freeze();
        }

        internal void Paint(Brush fill, Brush rim, bool cast)
        {
            if (paper == fill && Edge == rim && shadow == cast) return;
            paper = fill;
            Edge = rim;
            shadow = cast;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (shadow)
            {
                dc.PushTransform(offset);
                dc.DrawGeometry(null, ambient, Shape);
                dc.DrawGeometry(null, key, Shape);
                dc.Pop();
            }
            dc.DrawGeometry(paper, Edge == null ? null : new Pen(Edge, 1), Shape);
        }
    }

    public partial class Island
    {
        readonly MotionPlate plate = new MotionPlate { IsHitTestVisible = false };
        readonly Grid layers = new Grid();
        readonly Grid pagesHost = new Grid();
        Canvas currentView, departing;
        double destinationRadius = -1;
        bool MotionEnabled
        {
            get { return (!check || testMotion) && cfg.Motion != 2 && !cfg.Eco && !guard; }
        }
        void ReleasePrevious()
        {
            if (departing == null) return;
            departing.BeginAnimation(OpacityProperty, null);
            pagesHost.Children.Remove(departing);
            departing = null;
        }
        // Only a fold retains the previous content briefly. New content is already fully
        // opaque behind it. The background, buttons and current page never fade from zero.
        void ShowContent(FrameworkElement content, double w, double h, bool fold)
        {
            double previousCoverage = departing == null ? 0 : departing.Opacity;
            ReleasePrevious();
            var before = currentView;
            currentView = new Canvas();
            var holder = new Grid { Width = w-2, Height = h-2 };
            holder.Children.Add(content);
            currentView.Children.Add(holder);
            pagesHost.Children.Insert(0,currentView);
            body = content;
            if (before == null) return;
            if (!fold || previousCoverage > .999)
            {
                pagesHost.Children.Remove(before);
                return;
            }

            // Keep the old frame anchored to the same edge even while the new layout is smaller.
            var old = (Grid)before.Children[0];
            Canvas.SetLeft(old, (w - 2 - old.Width) * AnchorX(shell.HorizontalAlignment));
            Canvas.SetTop(old, (h - 2 - old.Height) * AnchorY(shell.VerticalAlignment));
            before.IsHitTestVisible = false;
            before.Focusable = false;
            before.Background = paper;
            departing = before;
            double period = Math.Min(140, cfg.Speed * (open ? .48 : .38));
            double opacity = 1 - previousCoverage;
            var dissolve = new DoubleAnimation(opacity,0,TimeSpan.FromMilliseconds(period * Math.Sqrt(opacity)))
            {
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
                FillBehavior = FillBehavior.HoldEnd
            };
            dissolve.Completed += delegate { if (departing == before) ReleasePrevious(); };
            before.Opacity = opacity;
            before.BeginAnimation(OpacityProperty,dissolve);
        }
        static double AnchorX(HorizontalAlignment alignment)
        {
            return alignment == HorizontalAlignment.Left ? 0 : alignment == HorizontalAlignment.Right ? 1 : .5;
        }
        static double AnchorY(VerticalAlignment alignment)
        {
            return alignment == VerticalAlignment.Top ? 0 : alignment == VerticalAlignment.Bottom ? 1 : .5;
        }

        void SetOutline(double width, double height, double radius, bool instant)
        {
            var edge = plate.Shape;
            bool first = edge.Rect.IsEmpty;
            bool noMotion = !MotionEnabled;
            // Clicking a control during the reveal must neither replay it nor jump to the end.
            if (!first && width == shell.Width && height == shell.Height && radius == destinationRadius && !noMotion)
                return;
            var target = new Rect(-.5, -.5, width - 1, height - 1);
            // Read the displayed values before replacing the clocks, including mid-reversal.
            double fromRadius = first ? radius : edge.RadiusX;
            Rect from = first ? target : edge.Rect;
            from.X = target.X + (target.Width - from.Width) * AnchorX(shell.HorizontalAlignment);
            from.Y = target.Y + (target.Height - from.Height) * AnchorY(shell.VerticalAlignment);
            shell.Width = width;
            shell.Height = height;
            destinationRadius = radius;
            edge.Rect = target;
            edge.RadiusX = edge.RadiusY = radius;
            if (first || noMotion || instant || from == target)
            {
                edge.BeginAnimation(RectangleGeometry.RectProperty, null);
                edge.BeginAnimation(RectangleGeometry.RadiusXProperty, null);
                edge.BeginAnimation(RectangleGeometry.RadiusYProperty, null);
                return;
            }
            double distance = Math.Max(Math.Abs(target.Width - from.Width) / 374,
                                       Math.Abs(target.Height - from.Height) / 356);
            double proportion = Math.Max(.42, Math.Min(1, Math.Sqrt(distance)));
            double duration = cfg.Speed * (open ? 1 : .76) * proportion;
            var time = TimeSpan.FromMilliseconds(Math.Max(60, duration));
            // No timer, FPS cap, opacity animation, scale of text, or overshoot.
            IEasingFunction ease = cfg.Motion == 0
                ? (IEasingFunction)new CubicEase { EasingMode = EasingMode.EaseOut }
                : new SineEase { EasingMode = EasingMode.EaseInOut };
            var bounds = new RectAnimation(from, target, time)
                { EasingFunction = ease, FillBehavior = FillBehavior.Stop };
            var rounding = new DoubleAnimation(fromRadius, radius, time)
                { EasingFunction = ease, FillBehavior = FillBehavior.Stop };
            edge.BeginAnimation(RectangleGeometry.RectProperty, bounds);
            edge.BeginAnimation(RectangleGeometry.RadiusXProperty, rounding);
            edge.BeginAnimation(RectangleGeometry.RadiusYProperty, rounding);
        }

        void GrowSurface(double width)
        {
            if (width == lastW) return;
            lastW = width;
            if (currentView != null)
                ((Grid)currentView.Children[0]).Width = width - 2;
            SetOutline(width, lastH, destinationRadius, true);
        }

        void Switch(FrameworkElement content, double w, double h, bool instant = false)
        {
            bool sizeChanged = lastW != w || lastH != h;
            lastW = w;
            lastH = h;
            if (sizeChanged && (cfg.InTaskbar || cfg.Free)) Position();
            if (body != content)
            {
                bool fold = sizeChanged && MotionEnabled && !instant && !hasPopup &&
                            (body == pane || content == pane);
                ShowContent(content, w, h, fold);
            }
            else if (!MotionEnabled) ReleasePrevious();
            shell.Effect = null;
            plate.Paint(paper, cfg.Stroke ? outline : null, cfg.Shadow && !cfg.Eco);
            double radius = open ? cfg.Corner : hasPopup ? 17 : Math.Min(w, h) * .5;
            SetOutline(w, h, radius, instant);
        }
    }
}
