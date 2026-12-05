using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DiskKeeper {
    sealed class RoundedButton : Button {
        public RoundedButton() {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.FromArgb(238, 247, 243);
            ForeColor = Color.FromArgb(14, 100, 83);
            Cursor = Cursors.Hand;
            UpdateShape();
        }

        internal static GraphicsPath Shape(Rectangle bounds) {
            var path = new GraphicsPath();
            int diameter = Math.Min(bounds.Width, bounds.Height);
            if (diameter < 2) { path.AddRectangle(bounds); return path; }
            int left = bounds.Left, right = bounds.Right - diameter;
            path.AddArc(left, bounds.Top, diameter, diameter, 90, 180);
            path.AddArc(right, bounds.Bottom - diameter, diameter, diameter, 270, 180);
            path.CloseFigure();
            return path;
        }

        void UpdateShape() {
            if (Width < 2 || Height < 2) return;
            using (var path = Shape(ClientRectangle)) {
                Region = new Region(path);
            }
        }

        protected override void OnSizeChanged(EventArgs e) {
            base.OnSizeChanged(e);
            UpdateShape();
        }

        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            if (Focused && ShowFocusCues && Enabled && Width > 12 && Height > 10) {
                var bounds = Rectangle.Inflate(ClientRectangle, -4, -3);
                using (var path = Shape(bounds))
                using (var pen = new Pen(ForeColor) { DashStyle = DashStyle.Dot }) {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.DrawPath(pen, path);
                }
            }
        }
    }
}