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
using WF = System.Windows.Forms;
using Color = System.Windows.Media.Color;
using Panel = System.Windows.Controls.Panel;

namespace PulseDesktop
{
    public partial class Island
    {
        bool guard, hud, manual, summoned, nativeTest;
        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr hwnd);
        bool InHud
        {
            get
            {
                return guard ? hud : cfg.Game;
            }
        }

        DateTime restAt = DateTime.MinValue, leaveGame = DateTime.MinValue;
        System.Drawing.Point targetPoint;
        [DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr h, int index, int value);
        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr h, IntPtr pos, int x, int y, int w, int height, uint flags);
        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromPoint(System.Drawing.Point p, int flags);
        [DllImport("shcore.dll")]
        static extern int GetDpiForMonitor(IntPtr h, int kind, out uint x, out uint y);
        [DllImport("shell32.dll")]
        static extern int SHQueryUserNotificationState(out int mode);
        static double ScaleOf(WF.Screen screen)
        {
            try
            {
                uint x, y;
                if (GetDpiForMonitor(MonitorFromPoint(new System.Drawing.Point(screen.Bounds.X + 4, screen.Bounds.Y + 4), 2), 0, out x, out y) == 0 && x > 0)
                    return x / 96d;
            }
            catch
            {
            }

            return 1;
        }

        WF.Screen Display()
        {
            if (summoned && cfg.CallAt != 0)
                return WF.Screen.FromPoint(targetPoint);
            var all = WF.Screen.AllScreens;
            return cfg.Screen > 0 && cfg.Screen <= all.Length ? all[cfg.Screen - 1] : WF.Screen.PrimaryScreen;
        }

        static double Limit(double x, double a, double b)
        {
            return Math.Max(a, Math.Min(b, x));
        }

        struct Layout
        {
            public double X, Y, Scale;
            public int Side, Row;
        }

        static Layout Locate(Look view, System.Drawing.Rectangle r, System.Drawing.Rectangle physical, double dpi, bool temporary, System.Drawing.Point pointer, bool expanded, double activeW=W, double activeH=H)
        {
            double gap = Math.Min(view.Gap * dpi, Math.Min(r.Width, r.Height) * .15);
            double z = Math.Min(view.Size / 100d * dpi, Math.Min((r.Width - 2 * gap) / (W + 8d), (r.Height - 2 * gap) / (H + 15d)));
            double width = (W + 60) * z, height = (H + 56) * z;
            int side = view.LeftPct < .001 ? -1 : view.LeftPct > .999 ? 1 : 0;
            int row = view.Middle ? 0 : view.Bottom ? 1 : -1;
            double x = side < 0 ? r.Left + gap - 30 * z : side > 0 ? r.Right - gap - width + 30 * z : r.Left + (r.Width - width) * view.LeftPct;
            double y = row == 0 ? r.Top + (r.Height - height) / 2 : row > 0 ? r.Bottom - height - gap + 8 * z : r.Top + gap - 8 * z;
            if(view.Free)
            {
                side=row=0;
                double hw=Math.Min(activeW*z*.5+4,r.Width*.5);
                double hh=Math.Min(activeH*z*.5+4,r.Height*.5);
                x=Limit(r.X+view.LeftPct*r.Width,r.Left+hw,r.Right-hw)-width*.5;
                y=Limit(r.Y+view.FreeY*r.Height,r.Top+hh,r.Bottom-hh)-height*.5;
            }
            if (view.InTaskbar && row > 0 && side != 0 && !expanded && physical.Bottom - r.Bottom >= activeH * z)
            {
                y = r.Bottom + (physical.Bottom - r.Bottom) / 2d - height + (8 + activeH*.5) * z;
            }

            if (temporary && view.CallAt != 0)
            {
                side = row = 0;
                x = view.CallAt == 1 ? pointer.X - width / 2 : r.Left + (r.Width - width) / 2;
                y = view.CallAt == 1 ? pointer.Y - 94 * z : r.Top + (r.Height - height) / 2;
                x = Limit(x, r.Left - 26 * z, r.Right - width + 26 * z);
                y = Limit(y, r.Top - 24 * z, r.Bottom - height + 24 * z);
            }

            return new Layout
            {
                X = x,
                Y = y,
                Scale = z / dpi,
                Side = side,
                Row = row
            };
        }

        void Position()
        {
            if (handle == IntPtr.Zero || closed || dragging)
                return;
            var d = Display();
            double dpi = ScaleOf(d);
            var layout = Locate(cfg, d.WorkingArea, d.Bounds, dpi, summoned, targetPoint, open || hasPopup || InHud, lastW,lastH);
            zoom = check ? 1 : layout.Scale;
            var currentZoom = stage.LayoutTransform as ScaleTransform;
            if (currentZoom == null || currentZoom.ScaleX != zoom)
                stage.LayoutTransform = new ScaleTransform(zoom, zoom);
            Width = (W + 60) * zoom;
            Height = (H + 56) * zoom;
            shell.HorizontalAlignment = layout.Side < 0 ? HorizontalAlignment.Left : layout.Side > 0 ? HorizontalAlignment.Right : HorizontalAlignment.Center;
            shell.VerticalAlignment = layout.Row < 0 ? VerticalAlignment.Top : layout.Row > 0 ? VerticalAlignment.Bottom : VerticalAlignment.Center;
            shell.Margin = new Thickness(30, 8, 30, 8);
            Topmost = cfg.AlwaysTop && !check;
            if (check)
                return;
            SetWindowPos(handle, IntPtr.Zero, (int)Math.Round(layout.X), (int)Math.Round(layout.Y), (int)Math.Round(Width * dpi), (int)Math.Round(Height * dpi), 0x14);
        }

        void ChangeMonitor(int delta)
        {
            int n = WF.Screen.AllScreens.Length + 1;
            cfg.Screen = (cfg.Screen + n + delta) % n;
            summoned = false;
            Position();
            Save();
            if (open)
                Refresh(true);
        }

        void Wake()
        {
            if (!IsVisible && !guard && !conceal && (!check || nativeTest))
            {
                int previous = GetWindowLong(handle, -20);
                SetWindowLong(handle, -20, previous | 0x08000000);
                try
                {
                    Show();
                    Position();
                }
                finally
                {
                    SetWindowLong(handle, -20, previous);
                }

            }
        }

        void Summon()
        {
            if (guard)
                return;
            if (open)
            {
                HidePanel();
                return;
            }

            targetPoint = WF.Cursor.Position;
            summoned = cfg.CallAt != 0;
            Position();
            ShowPage(0, true);
        }

        static bool Near(Look view, System.Drawing.Rectangle area, System.Drawing.Point p, double scale)
        {
            if (!area.Contains(p))
                return false;
            int edge = view.Trigger;
            if(view.Free)return Math.Abs(p.X-area.Left-view.LeftPct*area.Width)<=Math.Max(105,edge)*scale &&
                Math.Abs(p.Y-area.Top-view.FreeY*area.Height)<=(edge+view.Gap)*scale;
            double x = view.LeftPct == 0 ? area.Left + (view.Gap + 54) * scale : view.LeftPct == 1 ? area.Right - (view.Gap + 54) * scale : area.Left + area.Width * view.LeftPct;
            double y = view.Middle ? area.Top + area.Height / 2 : view.Bottom ? area.Bottom - view.Gap * scale : area.Top + view.Gap * scale;
            return Math.Abs(p.X - x) <= Math.Max(105, edge) * scale && Math.Abs(p.Y - y) <= (edge + view.Gap) * scale;
        }

        bool nearLatch;
        // Loaded may run inside WPF's initial Show, before the HWND becomes visible.
        // Let Show complete before Hide so WPF and Win32 keep identical visibility.
        void HideOverlay()
        {
            if (IsVisible && !IsWindowVisible(handle))
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (closed) return;
                    if (guard && (!hud || conceal)) Hide();
                    else if (!guard) VisibilityTick();
                }), DispatcherPriority.Send);
                return;
            }
            Hide();
        }
        void VisibilityTick()
        {
            if (shooting || guard || conceal || closed || open || hasPopup || dragging || (check && !nativeTest))
                return;
            if (cfg.VisibilityMode == 0)
            {
                Wake();
                return;
            }

            var sc = Display();
            var pt = WF.Cursor.Position;
            bool near = cfg.VisibilityMode == 1 && Near(cfg, sc.WorkingArea, pt, ScaleOf(sc));
            if (!near)
                nearLatch = false;
            if (near && !nearLatch && Mouse.LeftButton != MouseButtonState.Pressed)
            {
                nearLatch = true;
                Wake();
                restAt = DateTime.Now.AddMilliseconds(1200);
                if (cfg.Hover)
                    ShowPage(0, false);
            }

            if (IsVisible && (!near || cfg.VisibilityMode == 2) && (!shell.IsMouseOver || cfg.VisibilityMode == 2) && DateTime.Now >= restAt)
            {
                hover.Stop();
                HideOverlay();
            }
        }

        static bool Listed(string names, string proc)
        {
            if (String.IsNullOrWhiteSpace(proc))
                return false;
            return Regex.Split(names ?? "", @"[;,\r\n]").Any(x => String.Equals(Regex.Replace(x.Trim(), @"(?i)\.exe$", ""), proc, StringComparison.OrdinalIgnoreCase));
        }

        IntPtr gameHwnd;
        string gameName;
        void WatchGame()
        {
            if (studio || closed)
                return;
            bool active = manual;
            if (cfg.AutoHide)
            {
                IntPtr focus = Native.GetForegroundWindow();
                if (focus == IntPtr.Zero && !manual)
                    return;
                if (focus != handle && (activeCapture == null || focus != activeCapture.Handle))
                {
                    if (focus != gameHwnd)
                    {
                        gameName = Native.Active(focus);
                        gameHwnd = focus;
                    }

                    int state;
                    active |= Listed(cfg.Games, gameName) || Native.Full(focus) || (SHQueryUserNotificationState(out state) == 0 && state == 3);
                }
            }

            if (active)
                leaveGame = DateTime.Now.AddMilliseconds(450);
            if (active || DateTime.Now >= leaveGame)
                Protect(active, active && cfg.AutoHud);
        }

        void Protect(bool on, bool passive)
        {
            if (guard == on && hud == passive)
                return;
            guard = on;
            if(on)SilenceCues();
            hud = passive;
            hover.Stop();
            dragging = false;
            if (Mouse.Captured != null)
                Mouse.Capture(null);
            if (on)
            {
                if (activeCapture != null)
                    activeCapture.Close();
                Unregister();
                if (tray != null)
                    tray.Text = Title + " • Защита в игре";
                drawer = Drawer.Closed;
                pin = open = hasPopup = typing = summoned = false;
                bindId = -1;
                popup = null;
                lastBreak = gameStart = DateTime.Now;
                if (cfg.Measure)
                    samples = new Frames();
                shell.IsHitTestVisible = false;
                shell.AllowDrop = false;
                shell.Visibility = passive && !conceal ? Visibility.Visible : Visibility.Hidden;
                SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 0x08000020);
                if (passive && !conceal)
                {
                    Small(true);
                    Position();
                    if ((!check || nativeTest) && !IsVisible)
                        Show();
                }
                else if (!check || nativeTest)
                    HideOverlay();
            }
            else
            {
                if ((!check || nativeTest) && IsVisible)
                    Hide();
                SetWindowLong(handle, -20, GetWindowLong(handle, -20) & ~0x08000020);
                shell.IsHitTestVisible = true;
                shell.AllowDrop = true;
                shell.Visibility = Visibility.Visible;
                blockHover = true;
                Small(true);
                Position();
                Register();
                VisibilityTick();
                blockHover = shell.IsMouseOver;
            }
        }
    }
}
