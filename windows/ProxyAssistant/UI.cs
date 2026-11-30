using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AppProxyAssistant
{
    internal static class UiFonts
    {
        private static readonly string family = Resolve("Microsoft YaHei UI", "Segoe UI", "Microsoft Sans Serif");
        private static readonly string emphasis = Resolve("Segoe UI Semibold", "Segoe UI", family);
        public static readonly Font Body = new Font(family, 10F, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font Caption = new Font(family, 9F, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font Heading = new Font(family, 20F, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font Value = new Font(family, 11F, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font Name = new Font(family, 11F, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font CjkName = new Font(family, 11F, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font Section = Strong(10F);

        public static Font AppName(string text)
        {
            foreach (char character in text) if (character >= 0x2E80 && character <= 0x9FFF) return CjkName;
            return Name;
        }

        private static string Resolve(params string[] candidates)
        {
            foreach (string candidate in candidates)
                try { using (var font = new FontFamily(candidate)) return font.Name; }
                catch (ArgumentException) { }
            return SystemFonts.MessageBoxFont.FontFamily.Name;
        }

        private static Font Strong(float size)
        {
            return new Font(emphasis, size, emphasis == family ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
        }
    }

    internal static class View
    {
        private static readonly bool dark = ReadDarkMode();
        private static bool ReadDarkMode()
        {
            try { using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) return key != null && object.Equals(key.GetValue("AppsUseLightTheme"), 0); }
            catch (System.Security.SecurityException) { return false; }
        }
        public static Color Background { get { return Surface; } }
        public static Color Surface { get { return SystemInformation.HighContrast ? SystemColors.Window : dark ? Color.FromArgb(31, 31, 30) : Color.White; } }
        public static Color Sidebar { get { return SystemInformation.HighContrast ? SystemColors.Window : dark ? Color.FromArgb(25, 25, 24) : Color.FromArgb(248, 248, 247); } }
        public static Color Text { get { return SystemInformation.HighContrast ? SystemColors.WindowText : dark ? Color.FromArgb(235, 235, 230) : Color.FromArgb(37, 37, 35); } }
        public static Color Muted { get { return SystemInformation.HighContrast ? SystemColors.WindowText : dark ? Color.FromArgb(169, 169, 162) : Color.FromArgb(115, 115, 110); } }
        public static Color Border { get { return SystemInformation.HighContrast ? SystemColors.WindowText : dark ? Color.FromArgb(64, 64, 59) : Color.FromArgb(224, 224, 220); } }
        public static Color Divider { get { return SystemInformation.HighContrast ? SystemColors.WindowText : dark ? Color.FromArgb(49, 49, 45) : Color.FromArgb(237, 237, 234); } }
        public static Color Blue { get { return SystemInformation.HighContrast ? SystemColors.Highlight : Text; } }
        public static Color Primary { get { return SystemInformation.HighContrast ? SystemColors.Highlight : dark ? Color.FromArgb(225, 225, 219) : Color.FromArgb(46, 46, 43); } }
        public static Color PrimaryText { get { return SystemInformation.HighContrast ? SystemColors.HighlightText : dark ? Color.FromArgb(30, 30, 28) : Color.White; } }
        public static Color Error { get { return SystemInformation.HighContrast ? SystemColors.WindowText : dark ? Color.FromArgb(255, 161, 157) : Color.FromArgb(169, 48, 46); } }
        public static Color Pending { get { return SystemInformation.HighContrast ? SystemColors.WindowText : dark ? Color.FromArgb(235, 192, 113) : Color.FromArgb(138, 91, 21); } }
        public static Color Tint { get { return SystemInformation.HighContrast ? SystemColors.Highlight : dark ? Color.FromArgb(43, 43, 39) : Color.FromArgb(239, 239, 236); } }
        public static Color Pressed { get { return SystemInformation.HighContrast ? SystemColors.Highlight : dark ? Color.FromArgb(55, 55, 50) : Color.FromArgb(227, 227, 224); } }
        public static Color InputFocusBorder { get { return SystemInformation.HighContrast ? SystemColors.Highlight : dark ? Color.FromArgb(125, 125, 117) : Color.FromArgb(182, 186, 194); } }
        public static Color LinkBlue { get { return SystemInformation.HighContrast ? SystemColors.HotTrack : dark ? Color.FromArgb(138, 180, 255) : Color.FromArgb(38, 103, 198); } }
        public static float DpiScale { get { using (var graphics = Graphics.FromHwnd(IntPtr.Zero)) return graphics.DpiX / 96F; } }
        public static Color Backdrop(Control control)
        {
            for (var current = control; current != null; current = current.Parent) if (current.BackColor.A == 255) return current.BackColor;
            return Surface;
        }

        public static GraphicsPath Round(RectangleF rectangle, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(rectangle.Width, rectangle.Height));
            if (d <= 0.5F) { path.AddRectangle(rectangle); return path; }
            path.AddArc(rectangle.Left, rectangle.Top, d, d, 180, 90);
            path.AddArc(rectangle.Right - d, rectangle.Top, d, d, 270, 90);
            path.AddArc(rectangle.Right - d, rectangle.Bottom - d, d, d, 0, 90);
            path.AddArc(rectangle.Left, rectangle.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void Prepare(Form form, string title, Size size)
        {
            form.SuspendLayout();
            form.Text = title; form.Font = UiFonts.Body; form.AutoScaleDimensions = new SizeF(96F, 96F); form.AutoScaleMode = AutoScaleMode.Dpi;
            form.ClientSize = size; form.StartPosition = FormStartPosition.CenterScreen; form.BackColor = Background; form.ForeColor = Text;
            form.FormBorderStyle = FormBorderStyle.FixedDialog; form.MaximizeBox = false;
            form.Icon = ApplicationIcon(32);
        }
        public static Icon ApplicationIcon(int size)
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("AppProxy.Icon.ico"))
                if (stream != null) using (var icon = new Icon(stream, new Size(size, size))) return (Icon)icon.Clone();
            return Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
        }
        public static void Finish(Form form) { form.ResumeLayout(true); form.PerformAutoScale(); }
        public static Label Label(string text, bool heading)
        {
            return new Label { Text = text, AutoSize = true, Margin = new Padding(0, 0, 0, heading ? 22 : 8), Font = heading ? UiFonts.Heading : UiFonts.Body, ForeColor = heading ? Text : Muted, BackColor = Color.Transparent };
        }
        public static Button Button(string text, int width, bool primary)
        {
            return new ActionButton(text, width, primary);
        }
        public static Button Quiet(string text, int width) { return new ActionButton(text, width, ButtonKind.Quiet); }
        public static LinkLabel Link(string text) { return new LinkLabel { Text = text, Font = UiFonts.Caption, AutoSize = true, LinkColor = Blue, ActiveLinkColor = Blue, VisitedLinkColor = Blue, LinkBehavior = LinkBehavior.HoverUnderline, Margin = new Padding(0, 0, 12, 0), AccessibleName = text }; }
        public static TextBox Input(string name) { return new TextBox { Name = name, AccessibleName = name, Font = UiFonts.Body, Dock = DockStyle.Fill, BackColor = Surface, ForeColor = Text, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(0, 0, 0, 8) }; }
        public static Control InputField(TextBox input) { return new InputFrame(input); }
        public static PolicySelector Choice(string name) { return new PolicySelector(name); }
        public static TableLayoutPanel Layout(Form form)
        {
            // The rows size to content and the host scrolls, so a taller window never
            // spreads the empty space between fields.
            var host = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.Transparent };
            var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(28, 24, 28, 20), ColumnCount = 1, RowCount = 0 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); host.Controls.Add(layout); form.Controls.Add(host); return layout;
        }
        public static void Row(TableLayoutPanel layout, Control control) { int row = layout.RowCount++; layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.Controls.Add(control, 0, row); }
        public static void DialogActions(Form form, params Button[] buttons)
        {
            var footer = new SurfacePanel { Dock = DockStyle.Bottom, Height = 76, Padding = new Padding(28, 16, 28, 20), ShowBorder = false, ShowTopDivider = true };
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, Margin = Padding.Empty };
            foreach (var button in buttons) { button.Margin = new Padding(8, 0, 0, 0); actions.Controls.Add(button); }
            footer.Controls.Add(actions); form.Controls.Add(footer);
        }
    }

    /// <summary>A quiet border around a native editor; selection, caret and IME remain native.</summary>
    internal sealed class InputFrame : Panel
    {
        private readonly TextBox input;
        private readonly int logicalHeight;
        private bool hovering;

        public InputFrame(TextBox input)
        {
            this.input = input; logicalHeight = input.Multiline ? input.Height + 16 : 32;
            Height = logicalHeight; Dock = DockStyle.Top; Margin = new Padding(0, 0, 0, 10); BackColor = View.Surface;
            Font = UiFonts.Body; TabStop = false; DoubleBuffered = true; Cursor = Cursors.IBeam;
            input.BorderStyle = BorderStyle.None; input.Dock = DockStyle.None; input.Margin = Padding.Empty; input.TabIndex = 0;
            input.Enter += delegate { Invalidate(); }; input.Leave += delegate { Invalidate(); };
            input.MouseEnter += delegate { hovering = true; Invalidate(); }; input.MouseLeave += delegate { hovering = false; Invalidate(); };
            Controls.Add(input);
        }
        protected override void OnLayout(LayoutEventArgs args)
        {
            base.OnLayout(args);
            if (input == null) return;
            float scale = Height / (float)logicalHeight;
            int inset = Math.Max(1, (int)Math.Round(10 * scale));
            int editorHeight = input.Multiline ? Math.Max(1, Height - (int)Math.Round(16 * scale)) : input.PreferredHeight;
            input.SetBounds(inset, Math.Max(0, (Height - editorHeight) / 2), Math.Max(1, Width - inset * 2), editorHeight);
        }
        protected override void OnPaintBackground(PaintEventArgs args)
        {
            args.Graphics.Clear(View.Backdrop(Parent)); args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = View.Round(new RectangleF(0.5F, 0.5F, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), 7F * args.Graphics.DpiX / 96F))
            using (var brush = new SolidBrush(View.Surface)) args.Graphics.FillPath(brush, path);
        }
        protected override void OnPaint(PaintEventArgs args)
        {
            base.OnPaint(args); args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = View.Round(new RectangleF(0.5F, 0.5F, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), 7F * args.Graphics.DpiX / 96F))
            using (var pen = new Pen(input.Focused || hovering ? View.InputFocusBorder : View.Border)) args.Graphics.DrawPath(pen, path);
        }
        protected override void OnMouseDown(MouseEventArgs args) { base.OnMouseDown(args); input.Focus(); }
    }

    internal sealed class SelectionMenuRenderer : ToolStripProfessionalRenderer
    {
        public SelectionMenuRenderer() { RoundedEdges = false; }
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs args)
        {
            if (SystemInformation.HighContrast) { base.OnRenderToolStripBackground(args); return; }
            args.Graphics.Clear(View.Sidebar);
        }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs args)
        {
            if (SystemInformation.HighContrast) { base.OnRenderToolStripBorder(args); return; }
            args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = View.Round(new RectangleF(0.5F, 0.5F, args.ToolStrip.Width - 1, args.ToolStrip.Height - 1), 7F * args.Graphics.DpiX / 96F))
            using (var pen = new Pen(View.Border)) args.Graphics.DrawPath(pen, path);
        }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs args)
        {
            if (SystemInformation.HighContrast) { base.OnRenderMenuItemBackground(args); return; }
            var item = args.Item as ToolStripMenuItem; if (item == null) return;
            float scale = args.Graphics.DpiX / 96F;
            args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (item.Checked || item.Selected)
            {
                using (var path = View.Round(new RectangleF(1.5F, 1.5F, item.Width - 3, item.Height - 3), 5F * scale))
                {
                    using (var brush = new SolidBrush(View.Surface)) args.Graphics.FillPath(brush, path);
                    if (item.Checked || item.Selected) using (var pen = new Pen(View.Border)) args.Graphics.DrawPath(pen, path);
                }
            }
            if (item.Checked)
            {
                float x = item.Width - 22 * scale, y = item.Height / 2F;
                using (var pen = new Pen(View.Text, 1.4F * scale))
                { pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; args.Graphics.DrawLines(pen, new[] { new PointF(x, y), new PointF(x + 3 * scale, y + 3 * scale), new PointF(x + 9 * scale, y - 4 * scale) }); }
            }
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs args)
        { if (SystemInformation.HighContrast) base.OnRenderItemCheck(args); }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs args)
        {
            if (SystemInformation.HighContrast) { base.OnRenderItemText(args); return; }
            float scale = args.Graphics.DpiX / 96F;
            var text = new Rectangle((int)(12 * scale), 0, Math.Max(1, args.Item.Width - (int)(44 * scale)), args.Item.Height);
            TextRenderer.DrawText(args.Graphics, args.Text, args.TextFont, text, args.Item.Enabled ? View.Text : SystemColors.GrayText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    internal static class WindowChrome
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        public static void Apply(Form form)
        {
            if (!form.IsHandleCreated || form.IsDisposed) return;
            // These per-window attributes retain the native caption, resize frame,
            // and system menu. Windows 10 safely rejects unsupported attributes.
            int caption = SystemInformation.HighContrast ? -1 : ColorTranslator.ToWin32(View.Surface);
            int text = SystemInformation.HighContrast ? -1 : ColorTranslator.ToWin32(View.Text);
            int border = SystemInformation.HighContrast ? -1 : unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE
            int dark = !SystemInformation.HighContrast && View.Surface.GetBrightness() < 0.5F ? 1 : 0;
            try
            {
                DwmSetWindowAttribute(form.Handle, 20, ref dark, sizeof(int));
                DwmSetWindowAttribute(form.Handle, 34, ref border, sizeof(int));
                DwmSetWindowAttribute(form.Handle, 35, ref caption, sizeof(int));
                DwmSetWindowAttribute(form.Handle, 36, ref text, sizeof(int));
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }
    }

    internal class AssistantForm : Form
    {
        protected override void OnHandleCreated(EventArgs args) { base.OnHandleCreated(args); WindowChrome.Apply(this); }
        protected override void OnActivated(EventArgs args) { base.OnActivated(args); WindowChrome.Apply(this); }
        protected override void OnDeactivate(EventArgs args) { base.OnDeactivate(args); WindowChrome.Apply(this); }
        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);
            if (message.Msg == 0x031A || message.Msg == 0x0320 || message.Msg == 0x001A) WindowChrome.Apply(this);
        }
    }

    internal enum ButtonKind { Primary, Secondary, Quiet, Navigation }

    internal enum UiSymbol { None, Add, Library, Refresh, Activity, Settings, App, Proxy }

    internal static class LineIcon
    {
        public static void Draw(Graphics graphics, UiSymbol symbol, RectangleF bounds, Color color)
        {
            var saved = graphics.Save();
            graphics.TranslateTransform(bounds.X, bounds.Y); graphics.ScaleTransform(bounds.Width / 24F, bounds.Height / 24F);
            using (var pen = new Pen(color, 1.65F))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                switch (symbol)
                {
                    case UiSymbol.Add: graphics.DrawLine(pen, 12, 4, 12, 20); graphics.DrawLine(pen, 4, 12, 20, 12); break;
                    case UiSymbol.Library:
                        graphics.DrawRectangle(pen, 3, 3, 7, 7); graphics.DrawRectangle(pen, 14, 3, 7, 7);
                        graphics.DrawRectangle(pen, 3, 14, 7, 7); graphics.DrawRectangle(pen, 14, 14, 7, 7); break;
                    case UiSymbol.Refresh:
                        graphics.DrawArc(pen, 4, 4, 16, 16, 40, 285); graphics.DrawLines(pen, new[] { new PointF(20, 4), new PointF(20, 9), new PointF(15, 9) }); break;
                    case UiSymbol.Activity:
                        graphics.DrawLines(pen, new[] { new PointF(3, 13), new PointF(7, 13), new PointF(10, 5), new PointF(14, 20), new PointF(17, 11), new PointF(21, 11) }); break;
                    case UiSymbol.Settings:
                        graphics.DrawEllipse(pen, 5, 5, 14, 14); graphics.DrawEllipse(pen, 9, 9, 6, 6);
                        for (int index = 0; index < 8; index++) { double angle = index * Math.PI / 4; graphics.DrawLine(pen, 12 + (float)Math.Cos(angle) * 7, 12 + (float)Math.Sin(angle) * 7, 12 + (float)Math.Cos(angle) * 10, 12 + (float)Math.Sin(angle) * 10); } break;
                    case UiSymbol.Proxy:
                        graphics.DrawEllipse(pen, 2, 8, 6, 6); graphics.DrawEllipse(pen, 16, 3, 6, 6); graphics.DrawEllipse(pen, 16, 15, 6, 6);
                        graphics.DrawLines(pen, new[] { new PointF(8, 11), new PointF(12, 11), new PointF(16, 6) }); graphics.DrawLine(pen, 12, 11, 16, 18); break;
                    case UiSymbol.App:
                        using (var path = View.Round(new RectangleF(3, 4, 18, 15), 2)) graphics.DrawPath(pen, path);
                        graphics.DrawLine(pen, 3, 9, 21, 9); graphics.DrawLine(pen, 9, 22, 15, 22); break;
                }
            }
            graphics.Restore(saved);
        }
    }

    internal sealed class ActionButton : Button
    {
        private readonly ButtonKind kind;
        private bool hovering, pressed;
        public UiSymbol Symbol;
        public bool Selected;

        public ActionButton(string text, int width, bool primary) : this(text, width, primary ? ButtonKind.Primary : ButtonKind.Secondary) { }

        public ActionButton(string text, int width, ButtonKind kind)
        {
            this.kind = kind; Text = text; Width = width; Height = 34; Font = UiFonts.Body;
            Margin = new Padding(0, 0, 8, 0); FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false; BackColor = View.Surface; Cursor = Cursors.Hand; AccessibleName = text;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
        protected override void OnMouseEnter(EventArgs args) { hovering = true; base.OnMouseEnter(args); Invalidate(); }
        protected override void OnMouseLeave(EventArgs args) { hovering = false; pressed = false; base.OnMouseLeave(args); Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs args) { pressed = true; base.OnMouseDown(args); Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs args) { pressed = false; base.OnMouseUp(args); Invalidate(); }
        protected override void OnGotFocus(EventArgs args) { base.OnGotFocus(args); Invalidate(); }
        protected override void OnLostFocus(EventArgs args) { base.OnLostFocus(args); Invalidate(); }
        protected override void OnPaint(PaintEventArgs args)
        {
            float scale = args.Graphics.DpiX / 96F;
            bool active = hovering && Enabled;
            Color background, border, foreground = View.Text;
            switch (kind)
            {
                case ButtonKind.Primary:
                    background = Enabled ? View.Primary : View.Tint;
                    border = background;
                    foreground = Enabled ? View.PrimaryText : SystemColors.GrayText;
                    break;
                case ButtonKind.Navigation:
                    background = Selected || pressed ? View.Pressed : active ? View.Tint : View.Backdrop(Parent);
                    border = background;
                    foreground = !Enabled ? SystemColors.GrayText : SystemInformation.HighContrast && (Selected || active || pressed) ? SystemColors.HighlightText : View.Text;
                    break;
                case ButtonKind.Quiet:
                    background = active || pressed ? View.Tint : View.Backdrop(Parent);
                    border = background;
                    foreground = !Enabled ? SystemColors.GrayText : SystemInformation.HighContrast && (active || pressed) ? SystemColors.HighlightText : View.Text;
                    break;
                default:
                    background = pressed ? View.Pressed : active ? View.Tint : View.Surface;
                    border = active || pressed ? View.Muted : View.Border;
                    if (Enabled && SystemInformation.HighContrast && (active || pressed)) foreground = SystemColors.HighlightText;
                    if (!Enabled) { background = View.Surface; border = View.Divider; foreground = SystemColors.GrayText; }
                    break;
            }
            args.Graphics.Clear(View.Backdrop(Parent));
            args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rectangle = new RectangleF(0.5F, 0.5F, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
            if (kind == ButtonKind.Quiet && !active && !pressed && !Focused) rectangle = new RectangleF(0F, 0F, Math.Max(1, Width), Math.Max(1, Height));
            using (var path = View.Round(rectangle, 8F * scale))
            {
                using (var brush = new SolidBrush(background)) args.Graphics.FillPath(brush, path);
                if (kind != ButtonKind.Quiet || active || pressed)
                    using (var pen = new Pen(border)) args.Graphics.DrawPath(pen, path);
            }
            var textBounds = ClientRectangle;
            if (Symbol != UiSymbol.None)
            {
                float iconSize = 19 * scale;
                LineIcon.Draw(args.Graphics, Symbol, new RectangleF(13 * scale, (Height - iconSize) / 2, iconSize, iconSize), foreground);
                textBounds.X = (int)(44 * scale); textBounds.Width -= textBounds.X + (int)(10 * scale);
            }
            TextRenderer.DrawText(args.Graphics, Text, Font, textBounds, foreground,
                (kind == ButtonKind.Navigation ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter) | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (Focused && ShowFocusCues)
            {
                var focus = ClientRectangle; focus.Inflate(-(int)(4 * scale), -(int)(4 * scale));
                ControlPaint.DrawFocusRectangle(args.Graphics, focus, foreground, background);
            }
        }
    }

    /// <summary>A flat selector drawn by this assembly; the option list is a native menu.</summary>
    internal sealed class PolicySelector : Control
    {
        public sealed class ItemList
        {
            private readonly PolicySelector owner;
            private readonly List<object> values = new List<object>();
            internal ItemList(PolicySelector owner) { this.owner = owner; }
            public int Count { get { return values.Count; } }
            public object this[int index] { get { return values[index]; } }
            public int Add(object value) { values.Add(value); owner.Invalidate(); return values.Count - 1; }
            public void AddRange(object[] items) { foreach (object item in items) values.Add(item); owner.Invalidate(); }
        }

        private readonly ItemList items;
        private readonly ContextMenuStrip menu;
        private int selected = -1;
        private bool hovering;

        public event EventHandler SelectedIndexChanged;
        public event EventHandler SelectionChangeCommitted;

        public PolicySelector(string name)
        {
            items = new ItemList(this);
            menu = new ContextMenuStrip { ShowImageMargin = false, ShowCheckMargin = SystemInformation.HighContrast, Font = UiFonts.Body, BackColor = View.Sidebar, ForeColor = View.Text, Renderer = new SelectionMenuRenderer(), DropShadowEnabled = false, Padding = new Padding(4) };
            menu.Closed += delegate { Invalidate(); };
            Name = name; AccessibleName = name; AccessibleRole = AccessibleRole.ComboBox;
            Font = UiFonts.Body; Size = new Size(108, 32);
            BackColor = View.Surface; ForeColor = View.Text; Cursor = Cursors.Hand;
            SetStyle(ControlStyles.Selectable | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = true;
        }

        public ItemList Items { get { return items; } }
        public int SelectedIndex { get { return selected; } set { Choose(value, false); } }
        public object SelectedItem { get { return selected >= 0 && selected < items.Count ? items[selected] : null; } }
        public string SelectedText { get { return selected >= 0 && selected < items.Count ? items[selected].ToString() : ""; } }

        private void Choose(int index, bool committed)
        {
            if (items.Count == 0) return;
            if (index < 0) index = 0;
            if (index >= items.Count) index = items.Count - 1;
            bool changed = index != selected;
            selected = index;
            Text = SelectedText; AccessibleDescription = SelectedText;
            Invalidate();
            if (changed && SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            if (committed && SelectionChangeCommitted != null) SelectionChangeCommitted(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs args)
        {
            var graphics = args.Graphics;
            float scale = graphics.DpiX / 96F;
            bool active = hovering && Enabled;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(View.Backdrop(Parent));
            var body = new RectangleF(0.5F, 0.5F, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
            using (var path = View.Round(body, 7F * scale))
            {
                using (var brush = new SolidBrush(Enabled ? View.Surface : View.Background)) graphics.FillPath(brush, path);
                using (var pen = new Pen(active || Focused ? View.InputFocusBorder : Enabled ? View.Border : View.Divider)) graphics.DrawPath(pen, path);
            }
            var text = new Rectangle((int)(10 * scale), 0, Math.Max(1, Width - (int)(32 * scale)), Height);
            if (selected >= 0)
                TextRenderer.DrawText(graphics, SelectedText, Font, text, Enabled ? View.Text : SystemColors.GrayText,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            Color arrow = Enabled ? View.Muted : SystemColors.GrayText;
            float x = Width - 16 * scale, y = Height / 2F - 1.5F * scale, reach = 3.5F * scale;
            using (var pen = new Pen(arrow, Math.Max(1.2F, 1.3F * scale)))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                graphics.DrawLines(pen, new[] { new PointF(x, y), new PointF(x + reach, y + reach), new PointF(x + reach * 2, y) });
            }
            if (Focused && ShowFocusCues)
            {
                var focus = ClientRectangle; focus.Inflate(-(int)(2 * scale), -(int)(2 * scale));
                ControlPaint.DrawFocusRectangle(graphics, focus, View.Muted, View.Surface);
            }
        }

        protected override void OnMouseEnter(EventArgs args) { hovering = true; base.OnMouseEnter(args); Invalidate(); }
        protected override void OnMouseLeave(EventArgs args) { hovering = false; base.OnMouseLeave(args); Invalidate(); }
        protected override void OnGotFocus(EventArgs args) { base.OnGotFocus(args); Invalidate(); }
        protected override void OnLostFocus(EventArgs args) { base.OnLostFocus(args); Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs args) { base.OnMouseDown(args); if (!Enabled) return; Focus(); Open(); }
        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.F4 && (keyData & Keys.Alt) != 0) return false;
            return key == Keys.Up || key == Keys.Down || key == Keys.Enter || key == Keys.Space || key == Keys.F4 || base.IsInputKey(keyData);
        }
        protected override void OnKeyDown(KeyEventArgs args)
        {
            base.OnKeyDown(args);
            if (!Enabled) return;
            if (!args.Alt && (args.KeyCode == Keys.Down || args.KeyCode == Keys.Up))
            {
                Choose(selected + (args.KeyCode == Keys.Down ? 1 : -1), true); args.Handled = true; args.SuppressKeyPress = true;
            }
            else if (args.KeyCode == Keys.Enter || args.KeyCode == Keys.Space || (!args.Alt && args.KeyCode == Keys.F4) || (args.Alt && args.KeyCode == Keys.Down))
            {
                Open(); args.Handled = true; args.SuppressKeyPress = true;
            }
        }

        private void Open()
        {
            if (menu.Visible) return;
            while (menu.Items.Count > 0) { var item = menu.Items[0]; menu.Items.RemoveAt(0); item.Dispose(); }
            float scale = View.DpiScale;
            int itemWidth = Math.Max(1, Width - menu.Padding.Horizontal);
            for (int index = 0; index < items.Count; index++) itemWidth = Math.Max(itemWidth, TextRenderer.MeasureText(items[index].ToString(), Font).Width + (int)(48 * scale));
            int itemHeight = Font.Height + (int)(14 * scale);
            menu.AutoSize = false; menu.Size = new Size(itemWidth + menu.Padding.Horizontal, items.Count * itemHeight + menu.Padding.Vertical);
            for (int index = 0; index < items.Count; index++)
            {
                int chosen = index;
                var entry = new ToolStripMenuItem(items[index].ToString()) { Checked = index == selected, ForeColor = View.Text, AutoSize = false, Size = new Size(itemWidth, itemHeight) };
                entry.Click += delegate { Choose(chosen, true); };
                menu.Items.Add(entry);
            }
            menu.Show(this, new Point(0, Height + 1));
        }
        protected override void Dispose(bool disposing) { if (disposing) menu.Dispose(); base.Dispose(disposing); }
    }

    /// <summary>Single-line text with a guaranteed ellipsis, so a long name cannot reflow a row.</summary>
    internal sealed class SingleLineLabel : Control
    {
        public SingleLineLabel()
        {
            AccessibleRole = AccessibleRole.StaticText;
            SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = false;
        }
        protected override void OnPaint(PaintEventArgs args)
        {
            args.Graphics.Clear(View.Backdrop(Parent));
            TextRenderer.DrawText(args.Graphics, Text, Font, ClientRectangle, ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
        protected override void OnTextChanged(EventArgs args) { base.OnTextChanged(args); Invalidate(); }
        protected override void OnFontChanged(EventArgs args) { base.OnFontChanged(args); Invalidate(); }
        protected override void OnForeColorChanged(EventArgs args) { base.OnForeColorChanged(args); Invalidate(); }
        protected override void OnSizeChanged(EventArgs args) { base.OnSizeChanged(args); Invalidate(); }
    }

    internal class SurfacePanel : Panel
    {
        public bool ShowBorder = true;
        public bool ShowDivider;
        public bool ShowRightDivider, ShowTopDivider;
        public int CornerRadius;
        public SurfacePanel() { BackColor = View.Surface; DoubleBuffered = true; Padding = new Padding(14); }
        protected override void OnPaintBackground(PaintEventArgs args)
        {
            if (CornerRadius <= 0) { base.OnPaintBackground(args); return; }
            args.Graphics.Clear(View.Backdrop(Parent));
            args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = View.Round(new RectangleF(0.5F, 0.5F, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), CornerRadius * args.Graphics.DpiX / 96F))
            using (var brush = new SolidBrush(BackColor)) args.Graphics.FillPath(brush, path);
        }
        protected override void OnPaint(PaintEventArgs args)
        {
            base.OnPaint(args);
            if (ShowBorder) using (var pen = new Pen(View.Border))
            {
                if (CornerRadius > 0)
                {
                    args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var path = View.Round(new RectangleF(0.5F, 0.5F, Math.Max(1, Width - 1), Math.Max(1, Height - 1)), CornerRadius * args.Graphics.DpiX / 96F)) args.Graphics.DrawPath(pen, path);
                }
                else args.Graphics.DrawRectangle(pen, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));
            }
            if (ShowDivider) using (var pen = new Pen(View.Divider)) args.Graphics.DrawLine(pen, Padding.Left, Height - 1, Math.Max(Padding.Left, Width - Padding.Right), Height - 1);
            if (ShowRightDivider) using (var pen = new Pen(View.Border)) args.Graphics.DrawLine(pen, Width - 1, 0, Width - 1, Height);
            if (ShowTopDivider) using (var pen = new Pen(View.Border)) args.Graphics.DrawLine(pen, 0, 0, Width, 0);
        }
    }

    internal sealed class SymbolMark : Control
    {
        public UiSymbol Symbol = UiSymbol.App;
        public bool ApplicationLogo;
        public SymbolMark() { SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); TabStop = false; AccessibleRole = AccessibleRole.Graphic; }
        protected override void OnPaint(PaintEventArgs args)
        {
            args.Graphics.Clear(View.Backdrop(Parent)); args.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float size = Math.Min(Width, Height);
            if (ApplicationLogo)
            {
                using (var icon = View.ApplicationIcon((int)size))
                    if (icon != null) args.Graphics.DrawIcon(icon, new Rectangle((int)(Width - size) / 2, (int)(Height - size) / 2, (int)size, (int)size));
            }
            else LineIcon.Draw(args.Graphics, Symbol, new RectangleF((Width - size) / 2, (Height - size) / 2, size, size), ForeColor);
        }
    }

    internal sealed class AppRow : SurfacePanel
    {
        public readonly string AppId;
        public readonly PolicySelector Policy;
        public readonly Button Primary;
        public readonly Button More;
        private readonly SingleLineLabel title, status;
        private readonly PictureBox icon;
        private readonly ToolTip tooltip = new ToolTip();
        private bool binding;
        private string iconPath;
        public event Action<string, string> PolicyRequested;
        public event Action<string> PrimaryRequested;
        public event Action<string, Control> MoreRequested;

        public AppRow(string id)
        {
            AppId = id; Name = "app-row-" + id; AccessibleRole = AccessibleRole.Grouping; Height = 72; Margin = Padding.Empty; Padding = new Padding(12); ShowBorder = false; ShowDivider = true;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, Margin = Padding.Empty };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 116)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 28));
            icon = new PictureBox { Size = new Size(28, 28), SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 10, 12, 0), TabStop = false, Image = SystemIcons.Application.ToBitmap(), AccessibleName = "应用图标" }; layout.Controls.Add(icon, 0, 0);
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 0, 12, 0) };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); body.RowStyles.Add(new RowStyle(SizeType.Absolute, 23)); body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            title = new SingleLineLabel { Dock = DockStyle.Fill, Font = UiFonts.Name, ForeColor = View.Text, Margin = Padding.Empty };
            status = new SingleLineLabel { Dock = DockStyle.Fill, Font = UiFonts.Caption, ForeColor = View.Muted, Margin = Padding.Empty, AccessibleName = "应用状态" };
            body.Controls.Add(title, 0, 0); body.Controls.Add(status, 0, 1); layout.Controls.Add(body, 1, 0);
            Policy = new PolicySelector("策略-" + id); Policy.Items.AddRange(new object[] { "直连", "使用代理" }); Policy.Anchor = AnchorStyles.Left; Policy.Width = 104; Policy.Margin = new Padding(0, 0, 12, 0); layout.Controls.Add(Policy, 2, 0);
            Primary = View.Quiet("启动", 84); Primary.Name = "primary-" + id; Primary.Anchor = AnchorStyles.Left; Primary.Margin = new Padding(0, 0, 4, 0);
            More = View.Quiet("···", 28); More.Name = "more-" + id; More.AccessibleName = "更多操作-" + id; More.Anchor = AnchorStyles.Left; More.Margin = Padding.Empty;
            layout.Controls.Add(Primary, 3, 0); layout.Controls.Add(More, 4, 0); Controls.Add(layout);
            Policy.SelectionChangeCommitted += delegate { if (!binding && PolicyRequested != null) PolicyRequested(AppId, Policy.SelectedIndex == 1 ? ManagedApp.ProxyPolicy : ManagedApp.DirectPolicy); };
            Primary.Click += delegate { if (PrimaryRequested != null) PrimaryRequested(AppId); }; More.Click += delegate { if (MoreRequested != null) MoreRequested(AppId, More); };
        }
        public void Bind(AppRuntime runtime, Settings settings, bool busy, bool canSave)
        {
            binding = true;
            try
            {
                title.Text = runtime.App.name; title.Font = UiFonts.AppName(runtime.App.name); AccessibleName = runtime.App.name; status.Text = runtime.Summary(settings);
                tooltip.SetToolTip(title, title.Text + "\r\n" + runtime.App.AdapterText); tooltip.SetToolTip(status, status.Text);
                status.ForeColor = runtime.Problem != null ? View.Error : runtime.State(settings) == AppState.RestartRequired ? View.Pending : View.Muted;
                Policy.SelectedIndex = runtime.App.UsesProxy ? 1 : 0; Policy.Enabled = !busy && canSave && runtime.App.SupportsProxy;
                tooltip.SetToolTip(Policy, runtime.App.SupportsProxy ? "保存后，下次启动或重启时应用。" : "此适配方式尚不支持代理。");
                Primary.Text = runtime.PrimaryText(settings); Primary.AccessibleName = Primary.Text + " " + runtime.App.name;
                Primary.Enabled = !busy && canSave && runtime.App.KnownAdapter && (!runtime.App.UsesProxy || runtime.App.SupportsProxy); More.Enabled = !busy;
                string path = runtime.Target == null ? null : runtime.Target.ExecutablePath;
                if (path != null && path != iconPath)
                {
                    iconPath = path;
                    try { using (var extracted = Icon.ExtractAssociatedIcon(path)) if (extracted != null) { var previous = icon.Image; icon.Image = extracted.ToBitmap(); if (previous != null) previous.Dispose(); } }
                    catch (ArgumentException) { } catch (IOException) { } catch (System.ComponentModel.Win32Exception) { }
                }
            }
            finally { binding = false; }
        }
        protected override void Dispose(bool disposing) { if (disposing) { tooltip.Dispose(); if (icon.Image != null) icon.Image.Dispose(); } base.Dispose(disposing); }
    }

    internal sealed class MainForm : AssistantForm
    {
        public readonly Button Add = Navigation("添加应用", UiSymbol.Add, false);
        public readonly Button Configure = Navigation("设置", UiSymbol.Settings, false);
        public readonly Button Check = View.Button("检查入口", 104, true);
        public readonly Button Diagnostics = Navigation("诊断与日志", UiSymbol.Activity, false);
        public readonly Button RefreshLink = Navigation("刷新状态", UiSymbol.Refresh, false);
        public readonly Label Notice = View.Label("", false);
        private readonly Label endpoint, endpointStatus, total, empty, detailsTitle;
        private readonly TableLayoutPanel library;
        private readonly SurfacePanel details;
        private readonly TextBox detailsText;
        private readonly Dictionary<string, AppRow> rows = new Dictionary<string, AppRow>();
        private readonly ContextMenuStrip moreMenu = new ContextMenuStrip { Font = UiFonts.Body, BackColor = View.Surface, ForeColor = View.Text, ShowImageMargin = false };
        private string detailId;
        private bool detailsOpen;
        private Size collapsedSize;
        public bool AllowClose;
        public event Action<string> PrimaryRequested, EditRequested, RemoveRequested, LocateRequested, RestartRequested, DetailRequested;
        public event Action<string, string> PolicyRequested;

        public MainForm()
        {
            View.Prepare(this, "应用代理管理器", new Size(1000, 620)); FormBorderStyle = FormBorderStyle.Sizable; MaximizeBox = true; MinimumSize = new Size(860, 520);
            var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 216)); shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var sidebar = new SurfacePanel { Dock = DockStyle.Fill, BackColor = View.Sidebar, Padding = new Padding(12, 18, 12, 12), Margin = Padding.Empty, ShowBorder = false, ShowRightDivider = true };
            var navigation = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = View.Sidebar, ColumnCount = 1, RowCount = 7, Margin = Padding.Empty };
            navigation.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); navigation.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
            for (int index = 0; index < 4; index++) navigation.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            navigation.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); navigation.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
            var brand = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(12, 0, 0, 16), BackColor = View.Sidebar };
            brand.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32)); brand.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); brand.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            brand.Controls.Add(new SymbolMark { ApplicationLogo = true, Size = new Size(24, 24), Anchor = AnchorStyles.Left, Margin = Padding.Empty, ForeColor = View.Text, AccessibleName = "应用代理管理器图标" }, 0, 0);
            brand.Controls.Add(new Label { Text = "App Proxy", Font = UiFonts.Value, ForeColor = View.Text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty }, 1, 0); navigation.Controls.Add(brand, 0, 0);
            var libraryNavigation = Navigation("应用库", UiSymbol.Library, true); libraryNavigation.AccessibleDescription = "当前页面"; libraryNavigation.Click += delegate { library.SelectNextControl(null, true, true, true, false); };
            navigation.Controls.Add(Add, 0, 1); navigation.Controls.Add(libraryNavigation, 0, 2); navigation.Controls.Add(RefreshLink, 0, 3); navigation.Controls.Add(Diagnostics, 0, 4);
            var sidebarFooter = new SurfacePanel { Dock = DockStyle.Fill, BackColor = View.Sidebar, ShowBorder = false, ShowTopDivider = true, Padding = new Padding(0, 12, 0, 0), Margin = Padding.Empty };
            Configure.Dock = DockStyle.Top; Configure.Height = 40; sidebarFooter.Controls.Add(Configure); navigation.Controls.Add(sidebarFooter, 0, 6);
            sidebar.Controls.Add(navigation); shell.Controls.Add(sidebar, 0, 0);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(36, 30, 36, 16), ColumnCount = 1, RowCount = 5, Margin = Padding.Empty, BackColor = View.Surface };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 90)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 90)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Margin = Padding.Empty };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112)); header.RowStyles.Add(new RowStyle(SizeType.Absolute, 42)); header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var heading = View.Label("应用库", true); heading.Margin = Padding.Empty; heading.Anchor = AnchorStyles.Left; header.Controls.Add(heading, 0, 0);
            var subtitle = View.Label("选择应用的连接方式", false); subtitle.Font = UiFonts.Caption; subtitle.Margin = new Padding(1, 4, 0, 0); header.Controls.Add(subtitle, 0, 1);
            total = new Label { Text = "0 个应用", Font = UiFonts.Caption, ForeColor = View.Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Margin = Padding.Empty, AccessibleName = "应用数量" }; header.Controls.Add(total, 1, 0); layout.Controls.Add(header, 0, 0);
            var host = new SurfacePanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = Padding.Empty, Margin = Padding.Empty, ShowBorder = false };
            library = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 0, Margin = Padding.Empty, Padding = Padding.Empty }; library.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); host.Controls.Add(library);
            empty = View.Label("还没有应用\r\n点击左侧“添加应用”开始管理", false); empty.AutoSize = false; empty.Dock = DockStyle.Fill; empty.TextAlign = ContentAlignment.MiddleCenter; empty.Padding = Padding.Empty; host.Controls.Add(empty); layout.Controls.Add(host, 0, 1);
            details = new SurfacePanel { Dock = DockStyle.Fill, Height = 170, Padding = new Padding(16), Margin = new Padding(0, 12, 0, 12), CornerRadius = 12, Visible = false };
            var detailLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Margin = Padding.Empty }; detailLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); detailLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 50)); detailLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30)); detailLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            detailsTitle = View.Label("应用详情", false); detailsTitle.AutoSize = false; detailsTitle.AutoEllipsis = true; detailsTitle.Dock = DockStyle.Fill; detailsTitle.Font = UiFonts.Section; detailsTitle.ForeColor = View.Text; detailLayout.Controls.Add(detailsTitle, 0, 0); var close = View.Link("收起"); close.LinkClicked += delegate { HideDetails(); }; detailLayout.Controls.Add(close, 1, 0);
            detailsText = View.Input("配置与验证详情"); detailsText.Multiline = true; detailsText.ReadOnly = true; detailsText.BorderStyle = BorderStyle.None; detailsText.ScrollBars = ScrollBars.Vertical; detailsText.Margin = Padding.Empty; detailLayout.Controls.Add(detailsText, 0, 1); detailLayout.SetColumnSpan(detailsText, 2); details.Controls.Add(detailLayout); layout.Controls.Add(details, 0, 2);
            var proxy = new SurfacePanel { Dock = DockStyle.Fill, Padding = new Padding(18, 12, 16, 12), Margin = new Padding(0, 12, 0, 0), CornerRadius = 16 };
            var proxyLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
            proxyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36)); proxyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); proxyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104)); proxyLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            proxyLayout.Controls.Add(new SymbolMark { Symbol = UiSymbol.Proxy, Size = new Size(22, 22), Anchor = AnchorStyles.Left, Margin = Padding.Empty, ForeColor = View.Text, AccessibleName = "代理入口" }, 0, 0);
            var proxyText = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 0, 10, 0) }; proxyText.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); proxyText.RowStyles.Add(new RowStyle(SizeType.Percent, 52)); proxyText.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
            endpoint = new Label { Font = UiFonts.Value, ForeColor = View.Text, Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty, AccessibleName = "代理入口地址" };
            endpointStatus = new Label { Text = "代理入口 · 端口未检查", Font = UiFonts.Caption, ForeColor = View.Muted, Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty, AccessibleName = "代理入口检查状态" };
            proxyText.Controls.Add(endpoint, 0, 0); proxyText.Controls.Add(endpointStatus, 0, 1); proxyLayout.Controls.Add(proxyText, 1, 0); Check.Anchor = AnchorStyles.Right; Check.Margin = Padding.Empty; proxyLayout.Controls.Add(Check, 2, 0); proxy.Controls.Add(proxyLayout); layout.Controls.Add(proxy, 0, 3);
            Notice.Font = UiFonts.Caption; Notice.Dock = DockStyle.Fill; Notice.AutoSize = false; Notice.AutoEllipsis = true; Notice.TextAlign = ContentAlignment.MiddleLeft; Notice.Margin = new Padding(2, 5, 0, 0); layout.Controls.Add(Notice, 0, 4);
            shell.Controls.Add(layout, 1, 0); Controls.Add(shell);
            KeyPreview = true; KeyDown += delegate(object sender, KeyEventArgs args) { if (args.KeyCode == Keys.Escape) { Hide(); args.Handled = true; } };
            FormClosing += delegate(object sender, FormClosingEventArgs args) { if (!AllowClose && args.CloseReason == CloseReason.UserClosing) { args.Cancel = true; Hide(); } };
            View.Finish(this);
        }

        private static Button Navigation(string text, UiSymbol symbol, bool selected)
        {
            return new ActionButton(text, 192, ButtonKind.Navigation) { Symbol = symbol, Selected = selected, Dock = DockStyle.Fill, Margin = new Padding(0, 2, 0, 2), Height = 40 };
        }

        public void Render(Settings settings, IList<AppRuntime> runtimes, bool busy, bool canSave, string notice, string portStatus, bool portError)
        {
            endpoint.Text = settings.Proxy; endpointStatus.Text = "代理入口 · " + portStatus; endpointStatus.ForeColor = portError ? View.Error : View.Muted;
            total.Text = runtimes.Count + " 个应用"; Notice.Text = notice ?? ""; Notice.ForeColor = canSave ? View.Muted : View.Error;
            Configure.Enabled = !busy; Add.Enabled = !busy && canSave; Check.Enabled = !busy; RefreshLink.Enabled = !busy;
            bool rebuild = rows.Count != runtimes.Count; foreach (var runtime in runtimes) if (!rows.ContainsKey(runtime.App.id)) rebuild = true;
            if (rebuild)
            {
                library.SuspendLayout();
                while (library.Controls.Count > 0) { var child = library.Controls[0]; library.Controls.RemoveAt(0); child.Dispose(); }
                rows.Clear(); library.RowStyles.Clear(); library.RowCount = 0;
                float scale = View.DpiScale;
                var columns = LibraryHeader(); if (scale != 1F) columns.Scale(new SizeF(scale, scale));
                library.RowStyles.Add(new RowStyle(SizeType.Absolute, 28 * scale)); library.Controls.Add(columns, 0, library.RowCount++);
                foreach (var runtime in runtimes)
                {
                    var row = new AppRow(runtime.App.id) { Dock = DockStyle.Fill }; if (scale != 1F) row.Scale(new SizeF(scale, scale));
                    row.PolicyRequested += delegate(string id, string policy) { if (PolicyRequested != null) PolicyRequested(id, policy); }; row.PrimaryRequested += delegate(string id) { if (PrimaryRequested != null) PrimaryRequested(id); }; row.MoreRequested += OpenMore;
                    rows.Add(runtime.App.id, row); library.RowStyles.Add(new RowStyle(SizeType.Absolute, 72 * scale)); library.Controls.Add(row, 0, library.RowCount++);
                }
                library.ResumeLayout(true);
            }
            foreach (var runtime in runtimes) rows[runtime.App.id].Bind(runtime, settings, busy, canSave); empty.Visible = runtimes.Count == 0; library.Visible = runtimes.Count != 0;
            if (detailId != null) { AppRuntime current = null; foreach (var runtime in runtimes) if (runtime.App.id == detailId) current = runtime; if (current == null) HideDetails(); else SetDetails(current, settings); }
        }
        private static Control LibraryHeader()
        {
            var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, Margin = Padding.Empty, Padding = new Padding(12, 0, 12, 0), BackColor = View.Surface };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44)); header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 116)); header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92)); header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 28)); header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            foreach (var item in new[] { new { Column = 2, Text = "启动策略" }, new { Column = 3, Text = "操作" } })
            {
                var label = new Label { Text = item.Text, Font = UiFonts.Caption, ForeColor = View.Muted, Dock = DockStyle.Fill, TextAlign = item.Column == 3 ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft, Margin = Padding.Empty };
                header.Controls.Add(label, item.Column, 0);
            }
            return header;
        }
        private void OpenMore(string id, Control anchor)
        {
            var menu = moreMenu;
            if (menu.Visible) return;
            while (menu.Items.Count > 0) { var item = menu.Items[0]; menu.Items.RemoveAt(0); item.Dispose(); }
            menu.Items.Add("配置与验证详情", null, delegate { detailId = id; if (DetailRequested != null) DetailRequested(id); });
            menu.Items.Add("编辑应用…", null, delegate { if (EditRequested != null) EditRequested(id); }); menu.Items.Add("重新定位入口", null, delegate { if (LocateRequested != null) LocateRequested(id); });
            menu.Items.Add("重启并应用配置", null, delegate { if (RestartRequested != null) RestartRequested(id); });
            menu.Items.Add(new ToolStripSeparator()); menu.Items.Add("从应用库移除", null, delegate { if (RemoveRequested != null) RemoveRequested(id); }); menu.Show(anchor, new Point(0, anchor.Height));
        }
        protected override void Dispose(bool disposing) { if (disposing) moreMenu.Dispose(); base.Dispose(disposing); }
        public void SetDetails(AppRuntime runtime, Settings settings)
        {
            detailId = runtime.App.id; detailsTitle.Text = runtime.App.name + " · 配置与验证"; var text = new StringBuilder();
            text.AppendLine("适配方式：" + runtime.App.AdapterText);
            text.AppendLine("策略：" + runtime.App.PolicyText + (runtime.App.UsesProxy ? " → " + settings.Proxy : ""));
            text.AppendLine("状态：" + runtime.Summary(settings)); text.AppendLine("网络验证：待验证");
            text.AppendLine("生效方式：下次启动或正常重启");
            text.AppendLine("启动入口：" + (runtime.Target == null ? "未定位" : runtime.Target.ExecutablePath));
            text.Append("参数：" + runtime.App.arguments.Count + " 项 · 运行进程：" + runtime.Processes.Count);
            if (runtime.Launch != null) text.Append("\r\n最近启动：" + runtime.Launch.launchedAtUtc + " · PID " + runtime.Launch.identity.processId);
            detailsText.Text = text.ToString();
            if (!detailsOpen)
            {
                collapsedSize = ClientSize; detailsOpen = true; details.Visible = true;
                int extra = details.Height + details.Margin.Vertical;
                int maximum = Screen.FromControl(this).WorkingArea.Height - Math.Max(40, Height - ClientSize.Height) - 24;
                ClientSize = new Size(ClientSize.Width, Math.Max(ClientSize.Height, Math.Min(ClientSize.Height + extra, maximum)));
            }
        }
        private void HideDetails()
        {
            detailId = null; details.Visible = false;
            if (detailsOpen) { detailsOpen = false; ClientSize = new Size(ClientSize.Width, collapsedSize.Height); }
        }
    }

    internal sealed class AdapterChoice
    {
        public readonly string Id; private readonly string label;
        public AdapterChoice(string id, string label) { Id = id; this.label = label; }
        public override string ToString() { return label; }
    }

    internal sealed class AppEditorForm : AssistantForm
    {
        public readonly TextBox AppName = View.Input("应用名称"), Executable = View.Input("启动入口"), DirectoryPath = View.Input("工作目录"), Arguments = View.Input("启动参数");
        public readonly PolicySelector Adapter = View.Choice("适配方式"), Policy = View.Choice("启动策略");
        public readonly CheckBox AutoLaunch = new CheckBox { Text = "管理器启动时自动启动此应用", AutoSize = true };
        public readonly Button Save = View.Button("保存应用", 112, true);
        public readonly LinkLabel More = View.Link("更多 ▾");
        private readonly Label help = View.Label("", false), error = View.Label("", false);
        private readonly ManagedApp original;
        private readonly TableLayoutPanel advanced;
        private bool advancedOpen;
        private int collapsedHeight;
        public ManagedApp Selected { get; private set; }
        public bool AdvancedVisible { get { return advancedOpen; } }

        public AppEditorForm(ManagedApp app, bool adding)
        {
            original = app.Copy(); View.Prepare(this, adding ? "添加应用" : "编辑应用", new Size(640, 500)); var layout = View.Layout(this); View.Row(layout, View.Label(adding ? "添加应用" : "编辑应用", true));
            var identity = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 2, Margin = Padding.Empty }; identity.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48)); identity.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
            identity.Controls.Add(View.Label("应用名称", false), 0, 0); var adapterCaption = View.Label("适配方式", false); adapterCaption.Margin = new Padding(12, 0, 0, 8); identity.Controls.Add(adapterCaption, 1, 0);
            AppName.Text = app.name; Adapter.Margin = new Padding(12, 0, 0, 10); Adapter.Dock = DockStyle.Top; identity.Controls.Add(View.InputField(AppName), 0, 1); identity.Controls.Add(Adapter, 1, 1); View.Row(layout, identity);
            Adapter.Items.AddRange(new object[] { new AdapterChoice(ManagedApp.ChatGpt, "ChatGPT · Microsoft Store"), new AdapterChoice(ManagedApp.Claude, "Claude Code · 桌面 App"), new AdapterChoice(ManagedApp.EnvironmentAdapter, "支持代理变量的 EXE"), new AdapterChoice(ManagedApp.LaunchOnly, "仅启动 EXE") });
            int selected = -1; for (int index = 0; index < Adapter.Items.Count; index++) if (((AdapterChoice)Adapter.Items[index]).Id == app.adapter) selected = index; if (selected < 0) selected = Adapter.Items.Add(new AdapterChoice(app.adapter, "尚未支持 · " + app.adapter));
            View.Row(layout, View.Label("启动入口（完整 EXE 路径）", false)); var file = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty }; file.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); file.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            Executable.Text = app.executable; file.Controls.Add(View.InputField(Executable), 0, 0); var browse = View.Button("选择…", 72, false); browse.Height = 32; browse.Margin = new Padding(8, 0, 0, 0); file.Controls.Add(browse, 1, 0); View.Row(layout, file);
            help.Font = UiFonts.Caption; help.MaximumSize = new Size(575, 0); help.MinimumSize = new Size(0, 24); View.Row(layout, help);
            More.Font = UiFonts.Body; More.LinkColor = View.LinkBlue; More.ActiveLinkColor = View.LinkBlue; More.VisitedLinkColor = View.LinkBlue; More.Margin = new Padding(0, 2, 0, 14); More.AccessibleName = "更多启动选项"; More.AccessibleDescription = "已收起：工作目录和启动参数"; More.LinkClicked += delegate { SetAdvancedVisible(!advancedOpen); }; View.Row(layout, More);
            advanced = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 0, Margin = Padding.Empty, Visible = false };
            advanced.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            View.Row(advanced, View.Label("工作目录（留空使用默认位置）", false)); DirectoryPath.Text = app.workingDirectory; View.Row(advanced, View.InputField(DirectoryPath));
            View.Row(advanced, View.Label("启动参数（每行一个参数，含空格也无需外层引号）", false)); Arguments.Multiline = true; Arguments.AcceptsReturn = true; Arguments.ScrollBars = ScrollBars.Vertical; Arguments.Height = 86; Arguments.MaxLength = 16384; Arguments.Text = string.Join(Environment.NewLine, app.arguments.ToArray()); View.Row(advanced, View.InputField(Arguments)); View.Row(layout, advanced);
            View.Row(layout, View.Label("下次启动的策略", false)); Policy.Items.AddRange(new object[] { "直连", "使用代理" }); Policy.SelectedIndex = app.UsesProxy ? 1 : 0; Policy.Margin = new Padding(0, 0, 0, 12); Policy.Dock = DockStyle.Top; View.Row(layout, Policy);
            AutoLaunch.Checked = app.autoLaunch; AutoLaunch.Margin = new Padding(0, 0, 0, 12); View.Row(layout, AutoLaunch); error.ForeColor = View.Error; error.MaximumSize = new Size(565, 0); error.MinimumSize = new Size(0, 22); error.Visible = false; View.Row(layout, error);
            var cancel = View.Button("取消", 88, false); cancel.DialogResult = DialogResult.Cancel;
            layout.AutoScroll = true;
            View.DialogActions(this, Save, cancel);
            Adapter.SelectedIndexChanged += delegate { UpdateHelp(); }; Adapter.SelectedIndex = selected;
            browse.Click += delegate { using (var picker = new OpenFileDialog { Filter = "Windows 应用 (*.exe)|*.exe", Title = "选择启动入口", CheckFileExists = true }) if (picker.ShowDialog(this) == DialogResult.OK) Executable.Text = picker.FileName; };
            Save.Click += delegate
            {
                try
                {
                    var value = original.Copy(); value.name = AppName.Text.Trim(); value.adapter = ((AdapterChoice)Adapter.SelectedItem).Id; value.executable = Executable.Text.Trim(); value.workingDirectory = DirectoryPath.Text.Trim();
                    value.arguments = Arguments.Text.Length == 0 ? new List<string>() : new List<string>(Arguments.Text.Replace("\r\n", "\n").Split('\n')); value.policy = Policy.SelectedIndex == 1 ? ManagedApp.ProxyPolicy : ManagedApp.DirectPolicy; value.autoLaunch = AutoLaunch.Checked; value.Validate();
                    if (value.UsesProxy && !value.SupportsProxy) throw new InvalidOperationException("此适配方式尚未支持代理。"); Selected = value; DialogResult = DialogResult.OK;
                }
                catch (Exception failure) { error.Text = failure.Message; error.Visible = true; }
            };
            AcceptButton = Save; CancelButton = cancel;
            View.Finish(this);
            Height = Math.Min(Height, Screen.FromControl(this).WorkingArea.Height - 24);
        }
        public void SetAdvancedVisible(bool expanded)
        {
            if (advancedOpen == expanded) return;
            if (expanded) collapsedHeight = ClientSize.Height;
            else if (advanced.ContainsFocus) More.Focus();
            advancedOpen = expanded; advanced.Visible = expanded;
            More.Text = expanded ? "收起 ▴" : "更多 ▾";
            More.AccessibleDescription = expanded ? "已展开：工作目录和启动参数" : "已收起：工作目录和启动参数";
            advanced.PerformLayout();
            var area = Screen.FromControl(this).WorkingArea;
            int maximum = area.Height - Math.Max(40, Height - ClientSize.Height) - 24;
            int extra = advanced.GetPreferredSize(new Size(advanced.Width, 0)).Height + advanced.Margin.Vertical;
            ClientSize = new Size(ClientSize.Width, expanded ? Math.Min(collapsedHeight + extra, maximum) : collapsedHeight);
            if (Visible && Bottom > area.Bottom - 12) Top = Math.Max(area.Top + 12, area.Bottom - Height - 12);
        }
        private void UpdateHelp()
        {
            var choice = Adapter.SelectedItem as AdapterChoice; if (choice == null) return;
            switch (choice.Id)
            {
                case ManagedApp.ChatGpt: help.Text = "留空自动定位 Microsoft Store 版。策略在下次启动时应用。"; break;
                case ManagedApp.Claude: help.Text = "留空自动定位 Claude 桌面 App。策略在下次启动或重启时应用。"; break;
                case ManagedApp.EnvironmentAdapter: help.Text = "适配支持 HTTP_PROXY / HTTPS_PROXY 的 EXE。策略在下次启动时应用。"; break;
                default: help.Text = "启动所选 EXE。可在适配方式中选择代理环境变量支持。"; break;
            }
            Policy.Enabled = choice.Id == ManagedApp.ChatGpt || choice.Id == ManagedApp.Claude || choice.Id == ManagedApp.EnvironmentAdapter; if (!Policy.Enabled) Policy.SelectedIndex = 0;
        }
    }

    internal sealed class SettingsForm : AssistantForm
    {
        public readonly NumericUpDown Port = new NumericUpDown { Minimum = 1, Maximum = 65535, Width = 110, BackColor = View.Surface, ForeColor = View.Text, AccessibleName = "本地代理端口" };
        public readonly CheckBox AtLogin = new CheckBox { Text = "登录 Windows 时启动管理器", AutoSize = true };
        public readonly Button Save = View.Button("保存设置", 112, true);
        private readonly Settings original;
        public SettingsForm(Settings settings, bool loginEnabled, bool needsRecovery)
        {
            original = settings.Copy(); View.Prepare(this, "设置", new Size(600, 380)); var layout = View.Layout(this); View.Row(layout, View.Label("设置", true)); View.Row(layout, View.Label("本地 HTTP / Mixed 代理入口", false));
            var endpoint = new TableLayoutPanel { Dock = DockStyle.Top, Height = 32, ColumnCount = 3, RowCount = 1, Margin = new Padding(0, 0, 0, 14) };
            endpoint.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            endpoint.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); endpoint.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); endpoint.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var prefix = new Label { Text = "http://127.0.0.1:", AutoSize = false, Width = 132, Height = 32, Font = UiFonts.Value, ForeColor = View.Text, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 0, 8, 0) };
            Port.Anchor = AnchorStyles.Left; Port.Margin = Padding.Empty;
            endpoint.Controls.Add(prefix, 0, 0); endpoint.Controls.Add(Port, 1, 0); Port.Value = settings.port; View.Row(layout, endpoint);
            var explanation = View.Label("端口更改在应用下次使用代理启动时生效。", false); explanation.Font = UiFonts.Caption; explanation.MaximumSize = new Size(540, 0); View.Row(layout, explanation);
            AtLogin.Checked = loginEnabled; AtLogin.Margin = new Padding(0, 22, 0, 12); View.Row(layout, AtLogin);
            if (needsRecovery) { var recovery = View.Label("原配置无法读取。保存前将保留原文件副本。", false); recovery.ForeColor = View.Error; recovery.MaximumSize = new Size(540, 0); View.Row(layout, recovery); }
            var cancel = View.Button("取消", 88, false); Save.DialogResult = DialogResult.OK; cancel.DialogResult = DialogResult.Cancel; View.DialogActions(this, Save, cancel); AcceptButton = Save; CancelButton = cancel;
            View.Finish(this);
        }
        public Settings Selected { get { var value = original.Copy(); value.port = (int)Port.Value; return value; } }
    }

    internal sealed class DiagnosticsForm : AssistantForm
    {
        public DiagnosticsForm(Func<string> read, Action openDirectory)
        {
            View.Prepare(this, "诊断与日志", new Size(800, 530)); FormBorderStyle = FormBorderStyle.Sizable; MinimumSize = new Size(620, 420); MaximizeBox = true;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(28, 24, 28, 20), ColumnCount = 1, RowCount = 2 }; layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var heading = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = Padding.Empty };
            var version = View.Label("版本 " + Application.ProductVersion, false); version.Font = UiFonts.Caption; version.Margin = new Padding(0, 0, 0, 8);
            var title = View.Label("诊断与日志", true); title.Margin = new Padding(0, 0, 0, 6); heading.Controls.Add(title); heading.Controls.Add(version); layout.Controls.Add(heading, 0, 0);
            var text = View.Input("诊断内容"); text.Multiline = true; text.ReadOnly = true; text.WordWrap = false; text.ScrollBars = ScrollBars.Both; text.Font = new Font("Consolas", 9F); text.Text = read(); text.Select(0, 0); layout.Controls.Add(text, 0, 1);
            var refresh = View.Button("刷新日志", 112, false); var open = View.Button("打开数据目录", 144, false); refresh.Click += delegate { text.Text = read(); }; open.Click += delegate { openDirectory(); }; Controls.Add(layout); View.DialogActions(this, refresh, open);
            ActiveControl = refresh;
            View.Finish(this);
        }
    }
}
