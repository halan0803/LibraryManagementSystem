using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace LibraryManagementSystem.WinForms;

// Các control tự vẽ của giao diện: bo góc khử răng cưa, biểu tượng vẽ bằng font nên nét ở mọi DPI.

// Nút bo góc có trạng thái hover / nhấn / vô hiệu / focus.
internal sealed class NutBo : Button
{
    private bool hover, down;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public KieuNut Kieu { get; set; } = KieuNut.Phu;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? Glyph { get; set; }

    public NutBo()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        Cursor = Cursors.Hand;
        Font = AppTheme.Body;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = new Size(40, 38);
        Padding = new Padding(14, 0, 14, 0);
        Margin = new Padding(4);
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { down = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

    private int GlyphWidth => Glyph == null ? 0 : LogicalToDeviceUnits(Text.Length == 0 ? 18 : 24);

    public override Size GetPreferredSize(Size proposedSize)
    {
        var text = Text.Length == 0 ? Size.Empty : TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPrefix);
        int w = text.Width + GlyphWidth + (Text.Length == 0 ? LogicalToDeviceUnits(20) : Padding.Horizontal);
        int h = Math.Max(text.Height, Font.Height) + LogicalToDeviceUnits(16);
        return new Size(Math.Max(w, MinimumSize.Width), Math.Max(h, MinimumSize.Height));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(AppTheme.NenCha(this));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var (nen, chu, vien) = AppTheme.MauNut(Kieu, Enabled, hover, down);
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = AppTheme.Bo(rect, LogicalToDeviceUnits(8)))
        {
            if (nen != Color.Empty) { using var b = new SolidBrush(nen); g.FillPath(b, path); }
            if (vien != Color.Empty) { using var p = new Pen(vien); g.DrawPath(p, path); }
        }
        if (Focused && ShowFocusCues)
        {
            using var ring = AppTheme.Bo(Rectangle.Inflate(rect, -2, -2), LogicalToDeviceUnits(6));
            using var p = new Pen(Kieu == KieuNut.Chinh ? Color.FromArgb(200, Color.White) : Color.FromArgb(150, AppTheme.Accent), 1.5f);
            g.DrawPath(p, ring);
        }
        // Căn giữa cụm [biểu tượng + chữ].
        var flags = TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
        int textW = Text.Length == 0 ? 0 : TextRenderer.MeasureText(g, Text, Font, Size.Empty, flags).Width;
        int x = Math.Max(LogicalToDeviceUnits(6), (Width - textW - GlyphWidth) / 2);
        if (Glyph != null)
        {
            TextRenderer.DrawText(g, Glyph, AppTheme.SymbolSmall, new Rectangle(x, 0, GlyphWidth, Height), chu,
                flags | TextFormatFlags.HorizontalCenter);
            x += GlyphWidth;
        }
        if (textW > 0)
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x, 0, Width - x, Height), chu, flags | TextFormatFlags.EndEllipsis);
    }
}

// Khung thẻ trắng bo góc có viền mảnh; control con nằm trong vùng Padding.
internal class KhungThe : Panel
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Radius { get; set; } = 12;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color Vien { get; set; } = AppTheme.Line;

    public KhungThe()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = AppTheme.Surface;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(AppTheme.NenCha(this));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = AppTheme.Bo(new Rectangle(0, 0, Width - 1, Height - 1), LogicalToDeviceUnits(Radius));
        using var b = new SolidBrush(BackColor);
        g.FillPath(b, path);
        if (Vien != Color.Empty) { using var p = new Pen(Vien); g.DrawPath(p, path); }
    }
}

// Thẻ chỉ số trên trang chủ: biểu tượng trong chấm tròn màu, số lớn, nhãn. Bấm để mở danh sách chi tiết.
internal sealed class TheChiSo : Control
{
    private readonly string nhan, giaTri, icon;
    private readonly Color mau, mauNhat;
    private bool hover;

    public TheChiSo(string nhan, string giaTri, string icon, Color mau, Color mauNhat)
    {
        (this.nhan, this.giaTri, this.icon, this.mau, this.mauNhat) = (nhan, giaTri, icon, mau, mauNhat);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.StandardClick, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        AccessibleRole = AccessibleRole.PushButton;
        AccessibleName = $"{nhan} · {giaTri}";
        Margin = new Padding(6);
    }

    protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Enter or Keys.Space) { e.Handled = true; OnClick(EventArgs.Empty); }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(AppTheme.NenCha(this));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = AppTheme.Bo(rect, LogicalToDeviceUnits(12)))
        {
            g.FillPath(Brushes.White, path);
            using var p = new Pen(hover || Focused ? mau : AppTheme.Line, hover || Focused ? 1.5f : 1f);
            g.DrawPath(p, path);
        }
        int pad = LogicalToDeviceUnits(16), chip = LogicalToDeviceUnits(38);
        var tron = new Rectangle(pad, pad, chip, chip);
        using (var b = new SolidBrush(mauNhat)) g.FillEllipse(b, tron);
        const TextFormatFlags giua = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
        TextRenderer.DrawText(g, icon, AppTheme.Symbol, tron, mau, giua);
        TextRenderer.DrawText(g, "\uE72A", AppTheme.SymbolSmall,
            new Rectangle(Width - pad - chip, pad, chip, chip), hover ? mau : AppTheme.Faint,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        const TextFormatFlags trai = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
        int w = Width - pad * 2;
        var font = TextRenderer.MeasureText(giaTri, AppTheme.Number).Width <= w ? AppTheme.Number : AppTheme.Section;
        int yLabel = Height - pad - AppTheme.Small.Height;
        int yNumber = yLabel - font.Height - LogicalToDeviceUnits(2);
        TextRenderer.DrawText(g, giaTri, font, new Rectangle(pad, yNumber, w, font.Height), AppTheme.Ink, trai);
        TextRenderer.DrawText(g, nhan, AppTheme.Small, new Rectangle(pad, yLabel, w, AppTheme.Small.Height + 2), AppTheme.Muted, trai);
    }
}

// Ảnh đại diện tròn với chữ cái đầu của tên đăng nhập.
internal sealed class AnhDaiDien : Control
{
    public AnhDaiDien(string ten)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Text = ten.Length == 0 ? "?" : ten[..1].ToUpperInvariant();
        Size = new Size(36, 36);
        Margin = new Padding(4, 6, 6, 4);
        AccessibleRole = AccessibleRole.Graphic;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(AppTheme.NenCha(this));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var b = new SolidBrush(AppTheme.AccentSoft)) g.FillEllipse(b, r);
        TextRenderer.DrawText(g, Text, AppTheme.Strong, r, AppTheme.Accent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

// Ô nhập kiểu biểu mẫu web: viền bo góc, biểu tượng bên trái, viền màu nhấn khi đang gõ, viền đỏ khi lỗi.
// Ô mật khẩu có thêm nút con mắt bên phải để hiện/ẩn.
internal sealed class OTruong : Control
{
    private readonly string glyph;
    private readonly bool matKhau;
    private bool hien, loi, hoverMat;

    public TextBox Hop { get; }

    // Bề rộng mong muốn (đơn vị logic 96 DPI) khi ô không giãn theo Dock.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Rong { get; set; } = 240;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Loi { get => loi; set { loi = value; Invalidate(); } }

    public OTruong(string glyph, string ten, Font font, bool matKhau = false, TextBox? hop = null)
    {
        Hop = hop ?? new TextBox();
        Hop.BorderStyle = BorderStyle.None;
        Hop.Margin = Padding.Empty;
        this.glyph = glyph;
        this.matKhau = matKhau;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        BackColor = AppTheme.Surface;
        Cursor = Cursors.IBeam;
        // Bật AutoSize để TableLayoutPanel lấy chiều cao từ GetPreferredSize (control tự vẽ mặc định cao 0).
        AutoSize = true;
        Hop.Font = font;
        Hop.BackColor = AppTheme.Surface;
        Hop.ForeColor = AppTheme.Ink;
        Hop.AccessibleName = ten;
        Hop.UseSystemPasswordChar = matKhau;
        Hop.GotFocus += (_, _) => Invalidate();
        Hop.LostFocus += (_, _) => Invalidate();
        Hop.TextChanged += (_, _) => Loi = false;
        Controls.Add(Hop);
    }

    private Rectangle VungMat => new(Width - LogicalToDeviceUnits(42), 0, LogicalToDeviceUnits(42), Height);

    public int ChieuCao => Hop.PreferredHeight + LogicalToDeviceUnits(22);

    public override Size GetPreferredSize(Size proposedSize) =>
        new(Dock == DockStyle.Fill ? Math.Max(proposedSize.Width, LogicalToDeviceUnits(200)) : LogicalToDeviceUnits(Rong), ChieuCao);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int left = LogicalToDeviceUnits(42), right = matKhau ? LogicalToDeviceUnits(44) : LogicalToDeviceUnits(14);
        Hop.SetBounds(left, (Height - Hop.Height) / 2, Math.Max(10, Width - left - right), Hop.Height);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (matKhau && VungMat.Contains(e.Location))
        {
            hien = !hien;
            Hop.UseSystemPasswordChar = !hien;
            Hop.SelectionStart = Hop.TextLength;
            Invalidate();
        }
        Hop.Focus();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool tren = matKhau && VungMat.Contains(e.Location);
        Cursor = tren ? Cursors.Hand : Cursors.IBeam;
        if (tren != hoverMat) { hoverMat = tren; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e) { hoverMat = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(AppTheme.NenCha(this));
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        bool focus = Hop.Focused;
        var vien = loi ? AppTheme.Danger : focus ? AppTheme.Accent : AppTheme.LineStrong;
        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        using (var path = AppTheme.Bo(rect, LogicalToDeviceUnits(8)))
        {
            g.FillPath(Brushes.White, path);
            using var pen = new Pen(vien, focus || loi ? 2f : 1f);
            g.DrawPath(pen, path);
        }
        const TextFormatFlags giua = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
        TextRenderer.DrawText(g, glyph, AppTheme.SymbolSmall, new Rectangle(0, 0, LogicalToDeviceUnits(42), Height),
            focus ? AppTheme.Accent : AppTheme.Faint, giua);
        if (matKhau)
            // Mắt mở (đang hiện mật khẩu) tô màu nhấn; mắt thường màu xám.
            TextRenderer.DrawText(g, "\uE7B3", AppTheme.SymbolSmall, VungMat,
                hien ? AppTheme.Accent : hoverMat ? AppTheme.Ink : AppTheme.Faint, giua);
    }
}

// Vùng nhiều trang có đầu tab phẳng (chữ + gạch chân màu nhấn), thay cho TabControl kiểu hệ thống.
// Mỗi trang là một control bất kỳ; chỉ trang đang chọn được hiện.
internal sealed class KhuTab : KhungThe
{
    private readonly List<(string Ten, Control Trang)> trang = new();
    private readonly Panel host = new() { Dock = DockStyle.Fill, BackColor = AppTheme.Surface };
    private readonly DauTab dau;

    public int Chon { get; private set; } = -1;
    public event EventHandler? DoiTrang;

    public KhuTab()
    {
        dau = new DauTab(this) { Dock = DockStyle.Top };
        Controls.Add(host);
        Controls.Add(dau);
    }

    public void Them(string ten, Control noiDung)
    {
        noiDung.Dock = DockStyle.Fill;
        noiDung.Visible = false;
        trang.Add((ten, noiDung));
        host.Controls.Add(noiDung);
        if (Chon < 0) ChonTrang(0); else dau.Invalidate();
    }

    public void DatTen(int i, string ten)
    {
        if (i < 0 || i >= trang.Count || trang[i].Ten == ten) return;
        trang[i] = (ten, trang[i].Trang);
        dau.Invalidate();
    }

    public void ChonTrang(int i)
    {
        if (trang.Count == 0) return;
        i = ((i % trang.Count) + trang.Count) % trang.Count;
        for (int k = 0; k < trang.Count; k++) trang[k].Trang.Visible = k == i;
        bool doi = Chon != i;
        Chon = i;
        dau.Invalidate();
        if (doi) DoiTrang?.Invoke(this, EventArgs.Empty);
    }

    private sealed class DauTab : Control
    {
        private readonly KhuTab owner;
        private int hover = -1;

        public DauTab(KhuTab owner)
        {
            this.owner = owner;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = AppTheme.Surface;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PageTabList;
            Height = AppTheme.Strong.Height + LogicalToDeviceUnits(24);
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            Height = AppTheme.Strong.Height + LogicalToDeviceUnits(24);
        }

        private List<Rectangle> Vung()
        {
            var list = new List<Rectangle>();
            int x = LogicalToDeviceUnits(4);
            foreach (var (ten, _) in owner.trang)
            {
                int w = TextRenderer.MeasureText(ten, AppTheme.Strong).Width + LogicalToDeviceUnits(28);
                list.Add(new Rectangle(x, 0, w, Height));
                x += w + LogicalToDeviceUnits(2);
            }
            return list;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int i = Vung().FindIndex(r => r.Contains(e.Location));
            if (i != hover) { hover = i; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int i = Vung().FindIndex(r => r.Contains(e.Location));
            if (i >= 0) owner.ChonTrang(i);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            using (var line = new Pen(AppTheme.Line)) g.DrawLine(line, 0, Height - 1, Width, Height - 1);
            var vung = Vung();
            for (int i = 0; i < vung.Count; i++)
            {
                bool chon = i == owner.Chon;
                var mau = chon ? AppTheme.Accent : i == hover ? AppTheme.Ink : AppTheme.Muted;
                TextRenderer.DrawText(g, owner.trang[i].Ten, chon ? AppTheme.Strong : AppTheme.Body, vung[i], mau,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                if (chon)
                {
                    using var b = new SolidBrush(AppTheme.Accent);
                    int h = LogicalToDeviceUnits(3), inset = LogicalToDeviceUnits(10);
                    g.FillRectangle(b, vung[i].X + inset, Height - h, vung[i].Width - inset * 2, h);
                }
            }
        }
    }
}
