using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Windows.Forms;

namespace PulseDesktop
{
    // Всё изображение остаётся в памяти, пока пользователь сам не выберет PNG или буфер.
    internal sealed class Capture : Form
    {
        protected override CreateParams CreateParams
        {
            get
            {
                var options = base.CreateParams;
                options.ExStyle = Native.OverlayStyle(options.ExStyle);
                return options;
            }
        }

        readonly Bitmap screen;
        readonly Stack<Bitmap> history = new Stack<Bitmap>();
        readonly Panel controls = new Panel();
        readonly TextBox caption = new TextBox();
        readonly List<Button> modes = new List<Button>();
        readonly Color orange = Color.FromArgb(255, 139, 60);
        readonly Font textFont = new Font("Segoe UI", 17, FontStyle.Bold);
        Rectangle region;
        Point start, end;
        Bitmap result;
        bool tracking;
        int tool;
        static readonly string[] labels =
        {
            "Стрелка",
            "Маркер",
            "Размыть",
            "Текст",
            "Рамка"
        };
        public bool Saved { get; private set; }
        public Action CopyFailed;

        public static Bitmap Grab(Rectangle r)
        {
            var b = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppPArgb);
            try
            {
                using (var g = Graphics.FromImage(b))
                    g.CopyFromScreen(r.Location, Point.Empty, r.Size, CopyPixelOperation.SourceCopy);
                return b;
            }
            catch
            {
                b.Dispose();
                throw;
            }
        }

        public Capture(Screen source)
        {
            var r = source.Bounds;
            screen = Grab(r);
            Text = Ui.Text("Остров  ·  Выдели область");
            ShowInTaskbar = false;
            KeyPreview = true;
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = r;
            DoubleBuffered = true;
            TopMost = true;
            Cursor = Cursors.Cross;
            controls.BackColor = Color.FromArgb(26, 26, 31);
            controls.Cursor = Cursors.Default;
            controls.Visible = false;
            controls.Height = 79;
            controls.Width = Math.Min(744, r.Width);
            Controls.Add(controls);
            for (int a = 0; a < labels.Length; a++)
            {
                int id = a;
                modes.Add(ActionKey(Ui.Text(labels[a]), 8 + 82 * a, 6, 78, () => Choose(id)));
            }

            ActionKey(Ui.Text("Назад"), 420, 6, 72, Undo);
            ActionKey(Ui.Text("Копировать"), 496, 6, 114, CopyResult);
            ActionKey("PNG", 614, 6, 64, SaveAs);
            ActionKey("×", 682, 6, 50, Close);
            caption.Font = new Font("Segoe UI", 11);
            caption.BorderStyle = BorderStyle.FixedSingle;
            caption.SetBounds(10, 44, 354, 27);
            caption.BackColor = Color.FromArgb(42, 42, 46);
            caption.ForeColor = Color.White;
            controls.Controls.Add(caption);
            caption.Enter += (o, e) => Choose(3);
            var sample = new Label
            {
                Text = Ui.Text("Текст подписи      •      Esc закрыть      •      Ctrl+Z отменить"),
                AutoSize = true,
                Location = new Point(379, 50),
                ForeColor = Color.Gainsboro
            };
            controls.Controls.Add(sample);
            Choose(0);
            Shown += (o, e) =>
            {
                Bounds = r;
                Activate();
            };
            KeyDown += (o, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    Close();
                    e.Handled = true;
                }

                if (e.Control && (!caption.Focused || e.KeyCode == Keys.S))
                {
                    if (e.KeyCode == Keys.Z)
                        Undo();
                    else if (e.KeyCode == Keys.S)
                        SaveAs();
                    else if (e.KeyCode == Keys.C)
                        CopyResult();
                    else
                        return;
                    e.SuppressKeyPress = true;
                }
            };
        }

        Button ActionKey(string label, int x, int y, int width, Action run)
        {
            var b = new Button
            {
                Text = label,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(54, 54, 60),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            b.SetBounds(x, y, width, 31);
            b.Click += (o, e) => run();
            controls.Controls.Add(b);
            return b;
        }

        void Choose(int n)
        {
            tool = n;
            for (int i = 0; i < modes.Count; i++)
            {
                modes[i].BackColor = i == n ? orange : Color.FromArgb(54, 54, 60);
                modes[i].ForeColor = i == n ? Color.Black : Color.White;
            }

            if (n == 3 && !caption.Focused)
                caption.Focus();
        }

        internal static Rectangle Box(Point a, Point b)
        {
            return Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
        }

        Point Relative(Point p)
        {
            return new Point(p.X - region.X, p.Y - region.Y);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                if (result == null)
                    Close();
                else
                    Undo();
                return;
            }

            if (e.Button != MouseButtons.Left)
                return;
            if (result != null && !region.Contains(e.Location))
            {
                // Вне выделения можно передвинуть панель, если она закрыла нужную область.
                controls.Location = new Point(Math.Max(0, Math.Min(Width - controls.Width, e.X - controls.Width / 2)), Math.Max(0, Math.Min(Height - controls.Height, e.Y)));
                return;
            }

            if (result != null && tool == 3 && String.IsNullOrWhiteSpace(caption.Text))
            {
                caption.Focus();
                return;
            }

            tracking = true;
            CaptureMouse(true);
            start = end = e.Location;
            Invalidate();
        }

        void CaptureMouse(bool on)
        {
            base.Capture = on;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!tracking)
                return;
            end = e.Location;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!tracking)
                return;
            end = e.Location;
            tracking = false;
            CaptureMouse(false);
            if (result == null)
            {
                region = Rectangle.Intersect(Box(start, end), ClientRectangle);
                if (region.Width >= 8 && region.Height >= 8)
                {
                    result = screen.Clone(region, PixelFormat.Format32bppPArgb);
                    int x = Math.Max(0, Math.Min(Width - controls.Width, region.X));
                    int y = region.Bottom + 9 + controls.Height <= Height ? region.Bottom + 9 : Math.Max(0, region.Y - controls.Height - 9);
                    controls.Location = new Point(x, y);
                    controls.Visible = true;
                }
                else
                    region = Rectangle.Empty;
            }
            else if (start != end || tool == 3)
            {
                if (history.Count >= 8)
                {
                    var keep = history.ToArray();
                    history.Clear();
                    keep[keep.Length - 1].Dispose();
                    for (int i = keep.Length - 2; i >= 0; i--)
                        history.Push(keep[i]);
                }

                history.Push((Bitmap)result.Clone());
                using (var g = Graphics.FromImage(result))
                    DrawMark(g, Relative(start), Relative(end), false);
            }

            Invalidate();
        }

        void Undo()
        {
            if (history.Count < 1)
                return;
            result.Dispose();
            result = history.Pop();
            Invalidate();
        }

        internal static void Soften(Bitmap from, Graphics canvas, Rectangle box)
        {
            var r = Rectangle.Intersect(box, new Rectangle(Point.Empty, from.Size));
            if (r.Width < 2 || r.Height < 2)
                return;
            using (var small = new Bitmap(Math.Max(1, r.Width / 13), Math.Max(1, r.Height / 13)))
            {
                using (var g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(from, new Rectangle(Point.Empty, small.Size), r, GraphicsUnit.Pixel);
                }

                canvas.InterpolationMode = InterpolationMode.HighQualityBilinear;
                canvas.DrawImage(small, r);
            }
        }

        void DrawMark(Graphics g, Point a, Point b, bool preview)
        {
            if (result == null)
                return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = Box(a, b);
            using (var pen = new Pen(orange, 5))
            {
                switch (tool)
                {
                    case 0:
                        using (var tip = new AdjustableArrowCap(5, 6))
                        {
                            pen.CustomEndCap = tip;
                            g.DrawLine(pen, a, b);
                        }

                        break;
                    case 1:
                        using (var brush = new SolidBrush(Color.FromArgb(116, 255, 214, 56)))
                            g.FillRectangle(brush, rect);
                        break;
                    case 2:
                        if (preview)
                            g.DrawRectangle(pen, rect);
                        else
                            Soften(history.Peek(), g, rect);
                        break;
                    case 3:
                        SizeF s = g.MeasureString(caption.Text, textFont);
                        g.FillRectangle(Brushes.Black, a.X, a.Y, s.Width + 9, s.Height + 6);
                        g.DrawString(caption.Text, textFont, Brushes.White, a.X + 4, a.Y + 3);
                        break;
                    case 4:
                        g.DrawRectangle(pen, rect);
                        break;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.DrawImageUnscaled(screen, 0, 0);
            using (var fade = new SolidBrush(Color.FromArgb(132, 0, 0, 0)))
                g.FillRectangle(fade, ClientRectangle);
            Rectangle r = result == null && tracking ? Rectangle.Intersect(Box(start, end), ClientRectangle) : region;
            if (result != null)
            {
                g.DrawImageUnscaled(result, r.Location);
                if (tracking)
                {
                    var state = g.Save();
                    g.SetClip(r);
                    g.TranslateTransform(r.X, r.Y);
                    DrawMark(g, Relative(start), Relative(end), true);
                    g.Restore(state);
                }
            }
            else if (r.Width > 0 && r.Height > 0)
                g.DrawImage(screen, r, r, GraphicsUnit.Pixel);
            else
                g.DrawString(Ui.Text("Выдели область     •     Esc для отмены"), textFont, Brushes.White, 32, 28);
            if (r.Width > 0 && r.Height > 0)
                using (var pen = new Pen(orange, 2))
                    g.DrawRectangle(pen, r);
        }

        void CopyResult()
        {
            if (result == null)
                return;
            try
            {
                Clipboard.SetImage(result);
                Saved = true;
                Close();
            }
            catch
            {
                Text = Ui.Text("Буфер занят");
                if(CopyFailed!=null)CopyFailed();
            }
        }

        void SaveAs()
        {
            if (result == null)
                return;
            using (var dlg = new SaveFileDialog
            {
                FileName = "Island-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png",
                Filter = "PNG|*.png",
                OverwritePrompt = true
            }

            )
            {
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;
                try
                {
                    using (var stream = new FileStream(dlg.FileName, FileMode.CreateNew, FileAccess.Write))
                        result.Save(stream, ImageFormat.Png);
                    Saved = true;
                    Close();
                }
                catch
                {
                    MessageBox.Show(this, Ui.Text("Выбери другое имя или папку."), Ui.Text("Не удалось записать новый файл"));
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                textFont.Dispose();
                if (screen != null)
                    screen.Dispose();
                if (result != null)
                    result.Dispose();
                foreach (var b in history)
                    b.Dispose();
                history.Clear();
            }

            base.Dispose(disposing);
        }
    }
}
