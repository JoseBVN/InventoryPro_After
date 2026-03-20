using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace InventoryPro_After
{
    // ── Rounded, flat button with hover/press states ──────────────────────────
    public class FlatButton : Control
    {
        public enum ButtonStyle { Primary, Ghost, Danger }

        private ButtonStyle _style = ButtonStyle.Primary;
        private bool _hovered, _pressed;

        // Colour palette (matches the form's design tokens)
        private static readonly Color Accent      = Color.FromArgb(74, 142, 245);
        private static readonly Color AccentHover = Color.FromArgb(90, 158, 255);
        private static readonly Color SurfaceBorder = Color.FromArgb(50, 255, 255, 255);
        private static readonly Color GhostHover  = Color.FromArgb(15, 255, 255, 255);
        private static readonly Color DangerColor = Color.FromArgb(245, 90, 90);

        public ButtonStyle Style
        {
            get => _style;
            set { _style = value; Invalidate(); }
        }

        public FlatButton()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font   = new Font("Segoe UI", 9f, FontStyle.Regular);
            Size   = new Size(90, 30);
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true;  Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)  { _pressed = true;  Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp  (MouseEventArgs e)  { _pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var rect = new RectangleF(0, 0, Width - 1, Height - 1);
            float radius = 5f;
            using var path = RoundedRect(rect, radius);

            // Fill
            Color fill;
            if (_style == ButtonStyle.Primary)
                fill = _pressed ? Accent : _hovered ? AccentHover : Accent;
            else if (_style == ButtonStyle.Danger)
                fill = _pressed ? Color.FromArgb(200, 70, 70) : _hovered ? DangerColor : Color.FromArgb(180, 60, 60);
            else
                fill = _hovered ? GhostHover : Color.Transparent;

            using (var brush = new SolidBrush(fill))
                g.FillPath(brush, path);

            // Border (Ghost only)
            if (_style == ButtonStyle.Ghost)
            {
                using var pen = new Pen(SurfaceBorder, 1f);
                g.DrawPath(pen, path);
            }

            // Scale on press
            var textRect = _pressed
                ? new Rectangle(1, 1, Width - 2, Height - 2)
                : ClientRectangle;

            // Text
            Color textColor = _style == ButtonStyle.Ghost
                ? Color.FromArgb(180, 200, 220)
                : Color.White;

            TextRenderer.DrawText(g, Text, Font, textRect, textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine);
        }

        private static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // ── Sidebar nav item — active indicator + hover ────────────────────────────
    public class NavItem : Control
    {
        private bool _active, _hovered;
        private static readonly Color ActiveBg     = Color.FromArgb(20, 74, 142, 245);
        private static readonly Color ActiveBar    = Color.FromArgb(74, 142, 245);
        private static readonly Color ActiveText   = Color.FromArgb(74, 142, 245);
        private static readonly Color HoverBg      = Color.FromArgb(10, 255, 255, 255);
        private static readonly Color DefaultText  = Color.FromArgb(122, 144, 168);

        public string Icon { get; set; } = "";

        public bool Active
        {
            get => _active;
            set { _active = value; Invalidate(); }
        }

        public int BadgeCount { get; set; } = 0;

        public NavItem()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
            Font   = new Font("Segoe UI", 9.5f);
            Height = 36;
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true;  Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Background
            if (_active)
                e.Graphics.FillRectangle(new SolidBrush(ActiveBg), ClientRectangle);
            else if (_hovered)
                e.Graphics.FillRectangle(new SolidBrush(HoverBg), ClientRectangle);

            // Active left bar
            if (_active)
                e.Graphics.FillRectangle(new SolidBrush(ActiveBar), 0, 0, 2, Height);

            Color textColor = _active ? ActiveText : DefaultText;

            // Icon
            if (!string.IsNullOrEmpty(Icon))
                TextRenderer.DrawText(g, Icon, new Font("Segoe UI", 10f), new Rectangle(14, 0, 20, Height),
                    textColor, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

            // Label
            TextRenderer.DrawText(g, Text, Font, new Rectangle(38, 0, Width - 70, Height),
                textColor, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

            // Badge
            if (BadgeCount > 0)
            {
                string badge = BadgeCount.ToString();
                var badgeFont = new Font("Segoe UI", 8f, FontStyle.Bold);
                var badgeSize = TextRenderer.MeasureText(badge, badgeFont);
                int bw = badgeSize.Width + 10, bh = 16;
                int bx = Width - bw - 10, by = (Height - bh) / 2;
                using var badgePath = RoundedRect(new RectangleF(bx, by, bw, bh), 8);
                g.FillPath(new SolidBrush(Color.FromArgb(40, 245, 90, 90)), badgePath);
                TextRenderer.DrawText(g, badge, badgeFont,
                    new Rectangle(bx, by, bw, bh),
                    Color.FromArgb(245, 90, 90),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        private static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // ── Stat summary card ──────────────────────────────────────────────────────
    public class StatCard : Control
    {
        public string LabelText { get; set; } = "Label";
        public string ValueText { get; set; } = "0";
        public string SubText   { get; set; } = "";
        public Color  ValueColor { get; set; } = Color.FromArgb(232, 238, 247);

        private static readonly Color CardBg     = Color.FromArgb(26, 37, 53);
        private static readonly Color BorderColor = Color.FromArgb(15, 255, 255, 255);

        public StatCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using var path = RoundedRect(new RectangleF(0, 0, Width - 1, Height - 1), 8);
            g.FillPath(new SolidBrush(CardBg), path);
            g.DrawPath(new Pen(BorderColor, 1), path);

            var labelFont = new Font("Segoe UI", 8.5f);
            var valueFont = new Font("Segoe UI", 16f, FontStyle.Bold);
            var subFont   = new Font("Segoe UI", 7.5f);

            TextRenderer.DrawText(g, LabelText, labelFont, new Rectangle(12, 10, Width, 16),
                Color.FromArgb(74, 94, 114), TextFormatFlags.Left);
            TextRenderer.DrawText(g, ValueText, valueFont, new Rectangle(10, 24, Width, 28),
                ValueColor, TextFormatFlags.Left);
            TextRenderer.DrawText(g, SubText, subFont, new Rectangle(12, 50, Width, 14),
                Color.FromArgb(60, 80, 100), TextFormatFlags.Left);
        }

        private static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
