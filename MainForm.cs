using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

namespace InventoryPro_After
{
    public class MainForm : Form
    {
        // ── Design tokens ─────────────────────────────────────────────────────
        private static readonly Color BgApp       = Color.FromArgb(15, 25, 35);
        private static readonly Color BgSidebar   = Color.FromArgb(20, 30, 43);
        private static readonly Color BgSurface   = Color.FromArgb(26, 37, 53);
        private static readonly Color BgInput     = Color.FromArgb(22, 32, 48);
        private static readonly Color Accent      = Color.FromArgb(74, 142, 245);
        private static readonly Color TextPrimary = Color.FromArgb(232, 238, 247);
        private static readonly Color TextSecondary = Color.FromArgb(122, 144, 168);
        private static readonly Color TextMuted   = Color.FromArgb(74, 94, 114);
        private static readonly Color BorderColor = Color.FromArgb(15, 255, 255, 255);
        private static readonly Color Success     = Color.FromArgb(52, 199, 128);
        private static readonly Color Warning     = Color.FromArgb(245, 166, 35);
        private static readonly Color Danger      = Color.FromArgb(245, 90, 90);

        // ── Fonts ─────────────────────────────────────────────────────────────
        private readonly Font _fontH1    = new Font("Segoe UI", 13f, FontStyle.Bold);
        private readonly Font _fontH2    = new Font("Segoe UI", 10f, FontStyle.Regular);
        private readonly Font _fontBody  = new Font("Segoe UI", 9f,  FontStyle.Regular);
        private readonly Font _fontSmall = new Font("Segoe UI", 8f,  FontStyle.Regular);
        private readonly Font _fontMono  = new Font("Consolas",  8.5f, FontStyle.Regular);

        // ── Controls ──────────────────────────────────────────────────────────
        private Panel pnlSidebar, pnlMain, pnlTitleBar, pnlTopBar, pnlStats, pnlContent, pnlBottomBar;
        private Label lblPageTitle, lblPageSub;
        private TextBox txtSearch;
        private ComboBox cmbCatFilter, cmbStatusFilter;
        private FlatButton btnAddItem, btnExport, btnPrint;
        private DataGridView dgv;
        private StatCard scTotal, scValue, scLowStock, scOutOfStock;
        private Label lblPageInfo;
        private FlatButton btnPagePrev, btnPageNext;
        private Panel[] pageButtons;
        private NavItem navInventory, navOrders, navSuppliers, navReports, navSettings;

        // ── Data ──────────────────────────────────────────────────────────────
        private List<InventoryItem> _allItems;
        private List<InventoryItem> _filtered;
        private int _page = 1;
        private const int PageSize = 10;

        public MainForm()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            InitUI();
            LoadData();
            ApplyFilter();

            // Remove default title bar
            FormBorderStyle = FormBorderStyle.None;
            StartPosition   = FormStartPosition.CenterScreen;
            Size            = new Size(960, 640);
            BackColor       = BgApp;
        }

        // ══════════════════════════════════════════════════════════════════════
        //   UI CONSTRUCTION
        // ══════════════════════════════════════════════════════════════════════
        private void InitUI()
        {
            BuildTitleBar();
            BuildSidebar();
            BuildMain();
            SuspendLayout();
            Controls.Add(pnlTitleBar);
            Controls.Add(pnlSidebar);
            Controls.Add(pnlMain);
            ResumeLayout(false);
        }

        private void BuildTitleBar()
        {
            pnlTitleBar = new Panel
            {
                BackColor = BgSidebar,
                Dock = DockStyle.None,
                Location = new Point(0, 0),
                Size = new Size(960, 40)
            };

            // Traffic-light dots
            int[] dotColors = { 0xFF5F57, 0xFFBD2E, 0x28C840 };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var dot = new Panel
                {
                    Size = new Size(12, 12),
                    Location = new Point(14 + i * 18, 14),
                    BackColor = Color.FromArgb(dotColors[i]),
                    Cursor = Cursors.Hand
                };
                dot.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.FillEllipse(new SolidBrush(((Panel)s).BackColor), 0, 0, 11, 11);
                };
                dot.Region = new Region(Ellipse(new Rectangle(0, 0, 12, 12)));
                if (idx == 2) dot.Click += (s, e) => Close();
                if (idx == 1) dot.Click += (s, e) => WindowState = FormWindowState.Minimized;
                pnlTitleBar.Controls.Add(dot);
            }

            var lblTitle = new Label
            {
                Text = "InventoryPro",
                Font = _fontBody,
                ForeColor = TextSecondary,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                Dock = DockStyle.Fill
            };
            pnlTitleBar.Controls.Add(lblTitle);

            // Make window draggable
            pnlTitleBar.MouseDown += (s, e) => {
                if (e.Button == MouseButtons.Left)
                { ReleaseCapture(); SendMessage(Handle, 0xA1, 0x2, 0); }
            };
            lblTitle.MouseDown += (s, e) => {
                if (e.Button == MouseButtons.Left)
                { ReleaseCapture(); SendMessage(Handle, 0xA1, 0x2, 0); }
            };
        }

        private void BuildSidebar()
        {
            pnlSidebar = new Panel
            {
                BackColor = BgSidebar,
                Location = new Point(0, 40),
                Size = new Size(200, 600)
            };

            // Logo
            var pnlLogo = new Panel { Location = new Point(0, 0), Size = new Size(200, 56), BackColor = Color.Transparent };
            var lblLogo = new Label { Text = "InvPro", Font = _fontH1, ForeColor = TextPrimary, AutoSize = true, Location = new Point(52, 12) };
            var lblVer  = new Label { Text = "v2.1",   Font = _fontSmall, ForeColor = TextMuted, AutoSize = true, Location = new Point(54, 32) };
            var pnlLogoIcon = new Panel { Size = new Size(32, 32), Location = new Point(12, 12), BackColor = Color.FromArgb(20, Accent) };
            pnlLogoIcon.Paint += (s, e) => {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var path = RoundedRect(new RectangleF(0, 0, 31, 31), 6);
                e.Graphics.FillPath(new SolidBrush(Color.FromArgb(20, Accent)), path);
                e.Graphics.DrawPath(new Pen(Color.FromArgb(60, Accent), 1), path);
                TextRenderer.DrawText(e.Graphics, "📦", new Font("Segoe UI", 13f), new Rectangle(0, 0, 32, 32),
                    Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            pnlLogo.Controls.AddRange(new Control[] { pnlLogoIcon, lblLogo, lblVer });
            pnlSidebar.Controls.Add(pnlLogo);

            // Separator
            AddSep(pnlSidebar, 56);

            // Nav items
            int y = 68;
            AddNavLabel(pnlSidebar, "MAIN", ref y);

            navInventory  = AddNav(pnlSidebar, "▦", "Inventory",       ref y, true);
            navOrders     = AddNav(pnlSidebar, "🛒","Purchase Orders",  ref y, false, 3);
            navSuppliers  = AddNav(pnlSidebar, "🏢","Suppliers",        ref y);

            AddSep(pnlSidebar, y); y += 8;
            AddNavLabel(pnlSidebar, "ANALYTICS", ref y);
            AddNav(pnlSidebar, "📊", "Reports", ref y);
            AddNav(pnlSidebar, "📈", "Trends",  ref y);

            AddSep(pnlSidebar, y); y += 8;
            AddNavLabel(pnlSidebar, "SYSTEM", ref y);
            AddNav(pnlSidebar, "⚙", "Settings", ref y);

            // Footer user
            AddSep(pnlSidebar, 545);
            var pnlUser = new Panel { Location = new Point(0, 553), Size = new Size(200, 44), BackColor = Color.Transparent, Cursor = Cursors.Hand };
            var avatar  = new Panel { Size = new Size(28, 28), Location = new Point(10, 8), BackColor = Color.FromArgb(20, Accent) };
            avatar.Paint += (s, e) => {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.FillEllipse(new SolidBrush(Color.FromArgb(20, Accent)), 0, 0, 27, 27);
                TextRenderer.DrawText(e.Graphics, "AD", new Font("Segoe UI", 8f, FontStyle.Bold),
                    new Rectangle(0, 0, 28, 28), Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            avatar.Region = new Region(Ellipse(new Rectangle(0, 0, 28, 28)));
            var lblUser = new Label { Text = "Admin", Font = _fontBody, ForeColor = TextPrimary, AutoSize = true, Location = new Point(46, 10) };
            var lblRole = new Label { Text = "Administrator", Font = _fontSmall, ForeColor = TextMuted, AutoSize = true, Location = new Point(46, 26) };
            pnlUser.Controls.AddRange(new Control[] { avatar, lblUser, lblRole });
            pnlSidebar.Controls.Add(pnlUser);
        }

        private void BuildMain()
        {
            pnlMain = new Panel { BackColor = BgApp, Location = new Point(200, 40), Size = new Size(760, 600) };

            // Top bar
            pnlTopBar = new Panel { BackColor = Color.Transparent, Dock = DockStyle.None, Location = new Point(0, 0), Size = new Size(760, 58) };
            lblPageTitle = new Label { Text = "Inventory", Font = _fontH1, ForeColor = TextPrimary, AutoSize = true, Location = new Point(20, 10) };
            lblPageSub   = new Label { Text = "38 items across 3 categories", Font = _fontSmall, ForeColor = TextMuted, AutoSize = true, Location = new Point(21, 32) };

            btnAddItem = new FlatButton { Text = "+ Add Item", Style = FlatButton.ButtonStyle.Primary, Location = new Point(650, 14), Size = new Size(90, 30) };
            btnExport  = new FlatButton { Text = "⬇ Export",  Style = FlatButton.ButtonStyle.Ghost,   Location = new Point(556, 14), Size = new Size(88, 30) };
            btnPrint   = new FlatButton { Text = "🖨 Print",   Style = FlatButton.ButtonStyle.Ghost,   Location = new Point(462, 14), Size = new Size(88, 30) };

            pnlTopBar.Controls.AddRange(new Control[] { lblPageTitle, lblPageSub, btnAddItem, btnExport, btnPrint });
            AddHorizSep(pnlTopBar, 57);
            pnlMain.Controls.Add(pnlTopBar);

            // Stats row
            pnlStats = new Panel { BackColor = Color.Transparent, Location = new Point(0, 58), Size = new Size(760, 80) };
            scTotal      = new StatCard { LabelText = "Total Items",   ValueText = "38",      SubText = "Across all categories", ValueColor = TextPrimary,  Location = new Point(12, 10),  Size = new Size(170, 60) };
            scValue      = new StatCard { LabelText = "Total Value",   ValueText = "$24.9k",  SubText = "Inventory value",       ValueColor = Success,       Location = new Point(192, 10), Size = new Size(170, 60) };
            scLowStock   = new StatCard { LabelText = "Low Stock",     ValueText = "6",       SubText = "Below threshold",       ValueColor = Warning,       Location = new Point(372, 10), Size = new Size(170, 60) };
            scOutOfStock = new StatCard { LabelText = "Out of Stock",  ValueText = "2",       SubText = "Needs reorder",         ValueColor = Danger,        Location = new Point(552, 10), Size = new Size(170, 60) };
            pnlStats.Controls.AddRange(new Control[] { scTotal, scValue, scLowStock, scOutOfStock });
            AddHorizSep(pnlStats, 78);
            pnlMain.Controls.Add(pnlStats);

            // Content area with filter bar + grid
            pnlContent = new Panel { BackColor = Color.Transparent, Location = new Point(0, 138), Size = new Size(760, 420) };

            // Filter bar
            txtSearch = new TextBox
            {
                Location = new Point(12, 8), Size = new Size(220, 24),
                BackColor = BgSurface, ForeColor = TextSecondary,
                BorderStyle = BorderStyle.None,
                Font = _fontBody, Text = "Search items..."
            };
            StyleRoundPanel(txtSearch);

            cmbCatFilter = StyledCombo(new Point(244, 8), 140, new[] { "All Categories", "Electronics", "Furniture", "Stationery" });
            cmbStatusFilter = StyledCombo(new Point(396, 8), 130, new[] { "All Status", "Active", "Low Stock", "Out of Stock" });

            pnlContent.Controls.AddRange(new Control[] { txtSearch, cmbCatFilter, cmbStatusFilter });

            // DataGridView
            dgv = new DataGridView
            {
                Location = new Point(0, 44),
                Size = new Size(760, 330),
                BackgroundColor = BgApp,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                GridColor = BgApp,
                Font = _fontBody,
                ColumnHeadersHeight = 36,
                RowTemplate = { Height = 40 }
            };

            // Header style
            dgv.ColumnHeadersDefaultCellStyle.BackColor  = BgApp;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor  = TextMuted;
            dgv.ColumnHeadersDefaultCellStyle.Font       = new Font("Segoe UI", 8f, FontStyle.Regular);
            dgv.ColumnHeadersDefaultCellStyle.Padding    = new Padding(12, 0, 0, 0);
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.EnableHeadersVisualStyles = false;

            // Row style
            dgv.DefaultCellStyle.BackColor  = BgApp;
            dgv.DefaultCellStyle.ForeColor  = TextSecondary;
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(20, Accent);
            dgv.DefaultCellStyle.SelectionForeColor = TextPrimary;
            dgv.DefaultCellStyle.Padding    = new Padding(12, 0, 0, 0);
            dgv.AlternatingRowsDefaultCellStyle.BackColor = BgApp;

            // Columns
            var cols = new (string name, string header, int weight, bool mono)[]
            {
                ("colId",      "ID",           40,  true),
                ("colName",    "ITEM NAME",     130, false),
                ("colCat",     "CATEGORY",      80,  false),
                ("colQty",     "IN STOCK",      55,  false),
                ("colPrice",   "UNIT PRICE",    70,  true),
                ("colSupplier","SUPPLIER",      100, false),
                ("colUpdated", "LAST UPDATED",  90,  false),
                ("colStatus",  "STATUS",        80,  false),
            };
            foreach (var (name, header, weight, mono) in cols)
            {
                var col = new DataGridViewTextBoxColumn { Name = name, HeaderText = header, FillWeight = weight };
                if (mono) col.DefaultCellStyle.Font = _fontMono;
                dgv.Columns.Add(col);
            }

            dgv.CellPainting += Dgv_CellPainting;
            dgv.SelectionChanged += Dgv_SelectionChanged;
            txtSearch.GotFocus  += (s, e) => { if (txtSearch.Text == "Search items...") txtSearch.Text = ""; txtSearch.ForeColor = TextPrimary; };
            txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "Search items..."; txtSearch.ForeColor = TextSecondary; } };
            txtSearch.TextChanged += (s, e) => { if (txtSearch.Text != "Search items...") ApplyFilter(); };
            cmbCatFilter.SelectedIndexChanged    += (s, e) => ApplyFilter();
            cmbStatusFilter.SelectedIndexChanged += (s, e) => ApplyFilter();

            pnlContent.Controls.Add(dgv);
            pnlMain.Controls.Add(pnlContent);

            // Bottom bar
            pnlBottomBar = new Panel { BackColor = Color.Transparent, Location = new Point(0, 558), Size = new Size(760, 42) };
            AddHorizSep(pnlBottomBar, 0);
            lblPageInfo = new Label { Text = "Showing 10 of 38 items", Font = _fontSmall, ForeColor = TextMuted, AutoSize = true, Location = new Point(14, 14) };
            btnPagePrev = new FlatButton { Text = "‹", Style = FlatButton.ButtonStyle.Ghost, Location = new Point(560, 8), Size = new Size(28, 26) };
            btnPageNext = new FlatButton { Text = "›", Style = FlatButton.ButtonStyle.Ghost, Location = new Point(720, 8), Size = new Size(28, 26) };
            btnPagePrev.Click += (s, e) => { if (_page > 1) { _page--; RefreshGrid(); } };
            btnPageNext.Click += (s, e) => { int total = (int)Math.Ceiling(_filtered.Count / (double)PageSize); if (_page < total) { _page++; RefreshGrid(); } };

            pageButtons = new Panel[4];
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                pageButtons[i] = new Panel { Size = new Size(28, 26), Location = new Point(592 + i * 32, 8), Cursor = Cursors.Hand };
                pageButtons[i].Click += (s, e) => { _page = idx + 1; RefreshGrid(); };
                pageButtons[i].Paint += PageButton_Paint;
                pnlBottomBar.Controls.Add(pageButtons[i]);
            }

            pnlBottomBar.Controls.AddRange(new Control[] { lblPageInfo, btnPagePrev, btnPageNext });
            pnlMain.Controls.Add(pnlBottomBar);
        }

        // ══════════════════════════════════════════════════════════════════════
        //   PAINTING HELPERS
        // ══════════════════════════════════════════════════════════════════════
        private void PageButton_Paint(object sender, PaintEventArgs e)
        {
            var panel = (Panel)sender;
            int pageNum = Array.IndexOf(pageButtons, panel) + 1;
            bool active = pageNum == _page;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (active)
            {
                using var path = RoundedRect(new RectangleF(0, 0, 27, 25), 5);
                g.FillPath(new SolidBrush(Accent), path);
            }
            else
            {
                using var path = RoundedRect(new RectangleF(0, 0, 27, 25), 5);
                g.DrawPath(new Pen(BorderColor, 1), path);
            }

            TextRenderer.DrawText(g, pageNum.ToString(), _fontBody,
                new Rectangle(0, 0, 28, 26),
                active ? Color.White : TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private void Dgv_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0) return;

            e.PaintBackground(e.ClipBounds, true);

            // Bottom row separator
            using var pen = new Pen(Color.FromArgb(8, 255, 255, 255), 1);
            e.Graphics.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Bottom - 1,
                                     e.CellBounds.Right, e.CellBounds.Bottom - 1);

            // Status badge column
            if (e.ColumnIndex == dgv.Columns["colStatus"].Index && e.Value != null)
            {
                string status = e.Value.ToString();
                Color bg, fg;
                switch (status)
                {
                    case "Low Stock":    bg = Color.FromArgb(30, 245, 166, 35); fg = Warning; break;
                    case "Out of Stock": bg = Color.FromArgb(30, 245, 90, 90);  fg = Danger;  break;
                    default:             bg = Color.FromArgb(25, 52, 199, 128); fg = Success; break;
                }
                var badgeFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
                var textSize  = TextRenderer.MeasureText(status, badgeFont);
                int bw = textSize.Width + 14, bh = 18;
                int bx = e.CellBounds.X + 12, by = e.CellBounds.Y + (e.CellBounds.Height - bh) / 2;
                using var path = RoundedRect(new RectangleF(bx, by, bw, bh), 9);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.FillPath(new SolidBrush(bg), path);
                TextRenderer.DrawText(e.Graphics, status, badgeFont,
                    new Rectangle(bx, by, bw, bh), fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                e.Handled = true;
                return;
            }

            // Primary text for name/qty columns
            if (e.ColumnIndex == dgv.Columns["colName"].Index ||
                e.ColumnIndex == dgv.Columns["colQty"].Index)
            {
                // Apply the primary text styling and paint once
                e.CellStyle.ForeColor = TextPrimary;
                e.CellStyle.Font = _fontBody;
                e.PaintContent(e.ClipBounds);
                e.Handled = true;
            }
        }

        private void AddHorizSep(Control parent, int y)
        {
            var sep = new Panel { Location = new Point(0, y), Size = new Size(parent.Width, 1), BackColor = Color.FromArgb(15, 255, 255, 255) };
            parent.Controls.Add(sep);
        }

        private void AddSep(Control parent, int y)
        {
            var sep = new Panel { Location = new Point(0, y), Size = new Size(200, 1), BackColor = Color.FromArgb(15, 255, 255, 255) };
            parent.Controls.Add(sep);
        }

        private void AddNavLabel(Control parent, string text, ref int y)
        {
            var lbl = new Label { Text = text, Font = new Font("Segoe UI", 7.5f, FontStyle.Bold), ForeColor = TextMuted,
                AutoSize = false, Location = new Point(16, y), Size = new Size(180, 16) };
            parent.Controls.Add(lbl);
            y += 20;
        }

        private NavItem AddNav(Control parent, string icon, string text, ref int y,
            bool active = false, int badge = 0)
        {
            var nav = new NavItem { Icon = icon, Text = text, Active = active, BadgeCount = badge,
                Location = new Point(0, y), Size = new Size(200, 36), BackColor = Color.Transparent };
            parent.Controls.Add(nav);
            y += 37;
            return nav;
        }

        private ComboBox StyledCombo(Point loc, int width, string[] items)
        {
            var cmb = new ComboBox
            {
                Location = loc, Size = new Size(width, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = BgSurface, ForeColor = TextSecondary,
                FlatStyle = FlatStyle.Flat, Font = _fontBody
            };
            cmb.Items.AddRange(items);
            cmb.SelectedIndex = 0;
            return cmb;
        }

        private void StyleRoundPanel(Control c)
        {
            var wrap = new Panel { Location = new Point(c.Left - 8, c.Top - 4), Size = new Size(c.Width + 16, c.Height + 8), BackColor = BgSurface };
            c.Location = new Point(8, 4);
            wrap.Controls.Add(c);
            // This keeps it simple — in a real app use a custom UserControl panel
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

        private static GraphicsPath Ellipse(Rectangle r)
        {
            var path = new GraphicsPath();
            path.AddEllipse(r);
            return path;
        }

        // ══════════════════════════════════════════════════════════════════════
        //   DATA
        // ══════════════════════════════════════════════════════════════════════
        private void LoadData()
        {
            _allItems = new List<InventoryItem>
            {
                new InventoryItem(1001, "Dell Monitor 24\"",      "Electronics", 12,  249.99m, "TechDist Inc",  new DateTime(2024,3,11), "Active"),
                new InventoryItem(1002, "Office Chair (Black)",   "Furniture",    5,  189.00m, "FurnCo Ltd",    new DateTime(2024,3,9),  "Active"),
                new InventoryItem(1003, "A4 Paper (500 sheets)",  "Stationery", 142,    6.50m, "OfficeDepot",   new DateTime(2024,3,10), "Active"),
                new InventoryItem(1004, "USB-C Hub 7-port",       "Electronics",  3,   39.99m, "TechDist Inc",  new DateTime(2024,3,8),  "Low Stock"),
                new InventoryItem(1005, "Standing Desk",          "Furniture",    0,  549.00m, "FurnCo Ltd",    new DateTime(2024,3,7),  "Out of Stock"),
                new InventoryItem(1006, "Stapler (Heavy Duty)",   "Stationery",  28,   12.00m, "OfficeDepot",   new DateTime(2024,3,6),  "Active"),
                new InventoryItem(1007, "Logitech MX Keys",       "Electronics",  7,   99.99m, "TechDist Inc",  new DateTime(2024,3,5),  "Active"),
                new InventoryItem(1008, "Filing Cabinet (3-draw)","Furniture",    2,  210.00m, "FurnCo Ltd",    new DateTime(2024,3,4),  "Low Stock"),
                new InventoryItem(1009, "Whiteboard Markers",     "Stationery",  55,    3.20m, "OfficeDepot",   new DateTime(2024,3,3),  "Active"),
                new InventoryItem(1010, "Power Strip (6-outlet)", "Electronics",  9,   22.50m, "TechDist Inc",  new DateTime(2024,3,2),  "Active"),
            };
        }

        private void ApplyFilter()
        {
            var q = _allItems.AsEnumerable();
            if (txtSearch.Text.Length > 0 && txtSearch.Text != "Search items...")
                q = q.Where(i => i.Name.IndexOf(txtSearch.Text, StringComparison.OrdinalIgnoreCase) >= 0);
            if (cmbCatFilter?.SelectedIndex > 0)
                q = q.Where(i => i.Category == cmbCatFilter.SelectedItem.ToString());
            if (cmbStatusFilter?.SelectedIndex > 0)
                q = q.Where(i => i.Status == cmbStatusFilter.SelectedItem.ToString());

            _filtered = q.ToList();
            _page = 1;
            RefreshGrid();
        }

        private void RefreshGrid()
        {
            dgv.Rows.Clear();
            int total = Math.Max(1, (int)Math.Ceiling(_filtered.Count / (double)PageSize));
            _page = Math.Clamp(_page, 1, total);

            foreach (var item in _filtered.Skip((_page - 1) * PageSize).Take(PageSize))
                dgv.Rows.Add(item.Id, item.Name, item.Category, item.Qty,
                    item.Price.ToString("C"), item.Supplier,
                    item.LastUpdated.ToString("d MMM yyyy"), item.Status);

            lblPageInfo.Text = $"Showing {Math.Min(PageSize, _filtered.Count)} of {_filtered.Count} items";

            foreach (var btn in pageButtons)
                btn.Invalidate();
        }

        private void Dgv_SelectionChanged(object sender, EventArgs e) { /* extend: load detail panel */ }

        // ── P/Invoke for borderless dragging ──────────────────────────────────
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            // Outer border on the whole window
            using var pen = new Pen(Color.FromArgb(25, 255, 255, 255), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }
}
