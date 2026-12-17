using LibraryManagementSystem.Application.Services;
using LibraryManagementSystem.Domain.Exceptions;
using FormsApp = System.Windows.Forms.Application;

namespace LibraryManagementSystem.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        FormsApp.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        FormsApp.EnableVisualStyles();
        FormsApp.SetCompatibleTextRenderingDefault(false);
        FormsApp.AddMessageFilter(new CuonChuot());
        try
        {
            var boot = new AppBootstrapper(AppContext.BaseDirectory);
            var path = Path.Combine(AppContext.BaseDirectory, "Data", "demo-thu-vien.json");
            using var app = KhoiTaoDemo.Mo(boot, path);
            while (true)
            {
                using var login = new DangNhap(app);
                if (login.ShowDialog() != DialogResult.OK || login.Phien is not { } session) break;
                try { using var main = new ThuVien(app, session, login.TenDangNhap, boot.DongHo); main.ShowDialog(); }
                finally { app.TaiKhoan.DangXuat(session); }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Không thể mở thư viện", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

// Màn hình đăng nhập theo kiểu các hệ thống nghiệp vụ thực tế:
// - không hiện tài khoản mẫu; lỗi hiển thị trong hộp cảnh báo, ô sai được viền đỏ;
// - ô nhập có biểu tượng, nút con mắt hiện mật khẩu, cảnh báo Caps Lock;
// - ghi nhớ tên đăng nhập (chỉ tên, không lưu mật khẩu) trên máy này;
// - mọi kích thước tính theo DPI thực, cửa sổ phóng to được, hẹp thì ẩn cột giới thiệu, thấp thì cuộn.
internal sealed class DangNhap : Form
{
    public PhienLamViec? Phien { get; private set; }
    public string TenDangNhap { get; private set; } = "";

    private static readonly string FileGhiNho = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuanLyThuVien", "ten-dang-nhap.txt");

    private readonly TableLayoutPanel root = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
    private readonly Panel brand = new() { Dock = DockStyle.Fill, BackColor = AppTheme.Nav, Margin = Padding.Empty };
    private readonly Panel right = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = AppTheme.Surface, Margin = Padding.Empty };
    private readonly TableLayoutPanel form = new() { ColumnCount = 1, BackColor = AppTheme.Surface };
    private readonly Font inputFont = new("Segoe UI", 11);
    private readonly Font brandTitle = new("Segoe UI Semibold", 22);
    private readonly Font brandIcon = new("Segoe MDL2 Assets", 18);
    private readonly OTruong user, password;
    private readonly Label heading = AppTheme.Label("Đăng nhập", AppTheme.Heading);
    private readonly Label lead = AppTheme.Hint("Sử dụng tài khoản do thư viện cấp để tiếp tục.");
    private readonly Label error = new() { AutoSize = true, Dock = DockStyle.Fill, ForeColor = AppTheme.DangerInk, BackColor = AppTheme.DangerSoft, Font = AppTheme.Small, Visible = false };
    private readonly Label userLabel = AppTheme.Label("Tên đăng nhập", AppTheme.Strong);
    private readonly Label passLabel = AppTheme.Label("Mật khẩu", AppTheme.Strong);
    private readonly Label caps = new() { AutoSize = true, ForeColor = AppTheme.WarningInk, Font = AppTheme.Small, Visible = false, Text = "\u26A0  Caps Lock đang bật" };
    private readonly TableLayoutPanel options = new() { ColumnCount = 2, RowCount = 1, AutoSize = true, Dock = DockStyle.Fill };
    private readonly CheckBox remember = new() { Text = "Ghi nhớ tên đăng nhập", AutoSize = true, ForeColor = AppTheme.Ink, Font = AppTheme.Small };
    private readonly LinkLabel forgot = new() { Text = "Quên mật khẩu?", AutoSize = true, Font = AppTheme.Small, LinkBehavior = LinkBehavior.HoverUnderline,
        LinkColor = AppTheme.Accent, ActiveLinkColor = AppTheme.AccentDark, Anchor = AnchorStyles.Right };
    private readonly NutBo submit = AppTheme.Button("Đăng nhập", KieuNut.Chinh);
    private readonly Label help = AppTheme.Hint("Chưa có tài khoản? Đăng ký tại quầy thủ thư khi làm thẻ thư viện.");
    private bool arranging;

    private int U(int value) => LogicalToDeviceUnits(value);
    private Padding P(int left, int top, int right, int bottom) => new(U(left), U(top), U(right), U(bottom));

    public DangNhap(NghiepVuMuon app)
    {
        Text = "Đăng nhập — Hệ thống quản lý thư viện";
        Font = AppTheme.Body;
        BackColor = AppTheme.Surface;
        ForeColor = AppTheme.Ink;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        DoubleBuffered = true;

        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(brand, 0, 0);
        root.Controls.Add(right, 1, 0);
        Controls.Add(root);

        user = new OTruong("\uE77B", "Tên đăng nhập", inputFont) { Dock = DockStyle.Fill };
        password = new OTruong("\uE72E", "Mật khẩu", inputFont, matKhau: true) { Dock = DockStyle.Fill };
        user.Hop.TabIndex = 0;
        password.Hop.TabIndex = 0;
        submit.Glyph = null;
        submit.AutoSize = false;
        submit.Dock = DockStyle.Fill;
        options.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        options.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        options.Controls.Add(remember, 0, 0);
        options.Controls.Add(forgot, 1, 0);
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (Control c in new Control[] { heading, lead, error, userLabel, user, passLabel, password, caps, options, submit, help })
            form.Controls.Add(c);
        right.Controls.Add(form);

        brand.Paint += (_, e) => VeGioiThieu(e.Graphics);
        brand.Resize += (_, _) => brand.Invalidate();
        right.Resize += (_, _) => XepForm();
        Resize += (_, _) => XepCot();
        Shown += (_, _) =>
        {
            XepCot();
            XepForm();
            if (user.Hop.TextLength > 0) password.Hop.Focus(); else user.Hop.Focus();
        };
        Disposed += (_, _) => { inputFont.Dispose(); brandTitle.Dispose(); brandIcon.Dispose(); };

        // Cảnh báo Caps Lock khi đang gõ mật khẩu.
        void KiemTraCaps() => DatHien(caps, password.Hop.Focused && IsKeyLocked(Keys.CapsLock));
        password.Hop.GotFocus += (_, _) => KiemTraCaps();
        password.Hop.LostFocus += (_, _) => KiemTraCaps();
        password.Hop.KeyUp += (_, _) => KiemTraCaps();
        user.Hop.TextChanged += (_, _) => DatHien(error, false);
        password.Hop.TextChanged += (_, _) => DatHien(error, false);
        forgot.LinkClicked += (_, _) => MessageBox.Show(this,
            "Vì lý do bảo mật, mật khẩu không thể tự đặt lại trên máy này.\r\n\r\n" +
            "Vui lòng liên hệ quầy thủ thư hoặc quản lý thư viện, mang theo thẻ thư viện / thẻ nhân viên để được hỗ trợ cấp lại mật khẩu.",
            "Quên mật khẩu", MessageBoxButtons.OK, MessageBoxIcon.Information);

        var daNho = DocTenDaNho();
        user.Hop.Text = daNho ?? "";
        remember.Checked = daNho != null;

        AcceptButton = submit;
        submit.Click += (_, _) => DangNhapNgay(app);

        ApDungKichThuoc();
        // Kích thước ban đầu: 880 × 580 (theo DPI), nhưng không vượt quá 90% vùng làm việc của màn hình.
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        ClientSize = new Size(Math.Min(U(880), area.Width * 9 / 10), Math.Min(U(580), area.Height * 9 / 10));
    }

    private void DangNhapNgay(NghiepVuMuon app)
    {
        user.Loi = password.Loi = false;
        if (user.Hop.Text.Trim().Length == 0) { Loi("Vui lòng nhập tên đăng nhập.", user); return; }
        if (password.Hop.Text.Length == 0) { Loi("Vui lòng nhập mật khẩu.", password); return; }
        submit.Enabled = false;
        submit.Text = "Đang đăng nhập…";
        UseWaitCursor = true;
        submit.Update();
        try
        {
            TenDangNhap = user.Hop.Text.Trim();
            Phien = app.TaiKhoan.DangNhap(TenDangNhap, password.Hop.Text);
            GhiNhoTen(remember.Checked ? TenDangNhap : null);
            DialogResult = DialogResult.OK;
        }
        catch (NghiepVuException ex)
        {
            password.Hop.Clear();
            Loi(ex.Message, password);
        }
        finally
        {
            UseWaitCursor = false;
            submit.Text = "Đăng nhập";
            submit.Enabled = true;
        }
    }

    // Chỉ lưu tên đăng nhập (không bao giờ lưu mật khẩu), trong thư mục dữ liệu của người dùng Windows hiện tại.
    private static string? DocTenDaNho()
    {
        try { return File.Exists(FileGhiNho) ? File.ReadAllText(FileGhiNho).Trim() is { Length: > 0 } t ? t : null : null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    private static void GhiNhoTen(string? ten)
    {
        try
        {
            if (ten == null) { if (File.Exists(FileGhiNho)) File.Delete(FileGhiNho); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(FileGhiNho)!);
            File.WriteAllText(FileGhiNho, ten);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    // Lề, khoảng cách, chiều cao nút, kích thước tối thiểu: tính lại mỗi khi DPI đổi (kéo sang màn hình khác).
    private void ApDungKichThuoc()
    {
        form.Padding = Padding.Empty;
        heading.Margin = P(0, 0, 0, 4);
        lead.Margin = P(2, 0, 2, 20);
        error.Margin = P(0, 0, 0, 12);
        error.Padding = P(12, 10, 12, 10);
        userLabel.Margin = passLabel.Margin = P(2, 8, 2, 6);
        user.Margin = password.Margin = P(0, 0, 0, 4);
        foreach (var field in new[] { user, password })
        {
            field.MinimumSize = new Size(0, field.ChieuCao);
            field.Height = field.ChieuCao;
        }
        caps.Margin = P(2, 2, 2, 0);
        options.Margin = P(0, 10, 0, 0);
        remember.Margin = P(2, 2, 2, 2);
        forgot.Margin = P(2, 4, 2, 2);
        submit.Margin = P(0, 18, 0, 0);
        submit.Height = U(46);
        submit.MinimumSize = new Size(0, U(46));
        help.Margin = P(2, 18, 2, 0);
        MinimumSize = SizeFromClientSize(new Size(U(360), U(420)));
        XepCot();
        XepForm();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        ApDungKichThuoc();
        brand.Invalidate();
    }

    // Cửa sổ đủ rộng thì hiện cột giới thiệu bên trái, hẹp thì nhường hết chỗ cho biểu mẫu.
    private void XepCot()
    {
        if (root.ColumnStyles.Count < 2) return;
        bool hien = ClientSize.Width >= U(720);
        float width = hien ? Math.Min(U(380), ClientSize.Width * 2 / 5) : 0;
        if (root.ColumnStyles[0].Width != width) root.ColumnStyles[0].Width = width;
        brand.Visible = hien;
    }

    // Đặt biểu mẫu giữa vùng bên phải; rộng tối đa 400, nội dung dài hơn chiều cao thì cuộn.
    private void XepForm()
    {
        if (arranging || right.ClientSize.Width <= 0) return;
        arranging = true;
        try
        {
            // Thanh cuộn hiện/ẩn làm vùng bên phải đổi kích thước: xếp lại tối đa 2 lần cho khớp.
            for (int lan = 0; lan < 2; lan++)
            {
                var truoc = right.ClientSize;
                XepFormMotLan();
                if (right.ClientSize == truoc) break;
            }
        }
        finally { arranging = false; }
    }

    private void XepFormMotLan()
    {
        int edge = U(28);
        int w = Math.Max(U(260), Math.Min(U(400), right.ClientSize.Width - edge * 2));
        foreach (var label in new[] { heading, lead, error, caps, help })
            label.MaximumSize = new Size(w - label.Margin.Horizontal, 0);
        int h = form.GetPreferredSize(new Size(w, 0)).Height;
        right.AutoScrollMinSize = new Size(w + edge * 2, h + edge * 2);
        var scroll = right.AutoScrollPosition;
        int x = Math.Max(edge, (right.ClientSize.Width - w) / 2);
        int y = Math.Max(edge, (right.ClientSize.Height - h) / 2);
        form.Bounds = new Rectangle(x + scroll.X, y + scroll.Y, w, h);
    }

    private void VeGioiThieu(Graphics g)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int pad = U(44), width = brand.Width - pad * 2;
        // Một vòng tròn mờ ở góc dưới phải, đủ để cột không trống trải.
        using (var b = new SolidBrush(Color.FromArgb(28, AppTheme.Accent)))
            g.FillEllipse(b, brand.Width - U(170), brand.Height - U(230), U(320), U(320));
        if (width <= 0) return;
        const TextFormatFlags wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;
        int Ve(string text, Font font, Color color, int y, int left = 0)
        {
            int h = TextRenderer.MeasureText(g, text, font, new Size(width - left, int.MaxValue), wrap).Height;
            TextRenderer.DrawText(g, text, font, new Rectangle(pad + left, y, width - left, h), color, wrap);
            return y + h;
        }

        // Chân trang: phiên bản và bản quyền, luôn nằm sát đáy.
        var version = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version;
        string footer = $"Phiên bản {version?.ToString(3) ?? "1.0.0"}  ·  © {DateTime.Now.Year} Thư viện Đại học";
        int footerY = brand.Height - U(36) - AppTheme.Small.Height;
        TextRenderer.DrawText(g, footer, AppTheme.Small, new Rectangle(pad, footerY, width, AppTheme.Small.Height + U(4)),
            AppTheme.NavMuted, TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        var chip = new Rectangle(pad, U(52), U(48), U(48));
        using (var path = AppTheme.Bo(chip, U(12)))
        using (var b = new SolidBrush(AppTheme.Accent)) g.FillPath(b, path);
        TextRenderer.DrawText(g, "\uE8F1", brandIcon, chip, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(g, "THƯ VIỆN ĐẠI HỌC", AppTheme.NavGroup, new Rectangle(chip.Right + U(14), chip.Y, width, chip.Height),
            AppTheme.NavText, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

        int y = Ve("Hệ thống\nquản lý thư viện", brandTitle, Color.White, chip.Bottom + U(36));
        y = Ve("Phần mềm nghiệp vụ dành cho cán bộ thư viện và bạn đọc.", AppTheme.Body, AppTheme.NavText, y + U(12));

        // Các chức năng chính: chỉ vẽ khi còn đủ chỗ phía trên chân trang.
        y += U(28);
        foreach (var item in new[] { "Mượn – trả, gia hạn và thu tiền tại quầy", "Thẻ thư viện, hàng chờ và giữ chỗ", "Tra cứu sách, thống kê và báo cáo" })
        {
            int h = TextRenderer.MeasureText(g, item, AppTheme.Body, new Size(width - U(30), int.MaxValue), wrap).Height;
            if (y + h > footerY - U(16)) break;
            TextRenderer.DrawText(g, "\uE73E", AppTheme.SymbolSmall, new Rectangle(pad, y, U(22), AppTheme.Body.Height),
                Color.FromArgb(129, 140, 248), TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            y = Ve(item, AppTheme.Body, AppTheme.NavText, y, U(30)) + U(12);
        }
    }

    private void DatHien(Control c, bool hien)
    {
        if (c.Visible == hien) return;
        c.Visible = hien;
        XepForm();
    }

    private void Loi(string text, OTruong field)
    {
        error.Text = "\u26A0  " + text;
        DatHien(error, true);
        field.Loi = true;
        field.Hop.SelectAll();
        field.Hop.Focus();
    }
}
